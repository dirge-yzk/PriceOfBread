using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2413) 甲（枝 fx/taxrep3）：AI は、払えなくなる前（次の決めまでの 3 か月に、国庫＋歳入が請求に足りなくなる時）に専売を 1 段上げる。
/// 盤＝フランスとイギリスの 2 国。フランスの請求の項を全て 0 に消してから、手で置いた数だけを載せる。期待は手の数（国庫＋3×歳入−3×月の請求−四半期の請求）。
/// 突然変異は measurements/m2413_20261230_mut_rep.tsv。</summary>
[Collection("Instruments")]
public class TaxBeforeShortfallTests
{
    private const int Tier0 = 2;

    /// <summary>請求の無いフランス。国の備えの線（5 か月分）は巨大に置く＝段を下げる枝へは入らない。</summary>
    private static (MultiNationSim sim, World w) Board(double treasury, double revenue, double adminClaim, double rate = 1.0)
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(new[] { "フランス", "イギリス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        Clear(w);
        Assert.Equal(0.0, Fiscal.MonthClaims(w, 1, true, w.PortThroughputTotal()));   // 前提：載せる前の請求は 0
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
        w.LastInterestPerMonth = default; w.LastWelfareCostPerMonth = default; w.LastPensionCostPerMonth = default;
        w.LastTributeOutPerQuarter = 0; w.RecruitBudget = 0;
        foreach (var r in w.Regions)
        {
            r.MilitaryBudget = r.NavalBudget = r.AdminBudget = r.InfraBudget = r.SoldierPayBudget = 0; r.CompulsoryEduFunding = r.InsuranceCoverage = 0;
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
    [InlineData(1.0, 1)]   // 先月は全部払えた＝先の読みが決めを変えた
    [InlineData(.9, 0)]    // 先月もう払えていない＝逼迫の枝が上げた決めは数えない
    public void 計器の当たりは先の読みが決めを変えた時だけ(double rate, int want)
    {
        var (_, w) = Board(100, 2500, 3000, rate);
        Assert.True(Fiscal.ShortBeforeNextDecision(w), "前提が崩れた：足りないと読む盤でない");   // 100＋7,500−9,000×率＜0（どちらの率でも）
        bool on = Instruments.On;
        try { Instruments.On = true; Assert.Equal(Tier0 + 1, Decide(w)); Assert.Equal(want, Instruments.MonopolyPushHitOf(w)); }
        finally { Instruments.On = on; }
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

    [Theory]
    [InlineData(0.0, false)]     // 歳入がまだ無い＝比べる物が無い
    [InlineData(-5.0, false)]
    [InlineData(.001, true)]     // 歳入が在れば、わずかでも足りないと読む
    public void 歳入がまだ無い国は足りないと読まない(double revenue, bool want)
    {
        var (_, w) = Board(100, 2500, 3000);
        w.LastRevenuePerMonth = new MoneyPerMonth(revenue);
        Assert.Equal(want, Fiscal.ShortBeforeNextDecision(w));
    }

    /// <summary>月の歩から通す：国庫の空なフランスから 1 州が独立戦争で割れる。子の国の最初の決めの時、歳入は 0・親の時の請求が残る＝段は親から継いだまま。</summary>
    [Fact]
    public void 生まれたばかりの国は最初の決めで専売を上げない()
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(new[] { "フランス", "イギリス" }, OpeningFixture.Named), 1789, _ => new UtilityAgent()) { DiplomacyFrozen = true };
        for (int q = 0; q < 2; q++) sim.StepQuarter();
        var fr = sim.Nations[0].World; var r = fr.Regions.Where(x => x.Id != 0).OrderByDescending(x => x.SumPopulation()).First();
        fr.PendingSecessionWars = [r];
        sim.StepQuarter();
        var child = sim.Nations.Single(n => n.World.Regions.Contains(r)).World;
        Assert.NotSame(fr, child);
        child.SetTreasuryRaw(0); child.SetStateMonopolyTier(Tier0);
        r.StateSpent[(int)TreasuryCat.Subsidy] = 100;   // 親の時の先月の支出（民営の補助）＝請求に入る
        Assert.Equal(0.0, child.LastRevenuePerMonth.Value); Assert.Equal(1.0, child.FiscalFundingRatio.Value);
        Assert.True(Fiscal.MonthClaims(child, 1, false, 0) >= 100, "前提が崩れた：請求が無い＝足りないと読みようがない");
        Assert.Equal(Tier0, Decide(child));
        child.LastRevenuePerMonth = new MoneyPerMonth(1);   // 歳入の数が出た後は、同じ盤で上げる
        child.BorrowCooldownMonths = 12;   // 独立戦争の最中＝門を閉じて、戦争中の待ちを外す
        Assert.Equal(Tier0 + 1, Decide(child));
    }

    /// <summary>州が移る時、前の国の予算（前の国の通貨の数）は新しい国の請求に入らない。先月の支出は為替で直って入る。</summary>
    [Fact]
    public void 移った州の前の国の予算は請求に入らない()
    {
        var (sim, w) = Board(1000, 2500, 0);
        var uk = sim.Nations[1].World; Clear(uk);
        var r = w.Regions[0];
        r.MilitaryBudget = 1000; r.NavalBudget = 200; r.AdminBudget = 300; r.InfraBudget = 40; r.SoldierPayBudget = 500; r.StateSpent[(int)TreasuryCat.Subsidy] = 70;
        double c0 = Fiscal.MonthClaims(uk, 1, false, 0), k = w.FxRate / uk.FxRate;
        Assert.Equal(2110.0, Fiscal.MonthClaims(w, 1, false, 0));
        Territory.TransferRegion(w, uk, r, Territory.Rehoming.Ceded, false);
        Assert.Equal(70 * k, Fiscal.MonthClaims(uk, 1, false, 0) - c0, 6);
    }

    [Fact]
    public void 数でない値では上げない()
    {
        Assert.False(Fiscal.ShortBeforeNextDecision(Board(double.NaN, 2500, 3000).w));
        var (_, w) = Board(1000, 2500, 3000);
        w.LastRevenuePerMonth = new MoneyPerMonth(double.NaN);
        Assert.False(Fiscal.ShortBeforeNextDecision(w));
        w.LastRevenuePerMonth = new MoneyPerMonth(2500);
        Assert.True(Fiscal.ShortBeforeNextDecision(w));
        w.Regions[0].AdminBudget = double.NaN;
        Assert.False(Fiscal.ShortBeforeNextDecision(w));
    }

    /// <summary>請求の 14 の項に 2 の累乗を 1 つずつ置く＝和から、落ちた項と二重の項が読める。</summary>
    [Fact]
    public void 月の請求の和は全ての項を1回ずつ数える()
    {
        var (_, w) = Board(0, 1e6, 0);
        w.LastInterestPerMonth = new MoneyPerMonth(1); w.LastWelfareCostPerMonth = new MoneyPerMonth(2); w.LastPensionCostPerMonth = new MoneyPerMonth(4);
        w.LastTributeOutPerQuarter = 16; w.RecruitBudget = 32;
        var r = w.Regions[0];
        r.MilitaryBudget = 64; r.NavalBudget = 128; r.AdminBudget = 256; r.InfraBudget = 512; r.SoldierPayBudget = 1024;
        // (2445) 教育 2048＝値段 2×割合 1×(必要 1,040−家計 16)・薬 4096＝値段 4×割合 .5×買った量 2,048（専売と流通は 0）
        var edu = r.Markets[Catalog.EducationId]; var med = r.Markets[w.Coef.MedicalGoodId];
        w.Coef.EduPerChild = 1040 / r.Pops.Where(p => !p.IsSoldier).Sum(p => p.AgeShare(5, 15) * p.Size);
        edu.Price = 2; edu.LastProduced = 1e6; edu.PopBought = [16]; r.CompulsoryEduFunding = 1;
        r.StateMonopolyMargins = null; w.Coef.MerchantMargin = 0; med.Price = 4; med.PopBought = [2048]; r.InsuranceCoverage = 0.5;
        r.StateSpent[(int)TreasuryCat.Education] = 1 << 20; r.StateSpent[(int)TreasuryCat.Welfare] = 1 << 21;   // 先月の教育と薬の払いは数えない
        r.StateSpent[(int)TreasuryCat.FactoryBuild] = 8192; r.StateSpent[(int)TreasuryCat.Subsidy] = 16384;
        r.StateSpent[(int)TreasuryCat.StateMonopoly] = 65536;   // 請求でない区分は数えない
        Assert.Equal(32759.0, Fiscal.MonthClaims(w, 1, true, 0), 6);
        Assert.Equal(32759.0 - 48, Fiscal.MonthClaims(w, 1, false, 0), 6);         // 締め月でない＝貢納 16 と支度金 32 が抜ける
        Assert.Equal(32759.0 + 24576, Fiscal.MonthClaims(w, 2, true, 0), 6);       // 先月の支出の 2 項（工場の材料と補助の和 24,576）だけが 2 倍
        // 工事中の工賃と、国営持分の赤字は、計器の写しと同じ 2 つの関数から来る
        var p = r.Producers[0]; double before = Fiscal.MonthClaims(w, 1, false, 0);
        p.ConstructionLeft = 5; p.ConstructionPayPerDay = 3;
        double wage = 3 * 30 * World.ConstructionAfford(r, w.Coef);
        Assert.True(wage > 0, "前提が崩れた：工賃が 0");
        Assert.Equal(before + wage, Fiscal.MonthClaims(w, 1, false, 0), 6);
    }

    /// <summary>州ごとの請求のうち、上の盤が置かない 2 つ：四半期の港の請求（締め月だけ・自国の取扱高の割合で 1 回）と、国営の持分の赤字（黒字なら 0）。</summary>
    [Fact]
    public void 港の請求と国営の持分の赤字も1回ずつ数える()
    {
        var (_, w) = Board(0, 1e6, 0);
        var r = w.Regions.First(x => x.IsPort && x.InvestorPopIndex >= 0);
        w.WarmupFrozen = false; w.Discovered[Discovery.SteamRow] = true;
        w.FiscalCapacityPerMonth = new MoneyPerMonth(1000); w.AdminSpending = 0.5; w.Coef.PortStateFrac = new Share(0.2);
        foreach (var x in w.Regions) x.LastPortThroughput = 0;
        r.LastTradeThrottle = 0.1; r.LastPortThroughput = 100; r.LastTradePotential = 500; r.PortCapacity = 0;
        Assert.Equal(75.0, Fiscal.MonthClaims(w, 1, true, 400), 9);    // 3 か月×0.5×0.2×1,000×（100÷400）
        Assert.Equal(0.0, Fiscal.MonthClaims(w, 1, false, 400));       // 締め月でない
        var p = r.Producers[0]; p.LandShares = null; p.Scale = 100; p.BuiltScale = 25; r.SitesDirty = true;   // 国の持分 4 分の 1
        p.LastCost = 900; p.LastRevenue = 500;
        Assert.Equal(100.0, Fiscal.MonthClaims(w, 1, false, 400), 9);  // 赤字 400×0.25
        p.LastRevenue = 1300;
        Assert.Equal(0.0, Fiscal.MonthClaims(w, 1, false, 400));       // 黒字は請求でない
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
            double ca = Fiscal.MonthClaims(a, 1, true, a.PortThroughputTotal());
            Assert.True(ca > 0 && a.Regions.Sum(r => r.AdminBudget) > 0, "前提が崩れた：請求が 0");
            Assert.Equal(ca, Fiscal.MonthClaims(b, 1, true, b.PortThroughputTotal()));
            foreach (var w in new[] { a, b }) w.SetTreasuryRaw(0);
            foreach (var w in new[] { a, b }) w.LastRevenuePerMonth = new MoneyPerMonth(0.5 * ca / 3);   // 足りなくなる側へ置く
            Assert.True(Fiscal.ShortBeforeNextDecision(a));
            Assert.Equal(Decide(a), Decide(b));
        }
    }
}
