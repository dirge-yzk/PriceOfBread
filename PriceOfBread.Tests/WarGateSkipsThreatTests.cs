using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1697) c206gt 開戦の門（Diplomacy.WarGateOpen）で、内訳の Threat（大きい国であることから来る緊張）の分を戦う理由に数えない（旗は消した・旧の道は突然変異で見る）の機構の番人。
/// 事前登録 measurements/m1697_20261208_prereg_gt.txt [4] の G1〜G7。盤面は試験の中で置く（緊張は SeedTension で 0 に置いてから理由ごとに足す）。
/// 期待は盤面に置いた理由と量から書き、門の式を期待の側で写さない。</summary>
public class WarGateSkipsThreatTests
{
    private static readonly int[] NonQuarterMonths = [1, 2, 4, 5, 7, 8, 10, 11];

    /// <summary>フランスとイギリス（外交は止める・届かない組で門を閉じない＝DefendProjectionMin 0）。緊張は 0 に置き直す。</summary>
    private static (MultiNationSim Sim, Power A, Power B) Pair()
    {
        var sim = new MultiNationSim([OpeningFixture.Named("フランス"), OpeningFixture.Named("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.Coef.DefendProjectionMin = 0;
        foreach (var n in sim.Nations) n.World.SelfPower!.WarExhaustion = 0;
        var a = sim.Nations[0].World.SelfPower!; var b = sim.Nations[1].World.SelfPower!;
        sim.Diplomacy.SeedTension(a, b, 0);
        return (sim, a, b);
    }

    /// <summary>イギリス・プロイセン・フランス・ロシア（DiplomacyPendingTests と同じ盤面）。</summary>
    private static MultiNationSim Board()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France(), NationConfig.Russia()], seed: 1789);
        return sim;
    }

    private static double Why(Diplomacy d, Power a, Power b, TensionReason r)
    {
        foreach (var (reason, v) in d.TensionBreakdown(a, b)) if (reason == r) return v;
        return 0;
    }

    private static double WhySum(Diplomacy d, Power a, Power b) => d.TensionBreakdown(a, b).Sum(x => x.Value);

    /// <summary>緊張を 190 に保つ（歩みの中の減衰を打ち消す）。足す分は指定の理由だけ。</summary>
    private static void Hold(Diplomacy d, Power me, Power foe, TensionReason r)
    {
        double t = d.Tension(me, foe);
        if (t < 190) d.AddTension(me, foe, 190 - t, r);
    }

    [Fact]
    public void G1_Threatだけで水準を越えた組は門が閉じる()
    {
        {
            var (sim, a, b) = Pair();
            var d = sim.Diplomacy; var c = sim.Coef;
            d.AddTension(a, b, 190, TensionReason.Threat);
            Assert.True(d.Tension(a, b) >= c.WarDeclareTension, "前提が崩れた：緊張が水準に届いていない");
            Assert.True(Why(d, a, b, TensionReason.Threat) == d.Tension(a, b), "前提が崩れた：緊張の全てが Threat でない");
            Assert.False(d.WarGateOpen(a, b, c));
        }
    }

    [Fact]
    public void G2_Threat以外の理由で越えた組は開き_Threatとの和だけで越えた組は閉じる()
    {
        // (他の理由の量, Threat の量, 旗 1 で開くか)：期待は置いた量から書く（他の理由だけで 140 以上なら開く）
        foreach (var (prov, threat, open1) in new[] { (150.0, 0.0, true), (100.0, 90.0, false), (150.0, 40.0, true) })
            {
                var (sim, a, b) = Pair();
                var d = sim.Diplomacy; var c = sim.Coef;
                d.AddTension(a, b, prov, TensionReason.Provocation);
                if (threat > 0) d.AddTension(a, b, threat, TensionReason.Threat);
                Assert.Equal(prov + threat, d.Tension(a, b), 9);   // 前提：クランプに当たらない
                Assert.True(d.Tension(a, b) >= c.WarDeclareTension, "前提が崩れた：緊張が水準に届いていない");
                Assert.Equal(open1, d.WarGateOpen(a, b, c));
            }
    }

