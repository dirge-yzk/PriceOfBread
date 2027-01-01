using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 線 fx/towngate：農村→町の移り（<see cref="PopDecision.MonthlyFlow"/>）の〈町の稼ぎで養える人数〉の番人。設計 root1228_towngate.md（式は〈AI の推奨・確認待ち〉）。
/// 盤面は農民と工場労働者の 2 つの層だけの州を試験の中で置く・期待は手の算術（式を呼ばない）。単位は千人と月。
/// </summary>
[Collection("Instruments")]
public class TownFedGateTests
{
    /// <summary>農村 <paramref name="r"/>・町 <paramref name="u"/> 千人。earnU＝町の稼ぎの和・earnR＝農村の稼ぎの和・fill＝食の充足。</summary>
    static (Region R, Pop Rural, Pop Urban, Coefficients C) Board(double r, double u, double earnR, double earnU, double fillR = 1, double fillU = 1)
    {
        var rural = new Pop { ClassId = PopClass.Peasant, ClassName = "農", IsUrban = false, Size = r, Savings = new MoneyStock(3 * r), EarnedPerMonth = new MoneyPerMonth(earnR), FoodNeed = r, FoodMet = fillR * r };
        var urban = new Pop { ClassId = PopClass.Worker, ClassName = "工", IsUrban = true, Size = u, Savings = new MoneyStock(5 * u), EarnedPerMonth = new MoneyPerMonth(earnU), FoodNeed = u, FoodMet = fillU * u };
        var c = new Coefficients();
        Assert.Equal(0.02, c.Mobility); Assert.Equal(0.29, c.TownPullGapOverFood);
        return (new Region { Pops = [rural, urban], CapitalEnabled = false }, rural, urban, c);
    }

    /// <summary>本物の Run の前後の町の人数の差（農村→町が正）。人・貯え・借りの和が動かない事も見る（T9）。</summary>
    static double Moved((Region R, Pop Rural, Pop Urban, Coefficients C) b, double food, double serfFree = 1.0)
    {
        b.Rural.Debt = new MoneyStock(b.Rural.Size); b.Urban.Debt = new MoneyStock(2 * b.Urban.Size);
        double u0 = b.Urban.Size, n = b.Rural.Size + u0, s = b.Rural.Savings.Value + b.Urban.Savings.Value, d = b.Rural.Debt.Value + b.Urban.Debt.Value;
        PopDecision.Run(b.R, b.C, new MoneyPerMonth(food), serfFree);
        Rel(n, b.Rural.Size + b.Urban.Size, "人の和"); Rel(s, b.Rural.Savings.Value + b.Urban.Savings.Value, "貯えの和"); Rel(d, b.Rural.Debt.Value + b.Urban.Debt.Value, "借りの和");
        return b.Urban.Size - u0;
    }

    static void Rel(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(got - want) <= tol * Math.Max(1e-12, Math.Abs(want)), $"{what}：{got:R} ≠ 手の値 {want:R}");

    /// <summary>T1 貯えは空きにならない：稼ぎ 0 の町は、貯えで食べられて充足 1 でも人を呼ばない（養える人数 0＝今の人数の 2% が村へ）。変異＝養える人数に貯えを足す・充足 0.8 の門へ戻す→赤。</summary>
    [Fact]
    public void 貯えで食べられているだけの町へは入らない()
    {
        var b = Board(1000, 100, 0, 0); b.Urban.SetSavings(100 * 100 * 0.5);   // 食の代金の 100 か月分
        Rel(-0.02 * 100, Moved(b, 0.5), "流れ");
    }

    /// <summary>T2 養える側の門の両側：町の稼ぎの和が〈今の人数×食の代金×村の充足〉の 1.01 倍なら入り、0.99 倍なら出て、ちょうどなら動かない。量は 0.02×(養える人数−今の人数)。変異＝足りない側でなく多い側を取る・0.02 を外す→赤。</summary>
    [Theory]
    [InlineData(1.01, 0.02)]
    [InlineData(0.99, -0.02)]
    [InlineData(1.0, 0.0)]
    public void 養える人数へ月に2パーセントずつ寄る(double times, double want)
    {
        // 農 1000・町 100・食の代金 0.5・村の充足 0.5 → 今の人数を養う稼ぎ＝25。行きたい人数は z＝0.25÷0.145 で 1100 の 85%＝養える側が効く
        double got = Moved(Board(1000, 100, 0, 25 * times, fillR: 0.5), 0.5);
        if (want == 0) Assert.Equal(0.0, got); else Rel(want, got, "流れ");
    }

    /// <summary>T3 稼ぎの和が 2 倍なら、2 倍の人数まで開く（町 100・養える人数 150→300＝流れ 1→4）。変異＝和でなく 1 人の稼ぎを読む→赤。</summary>
    [Fact]
    public void 仕事が2倍なら2倍の人数まで開く()
    {
        Rel(1.0, Moved(Board(1000, 100, 0, 75), 0.5), "稼ぎ 75"); Rel(4.0, Moved(Board(1000, 100, 0, 150), 0.5), "稼ぎ 150");
    }

