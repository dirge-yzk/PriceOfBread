using System;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2234) c345tp 門の額と不足の文の番人（事前登録 measurements/m2234_20261224_prereg_tp.txt・設計 §3 の単体の試験 1〜3・9・10）。
/// 〈1 つの一歩は〈門に掛ける額 G〉と〈計 N〉を持つ〉＝可否・理由・不足は G から・消費と正統性の数は N から。段の法は G＝N・率の軸は G＝N×1 四半期の速さ。
/// 期待は手の数・手で書いた式（反対の力の足し算と速さの式を試験の中に書く）で作り、直す側の StepInfo・MoveSpeed から写さない。盤面は試験の中で置く。</summary>
public class GateCostTextTests
{
    private static readonly MethodInfo MoveMethod = typeof(Government).GetMethod("Move", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static World Board()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        sim.Run(8);
        return sim.World;
    }

    // ---- 試験 1（段の法の文の表）は PlayTextTests.門の1行は通る_在庫不足_その他の理由を言い分ける ----

    /// <summary>(2285) 手で書いた×100 の字：整数（四捨五入）・0 より大きいのに 0 になる額だけ切り上げの小数 2 桁。</summary>
    private static string Cents(double v)
    {
        string whole = (v * 100).ToString("F0");
        return v > 0 && whole == "0" ? (Math.Ceiling(Math.Round(v * 10000, 9)) / 100).ToString("F2") : whole;
    }

    // ---- 試験 2：段の法の予告と施行の一致 ----
    [Fact]
    public void 段の法の予告の2つの数は施行の後の使った量と今期の請求の増分と同じ()
    {
        var w = Board(); var c = w.Coef;
        var (axis, inc, level, cost) = PolicyPoliticsTests.FindOpposedStep(w);
        c.MandateWeight = 0.001; w.Legitimacy = 0.95; w.MandateSpentNew = 0; w.MandateSpent = 0;
        w.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(w);
        double stock0 = w.PoliticalCapitalMax;
        var q = Government.StepInfo(w, axis, inc, level);
        Assert.Equal(cost, q.Total, 12);
        Assert.Equal(q.Total, q.Gate, 12);                       // 段の法は G＝N
        Assert.False(q.PerQuarter);
        string line = PlayText.GateLine(w, q);
        PolicyPoliticsTests.SetLawTarget(w, axis, level);
        int before = PolicyPoliticsTests.LawLevel(w, axis);
        Government.Step(w, c);
        Assert.NotEqual(before, PolicyPoliticsTests.LawLevel(w, axis));
        double spent = w.MandateSpent, billed = w.MandateSpentNew;
        Assert.Equal($"制定:可能（政治資本消費:{Cents(Math.Min(q.Total, stock0))}　正統性 −{Cents(q.Total)}）", line);   // (2285) ×100 が 0.5 未満の正の額は小数 2 桁（旧は F0 で 0 と出た）
        Assert.Equal(Math.Min(q.Total, stock0), spent, 12);       // 政治資本は min(N, 残り)
        Assert.Equal(q.Total, billed, 12);                        // 正統性の請求は N の全額
    }

    // ---- 試験 3：率の軸 ----
    private static readonly PolicyAxis[] RateAxes =
        [PolicyAxis.IncomeTax, PolicyAxis.PollTax, PolicyAxis.LandTax, PolicyAxis.ProgressiveTax, PolicyAxis.EducationSpending, PolicyAxis.Coercion, PolicyAxis.Tariff];

    private static double RateNow(World w, PolicyAxis a)
        => a == PolicyAxis.Coercion ? w.MilitarySpending.Value : a == PolicyAxis.Tariff ? w.Tariff : Array.Find(Government.RateLaws, l => l.Axis == a)!.Get(w);

    /// <summary>行き先の率（手で置く）：税・教育費は段 d の値・軍事費は d/4・関税は今の率から ±0.25。</summary>
    private static double RateTo(World w, PolicyAxis a, bool inc, int d)
        => a == PolicyAxis.Tariff ? RateNow(w, a) + (inc ? 0.25 : -0.25) : a == PolicyAxis.Coercion ? d / 4.0 : Government.TaxValue(a, d);

