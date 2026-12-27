using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1996) c287fi 器の外の 1 棟の限界の率（SelfPlay.NonSeatMarginalRate）の 1 人あたりの付加価値 v が、前の月の投入の充足 LastInputFill を読む
/// （頭数の控えが正の枝＝能力÷頭数×充足×採算×(値段−mc)＝エンジンの産出の目標と同じ 1 人あたりの量）。点数に倍率を掛けない・旗も係数も状態も足さない。
/// 盤面は試験の中で置く（フランスの開幕・値段と能力と頭数と充足を手で置く）。期待は本体の率の関数から作らない（F1 は率の形〈充足について 1 次〉・F2 は試験の中の旧の式の写し）。
/// 事前登録 measurements/m1996_20261217_prereg_fi.txt §6・突然変異 measurements/m1996_20261217/mutation.txt。</summary>
[Collection("Instruments")]
public class NonSeatInputFillTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    private static bool Usable(World w, Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && !Catalog.IsLaborGood(p.GoodId) && Discovery.Gate(rg, p) > 0
           && p.LaborPopIndex >= 0 && p.LaborPopIndex < rg.Pops.Count && new RootSupply(w).Of(p);

    private static double Rate(World w, Region rg, Producer p, double fill)
    {
        p.LastInputFill = fill;
        return UtilityAgent.FacilityBuildScore(w, rg, p).Signal;
    }

    /// <summary>器の外の候補（placed＝置き済みの州の席にならない個体・置く前の州の席になる工場）を 1 つ選び、値段を参照の 2 倍・能力 10・頭数の控え 5 に置く。
    /// 充足 0 と 1 の率が違う（v が率に効く＝同じ POP の相手がいて 1 棟で取り分が動く）最初の個体を返す。</summary>
    private static (World w, Region rg, Producer p) Board(bool placed)
    {
        var w = new Simulation(Fr(47), new NullAgent()).World;
        w.WorldGoodsPrices = null;
        foreach (var rg in w.Regions)
        {
            rg.SlotsPlaced = placed;
            foreach (var p in rg.Producers)
            {
                if (!Usable(w, rg, p) || FactoryEquipment.SeatUnits(p, w.Coef, rg.SlotsPlaced)) continue;
                if (placed == FactoryEquipment.Eligible(p)) continue;   // placed：席にならない個体・置く前：席になる工場
                StateBuildSignalTests.PrepNonSeat(w, rg, p);
                Price(rg, p.GoodId, 2.0);
                p.Capacity = 10.0; p.HeadsLastMonth = 5.0; p.Output = 3.0;
                double r0 = Rate(w, rg, p, 0.0), r1 = Rate(w, rg, p, 1.0);
                if (double.IsFinite(r0) && double.IsFinite(r1) && r1 > r0 + 1e-9 * Math.Abs(r1)) return (w, rg, p);
                p.LastInputFill = 1.0;
            }
        }
        throw new Xunit.Sdk.XunitException("充足で率が動く器の外の候補が無い（placed=" + placed + "）");
    }

    /// <summary>F1：器の外の候補の 1 棟の限界の率は投入の充足で下がり、充足について 1 次（v＝能力÷頭数×充足×採算×(値段−mc) は充足に比例し、相手の減り L は候補の v に依らない）。
    /// 充足 0.3 の率＝r(0)＋0.3×(r(1)−r(0))。μ1〈充足を読まない〉で r(0)＝r(1)（前提の盤面が見つからない＝赤）・μ2〈充足を 2 回掛ける〉で 0.09 倍の側＝赤。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void F1_器の外の率は投入の充足で下がり充足について一次(bool placed)
    {
        var (w, rg, p) = Board(placed);
        double r0 = Rate(w, rg, p, 0.0), r3 = Rate(w, rg, p, 0.3), r1 = Rate(w, rg, p, 1.0);
        Assert.True(r3 < r1, $"足りない方の率が低くない 0.3:{r3} 1:{r1}");
        double want = r0 + 0.3 * (r1 - r0);
        Assert.True(Math.Abs(r3 - want) <= 1e-9 * Math.Max(1.0, Math.Abs(r1 - r0)), $"率が充足について 1 次でない r0 {r0} r0.3 {r3} r1 {r1}（1 次なら {want}）");
    }

    /// <summary>旧の式（dd427ed75 の NonSeatValue と NonSeatMarginalRate の写し＝充足を読まない）。試験の中で書く（本体の関数を期待の出所にしない）。</summary>
    private static double OldV(World w, Region rg, Producer q)
    {
        if (q.Bankrupt || q.GoodId < 0 || q.GoodId >= rg.Markets.Length) return 0.0;
        var c = w.Coef;
        double price = rg.Markets[q.GoodId].Price;
        double mc = EconomyStep.MineralSelfCost(q, rg, c, w) + EconomyStep.InputCostPerUnit(q, rg, rg, c);
        double perHead = q.HeadsLastMonth > 0 ? q.Capacity / q.HeadsLastMonth : q.Productivity * Discovery.Gate(rg, q);
        double v = perHead * EconomyStep.ProfitFactor(q, price, mc, EconomyStep.InputCostPerUnit(q, rg, rg, c), c) * (price - mc);
        return double.IsFinite(v) && v > 0 ? v : 0.0;
    }

    private static double OldRate(World w, Region rg, Producer pr)
    {
        var c = w.Coef;
        double seatP = FactoryEquipment.SlotBundleCount(c) * EconomyStep.BundleCost(rg, c) * (1.0 + c.ConstructionLaborWageFrac);
        double hMonth = Calendar.PerYearToPerMonth(w.GovBondRatePerYear.Value);
        double W = 0, WV = 0, V = 0; int N = 0;
        foreach (var q in rg.Producers)
        {
            if (!(q.LaborPopIndex == pr.LaborPopIndex && !Catalog.IsLaborGood(q.GoodId) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt && FactoryEquipment.Eligible(q)))) continue;
            if (EconomyStep.SleepState(rg, q, c) == 1) continue;
            double wq = q.LaborWeight * q.Scale, vq = OldV(w, rg, q);
            W += wq; WV += wq * vq; V += vq; N++;
        }
        double unitP = FactoryEquipment.SeatsOfBundles(pr, c, c.FactoryMaterialFrac.Value * Catalog.FactorySpec(pr.GoodId).Cost / EconomyStep.BundleRef(c)) * seatP;
        double u = FactoryEquipment.UnitSeats(pr, c, rg.SlotsPlaced);
        double ds = u, s0 = pr.Scale, rk = 1.0;
        if (!FactoryEquipment.Eligible(pr))
        {
            var (_, f1, t0, k) = UtilityAgent.NonSeatScaleTarget(w, rg, pr, u);
            ds = Math.Max(0.0, f1 - t0); s0 = t0;
            rk = k + hMonth > 0 ? k / (k + hMonth) : 0.0;
        }
        double a = pr.LaborWeight * s0, w0 = W + pr.LaborWeight * (s0 - pr.Scale), d = pr.LaborWeight * ds;
        double vB = OldV(w, rg, pr);
        double wvo = WV - pr.LaborWeight * pr.Scale * vB, vo = V - vB;
        const double eps = 1e-9;
        double sh0 = w0 > eps ? a / w0 : 1.0 / N, sh1 = w0 + d > eps ? (a + d) / (w0 + d) : 1.0 / N;
        double lost = (w0 > eps ? wvo / w0 : vo / N) - (w0 + d > eps ? wvo / (w0 + d) : vo / N);
        double dv = rg.Pops[pr.LaborPopIndex].Size * ((sh1 - sh0) * vB - lost) * rk;
        if (!double.IsFinite(dv)) dv = 0.0;
        return (dv - hMonth * unitP) / unitP;
    }

    /// <summary>F2：同じ POP の全ての作り手の充足が 1 の盤面では、率は旧の式（試験の中の写し）とビットで同じ。
    /// 候補の産出を能力×採算と違う値（3）に置く＝μ3〈1 人あたりの量を前の月の産出÷頭数で読む〉で赤。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void F2_充足が1の盤面では旧の式とビットで同じ(bool placed)
    {
        var (w, rg, p) = Board(placed);
        foreach (var q in rg.Producers) q.LastInputFill = 1.0;
        double got = UtilityAgent.FacilityBuildScore(w, rg, p).Signal, old = OldRate(w, rg, p);
        Assert.True(double.IsFinite(old), "前提：旧の式の率が測れない " + old);
        Assert.Equal(BitConverter.DoubleToInt64Bits(old), BitConverter.DoubleToInt64Bits(got));
    }

    /// <summary>F3：席の道（置き済みの州の席の工場・席が正）の率は候補の充足を読まない＝充足は儲けの帳 π（産出＝能力×充足×採算）を通して 1 回だけ効く（2 回目を掛けない＝二重計上しない）。
    /// 儲けの帳を同じに置いたまま充足 1 と 0.3 で率がビットで同じ。μ4〈席の道の率にも充足を掛ける〉で赤。</summary>
    [Fact]
    public void F3_席の道の率は充足を読まず儲けの帳だけで読む()
    {
        var w = new Simulation(Fr(47), new NullAgent()).World;
        w.WorldGoodsPrices = null;
        foreach (var rg in w.Regions)
        {
            rg.SlotsPlaced = true;
            foreach (var f in rg.Producers)
            {
                if (!Usable(w, rg, f) || !FactoryEquipment.Eligible(f) || !FactoryEquipment.SeatUnits(f, w.Coef, true)) continue;
                f.Scale = 4.0; f.LastRevenue = 1000.0; f.LastCost = 200.0;
                double s1 = Rate(w, rg, f, 1.0), s3 = Rate(w, rg, f, 0.3);
                if (!double.IsFinite(s1) || s1 == -Calendar.PerYearToPerMonth(w.GovBondRatePerYear.Value)) continue;
                Assert.Equal(BitConverter.DoubleToInt64Bits(s1), BitConverter.DoubleToInt64Bits(s3));
                return;
            }
        }
        throw new Xunit.Sdk.XunitException("席の道の候補が無い");
    }

    /// <summary>F4：頭数の控えが 0 の器の外の候補（眠り・まだ月を通っていない＝充足がその月に書かれない）は充足を読まない（他の倍率と同じ 1 の近似・新しい場合分けを足さない）。
    /// μ5〈控えが 0 の枝でも充足を掛ける〉で赤。</summary>
    [Fact]
    public void F4_頭数の控えが0の枝は充足を読まない()
    {
        var (w, rg, p) = Board(true);
        p.HeadsLastMonth = 0.0;
        double r1 = Rate(w, rg, p, 1.0), r3 = Rate(w, rg, p, 0.3);
        Assert.True(double.IsFinite(r1), "前提：率が測れない " + r1);
        double h = Calendar.PerYearToPerMonth(w.GovBondRatePerYear.Value);
        Assert.True(Math.Abs(r1 + h) > 1e-12 * h, $"前提：控え 0 の枝で v が率に効かない盤面 {r1}");
        Assert.Equal(BitConverter.DoubleToInt64Bits(r1), BitConverter.DoubleToInt64Bits(r3));
    }

    /// <summary>F5：同じ住民層の相手の投入の充足が下がると、候補の率は上がる（相手の v が下がる＝相手の減りの価値 L が下がる）。候補の充足は 1・相手の頭数の控えは正（相手の充足を読む枝）。
    /// 相手の充足を 0／0.3／1 に置いた率は相手の充足について 1 次（組の WV と V が相手の v の和＝充足に比例）。期待は本体の率から作らず、試験の中の端の 2 点の線形補間で書く。
    /// μ6〈組の足しだけ旧の v（充足を読まない）〉で相手の充足が率に効かない＝赤（F1 は候補自身の充足だけを動かすので緑のまま）。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void F5_相手の充足が下がると候補の率が上がり1次で動く(bool placed)
    {
        var w = new Simulation(Fr(47), new NullAgent()).World;
        w.WorldGoodsPrices = null;
        foreach (var rg in w.Regions)
        {
            rg.SlotsPlaced = placed;
            foreach (var p in rg.Producers)
            {
                if (!Usable(w, rg, p) || FactoryEquipment.SeatUnits(p, w.Coef, rg.SlotsPlaced)) continue;
                if (placed == FactoryEquipment.Eligible(p)) continue;
                StateBuildSignalTests.PrepNonSeat(w, rg, p);
                Price(rg, p.GoodId, 2.0);
                p.Capacity = 10.0; p.HeadsLastMonth = 5.0; p.Output = 3.0;
                int peers = 0;
                foreach (var q in rg.Producers)
                {
                    if (ReferenceEquals(q, p) || q.LaborPopIndex != p.LaborPopIndex || Catalog.IsLaborGood(q.GoodId) || q.Bankrupt
                        || FactoryEquipment.SeatUnits(q, w.Coef, rg.SlotsPlaced) || q.GoodId < 0 || q.GoodId >= rg.Markets.Length || q.Scale <= 0) continue;
                    Price(rg, q.GoodId, 2.0);
                    q.Capacity = 10.0; q.HeadsLastMonth = 5.0; q.Output = 3.0;
                    peers++;
                }
                if (peers == 0) continue;
                double R(double pf)
                {
                    foreach (var q in rg.Producers) if (!ReferenceEquals(q, p) && q.HeadsLastMonth > 0) q.LastInputFill = pf;
                    p.LastInputFill = 1.0;
                    return UtilityAgent.FacilityBuildScore(w, rg, p).Signal;
                }
                double r0 = R(0.0), r3 = R(0.3), r1 = R(1.0);
                if (!double.IsFinite(r0) || !double.IsFinite(r1) || !(r0 > r1 + 1e-9 * Math.Abs(r1))) continue;
                Assert.True(r0 > r3 && r3 > r1, $"相手の充足が下がっても率が上がらない 0:{r0} 0.3:{r3} 1:{r1}");
                double want = r1 + 0.7 * (r0 - r1);
                Assert.True(Math.Abs(r3 - want) <= 1e-9 * Math.Max(1.0, Math.Abs(r0 - r1)), $"率が相手の充足について 1 次でない r0 {r0} r0.3 {r3} r1 {r1}（1 次なら {want}）");
                return;
            }
        }
        throw new Xunit.Sdk.XunitException("相手の充足で率が動く器の外の候補が無い（placed=" + placed + "）");
    }
}
