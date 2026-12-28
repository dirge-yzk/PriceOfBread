using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>
/// (2220) 線 c342lf：女性の権利が教育権の段のとき母の識字・女性の識字を 1.25 倍にする上乗せ（旧 WomenEduLitBonus）を消した番人。
/// 門 2：賃金の保持を同じに置けば、教育権の段とその 1 つ下の段（財産権）で、①識字の伸び（GrowLiteracy の世代の流れ）と ②出生の率（DemographicStep の fertility）が同じ。
///   逆側＝賃金の保持を変えると両方が動く（段でなく保持が効く）。期待の値は MotherLiteracyRatio の式を手で書いた数（床＋(1−床)×保持）。
/// </summary>
public class WomenEduNoBonusTests
{
    private static World Board(WomenRightsLaw stage, double retention)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(67), new NullAgent());
        var w = sim.World;
        w.WomenRights = stage; w.WomenWageRetention = retention;
        w.WarmupFrozen = false;
        return w;
    }

    private static double GrownLiteracy(WomenRightsLaw stage, double retention, out double expectMother)
    {
        var w = Board(stage, retention); var c = w.Coef;
        var p = w.Region.Pops[1];
        p.Literacy = 0.8; p.EducationFill = 0.0;   // 支えの無い識字＝世代の流れで下がる側
        expectMother = c.FemaleLitFloor + (1.0 - c.FemaleLitFloor) * retention;   // 手の式
        TechEducation.GrowLiteracy(w, c);
        return p.Literacy;
    }

    private static (double fert, double room) Fertility(WomenRightsLaw stage, double retention)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(67), new NullAgent());   // DemographicStep は Simulation の口
        var w = sim.World; w.WomenRights = stage; w.WomenWageRetention = retention; w.WarmupFrozen = false;
        foreach (var r in w.Regions) foreach (var p in r.Pops) { p.Literacy = 0.9; p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; }
        double arable = 0, rural = 0;   // 空き土地の出生の上乗せ room を盤から手の式で数える（耕地÷農村人口−1・重み・上限）。DemographicStep の前の盤で
        foreach (var r in w.Regions) if (r.ArableLand < 1e8) { arable += r.ArableLand; rural += r.SumRuralPopulation(); }
        double room = w.Coef.LandRoomFertilityWeight > 0 && rural > 1e-9 ? w.Coef.LandRoomFertilityWeight * Math.Max(0, arable / rural - 1.0) : 0;
        room = Math.Min(room, w.Coef.LandRoomFertilityCap);
        sim.DemographicStep();
        return (w.DiagFertility, room);
    }

    [Fact]
    public void 門2_識字の伸びは教育権の段と1つ下の段で同じ_賃金の保持を変えると動く()
    {
        double edu = GrownLiteracy(WomenRightsLaw.Education, 0.5, out double mother);
        double prop = GrownLiteracy(WomenRightsLaw.Property, 0.5, out _);
        double none = GrownLiteracy(WomenRightsLaw.None, 0.5, out _);
        var p = Board(WomenRightsLaw.Education, 0.5).Region.Pops[1];
        double expect = p.GenerationalMix(0.8, mother * 0.8, 1);   // 若者は母の識字の比×大人の識字を持ち込む（手の比 mother＝0.6＋0.4×0.5）
        Assert.Equal(prop, edu);
        Assert.Equal(none, edu);
        Assert.Equal(expect, edu, 12);
        double hi = GrownLiteracy(WomenRightsLaw.Education, 1.0, out double motherHi);
        Assert.True(motherHi > mother && hi > edu, $"賃金の保持を上げると母の識字の比が上がり、字を忘れにくい：{edu} → {hi}");
    }

    [Fact]
    public void 門2_出生の率は教育権の段と1つ下の段で同じ_賃金の保持を変えると動く()
    {
        var (edu, room) = Fertility(WomenRightsLaw.Education, 0.5);
        var (prop, _) = Fertility(WomenRightsLaw.Property, 0.5);
        var c = new Coefficients();
        double femaleLit = 0.9 * (c.FemaleLitFloor + (1.0 - c.FemaleLitFloor) * 0.5);   // 手の式
        double hi = c.FertilityBase * (1.0 + room);
        double expect = Math.Clamp(hi - c.FertilityLitSlope * Math.Max(0, femaleLit - c.FertilityLitOnset), c.FertilityFloor, hi);
        Assert.True(femaleLit > c.FertilityLitOnset && expect > c.FertilityFloor, "前提：下限に張り付いていない");
        Assert.Equal(prop, edu);
        Assert.True(Math.Abs(edu - expect) < 1e-9, $"出生の率 {edu} は手の式 {expect} と一致するはず");
        var (lowRet, _) = Fertility(WomenRightsLaw.Education, 0.0);
        Assert.True(lowRet > edu, $"賃金の保持が低いと女性の識字が低く出生の率が高い：{lowRet} ＞ {edu}");
    }
}
