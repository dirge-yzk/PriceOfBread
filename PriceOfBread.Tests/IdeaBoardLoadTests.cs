using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(854) 線 c70id：<c>Instruments.IdeaBoardOf</c> の自給の割合（工場労働者の依存度＝人数×(1−自給の割合)）は、読み込みの直後でも保存の前と同じ値を読む。
/// (2104) c315ss 自給を先に（台帳 A114）：割合の基準の欄（SubsistenceBasis と種類）は消えた。<c>Pop.SubsistenceShare</c> は [NonSerialized] の作業の欄で、EconomyStep.Run の頭が毎月
/// 全ての層を 0 にし、周の後に農家の層（人の農業労働を売る最初の層）にだけ α を書く。工場労働者は農家の層でない＝割合は毎月 0 で、保存の前も読み込みの直後も 0（依存度は同じ）。
/// 読み手は欄をそのまま読む（三項式は消した）。旧の試験（工場労働者に基を置く盤面・焼いた生産性の担い手）は基の欄ごと消えたので、この 2 本へ書き換えた。</summary>
public class IdeaBoardLoadTests
{
    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    private static MultiNationSim Two() => new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1861UL) { DiplomacyFrozen = true };

    private static List<Pop> Home(World w) => w.Regions.Where(r => r.Tier != RegionTier.Colonial).SelectMany(r => r.Pops).Where(p => p.ClassId == PopClass.Worker && p.Size > 0).ToList();

    [Fact]
    public void 読み込みの直後でも工場労働者の依存度は保存の前と同じ()
    {
        var sim = Two();
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        var workers = Home(w);
        Assert.NotEmpty(workers);
        Assert.All(workers, p => Assert.Equal(0.0, p.SubsistenceShare));   // 工場労働者は農家の層でない
        Assert.Contains(w.AllPops(), p => p.SubsistenceShare > 0);         // 対照：農家の層には割合が書かれた
        var b0 = Instruments.IdeaBoardOf(w, 30.0);
        using var ms = new System.IO.MemoryStream();
        SaveGame.Save(sim, ms);
        ms.Position = 0;
        var w2 = SaveGame.Load(ms).Nations[0].World;
        Assert.All(w2.AllPops(), p => Assert.Equal(0.0, p.SubsistenceShare));   // 作業の欄は [NonSerialized]＝読み込みの直後は 0
        var b1 = Instruments.IdeaBoardOf(w2, 30.0);
        Assert.Equal(Bits(b0.WageShare), Bits(b1.WageShare));
        Assert.Equal(Bits(b0.WageUnmet), Bits(b1.WageUnmet));
    }

    [Fact]
    public void 依存度は欄の食べる割合をそのまま読む()
    {
        var sim = Two();
        var w = sim.Nations[0].World;
        var workers = w.AllPops().Where(p => p.ClassId == PopClass.Worker && p.Size > 0).ToList();
        Assert.NotEmpty(workers);
        foreach (var p in workers) p.SubsistenceShare = 0.25;
        var quarter = Instruments.IdeaBoardOf(w, 30.0);
        foreach (var p in workers) p.SubsistenceShare = 0.0;
        var none = Instruments.IdeaBoardOf(w, 30.0);
        Assert.True(quarter.WageShare < none.WageShare, $"割合の欄が依存度に効いていない {quarter.WageShare} vs {none.WageShare}");
    }
}
