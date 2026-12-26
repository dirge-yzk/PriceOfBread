using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1762) c226ck 発見の時計を知識の在庫で読む（旗は (2070) で焼き込んだ）の単体の機構の試験（事前登録 measurements/m1762_20261210_prereg_ck.txt）。
/// 在庫＝世界の高度労働の使用÷全ての労働の使用を四半期ごとに 3 か月ぶん積んだ月数・段 S＝(在庫÷(120×w_ref)÷d−1)÷幅＋1/2・自国の項＝(a÷自国の労働の使用)÷(それ＋半分点)。
/// T1 尺度（産出と労働を k 倍しても積む速さと技術の項が変わらない）・T2 順（d の大きい行ほど後に開き、隣の d が同じ四半期に開かない）・T3 経路（比の高い盤面ほど早く開く）・T4 2 国の保存と有限。
/// 盤面は試験の中で置く。期待値は番人の側で生産者を直接たどって組む（本体の和を写さない）。</summary>
[Collection("Instruments")]
public class DiscoveryClockStockTests
{
    private static MultiNationSim Board()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 7, _ => new UtilityAgent());
        // (2193) ㊴ 軌道に依る前提の直し：陸の余りの門で最初の四半期に日本が琉球を植民地にし、まだ開いていない製法の生産者（作った量の初期値 0.5）が手の式だけに入った（エンジンは Discovery.Gate で外す）。(2302) 属国の上限は国の無い土地を断らなくなったので、全侵略が要る糧食の基礎を届かない大きさに置く＝侵略の門を閉じ、旧と同じ〈侵略の無い開幕の 1 四半期〉を盤面で置く
        foreach (var n in sim.Nations) n.World.Coef.InvadeRationBase = 1e18;
        int owned = sim.Nations.Sum(n => n.World.Regions.Count);
        sim.StepQuarter();
        Assert.True(sim.Nations.Sum(n => n.World.Regions.Count) == owned, "前提が崩れた：開幕の 1 四半期に州が増えた");
        return sim;
    }

    private static readonly Lazy<MultiNationSim> BoardOn = new(() => SharedRunGuard.Register("DiscoveryClockStockTests.BoardOn", Board()));

    private static World Nation(MultiNationSim sim, string name)
        => sim.Nations.Find(n => n.World.SelfPower?.BaseName == name)?.World ?? throw new Xunit.Sdk.XunitException($"{name} が居ない");

    private static double D(int row) => (Catalog.Discoveries[row].Decade - 1780) / 10.0;

    /// <summary>番人の側の手計算：全ての国の動いている州の生産者の (高度労働の使用, 平・農・高度の労働の使用の和)。</summary>
    private static (double W, double L) Hand(MultiNationSim sim)
    {
        double w = 0, l = 0;
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                foreach (var p in r.Producers)
                {
                    if (!(p.MadeOutput > 0)) continue;   // (2102) c314lb 手の式の読み手を作った量へ（Discovery.EngineerUse・LaborUse と同じ・事前登録 8.）
                    foreach (var inp in p.Inputs)
                    {
                        if (!(inp.QtyPerOutput > 0)) continue;
                        if (inp.GoodId == Catalog.AdvLaborId) w += p.MadeOutput * inp.QtyPerOutput;   // (2102) c314lb 手の式の読み手を作った量へ（Discovery.EngineerUse・LaborUse と同じ・事前登録 8.）
                        if (inp.GoodId == Catalog.AdvLaborId || inp.GoodId == Catalog.LaborId || inp.GoodId == Catalog.FarmLaborId) l += p.MadeOutput * inp.QtyPerOutput;   // (2102) c314lb 手の式の読み手を作った量へ（Discovery.EngineerUse・LaborUse と同じ・事前登録 8.）
                    }
                }
            }
        return (w, l);
    }

    private static void ScaleOutputs(MultiNationSim sim, double k, bool advOnly)
    {
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
                foreach (var p in r.Producers)
                {
                    if (advOnly && !p.Inputs.Any(i => i.GoodId == Catalog.AdvLaborId && i.QtyPerOutput > 0)) continue;
                    p.Output *= k;
                }
    }

    private static double Gain(MultiNationSim sim)
    {
        double w = Discovery.WorldAdvAndLabor(sim.Nations.Select(n => n.World), out _, out double l);
        return Discovery.KnowledgeGainMonths(w, l);
    }

    /// <summary>行 row が段 1/2 に初めて届く四半期（在庫＝四半期×g）。在庫が十年の単位で 20 に届く四半期まで探して届かなければ int.MaxValue
    /// （試験の盤面は開幕の 1 四半期目＝高度労働の使用が後の年より 1 桁以上小さいので、探す長さを g から決める）。</summary>
    private static int FirstQuarter(int row, double g, Coefficients c)
    {
        int qMax = (int)System.Math.Min(1e7, 120.0 * c.DiscoveryClockRefShare * 20.0 / g) + 1;
        for (int q = 1; q <= qMax; q++) if (Discovery.ClockStageStock(row, q * g, c) >= 0.5) return q;
        return int.MaxValue;
    }

    private static IEnumerable<int> ClockRows(World w)
    {
        for (int row = 0; row < Catalog.Discoveries.Length; row++)
        {
            var d = Catalog.Discoveries[row];
            if (Discovery.IsSpread(d.Field) || !(D(row) > 0)) continue;
            if (!w.Regions.SelectMany(rg => rg.Producers).Any(p => p.DiscoveryRow == row)) continue;
            yield return row;
        }
    }

    /// <summary>T1 尺度：全ての生産者の産出（＝労働の使用）を 3 倍しても、1 四半期に積む在庫と d＞0 の行の技術の項が変わらない。旗 0（絶対量 W÷W0）では技術の項が動いて赤。
    /// ⚠壊し方＝在庫の比を絶対量へ戻す（μ1）・旗を 0 に固定する（μ4）→ 赤。</summary>
    [Fact]
    public void T1_産出と労働をk倍しても在庫の速さと技術の項が変わらない()
    {
        var sim = Board();
        var c = sim.Coef;
        var uk = Nation(sim, "イギリス");
        var (wh, lh) = Hand(sim);
        Assert.True(wh > 0 && lh > wh, $"前提：盤面に高度労働と労働の使用がある（W {wh}・L {lh}）");
        var ew1 = new double[Catalog.Goods.Length];   // (1776) 自国の項は世界の割合＝世界の和も同じ盤面で数えて見え方に渡す
        double w1 = Discovery.WorldAdvAndLabor(sim.Nations.Select(n => n.World), out _, out double l1, ew1);
        double g1 = Discovery.KnowledgeGainMonths(w1, l1);
        Assert.True(System.Math.Abs(g1 - 3.0 * wh / lh) <= 1e-9 * g1, $"積む在庫 {g1} ≠ 手計算の 3×W÷L {3.0 * wh / lh}");
        double k3 = 120.0 * c.DiscoveryClockRefShare * 3.0;   // 十年の単位で 3＝d≦2 の行は開き、d＝3 は傾斜の真ん中
        var view = uk.LastDiscoveryView! with { KnowledgeMonths = k3, WorldAdvLabor = w1, EngWorld = ew1 };
        var t1 = Discovery.Evaluate(uk, view, uk.Coef, includeKnown: true);
        ScaleOutputs(sim, 3.0, advOnly: false);
        var ew2 = new double[Catalog.Goods.Length];
        double w2 = Discovery.WorldAdvAndLabor(sim.Nations.Select(n => n.World), out _, out double l2, ew2);
        Assert.True(System.Math.Abs(w2 - 3.0 * w1) <= 1e-9 * w2, $"前提：産出を 3 倍したのに W が 3 倍でない（{w1}→{w2}）");
        double g2 = Discovery.KnowledgeGainMonths(w2, l2);
        Assert.True(System.Math.Abs(g2 - g1) <= 1e-12 * g1, $"産出を 3 倍すると積む在庫が変わった（{g1}→{g2}）");
        var t2 = Discovery.Evaluate(uk, view with { WorldAdvLabor = w2, EngWorld = ew2 }, uk.Coef, includeKnown: true);
        int compared = 0, moved = 0;
        foreach (int row in ClockRows(uk))
        {
            compared++;
            if (t1[row].Tech > 0) moved++;
            Assert.True(System.Math.Abs(t2[row].Tech - t1[row].Tech) <= 1e-9 * System.Math.Max(1.0, t1[row].Tech), $"{Catalog.Discoveries[row].Name}：技術の項が産出の倍で動いた（{t1[row].Tech}→{t2[row].Tech}）");
        }
        Assert.True(compared >= 5, $"比べた行が少ない（{compared}）");
        Assert.True(moved >= 1, "技術の項が正の行が 1 つも無い＝時計が開いていない（実際に動いた量の確かめ）");
    }

    /// <summary>T2 順：同じ盤面の速さで在庫を積むと、d の大きい行ほど後に段 1/2 に届き、違う d が同じ四半期に届かない（隣の d の間は 4 四半期以上）。
    /// 在庫 2（十年の単位）の盤面では d＝1 の行の技術の項が正で、d≧3 の行は全て 0。エンジンが積んだ在庫は手計算の速さの桁にあり、全ての国に同じ値が渡る。
    /// ⚠壊し方＝d の掛け方を外す（μ2）→ 全ての行が同じ四半期に届いて赤。旗を 0 に固定する（μ4）→ 在庫が積まれず赤。</summary>
    [Fact]
    public void T2_dの大きい行ほど後に開き_隣のdが同じ四半期に開かない()
    {
        var sim = BoardOn.Value;
        var c = sim.Coef;
        var uk = Nation(sim, "イギリス");
        var (wh, lh) = Hand(sim);
        double g = 3.0 * wh / lh;
        Assert.True(g > 0, "前提：比が正");
        var first = new SortedDictionary<double, int>();
        foreach (int row in ClockRows(uk))
        {
            int q = FirstQuarter(row, g, c);
            if (first.TryGetValue(D(row), out int q0)) Assert.Equal(q0, q);   // 同じ d の行は同じ四半期
            else first[D(row)] = q;
        }
        Assert.True(first.Count >= 5, $"d の種類が少ない（{first.Count}）");
        int prev = 0; double prevD = 0;
        foreach (var (d, q) in first)
        {
            Assert.True(q < int.MaxValue, $"d={d} が 800 四半期で届かない（g {g}・W {wh}・L {lh}）");
            if (prev > 0) Assert.True(q - prev >= 4, $"d={prevD} と d={d} が 4 四半期より近く開く（{prev}・{q}）");
            prev = q; prevD = d;
        }
        var view = uk.LastDiscoveryView! with { KnowledgeMonths = 120.0 * c.DiscoveryClockRefShare * 2.0 };
        var t = Discovery.Evaluate(uk, view, uk.Coef, includeKnown: true);
        int open1 = 0, late = 0;
        foreach (int row in ClockRows(uk))
        {
            if (D(row) == 1 && t[row].Tech > 0) open1++;
            if (D(row) >= 3) { late++; Assert.Equal(0.0, t[row].Tech); }
        }
        Assert.True(open1 >= 1 && late >= 3, $"前提：d＝1 の開いた行 {open1}・d≧3 の行 {late}");
        Assert.True(sim.KnowledgeMonths > 0.5 * g && sim.KnowledgeMonths < 2.0 * g, $"エンジンが 1 四半期に積んだ在庫 {sim.KnowledgeMonths} が手計算の速さ {g} の桁にない");
        foreach (var n in sim.Nations) Assert.Equal(sim.KnowledgeMonths, n.World.LastDiscoveryView?.KnowledgeMonths);
    }

    /// <summary>T3 経路：高度労働を使う生産者の産出を 2 倍した盤面（比が高い）は、0.5 倍した盤面（比が低い）より、同じ行が早く段 1/2 に届く（経済→知識の向き）。
    /// ⚠壊し方＝比の向きを逆にする（μ3）→ 比の低い盤面が先に開いて赤。</summary>
    [Fact]
    public void T3_高度労働の比が高い盤面ほど早く開く()
    {
        var sim = Board();
        var c = sim.Coef;
        int row = ClockRows(Nation(sim, "イギリス")).First(r => D(r) >= 5);
        ScaleOutputs(sim, 2.0, advOnly: true);
        var (wHi, lHi) = Hand(sim);
        double gHi = Gain(sim);
        ScaleOutputs(sim, 0.25, advOnly: true);
        var (wLo, lLo) = Hand(sim);
        double gLo = Gain(sim);
        Assert.True(wHi / lHi > 1.5 * (wLo / lLo), $"前提：比が上がっていない（高 {wHi / lHi}・低 {wLo / lLo}）");
        int qHi = FirstQuarter(row, gHi, c), qLo = FirstQuarter(row, gLo, c);
        Assert.True(qHi < int.MaxValue, "比の高い盤面で行が開かない");
        Assert.True(qHi < qLo, $"比の高い盤面 {qHi} 四半期が低い盤面 {qLo} 四半期より早くない");
    }

    /// <summary>T4：2 国の盤面で旗 1 のまま 4 四半期進め、在庫と技術の項が有限。開きの判定（在庫を大きくした Step）の前と後で国のお金と人口が変わらない。</summary>
    [Fact]
    public void T4_2国で在庫と項が有限で_判定はお金と人口を動かさない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients());
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        Assert.True(double.IsFinite(sim.KnowledgeMonths) && sim.KnowledgeMonths > 0, $"在庫 {sim.KnowledgeMonths}");
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var view = (w.LastDiscoveryView ?? new Discovery.WorldView(null)) with { KnowledgeMonths = 1e6 };
            foreach (var t in Discovery.Evaluate(w, view, w.Coef, includeKnown: true))
                Assert.True(double.IsFinite(t.Tech) && double.IsFinite(t.Need) && double.IsFinite(t.Transmit), "項が非有限");
            double m0 = Money(w), p0 = w.TotalPopulation;
            Discovery.Step(w, view, w.Coef);
            Assert.Equal(m0, Money(w), 6);
            Assert.Equal(p0, w.TotalPopulation, 6);
        }
    }

    /// <summary>T5 積み（(1764) 0 の 72）：在庫は評価の四半期だけ、番人が別に数えた 3×W÷L を足して増える。助走（評価しない四半期）の間は 0 のまま。
    /// 毎四半期の後に Hand（生産者を直接たどる）の 3×W÷L を累計し、エンジンの KnowledgeMonths と 1e-9 で一致を見る。
    /// ⚠壊し方＝MultiNationSim の `+=` を `=` にする（μ6・T1〜T4 は緑のまま）・助走にも積む（μ7）→ 赤。</summary>
    [Fact]
    public void T5_在庫は評価の四半期だけ_手計算の3倍W割るLの和で積む()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients());
        sim.WarmupEconomy(2);
        Assert.Equal(0.0, sim.KnowledgeMonths);   // 助走（評価しない四半期）には積まない
        double sum = 0, prev = 0, first = 0;
        for (int q = 0; q < 3; q++)
        {
            sim.StepQuarter();
            var (w, l) = Hand(sim);
            Assert.True(w > 0 && l > w, $"前提：{q} 回目に高度労働と労働の使用がある（W {w}・L {l}）");
            if (q == 0) first = 3.0 * w / l;
            sum += 3.0 * w / l;
            Assert.True(sim.KnowledgeMonths > prev, $"{q} 回目に在庫が増えていない（{prev}→{sim.KnowledgeMonths}）");
            Assert.True(System.Math.Abs(sim.KnowledgeMonths - sum) <= 1e-9 * sum, $"{q} 回目の在庫 {sim.KnowledgeMonths} ≠ 手計算の累計 {sum}");
            prev = sim.KnowledgeMonths;
        }
        Assert.True(sum > 1.5 * first, $"前提：累計 {sum} が 1 回ぶん {first} の 1.5 倍を超える");
    }

    /// <summary>既定の係数で在庫の時計が点き、技師の項・参照の比・幅のどれかが 0 なら消える（旗は焼き込んだ＝(2070)）。</summary>
    [Fact]
    public void 在庫の時計は既定で点き_三つの係数のどれかが0なら消える()
    {
        Assert.True(Discovery.StockClockOn(new Coefficients()), "既定の係数で在庫の時計が点かない");
        Assert.False(Discovery.StockClockOn(new Coefficients { DiscoveryEngineerHalfPerMonth = 0 }));
        Assert.False(Discovery.StockClockOn(new Coefficients { DiscoveryClockRefShare = 0 }));
        Assert.False(Discovery.StockClockOn(new Coefficients { DiscoveryClockRampWidth = 0 }));
    }

    private static double Money(World w)
    {
        double m = w.Treasury.Value;
        foreach (var p in w.AllPops()) m += p.Savings.Value;
        return m;
    }
}
