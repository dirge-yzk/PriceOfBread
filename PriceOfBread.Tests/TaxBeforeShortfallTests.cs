using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>fx/taxrep 甲：AI は、払えなくなる前（次の決めまでの 3 か月に、国庫＋歳入が請求に足りなくなる時）に専売を 1 段上げる。
/// 盤＝フランスとイギリスの 2 国。フランスの請求の項を全て 0 に消してから、手で置いた数だけを載せる。期待は手の数（国庫＋3×歳入−3×月の請求−四半期の請求）。
/// 突然変異は measurements/taxrep_20261230_mut.tsv。</summary>
public class TaxBeforeShortfallTests
{
    private const int Tier0 = 2;

    /// <summary>請求の無いフランス。国の備えの線（5 か月分）は巨大に置く＝段を下げる枝へは入らない。</summary>
    private static (MultiNationSim sim, World w) Board(double treasury, double revenue, double adminClaim, double rate = 1.0)
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(new[] { "フランス", "イギリス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        Clear(w);
        Assert.Equal(0.0, Fiscal.MonthClaims(w, 1, 1, true, w.PortThroughputTotal()));   // 前提：載せる前の請求は 0
        w.SetTreasuryRaw(treasury); w.LastRevenuePerMonth = new MoneyPerMonth(revenue);
        w.FiscalFundingRatio = new Share(rate);
        w.Regions[0].AdminBudget = adminClaim * rate;   // 決算は州の予算に支払い率を掛けて残す
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1e12);
        w.SetStateMonopolyTier(Tier0);
        Assert.Equal(Tier0, w.StateMonopolyTier);
        Assert.False(w.AtWarNow, "前提が崩れた：平時でない");
        Assert.True(Fiscal.BorrowGateOpen(w, w.Coef), "前提が崩れた：借りの門が閉じている");
        return (sim, w);
    }

    private static void Clear(World w)
    {
        w.LastInterestPerMonth = default; w.LastWelfareCostPerMonth = default; w.LastPensionCostPerMonth = default; w.LastColonialUpkeepPerMonth = default;
        w.LastTributeOutPerQuarter = 0; w.RecruitBudget = 0;
        foreach (var r in w.Regions)
        {
            r.MilitaryBudget = r.NavalBudget = r.AdminBudget = r.InfraBudget = r.SoldierPayBudget = 0;
            System.Array.Clear(r.StateSpent);
            foreach (var p in r.Producers) { p.ConstructionLeft = 0; p.LastCost = p.LastRevenue = 0; }
        }
    }

    private static int Decide(World w)
    {
        UtilityAgent.Apply(w, UtilityAgent.Stance.Modernize);   // 教義の段は 1＝今の段 2 より下
        return w.StateMonopolyTier;
    }

    [Theory]
    [InlineData(1000.0, 3)]   // 1,000＋7,500−9,000＝−500 → 上げる
    [InlineData(1600.0, 2)]   // 1,600＋7,500−9,000＝＋100 → 保つ
    public void 次の決めまでに足りなくなる国だけが1段上げる(double treasury, int want)
        => Assert.Equal(want, Decide(Board(treasury, 2500, 3000).w));

    [Fact]
    public void 払えなくなった後と重なっても上がるのは1段だけ()
        => Assert.Equal(Tier0 + 1, Decide(Board(1000, 2500, 3000, rate: .9).w));

    [Fact]
    public void 借りて払えている間も上がる()
    {
        // 国庫 0・歳入 1,200・請求 1,700＝毎月 500 を借りて支払い率は 1
        var (_, w) = Board(0, 1200, 1700);
        Assert.True(Fiscal.BorrowTicket(w.NominalGdpPerMonth.Value, w.Coef) > 500, "前提が崩れた：月の借りの札が足りない分に届かない");
        Assert.Equal(Tier0 + 1, Decide(w));
    }

    [Theory]
    [InlineData(1000.0, true)]
    [InlineData(1600.0, false)]
    public void 支払い率を掛けた後の予算と支出は請求の額へ戻して読む(double treasury, bool want)
    {
        // 行政 2,000 と、先月の義務教育 1,000 の請求。率 .8 の月の後の州には 1,600 と 800 が残る → 月の請求は 3,000
        var (_, w) = Board(treasury, 2500, 2000, rate: .8);
        w.Regions[0].StateSpent[(int)TreasuryCat.Education] = 800;
        Assert.Equal(want, Fiscal.ShortBeforeNextDecision(w));
    }

    [Theory]
    [InlineData(900.0, false)]    // 1,000＋7,500−7,500−900＝＋100
    [InlineData(1100.0, true)]    // 同じで −100
    public void 四半期の請求は1回だけ数える(double tribute, bool want)
    {
        var (_, w) = Board(1000, 2500, 2500);
        w.LastTributeOutPerQuarter = tribute;
        Assert.Equal(want, Fiscal.ShortBeforeNextDecision(w));
    }

