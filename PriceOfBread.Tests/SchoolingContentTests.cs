using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>受けた教育の中身（Pop.SchoolingConvStock＝字の読める人 1 人あたり）の試験。期待値は手の式（公教育 1.0・宗教教育 0.15・教育の法なし 0.1、読み手の人数の足し引き）。
/// 突然変異：人の数の重みへ戻す・g を消す・Blend の行を消す・開幕の値を消す／0.15 に固定・植民地の行を消す → 赤。</summary>
public class SchoolingContentTests
{
    private const double Public = 1.0, Religious = 0.15, NoLaw = 0.1;

    private static World Alone(string name = "フランス") => new Simulation(WorldData.ByName(name).ToScenario(7), new NullAgent()).World;
    private static double Readers(Pop p) => p.Size * p.Literacy * p.SchoolingConvStock;

    /// <summary>1 か月に大人へ入れ替わる割合＝入ってくる人÷（大人＋入ってくる人）。</summary>
    private static double Turnover(Pop p)
    {
        double e = p.EnteringAdultsMonthly(), a = p.AgeShare(AgeLayout.OfLength(p.Ages.Length).AdultAge, double.PositiveInfinity);
        return e / (a + e);
    }

    [Fact]
    public void 識字が上がると新しい読み手の分だけ中身が今の法へ寄る()
    {
        var w = Alone(); w.EducationLaw = EducationLaw.Public;
        var p = w.Region.Pops[1]; p.Literacy = 0.1; p.SchoolingConvStock = 0.15;
        double keep = 0.1;   // 開幕から残っている読み手（人口 1 人あたり）
        int m = 0;
        for (; m < 200 && p.Literacy < 0.2; m++) { p.EducationFill = 1.0; keep *= 1.0 - Turnover(p); TechEducation.GrowLiteracy(w, w.Coef); }
        Assert.InRange(m, 5, 199);
        double want = (keep * 0.15 + (p.Literacy - keep) * Public) / p.Literacy;
        Assert.Equal(want, p.SchoolingConvStock, 9);
        Assert.InRange(p.SchoolingConvStock, 0.5, 0.7);
    }

    [Fact]
    public void 識字が動かない層と下がる層の中身は世代の入れ替わりの分だけ寄る()
    {
        var w = Alone(); w.EducationLaw = EducationLaw.Public;
        var p = w.Region.Pops[1]; double g = Turnover(p);
        Assert.True(g > 1e-4, $"前提：大人へ入る人が居る（{g}）");
        p.Literacy = p.EducationFill = 0.4; p.SchoolingConvStock = 0.15;
        TechEducation.GrowLiteracy(w, w.Coef);
        Assert.Equal(0.4, p.Literacy);
        Assert.Equal(0.15 * (1 - g) + Public * g, p.SchoolingConvStock, 12);

        p.Literacy = 0.8; p.EducationFill = 0.0; p.SchoolingConvStock = 0.15;
        TechEducation.GrowLiteracy(w, w.Coef);
        Assert.True(p.Literacy < 0.8);
        Assert.Equal(((1 - g) * 0.8 * 0.15 + (p.Literacy - (1 - g) * 0.8) * Public) / p.Literacy, p.SchoolingConvStock, 12);

        w.WarmupFrozen = true; double c0 = p.SchoolingConvStock;
        TechEducation.GrowLiteracy(w, w.Coef);
        Assert.Equal(c0, p.SchoolingConvStock);   // 助走の間は識字と同じく動かない
    }

    [Theory]
    [InlineData(double.NaN)]   // 移る人の識字＝送り手の平均
    [InlineData(0.55)]         // 識字の高い人を選んで移す（Meritocracy の移り）
    public void 人が移っても読み手の中身の総量は同じ(double literacy)
    {
        var a = new Pop { ClassId = 1, Size = 1000, Literacy = 0.1, SchoolingConvStock = 0.15 };
        var b = new Pop { ClassId = 2, Size = 300, Literacy = 0.6, SchoolingConvStock = 1.0 };
        double sum = Readers(a) + Readers(b);
        Pop.Blend(a, b, 100, literacy: literacy);
        Assert.Equal(sum, Readers(a) + Readers(b), 9);
        double lit = double.IsNaN(literacy) ? 0.1 : literacy;
        Assert.Equal((300 * 0.6 * 1.0 + 100 * lit * 0.15) / (300 * 0.6 + 100 * lit), b.SchoolingConvStock, 12);
        Pop.Blend(b, a, 100);
        Assert.Equal(sum, Readers(a) + Readers(b), 9);
    }

