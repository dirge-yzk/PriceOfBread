using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1595) c181cw：植民地の保存の式（Validation〔植民地の保存〕＝保有＋独立＋昇格＋吸収＝初期）の 4 つの出口を、戦争と講和で実際に通す盤面を試験の中で置く。
/// 共有の走行（MultiNationTests の SharedWorld）は植民地が動かず式が空で通る＝ここで出口ごとに 1 だけ動くことを見る。
/// 期待する出口の件数は盤面で数えた値（式の写しではない）。昇格の出口は書き手が 0 本（Territory の減らしだけ）＝どの盤面でも 0 のまま動かないことだけを見る（00一覧の起票を参照）。
/// </summary>
public class ColonyConservationWarTests
{
    private readonly record struct L(int Total, int Indep, int Promoted, int Absorbed, int Initial);

    private static L Ledger(MultiNationSim sim)
    {
        var m = Metrics.Compute(sim);
        return new L(m.TotalColonies, m.IndependentColonies, m.PromotedColonies, m.AbsorbedColonies, m.InitialColonies);
    }

    private static void Closed(MultiNationSim sim, string when)
    {
        var l = Ledger(sim);
        Assert.True(l.Total + l.Indep + l.Promoted + l.Absorbed == l.Initial, $"{when}：保有{l.Total}＋独立{l.Indep}＋昇格{l.Promoted}＋吸収{l.Absorbed}≠初期{l.Initial}");
        var chk = Validation.Evaluate(Metrics.Compute(sim)).Single(x => x.Name == "植民地の保存");
        Assert.Equal(Verdict.Pass, chk.Verdict);
    }

    [Fact]
    public void 講和で植民地格の州が移っても保有の合計は動かず出口は0のまま()
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(new[] { "フランス", "イギリス", "スペイン" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var fr = sim.Nations[0].World; var uk = sim.Nations[1].World; var es = sim.Nations[2].World;
        foreach (var (p, nav) in new[] { (fr.SelfPower!, 100.0), (uk.SelfPower!, 10.0), (es.SelfPower!, 50.0) })
        { p._fleetDriven = false; p.Military = 1000; p.NavalShare = new Share(nav / 1000.0); p.NavySkillMul = 1.0; }
        foreach (var p in sim.Diplomacy.Powers) if (p.Nation is null) p.Military = 0;
        Closed(sim, "前");
        var a = Ledger(sim); int frCol0 = fr.SelfPower!.Colonies, ukCol0 = uk.SelfPower!.Colonies;
        Assert.True(a.Initial > 0 && a.Total == a.Initial, "前提が崩れた：開幕の植民地");
        sim.Diplomacy.ResolvePeace(sim.Coef, new War { A = fr.SelfPower!, B = uk.SelfPower!, Score = 1.0 });
        var b = Ledger(sim);
        Assert.True(fr.SelfPower!.Colonies > frCol0, "前提が崩れた：植民地格の州が勝者へ移っていない");
        Assert.Equal(fr.SelfPower!.Colonies - frCol0, ukCol0 - uk.SelfPower!.Colonies);
        Assert.Equal(a.Total, b.Total);
        Assert.Equal((a.Indep, a.Promoted, a.Absorbed), (b.Indep, b.Promoted, b.Absorbed));
        Closed(sim, "講和の後");
    }

    [Fact]
    public void 抽象標的の植民地を受け取ると保有の合計は動かず出口は0のまま()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var bp = w.SelfPower!;
        var target = sim.Diplomacy.Powers.First(p => p.Nation is null && p.ColonyList.Count > 0 && p.ColonyList.All(c => !w.Regions.Exists(r => r.Name == c.Name)));
        int n = target.ColonyList.Count;
        var a = Ledger(sim);
        bp.Military = 1e6;
        Assert.True(sim.Diplomacy.Subjugate(bp, target, sim.Coef), "前提が崩れた：屈服しなかった");
        Assert.Empty(target.ColonyList);
        var b = Ledger(sim);
        Assert.Equal(a.Total, b.Total);   // 一覧の Colony が植民地格の州へ変わるだけ＝数は動かない
        Assert.Equal((a.Indep, a.Promoted, a.Absorbed), (b.Indep, b.Promoted, b.Absorbed));
        Assert.True(n > 0);
        Closed(sim, "受け取りの後");
    }

    [Fact]
    public void 同名の州を既に持つ国へ渡った植民地は吸収の出口を1だけ動かす()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var bp = w.SelfPower!;
        var target = sim.Diplomacy.Powers.First(p => p.Nation is null && p.ColonyList.Count > 0 && p.ColonyList.All(c => !w.Regions.Exists(r => r.Name == c.Name)));
        var col = target.ColonyList[0];
        w.Regions.First(r => r.Id != 0 && r.Tier == RegionTier.Core).Name = col.Name;   // 受け手が同名の州を既に持つ盤面
        var a = Ledger(sim);
        target.ColonyList.Remove(col);   // 呼び手（屈服・講和・反乱）が行う一覧からの取り出し
        sim.Diplomacy.AcquireColony(bp, col, sim.Coef);
        var b = Ledger(sim);
        Assert.Equal(a.Absorbed + 1, b.Absorbed);
        Assert.Equal(a.Total - 1, b.Total);   // 同名の州へ住民が合わさり、植民地は 1 つ消える
        Assert.Equal((a.Indep, a.Promoted), (b.Indep, b.Promoted));
        Closed(sim, "吸収の後");
    }

    [Fact]
    public void 分離独立の戦争の白紙で独立の出口が1動き親へ戻ると1戻る()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var pw = sim.Nations[0].World;
        var reg = pw.Regions.First(r => r.Name == "カナダ");
        Assert.Equal(RegionTier.Colonial, reg.Tier);
        var a = Ledger(sim);
        pw.PendingSecessionWars = [reg];
        sim.StepQuarter();
        var rw = sim.Nations.First(n => n.World.Regions.Contains(reg)).World;
        Assert.NotSame(pw, rw);
        var war = sim.Diplomacy.Wars.Single(x => x.CivilWarParent == pw.SelfPower && (x.A == rw.SelfPower || x.B == rw.SelfPower));
        war.Score = 0;
        sim.Diplomacy.ResolvePeace(sim.Coef, war);
        Assert.Equal(RegionTier.Core, reg.Tier);
        var b = Ledger(sim);
        Assert.Equal(a.Indep + 1, b.Indep);   // 植民地格の州が 1 つ本土になった
        Assert.Equal(a.Total - 1, b.Total);
        Assert.Equal((a.Promoted, a.Absorbed), (b.Promoted, b.Absorbed));
        Closed(sim, "独立の確定の後");
        sim.Diplomacy.PendingReintegrations.Add((pw.SelfPower!, rw.SelfPower!, false, pw.Polity));
        sim.ReabsorbNations();
        var c = Ledger(sim);
        Assert.Equal(RegionTier.Colonial, reg.Tier);
        Assert.Equal(a.Indep, c.Indep);   // 植民地格へ戻った分だけ独立の出口を戻す
        Assert.Equal(a.Total, c.Total);
        Assert.Equal((a.Promoted, a.Absorbed), (c.Promoted, c.Absorbed));
        Closed(sim, "再併合の後");
    }
}