    [Fact]
    public void G3_プレイヤーの組もThreatだけでは最後通牒の待ちが積まれない()
    {
        {
            var sim = Board(); var d = sim.Diplomacy; var c = sim.Coef;
            var me = sim.Nations[1].World.SelfPower!; var hot = sim.Nations[3].World.SelfPower!;   // プロイセン（プレイヤー）とロシア
            me.IsPlayer = true;
            d.SeedTension(me, hot, 0);
            for (int i = 0; i < c.WarTriggerMonths; i++)
            {
                Hold(d, me, hot, TensionReason.Threat);
                Assert.True(d.Tension(me, hot) - Why(d, me, hot, TensionReason.Threat) < c.WarDeclareTension, "前提が崩れた：Threat の他の理由だけで水準に届いた");
                d.Step(c, NonQuarterMonths[i]);
            }
            Assert.False(me.PendingWar == hot);
            Assert.False(d.IsAtWar(me, hot));   // プレイヤーの組は宣戦でも待ちでもなく何もない
        }
    }

    [Fact]
    public void G4_最後通牒の待ちの根拠もThreatの分を除いて読む_Threatだけで保った待ちは時計が満ちた別の組に置き換わる()
    {
        {
            var sim = Board(); var d = sim.Diplomacy; var c = sim.Coef;
            var me = sim.Nations[1].World.SelfPower!; var br = sim.Nations[0].World.SelfPower!; var ru = sim.Nations[3].World.SelfPower!;
            me.IsPlayer = true;
            me.PendingWar = br;
            d.SeedTension(me, br, 0); d.SeedTension(me, ru, 0);
            for (int i = 0; i < c.WarTriggerMonths; i++)
            {
                Hold(d, me, br, TensionReason.Threat);        // 待ちの相手（イギリス）は Threat だけで保つ
                Hold(d, me, ru, TensionReason.Provocation);   // 別の組（ロシア）は Threat でない理由で保つ
                Assert.True(d.Tension(me, br) - Why(d, me, br, TensionReason.Threat) < c.WarDeclareTension, "前提が崩れた：イギリスの組が Threat の他の理由だけで水準に届いた");
                Assert.True(d.Tension(me, ru) - Why(d, me, ru, TensionReason.Threat) >= c.WarDeclareTension, "前提が崩れた：ロシアの組の Threat でない理由が水準に届いていない");
                d.Step(c, NonQuarterMonths[i]);
            }
            Assert.True(me.PendingWar == ru);
            Assert.False(me.PendingWar == br);
        }
    }

    [Fact]
    public void G6_冷めた後と置き換えの後も内訳の和は緊張に等しく_Threatの分は比で縮み置き換えで0になる()
    {
        var sim = Board(); var d = sim.Diplomacy; var c = sim.Coef;
        var me = sim.Nations[1].World.SelfPower!; var foe = sim.Nations[2].World.SelfPower!;   // プロイセン（プレイヤー）とフランス
        me.IsPlayer = true;
        d.SeedTension(me, foe, 0);
        d.AddTension(me, foe, 120, TensionReason.Threat);
        d.AddTension(me, foe, 60, TensionReason.Provocation);
        double t0 = d.Tension(me, foe);
        Assert.Equal(180, t0, 9);
        me.PendingWar = foe;
        d.ResolvePendingWar(me, fight: false, c);   // 受諾＝緊張を ConcedeTensionTarget へ冷ます（CoolTensionTo）
        double t1 = d.Tension(me, foe);
        Assert.Equal(c.ConcedeTensionTarget, t1, 9);
        Assert.Equal(t1, WhySum(d, me, foe), 6);
        Assert.Equal(120.0 / 180.0, Why(d, me, foe, TensionReason.Threat) / t1, 9);   // Threat の分も同じ比で縮む
        d.SeedTension(me, foe, 90);                 // 置き換え（ResetTensionTo）＝内訳は Initial 1 本
        Assert.Equal(0, Why(d, me, foe, TensionReason.Threat));
        Assert.Equal(d.Tension(me, foe), WhySum(d, me, foe), 9);
        d.Step(c, 1);                               // 減衰（DriftTension）と各経路の加算の後も和は今の値
        Assert.True(d.Tension(me, foe) != 90, "前提が崩れた：歩みで緊張が動いていない");
        Assert.Equal(d.Tension(me, foe), WhySum(d, me, foe), 6);
    }
}
