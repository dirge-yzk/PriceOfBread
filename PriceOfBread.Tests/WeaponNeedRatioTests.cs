using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>新兵器の必要性の脅威は〈必要量÷自国の力〉の比で読む（割合 必要量÷(必要量＋自国の力) では、飽和の式と合わせて 2 回飽和し、
/// 損耗の無い国の必要性が 40 で頭打ち＝最初の国〔伝わり 0〕が門の 100 に届かなかった・B208）。
/// 盤面は試験の中で置く（1 四半期回した多国の盤の必要量と力を書き換える）。期待は手の数＝70×比÷(比＋0.75)。</summary>
public class WeaponNeedRatioTests
{
    private static readonly string[] Land = ["機関銃", "戦車", "軍用機", "化学兵器"], Sea = ["装甲艦", "弩級戦艦"];

    private static int Row(string name) => Catalog.DiscoveryRowNamed(name);

    private static (MultiNationSim Sim, World W, Power P) Uk()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 7, _ => new UtilityAgent());
        sim.StepQuarter();
        var w = sim.Nations.Find(n => n.World.SelfPower?.BaseName == "イギリス")?.World ?? throw new Xunit.Sdk.XunitException("イギリスが居ない");
        foreach (var name in Land.Concat(Sea))
            if (Catalog.DiscoveryAfter[Row(name)] is var a and >= 0) w.Discovered[a] = true;   // 前提の行を知る国だけが判定される
        w.DiscoveryLossQ = null;
        return (sim, w, w.SelfPower!);
    }

    private static void SetRatio(Power p, double ratio)
    {
        Assert.True(ArmyShape.LandPotential(p) > 0 && p.NavalPower > 0, "前提が崩れた：陸か海の力が無い");
        p.NeedLand = ratio * ArmyShape.LandPotential(p); p.NeedSea = ratio * p.NavalPower;
    }

    /// <summary>機関銃の親の産業（鋼・機械）に高度労働を使う生産を置く＝技師の居る国（1 四半期の盤には居ない）。</summary>
    private static void PlaceEngineers(World w)
    {
        foreach (var r in w.Regions)
            foreach (var q in r.Producers)
                if (q.GoodId is Catalog.SteelId or Catalog.MachineryId && Discovery.Gate(r, q) > 0 && q.Inputs.Any(i => i.GoodId == Catalog.AdvLaborId && i.QtyPerOutput > 0))
                {
                    q.Output = 100; q.LastInputFill = 1;
                    Assert.True(DiscoveryPremise.HasParentEngineers(w, Row("機関銃")), "前提が崩れた：技師が置けていない");
                    return;
                }
        Assert.Fail("前提が崩れた：高度労働を使う鋼か機械の作り手が無い");
    }

    /// <summary>比 1 で 40・比 3 で 56・比 0.25 で 17.5（陸・海・空の 6 行とも）。着手前の割合の式では 28・35・14.74 で赤。</summary>
    [Theory]
    [InlineData(1.0, 40.0)]
    [InlineData(3.0, 56.0)]
    [InlineData(0.25, 17.5)]
    public void 必要性は必要量と自国の力の比で決まる(double ratio, double expected)
    {
        var (_, w, p) = Uk();
        SetRatio(p, ratio);
        var t = Discovery.Evaluate(w, null, w.Coef, includeKnown: true);
        foreach (var name in Land.Concat(Sea)) Assert.Equal(expected, t[Row(name)].Need, 9);
    }

    /// <summary>自国の力が 0 で必要量があれば飽和の端の 70（損耗を足しても 70・NaN にならない）。必要量が 0 なら 0。着手前は 40 で赤。</summary>
    [Fact]
    public void 自国の力が無ければ必要性は飽和の端で非数にならない()
    {
        var (_, w, p) = Uk();
        p.NavalShare = new Share(1.0); p.FleetGauge = 0;
        Assert.True(ArmyShape.LandPotential(p) == 0 && p.NavalPower == 0, "前提が崩れた：力が 0 でない");
        p.NeedLand = 2.0; p.NeedSea = 2.0;
        var lossy = new Discovery.WorldView(null, Loss: Enumerable.Repeat(0.5, Discovery.LossDomains).ToArray());
        foreach (var view in new[] { null, lossy })
        {
            var t = Discovery.Evaluate(w, view, w.Coef, includeKnown: true);
            foreach (var name in Land.Concat(Sea)) Assert.Equal(Discovery.TermMax, t[Row(name)].Need);
        }
        p.NeedLand = 0; p.NeedSea = 0;
        var none = Discovery.Evaluate(w, null, w.Coef, includeKnown: true);
        foreach (var name in Land.Concat(Sea)) Assert.Equal(0.0, none[Row(name)].Need);
    }

    /// <summary>港が 1 つも無い国は艦を発注できない＝海の必要量が正で海軍力が 0 でも、海の 2 行の必要性は 0（陸と空の 4 行は動かない）。
    /// 港を 1 つ戻すと飽和の端の 70。港を見ない式では 70 で赤。</summary>
    [Fact]
    public void 港の無い国は海の兵器の必要性が立たない()
    {
        var (_, w, p) = Uk();
        p.FleetGauge = 0;
        Assert.True(p.NavalPower == 0 && ArmyShape.LandPotential(p) > 0, "前提が崩れた：海軍力が 0 でないか、陸の力が無い");
        p.NeedSea = 2.0; p.NeedLand = ArmyShape.LandPotential(p);
        var port = w.Regions.Find(r => r.IsPort) ?? throw new Xunit.Sdk.XunitException("前提が崩れた：港の州が無い");
        foreach (var r in w.Regions) r.IsPort = false;
        var none = Discovery.Evaluate(w, null, w.Coef, includeKnown: true);
        foreach (var name in Sea) Assert.Equal(0.0, none[Row(name)].Need);
        foreach (var name in Land) Assert.Equal(40.0, none[Row(name)].Need, 9);
        port.IsPort = true;
        var one = Discovery.Evaluate(w, null, w.Coef, includeKnown: true);
        foreach (var name in Sea) Assert.Equal(Discovery.TermMax, one[Row(name)].Need);
    }

    /// <summary>時計の段が 0 の年代は、自国の力が 0（必要性が端の 70）でも、伝わりが無ければ 1 行も開かない＝前に比の形を退けた訳（弱い国が 1830 年代に開く）が戻らない。
    /// 対照：同じ盤で時計だけを開けると機関銃が開く。</summary>
    [Fact]
    public void 時計の段が無い年代は比がどれだけ大きくても開かない()
    {
        var (sim, w, p) = Uk();
        PlaceEngineers(w);
        SetRatio(p, 1e6);
        var closed = Land.Concat(Sea).Where(n => !w.Discovered[Row(n)]).ToArray();   // 弩級戦艦の前提に置いた装甲艦のほか
        Assert.Equal(5, closed.Length);
        var early = DiscoveryPremise.ClosedClock(w.LastDiscoveryView) with { Contact = null, Loss = null, NationCount = sim.Nations.Count, EngWorld = null };   // (2302) 世界の技師の和は置かない（下の試験と同じ＝自国が世界の全部）。1 四半期の軌道で他国に技師が居るかに依らせない
        Discovery.Step(w, early, w.Coef);
        foreach (var name in closed) Assert.False(w.Discovered[Row(name)], $"{name} が時計の段 0 で開いた");
        Discovery.Step(w, DiscoveryPremise.OpenClock(early), w.Coef);
        Assert.True(w.Discovered[Row("機関銃")], "対照が崩れた：時計を開けても機関銃が開かない");
    }

    /// <summary>技術が高く脅威が中くらい（比 1＝自国の力と同じ必要量）の大国は、伝わりが無くても自力で機関銃を開く。着手前は 68.9＋28＝96.9 で開かず赤。</summary>
    [Fact]
    public void 技術が高く脅威が中くらいの大国は自力で機関銃を開く()
    {
        var (sim, w, p) = Uk();
        int mg = Row("機関銃");
        PlaceEngineers(w);
        SetRatio(p, 1.0);
        // 見え方に世界の技師の和を置かない＝自国が世界の技師の全部（自国の項 1÷(1＋1/国の数)）
        var view = DiscoveryPremise.OpenClock() with { NationCount = sim.Nations.Count };
        var t = Discovery.Evaluate(w, view, w.Coef)[mg];
        Assert.InRange(t.Tech, 65.0, 70.0);
        Assert.Equal(0.0, t.Transmit);
        Discovery.Step(w, view, w.Coef);
        Assert.True(w.Discovered[mg], $"機関銃が開かない（技術 {t.Tech:F1}＋必要性 {t.Need:F1}）");
    }
}
