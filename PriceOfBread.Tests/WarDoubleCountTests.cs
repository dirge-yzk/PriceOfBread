using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/wardouble：戦の害を二重に数えない（〈AI の推奨・確認待ち〉・名簿 107）。内戦の間だけ全ての作り手の能力に掛けていた一律の 0.8 倍を消した。
/// 内戦の害は戦争の形の戦災（席・港・線路・主食の減産・死）が受け持つ。
/// 盤面＝フランス 1 国・外交の月の歩みを止め、戦の強さは試験が置く。期待は手の数。</summary>
public class WarDoubleCountTests
{
    /// <summary>1 か月だけ進めた州。<paramref name="civil"/> が真なら相手の陸軍 0 の内戦、偽なら同じ相手との対外戦争（接触はどちらも 0）。<paramref name="intensity"/>＝全ての州に置く戦の強さ。</summary>
    static World Month(bool civil, double intensity)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        w.StepsDiplomacy = false;
        var dip = new Diplomacy();
        var me = new Power { Name = "政府", Nation = w, Military = 1.0 };
        var opp = new Power { Name = "相手", Military = 0.0 };
        w.Diplomacy = dip; w.SelfPower = me;
        dip.Wars.Add(new War { A = me, B = opp, CivilWarParent = civil ? me : null });
        Assert.Equal(civil, w.InCivilWar);
        foreach (var r in w.Regions) r.LastWarIntensity = intensity;
        for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
        foreach (var r in w.Regions) Assert.Equal(intensity, r.LastWarIntensity);   // 前提：強さは月の間に書き換わらない
        return w;
    }

    static (Producer P, double Capacity, double Scale)[] Rows(World w)
        => w.Regions.SelectMany(r => r.Producers).Select(p => (p, p.Capacity, p.Scale)).ToArray();

    /// <summary>W1：内戦の国の作り手の能力は、同じ軍の対外戦争の国と 1 本ずつ同じ（旧は 0.8 倍）。</summary>
    [Fact]
    public void W1_内戦だけで能力は落ちない()
    {
        var a = Rows(Month(civil: false, 0)); var b = Rows(Month(civil: true, 0));
        Assert.Equal(a.Length, b.Length);
        Assert.True(a.Count(x => x.Capacity > 0) > 20, "前提：能力が正の作り手が居る");
        for (int i = 0; i < a.Length; i++)
            Assert.True(a[i].Capacity == b[i].Capacity, $"{Catalog.Goods[a[i].P.GoodId].Name}：対外戦争 {a[i].Capacity:G17}・内戦 {b[i].Capacity:G17}");
    }
}
