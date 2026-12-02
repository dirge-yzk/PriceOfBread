using System.Runtime.CompilerServices;

namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・世界を書かない。〔履歴 InstrumentsSilverst.cs#1〕
public static partial class Instruments
{
    internal const string SilverstHeaderText = "seq\tfrozen\tyear\tkind\trank\tnation\tregion\tlaw\tpAg\tpAu\tlnRel\tdAg\tdAu\tprodAg\tprodAu\tstockAg\tstockAu\tmintQtyAg\tmintQtyAu\tmintMonthsAg\tmintMonthsAu\tw1\twMinRef\twMinVal\tw1Share\tminRefShare\tminValShare\tinScan";

    /// <summary>州ごとの造幣の引き取り（前の注入から今まで）。</summary>
    sealed class SilverMintAcc { public double Ag, Au; public int MonthsAg, MonthsAu; }
    static readonly ConditionalWeakTable<Region, SilverMintAcc> SilverMintAccs = new();

    sealed class SilverstSink
    {
        public readonly List<string> Rows = [];
        public readonly HashSet<Region> Prev = new(ReferenceEqualityComparer.Instance);
        public bool HavePrev; public int Seq;
    }
    static readonly ConditionalWeakTable<MultiNationSim, SilverstSink> SilverstSinks = new();

    sealed class SilverstRec
    {
        public Region R = null!; public string Nation = ""; public int Law;
        public double PAg, PAu, DAg, DAu, ProdAg, ProdAu, StockAg, StockAu, MintAg, MintAu; public int MintMonthsAg, MintMonthsAu;
        public double W1, WRef, WVal, WMax; public bool InScan;
    }

    /// <summary>1 注入ぶんの自走査の集計。</summary>
    internal sealed class SilverstAgg
    {
        public int N, EnterCount, LeaveCount, ZeroRef, ZeroVal;
        public double W1Sum, RelW1, RelRef, RelVal, RelMax;
        public double MaxShareRef, MaxShareVal, MaxShareMax, OneRef, OneVal, OneMax;
        public double EnterEqual, EnterW1, EnterRef, EnterVal, EnterMax;
        public double OneAgEqual, OneAgW1, OneAgRef, OneAgMax;   // OneAgMax〔履歴 InstrumentsSilverst.cs#2〕
    }


    /// <summary>票の 1 辺（非有限・非正は 0＝否定形で倒す）。</summary>
    static double SilverSide(double v) => v > 0 && v < double.PositiveInfinity ? v : 0.0;

    /// <summary>
    /// 非有限・非正の辺は 0（＝片側が無い州は票なし）。〔履歴 InstrumentsSilverst.cs#3〕
    /// </summary>
    internal static double SilverMinWeight(double sideAg, double sideAu) => Math.Min(SilverSide(sideAg), SilverSide(sideAu));

    /// <summary>造幣の引き取り（MintGold から州・金属・量）。銀と金鉱以外は溜めない。</summary>
    internal static void SilverMintCapture(Region r, int metal, double qty)
    {
        if (!Tg.Silverst) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (metal != Catalog.SilverId && metal != Catalog.GoldOreId) return;
        var a = SilverMintAccs.GetOrCreateValue(r);
        if (metal == Catalog.SilverId) { a.Ag += qty; a.MonthsAg++; } else { a.Au += qty; a.MonthsAu++; }
    }

    static string SilverstR(double v) => double.IsNaN(v) ? "nan" : double.IsPositiveInfinity(v) ? "inf" : double.IsNegativeInfinity(v) ? "-inf" : v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>注入の直後（助走の注入も含む）：自走査して silverst_s の行を溜める（注入ごとに seq が 1 進む）。</summary>
    internal static void SilverstStep(MultiNationSim sim, bool frozen)
    {
        if (!Tg.Silverst) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var sk = SilverstSinks.GetValue(sim, _ => new SilverstSink());
        sk.Seq++;
        if (sim.Nations.Count == 0) return;
        SilverstEnd(sim, frozen, sk.Seq);
    }

    static double SilverstRel(double lnSum, double wSum, double refRatio) => wSum > 0 && refRatio > 1e-9 ? Math.Exp(lnSum / wSum) / refRatio : double.NaN;
    static double SilverstShare(double part, double wSum) => wSum > 0 ? part / wSum : double.NaN;

