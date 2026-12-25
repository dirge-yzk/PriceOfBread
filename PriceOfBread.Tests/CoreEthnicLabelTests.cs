using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>〈この国の中核の民族〉の答えを 1 つにする番人：国の主流の文化は中核の人（人口×中核の割合）で数え（自国より大きい異文化の州を取っても札が替わらない）、
/// 建国と再併合は、親と新しい国の中核の民族が違う時だけ中核の割合を裏返す。盤面の札と割合は試験の中で字と数で置く。</summary>
public class CoreEthnicLabelTests
{
    private static Region R(string culture, string religion, double pop, double core, RegionTier tier = RegionTier.Core)
        => new Region { Name = culture + pop, Tier = tier, Culture = culture, Religion = religion, Pops = [new Pop { Size = pop, CoreEthnicShare = new Share(core) }] };
    private static World W(params Region[] regions) => new(regions.ToList(), new Coefficients());

    [Fact]
    public void L1_中核でない州の人口が自国より大きくても文化の札は替わらず宗教は人口のまま()
        => Assert.Equal(("甲", "丑"), Diplomacy.MajorityCultureReligion(W(R("甲", "子", 10, 1), R("乙", "丑", 100, 0, RegionTier.Integrated))));

    [Fact]
    public void L2_同化が進んで中核の人が多くなった札へは替わる()
        => Assert.Equal("乙", Diplomacy.MajorityCultureReligion(W(R("甲", "子", 10, 1), R("乙", "丑", 100, 0.2, RegionTier.Integrated))).culture);

    [Fact]
    public void L3_中核の人が居ない国は人口の最も多い札()
        => Assert.Equal("乙", Diplomacy.MajorityCultureReligion(W(R("甲", "子", 10, 0), R("乙", "丑", 100, 0))).culture);

