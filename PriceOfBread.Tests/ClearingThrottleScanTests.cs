using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(434) 清算の片方向の錠（読む線 (411) 問い 2・測る前の登録 measurements/cl_20261019_prereg.txt）の番人。
/// 番でなくて飛ばした眠る行は潜在量の加算の手前で飛ばされ、<c>LastTradePotential</c> が番の行が見た分だけに過小に記帳される。
/// (ii)＝買い手の州が前の四半期の最初の清算で律速だった行は番でなくても走査する。
/// ①＝番の標本として走査した行の〈海の〉潜在量は 1 倍＝実の荷だけ（線 fx/freightcost・〈AI の推奨・確認待ち〉・旧は N 倍。番でない行の荷は、その四半期には動かないので、船と港の荷に数えない）。陸の潜在量は N 倍のまま（ShipShareTests の S20）。
/// どちらも 2026-10-19 (434) に点火し、c201fc で旗（ClearingIdleThrottledScan・ClearingIdlePotentialReweight）を焼き込んだ＝旗 0 の盤面を固定していた番人は、律速率 1（律速でない）の盤面へ移した。ここは機構が働いていること（ゲート緑の嘘を避ける）を見る。期待値は N=1 の最初の清算で成約する買い手の集合と、係数 N の側から書く（計器の計算とは別の出所）。
/// ★(1577) c178tb：計器の積算の口は消した＝潜在量は買い手の州の <c>LastTradePotential</c> をエンジンから直に読み、飛ばした行は成約した買い手の集合の差で数える。
/// ⚠突然変異（測った）：律速の条件を落とす／NaN を律速から外す／海の荷に N 倍を戻す（両端・片端）。</summary>
public class ClearingThrottleScanTests
{
    private const int N = 4;

    /// <summary>N=4・最初の清算で、買い手の州の律速率を <paramref name="throttle"/> に置いて回し、成約した買い手の添字の集合を返す。</summary>
    private static HashSet<int> Traded(int quarter, double throttle, Func<int, double>? perBuyer = null)
    {
        var (sim, g, _, buyers) = ClearingScopeTests.Board(3, c => { c.ClearingIdleSearchQuarters = N; });
        ClearingScopeTests.SetCalendar(sim, 1800, quarter);
        for (int i = 0; i < buyers.Count; i++) buyers[i].LastTradeThrottle = perBuyer is null ? throttle : perBuyer(i);
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        var set = new HashSet<int>();
        for (int i = 0; i < buyers.Count; i++) if (buyers[i].Markets[g].LastImport > 1e-9) set.Add(i);
        return set;
    }

    /// <summary>N=1（全ての行が毎四半期探す）の最初の清算で成約する買い手の集合＝眠らせない世界の答え。</summary>
    private static HashSet<int> NoSleep()
    {
        var (sim, g, _, buyers) = ClearingScopeTests.Board(3);
        ClearingScopeTests.SetCalendar(sim, 1800, 1);
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        var set = new HashSet<int>();
        for (int i = 0; i < buyers.Count; i++) if (buyers[i].Markets[g].LastImport > 1e-9) set.Add(i);
        return set;
    }

    [Fact]
    public void 律速の州の番でない行は走査され律速でない州では飛ばされる()
    {
        var all = NoSleep();
        Assert.True(all.Count >= 8, $"N=1 で成約する買い手が少なすぎる（{all.Count}）＝盤面の前提の破れ");
        for (int q = 1; q <= N; q++)
        {
            var off = Traded(q, 1.0);   // 律速でない＝番の行だけ
            var on = Traded(q, 0.5);    // 全ての買い手の州が律速＝全ての行が走査される＝N=1 と同じ
            Assert.True(off.IsSubsetOf(all), $"q={q}：律速でない州で N=1 に無い成約がある");
            Assert.True(off.Count < all.Count, $"q={q}：律速でない州で全ての行が走査された＝番の門が働いていない（盤面の前提の破れ）");
            Assert.True(on.SetEquals(all), $"q={q}：律速の州の行が全て走査されていない（成約 {on.Count}／N=1 の {all.Count}）");
        }
    }

