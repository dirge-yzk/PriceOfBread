using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1840) c249pt 特許の行と技術水準の計算の残りの削除の番人＝機構と不変条件。事前登録 measurements/m1840_20261213_prereg_pt.txt。
/// 期待は名簿（作者 12-09〈工業化度・技術水準・条約港は廃止済み〉・台帳 A078）の名の一覧を手で書いた物で、ソースの形から作らない。
/// 突然変異＝World に TechLevel を戻す／Coefficients に PatentInnovationBonus を戻す／Catalog に特許の行を戻す → 赤。</summary>
public class PatentTechCalcRemovedTests
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    [Fact]
    public void Worldに技術水準と特許の欄が無い()
    {
        foreach (var n in new[] { "TechLevel", "WorldTechLevel", "PatentLaw" })
        {
            Assert.Null(typeof(World).GetProperty(n, All));
            Assert.Null(typeof(World).GetField(n, All));
        }
    }

    [Fact]
    public void 係数に技術の段と特許の係数が無い()
    {
        foreach (var n in new[] { "AdoptionCeiling", "FrontierCeiling", "TechGrowthRate", "EliteForCatchup", "CatchupFraction", "CatchupFractionAdvanced",
                                  "CatchupAbsorptionBlend", "AdoptionRate", "AdoptionRateAdvanced", "InnovationRate", "InnovationScale",
                                  "FrontierFreedomThreshold", "InnovationEliteSubstitute", "PatentInnovationBonus", "StartWarmupTechIterations",
                                  "TransportRevolutionOnset", "TransportRevolutionSpan" })
            Assert.Null(typeof(Coefficients).GetField(n, All));
        Assert.NotNull(typeof(Coefficients).GetField("EliteForFullTech", All));   // 残す物＝吸収の項（AbsorptionOf）が読む
    }

    [Fact]
    public void 技術の成長と助走の関数が無い()
    {
        Assert.Null(typeof(TechEducation).GetMethod("GrowTech", All));
        Assert.Null(typeof(MultiNationSim).GetMethod("WarmupTech", All));
        Assert.Null(typeof(Discovery).GetField("PatentRow", All));
    }

    [Fact]
    public void 発見の表に特許の行が無く_開幕の既知の名は全て表にある()
    {
        Assert.DoesNotContain(Catalog.Discoveries, d => d.Name == "特許");
        Assert.Equal(-1, Catalog.DiscoveryRowNamed("特許"));
        int known = 0;
        foreach (var cfg in WorldData.Nations())
            foreach (var name in cfg.KnownDiscoveries) { known++; Assert.True(Catalog.DiscoveryRowNamed(name) >= 0, $"{cfg.Name}：{name}"); }
        Assert.True(known >= 1, "開幕の既知の発見が 1 件も無い（蒸気機関の対照）");
        Assert.Contains("蒸気機関", WorldData.Nations().First(n => n.Name == "イギリス").KnownDiscoveries);
        Assert.DoesNotContain(Catalog.Discoveries, d => d.Name == "株式会社");   // (1931) c272js 株式会社の行も消した（旧＝制度の行は株式会社が残る〔列 ⑥〕）
    }

    /// <summary>(1931) c272js 門 G2（事前登録 measurements/m1931_20261216_prereg_js.txt）：発見の表に制度の分野と株式会社の行が無い（台帳 A078〈特許〉〈株式会社〉の行を両方消す）。
    /// 思想の行（伝わりの枠）は 4 行で全て思想の分野。突然変異 μ2＝Catalog に〈株式会社〉の行を戻す → 赤。</summary>
    [Fact]
    public void 発見の表に制度の分野と株式会社の行が無い()
    {
        Assert.Equal(-1, Catalog.DiscoveryRowNamed("株式会社"));
        Assert.DoesNotContain(Catalog.Discoveries, d => d.Name.Contains("株式"));
        Assert.DoesNotContain("Institution", System.Enum.GetNames(typeof(DiscoveryField)));
        Assert.True(Catalog.Discoveries.Length >= 40, $"前提が崩れた：発見の表を読めていない（{Catalog.Discoveries.Length} 行）");
        Assert.Equal(new[] { "社会主義", "共産主義", "帝国主義", "ファシズム" }, Discovery.SpreadRows.Select(r => Catalog.Discoveries[r].Name).ToArray());
        foreach (int r in Discovery.SpreadRows) Assert.Equal(DiscoveryField.Idea, Catalog.Discoveries[r].Field);
        Assert.Equal(Catalog.Discoveries.Count(d => d.Good == Catalog.NoGood), Discovery.SpreadRows.Length);   // 財を持たない行は思想の行だけ
    }
}
