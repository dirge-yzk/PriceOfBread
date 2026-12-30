namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を作らない。〔履歴 InstrumentsIdn.cs#1〕
public static partial class Instruments
{
    static readonly int GermRow = Catalog.DiscoveryRowNamed("細菌学");
    internal static string IdnHeaderText()
        => "quarter\tyear\tnation\tpopK\tknownSoc\tknownCom\tknownImp\tknownFas\twageShare\twageUnmet\tworkerSupplyFill\townerTake\tsComNew\tworkerMil\tcolonialShare\tcrisis\tpopMil\tsFasOld\tstanding\tscoreNow\tdecline\tsFasNew"
         + "\tneedSoc\tneedCom\tneedImp\tneedFas\ttechSoc\ttechCom\ttechImp\ttechFas\ttransSoc\ttransCom\ttransImp\ttransFas\tknownGerm\treachGerm\ttransGerm";   // 右の端の 3 列＝細菌学：知っているか・届いた知識（到達）・伝わりの点

// (1578) c178dl S02-058：思想の板（8 欄）。エンジンが読むのは Decline の式（Discovery.ScoreDecline）だけ＝他の 7 欄の式は計器だけが読むのでここへ移した（式は同じ）。
    internal readonly record struct IdeaBoard(double WageShare, double WageUnmet, double OwnerTake, double Decline, double WorkerMil, double ColonialShare, double PopMil, double WorkerSupplyFill);

    internal static double ComStrength(in IdeaBoard b) => b.OwnerTake * b.WageShare;

    internal static IdeaBoard IdeaBoardOf(World w, double? scoreNow)
    {
        double popSum = 0, wage = 0, unmet = 0, fillW = 0, rent = 0, workerEarned = 0, workerMilSum = 0, colonialPop = 0, milSum = 0, workerPop = 0;
        foreach (var r in w.Regions)
        {
            bool colonial = r.Tier == RegionTier.Colonial;
            foreach (var p in r.Pops)
            {
                if (p.IsSoldier || !(p.Size > 0)) continue;
                popSum += p.Size;
                if (p.Militancy > 0) { milSum += p.Size * p.Militancy; if (p.ClassId == PopClass.Worker) workerMilSum += p.Size * p.Militancy; }
                if (colonial) colonialPop += p.Size;
                double ir = p.IndustrialRentPerMonth.Value;
                if (ir > 0) rent += ir;
                if (p.ClassId != PopClass.Worker) continue;
                workerPop += p.Size;
                double sub = p.SubsistenceShare; sub = PoliticalQuantities.Clamp01(sub);
                double dep = p.Size * (1.0 - sub);
                double fill = p.SupplyFill;
                wage += dep; unmet += dep * (1.0 - fill); fillW += p.Size * fill;
                double e = p.EarnedPerMonth.Value;
                if (e > 0) workerEarned += e;
            }
        }
        double wageShare = popSum > 1e-12 ? wage / popSum : 0, wageUnmet = popSum > 1e-12 ? unmet / popSum : 0;
        double pie = rent + workerEarned, take = pie > 1e-12 ? rent / pie : 0;
        return new IdeaBoard(wageShare, wageUnmet, take, Discovery.ScoreDecline(w.ScoreStanding, scoreNow),
            popSum > 1e-12 ? workerMilSum / popSum : 0, popSum > 1e-12 ? colonialPop / popSum : 0, popSum > 1e-12 ? milSum / popSum : 0,
            workerPop > 1e-12 ? fillW / workerPop : double.NaN);
    }

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, List<string>> IdnPending = new();
    sealed class IdnSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, IdnSink> IdnSinks = new();

    /// <summary><see cref="Discovery.Step"/> の <c>Score</c> の直後（計器だけ）：この国のこの四半期の行を溜める（全ての国・毎四半期）。</summary>
    internal static void IdnObserve(World w, Discovery.WorldView? view, Coefficients c, Discovery.Terms[] terms)
    {
        if (!Tg.Idn) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        int q = Calendar.QuarterIndexOfTick(w.Tick);   // 全ての国を毎四半期書く（G1 の覆いを〈全ての国・全ての四半期〉にそろえる＝事前登録 追記 3）
        double popK = w.TotalPopulation;
        if (!(popK > 0)) return;
        var b = IdeaBoardOf(w, view?.ScoreNow);
        double crisis = Ideologies.FascismCrisis(w);
        var k = w.Discovered;
        string K(int row) => Discovery.Known(k, row) ? "1" : "0";
        string T(int row, int part) => row < 0 || row >= terms.Length ? "nan" : F(part == 0 ? terms[row].Tech : part == 1 ? terms[row].Need : terms[row].Transmit);
        int rg = GermRow, rs = Discovery.SocialismRow, rc = Discovery.CommunismRow, ri = Discovery.ImperialismRow, rf = Discovery.FascismRow;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var cols = new[]
        {
            q.ToString(inv), w.Year.ToString(inv), NameOf(w), F(popK), K(rs), K(rc), K(ri), K(rf),
            F(b.WageShare), F(b.WageUnmet), F(b.WorkerSupplyFill), F(b.OwnerTake), F(ComStrength(b)), F(b.WorkerMil), F(b.ColonialShare),
            F(crisis), F(b.PopMil), F(crisis * b.PopMil), F(w.ScoreStanding), view?.ScoreNow is { } sn ? F(sn) : "nan", F(b.Decline), F(Discovery.FasStrength(crisis, b.PopMil, b.Decline)),
            T(rs, 1), T(rc, 1), T(ri, 1), T(rf, 1), T(rs, 0), T(rc, 0), T(ri, 0), T(rf, 0), T(rs, 2), T(rc, 2), T(ri, 2), T(rf, 2), K(rg), F(Discovery.BookReach(w.SpreadReach, rg)), T(rg, 2),
        };
        IdnPending.GetOrCreateValue(w).Add(string.Join('\t', cols));
    }

    /// <summary>(2275) B66 行の最初の欄（四半期の番号）を、書き出しの時の試合の四半期へ置き換える（国ごとの World.Tick や呼びの回数から作った番号は、途中で生まれた国で年とずれる）。</summary>
    internal static string HeadQ(string row, int q) { int i = row.IndexOf('\t'); return i < 0 ? row : q.ToString(System.Globalization.CultureInfo.InvariantCulture) + row.Substring(i); }

    /// <summary>(2275) B66 本番の行（頭が q）だけ番号を試合の四半期 q へ置き換える。助走の行（頭が w）と q が負〔試合の終わりの書き出し〕は今のまま。</summary>
    internal static string GameQ(string row, int q) => q >= 0 && row.Length > 0 && row[0] == 'q' ? "q" + HeadQ(row, q) : row;

    /// <summary>四半期の末（<see cref="Quarter"/>）：溜めた行を書き出す。</summary>
    static void IdnTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Idn) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        foreach (var n in sim.Nations)
        {
            if (!IdnPending.TryGetValue(n.World, out var rows) || rows.Count == 0) continue;
            var sk = IdnSinks.GetValue(sim, _ => new IdnSink());
            sk.W ??= Open("idn", seed);
            if (!sk.Header) { sk.W.WriteLine(IdnHeaderText()); sk.Header = true; }
            foreach (var row in rows) sk.W.WriteLine(HeadQ(row, q + 1));   // (2275) B66 途中で生まれた国の行も試合の四半期（q+1）を頭に付ける
            rows.Clear();
        }
    }

    /// <summary>試合の終わり（<see cref="Close"/>）：書き出しを閉じる。</summary>
    static void IdnClose(MultiNationSim sim)
    {
        if (!Tg.Idn) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (IdnSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
