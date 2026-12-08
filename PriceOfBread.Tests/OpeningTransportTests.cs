using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1716) c212ts 開幕の海運の容量を、助走の最初の四半期の後に今の買いの規則の不動点の式で解く（旗 OpeningTransportSolved）の機構の試験。事前登録 measurements/m1716_20261208_prereg_ts.txt。
/// 期待値は試験が自分の式で書く（目標＝人口×係数×(1＋脅威の重み×脅威比)×(1＋混雑の重み×州の (1−律速) の平均)・不動点＝r×目標÷(1−(1−r)(1−d))）＝Transport の関数から作らない。
/// 盤面は試験の中で置く（全ての国の世界・助走 1 四半期・2 国・1 国）。旗は試験の中で国ごとに置く（国の係数は ToScenario が国ごとに作る）。
/// </summary>
public class OpeningTransportTests
{
    private static MultiNationSim Warm(double flag, IReadOnlyList<NationConfig>? cfgs = null, Func<NationConfig, INationAgent>? agents = null)
    {
        var sim = new MultiNationSim(cfgs ?? WorldData.Nations(), 1789UL, agents ?? (_ => new UtilityAgent()));
        foreach (var n in sim.Nations) n.World.Coef.OpeningTransportSolved = flag;
        sim.WarmupEconomy(1);
        return sim;
    }

    private static readonly Lazy<MultiNationSim> On = new(() => Warm(1));
    private static readonly Lazy<MultiNationSim> Off = new(() => Warm(0));

    /// <summary>試験が自分で書く海運の目標（Transport.Target の写しではなく、係数と盤面から直に）。</summary>
    private static double TargetOf(World w)
    {
        var c = w.Coef;
        double t = w.TotalPopulation * c.TransportTargetPerPop;
        if (c.ThreatRailTargetWeight > 0 && w.SecurityThreatOwnMass > 1e-9)
        {
            double ratio = w.SecurityThreat / w.SecurityThreatOwnMass;
            if (ratio > 0 && double.IsFinite(ratio)) t *= 1.0 + c.ThreatRailTargetWeight * ratio;
        }
        if (c.TransportCongestionWeight > 0 && w.Regions.Count > 0)
            t *= 1.0 + c.TransportCongestionWeight * w.Regions.Average(r => 1.0 - r.LastTradeThrottle);
        return t;
    }

    /// <summary>試験が自分で書く不動点：減耗 (1−d) の後に〈目標−容量〉×r を買い切る規則で容量が動かない値。買い手（投資家の居る州）が無ければ 0。</summary>
    private static double FixedOf(World w)
    {
        var c = w.Coef;
        if (!w.Regions.Any(r => r.InvestorPopIndex >= 0)) return 0.0;
        double r0 = c.TransportBuildRate, d = c.TransportDecay;
        return r0 * TargetOf(w) / (1.0 - (1.0 - r0) * (1.0 - d));
    }

    /// <summary>買い切れる盤面：全ての州で帆船の在庫 1e6（値段は正）・汽船は在庫も産出も 0（帆船だけを選ぶ）・商人と投資家の貯蓄 1e9。目標を決める量（人口・脅威・律速）は触らない。</summary>
    private static void Ample(World w)
    {
        foreach (var r in w.Regions)
        {
            var sail = r.Markets[Catalog.SailingShipId]; var steam = r.Markets[Catalog.SteamshipId];
            sail.Stock = 1_000_000; if (!(sail.Price > 1e-9)) sail.Price = 1.0;
            steam.Stock = 0; steam.LastProduced = 0; steam.LastImport = 0;
            if (r.MerchantPopIndex >= 0) r.Pops[r.MerchantPopIndex].SetSavings(1e9);
            if (r.InvestorPopIndex >= 0) r.Pops[r.InvestorPopIndex].SetSavings(1e9);
        }
    }

    private static bool Near(double a, double b, double tol) => Math.Abs(a - b) <= tol * Math.Max(1e-300, Math.Abs(b));

    [Fact]
    public void T1_解いた容量は不動点の式と同じ()
    {
        int nations = 0, positive = 0;
        foreach (var n in On.Value.Nations)
        {
            var w = n.World; nations++;
            double want = FixedOf(w);
            if (want > 0) positive++;
            Assert.True(Near(w.ShipCapacity, want, 1e-12), $"{w.Region.Name}: 容量 {w.ShipCapacity} ≠ 不動点 {want}（目標 {TargetOf(w)}）");
        }
        Assert.True(nations >= 50, $"対照：国 {nations} が少なすぎる");
        Assert.True(positive >= 50, $"対照：解いた値が正の国 {positive} が少なすぎる");
    }

    [Fact]
    public void T1x_旗0の盤面では容量は不動点と違う()
    {
        int nations = 0, differ = 0;
        foreach (var n in Off.Value.Nations)
        {
            var w = n.World; nations++;
            if (!Near(w.ShipCapacity, FixedOf(w), 1e-3)) differ++;
        }
        Assert.True(differ * 2 > nations, $"旗 0 で不動点と違う国 {differ}/{nations}（旗 0 は 0 から育つ今の道）");
    }

