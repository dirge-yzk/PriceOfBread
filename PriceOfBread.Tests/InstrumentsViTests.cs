using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1619) 線 c187vi：vb の計器の番人。事前登録 measurements/m1619_20261204_prereg_vi.txt の VI1〜VI3。盤面は試験の中で置く。
/// VI1＝fslot_s の occEngine がエンジンの集合（倒産と門の閉じた工場を除く）の自前の式と一致し、紙の headsSum÷scaleSum（Eligible だけ）と違う。
/// VI2＝旗 1 で埋まりの低い工場と高い工場を置いた州：旧の選びと新の選びが違い pickDiff が正。VI3＝旗 0 の同じ盤面で pickDiff が 0。
/// 突然変異 μ1〜μ3 は measurements/m1619_20261204/mutation.txt。</summary>
[Collection("Instruments")]
public class InstrumentsViTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    private static void Seat(Producer p, double seats, double fill) { p.Scale = seats; p.Capacity = seats; p.Output = seats * fill; p.HeadsLastMonth = seats * fill; }
    private static string TmpDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_vi_" + Guid.NewGuid().ToString("N"));
    private static double Cell(string[] c, string name) => double.Parse(c[Array.IndexOf(Instruments.FslotHeaderText.Split('\t'), name) - 5], System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void VI1_occEngineは倒産と門の閉じた工場を除くエンジンの集合で数える()
    {
        var w = new Simulation(Fr(41), new NullAgent()).World;
        foreach (var r in w.Regions)
        {
            var cand = r.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt).Take(3).ToList();
            var closed = r.Producers.FirstOrDefault(p => FactoryEquipment.Eligible(p) && !(Discovery.Gate(r, p) > 0) && !cand.Contains(p));
            if (cand.Count < 3 || closed is null) continue;
            foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.Capacity = 0; p.Output = 0; p.HeadsLastMonth = 0; }
            Seat(cand[0], 4.0, 1.0); Seat(cand[1], 4.0, 0.25);
            Seat(cand[2], 4.0, 1.0); cand[2].Bankrupt = true;   // 倒産した工場（紙は足す・エンジンは除く）
            Seat(closed, 4.0, 1.0);                              // 門の閉じた工場
            double own = (4.0 * 1.0 + 4.0 * 0.25) / 8.0;         // 試験の自前の式＝倒産と門の閉じた工場を除く Σ頭数÷Σ席
            var c = Instruments.FslotCells(w, r);
            Assert.Equal(own, Cell(c, "occEngine"), 12);
            double paper = Cell(c, "headsSum") / Cell(c, "scaleSum");   // 紙の o＝Eligible だけ（倒産と門を含む）
            Assert.Equal(13.0 / 16.0, paper, 12);
            Assert.NotEqual(own, paper, 6);
            return;
        }
        throw new Xunit.Sdk.XunitException("門の閉じた適格な工場と開いた 3 つが揃う州が無い");
    }

    private static bool Buildable(Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(rg, p) > 0;
    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    /// <summary>BuildSeesVacancyTests.V5 と同じ盤面（同じ財に 2 つの製法・棟が載る個体は埋まり 0.05・競う財は埋まり 1）で AI に 1 回決めさせ、aib_s の比べを読む。</summary>
    private static (int Regions, int Diff, int Old, int New) Run()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[2].World;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1e7); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        w.SetTreasuryRaw(1e12); w.FiscalFundingRatio = new Share(1.0);
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
            for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++)
            { r.Markets[g].Price = 0.5 * Catalog.RefPrices[g] * Math.Max(r.PriceLevel, 1e-9); r.Markets[g].LastRation = new Share(1.0); }
        foreach (var r in w.Regions) { r.SlotsPlaced = true; foreach (var p in r.Producers) p.StateTarget = World.StateUnits(p, w.Coef, true); }
        Region? rg = null; Producer? T = null, N = null, H = null;
        foreach (var r in w.Regions)
        {
            var ok = r.Producers.Where(p => Buildable(r, p)).ToList();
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
        Seat(T, 4.0, 0.05); Seat(N!, 0.0, 0.0); Seat(H!, 4.0, 1.0);
        T.SmoothedMargin = 0.5; N!.SmoothedMargin = 0.5; H.SmoothedMargin = 0.5;
        StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す（席が正の個体だけ）
        N.Bankrupt = true;   // 同じ財のもう一方の製法は候補から外す（旧の選びが絞りの前の別の個体で埋まりを避けないように＝旧の点数を掛けると旧の選びが動く盤面）
        bool on0 = Instruments.On;
        string dir = TmpDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("aib_s");
            new UtilityAgent().DecideQuarter(w);
            var res = Instruments.AibPickOf(w);
            return (res.Regions, res.Diff, res.OldOutside, res.NewOutside);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on0; }
    }

    [Fact]
    public void VI2_埋まりの低い工場と高い工場で旧の選びと新の選びが違う()
    {
        var r = Run();
        Assert.True(r.Regions >= 1, "選びの出た州が無い");
        Assert.True(r.Diff >= 1, $"旧の選びと新の選びが違う州が無い（regions {r.Regions} diff {r.Diff}）");
    }

    private static World Ai4World()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[2].World;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1e7); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        w.SetTreasuryRaw(1e12); w.FiscalFundingRatio = new Share(1.0);
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
            for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++)
            { r.Markets[g].Price = 0.5 * Catalog.RefPrices[g] * Math.Max(r.PriceLevel, 1e-9); r.Markets[g].LastRation = new Share(1.0); }
        foreach (var r in w.Regions) { r.SlotsPlaced = true; foreach (var p in r.Producers) p.StateTarget = World.StateUnits(p, w.Coef, true); }
        return w;
    }

    private static (int Regions, int Diff, int Old, int New) Decide(World w)
    {
        bool on0 = Instruments.On;
        string dir = TmpDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("aib_s");
            new UtilityAgent().DecideQuarter(w);
            var res = Instruments.AibPickOf(w);
            return (res.Regions, res.Diff, res.OldOutside, res.NewOutside);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on0; }
    }

    /// <summary>(1622) 線 c188vt：VI4＝器の外（RGO・Eligible でない）の個体を産出＝能力（埋まり 1）で置く。
    /// (1985) c285fo 作り直し：旧の選び＝埋まりを掛けた旧の規則（器の内の埋まり 0.05 の T は 2×0.05＝0.1）＝器の外の R（点数 1）・新の選び＝埋まりを掛けない（T は 2）＝器の内の T。
    /// oldOutside＝1・newOutside＝0 をリテラルで読む＝AiBuildPick の Out（FindFactory が無いか Eligible でない）と、旧と新の取り違えを見張る。μ1〈本線の掛けを戻す〉で新も R＝diff 0＝赤。</summary>
    [Fact]
    public void VI4_旧の選びは器の外で新の選びは器の内_器の外を数える()
    {
        var w = Ai4World();
        Region? rg = null; Producer? T = null, R = null;
        foreach (var r in w.Regions)
        {
            var t = r.Producers.FirstOrDefault(p => Buildable(r, p) && ReferenceEquals(World.FindFactory(r, p.GoodId), p));
            var o = r.Producers.FirstOrDefault(p => p.IsRgo && !p.Bankrupt && p.ConstructionLeft <= 0 && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < r.Markets.Length
                && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(r, p) > 0 && ReferenceEquals(World.FindFactory(r, p.GoodId), p) && t is not null && p.GoodId != t.GoodId);
            if (t is null || o is null) continue;
            rg = r; T = t; R = o; break;
        }
        Assert.True(rg is not null, "器の内の個体と器の外の個体が揃う州が無い");
        Assert.False(FactoryEquipment.Eligible(R!));
        foreach (var p in rg!.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; p.HeadsLastMonth = 0; }
        Price(rg, T!.GoodId, 3.0); Price(rg, R!.GoodId, 2.0);
        Seat(T, 4.0, 0.05); Seat(R, 4.0, 1.0);
        T.SmoothedMargin = 0.5; R.SmoothedMargin = 0.5;
        StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す（器の外の R は席の当量で）
        // (1980) c284nv 新の規則（同じ住民層の相手の減りを引く）では住民層 1 の器の外の約 25 個を全て同時に正の率へ置く連立が解けない（移し替えの和は 0）
        // ＝R だけを他の個体を盤面のまま率 h×(2−1)（点数 1）へ置き直す（事前登録 m1980 §13・Assert は変えない）。
        StateBuildSignalTests.SteerNonSeat(w, rg, R, w.GovBondRatePerYear.Value / 12.0 * (2.0 - 1.0));
        var vT = UtilityAgent.FacilityBuildScore(w, rg, T); var vR = UtilityAgent.FacilityBuildScore(w, rg, R);
        Assert.True(vT.Score > vR.Score && vT.Score * 0.05 < vR.Score, $"盤面の前提：T の点数＞R・T×埋まり 0.05（旧の規則）＜R（R {vR.Score} T {vT.Score}）");
        var r4 = Decide(w);
        Assert.Equal(1, r4.Regions);
        Assert.Equal(1, r4.Diff);
        Assert.Equal(1, r4.Old);
        Assert.Equal(0, r4.New);
    }
}
