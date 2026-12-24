using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2194) c337cn 運河は残りの費用だけ払う（事前登録 measurements/m2194_20261222_prereg_cn.txt の門 T1〜T7・突然変異の表 measurements/m2194_20261222_mutants.txt）。
/// 盤：外交を止めた国を並べ、全ての層の貯蓄を 0 にし、国ごとに投資家の層 1 つへ貯蓄 S を置く。為替・労働の作り手の作った量・建設費・進みも手で置く。
/// 払い＝その層の貯蓄の減り・受け取り＝同じ国のほかの層の貯蓄の増え（自国の通貨）。期待は手の式（割合 0.03×S×為替）で、エンジンの関数を呼ばない。</summary>
public class CanalRemainingCostTests
{
    const double Frac = 0.03;
    static readonly string[] Names = ["イギリス", "フランス", "プロイセン", "ロシア", "オーストリア", "アメリカ"];

    private sealed class Board
    {
        public readonly MultiNationSim Sim;
        public readonly Chokepoint Canal;
        readonly Pop[] _payer;
        public Board(params string[] names)
        {
            Sim = new MultiNationSim(names.Select(OpeningFixture.Named).ToArray(), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
            foreach (var n in Sim.Nations) n.TelemetryEnabled = false;
            Sim.Diplomacy.Log.Enabled = false;
            Sim.Coef.CanalInvestFrac = new(Frac);
            Canal = Sim.Diplomacy.Chokepoints.Find(k => k.Id == "suez")!;
            foreach (var k in Sim.Diplomacy.Chokepoints) if (k.IsCanal && !ReferenceEquals(k, Canal)) k.IsOpen = true;   // 見る運河は 1 つだけ
            _payer = Sim.Nations.Select(n => { var r = n.World.Regions.First(x => x.InvestorPopIndex >= 0); return r.Pops[r.InvestorPopIndex]; }).ToArray();
            for (int i = 0; i < _payer.Length; i++) { Found(i, true); Sellers(i, 1.0); }
        }
        public World W(int i) => Sim.Nations[i].World;
        public void Found(int i, bool known) => W(i).Discovered[CanalGate.RequiresRowOf("suez")] = known;
        public void Sellers(int i, double made) { foreach (var r in W(i).Regions) foreach (var pr in r.Producers) if (pr.GoodId == Catalog.LaborId) { pr.Output = made; pr.LastInputFill = 1; } }
        public void Put(double cost, double progress, double[] savings, double[] fx)
        {
            Canal.BuildCost = cost; Canal.BuildProgress = progress; Canal.IsOpen = false;
            for (int i = 0; i < _payer.Length; i++)
            {
                W(i).ExchangeRate = fx[i];
                foreach (var r in W(i).Regions) foreach (var p in r.Pops) p.SetSavings(0);
                _payer[i].SetSavings(savings[i]);
            }
        }
        public double Saving(int i) => _payer[i].Savings.Value;
        double Others(int i) { double s = 0; foreach (var r in W(i).Regions) foreach (var p in r.Pops) if (!ReferenceEquals(p, _payer[i])) s += p.Savings.Value; return s; }
        /// <summary>運河の段を 1 回回し、国ごとの払い（自国の通貨）を返す。受け取りと払いが合うことも確かめる（お金は湧かず消えない）。</summary>
        public double[] Step()
        {
            var s0 = _payer.Select((_, i) => Saving(i)).ToArray(); var o0 = _payer.Select((_, i) => Others(i)).ToArray();
            typeof(MultiNationSim).GetMethod("ResolveChokeOwners", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(Sim, null);   // 四半期の末の歩と同じ順：扼者の解決（清算の前）→建設
            typeof(MultiNationSim).GetMethod("StepCanals", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(Sim, null);
            var paid = new double[_payer.Length];
            for (int i = 0; i < paid.Length; i++)
            {
                paid[i] = s0[i] - Saving(i);
                Near(paid[i], Others(i) - o0[i], 1e-9, $"国 {i} の受け取り", s0[i]);
            }
            return paid;
        }
    }

    static void Near(double want, double got, double rel, string what, double scale = 0)
        => Assert.True(Math.Abs(got - want) <= rel * Math.Max(Math.Abs(want), scale * 1e-3), $"{what}：{got:G17} ≠ 手の {want:G17}");

    static double Gold(double[] paid, double[] fx) => paid.Zip(fx, (p, f) => p * f).Sum();

    /// <summary>T1：出せる額の和が残り以上になった四半期に必ず開き、払いの金建ての和は残りちょうど。400 通り（国の数ごと・乱数の種は固定）。
    /// 旧の規則は残りを超えて払う。⚠突然変異「残りで割り戻さない」「進みの足し算で開通を判定する」（丸めで建設費に届かず閉じたまま）で赤。</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(6)]
    public void T1_出せる額が残りに届いた四半期に必ず開き残りだけを払う(int nations)
    {
        var b = new Board(Names[..nations]);
        var rnd = new Random(2194 + nations);
        for (int k = 0; k < 400; k++)
        {
            var sav = new double[nations]; var fx = new double[nations]; double able = 0;
            for (int i = 0; i < nations; i++) { sav[i] = 1e4 * Math.Pow(10, 3 * rnd.NextDouble()); fx[i] = 0.25 + 1.75 * rnd.NextDouble(); able += Frac * sav[i] * fx[i]; }
            double cost = able * (0.05 + 0.9 * rnd.NextDouble()), progress = k % 2 == 0 ? 0 : cost * 0.9 * rnd.NextDouble();
            b.Put(cost, progress, sav, fx);
            var paid = b.Step();
            Assert.True(b.Canal.IsOpen, $"{k} 回目：出せる額 {able:G17} が残り {cost - progress:G17} 以上なのに開かない（進み {b.Canal.BuildProgress:G17}）");
            Assert.Equal(cost, b.Canal.BuildProgress);
            Near(cost - progress, Gold(paid, fx), 1e-9, $"{k} 回目の払いの金建ての和");
        }
    }

    /// <summary>T1 の端と T2：出せる額が残りちょうど（0.03×100＝3）なら開く。残りより小さければ開かず、各国は出せる額を全部払い、進みはその金建ての和だけ増える。
    /// そのまま四半期を重ねて開いた時、動いたお金の金建ての和の全部が建設費。⚠突然変異「為替を外す」で赤。</summary>
    [Fact]
    public void T2_出せる額が残りより小さい間は全部払い開いた時の和が建設費()
    {
        var one = new Board("イギリス");
        one.Put(3.0, 0, [100.0], [1.0]); one.Step();
        Assert.True(one.Canal.IsOpen, "出せる額が残りちょうどで開かない");
        one.Put(3.0001, 0, [100.0], [1.0]); one.Step();
        Assert.False(one.Canal.IsOpen);
        Near(3.0, one.Canal.BuildProgress, 1e-12, "残りにわずかに足りない四半期の進み");

        var b = new Board("イギリス", "フランス");
        double[] sav = [1e6, 2e6], fx = [1.25, 0.5];
        b.Put(400000, 0, sav, fx);
        double sum = 0; int q = 0;
        while (!b.Canal.IsOpen)
        {
            Assert.True(++q <= 20, "開かないまま 20 四半期");
            double s0 = b.Saving(0), s1 = b.Saving(1), before = b.Canal.BuildProgress;
            double a0 = Frac * s0, a1 = Frac * s1, able = a0 * 1.25 + a1 * 0.5;
            var paid = b.Step();
            sum += Gold(paid, fx);
            Assert.Equal(able >= 400000 - before, b.Canal.IsOpen);
            if (b.Canal.IsOpen) break;
            Near(a0, paid[0], 1e-9, "英の払い"); Near(a1, paid[1], 1e-9, "仏の払い");
            Near(able, b.Canal.BuildProgress - before, 1e-9, "進みの増え");
        }
        Assert.Equal(7, q);   // 1 四半期めの出せる額＝37,500＋30,000＝67,500・毎四半期 0.97 倍＝6 四半期の和 375,813・7 四半期で 432,039
        Near(400000, sum, 1e-9, "開くまでに動いたお金の金建ての和");
    }

    /// <summary>T3：労働の売り手が居ない国（作った量 0）は 1 ビットも動かず、分担にも入らない＝ほかの国だけで開く。その国を足さないと届かない盤では開かない。
    /// ⚠突然変異「売り手の居ない国を分母に入れる」で赤（ほかの国の払いが残りに届かないのに開く）。</summary>
    [Fact]
    public void T3_労働の売り手が居ない国は分担に入らない()
    {
        var b = new Board("イギリス", "フランス", "プロイセン");
        double[] sav = [1e6, 9e6, 2e6], fx = [1.0, 1.0, 0.5];
        b.Sellers(1, 0);
        b.Put(50000, 0, sav, fx);   // 英 30,000＋普 30,000（金建て）＝60,000 ≧ 50,000
        var paid = b.Step();
        Assert.True(b.Canal.IsOpen);
        Assert.Equal(9e6, b.Saving(1));
        Near(25000, paid[0], 1e-9, "英の払い"); Near(50000, paid[2], 1e-9, "普の払い（自国の通貨）");
        b.Put(100000, 0, sav, fx);  // 仏の 270,000 を足せば届くが、仏は払えない
        paid = b.Step();
        Assert.False(b.Canal.IsOpen, "売り手の居ない国の額で開いた");
        Assert.Equal(9e6, b.Saving(1));
        Near(60000, b.Canal.BuildProgress, 1e-12, "進み");
        Near(30000, paid[0], 1e-9, "英の払い"); Near(60000, paid[2], 1e-9, "普の払い（自国の通貨）");
    }

    /// <summary>T4：負担の比は金建ての貯蓄の比。為替 1 で 100 万と為替 0.25 で 300 万＝金建て 100 万と 75 万＝4：3。残り 17,500 は 10,000 と 7,500（自国の通貨で 30,000）。</summary>
    [Fact]
    public void T4_負担の比は金建ての貯蓄の比()
    {
        var b = new Board("イギリス", "フランス");
        b.Put(17500, 0, [1e6, 3e6], [1.0, 0.25]);
        var paid = b.Step();
        Assert.True(b.Canal.IsOpen);
        Near(10000, paid[0], 1e-9, "為替 1 の国の払い"); Near(30000, paid[1], 1e-9, "為替 0.25 の国の払い");
    }

    /// <summary>T5：国の並びを逆にしても、国ごとの払いは同じ（届く盤と届かない盤）。⚠突然変異「並びの順に残りが尽きるまで払う」で赤。</summary>
    [Fact]
    public void T5_国の並びを逆にしても払いが同じ()
    {
        double[] sav = [1e6, 3e6, 7e5], fx = [1.0, 0.4, 1.6];
        var f = new Board("イギリス", "フランス", "プロイセン"); var r = new Board("プロイセン", "フランス", "イギリス");
        foreach (double cost in new[] { 20000.0, 1e6 })
        {
            f.Put(cost, 0, sav, fx); r.Put(cost, 0, [.. sav.Reverse()], [.. fx.Reverse()]);
            var pf = f.Step(); var pr = r.Step();
            Assert.Equal(cost == 20000.0, f.Canal.IsOpen); Assert.Equal(f.Canal.IsOpen, r.Canal.IsOpen);
            for (int i = 0; i < 3; i++) { Assert.True(pf[i] > 0); Near(pf[i], pr[2 - i], 1e-9, $"建設費 {cost}・国 {i} の払い"); }
        }
    }

    /// <summary>T6：端。建設費が無い（0）運河へは払わず開かない。残りが 0 で閉じている運河は払い 0 で開く。貯蓄が 0 の国だけなら何も起きない。</summary>
    [Fact]
    public void T6_建設費が無い運河と残り0と貯蓄0の端()
    {
        var b = new Board("イギリス", "フランス");
        b.Put(0, 0, [1e6, 1e6], [1.0, 1.0]);
        Assert.Equal([0.0, 0.0], b.Step());
        Assert.False(b.Canal.IsOpen); Assert.Equal(0.0, b.Canal.BuildProgress);
        b.Put(1000, 1000, [1e6, 1e6], [1.0, 1.0]);
        Assert.Equal([0.0, 0.0], b.Step());
        Assert.True(b.Canal.IsOpen); Assert.Equal(1000.0, b.Canal.BuildProgress);
        b.Put(1000, 10, [0, 0], [1.0, 1.0]);
        Assert.Equal([0.0, 0.0], b.Step());
        Assert.False(b.Canal.IsOpen); Assert.Equal(10.0, b.Canal.BuildProgress);
    }

    /// <summary>T7：発見の門の外の国と、扼者（スエズの host カイロを持つオスマン）と交戦中の国は払わず、分担にも入らない＝残りの国が全部を持つ。戦争が終われば同じ盤で払う。</summary>
    [Fact]
    public void T7_門の外の国と扼者と交戦中の国は分担に入らない()
    {
        var b = new Board("オスマン", "イギリス", "フランス");
        double[] sav = [0, 1e6, 1e6], fx = [1.0, 1.0, 1.0];
        var war = new War { A = b.W(1).SelfPower!, B = b.W(0).SelfPower!, Score = 0.0 };
        b.Sim.Diplomacy.Wars.Add(war);
        b.Put(12000, 0, sav, fx);
        var paid = b.Step();
        Assert.True(b.Canal.Owner is { Nation: { } ow } && ReferenceEquals(ow, b.W(0)), "前提が崩れた：スエズの扼者が盤面のオスマンでない");
        Assert.True(b.Canal.IsOpen); Assert.Equal(1e6, b.Saving(1)); Near(12000, paid[2], 1e-9, "交戦していない仏の払い");
        b.Sim.Diplomacy.Wars.Remove(war);
        b.Put(12000, 0, sav, fx); paid = b.Step();
        Near(6000, paid[1], 1e-9, "戦争が終わった後の英の払い"); Near(6000, paid[2], 1e-9, "仏の払い");
        b.Found(2, false);
        b.Put(12000, 0, sav, fx); paid = b.Step();
        Assert.True(b.Canal.IsOpen); Assert.Equal(1e6, b.Saving(2)); Near(12000, paid[1], 1e-9, "発見の門の内の英の払い");
    }
}