    [Fact]
    public void 律速でない州の行は番のまま()
    {
        for (int q = 1; q <= N; q++)
        {
            var off = Traded(q, 1.0);
            var all = NoSleep();
            Assert.True(off.Count < all.Count, $"q={q}：律速でない州で全ての行が走査された（盤面の前提の破れ）");
            Assert.True(Traded(q, 2.0).SetEquals(off), $"q={q}：律速率が 1 を超える行が起こされた");
            Assert.True(Traded(q, 1.0, i => 1.0).SetEquals(off), $"q={q}：律速率 1（律速でない）の行が起こされた");
        }
    }

    [Fact]
    public void 律速の州だけが起こされる()
    {
        var all = NoSleep();
        var ordered = all.OrderBy(i => i).ToList();
        var thrSet = ordered.Where((_, k) => k % 2 == 0).ToHashSet();   // 成約できる買い手の半分を律速にする
        bool anyExtra = false;
        for (int q = 1; q <= N; q++)
        {
            var off = Traded(q, 1.0);
            var on = Traded(q, 1.0, i => thrSet.Contains(i) ? 0.5 : 1.0);
            var expect = new HashSet<int>(off); expect.UnionWith(thrSet);
            Assert.True(on.SetEquals(expect), $"q={q}：成約が〈番の行＋律速の州の行〉と一致しない（成約 {on.Count}／期待 {expect.Count}）");
            if (on.Count > off.Count) anyExtra = true;
        }
        Assert.True(anyExtra, "律速の州の行が一度も増えていない（盤面の前提の破れ）");
    }

    [Fact]
    public void 律速率が数でない州も走査する側へ倒れる()
    {
        var all = NoSleep();
        for (int q = 1; q <= N; q++)
            Assert.True(Traded(q, double.NaN).SetEquals(all), $"q={q}：NaN の律速率の行が飛ばされた（否定形 !(x>=1) の向き）");
    }

    // ============================================================================================
    // ① 番の標本の行も、(ii) が起こした行も、海の潜在量は 1 倍（両端）

    private sealed record PotRun(double[] Pot, double Sum);

    /// <summary>最初の清算の後の、買い手の州ごとの潜在量（<c>LastTradePotential</c>）と全ての州の和。盤面は 0 から始まる＝買い手の行は全て種類 1（前の月の輸入が無い）。
    /// <paramref name="idleN"/>＝1 なら全ての行が毎四半期走査される＝重み 1 の基準（旧の旗 ClearingIdlePotentialReweight＝0 の盤面の代わり）。</summary>
    private static PotRun Run(int quarter, int idleN, Func<int, double> throttle, HashSet<int>? only = null)
    {
        var (sim, g, _, buyers) = ClearingScopeTests.Board(3, c => { c.ClearingIdleSearchQuarters = idleN; });
        ClearingScopeTests.SetCalendar(sim, 1800, quarter);
        // only＝与えられた買い手の添字の行だけを残す（他の買い手の需要と目標在庫を 0 に置く＝行が何も足さない）。売り手は在庫 1e6・輸送の容量 1e9 で行どうしが競らない。
        if (only is not null)
            for (int i = 0; i < buyers.Count; i++)
                if (!only.Contains(i)) { var mk = buyers[i].Markets[g]; mk.LastDemand = 0; mk.TargetStock = 0; }
        for (int i = 0; i < buyers.Count; i++) buyers[i].LastTradeThrottle = throttle(i);
        // 買い手以外の州（他の財の行を持つ）の律速率は 1 のまま＝起こされない
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        double sum = 0; foreach (var n in sim.Nations) foreach (var r in n.World.Regions) sum += r.LastTradePotential;
        return new PotRun(buyers.Select(r => r.LastTradePotential).ToArray(), sum);
    }

    private static void Near(double expect, double actual, string what)
        => Assert.True(Math.Abs(expect - actual) <= 1e-9 * (1 + Math.Abs(expect)), $"{what}：期待 {expect:R}／実際 {actual:R}");

    /// <summary>番の標本の行が走査され、潜在量を足している四半期を探す（位相は行ごとに散る＝4 つの四半期のうち少なくとも 1 つで居る）。</summary>
    private static int QuarterWithSampleRows()
    {
        for (int q = 1; q <= N; q++)
            if (Run(q, N, _ => 1.0).Pot.Any(p => p > 1e-9)) return q;
        throw new Exception("番の標本の行が潜在量を足している四半期が無い（盤面の前提の破れ）");
    }