    private static void SetRate(World w, PolicyAxis a, double v)
    {
        if (a == PolicyAxis.Coercion) w.SetMilitarySpending(new Share(v), w.NavalSpendShare);
        else if (a == PolicyAxis.Tariff) w.Tariff = v;
        else Array.Find(Government.RateLaws, l => l.Axis == a)!.Set(w, v);
    }

    private static bool Moves(World w, PolicyAxis a, double cur, double target, bool fullPush)
    {
        object? r = MoveMethod.Invoke(null, [cur, target, w.Coef, w, a, 1.0, true, fullPush, null]);
        return Math.Abs((double)r! - cur) > 1e-15;
    }

    private static void Drained(World w, double max = 1.0)
    {
        w.PoliticalCapitalMax = max; w.MandateSpent = max; w.MandateSpentNew = 0; w.Legitimacy = 0;   // 残り 0・正統性 0＝道二が無い
        w.PoliticalPushBudget = 1.0;
    }

    [Fact]
    public void 率の軸の可否は_Moveが動くかと一致し_不足の量を足すと動き_その9割では動かない()
    {
        int found = 0;
        foreach (var a in RateAxes)
            foreach (bool inc in new[] { true, false })
            {
                var w = Board();
                int cur = a == PolicyAxis.Coercion ? 2 : a == PolicyAxis.Tariff ? 0 : 1;
                SetRate(w, a, a == PolicyAxis.Tariff ? 0.25 : a == PolicyAxis.Coercion ? 0.5 : Government.TaxValue(a, cur));
                Drained(w);
                if (!(PolicyPreferences.NetSupport(w, a, inc) < -0.05)) continue;
                int dest = inc ? cur + 1 : cur - 1;
                if (a != PolicyAxis.Tariff && !Government.LawPrereq(w, a, dest, w.Coef).Ok) continue;   // 前提法で止まる軸は別の試験（前提の文）
                double from = RateNow(w, a), to = RateTo(w, a, inc, dest);
                var q = Government.StepInfo(w, a, inc, dest);
                Assert.True(q.PerQuarter);
                Assert.True(q.Gate > 0 && q.Gate < q.Total, $"{a} {inc}：G は N に速さ（1 未満）を掛けた値");
                Assert.False(q.Ok, $"{a} {inc}：残り 0 で通ると言っている");
                Assert.False(Moves(w, a, from, to, a == PolicyAxis.Coercion && Government.WarStageOpen(w)), $"{a} {inc}：予告は不可だが Move は動いた");
                Assert.Equal(Government.ReasonNoCapitalStock, q.Reason);
                double g = q.Gate;
                // 不足の量（残り 0 なので G そのもの）を足すと次の Move が動く＝予告の可否と同じ
                w.PoliticalCapitalMax = 1.0 + g * 1.000001; w.MandateSpent = 1.0; w.MandateSpentNew = 0;
                Assert.True(Government.StepInfo(w, a, inc, dest).Ok);
                Assert.True(Moves(w, a, from, to, a == PolicyAxis.Coercion && Government.WarStageOpen(w)), $"{a} {inc}：不足を足しても動かない＝予告の額が施行の払いより大きい");
                // その 9 割では動かない
                w.PoliticalCapitalMax = 1.0 + g * 0.9; w.MandateSpent = 1.0; w.MandateSpentNew = 0;
                Assert.False(Government.StepInfo(w, a, inc, dest).Ok);
                Assert.False(Moves(w, a, from, to, a == PolicyAxis.Coercion && Government.WarStageOpen(w)), $"{a} {inc}：不足の 9 割で動いた＝予告の額が施行の払いより小さい");
                found++;
            }
        Assert.True(found >= 3, $"テスト前提が崩れた：純支持が負の率の軸が {found} 本しかない");
    }