    /// <summary>注入の直後：計器が自分で全州を走査し、silverst_s の行を溜め、集計を返す。</summary>
    internal static SilverstAgg SilverstEnd(MultiNationSim sim, bool frozen, int seq)
    {
        var sk = SilverstSinks.GetValue(sim, _ => new SilverstSink());
        var ag = new SilverstAgg();
        double refAg = Catalog.RefPrices[Catalog.SilverId], refAu = Catalog.RefPrices[Catalog.GoldOreId];
        double refRatio = refAu > 1e-9 ? refAg / refAu : double.NaN;
        double lnRefRatio = refRatio > 1e-9 ? Math.Log(refRatio) : double.NaN;
        int year = sim.Nations.Count > 0 ? sim.Nations[0].World.Year : 0;
        var scanned = new List<SilverstRec>(); var entered = new List<SilverstRec>(); var left = new List<SilverstRec>();
        // 形ごとの累積（0＝w1・1＝A′・2＝A・3＝max 版）
        var sumW = new double[4]; var sumWLn = new double[4]; var maxW = new double[4]; var oneW = new double[4]; var enterW = new double[4];
        var oneAgW = new double[4]; int oneAgCount = 0;   // oneAgW〔履歴 InstrumentsSilverst.cs#4〕
        foreach (var n in sim.Nations)
        {
            var w = n.World; string nat = NameOf(w); int law = (int)w.MonetaryLaw;
            foreach (var r in w.Regions)
            {
                if (Catalog.SilverId >= r.Markets.Length || Catalog.GoldOreId >= r.Markets.Length) continue;
                var mAg = r.Markets[Catalog.SilverId]; var mAu = r.Markets[Catalog.GoldOreId];
                bool live = (mAg.LastDemand > 1e-9 || mAg.LastProduced > 1e-9) && (mAu.LastDemand > 1e-9 || mAu.LastProduced > 1e-9);
                bool inScan = live && mAg.Price > 1e-9 && mAu.Price > 1e-9;
                bool wasIn = sk.HavePrev && sk.Prev.Contains(r);
                var rec = new SilverstRec
                {
                    R = r, Nation = nat, Law = law, InScan = inScan,
                    PAg = mAg.Price, PAu = mAu.Price, DAg = mAg.LastDemand, DAu = mAu.LastDemand, ProdAg = mAg.LastProduced, ProdAu = mAu.LastProduced,
                    StockAg = mAg.Stock, StockAu = mAu.Stock,
                };
                if (SilverMintAccs.TryGetValue(r, out var acc))
                {
                    rec.MintAg = acc.Ag; rec.MintAu = acc.Au; rec.MintMonthsAg = acc.MonthsAg; rec.MintMonthsAu = acc.MonthsAu;
                    acc.Ag = 0; acc.Au = 0; acc.MonthsAg = 0; acc.MonthsAu = 0;   // 注入の直後に 0 へ戻す
                }
                rec.W1 = SilverSide(rec.DAu);
                rec.WRef = SilverMinWeight(rec.DAg * refAg, rec.DAu * refAu);
                rec.WVal = SilverMinWeight(rec.PAg * rec.DAg, rec.PAu * rec.DAu);
                rec.WMax = Math.Max(SilverSide(rec.DAg * refAg), SilverSide(rec.DAu * refAu));
                if (!inScan) { if (wasIn) left.Add(rec); continue; }
                scanned.Add(rec);
                bool isEnter = sk.HavePrev && !wasIn;
                if (isEnter) entered.Add(rec);
                double ln = Math.Log(rec.PAg / rec.PAu);
                bool oneSided = rec.DAu < 0.01 * rec.ProdAu;
                bool oneSidedAg = rec.DAg < 0.01 * rec.ProdAg;   // oneSidedAg〔履歴 InstrumentsSilverst.cs#5〕
                if (oneSidedAg) oneAgCount++;
                var ws = new[] { rec.W1, rec.WRef, rec.WVal, rec.WMax };
                for (int f = 0; f < 4; f++)
                {
                    sumW[f] += ws[f]; sumWLn[f] += ws[f] * ln; maxW[f] = Math.Max(maxW[f], ws[f]);
                    if (oneSided) oneW[f] += ws[f];
                    if (oneSidedAg) oneAgW[f] += ws[f];
                    if (isEnter) enterW[f] += ws[f];
                }
            }
        }
        ag.N = scanned.Count; ag.EnterCount = entered.Count; ag.LeaveCount = left.Count;
        foreach (var s in scanned) { if (!(s.WRef > 0)) ag.ZeroRef++; if (!(s.WVal > 0)) ag.ZeroVal++; }
        ag.W1Sum = sumW[0];
        ag.RelW1 = SilverstRel(sumWLn[0], sumW[0], refRatio); ag.RelRef = SilverstRel(sumWLn[1], sumW[1], refRatio);
        ag.RelVal = SilverstRel(sumWLn[2], sumW[2], refRatio); ag.RelMax = SilverstRel(sumWLn[3], sumW[3], refRatio);
        ag.MaxShareRef = SilverstShare(maxW[1], sumW[1]); ag.MaxShareVal = SilverstShare(maxW[2], sumW[2]); ag.MaxShareMax = SilverstShare(maxW[3], sumW[3]);
        ag.OneRef = SilverstShare(oneW[1], sumW[1]); ag.OneVal = SilverstShare(oneW[2], sumW[2]); ag.OneMax = SilverstShare(oneW[3], sumW[3]);
        ag.EnterEqual = sk.HavePrev && ag.N > 0 ? (double)ag.EnterCount / ag.N : double.NaN;
        ag.EnterW1 = sk.HavePrev ? SilverstShare(enterW[0], sumW[0]) : double.NaN; ag.EnterRef = sk.HavePrev ? SilverstShare(enterW[1], sumW[1]) : double.NaN;
        ag.EnterVal = sk.HavePrev ? SilverstShare(enterW[2], sumW[2]) : double.NaN; ag.EnterMax = sk.HavePrev ? SilverstShare(enterW[3], sumW[3]) : double.NaN;
        ag.OneAgEqual = ag.N > 0 ? (double)oneAgCount / ag.N : double.NaN; ag.OneAgW1 = SilverstShare(oneAgW[0], sumW[0]);   // OneAgEqual〔履歴 InstrumentsSilverst.cs#6〕
        ag.OneAgRef = SilverstShare(oneAgW[1], sumW[1]); ag.OneAgMax = SilverstShare(oneAgW[3], sumW[3]);

        string R(double v) => SilverstR(v);
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        void Row(string kind, int rank, SilverstRec x, bool shares)
        {
            double lnRel = x.PAg > 0 && x.PAu > 0 && x.PAg < double.PositiveInfinity && x.PAu < double.PositiveInfinity ? Math.Log(x.PAg / x.PAu) - lnRefRatio : double.NaN;
            sk.Rows.Add(string.Join('\t', I(seq), frozen ? "1" : "0", I(year), kind, I(rank), x.Nation, x.R.Name, I(x.Law),
                R(x.PAg), R(x.PAu), R(lnRel), R(x.DAg), R(x.DAu), R(x.ProdAg), R(x.ProdAu), R(x.StockAg), R(x.StockAu),
                R(x.MintAg), R(x.MintAu), I(x.MintMonthsAg), I(x.MintMonthsAu), R(x.W1), R(x.WRef), R(x.WVal),
                R(shares ? SilverstShare(x.W1, sumW[0]) : double.NaN), R(shares ? SilverstShare(x.WRef, sumW[1]) : double.NaN), R(shares ? SilverstShare(x.WVal, sumW[2]) : double.NaN),
                x.InScan ? "1" : "0"));
        }
        if (sk.HavePrev)
        {
            foreach (var x in entered) Row("E", 0, x, true);
            foreach (var x in left) Row("L", 0, x, false);
        }
        void Top(string kind, Func<SilverstRec, double> weight)
        {
            int rank = 0;
            foreach (var x in scanned.Where(s => weight(s) > 0).OrderByDescending(weight).Take(5)) Row(kind, ++rank, x, true);   // 安定な並べ（同点は走査順）
        }
        Top("T1", s => s.W1); Top("TR", s => s.WRef); Top("TV", s => s.WVal);

        sk.Prev.Clear(); foreach (var s in scanned) sk.Prev.Add(s.R);
        sk.HavePrev = true;
        return ag;
    }

    /// <summary>試合の終わり：溜めた行を書く。</summary>
    static void SilverstClose(MultiNationSim sim, ulong seed)
    {
        if (!SilverstSinks.TryGetValue(sim, out var sk) || sk.Rows.Count == 0) return;
        using var wr = Open("silverst", seed);
        wr.WriteLine(SilverstHeaderText);
        foreach (var row in sk.Rows) wr.WriteLine(row);
        sk.Rows.Clear();
    }
}