    /// <summary>T1 の残差：解いた後、買い切れる盤面で月の歩を 1 か月回しても容量は動かない（減耗と買いがちょうど釣り合う）。</summary>
    [Fact]
    public void T2_解いた容量は月の歩で動かない()
    {
        var sim = Warm(1);
        int nations = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; nations++;
            Ample(w);
            double cap0 = w.ShipCapacity;
            Transport.Step(w, w.Coef);
            Assert.True(Near(w.ShipCapacity, cap0, 1e-9), $"{w.Region.Name}: 1 か月で {cap0}→{w.ShipCapacity}（相対 {(w.ShipCapacity - cap0) / cap0}）");
        }
        Assert.True(nations >= 50, $"対照：国 {nations} が少なすぎる");
    }

    [Fact]
    public void T2x_旗0の盤面では月の歩で容量が大きく動く()
    {
        var sim = Warm(0);
        int nations = 0, moved = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; nations++;
            Ample(w);
            double cap0 = w.ShipCapacity;
            Transport.Step(w, w.Coef);
            if (!Near(w.ShipCapacity, cap0, 0.1)) moved++;
        }
        Assert.True(moved * 2 > nations, $"旗 0 で 1 か月に 10% より動いた国 {moved}/{nations}");
    }

    [Fact]
    public void T3_旗0では解きを呼んでも容量のビットが同じ()
    {
        var sim = Warm(0);
        var bits0 = sim.Nations.Select(n => BitConverter.DoubleToInt64Bits(n.World.ShipCapacity)).ToArray();
        foreach (var n in sim.Nations) n.SolveOpeningStockCredit();
        for (int i = 0; i < sim.Nations.Count; i++)
            Assert.True(bits0[i] == BitConverter.DoubleToInt64Bits(sim.Nations[i].World.ShipCapacity), $"{sim.Nations[i].World.Region.Name}: 旗 0 で容量が動いた");
        int changed = 0;
        foreach (var n in sim.Nations)
        {
            double before = n.World.ShipCapacity;
            n.World.Coef.OpeningTransportSolved = 1;
            n.SolveOpeningStockCredit();
            if (n.World.ShipCapacity != before) changed++;
            Assert.True(Near(n.World.ShipCapacity, FixedOf(n.World), 1e-12), $"{n.World.Region.Name}: 旗 1 の呼びで不動点に置かれない");
        }
        Assert.True(changed >= 50, $"対照：旗 1 の呼びで容量が変わった国 {changed} が少なすぎる");
    }

    [Fact]
    public void T4_プレイヤーの国とAIの国で同じ式()
    {
        var all = WorldData.Nations();
        var two = new[] { all.First(x => x.Name == "フランス"), all.First(x => x.Name == "日本") };
        var made = new List<INationAgent>();
        var sim = Warm(1, two, cfg => { INationAgent a = cfg.Name == "フランス" ? new NullAgent() : new UtilityAgent(); made.Add(a); return a; });
        Assert.Equal(2, sim.Nations.Count);
        Assert.Single(made.OfType<NullAgent>());      // プレイヤー（NullAgent）の国が 1 つ
        Assert.Single(made.OfType<UtilityAgent>());   // AI の国が 1 つ
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            double want = FixedOf(w);
            Assert.True(want > 0, $"{w.Region.Name}: 対照：不動点が 0");
            Assert.True(Near(w.ShipCapacity, want, 1e-12), $"{w.Region.Name}: 容量 {w.ShipCapacity} ≠ 不動点 {want}");
            Ample(w);
            Transport.Step(w, w.Coef);
            Assert.True(Near(w.ShipCapacity, want, 1e-9), $"{w.Region.Name}: 1 か月で {want}→{w.ShipCapacity}");
        }
    }

    [Fact]
    public void T5_解きの前後でお金と財は動かない()
    {
        var sim = Warm(0);
        int moved = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var mc = new MoneyConservation(w);
            new GoodsBalance().Check(w);
            double sav0 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav0 += p.Savings.Value;
            double tre0 = w.Treasury.Value, cap0 = w.ShipCapacity;
            w.Coef.OpeningStockCreditSolved = 0;   // 在庫と貸しの解きを外す＝海運の解きだけを見る
            w.Coef.OpeningTransportSolved = 1;
            n.SolveOpeningStockCredit();
            mc.Check(w);
            new GoodsBalance().Check(w);
            double sav1 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav1 += p.Savings.Value;
            Assert.True(BitConverter.DoubleToInt64Bits(sav0) == BitConverter.DoubleToInt64Bits(sav1), $"{w.Region.Name}: 貯蓄の和 {sav0}→{sav1}");
            Assert.True(BitConverter.DoubleToInt64Bits(tre0) == BitConverter.DoubleToInt64Bits(w.Treasury.Value), $"{w.Region.Name}: 国庫 {tre0}→{w.Treasury.Value}");
            if (w.ShipCapacity != cap0) moved++;
        }
        Assert.True(moved >= 50, $"対照：容量が動いた国 {moved} が少なすぎる");
    }

    /// <summary>式の端：買い手（投資家の居る州）の無い国は月の歩が船を買わない＝不動点は 0。解いて 0・続く 1 か月も 0。</summary>
    [Fact]
    public void T6_買い手の無い国は0に解ける()
    {
        var all = WorldData.Nations();
        var sim = Warm(0, new[] { all.First(x => x.Name == "フランス") });
        var w = sim.Nations[0].World;
        Assert.True(w.Regions.Any(r => r.InvestorPopIndex >= 0), "対照：盤面の前は投資家の居る州がある");
        Assert.True(TargetOf(w) > 0, "対照：目標が正");
        foreach (var r in w.Regions) r.InvestorPopIndex = -1;
        w.Coef.OpeningStockCreditSolved = 0;
        w.Coef.OpeningTransportSolved = 1;
        sim.Nations[0].SolveOpeningStockCredit();
        Assert.Equal(0.0, w.ShipCapacity);
        Transport.Step(w, w.Coef);
        Assert.Equal(0.0, w.ShipCapacity);
    }
}
