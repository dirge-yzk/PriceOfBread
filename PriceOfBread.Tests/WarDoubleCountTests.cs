using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/wardouble：戦の害を二重に数えない（〈AI の推奨・確認待ち〉・名簿 107・261）。内戦の間だけ全ての作り手の能力に掛けていた一律の 0.8 倍と、
/// 家畜の産出の戦災 0.5 倍（群れの徴発＝月 3% と二重）を消した。内戦の害は戦争の形の戦災（席・港・線路・主食の減産・死）が、家畜の害は徴発が受け持つ。
/// 盤面＝フランス 1 国・外交の月の歩みを止め、戦の強さは試験が置く。期待は手の数。</summary>
public class WarDoubleCountTests
{
    /// <summary><paramref name="months"/> か月（既定 1）進めた国。<paramref name="civil"/> が真なら相手の陸軍 0 の内戦、偽なら同じ相手との対外戦争（接触はどちらも 0）。<paramref name="intensity"/>＝全ての州に置く戦の強さ。</summary>
    static World Month(bool civil, double intensity, int months = 1)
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
        for (int d = 0; d < months * Calendar.DaysPerMonth; d++) sim.StepDay();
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

    /// <summary>W2：戦の強さ 0.5 の月に、家畜の能力は落ちず（旧は 0.75 倍）、群れだけが 3%×0.5＝1.5% 減る。主食の能力は 1−0.3×0.5＝0.85 倍のまま。</summary>
    [Fact]
    public void W2_家畜の戦の害は群れの徴発だけ()
    {
        var a = Rows(Month(civil: false, 0)); var b = Rows(Month(civil: false, 0.5));
        int herds = 0, fields = 0;
        for (int i = 0; i < a.Length; i++)
        {
            var p = a[i].P;
            if (!p.IsRgo || !(a[i].Capacity > 0)) continue;
            double cap = b[i].Capacity / a[i].Capacity;
            if (p.GoodId == Catalog.LivestockId)
            {
                herds++;
                Assert.Equal(1.0, cap, 12);
                Assert.Equal(0.985, b[i].Scale / a[i].Scale, 12);
            }
            else if (Catalog.Goods[p.GoodId].Tier == GoodTier.Staple) { fields++; Assert.Equal(0.85, cap, 12); }
        }
        Assert.True(herds > 0 && fields > 0, $"前提：家畜 {herds} 本・主食 {fields} 本");
    }

    /// <summary>W3：群れの徴発は次の月からの家畜の能力に届く（産出の戦災を消しても、家畜の戦の害は 0 にならない）。強さ 1 で 1 年＝国の家畜の能力は平時より落ちる。
    /// 能力は同じ担い手の中の群れの割合で決まるので、群れの減り（0.97 の 12 乗≒0.69 倍）より浅くてよい（実測は群れ 0.717・能力 0.737 倍）。</summary>
    [Fact]
    public void W3_群れの徴発は家畜の能力に届く()
    {
        static double Herd(World w, Func<Producer, double> f) => w.Regions.SelectMany(r => r.Producers).Where(p => p.IsRgo && p.GoodId == Catalog.LivestockId).Sum(f);
        var peace = Month(civil: false, 0, months: 13); var war = Month(civil: false, 1.0, months: 13);
        double scale = Herd(war, p => p.Scale) / Herd(peace, p => p.Scale), cap = Herd(war, p => p.Capacity) / Herd(peace, p => p.Capacity);
        Assert.True(scale < 0.9, $"群れ {scale:G6} 倍・能力 {cap:G6} 倍");
        Assert.True(cap < 0.95, $"群れ {scale:G6} 倍・能力 {cap:G6} 倍");
    }
}
