using System;
using System.IO;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/tariff：AI の関税の目標は今の盤面だけで決まる＝姿勢の基準＋守りの項＋相手の関税への応え。
/// 期待の値は手の数か設計の式（0.25×採算が負の財の輸入÷（全ての輸入＋国内の産出）・0.5×（相手の平均−自国））から作る。</summary>
public class TariffTargetFromBoardTests
{
    private static MultiNationSim FourNations(Func<NationConfig, INationAgent>? agents = null)
        => new([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789, agents);

    /// <summary>全ての国の関税をそろえる（応えの項＝0）・全ての作り手の採算を置く・輸入を 1 つの財だけに置く。</summary>
    private static (World W, double[] Imp, int Gid, double Y) Board(double margin)
    {
        var sim = FourNations();
        foreach (var n in sim.Nations) n.World.Tariff = 0.2;
        var w = sim.Nations[0].World;
        int gid = w.Regions[0].Producers.First(p => p.GoodId >= 0 && Catalog.Goods[p.GoodId].Tier != GoodTier.Service).GoodId;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
            {
                p.SmoothedMargin = p.GoodId == gid ? margin : 0.1;
                if (p.GoodId == gid) { p.Scale = Math.Max(p.Scale, 1.0); p.Bankrupt = false; }
            }
        var imp = new double[Catalog.Goods.Length];
        w.ImportsByGood = imp;
        double y = w.NominalGdpPerMonth.Value;
        Assert.True(y > 1, "前提が崩れた：国内の産出が 0");
        return (w, imp, gid, y);
    }

    private static double Decide(UtilityAgent a, World w) { a.DecideQuarter(w); return w.Policy.TariffTarget; }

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
                double v = w.LastExportValue + w.LastImportValue;
                if (v > 1e-6) seen++;
                Assert.Equal(before[i] + k * (v - before[i]), w.TradeValueSmoothed, 9);
            }
        }
        Assert.True(seen >= 6, $"前提が崩れた：貿易が無い（{seen}）");
    }

    [Fact]
    public void 応えと平滑はセーブの往復で変わらない()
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
