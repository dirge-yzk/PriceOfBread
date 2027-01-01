using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// テーマD（貨幣金融の価格・バランスシート層）の dormant 配線検証。
/// 既定（全係数0/恒等値）は現行恒等＝較正中立（142本体が担保）。有効化時の保存則を確認する。
/// 特に**不換シニョリッジ(FiatIssueFrac)はBaseMoneyを増やす唯一の新発行源**＝Invariantsのexpectedに CumulativeFiatIssued を算入した整合を直接検証する。
/// </summary>
public class MoneyThemeTests
{
    [Fact]
    public void テーマD_既定係数が方針どおり()   // 休眠復旧2026-07-08 第(iii)段：国債二次流通・Fisherデフレ側・福祉クランプを有効化（トリアージ文書の提案値）
    {
        var c = new Coefficients();
        // 金利doc B4（2026-07-30・点火）：借り手(投資家)と預金者(全pop)が別階級になり、金利が分配のレバーになる。
        // 金利doc B4（2026-07-30）＝**点火を試み、実測で差し戻した**。docの値(0.02/0.16＝年2〜10%)で `MobilityTests.教育市場は…` が
        // 190.3 →（1/8）23.7 →（満額）5.6 の構造的崩壊（seed60/61でも4.6＝軌道ノイズでない）。1/16 は単体で緑だが同クラス同時実行で22.4＝赤。
        // 診断＝利息が**残高ストック**に課され支払いが**借り手の現金ストック**から取られる（与信を投資に回した借り手ではクランプが常時binding）。
        // 機構の作り直し（課税ベースを当期利潤へ／不足分を債務へ繰延）を経て #17 較正で点火する。B3（除数 /30→/360 の是正）は恒等なので既に入っている。
        Assert.Equal(0.5, c.BondLossConfWeight);    // 第(iii)段有効化（国債暴落→銀行信頼＝ドゥームループ）
        Assert.Equal(0.25, c.GoldCoverMin.Value);         // 第(iv)段有効化2026-07-10（キュー1）：実測レンジ（健全帯中央0.52/p1 0.43・危機の谷≦0.21）→0.25＝下回り≈0.1%＝稀な兌換停止クライシス
        Assert.Equal(0.2, c.FiatIssueFrac.Value);         // リアリティ群採用2026-07-18＝不換シニョリッジ
        Assert.Equal(-0.02, c.FisherDeflationFloor);          // 第(iii)段有効化（デフレ→低名目金利）
        // WelfarePensionClampToTreasury（破産国は福祉を払えない）は 2026-09-28 に削除＝福祉・年金は請求×国家の支払い率 r（支払いの一元化 段2-1）
    }

    [Fact]
    public void テーマD_全係数有効化でも貨幣保存と境界が保たれる()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent());
        var c = sim.World.Coef;
        c.BondLossConfWeight = 0.3;                          // 国債二次流通の評価損
        c.GoldCoverMin = new(0.5);                               // 兌換準備カバー率ゲート
        c.FiatIssueFrac = new Share(0.5);                               // 不換シニョリッジ（BaseMoney増＝Invariants整合を試す）
        var ex = Record.Exception(() => sim.Run(200));
        Assert.Null(ex);   // §11.6 貨幣保存(基礎貨幣＝baseline+交易+鋳造+不換発行)・非負境界が全ティック保持＝シニョリッジの台帳算入が正しい
        Assert.True(sim.World.TotalPopulation > 0, "人口が消えた");
    }

    [Fact]
    public void 不換シニョリッジ_有効化で新規発行が積まれ貨幣保存が整合()
    {
        var sim = new Simulation(OpeningFixture.Named("フランス").ToScenario(13), new NullAgent());   // ★(332) 開幕の国庫・国債を絶対額で持つ盤面
        sim.World.Policy.MonetaryTarget = 0;   // 不換に固定＝赤字を切り下げで埋める→シニョリッジが発火
        Assert.True(OpeningFixture.SeedCouponFromDebt(sim.World));   // (2245) 本編と同じ残高の式のクーポン（開幕の国債 470000 ÷ 年の名目 GDP の債務の年から出る）＝利払いが歳入を超える慢性赤字を盤で置く（赤字なしでは devalue が発火しない）。旧の手置き 0.08 は式の値と別の数だった。(2232) 盤の前提の直し：旧の〈治安維持力 20000〉は歳出を動かしておらず、赤字は旧の金利の水準から出ていた
        sim.World.Coef.FiatIssueFrac = new Share(0.6);
        {   // (2255) 0 の 298：盤の前提＝利払い÷歳入が 1 を超える（慢性赤字）。同じ盤をもう 1 つ組み 1 か月だけ進めて読む（本体の盤は進めない＝軌道を変えない）。クーポンが 0 に落ちる・赤字が消えると赤
            var probe = new Simulation(OpeningFixture.Named("フランス").ToScenario(13), new NullAgent());
            probe.World.Policy.MonetaryTarget = 0;
            Assert.True(OpeningFixture.SeedCouponFromDebt(probe.World));
            probe.World.Coef.FiatIssueFrac = new Share(0.6);
            probe.Run(1);
            double interest = probe.World.LastInterestPerMonth.Value, revenue = probe.World.LastRevenuePerMonth.Value;
            Assert.True(revenue > 0 && interest > revenue, $"前提が崩れた：利払い÷歳入が 1 を超えない（利払い {interest:F1}・歳入 {revenue:F1}）＝devalue が発火する赤字の盤でない");
        }
        var ex = Record.Exception(() => sim.Run(240));
        Assert.Null(ex);   // 新発行ぶんをexpectedに算入できているか（破れれば MoneyConservation 例外）
        Assert.True(sim.World.CumulativeFiatIssued.Value > 0, "不換新規発行(CumulativeFiatIssued)が積まれていない＝シニョリッジ経路が発火していない");
    }
}
