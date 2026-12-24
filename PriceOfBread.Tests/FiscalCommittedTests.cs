using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>枝 arms12/tight：福祉より先に決まる払いを、福祉が読む残りから引く（設計 root1224_fiscaltight.md §5 と追補 2）。期待は試験が自分の数と式で置く。</summary>
public class FiscalCommittedTests
{
    private static World France(INationAgent? agent = null) { var sim = new Simulation(NationConfig.France().ToScenario(17), agent ?? new NullAgent()); sim.Run(1); return sim.World; }

    /// <summary>作り手の帳・州の先月の払い・国の請求を全て 0 にした仏。</summary>
    private static (World w, Region r, Producer p) Empty()
    {
        var w = France();
        foreach (var r in w.Regions)
        {
            Array.Clear(r.StateSpent);
            foreach (var p in r.Producers) { p.LastRevenue = p.LastCost = 0; p.BuiltScale = 0; p.LandShares = null; p.Scale = 4; }
        }
        w.LastSoldierPayPerMonth = default; w.LastColonialUpkeepPerMonth = default; w.LastTributeOutPerQuarter = 0;
        return (w, w.Regions[0], w.Regions[0].Producers[0]);
    }
    private static void Near(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Max(1.0, Math.Abs(want)), $"{what}：{got:G17} は {want:G17} のはず");

    [Fact]
    public void 先に決まる払いは手の数と合う()
    {
        var (w, r, p) = Empty();
        Near(0, FiscalCommitted.BeforeWelfare(w, 1.0, 0), "何も無い国");
        w.LastSoldierPayPerMonth = new MoneyPerMonth(100); w.LastColonialUpkeepPerMonth = new MoneyPerMonth(7); w.LastTributeOutPerQuarter = 30;
        r.StateSpent[(int)TreasuryCat.Education] = 5; r.StateSpent[(int)TreasuryCat.Welfare] = 8; r.StateSpent[(int)TreasuryCat.Subsidy] = 2;
        Near(100 + 7 + 10 + 15, FiscalCommitted.BeforeWelfare(w, 1.0, 0), "支払い率 1 の月");
        Near(100 + 7 + 10 + 2 * 15, FiscalCommitted.BeforeWelfare(w, 2.0, 0), "先月の支払い率 0.5 の後の月");   // 先月は半分だけ払った＝請求は 2 倍
        r.StateSpent[(int)TreasuryCat.FactoryBuild] = 1000;
        Near(147, FiscalCommitted.BeforeWelfare(w, 2.0, 0), "国営の工事は選んで建てる物＝引かない");
        p.BuiltScale = 1; p.LastRevenue = 20; p.LastCost = 60;   // 国の取り分 1/4・赤字 40
        Near(147 + 10, FiscalCommitted.BeforeWelfare(w, 2.0, 0), "国営の損は国の取り分だけ足す");
        p.LastRevenue = 140;                                       // 黒字 80 → 国の利 20
        Near(147 - 20, FiscalCommitted.BeforeWelfare(w, 2.0, 0), "国営の利は先に決まる払いに充てる");
    }

    /// <summary>赤字の作り手と黒字の作り手は相殺し、利が払いを超えた分は福祉へ足さない（請求の両側）。</summary>
    [Fact]
    public void 国営の利は払いまでしか充てず_作り手どうしは相殺する()
    {
        var (w, r, p) = Empty(); var q = r.Producers[1];
        w.LastSoldierPayPerMonth = new MoneyPerMonth(100);
        p.BuiltScale = 4; p.LastRevenue = 90; p.LastCost = 0; q.BuiltScale = 2; q.LastRevenue = 0; q.LastCost = 60;   // ＋90 と −30
        Near(60, FiscalCommitted.StateNet(w), "差し引き"); Near(40, FiscalCommitted.BeforeWelfare(w, 1.0, 0), "残りの払い");
        p.LastRevenue = 130; Near(0, FiscalCommitted.BeforeWelfare(w, 1.0, 0), "ちょうど足りる");
        p.LastRevenue = 1e6; Assert.Equal(0.0, FiscalCommitted.BeforeWelfare(w, 1.0, 0));
    }

    /// <summary>王領の地代は、国が建てた席を持たない作り手の土地の持ち分から入る＝国の席の一覧（StateSites）だけを回すと落ちる。</summary>
    [Fact]
    public void 席を持たない王領の地代も数える()
    {
        var (w, r, p) = Empty();
        p.LandShares = [0.5, 0, 0, 0.3, 0.2]; p.LastRevenue = 50; p.LastCost = 10;
        r.EnsureSites(); Assert.DoesNotContain(p, r.StateSites!);   // 前提：一覧に居ない
        Near(8, FiscalCommitted.StateNet(w), "王の持ち分 0.2×40");
    }

