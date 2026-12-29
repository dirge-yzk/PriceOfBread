using System.Collections.Generic;
using System.Threading;
namespace PriceOfBread.SimCore;

// 計器 overbuy_s の共通の側（測りの枝 probe/ob62-* だけ・本番の枝には入れない）：買い手が荷の着いた後の値段を先読みして買う量を決める線の、段 0 の読み。国×四半期の 1 行。4 つの腕の木で、このファイルは 1 字も同じ。
// 力学の値を書かない・乱数を引かない・エンジンの欄を足さない（置き場は ConditionalWeakTable だけ）。先読みの側の書き手は InstrumentsOverbuyAhead.cs（先読みの在る腕の木だけ）＝無い木では、その列は 0。
// ① 先読みの当たり：この清算で荷が着き、最後の成約の量が先読みで決まった買い手の行ごとに、その成約の払いと、次の月末の値段の比（どちらもその時の国の物価で割る）。
//    次の値段の歩みの頭で在庫か輸出が違う行は外す（hitMoved）。hitProc＝その間に船・線路などの買い（InternationalMarket.Procure）が入った行・hitProcMoved＝そのうち外した行・hitDemand＝外さなかった行のうち需要か産出が違う行。hitOpen＝待ちに入れた行（hitRows との差＝値段が歩まなかった行）。
//    買わずに終わった行は数だけ。比の自然対数を 0.01 刻みの升で数える（hist＝升の番号:行の数・升 0＝0〜0.01・端は ±60）。
// ② 商人の 0 以下の月：本国の州の商人の先月の手取り（本体の LastEarnedPerMonth）が 0 以下の、字の読める人の重み。手取りの月が四半期の何か月目かで 3 つに分ける。
// ③ impRef＝越境の成約の量×財の基準の値段（arrRef＝国内の州の間も入れた着いた荷）。
// ④ foodNeed・foodShort＝全ての州・全ての層の食の必要と、届かなかった分（必要−届いた量の正の部分・月の和）。popK＝四半期の末の人口（千人）。
// ⑥ 取り分の薄い州：その月の、家計が買った物の取り分（VacantMerchantEarned＝量×値段×取り分の率）÷荷の売り上げ（商人へ渡した分）が 0.5 未満の州。thinReadK・thinNegK＝その州の商人の、読める人と、手取りが 0 以下だった人。
// ⑦ 深い飢饉：主食の財の〈値段÷（基準×物価）〉を需要の重みで平均した値が 3 を超えた州×月の、数・食の必要・届かなかった分。
// ⑧ 閉じ方の近道：先読みで量が 0 になり閉じた行（closeRows）・そのうち、払いが 3% 以上安く売り手の側の量も在る売り手が残っていた行（closeLeft）・その行の必要の側まで足りない量×基準の値段（closeLeftRef）。
// 件数：先読みの刻みと解いた回と先の値段を求めた回を、買い手の値段が基準の 10 倍以下（Lo）と超（Hi）に分ける。行の頭で〈何も買わなくても一番安い売り値を割る〉行と、その行の着値の計算の数。
public static partial class Instruments
{
    internal const string OverbuyHeaderText = "quarter\tyear\tnation\thitRows\thitMoved\thist\tnoBuyRows\tmerchReadK\tmerchReadNegK1\tmerchReadNegK2\tmerchReadNegK3\tmerchReadK1\tmerchReadK2\tmerchReadK3\tmerchTake\tmerchLoss\tpriceLevel"
        + "\trowsLo\trowsHi\tcallsLo\tcallsHi\tstepsLo\tstepsHi\tsolvesLo\tsolvesHi\tfills\theadCloseRows\theadCloseFills\trowsPassed"
        + "\thitOpen\thitProc\thitProcMoved\thitDemand\timpRef\tarrRef\tfoodNeed\tfoodShort\tpopK\tthinReadK\tthinNegK\tfamineN\tfamineNeed\tfamineShort\tcloseRows\tcloseLeft\tcloseLeftRef";
    internal const int ObBin = 60;
    internal const double ObThin = 0.5, ObFamine = 3.0, ObCheaper = 0.97;

    internal sealed class ObAcc
    {
        public readonly long[] Hist = new long[2 * ObBin + 1]; public long HitRows, Moved, NoBuy, Fills, HeadRows, HeadFills, Passed, Open, Proc, ProcMoved, Demand, FamineN, CloseRows, CloseLeft;
        public readonly long[] Rows = new long[2], Calls = new long[2], Steps = new long[2], Solves = new long[2];
        public readonly double[] Neg = new double[3], Read = new double[3]; public double Take, Loss, ImpRef, ArrRef, FoodNeed, FoodShort, ThinRead, ThinNeg, FamineNeed, FamineShort, CloseRef;
        public void Clear()
        {
            System.Array.Clear(Hist); System.Array.Clear(Rows); System.Array.Clear(Calls); System.Array.Clear(Steps); System.Array.Clear(Solves); System.Array.Clear(Neg); System.Array.Clear(Read);
            HitRows = Moved = NoBuy = Fills = HeadRows = HeadFills = Passed = Open = Proc = ProcMoved = Demand = FamineN = CloseRows = CloseLeft = 0; Take = Loss = ImpRef = ArrRef = FoodNeed = FoodShort = ThinRead = ThinNeg = FamineNeed = FamineShort = CloseRef = 0;
        }
    }
    /// <summary>州の 1 か月の覚え：荷の売り上げのうち商人へ渡した分・先月が〈取り分の薄い州〉だったか。</summary>
    sealed class ObReg { public double Cargo; public bool Thin; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, ObAcc> ObAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, ObReg> ObRegs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<InternationalMarket, List<World>> ObSeen = new();   // この四半期の清算に居た国（四半期の末に消えた国の分も書く）
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, System.IO.StreamWriter> ObSinks = new();
    static bool ObOn => Wants("overbuy_s");
    static ObAcc ObOf(World w) => ObAccs.GetValue(w, _ => new ObAcc());

