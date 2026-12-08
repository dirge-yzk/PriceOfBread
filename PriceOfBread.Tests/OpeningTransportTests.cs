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
    internal static double TargetOf(World w)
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
    internal static double FixedOf(World w)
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

    /// <summary>(1725) c215te ㉜ の改めで書き換えた（旧＝os を旗 1 で呼ぶと容量が不動点＝q＝0 の後に解く旧の規則を固定していた）。
    /// 新しい規則：旗 0 は新しい口（SolveOpeningTransport）を呼んでも容量のビットが同じ・旗 1 では os の呼びで容量が動かず、新しい口で不動点に置かれる。</summary>
    [Fact]
    public void T3_旗0では解きを呼んでも容量のビットが同じ()
    {
        var sim = Warm(0);
        var bits0 = sim.Nations.Select(n => BitConverter.DoubleToInt64Bits(n.World.ShipCapacity)).ToArray();
        foreach (var n in sim.Nations) n.SolveOpeningTransport();
        for (int i = 0; i < sim.Nations.Count; i++)
            Assert.True(bits0[i] == BitConverter.DoubleToInt64Bits(sim.Nations[i].World.ShipCapacity), $"{sim.Nations[i].World.Region.Name}: 旗 0 で容量が動いた");
        int changed = 0;
        foreach (var n in sim.Nations)
        {
            double before = n.World.ShipCapacity;
            n.World.Coef.OpeningTransportSolved = 1;
            n.World.Coef.OpeningTransportAtWarmupEnd = 1;
            n.SolveOpeningStockCredit();
            Assert.True(BitConverter.DoubleToInt64Bits(before) == BitConverter.DoubleToInt64Bits(n.World.ShipCapacity), $"{n.World.Region.Name}: 旗 1 で os の呼びが容量を動かした（解くのは助走の終わりの口だけ）");
            n.SolveOpeningTransport();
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

    /// <summary>(1725) c215te ㉜ の改めで書き換えた（旧＝os の呼び）：新しい口の前後でお金（MoneyConservation・貯蓄の和・国庫のビット）は動かず、財収支（GoodsBalance）は前在庫で閉じる。</summary>
    [Fact]
    public void T5_解きの前後でお金と財は動かない()
    {
        var sim = Warm(0);
        int moved = 0, stocked = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var mc = new MoneyConservation(w);
            new GoodsBalance().Check(w);
            double sav0 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav0 += p.Savings.Value;
            double tre0 = w.Treasury.Value, cap0 = w.ShipCapacity, st0 = SailStockInv(w);
            w.Coef.OpeningTransportSolved = 1;
            w.Coef.OpeningTransportAtWarmupEnd = 1;
            n.SolveOpeningTransport();
            mc.Check(w);
            new GoodsBalance().Check(w);
            double sav1 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav1 += p.Savings.Value;
            Assert.True(BitConverter.DoubleToInt64Bits(sav0) == BitConverter.DoubleToInt64Bits(sav1), $"{w.Region.Name}: 貯蓄の和 {sav0}→{sav1}");
            Assert.True(BitConverter.DoubleToInt64Bits(tre0) == BitConverter.DoubleToInt64Bits(w.Treasury.Value), $"{w.Region.Name}: 国庫 {tre0}→{w.Treasury.Value}");
            if (w.ShipCapacity != cap0) moved++;
            if (SailStockInv(w) != st0) stocked++;
        }
        Assert.True(moved >= 50, $"対照：容量が動いた国 {moved} が少なすぎる");
        Assert.True(stocked >= 30, $"対照：帆船の在庫が動いた国 {stocked} が少なすぎる");
    }

    /// <summary>式の端：買い手（投資家の居る州）の無い国は月の歩が船を買わない＝不動点は 0。解いて 0・続く 1 か月も 0。(1725) c215te ㉜ の改めで新しい口を呼ぶ形に書き換えた（旧＝os の呼び）。</summary>
    [Fact]
    public void T6_買い手の無い国は0に解ける()
    {
        var all = WorldData.Nations();
        var sim = Warm(0, new[] { all.First(x => x.Name == "フランス") });
        var w = sim.Nations[0].World;
        Assert.True(w.Regions.Any(r => r.InvestorPopIndex >= 0), "対照：盤面の前は投資家の居る州がある");
        Assert.True(TargetOf(w) > 0, "対照：目標が正");
        Assert.True(w.ShipCapacity > 0, "対照：解く前の容量が正（助走で育った）");
        foreach (var r in w.Regions) r.InvestorPopIndex = -1;
        var stock0 = w.Regions.Select(r => BitConverter.DoubleToInt64Bits(r.Markets[Catalog.SailingShipId].Stock)).ToArray();
        w.Coef.OpeningTransportSolved = 1;
        w.Coef.OpeningTransportAtWarmupEnd = 1;
        sim.Nations[0].SolveOpeningTransport();
        Assert.Equal(0.0, w.ShipCapacity);
        Assert.Equal(stock0, w.Regions.Select(r => BitConverter.DoubleToInt64Bits(r.Markets[Catalog.SailingShipId].Stock)).ToArray());   // 買い手の無い州の在庫は触らない
        Transport.Step(w, w.Coef);
        Assert.Equal(0.0, w.ShipCapacity);
    }

    // ==== (1725) c215te 助走の終わりの解き（旗 OpeningTransportAtWarmupEnd）・事前登録 measurements/m1725_20261209_prereg_te.txt の TE1〜TE6 ====

    /// <summary>助走 quarters 四半期（既定 2＝解きは q＝1 の後）。旗は試験の中で国ごとに置く（国の係数は国ごと）。onQuarter は助走の各四半期の後に呼ぶ。</summary>
    private static MultiNationSim WarmTe(double teFlag, int quarters = 2, IReadOnlyList<NationConfig>? cfgs = null, Func<NationConfig, INationAgent>? agents = null, Action<MultiNationSim>? onQuarter = null)
    {
        var sim = new MultiNationSim(cfgs ?? WorldData.Nations(), 1789UL, agents ?? (_ => new UtilityAgent()));
        foreach (var n in sim.Nations) { n.World.Coef.OpeningTransportSolved = 1; n.World.Coef.OpeningTransportAtWarmupEnd = teFlag; }
        sim.WarmupEconomy(quarters, onQuarter is null ? null : () => onQuarter(sim));
        return sim;
    }

    private static readonly Lazy<MultiNationSim> TeOn = new(() => WarmTe(1));
    private static readonly Lazy<MultiNationSim> TeOff = new(() => WarmTe(0));

    /// <summary>試験が自分で書く保ちの買い（州ごと・帆船の数／月）：減耗 (1−d) の後の不動点から目標へ詰める〈差×r〉を 1 単位の容量と投資家の居る州の数で割る。</summary>
    internal static double KeepWantOf(World w)
    {
        var c = w.Coef;
        int inv = w.Regions.Count(r => r.InvestorPopIndex >= 0);
        if (inv == 0) return 0.0;
        return (TargetOf(w) - (1.0 - c.TransportDecay) * FixedOf(w)) * c.TransportBuildRate / c.TransportCapPerUnit / inv;
    }

    private static double SailStockInv(World w) => w.Regions.Where(r => r.InvestorPopIndex >= 0).Sum(r => r.Markets[Catalog.SailingShipId].Stock);

    [Fact]
    public void TE1_助走の終わりの容量は不動点の式と同じ()
    {
        int nations = 0, positive = 0;
        foreach (var n in TeOn.Value.Nations)
        {
            var w = n.World; nations++;
            double want = FixedOf(w);
            if (want > 0) positive++;
            Assert.True(Near(w.ShipCapacity, want, 1e-12), $"{w.Region.Name}: 助走の終わりの容量 {w.ShipCapacity} ≠ 不動点 {want}");
        }
        Assert.True(nations >= 50, $"対照：国 {nations} が少なすぎる");
        Assert.True(positive >= 50, $"対照：不動点が正の国 {positive} が少なすぎる");
    }

    [Fact]
    public void TE1x_旗0では助走の終わりの容量は不動点と違う()
    {
        int nations = 0, differ = 0;
        foreach (var n in TeOff.Value.Nations)
        {
            var w = n.World; nations++;
            if (!Near(w.ShipCapacity, FixedOf(w), 1e-3)) differ++;
        }
        Assert.True(differ * 2 > nations, $"旗 0 で助走の終わりに不動点と違う国 {differ}/{nations}（旗 0 は q＝0 の後に解いて 1 四半期動いた値）");
    }

    /// <summary>船の財の在庫は保ちの買いで解かれ、買い手の貯蓄だけを足した盤面で月の歩を 1 回回しても容量は動かない（在庫を足さない＝在庫は解きが置いた分だけ）。</summary>
    [Fact]
    public void TE2_船の財の在庫は保ちの買いで解かれ月の歩で容量が動かない()
    {
        var sim = WarmTe(1);
        int nations = 0, regions = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; var c = w.Coef; nations++;
            double keep = KeepWantOf(w);
            foreach (var r in w.Regions)
            {
                if (r.InvestorPopIndex < 0) continue;
                regions++;
                Assert.True(Discovery.GoodGate(r, c.ShipTier2GoodId) == 0, $"対照：{r.Name} で汽船の門が開いている（帆船を選ぶ前提）");
                Assert.True(Near(r.Markets[Catalog.SailingShipId].Stock, c.TargetStockBuffer * keep, 1e-9), $"{w.Region.Name}/{r.Name}: 帆船の在庫 {r.Markets[Catalog.SailingShipId].Stock} ≠ 保ちの買い {keep}");
            }
            foreach (var r in w.Regions)
            {
                var sail = r.Markets[Catalog.SailingShipId];
                if (!(sail.Price > 1e-9)) sail.Price = 1.0;
                if (r.MerchantPopIndex >= 0) r.Pops[r.MerchantPopIndex].SetSavings(1e9);
                if (r.InvestorPopIndex >= 0) r.Pops[r.InvestorPopIndex].SetSavings(1e9);
            }
            double cap0 = w.ShipCapacity;
            Transport.Step(w, c);
            Assert.True(Near(w.ShipCapacity, cap0, 1e-9), $"{w.Region.Name}: 1 か月で {cap0}→{w.ShipCapacity}（相対 {(w.ShipCapacity - cap0) / cap0}）");
        }
        Assert.True(nations >= 50, $"対照：国 {nations} が少なすぎる");
        Assert.True(regions >= 100, $"対照：投資家の居る州 {regions} が少なすぎる");
    }

    /// <summary>解きは在庫と前在庫を同じだけ動かす（市場ごとの〈在庫−前在庫〉が変わらない）・お金は動かない。</summary>
    [Fact]
    public void TE3_解きは在庫と前在庫を同じだけ動かしお金は動かない()
    {
        var sim = Warm(0);
        int moved = 0, markets = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var d0 = w.Regions.SelectMany(r => r.Markets).Select(m => m.Stock - m.PrevStock).ToArray();
            var s0 = w.Regions.SelectMany(r => r.Markets).Select(m => m.Stock).ToArray();
            double sav0 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav0 += p.Savings.Value;
            w.Coef.OpeningTransportSolved = 1;
            w.Coef.OpeningTransportAtWarmupEnd = 1;
            n.SolveOpeningTransport();
            var ms = w.Regions.SelectMany(r => r.Markets).ToArray();
            for (int k = 0; k < ms.Length; k++)
            {
                markets++;
                if (ms[k].Stock != s0[k]) moved++;
                Assert.True(Math.Abs(ms[k].Stock - ms[k].PrevStock - d0[k]) <= 1e-9 * Math.Max(1.0, Math.Abs(ms[k].Stock) + Math.Abs(ms[k].PrevStock)), $"{w.Region.Name}: 市場 {k} の在庫−前在庫 {d0[k]}→{ms[k].Stock - ms[k].PrevStock}");
            }
            double sav1 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav1 += p.Savings.Value;
            Assert.True(BitConverter.DoubleToInt64Bits(sav0) == BitConverter.DoubleToInt64Bits(sav1), $"{w.Region.Name}: 貯蓄の和 {sav0}→{sav1}");
        }
        Assert.True(moved >= 100, $"対照：在庫が動いた市場 {moved}/{markets} が少なすぎる");
    }

    /// <summary>os（q＝0 の後の在庫と貸しの解き）のビットは新しい旗で変わらない（q＝0 の四半期の後＝onQuarter の最初の呼びで比べる）。</summary>
    [Fact]
    public void TE4_os_の在庫と貸しは新しい旗の0と1で同じ()
    {
        long[] Snap(MultiNationSim s) => s.Nations.SelectMany(n => n.World.Regions.SelectMany(r => r.Markets).Select(m => BitConverter.DoubleToInt64Bits(m.Stock))
            .Append(BitConverter.DoubleToInt64Bits(n.World.Bank is { } b ? b.Loans.Value : double.NaN))).ToArray();
        long[]? a0 = null, a1 = null;
        WarmTe(0, onQuarter: s => a0 ??= Snap(s));
        WarmTe(1, onQuarter: s => a1 ??= Snap(s));
        Assert.NotNull(a0); Assert.NotNull(a1);
        Assert.True(a0!.Length >= 10000, $"対照：比べた市場 {a0.Length} が少なすぎる");
        Assert.Equal(a0, a1);
    }

    [Fact]
    public void TE5_プレイヤーの国とAIの国で同じ式()
    {
        var all = WorldData.Nations();
        var two = new[] { all.First(x => x.Name == "フランス"), all.First(x => x.Name == "日本") };
        var made = new List<INationAgent>();
        var sim = WarmTe(1, 2, two, cfg => { INationAgent a = cfg.Name == "フランス" ? new NullAgent() : new UtilityAgent(); made.Add(a); return a; });
        Assert.Equal(2, sim.Nations.Count);
        Assert.Single(made.OfType<NullAgent>());
        Assert.Single(made.OfType<UtilityAgent>());
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            double want = FixedOf(w), keep = KeepWantOf(w);
            Assert.True(want > 0 && keep > 0, $"{w.Region.Name}: 対照：不動点 {want}・保ちの買い {keep}");
            Assert.True(Near(w.ShipCapacity, want, 1e-12), $"{w.Region.Name}: 容量 {w.ShipCapacity} ≠ 不動点 {want}");
            foreach (var r in w.Regions)
                if (r.InvestorPopIndex >= 0)
                    Assert.True(Near(r.Markets[Catalog.SailingShipId].Stock, w.Coef.TargetStockBuffer * keep, 1e-9), $"{w.Region.Name}/{r.Name}: 帆船の在庫 ≠ 保ちの買い");
        }
    }

    [Fact]
    public void TE6_助走0は何もしない()
    {
        var all = WorldData.Nations();
        var sim = new MultiNationSim(new[] { all.First(x => x.Name == "フランス"), all.First(x => x.Name == "日本") }, 1789UL, _ => new UtilityAgent());
        foreach (var n in sim.Nations) { n.World.Coef.OpeningTransportSolved = 1; n.World.Coef.OpeningTransportAtWarmupEnd = 1; }
        long[] Snap() => sim.Nations.SelectMany(n => n.World.Regions.SelectMany(r => r.Markets).Select(m => BitConverter.DoubleToInt64Bits(m.Stock))
            .Append(BitConverter.DoubleToInt64Bits(n.World.ShipCapacity))).ToArray();
        var before = Snap();
        sim.WarmupEconomy(0);
        Assert.True(before.Length >= 100, $"対照：比べた値 {before.Length} が少なすぎる");
        Assert.Equal(before, Snap());

        // (1725) 反証役の低 1：上の半分は WarmupEconomy の頭の return の番人＝新しい口を通らない。下の半分は新しい口を通る盤面で、
        // OpeningTransportSolved 0 なら新しい旗の 0／1 で助走 1 四半期の後の在庫と容量のビットが同じ（新しい口は何もしない）ことを見る。
        long[] Run1(double teFlag)
        {
            var s = new MultiNationSim(new[] { all.First(x => x.Name == "フランス"), all.First(x => x.Name == "日本") }, 1789UL, _ => new UtilityAgent());
            foreach (var n in s.Nations) { n.World.Coef.OpeningTransportSolved = 0; n.World.Coef.OpeningTransportAtWarmupEnd = teFlag; }
            s.WarmupEconomy(1);
            return s.Nations.SelectMany(n => n.World.Regions.SelectMany(r => r.Markets).Select(m => BitConverter.DoubleToInt64Bits(m.Stock))
                .Append(BitConverter.DoubleToInt64Bits(n.World.ShipCapacity))).ToArray();
        }
        var off = Run1(0);
        Assert.True(off.Length >= 100, $"対照：比べた値 {off.Length} が少なすぎる");
        Assert.Equal(off, Run1(1));
    }
}
