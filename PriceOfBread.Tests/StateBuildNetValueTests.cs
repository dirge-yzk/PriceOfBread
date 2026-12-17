using PriceOfBread.SimCore;
using Xunit;
using M = PriceOfBread.Tests.StateBuildMarginalTests;

namespace PriceOfBread.Tests;

/// <summary>(1980) c284nv 2 の 75〈器の外の国営の点数で、同じ住民層（POP）の器の外の相手の取り分の減りを差し引く・相手のいない POP で全員分を数えない〉の機構の番人
/// （事前登録 measurements/m1980_20261217_prereg_nv.txt §2 の V1〜V4・V3b・R1）。盤面は試験の中で置き、四半期の DecideQuarter（TryBuildFacility の集めの配列の道）と公の口 FacilityBuildScore を通す。
/// 期待の率は試験が盤面の数から自分で数える：ΔV＝人数×Δf×(v_B−v̄)×rk（Δf＝B の取り分の増え・v̄＝相手の重み LaborWeight×Scale の重みつき平均〔W＝0 なら起きている相手の素の平均〕）・
/// 率＝(ΔV−h×U)÷U（U＝1 棟の値段・h＝国債の利回÷12）。v＝1 人あたりの能力×値段（mc 0＝採算 1）。</summary>
public class StateBuildNetValueTests
{
    /// <summary>相手 q の v を <paramref name="v"/> に置く（MarginalCost 0・q の投入の値段 0＝mc 0・頭数の控え 50）。前提が崩れる（q の投入が B の財・mc が 0 にならない）なら偽。</summary>
    internal static bool SetValue(World w, Region rg, Producer b, Producer q, double v)
    {
        var c = w.Coef;
        if (q.Inputs.Any(i => i.GoodId == b.GoodId)) return false;
        q.MarginalCost = 0.0;
        foreach (var inp in q.Inputs) if (inp.GoodId >= 0 && inp.GoodId < rg.Markets.Length) rg.Markets[inp.GoodId].Price = 0.0;
        if (EconomyStep.MineralSelfCost(q, rg, c, w) + EconomyStep.InputCostPerUnit(q, rg, rg, c) != 0.0) return false;
        double p = rg.Markets[q.GoodId].Price;
        if (!(p > 0)) return false;
        q.HeadsLastMonth = 50.0; q.Capacity = v / p * 50.0;
        return true;
    }

    /// <summary>RGO の盤面（N1 の盤面＝Scale 2.7・BuiltScale 2.7・ΔS＝ScaleMax−2.7・T0＝2.7）。B の v は差し引きなしの率が 2h になる所（vb）に置く。戻り＝(盤面, ΔS, Δf の元の他の重み, vb)。</summary>
    private static (M.Bd Bd, double Ds, double Vb) Rgo(double otherW)
    {
        var bd = M.Board(2.7, 2.7);
        var (w, rg, b) = (bd.W, bd.Rg, bd.B);
        var c = w.Coef;
        double ds = Math.Min(Math.Max(c.ScaleFloor, 2.7 + c.FactoryBuildScale), c.ScaleMax) - 2.7;
        Assert.True(ds > 0, "前提：ΔS が正 " + ds);
        double h = M.HMonth(w), U = M.UnitPrice(w, rg, b.GoodId), n = rg.Pops[b.LaborPopIndex].Size;
        double W0 = 2.7 + otherW;
        double df = (2.7 + ds) / (W0 + ds) - 2.7 / W0;
        double vb = 3.0 * h * U / (n * df * M.Rk(w));
        double p = rg.Markets[b.GoodId].Price;
        b.Productivity = 1.0; b.HeadsLastMonth = 50.0; b.Capacity = vb / p * 50.0;
        return (bd, ds, vb);
    }

    private static double Expect(M.Bd bd, double ds, double vb, double vbar, double otherW)
    {
        var (w, rg, b) = (bd.W, bd.Rg, bd.B);
        double h = M.HMonth(w), U = M.UnitPrice(w, rg, b.GoodId), n = rg.Pops[b.LaborPopIndex].Size;
        double W0 = 2.7 + otherW;
        double df = (2.7 + ds) / (W0 + ds) - 2.7 / W0;
        return (n * df * (vb - vbar) * M.Rk(w) - h * U) / U;
    }

