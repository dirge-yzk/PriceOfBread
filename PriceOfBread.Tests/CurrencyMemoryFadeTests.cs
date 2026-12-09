using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1729) c217dv 累積の切り下げの記憶（<see cref="World.CumulativeDevaluation"/>）の出口＝四半期ごとに大人の置き換わり率で薄れる（旗 <see cref="Coefficients.CurrencyMemoryFades"/>）。
/// 事前登録 measurements/m1729_20261209_prereg_dv.txt の門 T0〜T7。盤面は試験の中で置く。率の期待値は試験が POP から自分で組む（<see cref="World.ReplacementRate"/> を呼ばない）。
/// 突然変異（何もしない・旗の読みを外す・月の率・門の読みの後へずらす・標準の率・計器の写しにも薄れ）はどれもどこかの門で赤（measurements/m1729_20261209_mut_dv.txt）。</summary>
[Collection("Instruments")]
public class CurrencyMemoryFadeTests
{
    /// <summary>国の四半期の置き換わり率＝ΣE×3÷Σ(A＋E)（E＝20 歳になって大人に入る人の月の数・A＝大人）。人のいない国は標準の率。</summary>
    private static double OwnRate(World w)
    {
        double e = 0, a = 0;
        foreach (var p in w.AllPops())
        {
            if (!(p.Size > 0)) continue;
            e += p.Size * p.EnteringAdultsMonthly(); a += p.Size * p.AgeShare(Pop.Layout.AdultAge, double.PositiveInfinity);
        }
        e *= Calendar.MonthsPerQuarter;
        return a + e > 1e-9 ? e / (a + e) : Pop.StdReplacementRate(Calendar.MonthsPerQuarter);
    }

    /// <summary>若い層（大人に入る層まで）を半分にした年齢の構成＝標準のピラミッドから外す（国の率≠標準の率）。</summary>
    private static double[] Aged()
    {
        var L = Pop.Layout; var a = new double[2 * L.Bands]; double s = 0;
        for (int b = 0; b < L.Bands; b++) { double v = L.Pyramid[b] * (b <= L.EntryBand ? 0.5 : 1.0); a[2 * b] = a[2 * b + 1] = v / 2; s += v; }
        for (int k = 0; k < a.Length; k++) a[k] /= s;
        return a;
    }

    private static World France(int flag, int seed = 1)
    {
        var w = new Simulation(NationConfig.France().ToScenario((ulong)seed), new NullAgent()).World;
        w.Coef.CurrencyMemoryFades = flag;
        return w;
    }

