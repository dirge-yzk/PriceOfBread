using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1621) c188vb 旗 <c>BuildSeesVacancy</c> の中の直し：AI の +1 棟の点数に掛ける埋まりを器の外（Eligible でない個体＝RGO・採掘ほか）にもそろえる
/// （器の中と同じ 1 本の埋まり FillOf＝棟×min(産出÷能力,1)÷棟・棟が正で能力 0 は 0・棟 0 は 1）。盤面は試験の中で置き、期待の比は手で置いた棟・産出・能力のリテラル（本体の FillOf を期待の出所にしない）。
/// 事前登録 measurements/m1621_20261205_prereg_vb.txt の W1〜W5。突然変異は measurements/m1621_20261205/mutation.txt。</summary>
[Collection("Instruments")]
public class BuildFillOutsideTests
{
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

    private static double Score(World w, Region rg, Producer p, double flag)
    {
        bool keep = rg.SlotsPlaced;
        StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号＝読む直前の席と値段の比を儲けへ写す
        rg.SlotsPlaced = keep && flag != 0;   // (1951) 旗 0 の素の点数＝置く前の州で読む（掛けない）
        double s = UtilityAgent.FacilityBuildScore(w, rg, p).Score;
        rg.SlotsPlaced = keep;
        return s;
    }

    /// <summary>W1：同じ州の器の外の 2 つの個体。旗 0 の素の点数は a＞b。a の能力の埋まりを 0.08（能力 10・産出 0.8）、b を 1（能力 10・産出 10）に置くと、
    /// 旗の既定（1）では a の点数＝素の点数×0.08・b は素の点数のまま＝大小が入れ替わる。旗の既定が 0・器の外に掛けない・u を 1−u にする突然変異で赤。</summary>
    [Fact]
    public void W1_器の外の個体の点数は能力の埋まりで縮み選びが入れ替わる()
    {
        var (w, rg, a, b, _) = Board();
        const double dflt = 1.0;   // (1951) 置き済み（掛かる側）
        Price(rg, a.GoodId, 2.0); Price(rg, b.GoodId, 1.5);
        Out(a, 10.0, 10.0); Out(b, 10.0, 10.0);
        double a0 = Score(w, rg, a, 0), b0 = Score(w, rg, b, 0);
        Assert.True(double.IsFinite(a0) && double.IsFinite(b0) && a0 > 0 && b0 > 0, $"前提：素の点数が正でない a {a0} b {b0}");
        var (hi, lo, shi, slo) = a0 >= b0 ? (a, b, a0, b0) : (b, a, b0, a0);
        Assert.True(shi * 0.08 < slo, $"前提：0.08 倍で入れ替わる盤面 {shi}×0.08 < {slo}");
        Out(hi, 10.0, 0.8);
        Assert.Equal(shi, Score(w, rg, hi, 0));   // 旗 0 は能力の埋まりを読まない
        double s1hi = Score(w, rg, hi, dflt), s1lo = Score(w, rg, lo, dflt);
        Assert.Equal(shi * 0.08, s1hi, 12);
        Assert.Equal(slo, s1lo, 12);
        Assert.True(s1lo > s1hi, $"選びが入れ替わらない 旗0 {shi}>{slo}・旗1 {s1lo}>{s1hi}");
    }

    /// <summary>W2：器の中の個体の点数は (1614) の値のまま＝席の埋まり（注入された人数÷席）。席 4・能力 4・産出 1 で 0.25 倍。
    /// 席 4 で能力 0 の工場は席の埋まり 0（注入された人数 0）＝点数 0（能力の埋まりの 1 へ変えない）。突然変異〈器の中も能力の埋まりへ〉で赤。</summary>
    [Fact]
    public void W2_器の中の個体の点数は席の埋まりのまま()
    {
        var (w, rg, _, _, f) = Board();
        const double dflt = 1.0;   // (1951) 置き済み（掛かる側）
        Price(rg, f.GoodId, 2.0);
        f.Scale = 4.0; Use(f, 4.0, 1.0);
        double s0 = Score(w, rg, f, 0);
        Assert.True(double.IsFinite(s0) && s0 > 0, "前提：器の中の個体の素の点数が正でない " + s0);
        Assert.Equal(s0 * 0.25, Score(w, rg, f, dflt));
        Use(f, 0.0, 1.0);
        Assert.Equal(s0, Score(w, rg, f, 0));
        Assert.Equal(0.0, Score(w, rg, f, dflt));
    }

    /// <summary>W3：旗 0 では器の外の個体に掛けない（能力の埋まり 0.08 でも素の点数）。置く前の州（SlotsPlaced 偽）でも掛けない。</summary>
    [Fact]
    public void W3_旗0と置く前の州では掛けない()
    {
        var (w, rg, a, _, _) = Board();
        const double dflt = 1.0;   // (1951) 置き済み（掛かる側）
        Price(rg, a.GoodId, 2.0);
        Out(a, 10.0, 10.0);
        double full = Score(w, rg, a, 0);
        Out(a, 10.0, 0.8);
        Assert.Equal(full, Score(w, rg, a, 0));
        rg.SlotsPlaced = false;
        Assert.Equal(full, Score(w, rg, a, dflt));
        rg.SlotsPlaced = true;
        Assert.Equal(full * 0.08, Score(w, rg, a, dflt), 12);   // 対照（掛かる側）
    }