    /// <summary>V1：同じ POP の相手 C（重み 1・Scale 2）の v が B と同じ＝1 棟は C の労働を B へ移すだけ＝ΔV≈0＝率 −h・+1 棟 0（差し引きなしなら率 2h・+1 棟 1）。</summary>
    [Fact]
    public void V1_同じvの相手からの移し替えは点数にならない()
    {
        var (bd, ds, vb) = Rgo(2.0);
        Assert.True(SetValue(bd.W, bd.Rg, bd.B, bd.C, vb), "前提：相手 C の v を置ける");
        var v = UtilityAgent.FacilityBuildScore(bd.W, bd.Rg, bd.B);
        Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
        Assert.Equal(-M.HMonth(bd.W), v.Signal, 9);
        Assert.Equal(0, M.Decide(bd.W, bd.B));
    }

    /// <summary>V2：相手 C（重み 1・Scale 2）と D（重み 1・Scale 6）・v̄＝(2v_C＋6v_D)÷8（重みつき）。2 点（v̄＞v_B の負の点と v̄＜v_B の正の点）で率を 9 桁・率＋h の比が (v_B−v̄) の比。正の点は +1 棟 1。</summary>
    [Fact]
    public void V2_点数は相手の重みつき平均との差に比例する()
    {
        double Run(double rc, double rd, out double want, out int built, out double h)
        {
            var (bd, ds, vb) = Rgo(8.0);
            var (w, rg, b) = (bd.W, bd.Rg, bd.B);
            var d = rg.Producers.FirstOrDefault(q => !ReferenceEquals(q, b) && !ReferenceEquals(q, bd.C) && q.LaborPopIndex == b.LaborPopIndex && q.GoodId != b.GoodId && !q.Bankrupt
                                                     && q.GoodId >= 0 && q.GoodId < rg.Markets.Length && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, w.Coef, rg.SlotsPlaced)
                                                     && rg.Markets[q.GoodId].Price > 0 && !q.Inputs.Any(i => i.GoodId == b.GoodId) && !q.Inputs.Any(i => i.GoodId == bd.C.GoodId) && !bd.C.Inputs.Any(i => i.GoodId == q.GoodId));
            Assert.True(d is not null, "前提：同じ POP に 2 つ目の器の外の相手 D がある");
            d!.LaborWeight = 1.0; d.Scale = 6.0;
            Assert.True(SetValue(w, rg, b, bd.C, rc * vb), "前提：相手 C の v を置ける");
            Assert.True(SetValue(w, rg, b, d, rd * vb), "前提：相手 D の v を置ける");
            want = Expect(bd, ds, vb, (2.0 * rc * vb + 6.0 * rd * vb) / 8.0, 8.0);
            h = M.HMonth(w);
            double got = UtilityAgent.FacilityBuildScore(w, rg, b).Signal;
            built = M.Decide(w, b);
            return got;
        }
        double gNeg = Run(0.2, 1.5, out double wNeg, out int bNeg, out double h);
        double gPos = Run(0.2, 0.5, out double wPos, out int bPos, out _);
        Assert.True(wNeg < 0 && wPos > 0, "前提：v̄＞v_B の点は率が負・v̄＜v_B の点は正 " + wNeg + " / " + wPos);
        Assert.Equal(wNeg, gNeg, 9);
        Assert.Equal(wPos, gPos, 9);
        Assert.Equal((1.0 - 1.175) / (1.0 - 0.425), (gNeg + h) / (gPos + h), 6);   // 率＋h＝ΔV÷U は (v_B−v̄) に比例（重みつき v̄＝1.175・0.425 v_B・素の平均なら 0.85・0.35）
        Assert.Equal(0, bNeg);
        Assert.Equal(1, bPos);
    }

    /// <summary>V3：置く前の州の Scale 0 の工場 B が POP の唯一の器の外の作り手（W＝0・数 1）＝1 棟は取り分を変えない（エンジンは既に全員分を B に配る）＝率 −h・+1 棟 0（旧の形は全員分＝正の率）。
    /// V3b：起きている相手 C（重み 0・Scale 2・v_C＝0）が 1 つ＝前の取り分 1÷2・後 1＝Δf＝1÷2＝率＝(人数×0.5×v_B−h×U)÷U。</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void V3_相手のいない住民層で全員分を数えない(bool withPartner)
    {
        var w = M.NewWorld();
        var c = w.Coef;
        var rs = new RootSupply(w);
        foreach (var r in w.Regions) r.SlotsPlaced = false;
        foreach (var r in w.Regions)
        {
            foreach (var b in r.Producers)
            {
                int lp = b.LaborPopIndex;
                if (!FactoryEquipment.Eligible(b) || b.Bankrupt || b.RecipeName == Simulation.HouseholdRecipeName || FactoryEquipment.SeatUnits(b, c, r.SlotsPlaced)) continue;
                if (lp < 0 || lp >= r.Pops.Count || r.Pops.Count < 2 || !(r.Pops[lp].Size > 1.0) || !(Discovery.Gate(r, b) > 0) || !rs.Of(b) || Catalog.IsLaborGood(b.GoodId)) continue;
                if (!ReferenceEquals(World.FindFactory(r, b.GoodId), b)) continue;
                var cp = r.Producers.FirstOrDefault(q => !ReferenceEquals(q, b) && q.LaborPopIndex == lp && q.GoodId != b.GoodId && !q.Bankrupt && q.GoodId >= 0 && q.GoodId < r.Markets.Length
                                                         && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, r.SlotsPlaced));
                if (withPartner && cp is null) continue;
                int other = lp == 0 ? 1 : 0;
                foreach (var q in r.Producers) if (q.LaborPopIndex == lp && !ReferenceEquals(q, b) && !(withPartner && ReferenceEquals(q, cp))) q.LaborPopIndex = other;   // 他の作り手を別の POP へ
                b.LaborWeight = 1.0;
                if (withPartner) { cp!.LaborWeight = 0.0; cp.Scale = 2.0; }
                b.Scale = 0.0; b.BuiltScale = 0.0; b.MothballFrac = default; b.SubsidyRate = default; b.StateTarget = World.StateUnits(b, c, r.SlotsPlaced); b.SmoothedMargin = 0.5;
                b.LastCost = 0.0; b.LastRevenue = 0.0; b.MarginalCost = 0.0;
                foreach (var g in Enumerable.Range(0, r.Markets.Length)) if (g != b.GoodId) r.Markets[g].Price = 0.0;
                Assert.Equal(0.0, EconomyStep.MineralSelfCost(b, r, c, w) + EconomyStep.InputCostPerUnit(b, r, r, c));
                double rp = Catalog.RefPrices[b.GoodId] * Math.Max(r.PriceLevel, 1e-9);
                r.Markets[b.GoodId].Price = 1.2 * rp;
                double h = M.HMonth(w), U = M.UnitPrice(w, r, b.GoodId), n = r.Pops[lp].Size;
                double vb = 3.0 * h * U / n;   // 旧の形（Δf＝1）なら率 2h になる v
                b.HeadsLastMonth = 0.0; b.Capacity = 0.0;
                b.Productivity = vb / (1.2 * rp) / Discovery.Gate(r, b);
                var v = UtilityAgent.FacilityBuildScore(w, r, b);
                Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
                double want = withPartner ? (n * 0.5 * vb - h * U) / U : -h;
                Assert.Equal(want, v.Signal, 9);
                Assert.Equal(withPartner ? 1 : 0, M.Decide(w, b));
                return;
            }
        }
        Assert.Fail("置く前の州の席になる工場（と相手）が無い");
    }

    /// <summary>V4：置く前の州（Eligible・ΔS＝u）の Scale 0 の工場 B と、同じ POP の相手 C（重み 1・Scale 2）の v が B と同じ＝差し引いて ΔV≈0＝率 −h・+1 棟 0（差し引かなければ率 2h）。</summary>
    [Fact]
    public void V4_置く前の州の枝でも差し引く()
    {
        var w = M.NewWorld();
        var c = w.Coef;
        var rs = new RootSupply(w);
        foreach (var r in w.Regions) r.SlotsPlaced = false;
        foreach (var r in w.Regions)
        {
            foreach (var b in r.Producers)
            {
                int lp = b.LaborPopIndex;
                if (!FactoryEquipment.Eligible(b) || b.Bankrupt || b.RecipeName == Simulation.HouseholdRecipeName || FactoryEquipment.SeatUnits(b, c, r.SlotsPlaced)) continue;
                if (lp < 0 || lp >= r.Pops.Count || !(r.Pops[lp].Size > 1.0) || !(Discovery.Gate(r, b) > 0) || !rs.Of(b) || Catalog.IsLaborGood(b.GoodId)) continue;
                if (!ReferenceEquals(World.FindFactory(r, b.GoodId), b)) continue;
                foreach (var cp in r.Producers)
                {
                    if (ReferenceEquals(cp, b) || cp.LaborPopIndex != lp || cp.GoodId == b.GoodId || cp.Bankrupt || cp.GoodId < 0 || cp.GoodId >= r.Markets.Length
                        || Catalog.IsLaborGood(cp.GoodId) || FactoryEquipment.SeatUnits(cp, c, r.SlotsPlaced) || b.Inputs.Any(i => i.GoodId == cp.GoodId) || cp.Inputs.Any(i => i.GoodId == b.GoodId)) continue;
                    foreach (var q in r.Producers) if (q.LaborPopIndex == lp) q.LaborWeight = 0.0;
                    b.LaborWeight = 1.0; cp.LaborWeight = 1.0; cp.Scale = 2.0;
                    b.Scale = 0.0; b.BuiltScale = 0.0; b.MothballFrac = default; b.SubsidyRate = default; b.StateTarget = World.StateUnits(b, c, r.SlotsPlaced); b.SmoothedMargin = 0.5;
                    b.LastCost = 0.0; b.LastRevenue = 0.0; b.MarginalCost = 0.0;
                    foreach (var g in Enumerable.Range(0, r.Markets.Length)) if (g != b.GoodId) r.Markets[g].Price = 0.0;
                    if (EconomyStep.MineralSelfCost(b, r, c, w) + EconomyStep.InputCostPerUnit(b, r, r, c) != 0.0) continue;
                    double rp = Catalog.RefPrices[b.GoodId] * Math.Max(r.PriceLevel, 1e-9);
                    r.Markets[b.GoodId].Price = 1.2 * rp;
                    r.Markets[cp.GoodId].Price = 1.2 * Catalog.RefPrices[cp.GoodId] * Math.Max(r.PriceLevel, 1e-9);
                    double h = M.HMonth(w), U = M.UnitPrice(w, r, b.GoodId), u = FactoryEquipment.UnitSeats(b, c, r.SlotsPlaced), n = r.Pops[lp].Size;
                    double df = u / (2.0 + u);
                    double vb = 3.0 * h * U / (n * df);
                    if (!SetValue(w, r, b, cp, vb)) continue;
                    b.HeadsLastMonth = 0.0; b.Capacity = 0.0;
                    b.Productivity = vb / (1.2 * rp) / Discovery.Gate(r, b);
                    var v = UtilityAgent.FacilityBuildScore(w, r, b);
                    Assert.True(v.Excess > 0.05, "前提：値段の比は門を通る " + v.Excess);
                    Assert.Equal(-h, v.Signal, 9);
                    Assert.Equal(0, M.Decide(w, b));
                    return;
                }
            }
        }
        Assert.Fail("置く前の州の席になる工場と v を置ける相手が無い");
    }
}

