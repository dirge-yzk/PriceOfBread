using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(952) c84kp 開幕の植民地の支配度の番人（(2050) で旗を焼いた）（事前登録 measurements/m952_20261108_prereg_kp.txt §6）。
/// 開幕の一括昇格（MultiNationSim.PromoteAllColonies）の植民地格の州だけ、支配度を本国の州と同じ 1.0 から始める（初期条件＝Privileges.cs:131 と同じ作法）。
/// 途中の接収（Diplomacy.cs:2269 が呼ぶ Simulation.PromoteColonyToRegion）は 0 のまま。Tier・Rule・RuleInit・本国の州は動かさない。
/// 期待値は字で書く（エンジンの式から作らない）。</summary>
public class OpeningColonyDominanceTests
{
    private static readonly string[] ColonialNations = ["イギリス", "スペイン", "ポルトガル", "ネーデルラント"];

    // T1：構築した直後、植民地格の全ての州の支配度が 1.0（国の名を読む形・一部の国だけの形を拾う）
    [Fact]
    public void T1_開幕の植民地格の州は全ての国で支配度1から()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent());   // 既定の係数＝旗の既定 1 も見る
        foreach (var name in ColonialNations)
        {
            var w = sim.Nations.First(n => n.World.SelfPower!.Name == name).World;
            Assert.True(w.Regions.Any(r => r.Tier == RegionTier.Colonial), $"前提が崩れた：{name} に植民地格の州が無い");
        }
        int n0 = 0;
        foreach (var sn in sim.Nations)
            foreach (var r in sn.World.Regions.Where(r => r.Tier == RegionTier.Colonial))
            {
                Assert.True(r.Dominance == 1.0, $"{sn.World.SelfPower!.Name}/{r.Name} の支配度が 1.0 でない（{r.Dominance:R}）");
                n0++;
            }
        Assert.True(n0 >= 40, $"前提が崩れた：植民地格の州が少ない（{n0}）");
    }

    // T3：接収の経路と同じ関数（Simulation.PromoteColonyToRegion）を直に呼んだ州は 0 から（呼び口の違いで書いた＝関数は変えない）
    [Fact]
    public void T3_途中の昇格は支配度0から()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent());
        var w = sim.Nations.First(n => n.World.SelfPower!.Name == "イギリス").World;
        var reg = Simulation.PromoteColonyToRegion(w, sim.Coef, new Colony { Name = "存在しない植民地", Resources = [], PopSize = 10, Population = 1.0 }, RegionTier.Colonial);
        Assert.Equal(RegionTier.Colonial, reg.Tier);
        Assert.Equal(0.0, reg.Dominance);
    }

    // T3′（(957)）：接収の受け取りの 1 本（Diplomacy.AcquireColony）を通った州は 0 から（T3 は関数を直に呼ぶ＝AcquireColony の中だけを壊す形を拾えない）
    [Fact]
    public void T3x_接収の受け取りを通った州は支配度0から()
    {
        foreach (var sim in new[] { new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent()) })
        {
            var w = sim.Nations.First(n => n.World.SelfPower!.Name == "イギリス").World;
            const string name = "接収の試験の植民地";
            Assert.False(w.Regions.Exists(r => r.Name == name), "前提が崩れた：同名の州がある（吸収の枝に入る）");
            sim.Diplomacy.AcquireColony(w.SelfPower!, new Colony { Name = name, Resources = [], PopSize = 10, Population = 1.0 }, sim.Coef);
            var reg = w.Regions.Single(r => r.Name == name);
            Assert.Equal(RegionTier.Colonial, reg.Tier);
            Assert.Equal(0.0, reg.Dominance);
        }
    }
}
