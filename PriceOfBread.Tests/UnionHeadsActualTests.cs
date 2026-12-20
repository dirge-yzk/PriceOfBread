using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2139) c323uh 組合の頭数を月の締めの後の実際の量へ（root1221_window.md 案 E の組合の分）。事前登録 measurements/m2139_20261221_prereg_uh.txt の G1・G2。
/// 組合（UnionBargaining.cs の Prepare の分母と Transfer の頭数）は Run の中で s.HeadsLastMonth を直に読み、書き直しから Transfer まで書き手は無い＝Run の後の値が組合の読んだ値。
/// 期待は手の算術（InjectedHeads を呼ばない）：窓の時の席＝Run の前の席×(1−IndDepreciation)（席の減価 WearSlots は窓の前）・稼働＝min(1, 計画×その月の比÷能力)。
/// 突然変異の表は measurements/m2139_20261221_mut_uh.txt。</summary>
public class UnionHeadsActualTests
{
    private static bool Open(Region r, Producer p) => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt;

    [Fact]
    public void G1_席の道の工場の頭数は窓の時の席掛けその月の稼働()
    {
        var sim = FactorySlotLinkTests.Make(); var w = sim.World;   // 建設が席を足す B（席の配りがその月に席を足す盤）
        var r = FactorySlotLinkTests.Board(w);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        const double prevFill = 0.5;   // 前の月の比（窓の見込みが読む比）を 0.5 に置く＝その月の比と違う工場を作る
        foreach (var p in r.Producers) if (Open(r, p)) p.LastInputFill = prevFill;
        Assert.True(r.SlotsPlaced && r.CapitalEnabled && !w.WarmupFrozen, "盤の前提（置き済み・資本の州・助走の凍結でない＝席の減価が窓の前に効く）");
        int np = r.Producers.Count;
        var s0 = new double[np]; var pick = new bool[np];
        double k = 1.0 - w.Coef.IndDepreciation;
        for (int i = 0; i < np; i++)
        {
            var p = r.Producers[i];
            pick[i] = Open(r, p) && p.Scale > 0 && EconomyStep.SleepState(r, p, w.Coef) != 1;
            s0[i] = p.Scale > 0 ? p.Scale * k : p.Scale;
        }
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        int n = 0, moved = 0, added = 0;
        for (int i = 0; i < np; i++)
        {
            var p = r.Producers[i];
            if (!pick[i] || p.Bankrupt) continue;
            double uNow = p.Capacity > 0 ? Math.Min(1.0, p.Output * p.LastInputFill / p.Capacity) : 0.0;
            double uWin = p.Capacity > 0 ? Math.Min(1.0, p.Output * prevFill / p.Capacity) : 0.0;   // 前の月の比の窓の稼働
            double want = s0[i] * uNow;
            Assert.True(Math.Abs(p.HeadsLastMonth - want) <= 1e-9 * Math.Max(1.0, want), $"[{p.RecipeName}] 頭数 {p.HeadsLastMonth} ≠ 窓の時の席×その月の稼働 {want}（席 {s0[i]}→{p.Scale}・計画 {p.Output}・比 {p.LastInputFill}・能力 {p.Capacity}）");
            n++;
            if (Math.Abs(uNow - uWin) > 1e-6) moved++;
            if (p.Scale > s0[i] * (1 + 1e-9) && want > 0) added++;
        }
        Assert.True(n >= 4, "調べた工場が足りない " + n);
        Assert.True(moved >= 1, "その月の比で稼働が窓の見込みと違う工場が無い（書き直しの有無を見分けられない盤）");
        Assert.True(added >= 1, "その月に席が足された工場が無い（窓の時の席と今の席を見分けられない盤）");
    }

    [Fact]
    public void G2_席の道でない作り手と眠りと倒産の作り手は書き直さない()
    {
        var sim = FactorySlotLinkTests.Make(); var w = sim.World;
        var r = FactorySlotLinkTests.Board(w);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced);
        var bk = r.Producers.First(p => Open(r, p) && p.Scale > 0);
        bk.Bankrupt = true; bk.Output = 5.0; bk.HeadsLastMonth = 7.0;   // 倒産の作り手（月の頭に計画があっても）
        foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p) && !(Discovery.Gate(r, p) > 0)) p.Output = 0;   // 門の閉じた工場（Board が席 0 にした）を眠りにする
        var sleeping = r.Producers.Where(p => EconomyStep.SleepState(r, p, w.Coef) == 1).ToList();
        foreach (var p in sleeping) p.HeadsLastMonth = 7.0;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(0.0, bk.HeadsLastMonth);
        Assert.True(sleeping.Count >= 1, "眠りの作り手が無い盤");
        foreach (var p in sleeping) Assert.Equal(0.0, p.HeadsLastMonth);
        int nOut = 0, differ = 0;
        foreach (var p in r.Producers)
        {
            if (FactoryEquipment.Eligible(p) || p.Bankrupt || !(p.Capacity > 0) || !(p.HeadsLastMonth > 0)) continue;
            nOut++;
            double u = Math.Min(1.0, p.MadeOutput / p.Capacity);
            if (Math.Abs(p.HeadsLastMonth - p.Scale * u) > 1e-6 * Math.Max(1.0, p.HeadsLastMonth)) differ++;
        }
        Assert.True(nOut >= 4, "席の道でない作り手が足りない " + nOut);
        Assert.True(differ >= 1, "席の道でない作り手の頭数が全て 席×稼働 になった（書き直しが席の道の外へ漏れた）");
    }
}