    /// <summary>T4 行きたい人数の側が効く月は、養える人数がいくら余っても流れが 1 ビットも変わらない。変異＝足りない側でなく和や積で混ぜる→赤。</summary>
    [Fact]
    public void 行きたい人数の側が効く時は養える人数を読まない()
    {
        // 農 100・町 100・1 人の現金は農 2.5・町 2.5＝行きたい人数は半々の 100 … 町を 80 に置いて、行きたい 90 へ寄る
        double a = Moved(Board(100, 80, 250, 200), 0.5), b = Moved(Board(100, 80, 250, 200, fillR: 0.1), 0.5);
        Rel(0.02 * (90 - 80), a, "流れ"); Assert.Equal(BitConverter.DoubleToInt64Bits(a), BitConverter.DoubleToInt64Bits(b));
    }

    /// <summary>行きたい人数の幅は食の代金の 0.29 倍：現金の差が 0.29×食の代金なら、町を選ぶ人は 1÷(1＋e⁻¹)。</summary>
    [Fact]
    public void 現金の差が食の代金の0_29倍なら町を選ぶ人は73パーセント()
        => Rel(0.02 * (200 * 0.7310585786300049 - 100), Moved(Board(100, 100, 100, 100 * (1 + 0.29 * 0.5)), 0.5), "流れ");

    /// <summary>T5 値段の単位：稼ぎと食の代金を全て 10 倍にしても、動く人数は同じ（養える側・行きたい側の両方）。変異＝現金の差を割る物を決めた額へ戻す→赤。</summary>
    [Theory]
    [InlineData(1000, 100, 100, 75)]
    [InlineData(100, 100, 100, 110)]
    public void 値段が全て10倍になっても動く人数は同じ(double r, double u, double earnR, double earnU)
        => Rel(Moved(Board(r, u, earnR, earnU), 0.5), Moved(Board(r, u, 10 * earnR, 10 * earnU), 5), "10 倍の盤の流れ", 1e-12);

    /// <summary>T6 凶作の逃げ道：町の稼ぎが食の代金の 6 割分の時、村の充足が 0.59 なら町へ逃げ、0.61 なら村へ戻る。変異＝村の充足で割らない→赤。</summary>
    [Theory]
    [InlineData(0.59, 1)]
    [InlineData(0.61, -1)]
    public void 村が町の稼ぎで食べられる割合より飢えていれば町へ逃げる(double fillR, int sign)
        => Assert.Equal(sign, Math.Sign(Moved(Board(1000, 100, 0, 100 * 0.6 * 0.5, fillR), 0.5)));