    /// <summary>本番の割譲の口：自国より人口の大きい異文化の州を取った後の札。</summary>
    [Fact]
    public void L4_大きい異文化の州を割譲で取っても国の札は替わらない()
    {
        var sim = new MultiNationSim([WorldData.ByName("ポルトガル"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };
        var pt = sim.Nations[0].World; var fr = sim.Nations[1].World;
        Assert.Equal("ポルトガル", Diplomacy.MajorityCultureReligion(pt).culture);
        double home = pt.Regions.Where(r => r.Tier != RegionTier.Colonial).Sum(r => r.SumPopulation());
        var big = fr.Regions.Where(r => r.Id != 0 && r.Tier != RegionTier.Colonial && r.Culture == "フランス").OrderByDescending(r => r.SumPopulation()).First();
        Assert.True(big.SumPopulation() > home, $"前提が崩れた：取る州の人口 {big.SumPopulation():F0} が本国 {home:F0} 以下");
        Territory.TransferRegion(fr, pt, big, Territory.Rehoming.Ceded);
        Assert.Equal("ポルトガル", Diplomacy.MajorityCultureReligion(pt).culture);
        Assert.All(big.Pops, p => Assert.Equal(0.0, p.CoreEthnicShare.Value));
    }

    /// <summary>計器 labeltier_s の列 coreEthnicShare＝植民地格も含む全ての州の、人口で重みの中核の割合。手の数：(10×1＋30×0.2＋60×0)÷100＝0.16。札は中核の人で甲 10 対 乙 6、人口では乙。</summary>
    [Fact]
    public void I1_計器の中核の割合は全ての州の人口で重みを付ける()
    {
        var w = W(R("甲", "子", 10, 1), R("乙", "丑", 30, 0.2, RegionTier.Integrated), R("丙", "寅", 60, 0, RegionTier.Colonial));
        w.SelfPower = new Power { Name = "甲の国", BaseName = "甲の国" };
        var h = Instruments.LabelTierHeaderText.Split('\t').Skip(1).ToList();   // quarter は表を書く側が足す
        var row = Instruments.LabelTierRow(w)!.Split('\t');
        Assert.Equal(h.Count, row.Length);
        Assert.Equal("0.16", row[h.IndexOf("coreEthnicShare")]);
        Assert.Equal(("甲", "乙", "1"), (row[h.IndexOf("newCulture")], row[h.IndexOf("oldCulture")], row[h.IndexOf("changedC")]));
    }

    // ---- 建国と再併合 ----
    private static MultiNationSim Board() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
    private static void Set(Region r, string culture, double core) { r.Culture = culture; foreach (var p in r.Pops) p.CoreEthnicShare = new Share(core); }
    private static double[] Core(Region r) => r.Pops.Select(p => p.CoreEthnicShare.Value).ToArray();
    /// <summary>政体をめぐる内戦の建国（同化も人の動きも挟まない＝建国の 1 段だけ）。</summary>
    private static World Rebel(MultiNationSim sim, World pw, params Region[] regs)
    {
        int n = sim.Nations.Count;
        pw.PendingRebelRegions = [.. regs]; pw.PendingRebelPolity = Polity.Republic;
        sim.SpawnSecededNations();
        Assert.True(sim.Nations.Count == n + 1, "前提が崩れた：反乱国家が建っていない");
        return sim.Nations[^1].World;
    }
    private static void Return(MultiNationSim sim, World pw, World rw)
        => sim.DissolveNation(pw.SelfPower!, rw.SelfPower!, 0, sim.Nations.Count - 1, rebelWon: false, Polity.Republic, null);

    /// <summary>中核の割合の期待（兵は寝返らない分が残る州へ移るので除く）。</summary>
    private static void AllCore(Region r, double want) => Assert.All(r.Pops.Where(p => !p.IsSoldier && p.Size > 1e-9), p => Assert.Equal(want, p.CoreEthnicShare.Value, 1e-12));

    [Fact]
    public void C1_同じ文化の首都の蜂起では中核の割合が変わらず往復で元に戻る()
    {
        var sim = Board(); var pw = sim.Nations[0].World;
        var cap = pw.Regions[0]; var c0 = Core(cap);
        AllCore(cap, 1.0);
        var rw = Rebel(sim, pw, cap);
        AllCore(cap, 1.0);
        Return(sim, pw, rw);
        Assert.Contains(cap, pw.Regions);
        AllCore(cap, 1.0);
        Assert.Equal(c0.Length, cap.Pops.Count);
    }

    [Fact]
    public void C2_違う文化の州の独立は今までどおり裏返り往復で元に戻る()
    {
        var sim = Board(); var pw = sim.Nations[0].World;
        var r = pw.Regions.First(x => x.Name == "カナダ" || x.Culture == "アイルランド");
        Set(r, "別の民族", 0.1);
        var rw = Rebel(sim, pw, r);
        AllCore(r, 0.9);
        Return(sim, pw, rw);
        AllCore(r, 0.1);
    }

    /// <summary>札が宗主と同じ植民地（スペインの 13 州・ポルトガルの 5 州など）も、開幕の住民は中核でない＝独立で新しい国の中核になる。札だけで比べる形を拾う。</summary>
    [Fact]
    public void C3_札が宗主と同じ植民地の独立でも住民が新しい国の中核になる()
    {
        var sim = Board(); var pw = sim.Nations[0].World;
        var col = pw.Regions.First(x => x.Tier == RegionTier.Colonial && x.SumPopulation() > 1);
        Set(col, pw.Regions[0].Culture, 0.0);
        var rw = Rebel(sim, pw, col);
        AllCore(col, 1.0);
        Return(sim, pw, rw);
        Assert.Equal(RegionTier.Colonial, col.Tier);
        AllCore(col, 0.0);
    }

    /// <summary>首都と一緒に立った異文化の州は、反乱国でも少数派のまま（州ごとの文化で比べる形を拾う）。</summary>
    [Fact]
    public void C4_首都と一緒に立った異文化の州は反乱国でも中核にならない()
    {
        var sim = Board(); var pw = sim.Nations[0].World;
        var cap = pw.Regions[0]; var other = pw.Regions.First(x => x.Id != 0 && x.Tier != RegionTier.Colonial);
        Set(other, "別の民族", 0.0);
        var rw = Rebel(sim, pw, cap, other);
        AllCore(cap, 1.0); AllCore(other, 0.0);
        Assert.Equal(cap.Culture, Diplomacy.MajorityCultureReligion(rw).culture);
        Return(sim, pw, rw);
        AllCore(cap, 1.0); AllCore(other, 0.0);
    }

    /// <summary>主流の民族の州が全て蜂起し、親に異文化の州だけが残って親の札が替わった盤：戻った州は中核のまま、残っていた州は中核でないまま。</summary>
    [Fact]
    public void C5_親の札が間に替わっても往復で元に戻る()
    {
        var sim = Board(); var pw = sim.Nations[0].World;
        var cap = pw.Regions[0]; string mine = cap.Culture;
        var rest = pw.Regions.Where(x => x.Id != 0 && x.Tier != RegionTier.Colonial).ToList();
        foreach (var r in rest) Set(r, "別の民族", 0.05);
        Assert.Equal(mine, Diplomacy.MajorityCultureReligion(pw).culture);
        var rw = Rebel(sim, pw, cap);
        Assert.Equal("別の民族", Diplomacy.MajorityCultureReligion(pw).culture);   // 前提：親の札が替わった
        AllCore(cap, 1.0);
        Return(sim, pw, rw);
        AllCore(cap, 1.0);
        foreach (var r in rest) AllCore(r, 0.05);
        Assert.Equal(mine, Diplomacy.MajorityCultureReligion(pw).culture);
    }

    /// <summary>同化が半ばを越えた異文化の州だけが親に残り、親の札が替わった盤（オーストリアのウィーンの蜂起）：残った札の人が親の中核の側に寄っていても、戻った首都の住民は中核のまま。</summary>
    [Theory]
    [InlineData(0.45)]
    [InlineData(0.51)]
    [InlineData(0.6)]
    public void C7_異文化の州の同化が進んだ国でも首都の蜂起は往復で元に戻る(double assimilated)
    {
        var sim = new MultiNationSim([WorldData.ByName("オーストリア"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var pw = sim.Nations[0].World;
        var cap = pw.Regions[0]; string mine = cap.Culture;
        var rest = pw.Regions.Where(x => x.Id != 0 && x.Tier != RegionTier.Colonial && x.Culture != mine).ToList();
        foreach (var r in rest) Set(r, r.Culture, assimilated);
        Set(cap, mine, 1.0);
        Assert.Equal(mine, Diplomacy.MajorityCultureReligion(pw).culture);
        var rw = Rebel(sim, pw, cap);
        Assert.NotEqual(mine, Diplomacy.MajorityCultureReligion(pw).culture);   // 前提：親の札が替わった
        AllCore(cap, 1.0);
        Return(sim, pw, rw);
        AllCore(cap, 1.0);
        foreach (var r in rest) AllCore(r, assimilated);
        Assert.Equal(mine, Diplomacy.MajorityCultureReligion(pw).culture);
    }

    /// <summary>札は親の主流と同じでも、割譲で中核でない扱いに置かれた本国格の州（イギリスからプロイセンへ移ったハノーファーの形）は、独立で新しい国の中核になる。</summary>
    [Fact]
    public void C6_札が同じでも中核でない扱いの本国格の州は独立で新しい国の中核になる()
    {
        var sim = Board(); var pw = sim.Nations[0].World;
        var r = pw.Regions.First(x => x.Id != 0 && x.Tier != RegionTier.Colonial);
        Set(r, pw.Regions[0].Culture, 0.1); r.Tier = RegionTier.Integrated;
        var rw = Rebel(sim, pw, r);
        AllCore(r, 0.9);
        Return(sim, pw, rw);
        AllCore(r, 0.9);   // 親の主流と同じ民族として戻る（中核でない扱いへは戻さない）
    }

    /// <summary>(2284) 親と違う文化で中核の割合が 0.6 の本国格の州の独立は、新しい国では少数派になる＝0.4 へ裏返り、往復で 0.6 に戻る。建国の札の比べ（親と新しい国の中核の民族が違う時だけ裏返す）を消す・親と同じと読む形で赤。</summary>
    [Fact]
    public void C8_親と違う文化で中核0割6の本国格の州の独立は裏返り往復で戻る()
    {
        var sim = Board(); var pw = sim.Nations[0].World;
        var r = pw.Regions.First(x => x.Id != 0 && x.Tier != RegionTier.Colonial);
        Set(r, "別の民族", 0.6); r.Tier = RegionTier.Integrated;
        Assert.NotEqual("別の民族", Diplomacy.MajorityCultureReligion(pw).culture);   // 前提：親の札は別
        var rw = Rebel(sim, pw, r);
        Assert.Equal("別の民族", Diplomacy.MajorityCultureReligion(rw).culture);       // 新しい国の札は州の文化
        AllCore(r, 0.4);
        Return(sim, pw, rw);
        AllCore(r, 0.6);
    }
}
