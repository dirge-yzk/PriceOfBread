using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(1838) c249hl 主食の好む食の割合 λ を月の流れの比で決める機構の試験として入り、(1935) c273ff 食の線 F〈食の混ざり〉で新しい規則の試験へ書き換えた（㉜ の改め）。
/// 事前登録 measurements/m1838_20261213_prereg_hl.txt（元）・measurements/m1935_20261216_prereg_ff.txt（書き換え）。
/// 守る性質（旧の番人から残す物）：混ぜ方を決める予算は月の流れ L＝min(b, 前の月の稼ぎ＋b×その POP の 1 か月の世代の入れ替わりの率)（b＝月の頭の蓄え）・
/// 流れが手元の蓄えを超えれば手元の蓄えで縛る・稼ぎ 0 でも大きい蓄えは入れ替わりの率で均した分だけ効く・食の財の値が全て同じなら予算で混ざりが動かない。借りの入口 F2Short は b のまま（G3）。
/// 新しい規則：1 単位あたりの予算 P＝L÷M（自給 0・M＝主食 5 財の必要の和 1.10×人数）・割合 s_j＝e_j×exp(−(p_j−最安)÷P)÷Σ（籠＝栄養が正の食の財）・1 回目の欲しい量＝M×s_j。
/// 盤面は英国の開幕の首都の州（単一の州）に食の財の値・十分な在庫・POP の蓄えと前の月の稼ぎと年齢の分布（入れ替わりの率 r＝1÷61）を置いた 1 か月（EconomyStep.Run）。
/// 商人の取り分と専売を 0 にした＝買い値は m.Price。缶詰は値 1e6 と置く＝重み exp(−(1e6−0.5)÷P) は倍精度で 0（発見の門の有無に依らず籠に効かない）。
/// 期待はエンジンの関数を呼ばず、試験の側に書き下した手の算術（主食 5 財と肉 2 財の必要量〔goods.json〕と試験が置いた値・Math.Exp）。
/// 観る量＝パンの LastDemand の 2 か月の差（同じ盤面で判定する POP の稼ぎか蓄えだけを替える＝他の POP の買いは消える）。</summary>
[Collection("Instruments")]
public class StapleLambdaFlowTests
{
    readonly ITestOutputHelper _out;
    public StapleLambdaFlowTests(ITestOutputHelper o) => _out = o;

