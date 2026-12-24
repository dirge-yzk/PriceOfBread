using System.Reflection;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>国の請求と支払いの額を物価と実際の支払い率に合わせる線の番人。1 人あたりの額と単価は物価 1 の時の量＝自己費用の物価水準 <see cref="World.CostPriceLevel"/> を掛けて名目にする
/// （兵の装備の費用と同じ物差し）。盤面は試験の中で置き、物価だけを変えた双子を比べる。期待は手の式（係数×物価×段×人数）で、本体の関数を呼ばない。</summary>
public class RealPayTests
{
    static World France(double priceLevel)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        w.TaxRate = new Share(0); w.LandTax = 0; w.ProgressiveTax = 0; w.PollTax = 0; w.Coef.TitheRate = new Share(0);
        foreach (var r in w.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0; }
        w.SocialSecurity = 0; w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw;
        w.GovDebt = new MoneyStock(0); w.ForeignDebt = new MoneyStock(0);
        foreach (var p in w.AllPops()) { p.BondHoldings = new MoneyStock(0); p.SetSavings(Math.Max(p.Savings.Value, 0) + 1e3 * p.Size); }   // 全員が払える
        w.FiscalFundingRatio = new Share(1.0);
        w.CostPriceLevel = priceLevel;
        return w;
    }

    static void Near(double want, double got, string what)
        => Assert.True(Math.Abs(got - want) <= 1e-9 * Math.Max(1e-9, Math.Abs(want)), $"{what}：{got:R}（期待 {want:R}）");

    // ===== 人頭税・社会保障・年金 =====

    /// <summary>物価を 2 倍・半分にした盤で、人頭税の実質の負担（税収÷物価）は同じ。予算表の見込みも同じ額。⚠突然変異「物価を掛けない」で赤。</summary>
    [Theory]
    [InlineData(0.5)]
    [InlineData(1.0)]
    [InlineData(2.0)]
    public void 人頭税の実質の負担は物価に依らず_予算表の見込みと一致する(double price)
    {
        var w = France(price);
        w.PollTax = Government.PollTaxTop;
        double heads = w.AllPops().Where(p => p.IsCommoner && !p.IsCriminal).Sum(p => p.Size);
        double real = 0.15 * Government.PollTaxTop * heads;   // 係数 PollTaxRate の値を手で書く
        Assert.True(heads > 0, "前提が崩れた：払う頭数が 0");
        w.Policy.PollTaxTarget = w.PollTax;
        double shown = Fiscal.ForecastTax(w, w.Coef, 0, 0, w.PollTax, 0).Poll;
        double t0 = w.TreasuryLedger[(int)TreasuryCat.Tax];
        Fiscal.Step(w, w.Coef);
        Near(real, w.LastTaxPollPerMonth.Value / price, "実質の人頭税");
        Near(w.LastTaxPollPerMonth.Value, shown, "予算表の見込み");
        Near(w.LastTaxPollPerMonth.Value, w.TreasuryLedger[(int)TreasuryCat.Tax] - t0, "国庫の台帳の税");
    }

    /// <summary>社会保障と年金の請求は 係数×物価×段×人数。予算表の行も同じ額（上の枠に届かない小さな係数で、係数の側を読む）。⚠突然変異「物価を掛けない」「予算表だけ掛けない」で赤。</summary>
    [Theory]
    [InlineData(0.5)]
    [InlineData(2.0)]
    public void 社会保障と年金の請求は物価に比例し_予算表と一致する(double price)
    {
        var w = France(price);
        w.Coef.WelfareCostRatePerMonth = 1e-6; w.Coef.PensionCostRatePerMonth = 2e-6;   // 歳入の割合の枠に届かない小ささ
        w.FiscalCapacityPerMonth = new MoneyPerMonth(1e9);
        w.SocialSecurity = 1.0; w.Policy.SocialSecurityTarget = 1.0; w.SocialSecurityLaw = SocialSecurityLaw.Pension;
        double mass = w.AllPops().Where(p => !p.Closed && !p.IsModernElite).Sum(p => p.Size);
        double old = w.AllPops().Sum(p => p.Size * p.AgeShare(60, double.PositiveInfinity));
        Assert.True(mass > 0 && old > 0, "前提が崩れた：受け手が居ない");
        var b = FiscalTables.Budget(w, FiscalFlows.Zero);
        double Row(string key) => b.Spend.First(l => l.Key == key).Forecast;
        double welShown = Row("welfare"), penShown = Row("pension");
        Fiscal.Step(w, w.Coef);
        Near(1e-6 * price * mass, w.LastWelfareCostPerMonth.Value, "社会保障の請求");
        Near(2e-6 * price * old, w.LastPensionCostPerMonth.Value, "年金の請求");
        Near(w.LastWelfareCostPerMonth.Value, welShown, "予算表の社会保障");
        Near(w.LastPensionCostPerMonth.Value, penShown, "予算表の年金");
    }

    // ===== 技師の招聘・港 =====

    static MultiNationSim Board(params string[] names)
    {
        var sim = new MultiNationSim([.. names.Select(WorldData.ByName)], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        sim.StepQuarter();
        return sim;
    }

    static void Invoke(MultiNationSim sim, string name)
        => typeof(MultiNationSim).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);

    static double Spec(World w) => w.AllPops().Where(p => p.ClassId is PopClass.Engineer or PopClass.Researcher).Sum(p => p.Size);

    /// <summary>受け入れる国の物価と予算が同じ倍率で動いても、呼べる人数は同じ（人数＝予算÷1 人の費用で決まる小さな予算）。払う額は予算のまま。
    /// 物価だけ 2 倍なら人数は半分。⚠突然変異「物価を掛けない」「送り出す国の物価を掛ける」で赤。</summary>
    [Fact]
    public void 招聘の人数は物価に依らず_物価だけが倍なら半分()
    {
        (double Heads, double Paid) Run(double price, double budget)
        {
            var sim = Board("イギリス", "フランス", "アメリカ", "プロイセン", "ロシア", "スペイン");
            foreach (var n in sim.Nations) { n.World.RecruitBudget = 0; n.World.CostPriceLevel = 3.0; }   // 他の国の物価は読まない
            var dst = sim.Nations[4].World;
            dst.CostPriceLevel = price; dst.FiscalFundingRatio = new Share(1.0);
            foreach (var r in dst.Regions) r.Markets[Catalog.AdvLaborId].LastShortage = 0;
            dst.Regions.First(r => r.PopOf(PopClass.Engineer) is not null && double.IsFinite(Territory.Opportunity(r, sim.Coef))).Markets[Catalog.AdvLaborId].LastShortage = 5.0;
            dst.RecruitBudget = budget;
            double h0 = Spec(dst), t0 = dst.Treasury.Value;
            Invoke(sim, "RecruitSpecialists");
            return (Spec(dst) - h0, t0 - dst.Treasury.Value);
        }
        var one = Run(1.0, 1.0); var both = Run(2.0, 2.0); var priceOnly = Run(2.0, 1.0);
        Assert.True(one.Heads > 0 && one.Paid > 0, $"前提が崩れた：招聘が起きない（{one}）");
        void Close(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-6 * want, $"{what}：{got:R}（期待 {want:R}）");   // 国庫と人口の大きさの丸めの幅
        Close(1.0, one.Paid, "払った額");
        Close(one.Heads, both.Heads, "物価と予算を倍にした人数");
        Close(2.0, both.Paid, "物価と予算を倍にした払い");
        Close(0.5 * one.Heads, priceOnly.Heads, "物価だけを倍にした人数");
    }

    /// <summary>投資家の貯蓄と物価が同じ倍率で動いても、港の建つ量は同じ。動くお金は倍率どおり（保存は ConservationTests の港の試験が見る）。⚠突然変異「単価に物価を掛けない」で赤。</summary>
    [Fact]
    public void 港の建つ量は物価に依らない()
    {
        (double Built, double Invest) Run(double price)
        {
            var sim = Board("イギリス"); var w = sim.Nations[0].World;
            w.Discovered[Discovery.SteamRow] = true; w.CostPriceLevel = price;
            foreach (var r in w.Regions) r.LastTradeThrottle = 1.0;
            var port = w.Regions.Find(r => r.IsPort && r.InvestorPopIndex >= 0)!;
            port.LastTradeThrottle = 0; port.LastPortThroughput = 0; w.FiscalFundingRatio = new Share(1.0); w.FiscalCapacityPerMonth = new MoneyPerMonth(0);   // 払い手は投資家だけ
            var investor = port.Pops[port.InvestorPopIndex];
            investor.SetSavings(1e6 * price);
            double start = sim.Coef.PortDecay.Remaining(port.PortCapacity);
            Invoke(sim, "StepPorts");
            return (port.PortCapacity - start, 1e6 * price * sim.Coef.PortInvestFrac.Value);
        }
        var one = Run(1.0); var two = Run(2.0); var half = Run(0.5);
        Assert.True(one.Built > 0, "前提が崩れた：港が建たない");
        Near(one.Invest / 40.0, one.Built, "物価 1 の建つ量（投資÷単価 40）");
        Near(one.Built, two.Built, "物価 2 倍の建つ量");
        Near(one.Built, half.Built, "物価半分の建つ量");
    }

    // ===== 軍の熟練 =====

    /// <summary>熟練は払われた訓練で育つ：充足 1×支払い率 0.5 の歩は、充足 0.5×支払い率 1 と同じ。支払い率 0 なら衰える。訓練の充足の値そのものは動かない（兵の受け取りの満額が読む）。⚠突然変異「支払い率を掛けない」で赤。</summary>
    [Fact]
    public void 熟練の歩は訓練の充足と国庫の支払い率の積で決まる()
    {
        double Step(double fill, double pay)
        {
            var w = France(1.0); var c = w.Coef;
            c.SkillUpkeepThreshold = 0.25;   // 積 0.5 が育つ側に入る閾値
            w.ArmySkill = 0.4; w.MilitaryTrainingFill = fill; w.FiscalFundingRatio = new Share(pay);
            Military.StepSkill(w, c, atWar: false);
            Assert.Equal(fill, w.MilitaryTrainingFill);
            return w.ArmySkill;
        }
        double full = Step(1.0, 1.0);
        Assert.True(full > 0.4, "前提が崩れた：満額の訓練で育たない");
        Assert.Equal(Step(0.5, 1.0), Step(1.0, 0.5), 15);
        Assert.True(Step(1.0, 0.5) < full, "払われない訓練で満額と同じだけ育った");
        Assert.True(Step(1.0, 0.0) < 0.4, "国庫が何も払わないのに熟練が保たれた");
    }
}