    private static World Britain(int flag)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], 1789, _ => new NullAgent()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        w.Coef.CurrencyMemoryFades = flag;
        w.Coef.GoldStandardMinFunding = new Share(0); w.Coef.GoldRejoinCoverMargin = 0;   // 支払い率と覆いの門を開けて置く（記憶の門だけを見る）
        w.Coef.CurrencyReformCalmMonths = 0;
        w.MonetaryLaw = MonetaryStandardLaw.Silver;   // 金属本位の法は立てたまま・兌換の外（tp20 F4 の〈加入 ×〉の形）
        w.OnGoldStandard = false;
        return w;
    }

    private static double Line(World w) => w.Coef.CapitalFlightDistrustThreshold * w.NominalOf(w.GdpPerMonth.Value);

    [Fact]
    public void T0_旗の既定は1()
    {
        Assert.Equal(1.0, new Coefficients().CurrencyMemoryFades);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void T1_記憶は四半期ごとに国の置き換わり率で薄れる_旗0は動かない(int flag)
    {
        var w = France(flag);
        foreach (var p in w.AllPops()) p.Ages = Aged();
        Assert.True(Math.Abs(OwnRate(w) - Pop.StdReplacementRate(Calendar.MonthsPerQuarter)) > 1e-4, "前提が崩れた：国の率が標準の率と見分けられない");
        const double m0 = 1e6;
        w.CumulativeDevaluation = m0;
        double expect = m0;
        for (int q = 0; q < 8; q++)
        {
            double r = OwnRate(w);
            Assert.True(r > 0 && r < 0.05, $"前提：四半期の率 {r}");
            Politics.Step(w, w.Coef);
            if (flag == 1) expect *= 1.0 - r;
            Assert.True(Math.Abs(w.CumulativeDevaluation - expect) <= 1e-12 * m0, $"{q + 1} 四半期目：記憶 {w.CumulativeDevaluation:R} ≠ 期待 {expect:R}（旗 {flag}）");
        }
        if (flag == 0) Assert.Equal(m0, w.CumulativeDevaluation);
        else Assert.True(w.CumulativeDevaluation < 0.98 * m0, $"8 四半期で 2% も薄れない（{w.CumulativeDevaluation}）");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void T2_記憶が線の下へ薄れた次の月に兌換の門が開く_旗0は閉じたまま(int flag)
    {
        var w = Britain(flag);
        w.CumulativeDevaluation = Line(w) * 1.004;
        Fiscal.Step(w, w.Coef);
        Assert.False(w.OnGoldStandard, "前提が崩れた：記憶が線の上なのに加入した");
        double r = OwnRate(w);
        Assert.True(r > 0.005, $"前提：薄れで線の下へ戻る率（{r}）");
        Politics.Step(w, w.Coef);
        Fiscal.Step(w, w.Coef);
        if (flag == 1) Assert.True(w.OnGoldStandard, $"薄れて線の下（記憶 {w.CumulativeDevaluation}・線 {Line(w)}）なのに加入しない");
        else Assert.False(w.OnGoldStandard, "旗 0 で記憶が線の上のまま加入した");
    }

    [Fact]
    public void T2c_薄れても線の上なら閉じたまま()
    {
        foreach (int flag in new[] { 0, 1 })
        {
            var w = Britain(flag);
            w.CumulativeDevaluation = Line(w) * 3.0;
            Fiscal.Step(w, w.Coef); Politics.Step(w, w.Coef); Fiscal.Step(w, w.Coef);
            Assert.False(w.OnGoldStandard, $"旗 {flag}：記憶が線の 3 倍（1 四半期の薄れで線の下へ届かない）なのに加入した");
            Assert.True(w.CumulativeDevaluation > Line(w), $"旗 {flag}：1 四半期で記憶が線の下へ落ちた（{w.CumulativeDevaluation}）");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void T3_四半期の末の月に足した切り下げは足した後に同じ四半期の末で薄れる(int flag)
    {
        var cfg = OpeningFixture.Named("フランス");
        cfg.InitialMonetaryLaw = MonetaryStandardLaw.Fiat;
        var sim = new Simulation(cfg.ToScenario(19), new NullAgent());
        var w = sim.World;
        w.Coef.CurrencyMemoryFades = flag;
        int dv = (int)TreasuryCat.Devalue;
        double mb = 0, led = 0, r = 0;
        int checkedMonths = 0;
        for (int m = 0; m < 6; m++)
        {
            double broad = w.BroadMoney.Value;
            w.GovAvgCouponPerYear = new RatePerYear(0.3 * 12.0 * broad / Math.Max(1.0, w.GovDebt.Value));   // 利払いの請求が広義の貨幣の 0.3 倍＝毎月切り下げる赤字（DevaluationCapReliefTests の盤面）
            w.BorrowCooldownMonths = 99; w.Convertibility = 0;
            mb = w.CumulativeDevaluation; double l0 = w.TreasuryLedger[dv];
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            led = w.TreasuryLedger[dv] - l0;
            if (m % 3 != 2)
            {
                if (m >= 3) Assert.True(led > 0, $"前提が崩れた：{m} か月目に切り下げが無い");
                Assert.True(Math.Abs(w.CumulativeDevaluation - mb - led) <= 1e-9 * Math.Max(1.0, w.CumulativeDevaluation), $"{m} か月目：記憶の差 {w.CumulativeDevaluation - mb} が台帳の切り下げ {led} と合わない");
                checkedMonths++;
            }
            else r = OwnRate(w);
        }
        Assert.Equal(4, checkedMonths);
        Assert.True(led > 0 && mb > 0, $"前提が崩れた：2 四半期目の末の月の切り下げ {led}・前の記憶 {mb}");
        double after = w.CumulativeDevaluation;
        if (flag == 0) { Assert.True(Math.Abs(after - (mb + led)) <= 1e-9 * after, $"旗 0：記憶 {after} ≠ 前＋切り下げ {mb + led}"); return; }
        double addThenFade = (mb + led) * (1.0 - r), fadeThenAdd = mb * (1.0 - r) + led, gap = Math.Abs(addThenFade - fadeThenAdd);
        Assert.True(gap > 0, "前提：2 つの順が見分けられる");
        Assert.True(Math.Abs(after - addThenFade) <= 0.1 * gap, $"記憶 {after:R} が〈足す→薄れる〉{addThenFade:R} から差の 1/10 より離れた（差 {gap:R}）");
        Assert.True(Math.Abs(after - fadeThenAdd) >= 0.5 * gap, $"記憶 {after:R} が〈薄れる→足す〉{fadeThenAdd:R} に近い");
    }

    [Fact]
    public void T4_改革の焼きと赦しは薄れた記憶で今の式のまま()
    {
        double Run(int flag, out double gN, out double r, out World w)
        {
            w = Britain(flag);
            gN = w.NominalOf(w.GdpPerMonth.Value);
            w.CumulativeDevaluation = 0.5 * gN;   // 記憶÷月の名目GDP＝0.5（赦しの比は 1 未満＝薄れが比に出る）
            r = OwnRate(w);
            Politics.Step(w, w.Coef);
            w.RequestCurrencyReform(w.ExchangeRate);
            gN = w.NominalOf(w.GdpPerMonth.Value);
            Fiscal.Step(w, w.Coef);
            Assert.Equal(0.0, w.CumulativeDevaluation);   // 赦し 1＝全消し（改革の掛け算は残る）
            Assert.Equal(w.Coef.CurrencyReformCooldownMonths, w.CurrencyReformCooldown);   // 前提：改革が起きた
            return w.Legitimacy;
        }
        double l0 = Run(0, out double g0, out _, out var w0), l1 = Run(1, out double g1, out double r1, out _);
        Assert.Equal(g0, g1);
        double m0 = 0.5 * g0;   // 置いた記憶（旗 0 は薄れない）
        double expect = w0.Coef.CurrencyReformLegitimacyHit * (Math.Min(1.0, m0 / g0) - Math.Min(1.0, m0 * (1.0 - r1) / g1));
        Assert.True(expect > 1e-4, $"前提：正統性の差が見える（{expect}）");
        Assert.True(Math.Abs((l1 - l0) - expect) <= 1e-9, $"正統性の差 {l1 - l0:R} ≠ 改革の打撃×赦しの比の差 {expect:R}");
    }

    [Fact]
    public void T5_式の端()
    {
        var w = France(1);
        w.CumulativeDevaluation = 0;
        Politics.Step(w, w.Coef);
        Assert.Equal(0.0, w.CumulativeDevaluation);
        Assert.False(double.IsNegative(w.CumulativeDevaluation));
        w.CumulativeDevaluation = 1e-300;
        Politics.Step(w, w.Coef);
        Assert.True(w.CumulativeDevaluation > 0 && w.CumulativeDevaluation < 1e-300, $"小さな正の記憶が (0, 前) を外れた（{w.CumulativeDevaluation:R}）");
        var z = France(1, seed: 2);
        foreach (var p in z.AllPops()) p.Size = 0;
        double rz = z.ReplacementRate(Calendar.MonthsPerQuarter);
        Assert.Equal(Pop.StdReplacementRate(Calendar.MonthsPerQuarter), rz);   // 人のいない国は標準の率（有限・0〜1）
        Assert.True(double.IsFinite(1.0 - rz) && rz > 0 && rz < 1);
    }

    [Fact]
    public void T6_プレイヤーとAIは同じ式で_薄れはお金と人を動かさない()
    {
        var cfgs = new[] { NationConfig.Britain(), NationConfig.France() };
        var sim = new MultiNationSim(cfgs, 1789, c => ReferenceEquals(c, cfgs[0]) ? new NullAgent() : new UtilityAgent()) { DiplomacyFrozen = true };
        sim.Diplomacy.Powers[0].IsPlayer = true;
        const double m0 = 2e5;
        foreach (var n in sim.Nations)
        {
            var w = n.World; w.Coef.CurrencyMemoryFades = 1; w.CumulativeDevaluation = m0;
            double r = OwnRate(w);
            Politics.Step(w, w.Coef);
            Assert.True(Math.Abs(w.CumulativeDevaluation - m0 * (1.0 - r)) <= 1e-12 * m0, $"{w.Region.Name}：記憶 {w.CumulativeDevaluation:R} ≠ {m0 * (1.0 - r):R}");
        }
        // 双子（旗 0・旗 1）：Politics.Step の後で、お金と人の量は字で同じ・記憶だけが違う
        World a = France(0, seed: 3), b = France(1, seed: 3);
        a.CumulativeDevaluation = m0; b.CumulativeDevaluation = m0;
        Politics.Step(a, a.Coef); Politics.Step(b, b.Coef);
        static (double, double, double, double, double) Sums(World w)
        {
            double size = 0, sav = 0; foreach (var p in w.AllPops()) { size += p.Size; sav += p.Savings.Value; }
            return (w.Treasury.Value, w.TotalMoney.Value, w.BroadMoney.Value, size, sav);
        }
        Assert.Equal(Sums(a), Sums(b));
        Assert.Equal(m0, a.CumulativeDevaluation);
        Assert.True(b.CumulativeDevaluation < m0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void T7_計器の記憶の2列は旗0で字が同じで旗1は薄れた分だけ下(int flag)
    {
        const ulong seed = 1801;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c217dv_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*");
            try
            {
                var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], seed, _ => new NullAgent()) { DiplomacyFrozen = true };
                foreach (var n in sim.Nations) n.World.Coef.CurrencyMemoryFades = flag;
                Instruments.Phase(sim, seed, "open");
                sim.StartWarmup(quartersOverride: 2);
                Instruments.Phase(sim, seed, "warm");
                sim.Nations[1].World.CumulativeDevaluation += 1e6;   // 仏に記憶を置く（助走の後・最初の写しの月より前）
                try { for (int q = 0; q < 4; q++) { sim.StepQuarter(); Instruments.Quarter(sim, seed, q); } }
                finally { Instruments.Close(sim); }
            }
            finally { Instruments.Configure(null, null); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"fiscal_s{seed}.tsv"));
            var h = lines[0].Split('\t');
            int iN = Array.IndexOf(h, "nation"), iM = Array.IndexOf(h, "monthIndex"), iA = Array.IndexOf(h, "currencyMemoryStock"), iB = Array.IndexOf(h, "currencyMemoryUnfadedStock"),
                iL = Array.IndexOf(h, "currencyMemoryLineStock"), iR = Array.IndexOf(h, "currencyReformFlag");
            Assert.True(iA >= 0 && iB >= 0 && iL >= 0 && iR >= 0, "見出しに記憶の 4 列が無い");
            Assert.Equal(h.Length - 4, iA);   // 末尾の 4 列
            int fr = 0, below = 0, same = 0;
            foreach (var line in lines.Skip(1))
            {
                var c = line.Split('\t');
                Assert.Equal(h.Length, c.Length);
                if (flag == 0) { Assert.Equal(c[iA], c[iB]); same++; }
                if (c[iN] != "フランス") continue;
                fr++;
                Assert.True(double.Parse(c[iL], System.Globalization.CultureInfo.InvariantCulture) > 0, "線の列が正でない");
                double a = double.Parse(c[iA], System.Globalization.CultureInfo.InvariantCulture), b = double.Parse(c[iB], System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(b >= 1e6, $"仏の薄れの無い記憶 {b} が置いた記憶より小さい");
                int mi = int.Parse(c[iM]);
                if (flag == 1 && mi > 3) { Assert.True(a < b, $"月 {mi}：旗 1 の記憶 {a} が薄れの無い記憶 {b} より下でない"); below++; }
            }
            Assert.True(fr >= 10, $"仏の行が少ない（{fr}）");
            if (flag == 1) Assert.True(below >= 6, $"薄れた後の行が少ない（{below}）");
            else Assert.True(same >= 30, $"行が少ない（{same}）");
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