    static readonly int[] Foods = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId, Catalog.PreservedMeatId, Catalog.DriedFishId, Catalog.CannedFoodId];
    static readonly double[] E = [0.55, 0.20, 0.25, 0.06, 0.04, 0.12, 0.10, 0.10];   // goods.json の食の 8 財の基礎の必要量（literal）
    static readonly double[] Px = [2.0, 1.5, 0.5, 0.6, 0.7, 3.0, 2.5, 1e6];          // パンが主食で最も高く野菜が最も安い・肉 2 財はパンより高い・缶詰は籠に効かない
    const double MHead = 0.55 + 0.20 + 0.25 + 0.06 + 0.04;                            // 1 人あたりの市場の必要（主食 5 財）＝1.10
    const double CMin = 1.10 * 0.5;                                                   // 1 人あたりの安い食の費用（G3 の借りの入口・野菜 0.5 を在庫 1e9 で詰める）＝0.55
    const double R = (0.5 / 60.0) / (0.5 + 0.5 / 60.0);                              // 入れ替わりの率＝1÷61（G1d の手の算術・エンジンの GenerationalMix を呼ばない）

    static bool Judged(Region r, int i)
    {
        var p = r.Pops[i];
        if (!(p.Size > 1e-6) || p.ClassId == PopClass.Peasant || i == r.InvestorPopIndex) return false;   // (2104) c315ss 自給の担い手＝農民（割合の基準の欄は消えた）
        foreach (var s in r.Producers) if (s.OwnerPopIndex == i) return false;
        return true;
    }

    /// <summary>判定する POP の年齢の分布を置く（男の 16〜21 歳の層＝11 層の添字 8 に 0.5・男の 21〜31 歳の層＝添字 10 に 0.5）＝入れ替わりの率 r＝1÷61。</summary>
    static void Ages(Region r)
    {
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            var p = r.Pops[i];
            Assert.True(p.Ages.Length == 22, $"年齢の配列が 11 層でない（{p.Ages.Length}）＝盤面の前提が崩れた");
            var x = new double[22]; x[8] = 0.5; x[10] = 0.5; p.Ages = x;
        }
    }

    /// <summary>1 か月だけ回す。判定する POP に 1 人あたりの蓄え b と前の月の稼ぎ e と年齢の分布を置く（他の POP は蓄え 1e12・稼ぎは盤面のまま）。</summary>
    static Region Month(double bHead, double eHead, double[]? px = null)
    {
        bool saved = Instruments.On;
        Instruments.On = false;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            w.Coef.MerchantMargin = 0;
            var r = w.Region;
            r.ArableLand = 1e9; r.HarvestFactor = 1.0; r.WeatherBandFactor = 1.0; r.StateMonopolyMargins = null;
            for (int i = 0; i < Foods.Length; i++) { r.Markets[Foods[i]].Price = (px ?? Px)[i]; r.Markets[Foods[i]].Stock = 1e9; }
            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i];
                if (Judged(r, i)) { p.SetSavings(bHead * p.Size); p.EarnedPerMonth = new MoneyPerMonth(eHead * p.Size); }
                else p.SetSavings(1e12);
            }
            Ages(r);
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return r;
        }
        finally { Instruments.On = saved; }
    }

    static double Bread(Region r) => r.Markets[Catalog.BreadId].LastDemand;

    /// <summary>手の式：1 人あたりの流れ L から P＝L÷1.10、パンの割合 s＝e×exp(−(p−最安)÷P)÷Σ。</summary>
    static double BreadShare(double lHead, double[]? px = null)
    {
        px ??= Px;
        double pUnit = lHead / MHead, pm = px.Min(), sw = 0, sb = 0;
        for (int j = 0; j < Foods.Length; j++) { double w = E[j] * Math.Exp(-(px[j] - pm) / pUnit); sw += w; if (j == 0) sb = w; }
        return sb / sw;
    }

    /// <summary>手の式：1 人あたりの流れ L＝min(b, e＋b×r)。</summary>
    static double Flow(double bHead, double eHead) => Math.Min(bHead, eHead + bHead * R);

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

    /// <summary>籠の費用 Σ s_j p_j が手元の額÷M 以下（縮めない盤面）であることの対照。</summary>
    static void Fits(double bHead, double lHead)
    {
        double pUnit = lHead / MHead, pm = Px.Min(), sw = 0, c = 0;
        for (int j = 0; j < Foods.Length; j++) { double w = E[j] * Math.Exp(-(Px[j] - pm) / pUnit); sw += w; c += w * Px[j]; }
        Assert.True(c / sw * MHead <= bHead, $"盤面の前提が崩れた：籠の費用 {c / sw * MHead} が手元の額 {bHead} を超える");
    }

    [Fact]
    public void G1a_蓄えが大きく稼ぎが小さい時_混ざりは稼ぎの差で動く_差は手の式の割合の差かける市場の必要()
    {
        var r1 = Month(10, 0.8); var r2 = Month(10, 1.0);
        double size = JudgedSize(r1, out int n);
        Fits(10, Flow(10, 0.8));
        double expect = size * MHead * (BreadShare(Flow(10, 1.0)) - BreadShare(Flow(10, 0.8)));
        _out.WriteLine($"判定 {n}・人数 {size:G6}・パンの需要の差 {Bread(r2) - Bread(r1):G10}・期待 {expect:G10}");
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Assert.True(expect > 0, $"対照：稼ぎが増えてパンの割合が増えない盤面 {expect}");
        Rel(expect, Bread(r2) - Bread(r1), 1e-9, "稼ぎ 0.8→1.0 のパンの需要の差");
    }

    [Fact]
    public void G1b_蓄えが大きくても稼ぎが0なら流れは蓄えかける入れ替わりの率だけ_稼ぎ5との差は手の式()
    {
        var r0 = Month(10, 0); var r5 = Month(10, 5);
        double size = JudgedSize(r0, out int n);
        Fits(10, Flow(10, 0));
        double expect = size * MHead * (BreadShare(Flow(10, 5)) - BreadShare(Flow(10, 0)));   // 稼ぎ 0：L＝10r（蓄え 10 の全額ではない）・稼ぎ 5：L＝5＋10r
        _out.WriteLine($"判定 {n}・パンの需要 稼ぎ 0 {Bread(r0):G10}・稼ぎ 5 {Bread(r5):G10}・期待の差 {expect:G10}");
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Assert.True(BreadShare(10) - BreadShare(Flow(10, 0)) > 1e-3, "対照：蓄えの全額で混ぜた形と区別できない盤面");
        Rel(expect, Bread(r5) - Bread(r0), 1e-9, "稼ぎ 0→5 のパンの需要の差");
    }

    [Fact]
    public void G1c_流れが手元の蓄えを超える時_混ざりは手元の蓄えで解く_稼ぎ5と50は同じ()
    {
        var r0 = Month(3.0, 0); var r5 = Month(3.0, 5); var r50 = Month(3.0, 50);
        double size = JudgedSize(r0, out int n);
        Fits(3.0, 3.0); Fits(3.0, Flow(3.0, 0));
        double expect = size * MHead * (BreadShare(3.0) - BreadShare(Flow(3.0, 0)));   // 稼ぎ 5 と 50：L＝min(3, 5＋3r)＝3（手元の蓄え）
        _out.WriteLine($"判定 {n}・パンの需要 稼ぎ 0 {Bread(r0):G10}・5 {Bread(r5):G10}・50 {Bread(r50):G10}・期待の差 {expect:G10}");
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Assert.Equal(Bread(r5), Bread(r50));
        Rel(expect, Bread(r5) - Bread(r0), 1e-9, "蓄え 3 の稼ぎ 0→5 のパンの需要の差");
    }

    /// <summary>(1838) 腕の前の反証役の指摘 1 で足した G1d：蓄えを均した項 b×r を縛る。判定する POP の年齢の分布を試験が置く
    /// （男の 16〜21 歳の層＝11 層の添字 8 に 0.5・男の 21〜31 歳の層＝添字 10 に 0.5）＝r は手で書き下せる：
    /// 1 か月に大人へ入る割合 e＝0.5÷（5 年×12 か月）・大人（21 歳以上）の割合 a＝0.5・r＝e÷(a＋e)＝1÷61。
    /// 稼ぎ 0 で蓄え B＝61×0.8 と 61×1.2（1 人あたり）＝L＝b×r が 0.8 と 1.2＝パンの割合の差は手の式。</summary>
    [Fact]
    public void G1d_稼ぎが0でも大きい蓄えは世代の入れ替わりの率で均した分だけ混ざりに効く()
    {
        var r1 = Month(0.8 / R, 0); var r2 = Month(1.2 / R, 0);
        double size = JudgedSize(r1, out int n);
        Fits(0.8 / R, 0.8);
        double expect = size * MHead * (BreadShare(1.2) - BreadShare(0.8));
        _out.WriteLine($"判定 {n}・r {R:G10}・パンの需要 {Bread(r1):G10}→{Bread(r2):G10}・差 {Bread(r2) - Bread(r1):G10}・期待 {expect:G10}");
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        Assert.True(expect > 0, $"対照：蓄えが増えてパンの割合が増えない盤面 {expect}");
        Rel(expect, Bread(r2) - Bread(r1), 1e-9, "稼ぎ 0 の蓄え 61×0.8→61×1.2 のパンの需要の差");
    }

    [Fact]
    public void G2_食の財の値が全て同じなら_混ざりはeの比のまま_稼ぎで動かない()
    {
        double[] flat = [0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 1e6];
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
            w.Coef.MerchantMargin = 0;
            coef(w.Coef);
            var r = w.Region;
            r.ArableLand = 1e9; r.HarvestFactor = 1.0; r.WeatherBandFactor = 1.0; r.StateMonopolyMargins = null;
            for (int i = 0; i < 5; i++) { r.Markets[Foods[i]].Price = Px[i]; r.Markets[Foods[i]].Stock = 1e9; }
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
