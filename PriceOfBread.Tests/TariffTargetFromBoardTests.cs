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
    public void 輸入の1か月の揺れは次の決めで目標に残らない()
    {
        var (w, imp, gid, y) = Board(margin: -0.5);
        var agent = new UtilityAgent();
        imp[gid] = 0.10 * y;
        double t0 = Decide(agent, w);
        imp[gid] = 0.10 * y * 1.6;                 // 1 か月だけの揺れ
        double t1 = Decide(agent, w);
        imp[gid] = 0.10 * y;
        double t2 = Decide(agent, w);
        Assert.Equal(t0, t2, 12);
        Assert.Equal(0.25 * (0.16 / 1.16 - 0.10 / 1.10), t1 - t0, 9);   // 揺れの間も、動くのは輸入の割合の分だけ（約 0.012）
    }

    [Fact]
    public void 守りの項は採算が負の財の輸入の割合に比例する()
    {
        var (w, imp, gid, y) = Board(margin: -0.5);
        int other = w.Regions[0].Producers.First(p => p.GoodId != gid && Catalog.Goods[p.GoodId].Tier != GoodTier.Service).GoodId;
        var agent = new UtilityAgent();
        double t0 = Decide(agent, w);              // 輸入 0＝守りの項 0
        imp[gid] = 0.3 * y; imp[other] = 0.2 * y;   // other は黒字＝分母にだけ入る
        Assert.Equal(0.25 * 0.3 / 1.5, Decide(agent, w) - t0, 9);
        imp[gid] = 0;
        Assert.Equal(t0, Decide(agent, w), 12);    // 採算が負の財の輸入が 0 に戻れば項も 0
    }

    [Fact]
    public void 採算が負の財が無ければ姿勢の基準のまま()
    {
        var (w, imp, gid, y) = Board(margin: 0.5);
        w.Policy.TariffTarget = 0.4;               // 前の目標は残らない
        var agent = new UtilityAgent();
        imp[gid] = 0.10 * y;
        double t0 = Decide(agent, w);
        imp[gid] = 0.50 * y;
        double t1 = Decide(agent, w);
        var bases = new[] { 0.0, 0.2, 0.3, -0.10 };   // 置かない・工業・軍国・安売り
        Assert.Contains(bases, b => Math.Abs(b - t0) < 1e-12);
        Assert.Equal(t0, t1, 12);
    }

    [Fact]
    public void 目標は為替に依らない()
    {
        double[] got = new double[2];
        for (int k = 0; k < 2; k++)
        {
            var (w, imp, gid, y) = Board(margin: -0.5);
            double fx = k == 0 ? 1.0 : 0.25;
            w.ExchangeRate = fx;
            var agent = new UtilityAgent();
            imp[gid] = 0.0002 * y * fx;            // 金建て＝自国の通貨の額×為替
            Decide(agent, w);
            imp[gid] = 0.002 * y * fx;
            got[k] = Decide(agent, w);
        }
        Assert.Equal(got[0], got[1], 12);
    }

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
    public void AIは取扱高で重みを付けた相手の関税の平均に応える()
    {
        var sim = FourNations();
        var ws = sim.Nations.Select(n => n.World).ToArray();
        foreach (var a in ws) foreach (var b in ws) if (!ReferenceEquals(a, b)) Assert.False(sim.Diplomacy.HasAlliance(a.SelfPower!, b.SelfPower!), "前提が崩れた：開幕に同盟がある");
        double[] trade = [5, 3, 1, 0];
        for (int i = 0; i < 4; i++) { ws[i].Tariff = 0.2; ws[i].TradeValueSmoothed = trade[i]; }
        var agent = new UtilityAgent();
        double t0 = Decide(agent, ws[0]);          // 差 0＝応え 0
        ws[1].Tariff = 0.8; ws[2].Tariff = 0.4; ws[3].Tariff = 1.0;   // 取扱高 0 の国の関税は入らない
        double t1 = Decide(agent, ws[0]);
        Assert.Equal(0.5 * ((3 * 0.8 + 1 * 0.4) / 4 - 0.2), t1 - t0, 12);   // 0.25
        ws[1].Tariff = ws[2].Tariff = 0.0; ws[3].Tariff = 0.0;
        Assert.Equal(t0, Decide(agent, ws[0]), 12);   // 相手が低くても、同盟が無ければ下げない・上げた分は残らない
    }

    /// <summary>四半期の頭の輪で、先の国が法を動かしても、後の国が読む相手の関税は四半期の頭の値（国の並び順に依らない）。</summary>
    private sealed class MovesOwnTariff(double to) : INationAgent
    {
        public void DecideQuarter(World world) { if (to >= 0) world.Tariff = to; }
    }

    [Fact]
    public void 応えは先の国が動いた後の関税を読まない()
    {
        double Run(double to)
        {
            var sim = FourNations(c => c.Name == NationConfig.France().Name ? new MovesOwnTariff(to) : c.Name == NationConfig.Japan().Name ? new UtilityAgent() : new NullAgent());
            foreach (var n in sim.Nations) { n.World.Tariff = 0.2; n.World.Policy.TariffTarget = 0.2; n.World.TradeValueSmoothed = 1; }
            sim.StepDay();
            Assert.Equal(to >= 0 ? to : 0.2, sim.Nations[0].World.Tariff, 1);   // 対照：先の国の法は動いている
            return sim.Nations[1].World.Policy.TariffTarget;
        }
        Assert.Equal(Run(-1), Run(0.9), 12);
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