    /// <summary>W4：式の端（器の中の FillOf と同じ倒し方）。棟が正で能力 0（鉱脈の無い州の採掘＝硫黄の型：生産性 0・能力 0・産出 0）は 0（点数 0＝選ばれない）・
    /// 棟が正で能力 NaN も 0・棟 0 は 1（掛けない）・産出が能力を超えても 1・産出が負なら 0。突然変異〈能力 0 を 1 へ倒す（前の形）〉〈棟 0 を 0 へ倒す〉で赤。</summary>
    [Fact]
    public void W4_能力0は0_棟0は1_超えは1_負は0()
    {
        var (w, rg, a, _, _) = Board();
        const double dflt = 1.0;   // (1951) 置き済み（掛かる側）
        Price(rg, a.GoodId, 2.0);
        Out(a, 10.0, 10.0);
        double full = Score(w, rg, a, 0);
        Assert.True(double.IsFinite(full) && full > 0, "前提：素の点数が正でない " + full);
        Assert.Equal(full, Score(w, rg, a, dflt));
        double prod = a.Productivity;
        a.Productivity = 0; Out(a, 0.0, 0.0); Assert.Equal(0.0, Score(w, rg, a, dflt));   // 硫黄の型
        Assert.Equal(full, Score(w, rg, a, 0));                                            // 対照：旗 0 は掛けない
        a.Productivity = prod;
        Out(a, 0.0, 5.0); Assert.Equal(0.0, Score(w, rg, a, dflt));
        Out(a, double.NaN, 5.0); Assert.Equal(0.0, Score(w, rg, a, dflt));
        Use(a, 10.0, 0.8); a.Scale = 0.0; Assert.Equal(1.0, FactoryEquipment.FillOf(a));   // 棟 0 は掛けない（(1966) 棟 0 の個体は州×財の儲けの集めに入らず点数の元が変わる＝埋まりの口で直に見る）
        a.Scale = 3.0;
        Out(a, 10.0, 30.0); Assert.Equal(full, Score(w, rg, a, dflt));
        Out(a, 10.0, -1.0); Assert.Equal(0.0, Score(w, rg, a, dflt));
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

    /// <summary>W5：財 g の工場 T（器の中・埋まり 1・値段 4 倍）と、その投入の上流で器の外の個体 U（能力の埋まり 0.05＝能力 10・産出 0.5）。投入 U の配給を 0。
    /// 旗 1 では上流の口（3×2×0.05＝0.3）が本線 T に負け T に +1。対照：旗 0 では上流の口（6）が勝ち U に +1。突然変異〈上流の口だけ今の式へ戻す〉で旗 1 も U＝赤。</summary>
    [Fact]
    public void W5_器の外の上流の口も能力の埋まりで縮む()
    {
        var built = new (int T, int U)[2];
        int boards = 0;
        for (int k = 1; k < 2; k++)
        {
            var w = Nation(k);
            Region? rg = null; Producer? T = null, U = null;
            foreach (var r in w.Regions)
            {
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
                if (rg is not null) break;
            }
            Assert.True(rg is not null, "器の外の上流を持つ工場の州が無い");
            Price(rg!, T!.GoodId, 4.0);
            rg!.Markets[U!.GoodId].LastRation = new Share(0.0);
            foreach (var p in rg.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
            T.Scale = 4.0; Use(T, 4.0, 4.0); Out(U, 10.0, 0.5);
            T.SmoothedMargin = 0.5; U.SmoothedMargin = 0.5;
            Assert.Same(T, World.FindFactory(rg, T.GoodId)); Assert.Same(U, World.FindFactory(rg, U.GoodId));
            StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号の率＝値段の比×h（上流の口も同じ尺）
            double hM = w.GovBondRatePerYear.Value / 12.0;
            double sT = UtilityAgent.FacilityBuildScore(w, rg, T).Score;
            Assert.True(double.IsFinite(sT) && sT > 0, "本線の点数が正でない " + sT);
            Assert.True(sT < 6.0 * hM && sT > 6.0 * hM * 0.05, $"前提：本線 {sT} は上流の口の旗 0 の点数 6 より小さく旗 1 の 0.3 より大きい");
            int t0 = T.StateTarget, u0 = U.StateTarget;
            new UtilityAgent().DecideQuarter(w);
            built[k] = (T.StateTarget - t0, U.StateTarget - u0); boards++;
        }
        Assert.Equal(1, boards);
        Assert.True(built[1].T == 1 && built[1].U == 0, $"旗 1 は本線 T に +1（T {built[1].T}・U {built[1].U}）");
    }
}
