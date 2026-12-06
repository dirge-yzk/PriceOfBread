using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1650) c195vc 旗 <see cref="Coefficients.EquipFillPeaceNeed"/>（国軍の装備の充足の分母を平時の必要へ）の機構の番人。事前登録 measurements/m1650_20261206_prereg_vc.txt [7]。
/// 盤面は試験の中で置く：多国の盤面を 1 四半期進めた双子の、平時で軍の最も大きい国の首都州に、兵の倍率 k（MilitaryScalePeace×k）と戦時の倍率 W（MilitaryScale×k×W・MilitaryWarMultLast＝W）を置く。
/// 武器庫と予算は双子で同じ。戦時の摩耗の上乗せ（ArmsWarWearScale）は試験の係数で 0＝分母だけを見る。
/// Military は Diplomacy と同じ式＝兵÷SoldiersPerMilitary×即応度×質×結束＝双子で兵の比は k・質（上位段の充足）と結束が同じことを前提で確かめ、k×即応度で比べる。
/// 期待はエンジンの関数から作らない（前と後の即応度と、試験が置いた k だけ）。</summary>
public class EquipFillPeaceNeedTests
{
    const double K = 5.0, W = 10.0;

    static MultiNationSim Board()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 4242, _ => new UtilityAgent());
        sim.StepQuarter();
        sim.StepDay();
        return sim;
    }

    /// <summary>平時（MilitaryWarMultLast＝1）の国のうち軍の最も大きい国（双子で同じ国）。</summary>
    static int LargestPeaceArmy(MultiNationSim sim)
    {
        int best = -1;
        for (int k = 0; k < sim.Nations.Count; k++)
        {
            var r = sim.Nations[k].World.Region;
            if (r.MilitaryWarMultLast != 1.0 || r.ArmsStock is null || !(r.MilitaryScale > 0)) continue;
            if (best < 0 || r.MilitaryScale > sim.Nations[best].World.Region.MilitaryScale) best = k;
        }
        Assert.True(best >= 0, "前提：平時で軍需の調達が走った国が無い");
        return best;
    }

    sealed record Side(double Readiness, double Fill, double Quality, double Tier3, World World, Region Region);

    /// <summary>片側の盤面：旗・兵の倍率 k・戦時の倍率 wm・武器も予算も 0 にするか を置き、装備の決済の 1 か月と即応度の合成を走らせる。
    /// 即応度の合成は Military.Step（平時の枝＝徴募の枝は通さない・暮らし×首都州の装備の充足）。</summary>
    static Side Run(double flag, double k, double wm, bool empty)
    {
        var sim = Board();
        int i = LargestPeaceArmy(sim);
        var w = sim.Nations[i].World; var r = w.Region; var c = w.Coef;
        Assert.Equal(r.MilitaryScalePeace, r.MilitaryScale);   // 前提：平時の盤面
        c.EquipFillPeaceNeed = flag;
        c.ArmsWarWearScale = 0.0;
        if (empty)
        {
            foreach (int g in r.ArmsStock!.Keys.ToList()) r.ArmsStock[g] = 0.0;
            r.MilitaryBudget = 0.0; r.MilitaryBudgetCeiling = 0.0;
        }
        else
        {
            // 軍の予算は試験が置く（双子で同じ）＝徴募の前の平時の必要を 2 回買える額（試験が市場の値段から自分で数える）。
            // 開幕の盤面は予算 0 の国がある＝消耗品を買わない盤面では分母の違いが見えない（突然変異 μ0 が緑だった・事前登録の追記 [18]）。
            double cost = 0;
            for (int b = 0; b < c.MilitaryGoods.Length; b++)
            {
                int g = c.MilitaryGoods[b];
                if (Array.IndexOf(c.FleetGoodIds, g) >= 0) continue;
                cost += r.MilitaryScalePeace * c.MilitaryRates[b] * Discovery.GoodGate(r, g) * r.Markets[g].Price;
            }
            Assert.True(cost > 0, "前提：平時の装備の必要額が 0");
            r.MilitaryBudget = 2.0 * cost; r.MilitaryBudgetCeiling = 2.0 * cost;
        }
        double peace = r.MilitaryScalePeace;
        r.MilitaryScalePeace = peace * k;
        r.MilitaryScale = peace * k * wm;
        r.MilitaryWarMultLast = wm;
        EconomyStep.Run(r, c, 1.0, w.Bank, w);
        Military.Step(w, c, atWar: false);
        return new Side(w.MilitaryReadiness, r.MilitaryEquipFill, r.MilitaryQualityFill, r.MilitaryTier3Fill, w, r);
    }

    static void SameQuality(Side a, Side b)
    {
        Assert.Equal(a.Quality, b.Quality);   // 前提：Military の質の項が双子で同じ（1783 年は上位段が未発見）
        Assert.Equal(a.Tier3, b.Tier3);
        Assert.Equal(a.World.EthnicUnity, b.World.EthnicUnity);   // 結束の項
    }

    /// <summary>T1：旗 1＝武器庫と予算が同じ国で、戦時に兵を 5 倍に徴募しても、Military（k×即応度）は徴募の前を下回らない。
    /// ⚠突然変異 μ0（旗 0）・μ1（旧の分母へ戻す）・μ2（耐久品の持ち分を 2 乗）・μ3（目標に戦時の必要を渡す）で赤。</summary>
    [Fact]
    public void 旗1では戦時に兵を5倍に徴募してもMilitaryが徴募の前を下回らない()
    {
        var before = Run(1, 1.0, 1.0, empty: false);
        var after = Run(1, K, W, empty: false);
        SameQuality(before, after);
        Assert.True(before.Readiness > 0, $"前提：徴募の前の即応度が 0（{before.Readiness}）");
        Assert.True(before.Fill < 1.0, $"前提：徴募の前の装備が満ちている（{before.Fill}）＝分母の違いが見えない");
        Assert.True(K * after.Readiness >= before.Readiness * (1 - 1e-9),
            $"旗 1：徴募の後の Military が前を下回った（前 {before.Readiness:G6}・後 {K}×{after.Readiness:G6}）");
    }

    /// <summary>T1z：旗 0（今の道）＝戦時の倍率が消耗品の分母に掛かり、同じ盤面で Military が徴募の前の 9 割を下回る（今の道の記録の番人）。</summary>
    [Fact]
    public void 旗0では戦時の倍率で徴募の後のMilitaryが前を下回る()
    {
        var before = Run(0, 1.0, 1.0, empty: false);
        var after = Run(0, K, W, empty: false);
        SameQuality(before, after);
        Assert.True(before.Readiness > 0, "前提：徴募の前の即応度が 0");
        Assert.True(K * after.Readiness < 0.9 * before.Readiness,
            $"旗 0：徴募の後の Military が前を下回らない（前 {before.Readiness:G6}・後 {K}×{after.Readiness:G6}）＝消耗品を買っていない盤面の疑い");
    }

    /// <summary>T2（効きすぎの側）：武器庫も予算も 0 の国は、旗 1 で戦時に兵を 5 倍に徴募しても Military が増えない（装備の充足は 0 のまま）。
    /// ⚠突然変異 μ4（Military.Step が首都州でない州の充足を読む）で赤。</summary>
    [Fact]
    public void 武器も予算も0の国は徴募してもMilitaryが増えない()
    {
        var before = Run(1, 1.0, 1.0, empty: true);
        var after = Run(1, K, W, empty: true);
        SameQuality(before, after);
        Assert.Equal(0.0, before.Fill);   // 前提：武器も予算も 0 の盤面
        Assert.Equal(0.0, after.Fill);
        Assert.Equal(0.0, after.Readiness);
        Assert.True(K * after.Readiness <= before.Readiness, $"武器も予算も無いのに Military が増えた（前 {before.Readiness}・後 {K}×{after.Readiness}）");
    }

    /// <summary>T3：平時（戦時の倍率 1）は旗 0 と旗 1 で装備の充足と武器庫がビット一致（MilitaryScale と MilitaryScalePeace が同じ値）。</summary>
    [Fact]
    public void 平時は旗0と旗1でビット一致()
    {
        var a = Run(0, 1.0, 1.0, empty: false);
        var b = Run(1, 1.0, 1.0, empty: false);
        Assert.Equal(a.Fill, b.Fill);
        Assert.Equal(a.Readiness, b.Readiness);
        Assert.Equal(a.Region.ArmsStock!.Count, b.Region.ArmsStock!.Count);
        foreach (var (g, v) in a.Region.ArmsStock) Assert.Equal(v, b.Region.ArmsStock[g]);
    }

    /// <summary>T4：計器 equipden_s は同じ盤面の旧と新の充足を当てる＝旗 0 の行の equipFillPeaceShare が旗 1 のエンジンの充足に、旗 1 の行の equipFillOldShare が旗 0 のエンジンの充足に一致（相対 1e-8・G10 の書式）。
    /// quarter の列は引数の q をそのまま書く（他の表の選びに依らない）。</summary>
    [Fact]
    public void 計器equipdenは同じ盤面の旧と新の充足を当てる()
    {
        var x = Run(0, K, W, empty: false);
        var y = Run(1, K, W, empty: false);
        Assert.True(x.Fill < 1.0 && y.Fill < 1.0, $"前提：充足が 1 で止まっていない（旧 {x.Fill}・新 {y.Fill}）");
        Assert.True(y.Fill > x.Fill, $"前提：新の充足が旧より大きい（旧 {x.Fill}・新 {y.Fill}）");
        string[] hdr = Instruments.EquipDenHeaderText.Split('\t');
        string rx = Instruments.EquipDenRow(x.World, 7)!, ry = Instruments.EquipDenRow(y.World, 7)!;
        Assert.NotNull(rx); Assert.NotNull(ry);
        double Col(string row, string name) => double.Parse(row.Split('\t')[Array.IndexOf(hdr, name)], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(hdr.Length, rx.Split('\t').Length);
        Assert.Equal("q7", rx.Split('\t')[0]);
        Assert.Equal(W, Col(rx, "warMultRatio"));
        Assert.Equal(0.0, Col(rx, "peaceNeedFlag")); Assert.Equal(1.0, Col(ry, "peaceNeedFlag"));
        Assert.Equal(y.Fill, Col(rx, "equipFillPeaceShare"), y.Fill * 1e-8);
        Assert.Equal(x.Fill, Col(ry, "equipFillOldShare"), x.Fill * 1e-8);
        Assert.Equal(x.Fill, Col(rx, "engineEquipFillShare"), x.Fill * 1e-8);
        Assert.Null(Instruments.EquipDenRow(Run(1, 1.0, 1.0, empty: false).World, 7));   // 平時は行を出さない
    }
}
