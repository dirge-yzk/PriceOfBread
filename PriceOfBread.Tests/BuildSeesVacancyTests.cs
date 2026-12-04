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
        EducationLaw = EducationLaw.Religious, ExternalPressure = 0.1,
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

    /// <summary>試験の自前の埋まり＝Σ席×min(産出÷能力, 1)÷Σ席（適格・門が開いた・倒産していない・席が正＝席の配りの候補と同じ集合）。</summary>
    private static double OwnOccupancy(Region r)
    {
        double h = 0, s = 0;
        foreach (var p in r.Producers)
        {
            if (!FactoryEquipment.Eligible(p) || !(p.Scale > 0) || p.Bankrupt || !(Discovery.Gate(r, p) > 0)) continue;
            double u = p.Capacity > 0 ? Math.Min(1.0, p.Output / p.Capacity) : 0.0;
            h += p.Scale * u; s += p.Scale;
        }
        return h / s;
    }

    private static string TmpDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_vac_" + Guid.NewGuid().ToString("N"));

    private static double DesiredOf(World w, Region r)
    {
        var c = Instruments.FslotCells(w, r);
        return double.Parse(c[Array.IndexOf(Instruments.FslotHeaderText.Split('\t'), "desiredUnitsMean") - 5], System.Globalization.CultureInfo.InvariantCulture);
    }

    [Fact]
    public void 旗BuildSeesVacancyは既定1()
    {
        Assert.Equal(1.0, new Coefficients().BuildSeesVacancy);
    }

    /// <summary>V1 ①：EconomyStep.Run を 1 か月回し、民間の望み（計器 fslot_s の desiredUnitsMean＝本体が ConsTerms に渡した値）が旗 0 の同じ盤面の o 倍になる。
    /// o は試験の自前の式で月の後の盤面から数える（B を 1e12 にして建設の席の増えを 0 に近づける＝月の後の席＝望みを数えた時の席）。前提：望みが正・o が 0.9 未満（空きのある盤面）。旗の既定が 0 なら比が 1＝赤。</summary>
    [Fact]
    public void V1_民間の望みは州の埋まりの倍に縮む()
    {
        string dir = TmpDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("fslot_s");
            double[] des = new double[2]; double o = double.NaN;
            for (int k = 0; k < 2; k++)
            {
                var sim = FactorySlotLinkTests.Make(1, 1e12); var w = sim.World;
                if (k == 0) w.Coef.BuildSeesVacancy = 0;   // k＝1 は既定のまま（旗の既定が 0 なら赤）
                var r = FactorySlotLinkTests.Board(w);
                FactoryEquipment.PlaceSlots(r, w.Coef);
                Assert.True(r.SlotsPlaced, "席が置かれていない");
                EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
                des[k] = DesiredOf(w, r);
                if (k == 1) o = OwnOccupancy(r);
            }
            Assert.True(des[0] > 0, "旗 0 の望みが正でない盤面 " + des[0]);
            Assert.True(o > 0 && o < 0.9, "空きのある盤面でない o=" + o);
            Assert.Equal(o * des[0], des[1], 9);
            Assert.True(Math.Abs(des[1] / des[0] - o) <= 1e-9, $"望みの比 {des[1] / des[0]} ≠ 埋まり {o}");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    /// <summary>V2 ①③の〈空きが無ければ今と同じ〉の側：全ての工場が埋まった州（o＝1）では、州の埋まり・席の配り・AI の点数が旗 0 と同じ値。
    /// 席 0 の工場（まだ建っていない）の点数も旗 0 と同じ（空きの席が無い＝掛けない）。旗 0 でも緑（同じ値の側の番人）＝赤は突然変異 μ2・μ6 で確かめる。</summary>
    [Fact]
    public void V2_空きの無い州と席の無い工場では旗0と同じ値()
    {
        var res = new double[2][];
        for (int k = 0; k < 2; k++)
        {
            var w = Fresh(41); w.Coef.BuildSeesVacancy = k;
            var (r, ps) = Four(w);
            Seat(ps[0], 1.0, 1.0); Seat(ps[1], 3.0, 1.0); ps[0].SmoothedMargin = 1.0; ps[1].SmoothedMargin = 2.0;
            foreach (var p in ps.Skip(2)) r.Markets[p.GoodId].Price = Catalog.RefPrices[p.GoodId] * Math.Max(r.PriceLevel, 1e-9) * 2.0;   // 席 0 の工場の点数を正にする（eff＝1）
            double occ = FactoryEquipment.Occupancy(r, null);
            FactoryEquipment.DistributeSlots(r, w.Coef, 0.26, null);
            var row = new List<double> { occ, ps[0].Scale, ps[1].Scale };
            foreach (var p in r.Producers)
            {
                if (!FactoryEquipment.Eligible(p) || p.Scale > 0) continue;
                double sc = UtilityAgent.FacilityBuildScore(w, r, p).Score;
                if (double.IsFinite(sc) && sc > 0) row.Add(sc);
            }
            res[k] = row.ToArray();
        }
        Assert.Equal(1.0, res[1][0]);
        Assert.Equal(res[0].Length, res[1].Length);
        for (int i = 1; i < res[0].Length; i++) Assert.Equal(res[0][i], res[1][i]);
        Assert.True(res[1].Length >= 3 + 1, "席 0 で点数が正の工場が無い（対照が空）");
    }

    /// <summary>V3 ③：AI の +1 棟と全国目標の州の選びが読む点数（FacilityBuildScore）は、正の点数に工場の埋まり（産出÷能力）を掛ける＝点数の高い空いた工場より埋まった工場を先に選ぶ。
    /// 盤面：同じ州の 2 つの工場の値段を参照の 2 倍・1.5 倍に置き（eff 正）、旗 0 で点数の高い方を 1 割未満の埋まりへ、低い方を埋まり 1 へ。旗の既定が 0 なら選びが変わらない＝赤。</summary>
    [Fact]
    public void V3_AIの選びは埋まった工場を空いた工場より先に選ぶ()
    {
        var w = Fresh(43);
        double dflt = w.Coef.BuildSeesVacancy;   // 既定（旗の既定が 0 なら赤）
        var (r, ps) = Four(w);
        var cand = new List<Producer>();
        foreach (var p in ps)
        {
            if (Catalog.Goods[p.GoodId].Tier == GoodTier.Service) continue;
            r.Markets[p.GoodId].Price = Catalog.RefPrices[p.GoodId] * Math.Max(r.PriceLevel, 1e-9) * (cand.Count == 0 ? 2.0 : 1.5);
            Seat(p, 4.0, 1.0);
            w.Coef.BuildSeesVacancy = 0;
            double s0 = UtilityAgent.FacilityBuildScore(w, r, p).Score;
            if (double.IsFinite(s0) && s0 > 0) cand.Add(p);
            if (cand.Count == 2) break;
        }
        Assert.True(cand.Count == 2, "点数が正の工場が 2 つ揃わない");
        w.Coef.BuildSeesVacancy = 0;
        double a0 = UtilityAgent.FacilityBuildScore(w, r, cand[0]).Score, b0 = UtilityAgent.FacilityBuildScore(w, r, cand[1]).Score;
        var (hi, lo, shi, slo) = a0 >= b0 ? (cand[0], cand[1], a0, b0) : (cand[1], cand[0], b0, a0);
        double fillHi = Math.Min(0.09, 0.5 * slo / shi);
        Seat(hi, 4.0, fillHi);
        Assert.Equal(shi, UtilityAgent.FacilityBuildScore(w, r, hi).Score);   // 旗 0 の点数は埋まりを読まない（前提）
        w.Coef.BuildSeesVacancy = dflt;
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
        if (k == 0) w.Coef.BuildSeesVacancy = 0;   // k＝1 は既定のまま（旗の既定が 0 なら対照と同じ着工＝赤）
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
        for (int k = 0; k < 2; k++)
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
            Assert.Same(T, World.FindFactory(rg, T.GoodId)); Assert.Same(H, World.FindFactory(rg, H.GoodId));
            double sT = UtilityAgent.FacilityBuildScore(w, rg, T).Score, sN = UtilityAgent.FacilityBuildScore(w, rg, N).Score, sH = UtilityAgent.FacilityBuildScore(w, rg, H).Score;
            Assert.True(double.IsFinite(sT) && double.IsFinite(sN) && double.IsFinite(sH), $"点数が測れない T {sT} N {sN} H {sH}");
            if (k == 1) Assert.True(sT < sH && sH < sN, $"前提：旗 1 の点数 T {sT} < H {sH} < N {sN}");
            int t0 = T.StateTarget, h0 = H.StateTarget;
            new UtilityAgent().DecideQuarter(w);
            built[k] = (T.StateTarget - t0, H.StateTarget - h0); boards++;
        }
        Assert.Equal(2, boards);
        Assert.True(built[0].T == 1 && built[0].H == 0, $"対照：旗 0 は財 g の棟が載る個体に +1（T {built[0].T}・H {built[0].H}）");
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
        for (int k = 0; k < 2; k++)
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
            double sT = UtilityAgent.FacilityBuildScore(w, rg, T).Score;
            Assert.True(double.IsFinite(sT) && sT > 0, "本線の点数が正でない " + sT);
            Assert.True(sT < 6.0 && sT > 6.0 * 0.05, $"前提：本線 {sT} は上流の口の旗 0 の点数 6 より小さく旗 1 の 0.3 より大きい");
            int t0 = T.StateTarget, u0 = U.StateTarget;
            new UtilityAgent().DecideQuarter(w);
            built[k] = (T.StateTarget - t0, U.StateTarget - u0); boards++;
        }
        Assert.Equal(2, boards);
        Assert.True(built[0].T == 0 && built[0].U == 1, $"対照：旗 0 は上流の口が勝って U に +1（T {built[0].T}・U {built[0].U}）");
        Assert.True(built[1].T == 1 && built[1].U == 0, $"旗 1 は本線 T に +1（T {built[1].T}・U {built[1].U}）");
    }
}
