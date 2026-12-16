using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1940) c274pv 人口の谷の線（台帳 A101・上書き 25 (c) ②）の単体の機構の試験：中流の入りと出を 1 つの点で両向きに。
/// x＝層の 1 人あたりの稼ぎ÷点・点＝出し手（労働者）の 1 人あたりの稼ぎ×1.5。入り＝速さ×…×(x−1)（頭打ちなし）・出＝3%×(1−x)×人数（x＜1 の時だけ）。
/// 範囲は中流の全て（官僚・商人・職人で試す）。0÷0（層の稼ぎと点が両方 0）は動かない。
/// 盤面は試験の中で置く：英国の種 41 を 8 四半期回し、社会移動の率を試す道の他は全て 0 にし、稼ぎを手で置く。期待は試験の側で手で書く（エンジンの関数を呼ばない）。
/// 事前登録 measurements/m1940_20261216_prereg_pv.txt。突然変異：μ1 入りの頭打ち min(x−1,1) を戻す→T1・μ2 出に旧の持ち金の閾値を戻す→T2・
/// μ3 出の率を 2 倍→T2・T3・T4・μ4 0÷0 の決まりを外す→T4・μ5 出の範囲から商人と職人を外す→T3・μ6 出の塊を消す（何もしない実装）→T2・T3・T4・
/// μ7 出が人を動かした後の x を読む（州のループの頭の x を使わない）→T5。
/// </summary>
public class MiddleTwoWayTests
{
    private const double Rate = 0.03;      // 中流の出の率（MiddleExitRatePerQuarter の既定）を手で書く
    private const double Premium = 1.5;    // 点の倍率（PromotionPremium の既定）を手で書く

