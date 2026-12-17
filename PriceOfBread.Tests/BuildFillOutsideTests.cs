using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1621) c188vb 旗 <c>BuildSeesVacancy</c> の中の直し：AI の +1 棟の点数に掛ける埋まりを器の外（Eligible でない個体＝RGO・採掘ほか）にもそろえる
/// （器の中と同じ 1 本の埋まり FillOf＝棟×min(産出÷能力,1)÷棟・棟が正で能力 0 は 0・棟 0 は 1）。盤面は試験の中で置き、期待の比は手で置いた棟・産出・能力のリテラル（本体の FillOf を期待の出所にしない）。
/// 事前登録 measurements/m1621_20261205_prereg_vb.txt の W1〜W5。突然変異は measurements/m1621_20261205/mutation.txt。
/// (1985) c285fo W1〜W5 は旧の規則（AI の点数に埋まりを掛ける）の写しの型＝㉜ の改めで新の規則（器の外の点数も 1 棟の限界の率 s のまま・埋まりを掛けない）の番人へ作り直した
/// （事前登録 measurements/m1985_20261217_prereg_fo.txt §6・突然変異 measurements/m1985_20261217/mutation.txt）。埋まり FillOf の式の端（W4 の後半）は席の配りと計器が読むので残す。</summary>
[Collection("Instruments")]
public class BuildFillOutsideTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _out;
    public BuildFillOutsideTests(Xunit.Abstractions.ITestOutputHelper o) { _out = o; }

    /// <summary>(2009) c289w5 診断：U と同じ POP の器の外の個体の 1 人あたりの付加価値 v（StateBuildSignalTests.SteerNonSeatSet の Val と同じ式）の絶対値の最大。有限でない v が 1 つでもあれば +∞。</summary>
    private static double MaxVaPerHead(World w, Region rg, Producer u)
    {
        var c = w.Coef; double mx = 0.0;
        foreach (var q in rg.Producers)
        {
            if (q.LaborPopIndex != u.LaborPopIndex || Catalog.IsLaborGood(q.GoodId) || FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) || (q.Bankrupt && FactoryEquipment.Eligible(q))) continue;
            if (q.Bankrupt || q.GoodId < 0 || q.GoodId >= rg.Markets.Length) continue;
            double pq = rg.Markets[q.GoodId].Price, mq = EconomyStep.MineralSelfCost(q, rg, c, w) + EconomyStep.InputCostPerUnit(q, rg, rg, c);
            double v = (q.HeadsLastMonth > 0 ? q.Capacity / q.HeadsLastMonth : q.Productivity * Discovery.Gate(rg, q)) * EconomyStep.ProfitFactor(q, pq, mq, c) * (pq - mq);
            if (!double.IsFinite(v)) return double.PositiveInfinity;
            mx = Math.Max(mx, Math.Abs(v));
        }
        return mx;
    }

    /// <summary>(2009) 飛ばしてよい 1 人あたりの付加価値の桁（診断した原因＝連立が特異に近く 1e15 の桁へ飛ぶ）。</summary>
    private const double VaLimit = 1e12;

    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    /// <summary>産出と能力を手で置く（u＝out÷cap）。</summary>
    private static void Use(Producer p, double cap, double output) { p.Capacity = cap; p.Output = output; }

    /// <summary>器の外の個体：棟（Scale）を 3 に置いてから産出と能力を置く（棟が正＝埋まりを読む側）。</summary>
    private static void Out(Producer p, double cap, double output) { p.Scale = 3.0; Use(p, cap, output); }

    private static bool Outside(Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && !FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(rg, p) > 0;

    private static bool Inside(Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Discovery.Gate(rg, p) > 0;

    /// <summary>フランスの開幕で、器の外の個体が 2 つ（別の財）と器の中の個体が 1 つ揃う州を置き済みにして返す。</summary>
    private static (World w, Region rg, Producer a, Producer b, Producer f) Board()
    {
        var w = new Simulation(Fr(47), new NullAgent()).World;
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
        {
            var outs = r.Producers.Where(p => Outside(r, p)).GroupBy(p => p.GoodId).Select(g => g.First()).Where(p => new RootSupply(w).Of(p)).Take(2).ToList();
            var fac = r.Producers.FirstOrDefault(p => Inside(r, p) && new RootSupply(w).Of(p));
            if (outs.Count < 2 || fac is null) continue;
            r.SlotsPlaced = true;
            return (w, r, outs[0], outs[1], fac);
        }
        throw new Xunit.Sdk.XunitException("器の外の個体 2 つと器の中の個体 1 つが揃う州が無い");
    }

    private static double Score(World w, Region rg, Producer p)
    {
        StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号＝読む直前の席と値段の比を儲けへ写す
        return UtilityAgent.FacilityBuildScore(w, rg, p).Score;
    }

    /// <summary>W1（(1985) 作り直し）：同じ州の器の外の 2 つの個体。埋まり 1 の点数は a＞b。高い方の能力の埋まりを 0.08（能力 10・産出 0.8）に置いても、
    /// 点数（1 棟の限界の率）は同じ＝大小は入れ替わらない。μ1〈本線の掛けを戻す〉で高い方が 0.08 倍＝入れ替わる＝赤。</summary>
    [Fact]
    public void W1_器の外の個体の点数は能力の埋まりで縮まず選びが変わらない()
    {
        var (w, rg, a, b, _) = Board();
        Price(rg, a.GoodId, 2.0); Price(rg, b.GoodId, 1.5);
        Out(a, 10.0, 10.0); Out(b, 10.0, 10.0);
        double a0 = Score(w, rg, a), b0 = Score(w, rg, b);
        Assert.True(double.IsFinite(a0) && double.IsFinite(b0) && a0 > 0 && b0 > 0, $"前提：点数が正でない a {a0} b {b0}");
        var (hi, lo, shi, slo) = a0 >= b0 ? (a, b, a0, b0) : (b, a, b0, a0);
        Assert.True(shi * 0.08 < slo, $"前提：旧の規則（×0.08）なら入れ替わる盤面 {shi}×0.08 < {slo}");
        Out(hi, 10.0, 0.8);
        double s1hi = Score(w, rg, hi), s1lo = Score(w, rg, lo);
        Assert.Equal(shi, s1hi, 12);
        Assert.Equal(slo, s1lo, 12);
        Assert.True(s1hi > s1lo, $"選びが入れ替わった {s1hi}<={s1lo}");
    }

    /// <summary>W2（(1985) 作り直し）：器の中の個体（席の工場）の点数は儲けの信号の率のまま＝席の埋まり（注入された人数÷席）を掛けない。
    /// 儲けの帳を同じに置いた席 4 の工場で、埋まり 1（能力 4・産出 4）・0.25（産出 1）・0（能力 0）の点数が同じ。埋まりの低い工場が低い点数になるのは儲けの帳（π）を通してだけ（BuildFillSignalTests.F2）。
    /// μ1〈本線の掛けを戻す〉で 0.25 倍と 0＝赤。</summary>
    [Fact]
    public void W2_器の中の個体の点数は席の埋まりを掛けない()
    {
        var (w, rg, _, _, f) = Board();
        Price(rg, f.GoodId, 2.0);
        f.Scale = 4.0; Use(f, 4.0, 4.0);
        double s0 = Score(w, rg, f);
        Assert.True(double.IsFinite(s0) && s0 > 0, "前提：器の中の個体の点数が正でない " + s0);
        Use(f, 4.0, 1.0);
        Assert.Equal(s0, Score(w, rg, f));
        Use(f, 0.0, 1.0);
        Assert.Equal(s0, Score(w, rg, f));
    }

    /// <summary>W3（(1985) 作り直し）：置き済みの州でも置く前の州（SlotsPlaced 偽）でも、器の外の個体の点数に能力の埋まりを掛けない（0.08 でも埋まり 1 の点数）。
    /// μ1〈本線の掛けを戻す〉で置き済みの州の点数が 0.08 倍＝赤。</summary>
    [Fact]
    public void W3_置き済みでも置く前でも埋まりを掛けない()
    {
        var (w, rg, a, _, _) = Board();
        Price(rg, a.GoodId, 2.0);
        Out(a, 10.0, 10.0);
        double full = Score(w, rg, a);
        Assert.True(double.IsFinite(full) && full > 0, "前提：点数が正でない " + full);
        Out(a, 10.0, 0.8);
        Assert.Equal(full, Score(w, rg, a), 12);
        rg.SlotsPlaced = false;
        Assert.Equal(full, Score(w, rg, a), 12);
        rg.SlotsPlaced = true;
        Assert.Equal(full, Score(w, rg, a), 12);
    }

    /// <summary>W4（(1985) 作り直し）：点数は能力の埋まりの端（超え・負）で変わらない。埋まり FillOf の式の端（席の配り DistributeSlots と計器 aib_s の旧の選びが読む）は残す：
    /// 棟が正で能力 0 は 0・能力 NaN も 0・棟 0 は 1・産出が能力を超えても 1・産出が負なら 0。
    /// 鉱脈の無い州の採掘（硫黄の型：生産性 0・能力 0・産出 0）の点数は正にならない（旧は×0 で 0・新は 1 棟の限界の率が −h 以下）。
    /// μ1〈本線の掛けを戻す〉で負の産出の点数が 0＝赤・FillOf の端を壊す突然変異（能力 0 を 1 へ倒す・棟 0 を 0 へ倒す）で赤。</summary>
    [Fact]
    public void W4_点数は埋まりの端で変わらず_FillOfの端は残る()
    {
        var (w, rg, a, _, _) = Board();
        Price(rg, a.GoodId, 2.0);
        Out(a, 10.0, 10.0);
        double full = Score(w, rg, a);
        Assert.True(double.IsFinite(full) && full > 0, "前提：点数が正でない " + full);
        Out(a, 10.0, 30.0); Assert.Equal(full, Score(w, rg, a), 12);
        Out(a, 10.0, -1.0); Assert.Equal(full, Score(w, rg, a), 12);
        double prod = a.Productivity;
        a.Productivity = 0; a.HeadsLastMonth = 0; Out(a, 0.0, 0.0);
        double sulf = UtilityAgent.FacilityBuildScore(w, rg, a).Score;   // 盤面の写しの口（ProfitAsPriceAll）は率を置くために生産性を置き直す＝通さずに読む
        Assert.False(sulf > 0, "生産性 0・能力 0 の個体の点数が正 " + sulf);   // 硫黄の型（1 人あたりの付加価値 0＝1 棟の限界の率は −h 以下）
        a.Productivity = prod;
        Out(a, 0.0, 5.0); Assert.Equal(0.0, FactoryEquipment.FillOf(a));
        Out(a, double.NaN, 5.0); Assert.Equal(0.0, FactoryEquipment.FillOf(a));
        Out(a, 10.0, 30.0); Assert.Equal(1.0, FactoryEquipment.FillOf(a));
        Out(a, 10.0, -1.0); Assert.Equal(0.0, FactoryEquipment.FillOf(a));
        Use(a, 10.0, 0.8); a.Scale = 0.0; Assert.Equal(1.0, FactoryEquipment.FillOf(a));
    }

    // ---- W5：上流の口（投入の不足で上流を建てる道）の器の外の上流も能力の埋まりで縮む。AI の着工（UtilityAgent.DecideQuarter→TryBuildFacility）を本体で 1 回回す ----

    /// <summary>イギリスの国を開幕で作り（k＝0 は旗 0・k＝1 は旗の既定）、着工の律速を開き、世界の値段を外し、全ての州の値段を参照の半分（eff＜0）・配給 1 に置く。</summary>
    private static World Nation(int k)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[2].World;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1e7); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        w.SetTreasuryRaw(1e12); w.FiscalFundingRatio = new Share(1.0);
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
            for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++)
            { r.Markets[g].Price = 0.5 * Catalog.RefPrices[g] * Math.Max(r.PriceLevel, 1e-9); r.Markets[g].LastRation = new Share(1.0); }
        foreach (var r in w.Regions)
        {
            r.SlotsPlaced = true;
            foreach (var p in r.Producers) p.StateTarget = World.StateUnits(p, w.Coef, true);
        }
        return w;
    }

    /// <summary>W5（(1985) 作り直し）：財 g の工場 T（器の中・埋まり 1・値段 2 倍・s＝h・失業 0）と、その投入の上流で器の外の個体 U（能力の埋まり 0.05＝能力 10・産出 0.5・値段は参照の半分＝本線の門の下）。投入 U の配給を 0。
    /// U の 1 棟の限界の率を 2h に置く＝上流の口（2h×(1＋(1−不足の充足))≧2h）が本線 T（h）に勝ち U に +1。μ2〈上流の口の掛けを戻す〉で 0.2h 以下＜h＝T に +1＝赤。</summary>
    [Fact]
    public void W5_器の外の上流の口も能力の埋まりで縮まない()
    {
        var built = new (int T, int U)[2];
        int boards = 0;
        int tried = 0, skipped = 0; var skippedNames = new List<string>(); string chosen = "";
        for (int k = 1; k < 2; k++)
        {
            // (2001) c288sk ㊴ 試験のバグ（盤面の前提）：ProfitAsPriceAll の連立（州の POP の器の外の個体を全て同時に置く）は、組の作り手の数によって特異に近くなり、
            // 1 人あたりの付加価値が 1e15 の桁へ飛んで SteerNonSeat が U の率を 2h に置けない（ロンドンは家内工業の行が 1 本減った組でこの形＝基線の木でも同じ組で同じ値）。
            // そこで州を種として前から順に試し、U の率が 2h に置けた最初の州を盤面にする（規則の検査〈T は 0・U に +1〉と閾値は変えない）。
            for (int ri = 0; ; ri++)
            {
                var w = Nation(k);
                if (ri >= w.Regions.Count) break;
                Region? rg = null; Producer? T = null, U = null;
                var r = w.Regions[ri];
                foreach (var t in r.Producers.Where(p => Inside(r, p) && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && ReferenceEquals(World.FindFactory(r, p.GoodId), p)))
                {
                    var first = r.Producers.First(p => p.GoodId == t.GoodId);
                    var chain = ProductionDiag.ExplainCost(w, r, first);
                    foreach (var it in chain.Items)
                    {
                        if (it.IsLabor || !(it.Qty > 1e-9) || it.GoodId == t.GoodId) continue;
                        var u = World.FindFactory(r, it.GoodId);
                        if (u is null || !Outside(r, u) || !new RootSupply(w).Of(u)) continue;
                        rg = r; T = t; U = u; break;
                    }
                    if (rg is not null) break;
                }
                if (rg is null) continue;
                tried++;
                Price(rg, T!.GoodId, 4.0);
                rg.Markets[U!.GoodId].LastRation = new Share(0.0);
                Price(rg, T.GoodId, 2.0);
                foreach (var p in rg.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
                foreach (var pop in rg.Pops) pop.UnemploymentRate = new Share(0.0);
                T.Scale = 4.0; Use(T, 4.0, 4.0); Out(U, 10.0, 0.5);
                T.SmoothedMargin = 0.5; U.SmoothedMargin = 0.5;
                Assert.Same(T, World.FindFactory(rg, T.GoodId)); Assert.Same(U, World.FindFactory(rg, U.GoodId));
                StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号の率＝値段の比×h（T は h×(2−1)＝h）
                double hM = w.GovBondRatePerYear.Value / 12.0;
                StateBuildSignalTests.SteerNonSeat(w, rg, U, 2.0 * hM);   // 上流 U の 1 棟の限界の率を 2h へ（値段は本線の門の下のまま）
                double sig = UtilityAgent.FacilityBuildScore(w, rg, U).Signal;
                bool placed = Math.Round(sig, 9) == Math.Round(2.0 * hM, 9);
                double va = MaxVaPerHead(w, rg, U);
                _out.WriteLine($"W5 試 {tried} 州 {rg.Name} U={Catalog.Goods[U.GoodId].Name} T={Catalog.Goods[T.GoodId].Name} 率が2hに置けた={placed} 付加価値の最大={va:G6} 信号={sig:G9} 2h={2.0 * hM:G9}");
                if (!placed && !(va < VaLimit)) { skipped++; skippedNames.Add(rg.Name); continue; }   // (2009) 飛ばすのは診断した原因（1 人あたりの付加価値が有限でないか桁の外）だけ
                Assert.True(placed, $"前提：{rg.Name} は U の率が 2h に置けないが 1 人あたりの付加価値は有限で桁の中（{va:G6}）＝飛ばす原因ではない（信号 {sig:G9}・2h {2.0 * hM:G9}）");
                Assert.True(Math.Abs(FactoryEquipment.FillOf(U) - 0.05) < 1e-9, "前提：U の能力の埋まり " + FactoryEquipment.FillOf(U));
                Assert.Equal(2.0 * hM, UtilityAgent.FacilityBuildScore(w, rg, U).Signal, 9);
                double sT = UtilityAgent.FacilityBuildScore(w, rg, T).Score;
                Assert.True(double.IsFinite(sT) && sT > 0, "本線の点数が正でない " + sT);
                Assert.True(sT < 2.0 * hM && sT > 2.0 * hM * 2.0 * 0.05, $"前提：本線 {sT} は上流の口の新の点数 2h 以上より小さく旧の規則の 0.2h 以下より大きい");
                int t0 = T.StateTarget, u0 = U.StateTarget;
                new UtilityAgent().DecideQuarter(w);
                built[k] = (T.StateTarget - t0, U.StateTarget - u0); boards++; chosen = rg.Name;
                break;
            }
        }
        Assert.True(tried >= 1, "器の外の上流を持つ工場の州が無い");   // (2001) 対照の件数：試した州が 1 つ以上
        _out.WriteLine($"W5 選ばれた州 {chosen}・試した {tried}・飛ばした {skipped}（{string.Join(",", skippedNames)}）");
        Assert.True(boards == 1, $"盤面の前提（U の率を 2h に置ける）が立つ州が無い（試した {tried}・飛ばした {skipped}：{string.Join(",", skippedNames)}）");
        Assert.True(built[1].T == 0 && built[1].U >= 1, $"上流の口の U に棟・本線 T は 0（T {built[1].T}・U {built[1].U}）");   // 器の外の U は床の棟から +1（棟の数え＝切り捨ての棟＋1 は 1 より大きくなり得る）
    }
}
