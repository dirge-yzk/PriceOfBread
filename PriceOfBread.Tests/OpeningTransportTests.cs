using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1716) c212ts 開幕の海運の容量を、助走の最初の四半期の後に今の買いの規則の不動点の式で解く（旗 OpeningTransportSolved）の機構の試験。事前登録 measurements/m1716_20261208_prereg_ts.txt。
/// 期待値は試験が自分の式で書く（目標＝(1881) c260tt 州の潜在量の和×(1＋植民地の船の負担)・旧＝人口×係数×(1＋脅威の重み×脅威比)×(1＋混雑の重み×州の (1−律速) の平均)・不動点＝(1885) c261sr 目標〔船の買いが沈んだ分を埋めて目標との差を r で縮める〕）＝Transport の関数から作らない。
/// 盤面は試験の中で置く（全ての国の世界・助走 1 四半期・2 国・1 国）。旗は試験の中で国ごとに置く（国の係数は ToScenario が国ごとに作る）。
/// </summary>
public class OpeningTransportTests
{
    private static MultiNationSim Warm(IReadOnlyList<NationConfig>? cfgs = null, Func<NationConfig, INationAgent>? agents = null)
    {
        var sim = new MultiNationSim(cfgs ?? WorldData.Nations(), 1789UL, agents ?? (_ => new UtilityAgent()));
        sim.WarmupEconomy(3);   // (1881) c260tt 盤面の前提：目標は州の潜在量の和＝最初の四半期の清算は潜在量を書かない（0）＝助走 3 四半期で解く（本番の助走は 20 四半期）
        return sim;
    }

    private static readonly Lazy<MultiNationSim> On = new(() => SharedRunGuard.Register("OpeningTransportTests.On", Warm()));

    /// <summary>試験が自分で書く海運の目標（Transport.Target の写しではなく、係数と盤面から直に）。</summary>
    internal static double TargetOf(World w)
    {
        double t = 0;
        foreach (var r in w.Regions) if (r.LastTradePotential > 0) t += r.LastTradePotential;   // (1881) c260tt 目標＝州の潜在量の和×(1＋植民地の船の負担)
        return t * (1.0 + w.ColonialShipBurden);
    }