    [Fact]
    public void 空の器は送り手の中身をそのまま受け取り読み手が居なければ触らない()
    {
        var a = new Pop { ClassId = 1, Size = 1000, Literacy = 0.3, SchoolingConvStock = 0.42 };
        var empty = new Pop { ClassId = 5, Size = 0, Literacy = 0.9, SchoolingConvStock = 0.7 };
        Pop.Blend(a, empty, 10);
        Assert.Equal(0.42, empty.SchoolingConvStock, 12);
        a.Literacy = 0; var none = new Pop { ClassId = 6, Size = 0, SchoolingConvStock = 0.7 };
        Pop.Blend(a, none, 10);
        Assert.Equal(0.7, none.SchoolingConvStock);
    }

    [Theory]
    [InlineData("イギリス", Public)]
    [InlineData("アメリカ", Public)]
    [InlineData("プロイセン", Public)]
    [InlineData("ネーデルラント", Public)]
    [InlineData("ザクセン", Public)]
    [InlineData("フランス", Religious)]
    [InlineData("日本", Religious)]
    public void 開幕の中身は開幕の法の値(string name, double want)
    {
        foreach (var p in Alone(name).AllPops()) Assert.Equal(want, p.SchoolingConvStock);
    }

    [Fact]
    public void 助走の後の最初の四半期に公教育へ替わっても中身は宗教教育の側から始まる()
    {
        string[] names = ["フランス", "スウェーデン", "日本", "イギリス"];
        var sim = new MultiNationSim(names.Select(WorldData.ByName).ToArray(), 1789UL, _ => new UtilityAgent());
        sim.WarmupEconomy(1); sim.StepQuarter();
        int seen = 0;
        foreach (var n in sim.Nations.Take(3))
        {
            Assert.Equal(EducationLaw.Public, n.World.EducationLaw);   // 前提：AI は最初の四半期に公教育へ替える
            foreach (var r in n.World.Regions.Where(r => r.Tier != RegionTier.Colonial))
                foreach (var p in r.Pops.Where(p => p.Size > 1 && p.Literacy >= 0.1 && !p.IsSoldier && !p.IsCriminal))
                { seen++; Assert.InRange(p.SchoolingConvStock, 0.15 + 1e-6, 0.35); }
        }
        Assert.True(seen > 20, $"前提：見た層が {seen}");
    }

    [Fact]
    public void 公教育の宗主国が植民地を州にした時の現地住民の中身は教育の法なしの値()
    {
        var w = Alone("イギリス"); w.EducationLaw = EducationLaw.Public;
        Colony Col(string n) => new() { Name = n, Resources = [], PopSize = 10, Population = 1.0, Literacy = 0.2 };
        var reg = Simulation.PromoteColonyToRegion(w, w.Coef, Col("試験の植民地"), RegionTier.Colonial);
        var natives = reg.PopOf(1)!;
        Assert.Equal(10.0, natives.Size, 9); Assert.Equal(NoLaw, natives.SchoolingConvStock);

        natives.SchoolingConvStock = 1.0; natives.Literacy = 0.6;   // 既に在る州へ合わせる道
        double before = Readers(natives);
        var same = Simulation.PromoteColonyToRegion(w, w.Coef, Col("試験の植民地"), RegionTier.Colonial);
        Assert.Same(reg, same);
        Assert.Equal(before + 10 * 0.2 * NoLaw, Readers(natives), 9);
    }

    [Fact]
    public void 人の居る層に中身の無い読み手は居ない()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL) { DiplomacyFrozen = true };
        void All(string when)
        {
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Pops)
                Assert.True(!(p.Size > 0 && p.Literacy > 0) || p.SchoolingConvStock >= NoLaw - 1e-12, $"{when}：{r.Name} {p.ClassName} 人 {p.Size} 識字 {p.Literacy} 中身 {p.SchoolingConvStock}");
        }
        All("開幕と開幕の植民地");
        var uk = sim.Nations.First(n => Instruments.NameOf(n.World) == "イギリス").World;
        var sec = uk.Regions.First(r => r.Id != 0 && r.Tier != RegionTier.Colonial);
        foreach (var p in sec.Pops) p.SchoolingConvStock = 0.33;   // 今の法の値（1.0）でない印
        int n0 = sim.Nations.Count; uk.PendingSecessionWars = [sec]; sim.SpawnSecededNations();
        Assert.Equal(n0 + 1, sim.Nations.Count);
        foreach (var p in sec.Pops) Assert.Equal(0.33, p.SchoolingConvStock);   // 分離で生まれた国は親の州の値のまま
        sim.StepQuarter();
        All("分離の後の四半期");
    }
}