    private static Simulation Board(bool entry, bool exit)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(8);
        var c = sim.World.Coef;
        Assert.Equal(Premium, c.PromotionPremium);
        Assert.Equal(Rate, c.MiddleExitRatePerQuarter.Value);
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.JobSearchRatePerQuarter = new RatePerQuarter(0);
        c.PettyEntryRatePerQuarter = new RatePerQuarter(0); c.CapitalRiseRatePerQuarter = new RatePerQuarter(0);
        c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0);
        c.UpperFallRatePerQuarter = new RatePerQuarter(0);
        if (!entry) c.PromotionSpeedPerQuarter = new RatePerQuarter(0);
        if (!exit) c.MiddleExitRatePerQuarter = new RatePerQuarter(0);
        var r = sim.World.Region;
        Assert.True(r.MeritFromIndex >= 0 && r.BureaucratPopIndex >= 0 && r.MerchantPopIndex >= 0 && r.ArtisanPopIndex >= 0, "盤面に出し手・官僚・商人・職人の席が無い");
        var from = r.Pops[r.MeritFromIndex];
        Assert.True(from.Size > 1e-3, "盤面の出し手が空");
        // 盤面：上の層の学びの充足を 1 に置く（官僚の入りの門＝上の層の学びの充足が、8 四半期の間の入りの形に依らないように・
        // 置かないと入りの頭打ちを戻した突然変異で充足が 0 のまま残り、入りが 0 になって T1 の比まで届かない）
        foreach (var p in r.Pops) if (p.IsModernElite) p.EducationFill = 1.0;
        from.EducationFill = 1.0;
        SetIncome(from, 1.0);   // 点＝1.0×1.5
        // 中流の全ての層を x＝1.2 に置く（出は無い・入りは速さ 0 か x の差が試す層だけになるように試す層の他は後で 0 に置く）
        foreach (int i in Middle(r)) if (r.Pops[i].Size > 1e-9) SetIncome(r.Pops[i], 1.2 * Premium);
        return sim;
    }

    private static int[] Middle(Region r)
        => new[] { r.MeritToIndex, r.TeacherPopIndex, r.BureaucratPopIndex, r.DoctorPopIndex, r.ResearcherPopIndex, r.MerchantPopIndex, r.ArtisanPopIndex }
           .Where(i => i >= 0).ToArray();

    private static void SetIncome(Pop p, double perCap)
    {
        p.EarnedPerMonth = new MoneyPerMonth(perCap * p.Size);
        p.LastEarnedPerMonth = new MoneyPerMonth(perCap * p.Size);
    }

    /// <summary>官僚の層を x に置いて（他の入りの行き先は稼ぎ 0＝入り無し）1 回の社会移動で出し手から官僚へ入った人数。</summary>
    private static double EntryAt(double x)
    {
        var sim = Board(entry: true, exit: false);
        var r = sim.World.Region; var c = sim.World.Coef;
        foreach (int i in Middle(r)) if (r.Pops[i].Size > 1e-9) SetIncome(r.Pops[i], 0.0);
        var b = r.Pops[r.BureaucratPopIndex];
        SetIncome(b, x * Premium);
        double n0 = b.Size;
        Meritocracy.Step(sim.World, c);
        return b.Size - n0;
    }

    /// <summary>idx の層を x に置き（持ち金は平均の 10 倍＝旧の転落の閾値の上）1 回の社会移動で出た人数÷人数。</summary>
    private static double ExitShare(Func<Region, int> pick, double x, double fromIncome = 1.0)
    {
        var sim = Board(entry: false, exit: true);
        var r = sim.World.Region; var c = sim.World.Coef;
        SetIncome(r.Pops[r.MeritFromIndex], fromIncome);
        var p = r.Pops[pick(r)];
        Assert.True(p.Size > 1e-3, $"盤面の {p.ClassName} が空");
        SetIncome(p, x * fromIncome * Premium);
        double n = 0, s = 0;
        foreach (var q in r.Pops) { n += q.Size; s += System.Math.Max(0, q.Savings.Value); }
        p.SetSavings(10.0 * s / n * p.Size);
        double n0 = p.Size;
        Meritocracy.Step(sim.World, c);
        return (n0 - p.Size) / n0;
    }

    [Fact]
    public void T1_入りはxマイナス1に比例し1を超えても頭打ちにならない()
    {
        double e15 = EntryAt(1.5), e2 = EntryAt(2.0), e3 = EntryAt(3.0), e1 = EntryAt(1.0);
        Assert.True(e15 > 1e-9, $"前提：x＝1.5 で官僚へ入らない（{e15:E3}）");
        Assert.True(System.Math.Abs(e1) <= 1e-12, $"x＝1 で入りが 0 でない（{e1:E3}）");
        Assert.True(System.Math.Abs(e2 / e15 - 2.0) <= 1e-6, $"入りが x−1 に比例しない（x＝2 と 1.5 の比 {e2 / e15:R}・期待 2）");
        Assert.True(System.Math.Abs(e3 / e15 - 4.0) <= 1e-6, $"x−1 が 1 を超えた所で頭打ち（x＝3 と 1.5 の比 {e3 / e15:R}・期待 4）");
    }

    [Fact]
    public void T2_官僚の出は率掛ける1マイナスxで持ち金に依らない()
    {
        double d05 = ExitShare(r => r.BureaucratPopIndex, 0.5), d025 = ExitShare(r => r.BureaucratPopIndex, 0.25);
        double d1 = ExitShare(r => r.BureaucratPopIndex, 1.0), d2 = ExitShare(r => r.BureaucratPopIndex, 2.0);
        Assert.True(System.Math.Abs(d05 - Rate * 0.5) <= 1e-9, $"x＝0.5 の出 {d05:R} が 0.03×0.5 でない");
        Assert.True(System.Math.Abs(d025 - Rate * 0.75) <= 1e-9, $"x＝0.25 の出 {d025:R} が 0.03×0.75 でない");
        Assert.True(System.Math.Abs(d1) <= 1e-12, $"x＝1 で出が 0 でない（{d1:E3}）");
        Assert.True(System.Math.Abs(d2) <= 1e-12, $"x＝2 で出が 0 でない（{d2:E3}）");
    }

    [Fact]
    public void T3_出は商人と職人にも同じ形で効く()
    {
        double m = ExitShare(r => r.MerchantPopIndex, 0.4), a = ExitShare(r => r.ArtisanPopIndex, 0.4);
        Assert.True(System.Math.Abs(m - Rate * 0.6) <= 1e-9, $"商人の x＝0.4 の出 {m:R} が 0.03×0.6 でない");
        Assert.True(System.Math.Abs(a - Rate * 0.6) <= 1e-9, $"職人の x＝0.4 の出 {a:R} が 0.03×0.6 でない");
    }

    [Fact]
    public void T4_稼ぎと点が両方0なら動かず層の稼ぎだけ0なら率まで出る()
    {
        double both = ExitShare(r => r.BureaucratPopIndex, 0.0, fromIncome: 0.0);
        double own = ExitShare(r => r.BureaucratPopIndex, 0.0, fromIncome: 1.0);
        Assert.True(System.Math.Abs(both) <= 1e-12, $"0÷0 で出た（{both:E3}）");
        Assert.True(System.Math.Abs(own - Rate) <= 1e-9, $"稼ぎ 0 の層の出 {own:R} が率 0.03 でない");
    }

    /// <summary>官僚を x＝1＋δ に置き、入りと出の両方を効かせた 1 回の社会移動の後の官僚の人数（他の行き先は稼ぎ 0）。</summary>
    private static (double n0, double n1) BothAt(double x, bool exit)
    {
        var sim = Board(entry: true, exit: exit);
        var r = sim.World.Region; var c = sim.World.Coef;
        // 盤面：入りの速さを 200 倍に置く（入った分が官僚の 1 人あたりの稼ぎを x＝1 の下へ薄めるだけの量にする・x−1 が小さいので出し手の人数の限りには届かない）
        c.PromotionSpeedPerQuarter = new RatePerQuarter(200 * c.PromotionSpeedPerQuarter.Value);
        // 他の中流の層は x＝1（入りも出も無い＝出た人が官僚の側へ置かれて数が混ざらない）
        foreach (int i in Middle(r)) if (r.Pops[i].Size > 1e-9) SetIncome(r.Pops[i], 1.0 * Premium);
        var b = r.Pops[r.BureaucratPopIndex];
        SetIncome(b, x * Premium);
        double n0 = b.Size;
        Meritocracy.Step(sim.World, c);
        return (n0, b.Size);
    }

    [Fact]
    public void T5_xが1をわずかに越える層は同じ四半期に入った人をすぐ出さない()
    {
        const double x = 1.001;
        var (n0, onlyIn) = BothAt(x, exit: false);
        var (m0, both) = BothAt(x, exit: true);
        double e = onlyIn - n0;
        Assert.True(System.Math.Abs(m0 - n0) <= 1e-12, "前提：2 つの盤面の官僚の人数が違う");
        // 前提：入った分で 1 人あたりの稼ぎが薄まり、動かした後に数え直せば x が 1 を下回る（稼ぎは人と一緒に運ばれない）
        Assert.True(x * n0 / (n0 + e) < 1.0, $"前提：入り {e:E3} が官僚 {n0:E3} の x を 1 の下へ薄めない＝盤面が試す形になっていない");
        Assert.True(System.Math.Abs(both - onlyIn) <= 1e-9 * System.Math.Max(1.0, onlyIn), $"入りと出を両方効かせると官僚が {onlyIn - both:E3} 減った＝入った人を同じ四半期に出した");
    }
}