    [Theory]
    [InlineData(false, true, 3)]    // 平時・門が開いている → 上げる
    [InlineData(false, false, 3)]   // 平時・門が閉じている → 上げる
    [InlineData(true, true, 2)]     // 戦争中・門が開いている → 借りて払う＝保つ
    [InlineData(true, false, 3)]    // 戦争中・門が閉じている → 上げる
    public void 戦争中は借りの門が開いている間だけ待つ(bool war, bool gate, int want)
    {
        var (sim, w) = Board(1000, 2500, 3000);
        if (war) sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower! });
        if (!gate) w.BorrowCooldownMonths = 12;
        Assert.Equal(war, w.AtWarNow); Assert.Equal(gate, Fiscal.BorrowGateOpen(w, w.Coef));
        Assert.Equal(want, Decide(w));
    }

    [Fact]
    public void 戦争中でも払えなくなった後は上がる()
    {
        var (sim, w) = Board(1000, 2500, 3000, rate: .9);
        sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower! });
        Assert.Equal(Tier0 + 1, Decide(w));
    }

    [Fact]
    public void 数でない値では上げない()
    {
        Assert.False(Fiscal.ShortBeforeNextDecision(Board(double.NaN, 2500, 3000).w));
        var (_, w) = Board(1000, 2500, 3000);
        w.Regions[0].AdminBudget = double.NaN;
        Assert.False(Fiscal.ShortBeforeNextDecision(w));
    }

    /// <summary>請求の 15 の項に 2 の累乗を 1 つずつ置く＝和から、落ちた項と二重の項が読める。</summary>
    [Fact]
    public void 月の請求の和は全ての項を1回ずつ数える()
    {
        var (_, w) = Board(0, 1e6, 0);
        w.LastInterestPerMonth = new MoneyPerMonth(1); w.LastWelfareCostPerMonth = new MoneyPerMonth(2); w.LastPensionCostPerMonth = new MoneyPerMonth(4); w.LastColonialUpkeepPerMonth = new MoneyPerMonth(8);
        w.LastTributeOutPerQuarter = 16; w.RecruitBudget = 32;
        var r = w.Regions[0];
        r.MilitaryBudget = 64; r.NavalBudget = 128; r.AdminBudget = 256; r.InfraBudget = 512; r.SoldierPayBudget = 1024;
        r.StateSpent[(int)TreasuryCat.Education] = 2048; r.StateSpent[(int)TreasuryCat.Welfare] = 4096; r.StateSpent[(int)TreasuryCat.FactoryBuild] = 8192; r.StateSpent[(int)TreasuryCat.Subsidy] = 16384;
        r.StateSpent[(int)TreasuryCat.StateMonopoly] = 65536;   // 請求でない区分は数えない
        Assert.Equal(32767.0, Fiscal.MonthClaims(w, 1, 1, true, 0));
        Assert.Equal(32767.0 - 48, Fiscal.MonthClaims(w, 1, 1, false, 0));            // 締め月でない＝貢納 16 と支度金 32 が抜ける
        Assert.Equal(32767.0 + 1984, Fiscal.MonthClaims(w, 2, 1, true, 0));           // 予算の 5 項（和 1,984）だけが 2 倍
        Assert.Equal(32767.0 + 30720, Fiscal.MonthClaims(w, 1, 2, true, 0));          // 先月の支出の 4 項（和 30,720）だけが 2 倍
        // 工事中の工賃と、国営持分の赤字は、計器の写しと同じ 2 つの関数から来る
        var p = r.Producers[0]; double before = Fiscal.MonthClaims(w, 1, 1, false, 0);
        p.ConstructionLeft = 5; p.ConstructionPayPerDay = 3;
        double wage = 3 * 30 * World.ConstructionAfford(r, w.Coef);
        Assert.True(wage > 0, "前提が崩れた：工賃が 0");
        Assert.Equal(before + wage, Fiscal.MonthClaims(w, 1, 1, false, 0), 6);
    }

    [Fact]
    public void 決めの直前の保存と読み戻しで同じ請求と同じ段()
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(new[] { "フランス", "イギリス" }, OpeningFixture.Named), 1789, _ => new UtilityAgent());
        for (int q = 0; q < 3; q++) sim.StepQuarter();
        using var ms = new System.IO.MemoryStream();
        SaveGame.Save(sim, ms); ms.Position = 0;
        var back = SaveGame.Load(ms);
        for (int i = 0; i < 2; i++)
        {
            World a = sim.Nations[i].World, b = back.Nations[i].World;
            double ca = Fiscal.MonthClaims(a, 1, 1, true, a.PortThroughputTotal());
            Assert.True(ca > 0 && a.Regions.Sum(r => r.AdminBudget) > 0, "前提が崩れた：請求が 0");
            Assert.Equal(ca, Fiscal.MonthClaims(b, 1, 1, true, b.PortThroughputTotal()));
            foreach (var w in new[] { a, b }) w.SetTreasuryRaw(0);
            foreach (var w in new[] { a, b }) w.LastRevenuePerMonth = new MoneyPerMonth(0.5 * ca / 3);   // 足りなくなる側へ置く
            Assert.True(Fiscal.ShortBeforeNextDecision(a));
            Assert.Equal(Decide(a), Decide(b));
        }
    }
}
