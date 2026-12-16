using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1614) c186vb 旗 <c>BuildSeesVacancy</c>（建設が工場の空きを見る）の機構の番人。盤面は試験の中で置く。
/// 事前登録 measurements/m1614_20261204_prereg_vb.txt の V1〜V4。突然変異 μ1〜μ6 は measurements/m1614_20261204/mutation.txt。
/// 埋まりの期待は試験が自分の式（席×min(産出÷能力, 1) の和÷席の和）で数える＝本体の Occupancy・FillOf を期待の出所にしない。</summary>
[Collection("Instruments")]
public class BuildSeesVacancyTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    private static World Fresh(ulong seed) => new Simulation(Fr(seed), new NullAgent()).World;

    /// <summary>門の開いた適格な個体が 4 つ揃う州で、適格な個体を全て席 0・利幅 0・投入の充足 1 に揃え、置き済みにする。</summary>
    private static (Region r, List<Producer> ps) Four(World w)
    {
        foreach (var r in w.Regions)
        {
            var cand = r.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt).Take(4).ToList();
            if (cand.Count == 4)
            {
                foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.SmoothedMargin = 0; p.LastInputFill = 1.0; p.Capacity = 0; p.Output = 0; }
                r.SlotsPlaced = true;
                return (r, cand);
            }
        }
        throw new Xunit.Sdk.XunitException("門が開いた適格な個体が 4 つ揃う州が無い");
    }

    /// <summary>席 seats・稼働 fill（産出÷能力）を手で置く。</summary>
    private static void Seat(Producer p, double seats, double fill) { p.Scale = seats; p.Capacity = seats; p.Output = seats * fill; }



    /// <summary>V3 ③：AI の +1 棟と全国目標の州の選びが読む点数（FacilityBuildScore）は、正の点数に工場の埋まり（産出÷能力）を掛ける＝点数の高い空いた工場より埋まった工場を先に選ぶ。
    /// 盤面：同じ州の 2 つの工場の値段を参照の 2 倍・1.5 倍に置き（eff 正）、旗 0 で点数の高い方を 1 割未満の埋まりへ、低い方を埋まり 1 へ。旗の既定が 0 なら選びが変わらない＝赤。</summary>
    [Fact]
    public void V3_AIの選びは埋まった工場を空いた工場より先に選ぶ()
    {
        var w = Fresh(43);
        var (r, ps) = Four(w);
        var cand = new List<Producer>();
        foreach (var p in ps)
        {
            if (Catalog.Goods[p.GoodId].Tier == GoodTier.Service) continue;
            r.Markets[p.GoodId].Price = Catalog.RefPrices[p.GoodId] * Math.Max(r.PriceLevel, 1e-9) * (cand.Count == 0 ? 2.0 : 1.5);
            Seat(p, 4.0, 1.0);
            StateBuildSignalTests.ProfitAsPriceAll(w, r);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す
            r.SlotsPlaced = false;   // (1951) 旗 0 の素の点数＝置く前の州（掛けない）で読む
            double s0 = UtilityAgent.FacilityBuildScore(w, r, p).Score;
            if (double.IsFinite(s0) && s0 > 0) cand.Add(p);
            if (cand.Count == 2) break;
        }
        Assert.True(cand.Count == 2, "点数が正の工場が 2 つ揃わない");
        r.SlotsPlaced = false;
        double a0 = UtilityAgent.FacilityBuildScore(w, r, cand[0]).Score, b0 = UtilityAgent.FacilityBuildScore(w, r, cand[1]).Score;
        var (hi, lo, shi, slo) = a0 >= b0 ? (cand[0], cand[1], a0, b0) : (cand[1], cand[0], b0, a0);
        double fillHi = Math.Min(0.09, 0.5 * slo / shi);
        Seat(hi, 4.0, fillHi);
        Assert.Equal(shi, UtilityAgent.FacilityBuildScore(w, r, hi).Score);   // 旗 0 の点数は埋まりを読まない（前提）
        r.SlotsPlaced = true;
        double s1hi = UtilityAgent.FacilityBuildScore(w, r, hi).Score, s1lo = UtilityAgent.FacilityBuildScore(w, r, lo).Score;
        Assert.Equal(shi * fillHi, s1hi, 12);
        Assert.Equal(slo, s1lo, 12);
        Assert.True(shi > slo && s1lo > s1hi, $"選びが入れ替わらない 旗0 {shi}>{slo}・旗1 {s1lo}>{s1hi}");
    }

    /// <summary>V4 ①：新しい席（建った束÷B）は工場の埋まりに比例して多く配られる。利幅と投入の充足が同じ 2 工場（埋まり 1 と 0.25）＝0.8 と 0.2。旗の既定が 0 なら 0.5 ずつ＝赤。</summary>
    [Fact]
    public void V4_新しい席は埋まった工場へ多く配られる()
    {
        var w = Fresh(47);
        var (r, ps) = Four(w);
        Seat(ps[0], 1.0, 1.0); Seat(ps[1], 1.0, 0.25);
        ps[0].SmoothedMargin = 1.0; ps[1].SmoothedMargin = 1.0;
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.26, null);
        Assert.True(given > 1e-9, "席が配られていない " + given);
        Assert.Equal(1.0 + given * 0.8, ps[0].Scale, 12);
        Assert.Equal(1.0 + given * 0.2, ps[1].Scale, 12);
        Assert.Equal(0.0, ps[2].Scale); Assert.Equal(0.0, ps[3].Scale);   // 利幅 0 の工場は重み 0（今の規則）
    }

    // ---- V5・V6（腕の前の反証役の指摘 1・3 を直した形の番人）：AI の着工（UtilityAgent.DecideQuarter→TryBuildFacility）を本体で 1 回回す ----

    private static bool Buildable(World w, Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(rg, p) > 0;

    /// <summary>イギリスの国を開幕で作り（k＝0 は旗 0・k＝1 は旗の既定）、着工の律速（バッファ・国庫・支払い率）を十分に開き、世界の値段を外し、全ての州の値段を参照の半分（eff＜0）・配給を 1 に置く＝点数が正の財は試験が値段を上げた物だけ。</summary>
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
        foreach (var r in w.Regions)   // 置き済みにし、国営の意志を今の棟の数にそろえる（走っている意志の州は AI が飛ばす）＝棟が載る個体（FindFactory）はこの後で選ぶ
        {
            r.SlotsPlaced = true;
            foreach (var p in r.Producers) p.StateTarget = World.StateUnits(p, w.Coef, true);
        }
        return w;
    }

    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    /// <summary>V5 ③（指摘 1）：同じ財に 2 つの製法があり、棟が載る個体（World.FindFactory）は空いていて（埋まり 0.05）、もう一方は席 0（埋まり 1）。
    /// 競う財 h（埋まり 1・eff 0.5）を同じ州に置く。旗 1 では財 g の点数は建てる先の個体の点数（3×0.05×…）＝h が勝ち、g の個体に +1 棟を置かない。
    /// 対照：旗 0 では g（eff 3）が勝ち、建てる先の個体に +1 棟。突然変異〈建てる先に限る行を外す〉で旗 1 も g を選ぶ＝赤。</summary>
    [Fact]
    public void V5_AIの財の点数は棟が載る個体の埋まりで数える()
    {
        var built = new (int T, int H)[2];
        int boards = 0;
        for (int k = 1; k < 2; k++)
        {
            var w = Nation(k);
            Region? rg = null; Producer? T = null, N = null, H = null;
            foreach (var r in w.Regions)
            {
                var ok = r.Producers.Where(p => Buildable(w, r, p)).ToList();
                foreach (var grp in ok.GroupBy(p => p.GoodId))
                {
                    var t = World.FindFactory(r, grp.Key);
                    if (t is null || !grp.Contains(t) || grp.Count() < 2) continue;
                    var h = ok.FirstOrDefault(p => p.GoodId != grp.Key && ReferenceEquals(World.FindFactory(r, p.GoodId), p));
                    if (h is null) continue;
                    rg = r; T = t; N = grp.First(p => !ReferenceEquals(p, t)); H = h; break;
                }
                if (rg is not null) break;
            }
            Assert.True(rg is not null, "同じ財に 2 つの製法を持つ州が無い");
            Price(rg!, T!.GoodId, 4.0); Price(rg!, H!.GoodId, 1.5);
            foreach (var p in rg!.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
            Seat(T, 4.0, 0.05); Seat(N!, 0.0, 0.0); Seat(H, 4.0, 1.0);
            T.SmoothedMargin = 0.5; N!.SmoothedMargin = 0.5; H.SmoothedMargin = 0.5;
            StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す（T と N は同じ財＝同じ集め）
            Assert.Same(T, World.FindFactory(rg, T.GoodId)); Assert.Same(H, World.FindFactory(rg, H.GoodId));
            double sT = UtilityAgent.FacilityBuildScore(w, rg, T).Score, sN = UtilityAgent.FacilityBuildScore(w, rg, N).Score, sH = UtilityAgent.FacilityBuildScore(w, rg, H).Score;
            Assert.True(double.IsFinite(sT) && double.IsFinite(sN) && double.IsFinite(sH), $"点数が測れない T {sT} N {sN} H {sH}");
            if (k == 1) Assert.True(sT < sH && sH < sN, $"前提：旗 1 の点数 T {sT} < H {sH} < N {sN}");
            int t0 = T.StateTarget, h0 = H.StateTarget;
            new UtilityAgent().DecideQuarter(w);
            built[k] = (T.StateTarget - t0, H.StateTarget - h0); boards++;
        }
        Assert.Equal(1, boards);
        Assert.True(built[1].T == 0 && built[1].H == 1, $"旗 1 は埋まった財 h に +1（T {built[1].T}・H {built[1].H}）");
    }

    /// <summary>V6 ③（指摘 3）：上流の口（投入の不足で上流を建てる道）も、建てる先（upstream）の埋まりで縮める。
    /// 盤面：財 g の個体 T は埋まり 1・eff 3。投入 u の配給を 0（上流の口の点数＝3×2×埋まり(U)）・上流の個体 U は埋まり 0.05。
    /// 旗 1 では本線 g が勝ち T に +1（U に置かない）。対照：旗 0 では上流の口（3×2＝6）が本線（3×(1＋2×失業率)）に勝ち U に +1（前提が崩れる州は飛ばす）。
    /// 突然変異〈上流の口の埋まりを外す〉で旗 1 も U を選ぶ＝赤。</summary>
    [Fact]
    public void V6_上流の口も建てる先の埋まりで縮む()
    {
        var built = new (int T, int U)[2];
        int boards = 0;
        for (int k = 1; k < 2; k++)
        {
            var w = Nation(k);
            Region? rg = null; Producer? T = null, U = null;
            foreach (var r in w.Regions)
            {
                foreach (var t in r.Producers.Where(p => Buildable(w, r, p) && ReferenceEquals(World.FindFactory(r, p.GoodId), p)))
                {
                    var first = r.Producers.First(p => p.GoodId == t.GoodId);
                    var chain = ProductionDiag.ExplainCost(w, r, first);
                    foreach (var it in chain.Items)
                    {
                        if (it.IsLabor || !(it.Qty > 1e-9) || it.GoodId == t.GoodId) continue;
                        var u = World.FindFactory(r, it.GoodId);
                        if (u is null || !Buildable(w, r, u) || !new RootSupply(w).Of(u)) continue;
                        rg = r; T = t; U = u; break;
                    }
                    if (rg is not null) break;
                }
                if (rg is not null) break;
            }
            Assert.True(rg is not null, "投入の上流を建てられる州が無い");
            Price(rg!, T!.GoodId, 4.0);
            rg!.Markets[U!.GoodId].LastRation = new Share(0.0);
            foreach (var p in rg.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
            Seat(T, 4.0, 1.0); Seat(U, 4.0, 0.05);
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
