using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(1838) c249hl 主食の好む食の割合 λ を月の流れの比で決める機構の試験 G1a・G1b・G1c・G1d・G2・G3。事前登録 measurements/m1838_20261213_prereg_hl.txt。
/// λ の比べに使う予算＝min(b, 前の月の稼ぎ＋b×その POP の 1 か月の世代の入れ替わりの率)（b＝月の頭の蓄え）。借りの入口 F2Short は b のまま。
/// 盤面は英国の開幕の首都の州（単一の州）に主食 5 財の値・十分な在庫・POP の蓄えと前の月の稼ぎを置いた 1 か月（EconomyStep.Run）。商人の取り分と専売を 0 にした＝買い値は m.Price。
/// 期待はエンジンの関数を呼ばず、試験の側に書き下した手の算術（主食 5 財の必要量 0.55・0.20・0.25・0.06・0.04〔goods.json〕と試験が置いた値）。
/// 観る量＝パンの LastDemand（1 回目の好む食の買い＝λ×市場の必要）の 2 か月の差（同じ盤面で判定する POP の稼ぎか蓄えだけを替える＝他の POP の買いは消える）。</summary>
[Collection("Instruments")]
public class StapleLambdaFlowTests
{
    readonly ITestOutputHelper _out;
    public StapleLambdaFlowTests(ITestOutputHelper o) => _out = o;

    static readonly int[] Staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly double[] E = [0.55, 0.20, 0.25, 0.06, 0.04];   // goods.json の主食 5 財の基礎の必要量（literal）
    static readonly double[] Px = [2.0, 1.5, 0.5, 0.6, 0.7];        // パンが最も高く野菜が最も安い
    const double CPref = 0.55 * 2.0 + 0.20 * 1.5 + 0.25 * 0.5 + 0.06 * 0.6 + 0.04 * 0.7;   // 1 人あたりの好む食の費用＝1.589
    const double CMin = 1.10 * 0.5;                                                         // 1 人あたりの安い食の費用＝0.55

    static bool Judged(Region r, int i)
    {
        var p = r.Pops[i];
        if (!(p.Size > 1e-6) || p.SubsistenceBasis > 0 || i == r.InvestorPopIndex) return false;
        foreach (var s in r.Producers) if (s.OwnerPopIndex == i) return false;
        return true;
    }