    /// <summary>月の決算の後に作り手へ付いた売り上げ（州の外へ売った代金と同じ口 PaySales）の国の取り分が、翌月初に読む差し引きへ同じ額で載る。国の取り分は国庫の動きから数える。</summary>
    [Fact]
    public void 決算の後に付いた売り上げの国の取り分が翌月初の差し引きに載る()
    {
        var w = France(); int hit = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers.ToList())
            {
                if (!(p.MadeOutput > 0) || p.Scale <= 0 || hit >= 3 || !(InternationalMarket.SalesOutput(r, p.GoodId, w) > 0)) continue;
                p.BuiltScale = 0.5 * p.Scale;
                double net0 = FiscalCommitted.StateNet(w), t0 = w.Treasury.Value;
                double paid = InternationalMarket.PaySales((w, null), r, p.GoodId, 1000.0, w);
                double cut = w.Treasury.Value - t0 + paid;   // 国庫が払った額のうち、国の取り分として戻った額
                if (!(cut > 1)) continue;
                Near(cut, FiscalCommitted.StateNet(w) - net0, $"財 {p.GoodId}"); hit++;
            }
        Assert.True(hit > 0, "前提：国の取り分の在る売り手が居る");
    }

    /// <summary>国庫の余りから月に使える額は、先に決まる払いに先に充てる：足りる国は 1 銭も引かず、足りない国は足りない分だけ引く。余った分は福祉へ足さない。</summary>
    [Fact]
    public void 国庫の余りが先に決まる払いに足りる国は福祉の残りから引かない()
    {
        var (w, r, _) = Empty();
        w.LastSoldierPayPerMonth = new MoneyPerMonth(100); r.StateSpent[(int)TreasuryCat.Welfare] = 20;
        Near(120, FiscalCommitted.BeforeWelfare(w, 1.0, 0), "余りの無い国"); Near(75, FiscalCommitted.BeforeWelfare(w, 1.0, 45), "一部だけ足りる国");
        Assert.Equal(0.0, FiscalCommitted.BeforeWelfare(w, 1.0, 120)); Assert.Equal(0.0, FiscalCommitted.BeforeWelfare(w, 1.0, 1e6));
    }

    /// <summary>戦時段の借入の枠は兵の給与にだけ充てる（給与を超えた分で薬代などは払わない）。枠は器（EnvelopeAt）が足す額そのもの。</summary>
    [Fact]
    public void 戦時の借入の枠は兵の給与だけを軽くする()
    {
        var sim = new MultiNationSim([NationConfig.Japan(), NationConfig.Britain()], seed: 1789); sim.StepQuarter(); sim.Diplomacy.Wars.Clear();
        var w = sim.Nations[0].World; double lv = 1.0, calm = Military.EnvelopeAt(w, w.Coef, lv);
        foreach (var r in w.Regions) { Array.Clear(r.StateSpent); foreach (var p in r.Producers) p.LastRevenue = p.LastCost = 0; }
        w.LastColonialUpkeepPerMonth = default; w.LastTributeOutPerQuarter = 0; w.Regions[0].StateSpent[(int)TreasuryCat.Welfare] = 20;
        w.SetMilitarySpending(new Share(lv), w.NavalSpendShare); w.Policy.MilitarySpendingTarget = lv;
        void Pay(double x) => w.LastSoldierPayPerMonth = new MoneyPerMonth(x);
        double ticket = Fiscal.BorrowTicket(w.NominalGdpPerMonth.Value, w.Coef); Assert.True(ticket > 0 && Fiscal.BorrowGateOpen(w, w.Coef), "前提：借りられる国");
        Pay(1.5 * ticket); Near(1.5 * ticket + 20, FiscalCommitted.BeforeWelfare(w, 1.0, 0), "平時");
        sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower! }); w.Mobilized = true;
        Assert.True(Military.EnvelopeAt(w, w.Coef, lv) > calm, "前提：戦時段が開く");
        Near(0.5 * ticket + 20, FiscalCommitted.BeforeWelfare(w, 1.0, 0), "枠を超えた給与だけ");
        Pay(0.5 * ticket); Near(20, FiscalCommitted.BeforeWelfare(w, 1.0, 0), "給与より大きい枠は薬代に回らない");
        w.BorrowCooldownMonths = 3; Near(0.5 * ticket + 20, FiscalCommitted.BeforeWelfare(w, 1.0, 0), "借りられない国");
    }

    /// <summary>年金の法が在る国でも、福祉と年金の請求の和は残りの 0.8 を超えず、要る額の割合で分ける。予算の画面の予想も同じ。</summary>
    [Fact]
    public void 福祉と年金は同じ残りを分け合い2度取らない()
    {
        var w = France(); w.SocialSecurity = 1.0; w.SocialSecurityLaw = SocialSecurityLaw.Pension; w.FiscalFundingRatio = new Share(1.0); w.FiscalCapacityPerMonth = new MoneyPerMonth(1.0);
        double mass = w.AllPops().Where(p => !p.Closed && !p.IsModernElite).Sum(p => p.Size), old = w.AllPops().Sum(p => p.Size * p.AgeShare(60, double.PositiveInfinity));
        double needW = w.Coef.WelfareCostRatePerMonth * mass, needP = w.Coef.PensionCostRatePerMonth * old;
        Fiscal.Step(w, w.Coef);
        double room = w.Coef.WelfareRevenueShare.Value * w.FiscalCapacityPerMonth.Value; Assert.True(room > 0 && needW + needP > room, "前提：残りが足りない国");
        Near(room, w.LastWelfareCostPerMonth.Value + w.LastPensionCostPerMonth.Value, "請求の和"); Near(needW / needP, w.LastWelfareCostPerMonth.Value / w.LastPensionCostPerMonth.Value, "分け方");
        var (wel, pen) = Fiscal.WelfareClaims(w, w.Coef, 0.3 * room, 0.4 * room); Near(0.3 * room, wel, "足りる国の福祉"); Near(0.4 * room, pen, "足りる国の年金");
    }

    /// <summary>残りが長く 0 だった国も、戻る月はならしの速さで戻る（1 か月で満額へ跳ばない）。ちょうど 0＝1 度も置いていない開幕だけが、その月の値をそのまま入れる。</summary>
    [Theory]
    [InlineData(1e-12, false)]
    [InlineData(0.0, true)]
    public void 長く0だった残りは戻る月に跳ばない(double before, bool opening)
    {
        var w = France(); w.GovDebt = new MoneyStock(0); w.ForeignDebt = new MoneyStock(0); w.LastMilitaryClaimPerMonth = default; w.FiscalCapacityPerMonth = new MoneyPerMonth(before);
        Fiscal.Step(w, w.Coef);
        double room = (w.LastRevenuePerMonth - w.LastInterestPerMonth - w.LastAdminClaimPerMonth).Value; Assert.True(room > 1, "前提：残りが正");
        Near((opening ? 1.0 : w.Coef.FiscalCapacitySmoothing) * room, w.FiscalCapacityPerMonth.Value, "戻った月の残り");
    }

    /// <summary>引く額を Δ 増やすと残りのならしが 平滑化×Δ だけ下がる・歳入を超えると残りは 0 へ向かい、福祉の請求は法が在っても 0 へ近づく・払いが消えた月から戻る。</summary>
    [Fact]
    public void 残りは引いた分だけ下がり_払いが消えれば福祉の請求も戻る()
    {
        World Make()
        {
            var w = France();
            w.GovDebt = new MoneyStock(0); w.ForeignDebt = new MoneyStock(0);
            foreach (var r in w.Regions) foreach (var p in r.Pops) p.BondHoldings = new MoneyStock(0);
            w.LastMilitaryClaimPerMonth = default; w.SocialSecurity = 1.0; w.FiscalCapacityPerMonth = new MoneyPerMonth(1.0); w.FiscalFundingRatio = new Share(1.0);
            return w;
        }
        double S(World w) => w.Coef.FiscalCapacitySmoothing;
        var a = Make(); Fiscal.Step(a, a.Coef);
        double room = (a.LastRevenuePerMonth - a.LastInterestPerMonth - a.LastAdminClaimPerMonth).Value; Assert.True(room > 0, "前提：残りが正");
        var b = Make(); Fiscal.Step(b, b.Coef, committed: 0.25 * room);
        Near(S(a) * 0.25 * room, a.FiscalCapacityPerMonth.Value - b.FiscalCapacityPerMonth.Value, "ならし×Δ");
        Near(b.Coef.WelfareRevenueShare.Value * b.FiscalCapacityPerMonth.Value, b.LastWelfareCostPerMonth.Value, "福祉の請求は残りの割合（法の約した額より小さい盤）");
        var c = Make(); Fiscal.Step(c, c.Coef, committed: 3 * room);
        Near((1 - S(c)) * 1.0, c.FiscalCapacityPerMonth.Value, "使い切った月の残りは 0（負でない）");
        for (int i = 0; i < 24; i++) Fiscal.Step(c, c.Coef, committed: 1e3 * room);
        double low = c.LastWelfareCostPerMonth.Value; Assert.True(low < 0.05, $"約束できるお金が無い国の福祉 {low}"); Assert.Equal(1.0, c.SocialSecurity);
        Fiscal.Step(c, c.Coef); Fiscal.Step(c, c.Coef);
        Assert.True(c.LastWelfareCostPerMonth.Value > 100 * low, "払いが消えた後も福祉の請求が戻らない");
    }

    /// <summary>月の駆動：人の国（何もしない手）も AI の国も、残りは同じ式で動く。期待は、月の決算の直前に試験が自分で数えた払いから作る。</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]   // 国庫に余りの在る国
    public void 月の駆動はプレイヤーの国もAIの国も同じ額を引く(bool ai, bool rich)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), ai ? new UtilityAgent() : new NullAgent()); sim.Run(1); var w = sim.World; if (rich) { double t = 1e3 * w.LastRevenuePerMonth.Value; w.CumulativeFiatIssued += new MoneyStock(t - w.Treasury.Value); w.SetTreasuryRaw(t); }   // 足したお金は発行として帳に載せる（保存則の検査が毎月走る盤）
        int months = 0, bite = 0, covered = 0;
        for (int d = 0; d < 8 * Calendar.DaysPerQuarter; d++)
        {
            bool settle = Calendar.IsMonthEndDay(d % Calendar.DaysPerQuarter);
            sim.StepDayOpen();
            if (!settle) { sim.StepDayDaily(); sim.StepDayClose(); continue; }
            sim.StepDayDaily();
            // 月の決算（StepDayClose）の直前＝月初の請求が読む値
            double net = 0, spent = 0, r0 = w.FiscalFundingRatio.Value, prev = w.FiscalCapacityPerMonth.Value, col = w.LastColonialUpkeepPerMonth.Value, tri = w.LastTributeOutPerQuarter / 3.0;
            double line = 8.0 * w.Coef.FiscalStressBufferMonths * (w.LastInterestPerMonth + w.LastAdminClaimPerMonth + w.LastMilitaryClaimPerMonth).Value, hoard = 0.6 / 12.0 * Math.Max(0, w.Treasury.Value - line);   // 国庫の余りの年 6 割の月割り（試験の式）
            foreach (var r in w.Regions)
            {
                foreach (var p in r.Producers) { double f = p.BuiltScale > 1e-9 ? Math.Min(1.0, p.BuiltScale / p.Scale) : 0; if (p.LandShares is { Length: 5 } ls) f += (1 - f) * ls[4]; net += f * (p.LastRevenue - p.LastCost); }
                foreach (var k in new[] { TreasuryCat.Education, TreasuryCat.Welfare, TreasuryCat.Subsidy }) spent += Math.Max(0, r.StateSpent[(int)k]);
            }
            sim.StepDayClose();
            double due = w.LastSoldierPayPerMonth.Value + col + tri + (r0 > 0 ? spent / r0 : 0) - net, committed = Math.Max(0, due - hoard); if (due > 0 && hoard > 0) covered++;   // 平時の盤＝戦時の借入の枠は無い
            double room = (w.LastRevenuePerMonth - w.LastInterestPerMonth - w.LastAdminClaimPerMonth - w.LastMilitaryClaimPerMonth).Value, left = Math.Max(0, room - committed);
            double want = prev < 1e-9 ? left : prev + w.Coef.FiscalCapacitySmoothing * (left - prev);
            Assert.True(Math.Abs(want - w.FiscalCapacityPerMonth.Value) <= 1e-7 * Math.Max(1, Math.Abs(room)), $"月 {months}：残り {w.FiscalCapacityPerMonth.Value:G17}・期待 {want:G17}");
            months++; if (committed > 0.01 * w.LastRevenuePerMonth.Value) bite++;
        }
        Assert.Equal(24, months); Assert.True(rich ? covered > 0 : bite > 0, "前提：先に決まる払いが在る月");
    }
}