    /// <summary>試験が自分で書く不動点：(1885) c261sr 減耗 (1−d) で沈んだ分を埋め〈目標−月の初めの容量〉×r を買い切る規則で容量が動かない値＝目標。買い手（投資家の居る州）が無ければ 0。</summary>
    internal static double FixedOf(World w)
    {
        if (!w.Regions.Any(HasBuyer)) return 0.0;
        return TargetOf(w);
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

    /// <summary>T1 の残差：解いた後、買い切れる盤面で月の歩を 1 か月回しても容量は動かない（減耗と買いがちょうど釣り合う）。</summary>
    [Fact]
    public void T2_解いた容量は月の歩で動かない()
    {
        var sim = Warm();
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

    /// <summary>解く前の盤面を手で作る：容量を半分へ・帆船の在庫を半分へ（前在庫も同じだけ＝財収支は閉じたまま）。</summary>
    internal static void Unsolve(World w)
    {
        w.ShipCapacity *= 0.5;
        foreach (var r in w.Regions) { var m = r.Markets[Catalog.SailingShipId]; double d = 0.5 * m.Stock; m.Stock -= d; m.PrevStock -= d; }
    }

    /// <summary>os（在庫と貸しの解き）は海運の容量に触らない＝容量は助走の終わりの口だけが置く。(1911) 助走の後の容量は既に不動点にあるので、os の前に Unsolve で容量を半分へ置く（os が容量を解く旧の形なら半分でなく不動点へ戻って赤）。</summary>
    [Fact]
    public void T3_osの呼びは容量を動かさない()
    {
        var sim = Warm();
        int seen = 0;
        foreach (var n in sim.Nations)
        {
            Unsolve(n.World);
            double before = n.World.ShipCapacity;
            n.SolveOpeningStockCredit();
            Assert.True(BitConverter.DoubleToInt64Bits(before) == BitConverter.DoubleToInt64Bits(n.World.ShipCapacity), $"{n.World.Region.Name}: os の呼びで容量が動いた");
            if (before > 0) seen++;
        }
        Assert.True(seen >= 50, $"対照：容量が正の国 {seen} が少なすぎる");
    }

    [Fact]
    public void T4_プレイヤーの国とAIの国で同じ式()
    {
        var all = WorldData.Nations();
        var two = new[] { all.First(x => x.Name == "フランス"), all.First(x => x.Name == "日本") };
        var made = new List<INationAgent>();
        var sim = Warm(two, cfg => { INationAgent a = cfg.Name == "フランス" ? new NullAgent() : new UtilityAgent(); made.Add(a); return a; });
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
        var sim = Warm();
        int moved = 0, stocked = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; Unsolve(w);
            var mc = new MoneyConservation(w);
            new GoodsBalance().Check(w);
            double sav0 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav0 += p.Savings.Value;
            double tre0 = w.Treasury.Value, cap0 = w.ShipCapacity, st0 = SailStockInv(w);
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

    /// <summary>船の買い手（線 2・試験の側の定義）：人の居る商人、居なければ人の居る投資家。どちらも居ない州は割り当ての数に入らない。</summary>
    private static bool HasBuyer(Region r) => new[] { r.MerchantPopIndex, r.InvestorPopIndex }.Any(i => i >= 0 && r.Pops[i].Size > 1e-12);

    /// <summary>式の端：買い手（人の居る商人か投資家の居る州）の無い国は月の歩が船を買わない＝不動点は 0。解いて 0・続く 1 か月も 0。(1725) c215te ㉜ の改めで新しい口を呼ぶ形に書き換えた（旧＝os の呼び）。</summary>
    [Fact]
    public void T6_買い手の無い国は0に解ける()
    {
        var all = WorldData.Nations();
        var sim = Warm(new[] { all.First(x => x.Name == "フランス") });
        var w = sim.Nations[0].World;
        Assert.True(w.Regions.Any(HasBuyer), "対照：盤面の前は買い手の居る州がある");
        Assert.True(TargetOf(w) > 0, "対照：目標が正");
        Assert.True(w.ShipCapacity > 0, "対照：解く前の容量が正（助走で育った）");
        foreach (var r in w.Regions) { r.Pops[r.MerchantPopIndex].Size = 0; r.Pops[r.InvestorPopIndex].Size = 0; }
        var stock0 = w.Regions.Select(r => BitConverter.DoubleToInt64Bits(r.Markets[Catalog.SailingShipId].Stock)).ToArray();
        sim.Nations[0].SolveOpeningTransport();
        Assert.Equal(0.0, w.ShipCapacity);
        Assert.Equal(stock0, w.Regions.Select(r => BitConverter.DoubleToInt64Bits(r.Markets[Catalog.SailingShipId].Stock)).ToArray());   // 買い手の無い州の在庫は触らない
        Transport.Step(w, w.Coef);
        Assert.Equal(0.0, w.ShipCapacity);
    }

    // ==== (1725) c215te 助走の終わりの解き（旗 OpeningTransportAtWarmupEnd）・事前登録 measurements/m1725_20261209_prereg_te.txt の TE1〜TE6 ====

    /// <summary>助走 quarters 四半期（既定 2＝解きは q＝1 の後）。旗は試験の中で国ごとに置く（国の係数は国ごと）。onQuarter は助走の各四半期の後に呼ぶ。</summary>
    private static MultiNationSim WarmTe(int quarters = 2, IReadOnlyList<NationConfig>? cfgs = null, Func<NationConfig, INationAgent>? agents = null, Action<MultiNationSim>? onQuarter = null)
    {
        var sim = new MultiNationSim(cfgs ?? WorldData.Nations(), 1789UL, agents ?? (_ => new UtilityAgent()));
        sim.WarmupEconomy(quarters, onQuarter is null ? null : () => onQuarter(sim));
        return sim;
    }

    private static readonly Lazy<MultiNationSim> TeOn = new(() => SharedRunGuard.Register("OpeningTransportTests.TeOn", WarmTe()));

    /// <summary>試験が自分で書く保ちの買い（州ごと・帆船の数／月）：(1885) c261sr 不動点で沈む分〈不動点−(1−d)×不動点〉と目標へ詰める〈(目標−不動点)×r〉の和を 1 単位の容量と投資家の居る州の数で割る。</summary>
    internal static double KeepWantOf(World w)
    {
        var c = w.Coef;
        int inv = w.Regions.Count(HasBuyer);
        if (inv == 0) return 0.0;
        double fp = FixedOf(w);
        return (fp - (1.0 - c.TransportDecay) * fp + (TargetOf(w) - fp) * c.TransportBuildRate) / c.TransportCapPerUnit / inv;
    }

    private static double SailStockInv(World w) => w.Regions.Where(HasBuyer).Sum(r => r.Markets[Catalog.SailingShipId].Stock);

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
        // (2102) c314lb 事前登録 8.：対照〈不動点が正の国が 45 以上〉（軌道の件数の写し）を、〈不動点が正の国の全てで容量が不動点と相対 1e-12〉（上の Assert）かつ
        //   〈不動点が 0 の国の全てで助走の終わりの国の間の成約した量も 0〉へ。正の国の数は出力に書く。
        Assert.True(positive >= 1, $"対照：不動点が正の国 {positive} が無い＝式の一致が空");
        foreach (var n in TeOn.Value.Nations)
        {
            var w = n.World;
            if (FixedOf(w) > 0) continue;
            double traded = 0;
            foreach (var r in w.Regions) foreach (var g in r.Goods) { var m = r.Markets[g.Id]; traded += Math.Max(0, m.LastImport) + Math.Max(0, m.LastExport); }
            Assert.True(traded == 0, $"{w.Region.Name}: 不動点が 0 の国で助走の終わりの成約した量 {traded} が 0 でない");
        }
    }

    /// <summary>船の財の在庫は保ちの買いで解かれ、買い手の貯蓄だけを足した盤面で月の歩を 1 回回しても容量は動かない（在庫を足さない＝在庫は解きが置いた分だけ）。</summary>
    [Fact]
    public void TE2_船の財の在庫は保ちの買いで解かれ月の歩で容量が動かない()
    {
        var sim = WarmTe();
        int nations = 0, regions = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; var c = w.Coef; nations++;
            double keep = KeepWantOf(w);
            foreach (var r in w.Regions)
            {
                if (!HasBuyer(r)) continue;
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
        Assert.True(regions >= 100, $"対照：買い手の居る州 {regions} が少なすぎる");
    }

    /// <summary>解きは在庫と前在庫を同じだけ動かす（市場ごとの〈在庫−前在庫〉が変わらない）・お金は動かない。</summary>
    [Fact]
    public void TE3_解きは在庫と前在庫を同じだけ動かしお金は動かない()
    {
        var sim = Warm();
        int moved = 0, markets = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; Unsolve(w);
            var d0 = w.Regions.SelectMany(r => r.Markets).Select(m => m.Stock - m.PrevStock).ToArray();
            var s0 = w.Regions.SelectMany(r => r.Markets).Select(m => m.Stock).ToArray();
            double sav0 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav0 += p.Savings.Value;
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

    [Fact]
    public void TE5_プレイヤーの国とAIの国で同じ式()
    {
        var all = WorldData.Nations();
        var two = new[] { all.First(x => x.Name == "フランス"), all.First(x => x.Name == "日本") };
        var made = new List<INationAgent>();
        var sim = WarmTe(2, two, cfg => { INationAgent a = cfg.Name == "フランス" ? new NullAgent() : new UtilityAgent(); made.Add(a); return a; });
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
                if (HasBuyer(r))
                    Assert.True(Near(r.Markets[Catalog.SailingShipId].Stock, w.Coef.TargetStockBuffer * keep, 1e-9), $"{w.Region.Name}/{r.Name}: 帆船の在庫 ≠ 保ちの買い");
        }
    }

    [Fact]
    public void TE6_助走0は何もしない()
    {
        var all = WorldData.Nations();
        var sim = new MultiNationSim(new[] { all.First(x => x.Name == "フランス"), all.First(x => x.Name == "日本") }, 1789UL, _ => new UtilityAgent());
        long[] Snap() => sim.Nations.SelectMany(n => n.World.Regions.SelectMany(r => r.Markets).Select(m => BitConverter.DoubleToInt64Bits(m.Stock))
            .Append(BitConverter.DoubleToInt64Bits(n.World.ShipCapacity))).ToArray();
        var before = Snap();
        sim.WarmupEconomy(0);
        Assert.True(before.Length >= 100, $"対照：比べた値 {before.Length} が少なすぎる");
        Assert.Equal(before, Snap());

    }
}