    /// <summary>1 か月だけ回す。判定する POP に 1 人あたりの蓄え b と前の月の稼ぎ e を置く（他の POP は蓄え 1e12・稼ぎは盤面のまま）。</summary>
    static Region Month(double bHead, double eHead, double[]? px = null, Action<Coefficients>? coef = null, Action<Region>? setup = null)
    {
        bool saved = Instruments.On;
        Instruments.On = false;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            w.Coef.StapleTwoTier = 1; w.Coef.MerchantMargin = 0; w.Coef.GuildRentPremium = 0;
            coef?.Invoke(w.Coef);
            var r = w.Region;
            r.ArableLand = 1e9; r.HarvestFactor = 1.0; r.WeatherBandFactor = 1.0; r.StateMonopolyMargins = null;
            for (int i = 0; i < 5; i++) { r.Markets[Staples[i]].Price = (px ?? Px)[i]; r.Markets[Staples[i]].Stock = 1e9; }
            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i];
                if (Judged(r, i)) { p.SetSavings(bHead * p.Size); p.EarnedPerMonth = new MoneyPerMonth(eHead * p.Size); }
                else p.SetSavings(1e12);
            }
            setup?.Invoke(r);
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return r;
        }
        finally { Instruments.On = saved; }
    }

    static double Bread(Region r) => r.Markets[Catalog.BreadId].LastDemand;

    /// <summary>判定する POP の人数の和（自給 0 の前提も確かめる）。</summary>
    static double JudgedSize(Region r, out int n)
    {
        double s = 0; n = 0;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            Assert.True(r.Pops[i].SubsistenceShare == 0.0, $"{r.Pops[i].ClassName} の自給の割合が 0 でない＝盤面の前提が崩れた");
            s += r.Pops[i].Size; n++;
        }
        return s;
    }

    static void Rel(double expect, double actual, double tol, string what)
        => Assert.True(Math.Abs(expect - actual) <= tol * Math.Max(1e-12, Math.Abs(expect)), $"{what}：期待 {expect:R}／実際 {actual:R}");

    [Fact]
    public void G1a_蓄えが大きく稼ぎが小さい時_λは稼ぎの差で動く_差は稼ぎの差かける必要割る費用の差()
    {
        var r1 = Month(10, 0.8); var r2 = Month(10, 1.0);
        double size = JudgedSize(r1, out int n);
        double expect = size * (1.0 - 0.8) * 0.55 / (CPref - CMin);   // 両方の月の λ は 0〜1 の間（b×r は同じ B で消える）
        _out.WriteLine($"判定 {n}・人数 {size:G6}・パンの需要の差 {Bread(r2) - Bread(r1):G10}・期待 {expect:G10}");
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Rel(expect, Bread(r2) - Bread(r1), 1e-9, "稼ぎ 0.8→1.0 のパンの需要の差");
    }

    [Fact]
    public void G1b_蓄えが好む食の費用を超えても稼ぎが0なら好む食を買わない_主食の払いは蓄えの全額に届かない()
    {
        var r0 = Month(10, 0); var r5 = Month(10, 5);
        double size = JudgedSize(r0, out int n);
        double expect = size * 0.55;   // 稼ぎ 0：b_λ＝10r＜C_min で λ＝0（主食の払い＝C_min×人数＝0.55×人数＜蓄え 10×人数）・稼ぎ 5：b_λ≧C_pref で λ＝1
        _out.WriteLine($"判定 {n}・パンの需要 稼ぎ 0 {Bread(r0):G10}・稼ぎ 5 {Bread(r5):G10}");
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Rel(expect, Bread(r5) - Bread(r0), 1e-9, "稼ぎ 0→5 のパンの需要の差（λ 0→1）");
    }

    [Fact]
    public void G1c_流れが手元の蓄えを超える時_λは手元の蓄えで解く_予算の恒等式()
    {
        var r0 = Month(1.0, 0); var r5 = Month(1.0, 5);
        double size = JudgedSize(r0, out int n);
        double lam = (1.0 - CMin) / (CPref - CMin);   // 稼ぎ 5：b_λ＝min(1.0, 5＋r)＝1.0・稼ぎ 0：b_λ＝r＜C_min で λ＝0
        _out.WriteLine($"判定 {n}・λ {lam:G10}・パンの需要の差 {Bread(r5) - Bread(r0):G10}");
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Rel(size * lam * 0.55, Bread(r5) - Bread(r0), 1e-9, "蓄え 1.0 の稼ぎ 0→5 のパンの需要の差");
    }

    /// <summary>(1838) 腕の前の反証役の指摘 1 で足した G1d：蓄えを均した項 b×r を縛る。判定する POP の年齢の分布を試験が置く
    /// （男の 16〜21 歳の層＝11 層の添字 8 に 0.5・男の 21〜31 歳の層＝添字 10 に 0.5）＝r は手で書き下せる：
    /// 1 か月に大人へ入る割合 e＝0.5÷（5 年×12 か月）・大人（21 歳以上）の割合 a＝0.5・r＝e÷(a＋e)＝1÷61。
    /// 稼ぎ 0 で蓄え B＝61×0.8 と 61×1.2（1 人あたり）＝b×r が 0.8 と 1.2（C_min 0.55 と C_pref 1.589 の間）＝λ の差は 0.4÷(C_pref−C_min)。</summary>
    [Fact]
    public void G1d_稼ぎが0でも大きい蓄えは世代の入れ替わりの率で均した分だけ好む食に回る()
    {
        const double e = 0.5 / 60.0, a = 0.5, rr = e / (a + e);   // 手の算術（エンジンの GenerationalMix を呼ばない）
        static void ages(Region r)
        {
            for (int i = 0; i < r.Pops.Count; i++)
            {
                if (!Judged(r, i)) continue;
                var p = r.Pops[i];
                Assert.True(p.Ages.Length == 22, $"年齢の配列が 11 層でない（{p.Ages.Length}）＝盤面の前提が崩れた");
                var x = new double[22]; x[8] = 0.5; x[10] = 0.5; p.Ages = x;
            }
        }
        var r1 = Month(0.8 / rr, 0, setup: ages); var r2 = Month(1.2 / rr, 0, setup: ages);
        double size = JudgedSize(r1, out int n);
        double expect = size * (1.2 - 0.8) * 0.55 / (CPref - CMin);
        _out.WriteLine($"判定 {n}・r {rr:G10}・パンの需要 {Bread(r1):G10}→{Bread(r2):G10}・差 {Bread(r2) - Bread(r1):G10}・期待 {expect:G10}");
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Rel(expect, Bread(r2) - Bread(r1), 1e-9, "稼ぎ 0 の蓄え 61×0.8→61×1.2 のパンの需要の差");
    }

    [Fact]
    public void G2_好む食が安い食より高くなければ_λは1のまま_稼ぎで動かない()
    {
        double[] flat = [0.5, 0.5, 0.5, 0.5, 0.5];
        var r0 = Month(10, 0, flat); var r5 = Month(10, 5, flat);
        JudgedSize(r0, out int n);
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Assert.True(Bread(r0) > 0, $"パンの需要が 0＝対照が無い {Bread(r0)}");
        Assert.Equal(Bread(r0), Bread(r5));
    }

    [Fact]
    public void G3_借りの入口は月の頭の蓄えで計る_安い食の費用との差だけ借りる()
    {
        void credit(Coefficients c) { c.PopDebtDriven = 1; c.HouseholdCreditMonths = 1e6; }
        double[] before = [];
        var r = MonthWithDebt(0.3, 0.1, credit, out before);
        double size = 0; int n = 0; double got = 0;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            n++; size += r.Pops[i].Size; got += r.Pops[i].Debt.Value - before[i];
        }
        _out.WriteLine($"判定 {n}・借りの増え {got:G10}・期待 {(CMin - 0.3) * size:G10}");
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Rel((CMin - 0.3) * size, got, 1e-9, "判定する POP の借りの増え（C_min−b）");
    }

    static Region MonthWithDebt(double bHead, double eHead, Action<Coefficients> coef, out double[] debtBefore)
    {
        bool saved = Instruments.On;
        Instruments.On = false;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            w.Coef.StapleTwoTier = 1; w.Coef.MerchantMargin = 0; w.Coef.GuildRentPremium = 0;
            coef(w.Coef);
            var r = w.Region;
            r.ArableLand = 1e9; r.HarvestFactor = 1.0; r.WeatherBandFactor = 1.0; r.StateMonopolyMargins = null;
            for (int i = 0; i < 5; i++) { r.Markets[Staples[i]].Price = Px[i]; r.Markets[Staples[i]].Stock = 1e9; }
            debtBefore = new double[r.Pops.Count];
            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i];
                if (Judged(r, i)) { p.SetSavings(bHead * p.Size); p.EarnedPerMonth = new MoneyPerMonth(eHead * p.Size); }
                else p.SetSavings(1e12);
                debtBefore[i] = p.Debt.Value;
            }
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return r;
        }
        finally { Instruments.On = saved; }
    }
}
