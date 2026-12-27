using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1953) c278fb 線 3〈1 棟の大きさと端数の席〉の機構の番人（事前登録 measurements/m1953_20261216_prereg_fb.txt の T1〜T5）。
/// 1 棟＝満額の 1 回の席 u（追記 3 で N を u に替えた）・1 回の国営の建設は k＝min(不足, u)・工賃と材料は満額の ρ＝k÷u 倍・完成の席は k・半棟の閾値なし・
/// SP の待ちは点数×max(0, 1−不足÷u)・+1 棟は今の目標か棟の大きい方から・払い下げは余り min(−g, u)・合わせ直しは (1957) で切り捨て（端数を建ても売りもしない・接収も同じ切り捨て＝下限 1 は (1961) で消えた）。盤面は試験の中で置き、期待は試験が自分の式（費用×素材の割合÷工期・席の比）で数える。
/// 突然変異 μ1〜μ7 は measurements/m1953_20261216/mutation.txt。</summary>
public class StateFractionalBuildTests
{
    /// <summary>着工できる置き済みの州の国営の工場を 1 つ選び、国庫を満たす（StateSeatGapTests の盤面と同じ選び方）。</summary>
    private static (World w, Region r, int ri, Producer p, double u, double n) Pick(Simulation? given = null)
    {
        var sim = given ?? FactorySlotLinkTests.Make(); var w = sim.World;
        if (given is null) sim.Run(1);
        foreach (var r in w.Regions.Where(x => x.SlotsPlaced))
        {
            int ri = w.Regions.IndexOf(r);
            if (World.ConstructionAfford(r, w.Coef) < 0.15) continue;
            foreach (var p in r.Producers.Where(p => FactoryEquipment.Eligible(p) && p.Scale > 0 && !p.Bankrupt && p.ConstructionLeft <= 0 && Discovery.Gate(r, p) > 0).ToList())
            {
                if (!ReferenceEquals(World.FindFactory(r, p.GoodId), p)) continue;
                w.SetTreasuryRaw(1e9);
                var c = w.Coef;
                // 満額の 1 回の席 u＝材料の束÷B（試験の式：素材の割合×費用÷束の参照の費用÷席 1 つの束の数）
                double u = c.FactoryMaterialFrac.Value * Catalog.FactorySpec(p.GoodId).Cost / EconomyStep.BundleRef(c) / FactoryEquipment.SlotBundleCount(c);
                Assert.True(u > 1e-6, "1 棟の満額の席 " + u);
                return (w, r, ri, p, u, u);   // 1 棟の n＝u
            }
        }
        throw new Xunit.Sdk.XunitException("着工できる州と財が無い");
    }

    /// <summary>満額の日ごとの工賃（試験の式＝(1−素材の割合)×費用÷工期の日数）。</summary>
    private static double FullPay(Producer p, Coefficients c)
    {
        var fs = Catalog.FactorySpec(p.GoodId);
        return (1.0 - c.FactoryMaterialFrac.Value) * fs.Cost / (Math.Max(1, fs.Quarters) * (double)Calendar.DaysPerQuarter);
    }

    /// <summary>満額の月の材料の費用（試験の式＝素材の割合×費用÷工期の月数÷束の参照×建設の進み×今の束の費用）。</summary>
    private static double FullMaterial(Region r, Producer p, Coefficients c)
    {
        var fs = Catalog.FactorySpec(p.GoodId);
        double cpuRef = EconomyStep.BundleRef(c), cpuNow = EconomyStep.BundleCost(r, c);
        return c.FactoryMaterialFrac.Value * fs.Cost / Math.Max(1.0, fs.Quarters * (double)Calendar.MonthsPerQuarter) / cpuRef * c.FactoryBuildAfford(cpuNow, cpuRef) * cpuNow;
    }

    private static void Finish(World w, Producer p)
    {
        Assert.True(p.ConstructionLeft > 0, "着工していない");
        p.ConstructionLeft = 1e-12;   // 盤面：工事の残りを 1 日で終わる量に置く（進み方の式は読まない）
        w.StepConstruction(1);
        Assert.True(p.ConstructionLeft <= 0, "工事が完成していない");
    }

