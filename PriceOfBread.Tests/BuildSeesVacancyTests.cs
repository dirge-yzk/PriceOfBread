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

    /// <summary>試験の自前の埋まり＝Σ席×min(産出÷能力, 1)÷Σ席（適格・席が正）。</summary>
    private static double OwnOccupancy(Region r)
    {
        double h = 0, s = 0;
        foreach (var p in r.Producers)
        {
            if (!FactoryEquipment.Eligible(p) || !(p.Scale > 0)) continue;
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
}