    /// <summary>州の月の頭（先月の稼ぎを写した直後）：本国の州の商人の先月の手取り。</summary>
    internal static void ObMerch(World w, Region r)
    {
        if (!ObOn || w.WarmupFrozen || r.Tier is not (RegionTier.Core or RegionTier.Integrated) || r.MerchantPop is not { } m || !EmptyPopEstate.Lives(m)) return;
        int mo = (Calendar.MonthIndexOfTick(System.Math.Max(0, w.Tick - 1)) + 2) % 3;   // 手取りの月＝今の月の 1 つ前
        double read = m.Size * PoliticalQuantities.Clamp01(m.Literacy), take = m.LastEarnedPerMonth.Value; var a = ObOf(w); bool thin = ObRegs.TryGetValue(r, out var o) && o.Thin;
        a.Read[mo] += read; if (!(take > 0)) { a.Neg[mo] += read; a.Loss -= take; }
        if (thin) { a.ThinRead += read; if (!(take > 0)) a.ThinNeg += read; }
        a.Take += take;
    }

    /// <summary>国内の売り上げのうち、荷の持ち主の商人へ渡した分（決算の中・州ごと）。</summary>
    internal static void ObCargo(Region r, double cut) { if (ObOn) ObRegs.GetValue(r, _ => new ObReg()).Cargo += cut; }

    /// <summary>清算の頭（月に 1 度・決算の後）：食の足り・深い飢饉の州・取り分の薄い州の印。</summary>
    internal static void ObMonth(InternationalMarket mk, IReadOnlyList<Simulation> nations)
    {
        if (!ObOn) return;
        var seen = ObSeen.GetValue(mk, _ => new List<World>());
        foreach (var n in nations)
        {
            var w = n.World; if (w.WarmupFrozen) continue;
            var a = ObOf(w); if (!seen.Contains(w)) seen.Add(w);
            foreach (var r in w.Regions)
            {
                double need = 0, lack = 0, d = 0, dp = 0;
                foreach (var p in r.Pops) { need += p.FoodNeed; lack += System.Math.Max(0.0, p.FoodNeed - p.FoodMet); }
                foreach (var g in r.Goods) if (g.Tier == GoodTier.Staple && g.RefPrice > 0) { var m = r.Markets[g.Id]; d += m.LastDemand; dp += m.LastDemand * (m.Price / (g.RefPrice * r.PriceLevel)); }
                a.FoodNeed += need; a.FoodShort += lack;
                if (dp > ObFamine * d) { a.FamineN++; a.FamineNeed += need; a.FamineShort += lack; }
                var o = ObRegs.GetValue(r, _ => new ObReg());
                o.Thin = o.Cargo > 0 && EconomyStep.VacantMerchantEarned(r, w.Coef) < ObThin * o.Cargo; o.Cargo = 0;
            }
        }
    }

    /// <summary>成約 1 件：量×財の基準の値段。</summary>
    internal static void ObImport(World buyer, double refPrice, double qty, bool cross) { if (!ObOn || buyer.WarmupFrozen) return; var a = ObOf(buyer); a.ArrRef += qty * refPrice; if (cross) a.ImpRef += qty * refPrice; }

    static void ObTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!ObOn) return;
        var sw = ObSinks.GetValue(sim, _ => { var o = Open("overbuy", seed); o.WriteLine(OverbuyHeaderText); return o; });
        string F(double v) => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        var rows = new List<World>(); foreach (var n in sim.Nations) rows.Add(n.World);
        if (ObSeen.TryGetValue(sim.Market, out var seen)) { foreach (var w in seen) if (!rows.Contains(w)) rows.Add(w); seen.Clear(); }
        foreach (var w in rows)
        {
            if (!ObAccs.TryGetValue(w, out var a)) continue;
            double pop = 0; if (sim.Nations.Exists(n => ReferenceEquals(n.World, w))) foreach (var r in w.Regions) foreach (var p in r.Pops) pop += p.Size;
            var h = new List<string>(); for (int i = 0; i < a.Hist.Length; i++) if (a.Hist[i] != 0) h.Add($"{i - ObBin}:{a.Hist[i]}");
            sw.WriteLine(string.Join('\t', q, w.Year, NameOf(w), a.HitRows, a.Moved, h.Count > 0 ? string.Join(' ', h) : "-", a.NoBuy, F(a.Read[0] + a.Read[1] + a.Read[2]), F(a.Neg[0]), F(a.Neg[1]), F(a.Neg[2]), F(a.Read[0]), F(a.Read[1]), F(a.Read[2]), F(a.Take), F(a.Loss), F(w.PriceLevel),
                a.Rows[0], a.Rows[1], a.Calls[0], a.Calls[1], a.Steps[0], a.Steps[1], a.Solves[0], a.Solves[1], a.Fills, a.HeadRows, a.HeadFills, a.Passed,
                a.Open, a.Proc, a.ProcMoved, a.Demand, F(a.ImpRef), F(a.ArrRef), F(a.FoodNeed), F(a.FoodShort), F(pop), F(a.ThinRead), F(a.ThinNeg), a.FamineN, F(a.FamineNeed), F(a.FamineShort), a.CloseRows, a.CloseLeft, F(a.CloseRef)));
            a.Clear();
        }
    }
    static void ObClose(MultiNationSim sim) { if (ObSinks.TryGetValue(sim, out var sw)) { sw.Dispose(); ObSinks.Remove(sim); } }
}