    /// <summary>T1：目標 2 棟・国営の席 2N−f の工場は、次の着工で f だけ建てる＝工賃と材料が満額の f÷u 倍・完成で席が f 増える（μ1・μ2・μ3 で赤）。</summary>
    [Fact]
    public void T1_端数の不足は端数だけ建て_工賃と材料は席の比で縮む()
    {
        var (w, r, _, p, u, n) = Pick();
        double f = 0.3 * n;
        p.BuiltScale = 2 * n - f; p.Scale = p.BuiltScale + 1.0; p.StateTarget = 2;
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft > 0, "不足 f の工場が着工しない");
        double rho = f / u;
        Assert.Equal(FullPay(p, w.Coef) * rho, p.ConstructionPayPerDay, 6);
        double mat = World.ConstructionMaterialPerMonth(r, p, w.Coef);
        Assert.True(Math.Abs(mat / (FullMaterial(r, p, w.Coef) * rho) - 1.0) < 1e-9, $"材料の月の費用 {mat} 期待 {FullMaterial(r, p, w.Coef) * rho}");
        double before = p.BuiltScale;
        Finish(w, p);
        Assert.True(Math.Abs((p.BuiltScale - before) / f - 1.0) < 1e-9, $"完成の席 {p.BuiltScale - before} 期待 {f}");
        Assert.Equal(2, p.StateTarget);
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "目標の席に届いた後にまた建てた");
    }

    /// <summary>T1E：E の材料の需要（AccumulateFactoryBuild）も工事の ρ 倍。同じ盤面の 3 つの世界（ρ＝1・ρ＝0.25・工事なし）の建設の束の最初の財の需要の差の比が 0.25（μ4 で赤）。</summary>
    [Fact]
    public void T1E_材料の需要は工事の比で縮む()
    {
        var sims = new[] { FactorySlotLinkTests.Make(), FactorySlotLinkTests.Make(), FactorySlotLinkTests.Make() };
        foreach (var s in sims) s.Run(1);
        var picks = sims.Select(s => Pick(s)).ToArray();
        Assert.True(picks.All(x => x.ri == picks[0].ri && x.p.GoodId == picks[0].p.GoodId), "前提：3 つの世界で同じ州と財");
        double[] rhos = [1.0, 0.25];
        for (int i = 0; i < 2; i++)
        {
            var (w, _, _, p, _, _) = picks[i];
            p.ConstructionLeft = Catalog.FactorySpec(p.GoodId).Quarters * (double)Calendar.DaysPerQuarter;
            p.ConstructionPayPerDay = FullPay(p, w.Coef) * rhos[i];
        }
        foreach (var x in picks) EconomyStep.Run(x.r, x.w.Coef);
        int g0 = EconomyStep.BundleOf(picks[0].r, picks[0].w.Coef).G0;
        double d1 = picks[0].r.Markets[g0].LastDemand - picks[2].r.Markets[g0].LastDemand;
        double d2 = picks[1].r.Markets[g0].LastDemand - picks[2].r.Markets[g0].LastDemand;
        Assert.True(d1 > 1e-9, "前提：工事の材料の需要が立つ " + d1);
        Assert.True(Math.Abs(d2 / d1 - 0.25) < 1e-6, $"ρ＝0.25 の需要の差の比 {d2 / d1}");
    }

    /// <summary>T2：傷みで不足が少し正（0.1 棟）の財 A も、AI の +1 棟の候補に点数×(1−0.1) で残る（待ちのある財を外す旧の形＝μ5 で赤）。</summary>
    [Fact]
    public void T2_不足が少し正の財も点数の比例で候補に残る() => PendBoard(0.1, 1.2);

    /// <summary>T2b：不足 0.6 棟（棟の四捨五入は 0＝目標−1）の財 A が選ばれたら、目標は実際に 1 上がる（今の目標から上げる・棟から +1 の旧の形は目標が動かない空振りで赤）。</summary>
    [Fact]
    public void T2b_待ちの端数の帯でも選んだら目標が1上がる() => PendBoard(0.6, 1.02);

    private static void PendBoard(double pend, double priceB)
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
            foreach (var p in r.Producers) { p.ConstructionLeft = 0; p.BuiltScale = 0; p.StateTarget = 0; }
        }
        Region? rg = null; Producer? a = null, b = null;
        foreach (var r in w.Regions)
        {
            var ok = r.Producers.Where(p => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt
                && Discovery.Gate(r, p) > 0 && ReferenceEquals(World.FindFactory(r, p.GoodId), p)).ToList();
            if (ok.Count < 2) continue;
            rg = r; a = ok[0]; b = ok.First(p => p.GoodId != a.GoodId);
            break;
        }
        Assert.True(rg is not null && a is not null && b is not null, "着工できる財を 2 つ持つ州が無い");
        foreach (var p in rg!.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
        double n = FactoryEquipment.UnitSeats(a!, w.Coef, true);   // 1 棟＝満額の 1 回の席 u
        a.Scale = n; a.Capacity = n; a.Output = n; a.BuiltScale = (1 - pend) * n; a.StateTarget = 1;   // 傷みで pend 棟の不足（工事中でない）
        b!.Scale = 4.0; b.Capacity = 4.0; b.Output = 4.0;
        a.SmoothedMargin = 0.5; b.SmoothedMargin = 0.5;
        rg.Markets[a.GoodId].Price = 4.0 * Catalog.RefPrices[a.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
        rg.Markets[b.GoodId].Price = priceB * Catalog.RefPrices[b.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
        StateBuildSignalTests.ProfitAsPrice(w, rg, a); StateBuildSignalTests.ProfitAsPrice(w, rg, b);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す
        double sA = UtilityAgent.FacilityBuildScore(w, rg, a).Score, sB = UtilityAgent.FacilityBuildScore(w, rg, b).Score;
        Assert.True(double.IsFinite(sA) && double.IsFinite(sB) && sB > 0 && (1 - pend) * sA > sB, $"前提：A×(1−待ち) {(1 - pend) * sA} > B {sB} > 0");
        int a0 = a.StateTarget, b0 = b.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        Assert.Equal(1, a.StateTarget - a0);   // 不足 pend 棟の A が +1 棟に選ばれ、目標が実際に 1 上がる
        Assert.Equal(0, b.StateTarget - b0);
    }

    /// <summary>T3：目標 1・国営の席 0.9N（端数 0.1 棟＜半棟）の工場は建て直しに入り、0.1N だけ建てて N に戻る（半棟の閾値を戻す μ6 で赤）。</summary>
    [Fact]
    public void T3_半棟に満たない端数も建て直す()
    {
        var (w, r, _, p, u, n) = Pick();
        p.BuiltScale = 0.9 * n; p.Scale = p.BuiltScale + 1.0; p.StateTarget = 1;
        Assert.Equal(1, w.StateUnitsOf(p, r));   // 棟の数え（四捨五入）は 1＝目標と同じでも、席の差で建てる
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft > 0, "端数 0.1 棟の工場が建て直しに入らない");
        Assert.Equal(FullPay(p, w.Coef) * (0.1 * n / u), p.ConstructionPayPerDay, 6);
        Finish(w, p);
        Assert.True(Math.Abs(p.BuiltScale / n - 1.0) < 1e-9, "完成の後の国営の席（棟）" + p.BuiltScale / n);
    }

    /// <summary>T4：目標 1・国営の席 2.3N の工場の払い下げは持ち過ぎ 1.3N のうち 1 棟 N を売る。お金（国庫＋資本家の貯え）と席（国営の減り＝売った席・Scale は不変）が保存され、
    /// 値段は丸ごとの値段×1÷2.3。残る 1.3N（1 棟に満たない持ち過ぎ）は次の月も売らない。(1957) c279fb ㉜ の改めで書き換えた（旧：1.3N の 0.3N を売る＝1 棟に満たない持ち過ぎの売り）。</summary>
    [Fact]
    public void T4_持ち過ぎの払い下げは1棟でお金と席を保存し_値段は売る席の比()
    {
        var (w, r, _, p, _, n) = Pick();
        Assert.True(r.InvestorPopIndex >= 0, "前提：資本家がいる");
        p.BuiltScale = 2.3 * n; p.Scale = 2.3 * n + 10.0; p.StateTarget = 1;
        p.LastRevenue = 200; p.LastCost = 100; p.SmoothedMargin = 0.2;
        r.NationalizedMask = 0;
        var inv = r.Pops[r.InvestorPopIndex];
        inv.SetSavings(1e9);
        inv.Militancy = 0;
        var (ok, price, why) = w.CanSellFactory(w.Regions.IndexOf(r), p.GoodId);
        Assert.True(ok, "前提：売れる " + why);
        double whole = Calendar.PerMonthToPerYear(100.0) * w.Coef.SoeSaleYears * World.StateProfitShare(p);   // 持分を丸ごと売る時の値段（試験の式）
        Assert.True(Math.Abs(price / (whole * 1.0 / 2.3) - 1.0) < 1e-9, $"値段 {price} 期待 {whole * 1.0 / 2.3}");
        double money0 = w.Treasury.Value + inv.Savings.Value, scale0 = p.Scale;
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(Math.Abs(p.BuiltScale / n - 1.3) < 1e-9, "売った後の国営の席（棟）" + p.BuiltScale / n);
        Assert.Equal(scale0, p.Scale);
        Assert.True(Math.Abs(w.Treasury.Value + inv.Savings.Value - money0) <= 1e-6 * money0, "払い下げでお金が湧くか消えた");
        Assert.True(Math.Abs(inv.Savings.Value - (1e9 - price)) <= 1e-6, "資本家の払い " + (1e9 - inv.Savings.Value));
        double b1 = p.BuiltScale;
        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(b1, p.BuiltScale);   // 1 棟に満たない持ち過ぎ（0.3N）は売らない
    }

    /// <summary>T5：全ての財で満額の 1 回の席 u が正（UnitSeats の u≦0 の代わりの枝を消した前提）。</summary>
    [Fact]
    public void T5_全ての財で満額の席が正()
    {
        var c = new Coefficients();
        foreach (var g in Catalog.Goods)
        {
            double cost = Catalog.FactorySpec(g.Id).Cost;
            Assert.True(cost > 0, g.Name + " の建設費が 0");
            Assert.True(FactoryEquipment.SeatsOfBundles(new Producer { GoodId = g.Id }, c, c.FactoryMaterialFrac.Value * cost / EconomyStep.BundleRef(c)) > 1e-9, g.Name + " の満額の席が 0");
        }
    }

    /// <summary>T6：発見の門が閉じた工場（目標 2・国営の持分 1.4 棟）は、目標を切り捨ての棟（1）に合わせ直し＝待ちが残らない。次の月も端数を建ても売りもしない。
    /// (1957) c279fb ㉜ の改めで書き換えた（旧：覆う棟 2＝不足 0.6 棟が待ちに残る）。</summary>
    [Fact]
    public void T6_門が閉じた合わせ直しで端数を売らない()
    {
        var (w, r, _, p, u, _) = Pick();
        p.BuiltScale = 1.4 * u; p.Scale = p.BuiltScale + 1.0; p.StateTarget = 2;
        p.SiteRow = 0; p.SiteFound = false;   // 盤面：発見の門を閉じる
        Assert.True(!(Discovery.Gate(r, p) > 0), "前提：門が閉じている");
        double built0 = p.BuiltScale;
        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(1, p.StateTarget);
        Assert.True(w.StateUnitsOf(p, r) >= p.StateTarget, "門が閉じた後も待ち（目標＞棟）が残る");
        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(built0, p.BuiltScale);
        Assert.True(p.ConstructionLeft <= 0, "門が閉じたのに着工した");
    }

    /// <summary>T7：完成と払い下げの足し引きの丸め（相対 1e-12）の不足は 0 と読む＝満額の工期の小さな着工が起きない（丸めの守りを外す μ10 で赤）。</summary>
    [Fact]
    public void T7_丸めの残りでは着工しない()
    {
        var (w, _, _, p, u, _) = Pick();
        p.BuiltScale = 2 * u * (1 - 1e-12); p.Scale = p.BuiltScale + 1.0; p.StateTarget = 2;
        Assert.True(2 * u - p.BuiltScale > 0, "前提：不足がわずかに正");
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "丸めの残りで着工した");
    }
}