    /// <summary>T7 食の代金は、棚が足りない月に下がらない（必要を縮めない）。変異＝州の食の代金の和（足りなければ在る分だけ）÷人数へ替える→赤。</summary>
    [Fact]
    public void 一人の食の代金は棚が足りない月に下がらない()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
        var w = sim.World; var r = w.Region;
        double full = EconomyStep.FoodCostPerHead(r, w.Coef, w).Value;
        Assert.True(full > 0, "前提：食の代金が 0");
        for (int k = 0; k < 6; k++)
        {
            foreach (var m in r.Markets) { m.Stock *= 0.5; m.LastProduced *= 0.5; }
            double less = EconomyStep.FoodCostPerHead(r, w.Coef, w).Value;
            Assert.True(less >= full * (1 - 1e-12), $"棚を半分にした {k + 1} 回目で食の代金が下がった（{full:R}→{less:R}）"); full = less;
        }
    }

    /// <summary>T7b 食の代金の大きさ：棚が十分で自給が 0 の月は、1 人の食の代金×州の人口＝月初の給付が使う層ごとの代金（<see cref="EconomyStep.FoodBills"/>）の和。同じ棚を別の道で数えた合計と突き合わせる。変異＝1 人の必要を掛けず単価だけを渡す→赤。</summary>
    [Fact]
    public void 一人の食の代金に人口を掛けると層ごとの代金の和になる()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
        var w = sim.World;
        foreach (var r in w.Regions)
        {
            r.LastSubsistenceOutput = 0;
            foreach (var m in r.Markets) m.Stock = 1e9;
            var bill = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bill, out double need);
            Assert.True(Math.Abs(need - 1) > 0.05, $"前提：1 人の必要が {need:R}＝単価だけでも合ってしまう");
            Assert.True(bill.Sum() > 0, "前提：代金の和が 0");
            Rel(bill.Sum(), EconomyStep.FoodCostPerHead(r, w.Coef, w).Value * r.Pops.Sum(p => p.Size), $"{r.Name} の食の代金");
        }
    }

    /// <summary>T8 端：町が 0 人なら行きたい人数だけで開く（農 1000・現金の差 0 → 500 の 2%＝10）・食の代金 0 と、村の充足 0 で町の稼ぎも 0 の月は動かない・村の充足 0 で町に稼ぎが在れば行きたい人数へ寄る。</summary>
    [Fact]
    public void 端の月も数で決まる()
    {
        Rel(10.0, Moved(Board(1000, 0, 0, 0), 0.5), "町 0 人");
        Assert.Equal(0.0, Moved(Board(1000, 100, 0, 75), 0));
        Assert.Equal(0.0, Moved(Board(1000, 100, 0, 0, fillR: 0), 0.5));
        Rel(0.02 * (1100 / (1 + Math.Exp(-0.01 / 0.145)) - 100), Moved(Board(1000, 100, 0, 1, fillR: 0), 0.5), "村の充足 0");
        Assert.Equal(0.0, Moved(Board(0, 0, 0, 0), 0.5));
    }

    /// <summary>T10 農奴の法は農村→町だけを絞る：自由の割り 0.5 で入りは半分・出は同じビット。変異＝両側に掛ける→赤。</summary>
    [Fact]
    public void 農奴の法は町への入りだけを絞る()
    {
        Rel(0.5, Moved(Board(1000, 100, 0, 75), 0.5, serfFree: 0.5), "入り");
        double free = Moved(Board(1000, 100, 0, 25), 0.5), bound = Moved(Board(1000, 100, 0, 25), 0.5, serfFree: 0.5);
        Assert.True(free < 0); Assert.Equal(BitConverter.DoubleToInt64Bits(free), BitConverter.DoubleToInt64Bits(bound));
    }

    /// <summary>T11 月の歩は、今月の棚から求めたその州の食の代金を渡す（計器の欄 wFoodCost で読む。移りの後の人口動態で必要の和が少し動くので 1% の幅）。変異＝決めた値を渡す→赤。</summary>
    [Fact]
    public void 月の歩は今月の州の食の代金を渡す()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_townfed_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
            var w = sim.World; long cost0 = w.Cost[CostLedger.TownFoodCosts];
            foreach (var r in w.Regions) foreach (var m in r.Markets) m.Price *= 3;   // 決めた値と紛れない値段に置く
            for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
            sim.StepDayOpen(); sim.StepDayDaily(); sim.StepDayClose(); w.FlushLog();   // (2438) 30 日目は月の締めまで＝締めが使った値段のまま手の値を作る（StepDay は締めの直後に財の値段を 1 か月歩かせる）
            var p = Instruments.UrxPdPeek(w);
            Assert.Equal(w.Regions.Count, p.RegionMonths);
            Assert.Equal(w.Regions.Count, w.Cost[CostLedger.TownFoodCosts] - cost0);   // 計算量の台帳：州×月に 1 件
            double want = 0;
            foreach (var r in w.Regions) { var (a, b) = PopDecision.MigrationPair(r); want += (a!.Size + b!.Size) * EconomyStep.FoodCostPerHead(r, w.Coef, w).Value; }
            Rel(want, p.WFoodCost, "渡した食の代金（対の人数の重みの和）", 0.01);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>T12 本物の移りと計器の駆動の行が同じ流れ：1 か月回した国で、農村の層から出た人の実の減り（clsflow＝移りの前後の人数の差）＝urxpd の農村→町の流れ、町の層から出た人＝町→農村の流れ。変異＝移りの式だけに 1.5 倍の食の代金を渡す→赤。</summary>
    [Fact]
    public void 本物の移りの人数は計器の流れと同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_townfed_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
            var w = sim.World; var (rural, urban) = PopDecision.MigrationPair(w.Region);
            foreach (var r in w.Regions) foreach (var g in Catalog.Goods) if (g.Nutrition > 0) r.Markets[g.Id].Price *= 20;   // 食が町の稼ぎより高い盤＝養える人数の側が効く（行きたい側だけだと、差が大きい月は食の代金を変えても流れが動かない）
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            var p = Instruments.UrxPdPeek(w); var moved = Instruments.ClsflowSnapshot(w);
            Assert.NotNull(moved); Assert.True(p.FlowPos + p.FlowNeg > 1e-3, "前提：移りが 0");
            Assert.Equal(w.Regions.Count, p.FedBound);   // 前提：どの州も養える人数の側で決まる
            double Out(int cls) => moved![cls * Instruments.ClsCols + Instruments.ClsRuralUrbanOut];
            Assert.True(Math.Abs(Out(rural!.ClassId) - p.FlowPos) <= 1e-6, $"農村→町：本物 {Out(rural.ClassId):R}・計器 {p.FlowPos:R}");
            Assert.True(Math.Abs(Out(urban!.ClassId) - p.FlowNeg) <= 1e-6, $"町→農村：本物 {Out(urban.ClassId):R}・計器 {p.FlowNeg:R}");
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