    [Fact]
    public void 率の軸の額は手で書いた式と一致する_協力度が負で議会の統制がある盤()
    {
        int found = 0;
        foreach (var a in new[] { PolicyAxis.IncomeTax, PolicyAxis.PollTax, PolicyAxis.LandTax, PolicyAxis.ProgressiveTax, PolicyAxis.EducationSpending, PolicyAxis.Tariff })
            foreach (bool inc in new[] { true, false })
            {
                var w = Board(); var c = w.Coef;
                int cur = a == PolicyAxis.Tariff ? 0 : 1;
                SetRate(w, a, a == PolicyAxis.Tariff ? 0.25 : Government.TaxValue(a, cur));
                c.ParliamentBudgetVeto = 2.0; w.ParliamentControl = 0.8; w.CoopParliamentCrown = -0.5;
                Drained(w);
                w.PoliticalPushBudget = 0.5;                                   // 押す予算 0.5（総動員でない）
                double net = PolicyPreferences.NetSupport(w, a, inc);
                if (!(net < -0.05)) continue;
                int dest = inc ? cur + 1 : cur - 1;
                if (a != PolicyAxis.Tariff && !Government.LawPrereq(w, a, dest, c).Ok) continue;
                double delta = Math.Abs(RateTo(w, a, inc, dest) - RateNow(w, a));
                // 手の式：代価＝|純支持|×消費率・反対の力＝OpposingPower＋（税 4 本だけ）予算闘争 2.0×0.8×0.5・速さ＝基本速さ÷（1＋抵抗の重み×反対の力）×押す予算
                var e = PolicyPreferences.Build(w);
                double resist = PolicyPreferences.OpposingPower(w, a, inc, e);
                if (a is PolicyAxis.IncomeTax or PolicyAxis.PollTax or PolicyAxis.LandTax or PolicyAxis.ProgressiveTax) resist += 2.0 * 0.8 * 0.5;
                double speed = c.PolicyBaseSpeed / (1.0 + c.PolicyResistanceWeight * resist) * 0.5;
                double total = -net * c.MandateSpendRate * delta;
                var q = Government.StepInfo(w, a, inc, dest);
                Assert.True(Math.Abs(total - q.Total) < 1e-12, $"{a} {inc} dest={dest} 手の計 {total} に対し {q.Total}（理由 {q.Reason}・可否 {q.Ok}）");
                Assert.Equal(total * speed, q.Gate, 12);
                found++;
            }
        Assert.True(found >= 2, $"テスト前提が崩れた：純支持が負の軸が {found} 本しかない");
    }

