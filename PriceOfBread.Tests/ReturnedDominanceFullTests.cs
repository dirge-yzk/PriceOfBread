using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1689) c204sl：内戦の鎮定（親の勝ち・平和的な復帰でない）で返った州の支配度を 1.0 に置く（旗 ReturnedDominanceFull・MultiNationSim.DissolveNation の返す行）。
/// 旧は分離の時の支配度 0 を持ち越し、余りが 1 四半期だけ負になれば次の四半期にまた分離した（独立と吸収の輪・D:/PoB_work/api_work/out_c26/findings.md §3）。
/// 盤面は試験の中で置く。期待値は盤面に置いた値と尺度の端 1.0（独立の確定と同じ）から書く＝エンジンの式を読まない。
/// </summary>
public class ReturnedDominanceFullTests
{
    private static Coefficients Coef(double? flag)
    {
        var c = new Coefficients();
        if (flag is { } f) c.ReturnedDominanceFull = f;
        return c;
    }

    /// <summary>盤面 S：英の植民地格の州（カナダ）が分離して 1 州の反乱国になった直後。支配度は分離の条件の 0 に置く。</summary>
    private static (MultiNationSim Sim, World Pw, World Rw, Region Reg) Seceded(double? flag)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83, coef: Coef(flag)) { DiplomacyFrozen = true };
        var pw = sim.Nations[0].World;
        var reg = pw.Regions.First(r => r.Name == "カナダ");
        pw.PendingSecessionWars = [reg];
        sim.StepQuarter();
        var rw = sim.Nations.First(n => n.World.Regions.Contains(reg)).World;
        Assert.NotSame(pw, rw);
        Assert.True(sim.Diplomacy.Wars.Exists(x => x.CivilWarParent == pw.SelfPower && x.CivilWarSecession), "前提が崩れた：分離独立の戦争が開いていない");
        reg.Dominance = 0.0;
        return (sim, pw, rw, reg);
    }

    /// <summary>盤面 U：英の首都でない州が蜂起して反乱国になった直後（分離でない内戦）。反乱国の州の支配度は 0.3 に置く。</summary>
    private static (MultiNationSim Sim, World Pw, World Rw, System.Collections.Generic.List<Region> Moved) Uprising(double? flag)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: Coef(flag)) { DiplomacyFrozen = true };
        var pw = sim.Nations[0].World;
        pw.PendingRebelRegions = [pw.Regions[1]]; pw.PendingRebelPolity = Polity.Republic;
        sim.StepQuarter();
        Assert.True(sim.Nations.Count == 3, "前提が崩れた：反乱国家が建っていない");
        var rw = sim.Nations[^1].World;
        Assert.True(sim.Diplomacy.Wars.Exists(x => x.CivilWarParent == pw.SelfPower && !x.CivilWarSecession), "前提が崩れた：分離でない内戦が開いていない");
        var moved = new System.Collections.Generic.List<Region>(rw.Regions);
        foreach (var r in moved) r.Dominance = 0.3;
        return (sim, pw, rw, moved);
    }

    private static void Crush(MultiNationSim sim, World pw, World rw)
    {
        sim.Diplomacy.PendingReintegrations.Add((pw.SelfPower!, rw.SelfPower!, false, pw.Polity));   // 親の勝ち＝鎮定して再併合
        sim.ReabsorbNations();
        Assert.DoesNotContain(sim.Nations, n => ReferenceEquals(n.World, rw));
    }

    private static void Dissolve(MultiNationSim sim, World pw, World rw, bool rebelWon, Polity polity, bool peaceful)
    {
        int pi = sim.Nations.FindIndex(n => ReferenceEquals(n.World, pw)), ri = sim.Nations.FindIndex(n => ReferenceEquals(n.World, rw));
        var rebelP = rw.SelfPower!;
        sim.DissolveNation(pw.SelfPower!, rebelP, pi, ri, rebelWon, polity, peaceful ? new System.Collections.Generic.HashSet<Power> { rebelP } : null);
        Assert.DoesNotContain(sim.Nations, n => ReferenceEquals(n.World, rw));
    }

    [Fact]
    public void T1_鎮定で返った分離の州の支配度は1()
    {
        var (sim, pw, rw, reg) = Seceded(null);
        Crush(sim, pw, rw);
        Assert.Contains(reg, pw.Regions);
        Assert.Equal(1.0, reg.Dominance);
    }

    [Fact]
    public void T2_旗0では分離の時の0を持ち越す()
    {
        var (sim, pw, rw, reg) = Seceded(0.0);
        Crush(sim, pw, rw);
        Assert.Contains(reg, pw.Regions);
        Assert.Equal(0.0, reg.Dominance);
    }

    [Fact]
    public void T3_平和的な復帰は支配度を変えない()
    {
        var (sim, pw, rw, reg) = Seceded(null);
        reg.Dominance = 0.6;   // 残骸の国の中で動いた値（独立の確定の 1 から下がった）
        Dissolve(sim, pw, rw, rebelWon: false, pw.Polity, peaceful: true);
        Assert.Contains(reg, pw.Regions);
        Assert.Equal(0.6, reg.Dominance);
    }

    [Fact]
    public void T4_反乱の勝ちの再統一は支配度を変えない()
    {
        var (sim, pw, rw, moved) = Uprising(null);
        Dissolve(sim, pw, rw, rebelWon: true, Polity.Republic, peaceful: false);
        Assert.NotEmpty(moved);
        foreach (var r in moved) { Assert.Contains(r, pw.Regions); Assert.Equal(0.3, r.Dominance); }
    }

    [Fact]
    public void T5_直の割譲と返還は支配度を変えず独立の確定は1()
    {
        foreach (double flag in new[] { 0.0, 1.0 })
        {
            var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83, coef: Coef(flag)) { DiplomacyFrozen = true };
            var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
            var r = uk.Regions.First(x => x.Id != 0 && x.Tier != RegionTier.Colonial);
            r.Dominance = 0.3;
            Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);
            Assert.Contains(r, fr.Regions);
            Assert.Equal(0.3, r.Dominance);
            Territory.TransferRegion(fr, uk, r, Territory.Rehoming.Returned);
            Assert.Contains(r, uk.Regions);
            Assert.Equal(0.3, r.Dominance);
            Territory.Rehome(r, Territory.Rehoming.Sovereign);
            Assert.Equal(1.0, r.Dominance);
        }
    }

    /// <summary>③ 返った州は、余りが負の 1 四半期（引き留め 0・圧 &gt; 0）では分離しない。旗 0 の同じ盤面は分離の予約に入る（盤面が分離を起こせることの対照）。</summary>
    private static (bool Went, double Dom) OneCheckAfterCrush(double? flag)
    {
        var (sim, pw, rw, reg) = Seceded(flag);
        Crush(sim, pw, rw);
        pw.Legitimacy = 0.0;                                     // 引き留め＝正統性÷(1+人口×k)＋強制の項（強制 0）＝0
        foreach (var p in reg.Pops) p.Militancy = 1.0;          // 圧 > 0
        pw.PendingSecessionWars = null;
        Politics.CheckSecession(pw, pw.Coef, 0.0);
        return (pw.PendingSecessionWars?.Contains(reg) ?? false, reg.Dominance);
    }

    [Fact]
    public void T6_返った州は負の余りの1四半期では分離しない()
    {
        var (went, dom) = OneCheckAfterCrush(null);
        Assert.True(dom < 1.0, $"前提が崩れた：余りが負になっていない（支配度 {dom}）");
        Assert.True(dom > 0.0, $"支配度が 0 に落ちた（{dom}）");
        Assert.False(went, "返った州が負の余りの 1 四半期で分離の予約に入った");
        var (went0, dom0) = OneCheckAfterCrush(0.0);
        Assert.Equal(0.0, dom0);
        Assert.True(went0, "対照が崩れた：旗 0 の盤面で分離の予約に入らない＝盤面が分離を起こせない");
    }

    [Fact]
    public void T7_反乱国と親のどちらがプレイヤーでも同じ値()
    {
        var got = new System.Collections.Generic.List<double>();
        foreach (int who in new[] { 0, 1, 2 })   // 0＝どちらも AI・1＝反乱国がプレイヤー・2＝親がプレイヤー
        {
            var (sim, pw, rw, reg) = Seceded(null);
            if (who == 1) rw.SelfPower!.IsPlayer = true;
            if (who == 2) pw.SelfPower!.IsPlayer = true;
            Crush(sim, pw, rw);
            Assert.Contains(reg, pw.Regions);
            got.Add(reg.Dominance);
        }
        Assert.Equal(new[] { 1.0, 1.0, 1.0 }, got);
    }

    [Fact]
    public void T8_蜂起の鎮定で返った州も支配度1で旗0は持ち越す()
    {
        foreach (double? flag in new double?[] { null, 0.0 })   // null＝既定の係数
        {
            var (sim, pw, rw, moved) = Uprising(flag);
            Crush(sim, pw, rw);
            Assert.NotEmpty(moved);
            foreach (var r in moved) { Assert.Contains(r, pw.Regions); Assert.Equal(flag is null ? 1.0 : 0.3, r.Dominance); }
        }
    }

    [Fact]
    public void T9_既定は1()
    {
        Assert.Equal(1.0, new Coefficients().ReturnedDominanceFull);
    }
}
