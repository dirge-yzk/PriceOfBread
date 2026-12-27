using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1227) c124kb 項 2：分離の圧の民族の項と文化の距離が、州の中核の割合（1−core）を読む番人。(1220) の T8 は項の組みの一致だけを見て、項の値そのものを置かなかった
/// （1−core を別の量と取り違える突然変異が緑のまま＝★(790) の型）。期待値は盤面に置いた手の数（中核 0.4・文化と宗教が両方違う州でも距離は 1−core＝0.6・加法 0.6・少数派の闘争 0.5）から作り、本体の式を呼ばない。
/// 突然変異で赤：M2 Politics.cs の民族の項の (1−core) を (1−mil) へ（T2 の EthnicTerm が赤＝(2343) 当てて確かめた）・距離 cultDist = 1.0 − core の 1−core を同様に（T2 が赤）。
/// (2338) 注の直し：(2334) で札の比べと Toward の上書きを消した後の距離は、Politics.cs の cultDist = 1.0 − core そのもの（混ぜは無い）。</summary>
public class SecessionCoreShareTests
{
    private static (World W, Coefficients C, Region R, Region Cap) Board()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent());
        var w = sim.World; var c = w.Coef;
        Assert.True(w.Regions.Count >= 2, "前提が崩れた：州が 2 つ未満");
        var cap = w.Regions[0]; var r = w.Regions[1];
        cap.Culture = "甲"; r.Culture = "乙"; cap.Religion = "子"; r.Religion = "丑";
        c.SecessionCultureAdditive = 0.6; c.MinorityMilitancy = 0.5; c.CultureSecessionWeight = 0.7; c.SecessionPressureScale = 1.5; c.ColonyPromotionMinPop = 50;
        w.MigrantNativeSuffrage = MigrantNativeSuffrageLaw.None;
        typeof(World).GetProperty("EthnicEnabled")!.SetValue(w, true);
        foreach (var p in r.Pops) { if (!p.IsSoldier) p.CoreEthnicShare = new Share(0.4); if (p.IsCommoner) p.Militancy = 0.3; }
        w.Tariff = 0.8;
        Assert.True(r.Pops.Count(p => !p.IsSoldier && p.Size > 1e-9) >= 1, "前提：州に兵でない人が居る");
        return (w, c, r, cap);
    }

    [Fact]
    public void T2_文化の距離は中核でない割合へ引かれる()
    {
        var (w, c, r, cap) = Board();
        var parts = Politics.SecessionParts(w, c, r, cap, w.Tariff * 2 - 1, 0.3);
        Assert.True(parts.Militancy > 1e-9, "前提が崩れた：州の闘争度が 0");
        Assert.Equal(0.4, parts.CoreShare, 1e-12);
        Assert.NotEqual(1.0 - parts.CoreShare, 1.0 - parts.Militancy);   // 取り違えの突然変異と値が違う盤面
        Assert.Equal(0.6, parts.CultureDistance, 1e-12);   // cultDist = 1.0 − core ＝ 1−0.4 ＝ 0.6（(2334) の後の式）
        Assert.Equal(0.6 * 0.5 * 0.6 * 0.6 * parts.Militancy, parts.EthnicTerm, 1e-12);
    }

    /// <summary>(2334) 名簿 524：文化と宗教の札の比べは距離に効かない（距離は 1−core だけ）。札が違う州と、同じ文化・同じ宗教の州で、同じ盤の距離が同じ 0.6 になる。突然変異（距離を core にする・札の比べを残して混ぜない）で T2 と共に赤。</summary>
    [Fact]
    public void T3_文化と宗教の札が同じ州でも距離は同じ()
    {
        var (w, c, r, cap) = Board();
        double diff = Politics.SecessionParts(w, c, r, cap, w.Tariff * 2 - 1, 0.3).CultureDistance;
        r.Culture = cap.Culture; r.Religion = cap.Religion;
        var same = Politics.SecessionParts(w, c, r, cap, w.Tariff * 2 - 1, 0.3);
        Assert.Equal(0.6, same.CultureDistance, 1e-12);   // 手の数：1−0.4
        Assert.Equal(BitConverter.DoubleToInt64Bits(diff), BitConverter.DoubleToInt64Bits(same.CultureDistance));
    }
}