/// <summary>(1980) c284nv R1：計器 nsrate_s の行が同じ盤面で旧の率（差し引きなし＝2h）と新の率（差し引く＝−h）を書く（V1 の盤面・表を選んで DecideQuarter）。</summary>
[Collection("Instruments")]
public class StateBuildNetValueInstrumentTests
{
    [Fact]
    public void R1_計器の行が旧と新の率を書く()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_nsr_" + Guid.NewGuid().ToString("N"));
        var bd = M.Board(2.7, 2.7);
        var (w, rg, b) = (bd.W, bd.Rg, bd.B);
        var c = w.Coef;
        double ds = Math.Min(Math.Max(c.ScaleFloor, 2.7 + c.FactoryBuildScale), c.ScaleMax) - 2.7;
        double h = M.HMonth(w), U = M.UnitPrice(w, rg, b.GoodId), n = rg.Pops[b.LaborPopIndex].Size;
        double df = (2.7 + ds) / (4.7 + ds) - 2.7 / 4.7;
        double vb = 3.0 * h * U / (n * df * M.Rk(w));
        b.Productivity = 1.0; b.HeadsLastMonth = 50.0; b.Capacity = vb / rg.Markets[b.GoodId].Price * 50.0;
        Assert.True(StateBuildNetValueTests.SetValue(w, rg, b, bd.C, vb), "前提：相手 C の v を置ける");
        try
        {
            Instruments.SelectTables("nsrate_s"); Instruments.Configure(dir, "*");
            M.Decide(w, b);
            Assert.True(Instruments.NsrateRows.TryGetValue(w, out var rows) && rows.Count > 0, "表を選ぶと行が溜まる");
            var head = Instruments.NsrateHeaderText.Split('\t').Skip(1).ToList();   // 溜めた行は四半期の列の前
            string gname = Catalog.Goods[b.GoodId].Name, ri = w.Regions.IndexOf(rg).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var row = rows!.Select(x => x.Split('\t')).Single(x => x[head.IndexOf("region")] == ri && x[head.IndexOf("good")] == gname);
            double Col(string k) => double.Parse(row[head.IndexOf(k)], System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(2.0 * h, Col("oldRate"), 9);
            Assert.Equal(-h, Col("newRate"), 9);
            Assert.Equal(vb, Col("vBar"), 6);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