    // ---- (2285) 2 段以上下げる時の床 ----
    [Fact]
    public void 交戦中の軍事費は3段から2段までは下がり_1段へは戦争中は軍を解散できないで止まる()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        var w = sim.Nations[0].World; var me = w.SelfPower!; var foe = sim.Nations[1].World.SelfPower!;
        me.PendingWar = foe; w.Mobilized = true;
        sim.Diplomacy.ResolvePendingWar(me, true, w.Coef);
        Assert.True(w.AtWarNow, "テスト前提が崩れた：交戦中でない");
        w.Coef.WartimeUpkeepFloor = new Share(0.8);
        w.SetMilitarySpending(new Share(0.75), w.NavalSpendShare);          // 3 段（0.75×4＝3）
        w.PoliticalCapitalMax = 1; w.MandateSpent = 0; w.MandateSpentNew = 0; w.Legitimacy = 1;
        // 手の数：床＝今の 0.75×0.8＝0.6 → 0.6×4＝2.4 → 四捨五入で 2 段。2 段へは下がる・1 段へは床を割る
        Assert.True(Government.LawPrereq(w, PolicyAxis.Coercion, 2, w.Coef).Ok);
        var low = Government.LawPrereq(w, PolicyAxis.Coercion, 1, w.Coef);
        Assert.False(low.Ok);
        Assert.Equal("戦争中は軍を解散できない", low.Reason);
        Assert.NotEqual("戦争中は軍を解散できない", Government.StepInfo(w, PolicyAxis.Coercion, false, 2).Reason);   // 3→2 の一歩は床で止まらない
        var stop = Government.StepInfo(w, PolicyAxis.Coercion, false, 1);                                         // 3→1 を一度に置いた時の行き先
        Assert.False(stop.Ok);
        Assert.Equal("戦争中は軍を解散できない", stop.Reason);
    }

    [Fact]
    public void 緊縮の人頭税は2段から1段までは下がり_0段へは緊縮の下限で止まる()
    {
        var w = Board();
        w.Coef.AusterityTaxHike = 0.5; w.AusterityIntensity = 0.3;
        // 手の数：min(1, 0.3×0.5)＝0.15 ÷ 人頭税の上端 0.5＝0.3 → ×3 段＝0.9 → 切り上げて 1 段が下限
        SetRate(w, PolicyAxis.PollTax, Government.TaxValue(PolicyAxis.PollTax, 2));
        w.PoliticalCapitalMax = 1; w.MandateSpent = 0; w.MandateSpentNew = 0; w.Legitimacy = 1;
        Assert.Equal(2, Government.TaxStage(PolicyAxis.PollTax, w.PollTax));
        Assert.True(Government.LawPrereq(w, PolicyAxis.PollTax, 1, w.Coef).Ok);
        var low = Government.LawPrereq(w, PolicyAxis.PollTax, 0, w.Coef);
        Assert.False(low.Ok);
        Assert.Equal("緊縮の下限", low.Reason);
        Assert.NotEqual("緊縮の下限", Government.StepInfo(w, PolicyAxis.PollTax, false, 1).Reason);               // 2→1 は床で止まらない
        var stop = Government.StepInfo(w, PolicyAxis.PollTax, false, 0);                                          // 2→0 を一度に置いた時の行き先
        Assert.False(stop.Ok);
        Assert.Equal("緊縮の下限", stop.Reason);
        w.AusterityIntensity = 0;                                                                                  // 緊縮が 0 なら床は無い（0 段へ下がれる）
        Assert.True(Government.LawPrereq(w, PolicyAxis.PollTax, 0, w.Coef).Ok);
    }

    [Fact]
    public void 総動員の軍事費は押す予算を掛けない_戦時の盤()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        var w = sim.Nations[0].World; var me = w.SelfPower!; var foe = sim.Nations[1].World.SelfPower!;
        me.PendingWar = foe; w.Mobilized = true;
        sim.Diplomacy.ResolvePendingWar(me, true, w.Coef);
        Assert.True(Government.WarStageOpen(w), "テスト前提が崩れた：戦時の総動員になっていない");
        bool found = false;
        for (int s = 1; s <= 4; s++)
            foreach (bool inc in new[] { true, false })
            {
                int dest = inc ? s + 1 : s - 1;
                if (dest < 1 || dest > 4) continue;
                SetRate(w, PolicyAxis.Coercion, s / 4.0);
                Drained(w); w.PoliticalPushBudget = 0.5;
                double net = PolicyPreferences.NetSupport(w, PolicyAxis.Coercion, inc);
                if (!(net < -0.01) || !Government.LawPrereq(w, PolicyAxis.Coercion, dest, w.Coef).Ok) continue;
                var e = PolicyPreferences.Build(w);
                double speed = w.Coef.PolicyBaseSpeed / (1.0 + w.Coef.PolicyResistanceWeight * PolicyPreferences.OpposingPower(w, PolicyAxis.Coercion, inc, e));   // 総動員は押す予算を掛けない
                double total = -net * w.Coef.MandateSpendRate * 0.25;
                var q = Government.StepInfo(w, PolicyAxis.Coercion, inc, dest);
                Assert.True(Math.Abs(total - q.Total) < 1e-12, $"軍事費 {s}→{dest}：手の計 {total} に対し {q.Total}（理由 {q.Reason}）");
                Assert.Equal(total * speed, q.Gate, 12);
                found = true;
            }
        Assert.True(found, "テスト前提が崩れた：戦時の軍事費で純支持が負の向きが無い");
    }

    [Fact]
    public void 教育費を3段から0段へ下げる計は1段の3倍()
    {
        bool found = false;
        foreach (var a in new[] { PolicyAxis.EducationSpending, PolicyAxis.IncomeTax, PolicyAxis.LandTax, PolicyAxis.PollTax, PolicyAxis.ProgressiveTax })
        {
            var w = Board();
            SetRate(w, a, Government.TaxValue(a, 3));
            Drained(w);
            if (!(PolicyPreferences.NetSupport(w, a, false) < -0.05) || !Government.LawPrereq(w, a, 0, w.Coef).Ok) continue;
            var one = Government.StepInfo(w, a, false, 2);
            var three = Government.StepInfo(w, a, false, 0);
            Assert.True(one.Total > 0);
            Assert.Equal(3 * one.Total, three.Total, 12);
            Assert.Equal(3 * one.Gate, three.Gate, 12);
            found = true;
        }
        Assert.True(found, "テスト前提が崩れた：下げる向きの純支持が負の率の軸が無い");
    }

    [Fact]
    public void 率の軸の文は四半期の額と計を言い_残りがあれば可能で計は変わらない()
    {
        var w = Board(); w.Coef.MandateOverStockLegitPower = 2;
        w.PoliticalCapitalMax = 0.25; w.MandateSpent = 0.25; w.MandateSpentNew = 0; w.Legitimacy = 0;
        var blocked = new Government.StepQuote(false, 0.00121, 0.108, Government.ReasonNoCapitalStock, true);
        Assert.Equal("制定:不可（政治資本消費:四半期に 0.13・計 11　政治資本が 0.13 不足）", PlayText.GateLine(w, blocked));
        w.MandateSpent = 0.25 - 0.02;                                        // 残り 0.02＝四半期の払い 0.00121 を払える
        var open = new Government.StepQuote(true, 0.00121, 0.108, "", true);
        Assert.Equal("制定:可能（政治資本消費:四半期に 0.13・計 11　正統性 −11）", PlayText.GateLine(w, open));   // min(N, 残り) は掛けない（間に回復が入る）
        // 関税：純支持 −0.078 → 計 1（0.039×0.25＝0.00975 → 切り上げて 1）
        var tariff = new Government.StepQuote(true, 0.0001, 0.00975, "", true);
        Assert.Contains("計 1　", PlayText.GateLine(w, tariff));
    }

    // ---- (2285) 丸めで 0 に見える額 ----
    [Fact]
    public void 計と正統性は0より大きい額を0と出さない_1以上の字と計0は今までどおり()
    {
        var w = Board();
        w.PoliticalCapitalMax = 0.25; w.MandateSpent = 0; w.MandateSpentNew = 0; w.Legitimacy = 0.9;
        // 計 0.004（×100＝0.4）：残りは足りる。min(計, 残り)＝0.004 も 0.4 の小数 2 桁
        Assert.Equal("制定:可能（政治資本消費:0.40　正統性 −0.40）", PlayText.GateLine(w, new Government.StepQuote(true, 0.004, 0.004, "", false)));
        // 止まる時の計も同じ（資本の残りが 0.003 で計 0.004 は届かない）
        w.MandateSpent = 0.25 - 0.003;
        Assert.Equal("制定:可能（政治資本消費:0.30　正統性 −0.40）", PlayText.GateLine(w, new Government.StepQuote(true, 0.004, 0.004, "", false)));   // min(0.004, 残り 0.003)＝0.3
        Assert.StartsWith("制定:不可（政治資本消費:0.40　", PlayText.GateLine(w, new Government.StepQuote(false, 0.004, 0.004, Government.ReasonNoCapitalStock, false)));
        // 率の軸：四半期の額 0.0004 → 0.04・計 0.004 → 0.40
        Assert.Equal("制定:可能（政治資本消費:四半期に 0.04・計 0.40　正統性 −0.40）", PlayText.GateLine(w, new Government.StepQuote(true, 0.0004, 0.004, "", true)));
        // 計 0 は今までどおり
        Assert.Equal("制定:可能（政治資本消費:0）", PlayText.GateLine(w, new Government.StepQuote(true, 0, 0, "", false)));
        // 計 0.11 は 11 のまま（1 以上の字は変えない）
        w.MandateSpent = 0;
        Assert.Equal("制定:可能（政治資本消費:11　正統性 −11）", PlayText.GateLine(w, new Government.StepQuote(true, 0.11, 0.11, "", false)));
    }

    // ---- 試験 9：政治資本の文 ----
    [Fact]
    public void 政治資本の文は小数1桁_残り18点6を19と丸めない()
    {
        var w = Board();
        w.PoliticalCapitalMax = 0.19; w.MandateSpent = 0.004;
        Assert.Equal("18.6 / 19.0", PlayText.PoliticalCapitalText(w));
    }

    // ---- 試験 10：押せない理由の種類 ----
    [Theory]
    [InlineData("政治資本が 0.13 不足", 1)]
    [InlineData("正統性が 7・政治資本が 7 不足", 1)]
    [InlineData("正統性が 13 不足", 1)]
    [InlineData("賛成不足", 2)]
    [InlineData("前提法：教育法：公教育以上", 0)]
    public void BlockKindは資本と正統性を1_賛成不足を2(string why, int kind)
        => Assert.Equal(kind, PriceOfBread.SimCore.Display.StageGate.BlockKind(why));

    // ---- 試験 8：軍事費の予測 ----
    [Theory]
    [InlineData(200, 0.2, 0, 170)]      // 給与 100・陸 min(80, 50)＝50・海 min(20, 30)＝20
    [InlineData(200, 0.1, 0, 160)]      // 陸 min(90, 50)＝50・海 min(10, 30)＝10
    [InlineData(1000, 0.2, 0, 180)]     // 余りは陸の必要 50・海の必要 30 で切る
    [InlineData(1000, 0.2, 40, 220)]    // 余りから幹部の給与（必要 40）
    [InlineData(120, 0.2, 0, 120)]      // 枠が小さい＝給与 100・陸 16・海 4
    [InlineData(60, 0.2, 40, 60)]       // 枠が給与に届かない＝給与だけ
    public void 軍事費の予測は給与_陸_海_幹部の和(double envelope, double sea, double cadre, double expected)
        => Assert.Equal(expected, Military.MonthlyClaimForecast(envelope, 100, sea, 50, 30, cadre), 9);

    [Theory]
    [InlineData(1e7, 0.3, 210)]    // 枠 1000 万≫請求：給与 100＋陸 70＋海 25＋幹部 15＝210（枠の全額でない）
    [InlineData(5e4, 0.0, 185)]    // 海の割合 0・海の必要 25 でも陸だけに回る：給与 100＋陸 70＋海 0＋幹部 15
    public void 軍事費の予測は枠が請求よりずっと大きい盤で請求の和になる(double envelope, double sea, double expected)
    {
        double f = Military.MonthlyClaimForecast(envelope, 100, sea, 70, 25, 15);
        Assert.Equal(expected, f, 9);
        Assert.True(f < envelope / 100, "テスト前提が崩れた：枠が請求よりずっと大きくない");
    }

    [Fact]
    public void 陸の余りは海へ回らない_陸と海を足してから切らない()
    {
        // 枠 200・給与 100・残り 100・海の割合 0.2：陸 min(80, 50)＝50・海 min(20, 30)＝20＝70。足してから切ると min(100, 80)＝80 になる
        Assert.Equal(50, Military.LandAllocation(100, 0.2, 50), 12);
        Assert.Equal(20, Military.NavalAllocation(100, 0.2, 30), 12);
        Assert.Equal(170, Military.MonthlyClaimForecast(200, 100, 0.2, 50, 30, 0), 12);
    }

    [Fact]
    public void 軍事費の予測は本体が1か月で請求した給与と装備の和と同じ盤で比べられる()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        sim.Run(8);
        var w = sim.World;
        double predicted = Military.MonthlyClaimForecast(w, w.Coef, w.MilitarySpending.Value);
        sim.Run(1);
        double billed = (w.LastSoldierPayPerMonth + w.LastMilitaryClaimPerMonth).Value;
        Assert.True(billed > 0, "テスト前提が崩れた：請求が 0");
        Assert.True(predicted > 0);
        Assert.InRange(predicted / billed, 0.8, 1.25);           // 月をまたぐ値段の動きの幅（同じ割り当ての式を通した値なので桁も形も同じ）
    }
}
