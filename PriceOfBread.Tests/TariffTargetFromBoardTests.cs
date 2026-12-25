using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/tariff：AI の関税の目標は今の盤面だけで決まる＝姿勢の基準＋相手の関税への応え。
/// 期待の値は手の数か設計の式（0.5×（相手の平均−自国）・0.5×（自国−同盟の相手の平均））から作る。</summary>
public class TariffTargetFromBoardTests
{
    private static MultiNationSim FourNations(Func<NationConfig, INationAgent>? agents = null)
        => new([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789, agents);

    private static double Decide(UtilityAgent a, World w) { a.DecideQuarter(w); return w.Policy.TariffTarget; }

    [Fact]
    public void 採算割れの財の輸入が増えても目標は姿勢の基準のまま()
    {
        var sim = FourNations();
        foreach (var n in sim.Nations) n.World.Tariff = 0.2;   // 全ての国をそろえる＝応えの項 0
        var w = sim.Nations[0].World;
        foreach (var r in w.Regions) foreach (var p in r.Producers) p.SmoothedMargin = -0.5;
        double y = w.NominalGdpPerMonth.Value;
        Assert.True(y > 1, "前提が崩れた：国内の産出が 0");
        w.Policy.TariffTarget = 0.4;               // 前の目標は残らない
        var agent = new UtilityAgent();
        var imp = w.ImportsByGood = new double[Catalog.Goods.Length];
        double[] bases = [0.0, 0.2, 0.3, -0.10];   // 置かない・工業・軍国と財政・安売り
        foreach (double share in new[] { 0.01, 0.5, 0.01 })
        {
            Array.Fill(imp, share * y / imp.Length);
            double t = Decide(agent, w);
            Assert.Contains(bases, b => Math.Abs(b - t) < 1e-12);
        }
    }

    [Fact]
    public void 財政の姿勢は関税もほかの税と同じく上げる()
    {
        var w = FourNations().Nations[0].World;
        w.Policy.TariffTarget = 0;
        UtilityAgent.Apply(w, UtilityAgent.Stance.Fiscal);
        Assert.True(w.Policy.LandTaxTarget > 0, "前提が崩れた：財政の姿勢が土地税を置かない");
        Assert.Equal(0.3 * w.Policy.LandTaxTarget / Government.LandTaxTop, w.Policy.TariffTarget, 12);   // 国庫が潤沢なら減税の倍率が両方に同じだけ掛かる
        UtilityAgent.Apply(w, UtilityAgent.Stance.Welfare);
        Assert.Equal(0.0, w.Policy.TariffTarget, 12);
    }

    private static HashSet<long> AllianceSet(Diplomacy d)
        => (HashSet<long>)typeof(Diplomacy).GetField("_alliance", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(d)!;

    [Fact]
    public void 同盟の相手の関税が低ければその差の半分だけ下げ自国が下がれば消える()
    {
        var sim = FourNations();
        var d = sim.Diplomacy;
        var ws = sim.Nations.Select(n => n.World).ToArray();
        foreach (var w in ws) { w.Tariff = 0.4; w.TradeValueSmoothed = 1; }
        var c = ws[0].Coef;
        var me = ws[0].SelfPower!;
        AllianceSet(d).Add(Diplomacy.Key(me, ws[1].SelfPower!));
        Assert.True(d.HasAlliance(me, ws[1].SelfPower!), "前提が崩れた：同盟が結べていない");
        Assert.Equal(0.0, d.TariffResponse(me, ws[0], c), 12);          // そろっている＝応え 0
        ws[1].Tariff = 0.1;                                              // 同盟の相手だけ低い
        Assert.Equal(-0.5 * (0.4 - 0.1), d.TariffResponse(me, ws[0], c), 12);
        ws[2].Tariff = 0.1; ws[1].Tariff = 0.4;                          // 同盟でない国が低くても下げない
        Assert.Equal(0.0, d.TariffResponse(me, ws[0], c), 12);
        ws[2].Tariff = 0.4; ws[1].Tariff = 0.1; ws[0].Tariff = 0.1;      // 自国が下がれば引き下げの項は消え、残るのはほかの国より低い分の上げ
        Assert.Equal(0.5 * ((0.1 + 0.4 + 0.4) / 3 - 0.1), d.TariffResponse(me, ws[0], c), 12);
        ws[2].Tariff = ws[3].Tariff = 0.1;
        Assert.Equal(0.0, d.TariffResponse(me, ws[0], c), 12);
    }

    /// <summary>基準を 0.2 に固定し、応えだけを足す（姿勢の選びの揺れを外す）。</summary>
    private sealed class FixedBase : INationAgent
    {
        public void DecideQuarter(World world) { world.Policy.TariffTarget = 0.2; UtilityAgent.DecideTariff(world); }
    }

    /// <summary>相手の国の関税を外から与える（法も目標も）。</summary>
    private sealed class HoldsTariff(Func<double> to) : INationAgent
    {
        public void DecideQuarter(World world) => world.Tariff = world.Policy.TariffTarget = to();
    }

    [Fact]
    public void 相手の関税が上がると施行の関税が上がり戻ると下がる()
    {
        double partners = 0.2;
        var sim = FourNations(c => c.Name == NationConfig.France().Name ? new FixedBase() : new HoldsTariff(() => partners));
        foreach (var n in sim.Nations) { n.World.PoliticsEnabled = n.World.PoliticalLockEnabled = false; n.World.Tariff = n.World.Policy.TariffTarget = 0.2; }   // 純支持の門を外す＝応えと法の関係だけを見る
        var w = sim.Nations[0].World;
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        Assert.Equal(0.2, w.Tariff, 6);
        partners = 0.8;
        for (int q = 0; q < 30; q++) sim.StepQuarter();
        Assert.InRange(w.Tariff, 0.35, 0.45);      // 釣り合い t＝0.2＋0.5×(0.8−t)＝0.4・5% 刻みの幅の内
        partners = 0.2;
        for (int q = 0; q < 40; q++) sim.StepQuarter();
        Assert.InRange(w.Tariff, 0.2, 0.225);      // 戻る（刻みの丸めの幅の内）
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