    [Fact]
    public void 番の標本の行の海の荷は1倍で記帳され番でない行は潜在量を足さず両端の和が合う()
    {
        int q = QuarterWithSampleRows();
        var one = Run(q, 1, _ => 1.0);   // 全ての行が走査される＝重み 1 の基準
        var on = Run(q, N, _ => 1.0);
        int rows = 0, silent = 0;
        for (int i = 0; i < on.Pot.Length; i++)
        {
            if (on.Pot[i] > 1e-9) { Near(one.Pot[i], on.Pot[i], $"買い手 {i}＝番の標本の行も 1 倍"); rows++; }
            else if (one.Pot[i] > 1e-9) silent++;
        }
        Assert.True(rows >= 1, "番の標本の行が無い（盤面の前提の破れ）");
        Assert.True(silent >= 1, "番でない行が無い＝全ての行が番だった（盤面の前提の破れ）");
        // 両端：番の標本の行が足す潜在量の和（売り手の州の分も）は重み 1
        Assert.True(on.Sum > 1e-9 && one.Sum > 1e-9, "潜在量が記帳されていない（盤面の前提の破れ）");
        // 手の算術：全ての州の和＝（番の標本の行が足す分）＋（番でない行が足す分＝0）。番の標本の行だけを残した重み 1 の基準（idleN=1）の和を自分で組む。
        //   行は買い手の州と売り手の州の両方へ足す＝売り手の州の分（基準の和−買い手の分）も 1 倍でなければ両端の和は合わない。
        var sample = Enumerable.Range(0, on.Pot.Length).Where(i => on.Pot[i] > 1e-9).ToHashSet();
        var base1 = Run(q, 1, _ => 1.0, sample);
        double sellerPart = base1.Sum - base1.Pot.Sum();
        Assert.True(sellerPart > 1e-9, $"売り手の州へ足された潜在量が無い（盤面の前提の破れ・{sellerPart:R}）");
        Assert.True(one.Sum > base1.Sum + 1e-9, "番でない行の分が基準に無い＝番の標本だけの基準になっていない（盤面の前提の破れ）");
        Near(base1.Sum, on.Sum, "全ての州の潜在量の和＝番の標本の行の分（買い手と売り手の両端）");
    }

    [Fact]
    public void 律速の州が起こした行も番の行も重み1()
    {
        int q = QuarterWithSampleRows();
        var all = NoSleep();
        var thrSet = all.OrderBy(i => i).Where((_, k) => k % 2 == 0).ToHashSet();
        Func<int, double> half = i => thrSet.Contains(i) ? 0.5 : 1.0;
        var one = Run(q, 1, half);
        var on = Run(q, N, half);
        int thrRows = 0, sampleRows = 0;
        for (int i = 0; i < on.Pot.Length; i++)
        {
            if (thrSet.Contains(i)) { Near(one.Pot[i], on.Pot[i], $"買い手 {i}＝律速の州が起こした行は重み 1"); if (on.Pot[i] > 1e-9) thrRows++; }
            else if (on.Pot[i] > 1e-9) { Near(one.Pot[i], on.Pot[i], $"買い手 {i}＝律速でない番の行も重み 1"); sampleRows++; }
        }
        Assert.True(thrRows >= 1, "律速の州の行が潜在量を足していない（盤面の前提の破れ）");
        // 全ての買い手が律速なら重みは全て 1
        var allOne = Run(q, 1, _ => 0.5); var allOn = Run(q, N, _ => 0.5);
        for (int i = 0; i < allOne.Pot.Length; i++) Near(allOne.Pot[i], allOn.Pot[i], $"買い手 {i}＝全て律速なら重み 1");
        Near(allOne.Sum, allOn.Sum, "全て律速なら和も同じ");
    }

    [Fact]
    public void 飛ばした行は律速の州の分だけ減る()
    {
        var all = NoSleep();
        var off1 = Traded(1, 1.0);   // 律速でない州の行は飛ばす
        int skippedOff = all.Count - off1.Count;
        Assert.True(skippedOff > 0, "番でなくて飛ばした行が無い（盤面の前提の破れ）");
        var wake = Traded(1, 0.5);   // 律速の州の行は起こされる＝飛ばす行が減る
        Assert.True(all.Count - wake.Count < skippedOff, "律速の州の行が起こされず飛ばす行が減らない");
    }
}
