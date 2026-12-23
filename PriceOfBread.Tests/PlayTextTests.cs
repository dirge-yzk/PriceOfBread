using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(410) 画面（法律タブのホバー・階級のホバー）と Runner の play の報告が同じ文言を言う単一ソース <see cref="PlayText"/> の番人。
/// 期待値は文字列のリテラル（実装の式から作らない）。画面側の文言（<c>LawRowVM.StageHint</c> の 2 行目）は PolicyPoliticsTests が同じ文字列を見ている。</summary>
public class PlayTextTests
{
    private static World Board(double max, double used, double legit, double usedNew = 0)
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        w.Coef.MandateOverStockLegitPower = 2;
        w.PoliticalCapitalMax = max; w.MandateSpent = used; w.MandateSpentNew = usedNew; w.Legitimacy = legit;
        return w;
    }

    /// <summary>可否は在庫の門の返り値（PoliticalCapitalAffords）・理由は StockReason で作った答えの 1 行。</summary>
    private static string Line(World w, double n) => PlayText.GateLine(w, Quote(w, n));

    private static Government.StepQuote Quote(World w, double n)
    {
        bool ok = Government.PoliticalCapitalAffords(w, n);
        return new Government.StepQuote(ok, n, n, ok ? "" : Government.StockReason(w, n), false);
    }

    [Fact]
    public void 門の1行は通る_在庫不足_その他の理由を言い分ける()
    {
        Assert.Equal("制定:可能（政治資本消費:0）", PlayText.GateLine(Board(0.5, 0, 0.9), new Government.StepQuote(true, 0, 0, "", false)));
        Assert.Equal("制定:不可（賛成不足）", PlayText.GateLine(Board(0.5, 0, 0.9), new Government.StepQuote(false, 0, 0, Government.ReasonNoMandate, false)));
        // 文言の出所は Government の const（生成側と比較側で散らさない）＝const の値そのものを固定する
        Assert.Equal("政治資本の残りが不足", Government.ReasonNoCapitalStock);
        Assert.Equal("賛成不足", Government.ReasonNoMandate);
        Assert.Equal("正統性が不足", Government.ReasonNoLegitimacy);
        // (2234) 通る・資本で止まる・正統性で止まる・使いかけの 4 通り（上限・使った量・正統性・計 → 文）。数は ×100・不足は切り上げ
        Assert.Equal("制定:可能（政治資本消費:19　正統性 −25）", Line(Board(0.1875, 0, 0.75), 0.25));
        Assert.Equal("制定:不可（政治資本消費:19　政治資本が 7 不足）", Line(Board(0.25, 0.125, 0.75), 0.1875));
        Assert.Equal("制定:不可（政治資本消費:25　政治資本が 7 不足）", Line(Board(0.1875, 0.0625, 0.75), 0.25));
        Assert.Equal("制定:不可（政治資本消費:25　正統性が 7・政治資本が 7 不足）", Line(Board(0.1875, 0.0625, 0.4375), 0.25));
        Assert.Equal("制定:不可（政治資本消費:39　正統性が 13 不足）", Line(Board(0.25, 0, 0.5), 0.39));
    }

    [Fact]
    public void 教育費は額でなく予算の割合と名乗る_置いた率と実効の率を並べる()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        w.Policy.EducationSpendingTarget = 0.5; w.EducationSpending = 0.25;
        Assert.Equal($"教育費（予算の割合） {0.5:P0}　実効 {0.25:P0}", PlayText.EducationSpendingText(w));   // 書式は文化に従う（%の前の空白）＝数の書式だけ同じ書き方   // (452) App の財政の行と play の報告が同じ関数
    }

    [Fact]
    public void 前提で止まったかの述語は1本_政治の門の3つの理由は前提ではない()
    {
        // 政治の門（賛成不足・在庫の不足・正統性の不足）は前提でない／前提法・不可逆の理由は前提／通る・理由なしは前提でない
        foreach (var r in new[] { Government.ReasonNoMandate, Government.ReasonNoCapitalStock, Government.ReasonNoLegitimacy })
        {
            Assert.True(Government.IsPoliticalGateReason(r));
            Assert.False(PlayText.IsPrereqStop(false, r));
        }
        foreach (var r in new[] { "教育法（公教育以上）が前提", "後退不能（支持層が確立済み）", "戦時のみ緩和可", "前段階が必要" })
        {
            Assert.False(Government.IsPoliticalGateReason(r));
            Assert.True(PlayText.IsPrereqStop(false, r));
            Assert.False(PlayText.IsPrereqStop(true, r));   // 通るなら前提で止まっていない
        }
        Assert.False(PlayText.IsPrereqStop(false, ""));
        var w = Board(0.25, 0, 0.5);
        Assert.Equal("制定:不可（政治資本消費:39　正統性が 13 不足）", PlayText.NextStepLine(w, Quote(w, 0.39)));   // 前提の整形へ分かれない
    }

    [Fact]
    public void 前提法の理由は_前提_語_段_へ整形し合わない文はそのまま返す()
    {
        Assert.Equal("前提 教育法:公教育以上", PlayText.FormatPrereq("教育法（公教育以上）が前提"));
        Assert.Equal("前提 参政権:制限選挙以上", PlayText.FormatPrereq("参政権（制限選挙以上）が前提"));
        Assert.Equal("戦時のみ緩和可", PlayText.FormatPrereq("戦時のみ緩和可"));                  // 合わない文は安全側でそのまま
        Assert.Equal("前提法（（入れ子）が前提）が前提", PlayText.FormatPrereq("前提法（（入れ子）が前提）が前提"));   // 入れ子の括弧は変換しない
    }

    [Fact]
    public void 次の一歩の1行は前提で止まったときだけ前提の整形へ分かれる()
    {
        var w = Board(0.5, 0, 0.9);
        Assert.Equal("制定:可能（政治資本消費:31　正統性 −31）", PlayText.NextStepLine(w, new Government.StepQuote(true, 0.31, 0.31, "", false)));
        Assert.Equal("制定:不可（賛成不足）", PlayText.NextStepLine(w, new Government.StepQuote(false, 0, 0, Government.ReasonNoMandate, false)));
        Assert.Equal("制定:不可　前提 教育法:公教育以上", PlayText.NextStepLine(w, new Government.StepQuote(false, 0, 0, "教育法（公教育以上）が前提", false)));
        Assert.Equal("制定:不可　後退不能（支持層が確立済み）", PlayText.NextStepLine(w, new Government.StepQuote(false, 0, 0, "後退不能（支持層が確立済み）", false)));
    }

    [Fact]
    public void 闘争度の目標の2本の名前は画面のホバーの語と同じ2つで重ならない()
    {
        Assert.Equal(["権力の喪失", "飢餓"], PlayText.MilitancyPartNames);   // (1984) 闘争度の目標は 2 項
        Assert.Equal(2, new System.Collections.Generic.HashSet<string>(PlayText.MilitancyPartNames).Count);
    }

    // ---- (1683) テストプレイ〈4 回目〉の報告の直し：期待値は文字列のリテラル（実装の式から作らない） ----

    [Fact]
    public void 税の段の注_目標5パーセントの所得税は0段に丸まり注が出る_丸まらない値では出ない()
    {
        Assert.Contains("0 段に丸まる", PlayText.TaxStageNote(PolicyAxis.IncomeTax, 0.05));   // 0.05÷0.35×3＝0.43→0 段
        Assert.Contains("0 段に丸まる", PlayText.TaxStageNote(PolicyAxis.ProgressiveTax, 0.1));
        Assert.Equal($"（★置いた目標 {0.15:P0} は 3 段の 1 段に丸まり {0.35 / 3:P0} が効く）", PlayText.TaxStageNote(PolicyAxis.IncomeTax, 0.15));   // 0.15÷0.35×3＝1.29→1 段＝効く値 11.7%（(1698) 0 でない段へ丸まる時も注）
        Assert.Equal("", PlayText.TaxStageNote(PolicyAxis.IncomeTax, 0.0));    // 置いていない（0）は丸まりの注でない
        Assert.Equal($"（★置いた目標 {0.25:P0} は 3 段の 2 段に丸まり {1.0 / 3:P0} が効く）", PlayText.TaxStageNote(PolicyAxis.PollTax, 0.25));     // 0.25÷0.5×3＝1.5→2 段＝効く値 33.3%
    }

    [Fact]
    public void 金本位の注_金本位かつ資本移動が自由の時だけ出る()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        w.MonetaryLaw = MonetaryStandardLaw.Gold; w.OnGoldStandard = true; w.CapitalControlLaw = false;
        Assert.Contains("目標は使われない", PlayText.GoldRateNote(w));
        w.CapitalControlLaw = true;
        Assert.Equal("", PlayText.GoldRateNote(w));
        w.CapitalControlLaw = false; w.OnGoldStandard = false;
        Assert.Equal("", PlayText.GoldRateNote(w));
    }

    // ---- (1698) テストプレイ〈6 回目〉の報告の直し ----

    [Fact]
    public void 厭戦の行は交戦中か講和の後も厭戦が残る間だけ出る()
    {
        Assert.True(PlayText.ExhaustionShown(true, 0.0));      // 交戦中は 0 でも出る
        Assert.True(PlayText.ExhaustionShown(false, 0.2));     // 講和の後に 20% 残る
        Assert.False(PlayText.ExhaustionShown(false, 0.0));    // 平時で 0
        Assert.False(PlayText.ExhaustionShown(false, 0.004));  // P0 で 0% と見える幅
    }

    [Fact]
    public void 税の段の注_0でない段に丸まる時も置いた目標と効く値を並べ_段の値ちょうどでは出ない()
    {
        Assert.Equal($"（★置いた目標 {0.10:P0} は 3 段の 1 段に丸まり {1.0 / 6:P0} が効く）", PlayText.TaxStageNote(PolicyAxis.PollTax, 0.10));   // 0.1÷0.5×3＝0.6→1 段＝16.7%
        Assert.Equal("", PlayText.TaxStageNote(PolicyAxis.IncomeTax, 0.35));   // 最上段ちょうど
        Assert.Equal("", PlayText.TaxStageNote(PolicyAxis.PollTax, 0.5));
        Assert.Contains("0 段に丸まる", PlayText.TaxStageNote(PolicyAxis.IncomeTax, 0.05));   // 0 段の文は変えない
    }

    private static World GoldBritain(bool gold)
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        w.MonetaryLaw = gold ? MonetaryStandardLaw.Gold : MonetaryStandardLaw.Silver;
        w.OnGoldStandard = gold; w.CapitalControlLaw = false;
        return w;
    }

    [Fact]
    public void 政策金利の注_8パーセントは5パーセント刻みに丸まり10パーセントが効く_刻みちょうどでは出ない()
    {
        var w = GoldBritain(false);
        w.Policy.InterestRateTarget = 0.08;
        Assert.Equal($"　（★置いた目標 {0.08:P0} は 5% 刻みに丸まり {0.10:P0} が効く）", PlayText.RateStepNote(w));
        w.Policy.InterestRateTarget = 0.10;
        Assert.Equal("", PlayText.RateStepNote(w));
    }

    [Fact]
    public void 政策金利の注_金本位で目標を使わない時は金本位の注だけで丸めの注を重ねない()
    {
        var w = GoldBritain(true);
        w.Policy.InterestRateTarget = 0.08;
        Assert.Contains("目標は使われない", PlayText.GoldRateNote(w));
        Assert.Equal("", PlayText.RateStepNote(w));
        w.CapitalControlLaw = true;   // 目標が使われる＝丸めの注が出る
        Assert.Equal("", PlayText.GoldRateNote(w));
        Assert.Contains("5% 刻みに丸まり", PlayText.RateStepNote(w));
    }

    [Fact]
    public void 技師の招聘は枠と実際の支出を別の数で出す()
    {
        Assert.Equal($"★技師の招聘 {0.5:P0}（枠 1,000・実際の支出 250（直近の四半期）・累計 900）", PlayText.EngineerInviteText(0.5, 1000, 250, 900));
        Assert.Equal($"★技師の招聘 {0.5:P0}（枠 1,000・実際の支出 累計 900）", PlayText.EngineerInviteText(0.5, 1000, null, 900));
    }

    [Fact]
    public void 銀行の行は貸しの残高と金融過熱度を出す()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var line = PlayText.BankLine(w);
        Assert.StartsWith("銀行と信用： 貸しの残高 ", line);
        Assert.Contains("金融過熱度 ", line);
    }

    [Fact]
    public void 戦況の行は交戦中の戦争の戦勝点と経過を自国側の視点で出す()
    {
        var self = new Power { Id = 1, Name = "甲国", WarExhaustion = 0.25 };
        var foe = new Power { Id = 2, Name = "乙国", WarExhaustion = 0.5 };
        var war = new War { A = self, B = foe, Score = 0.4, Months = 7 };
        Assert.Equal($"  交戦中： 乙国　経過 7 か月　自国側の戦勝点 +0.40", PlayText.ActiveWarLine(war, self));
        Assert.DoesNotContain("厭戦", PlayText.ActiveWarLine(war, self));   // (1687) 廃止の名 WarExhaustion を表示も読まない
        var war2 = new War { A = foe, B = self, Score = 0.4, Months = 3 };
        Assert.Contains("自国側の戦勝点 -0.40", PlayText.ActiveWarLine(war2, self));   // B 側から見ると符号が反転
    }

    [Fact]
    public void 関税の注は報復の偏りが0でない時だけ理由を出す()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        w.TariffRetaliationBias = 0;
        Assert.Equal("", PlayText.TariffNote(w));
        w.TariffRetaliationBias = 0.1;
        Assert.Contains("報復の偏り +10%", PlayText.TariffNote(w));
        Assert.Contains("床 " + (-0.25).ToString("P0"), PlayText.TariffNote(w));   // 書式は文化に従う
    }
}
