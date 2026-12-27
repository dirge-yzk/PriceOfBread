using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/tariff・fx/taxchoice の③：AI の関税の目標＝前の目標＋相手の関税への応え（0.5×（相手の平均−自国の目標））＋税の選びが動かす 0.05 の刻み。
/// 期待の値は手の数か設計の式から作る。</summary>
public class TariffTargetFromBoardTests
{
    private static MultiNationSim FourNations(Func<NationConfig, INationAgent>? agents = null)
        => new([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789, agents);

    [Fact]
    public void 応えは相手の平均との差の半分で上下どちらへも寄り同盟を見ない()
    {
        var sim = FourNations();
        var d = sim.Diplomacy;
        var ws = sim.Nations.Select(n => n.World).ToArray();
        double[] trade = [5, 3, 1, 0];
        for (int i = 0; i < 4; i++) { ws[i].Tariff = ws[i].Policy.TariffTarget = 0.2; ws[i].TradeValueSmoothed = trade[i]; }
        var me = ws[0].SelfPower!; var c = ws[0].Coef;
        Assert.Equal(0.0, d.TariffResponse(me, ws[0], c), 12);                                       // そろっている＝応え 0
        ws[1].Tariff = 0.8; ws[2].Tariff = 0.4; ws[3].Tariff = 1.0;                                  // 取扱高 0 の国の関税は入らない
        Assert.Equal(0.5 * ((3 * 0.8 + 1 * 0.4) / 4 - 0.2), d.TariffResponse(me, ws[0], c), 12);     // 上へ 0.25
        ws[1].Tariff = ws[2].Tariff = 0.0;
        Assert.Equal(-0.1, d.TariffResponse(me, ws[0], c), 12);                                      // 相手が低ければ、同盟が無くても下へ同じだけ寄る
        ws[0].Tariff = 0.7;
        Assert.Equal(-0.1, d.TariffResponse(me, ws[0], c), 12);                                      // 読むのは自国の目標（付く途中の施行の率ではない）
        foreach (var w in ws) w.TradeValueSmoothed = 0;
        Assert.Equal(0.0, d.TariffResponse(me, ws[0], c), 12);                                       // 相手の貿易が無い＝応え 0
    }

    /// <summary>応えだけを足す（税の選びを外す）。</summary>
    private sealed class OnlyResponds : INationAgent
    {
        public void DecideQuarter(World world) { if (world.SelfPower is { } sp && world.Diplomacy is { } dip) world.Policy.TariffTarget += dip.TariffResponse(sp, world, world.Coef); }
    }

    /// <summary>相手の国の関税を外から与える（法も目標も）。</summary>
    private sealed class HoldsTariff(Func<double> to) : INationAgent
    {
        public void DecideQuarter(World world) => world.Tariff = world.Policy.TariffTarget = to();
    }

    /// <summary>設計の試験③-10：重みの等しい 5 国で、1 国だけ関税を 0.1→0.5 へ上げて 40 四半期で戻す。施行は 0.05 の刻みへ丸めるので、互いに支え合って 2 刻みまで残る（(0.1＋3×0.2)÷4＝0.175→0.2）。突然変異：応えを上げる側だけ（Math.Max(0, 差)）にすると、上がった所に残って赤。</summary>
    [Fact]
    public void 一国だけ関税を上げて戻すと5つの国の関税が元へ戻る()
    {
        double mover = 0.1;
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America(), NationConfig.Prussia()], seed: 1789,
            _ => new NullAgent());
        INationAgent[] agents = [new HoldsTariff(() => mover), new OnlyResponds(), new OnlyResponds(), new OnlyResponds(), new OnlyResponds()];
        void Step()
        {
            foreach (var n in sim.Nations) n.World.TradeValueSmoothed = 1;   // 重みを等しく置く（取扱高の違いは上の試験が見る）
            sim.Diplomacy.BeginTariffView();   // 経済は回さない＝決めと法の施行だけ
            for (int i = 0; i < sim.Nations.Count; i++) { agents[i].DecideQuarter(sim.Nations[i].World); Government.Step(sim.Nations[i].World, sim.Nations[i].World.Coef); }
            sim.Diplomacy.EndTariffView();
        }
        foreach (var n in sim.Nations) { n.World.PoliticsEnabled = n.World.PoliticalLockEnabled = false; n.World.Tariff = n.World.Policy.TariffTarget = 0.1; }   // 純支持の門を外す＝応えと法の関係だけを見る
        for (int q = 0; q < 20; q++) Step();
        foreach (var n in sim.Nations) Assert.Equal(0.1, n.World.Policy.TariffTarget, 6);
        mover = 0.5;
        for (int q = 0; q < 200; q++) Step();
        Assert.All(sim.Nations.Skip(1), n => Assert.True(n.World.Tariff > 0.3, $"応えが上がっていない（{n.World.Tariff:F3}）"));
        mover = 0.1;
        for (int q = 0; q < 400; q++) Step();
        Assert.All(sim.Nations, n => { Assert.InRange(n.World.Policy.TariffTarget, 0.099, 0.201); Assert.InRange(n.World.Tariff, 0.099, 0.201); });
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
            var sim = FourNations(c => c.Name == NationConfig.France().Name ? new MovesOwnTariff(to) : c.Name == NationConfig.Japan().Name ? new OnlyResponds() : new NullAgent());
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
