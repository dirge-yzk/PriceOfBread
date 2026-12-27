using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>関税の目標と施行、貿易の取扱高の平滑。AI の関税の選びは AiTaxTests（T16・T17）。期待の値は手の数か設計の式から作る。</summary>
public class TariffTargetFromBoardTests
{
    private static MultiNationSim FourNations(Func<NationConfig, INationAgent>? agents = null)
        => new([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789, agents);

    [Fact]
    public void プレイヤーの置いた関税は相手の関税に動かされない()
    {
        var sim = FourNations();
        for (int i = 0; i < sim.Nations.Count; i++)
        {
            var w = sim.Nations[i].World;
            w.PoliticsEnabled = false;             // 政治の抵抗を外す＝目標と法の関係だけを見る
            w.Tariff = w.Policy.TariffTarget = i == 0 ? 0.2 : 0.8;
        }
        sim.Nations[0].World.SelfPower!.IsPlayer = true;
        for (int q = 0; q < 6; q++) sim.StepQuarter();
        Assert.Equal(0.2, sim.Nations[0].World.Policy.TariffTarget, 12);
        Assert.Equal(0.2, sim.Nations[0].World.Tariff, 9);
    }

    [Fact]
    public void 取扱高の平滑は清算のたびに同じ重みで入る()
    {
        var sim = FourNations();
        sim.StepQuarter();
        double k = 1.0 - Math.Pow(1.0 - 0.1, 1.0 / 3.0);
        int seen = 0;
        for (int m = 0; m < 6; m++)
        {
            var before = sim.Nations.Select(n => n.World.TradeValueSmoothed).ToArray();
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            for (int i = 0; i < before.Length; i++)
            {
                var w = sim.Nations[i].World;
                double v = w.LastExportValue + w.ImportsByGood!.Sum();   // 輸入は運賃込み
                if (v > 1e-6) seen++;
                Assert.Equal(before[i] + k * (v - before[i]), w.TradeValueSmoothed, 9);
            }
        }
        Assert.True(seen >= 6, $"前提が崩れた：貿易が無い（{seen}）");
    }

    [Fact]
    public void 関税の目標と平滑はセーブの往復で変わらない()
    {
        var sim = FourNations(_ => new UtilityAgent());
        sim.StepQuarter();
        for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();   // 四半期の途中（平滑が 1 か月分入った所）
        using var ms = new MemoryStream();
        SaveGame.Save(sim, ms);
        ms.Position = 0;
        var back = SaveGame.Load(ms);
        foreach (var s in new[] { sim, back })
            for (int d = 0; d < 2 * Calendar.DaysPerQuarter; d++) s.StepDay();
        var sd = SaveGame.StateDiff(sim, back, 4);
        Assert.True(sd.Values == 0, $"値の違い {sd.Values} 件：{string.Join(" ／ ", sd.Samples)}");
    }
}
