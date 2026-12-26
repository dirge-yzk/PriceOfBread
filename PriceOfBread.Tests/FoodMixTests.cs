using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1935) c273ff 食の線 F〈食の混ざり〉の機構の試験（事前登録 measurements/m1935_20261216_prereg_ff.txt §10）。
/// 割合の式 s_j＝e_j×exp(−(p_j−p_min)÷P)÷Σ（台帳 A095 ③）は EconomyStep.FoodMixAt を反射で呼び、期待は試験の側で手で書いた式（Math.Exp）で別に解く。
/// 頭（StapleTwoTierHead）の試験は英国の開幕の首都の州に、食の 8 財の値・在庫と POP の手元の額・稼ぎ・自給率を置いて 1 回だけ呼ぶ（商人の取り分・専売・買い占めは 0）。</summary>
[Collection("Instruments")]
public class FoodMixTests
{
    static readonly Type ScratchT = typeof(EconomyStep).GetNestedType("Scratch", BindingFlags.NonPublic)!;
    static readonly MethodInfo MixM = typeof(EconomyStep).GetMethod("FoodMixAt", BindingFlags.NonPublic | BindingFlags.Static)!;
    static readonly MethodInfo HeadM = typeof(EconomyStep).GetMethod("StapleTwoTierHead", BindingFlags.NonPublic | BindingFlags.Static)!;
    static readonly MethodInfo BillM = typeof(EconomyStep).GetMethod("StapleBill", BindingFlags.NonPublic | BindingFlags.Static)!;
    static readonly MethodInfo WantM = typeof(EconomyStep).GetMethod("StapleWant2", BindingFlags.NonPublic | BindingFlags.Static)!;
    static readonly FieldInfo ScratchF = typeof(EconomyStep).GetField("_scratch", BindingFlags.NonPublic | BindingFlags.Static)!;

    // 食の 8 財（栄養 1.0）・goods.json の BaseNeed（literal）・試験が置く値（野菜が最も安く、肉 3 財が最も高い）
    static readonly int[] Foods = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId, Catalog.PreservedMeatId, Catalog.DriedFishId, Catalog.CannedFoodId];
    static readonly double[] E = [0.55, 0.20, 0.25, 0.06, 0.04, 0.12, 0.10, 0.10];
    static readonly double[] Px = [2.0, 1.5, 0.5, 0.6, 0.7, 3.0, 2.5, 4.0];
    static readonly bool[] Meat = [false, false, false, false, false, true, true, true];

    static T F<T>(object o, string name) => (T)ScratchT.GetField(name, BindingFlags.Public | BindingFlags.Instance)!.GetValue(o)!;
    static void SetF(object o, string name, object v) => ScratchT.GetField(name, BindingFlags.Public | BindingFlags.Instance)!.SetValue(o, v);

    /// <summary>手の式：割合 s_j（P＝+∞ は e の比・P≦0 は最も安い財を e の比）。</summary>
    static double[] HandShares(double[] px, double[] e, double p)
    {
        int n = px.Length; double pm = px.Min(); var w = new double[n]; double sw = 0;
        for (int j = 0; j < n; j++) { w[j] = p > 0 ? e[j] * Math.Exp(-(px[j] - pm) / p) : (px[j] == pm ? e[j] : 0); sw += w[j]; }
        for (int j = 0; j < n; j++) w[j] /= sw;
        return w;
    }

    /// <summary>FoodMixAt を反射で 1 回呼ぶ（籠＝試験が渡す財の並び・値・重み）。返り値＝割合と籠の 1 単位の値段。</summary>
    static (double[] S, double C) Mix(double[] px, double[] e, double p)
    {
        int n = px.Length, ng = Foods.Max() + 1;
        var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var order = new Good[n]; var bp = new double[ng]; var ee = new double[ng];
        for (int j = 0; j < n; j++) { order[j] = w.Region.Goods.First(g => g.Id == Foods[j]); bp[Foods[j]] = px[j]; ee[Foods[j]] = e[j]; }
        SetF(sc, "F2Order", order); SetF(sc, "F2Bp", bp); SetF(sc, "F2E", ee); SetF(sc, "F2Q1", new double[n]);
        double t = p > 0 ? 1.0 / p : double.PositiveInfinity;
        double c = (double)MixM.Invoke(null, [sc, n, px.Min(), t, 0])!;
        return (F<double[]>(sc, "F2Q1").Take(n).ToArray(), c);
    }

    static World? _w;
    /// <summary>頭を 1 回呼ぶ。pops＝(POP の番号, 手元の額 b, 稼ぎ, 自給率) を置く（他の POP は手元の額 0）。返り値＝州・作業欄・計算量の台帳・籠の財の数。</summary>
    static (Region R, object Sc, long[] Cost, int N) Head((int I, double B, double Earned, double Sub)[] pops, double[]? px = null, bool canned = true, double panic = 0)
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        w.Coef.MerchantMargin = 0; w.Coef.PanicBuyWeight = panic;
        var r = w.Region; r.StateMonopolyMargins = null;
        px ??= Px;
        for (int j = 0; j < Foods.Length; j++) { r.Markets[Foods[j]].Price = px[j]; r.Markets[Foods[j]].Stock = panic > 0 ? 0 : 1e9; r.Markets[Foods[j]].TargetStock = 100; }   // panic＞0＝在庫 0 で不足 1＝買い占めの倍 1＋panic
        foreach (var p in r.Pops) { p.RemainingBudget = 0; p.LastEarnedPerMonth = new MoneyPerMonth(0); }
        foreach (var (i, b, earned, sub) in pops) { r.Pops[i].RemainingBudget = b; r.Pops[i].LastEarnedPerMonth = new MoneyPerMonth(earned); r.Pops[i].SubsistenceShare = sub; }
        int ng = r.Markets.Length;
        var gate = Enumerable.Repeat(1.0, ng).ToArray(); if (!canned) gate[Catalog.CannedFoodId] = 0;
        var order = r.Goods.ToArray();
        var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
        var cost = new long[CostLedger.Count];
        SetF(sc, "SsHh", 1.0);   // (2104) c315ss 食べる分の収穫係数 ĥ（平年 1・旧＝自給の印の配列 1 を引数で渡した）
        object?[] bill = [r, w.Coef, sc, gate, new double[ng], new bool[ng], order.Length, ng, 0.0, 0.0];   // (2313) 前半（籠と代金）は StapleBill
        int bn = (int)BillM.Invoke(null, bill)!;
        object?[] args = [r, w.Coef, sc, bn, bill[8], bill[9], order, order.Length, cost, 0];
        int n = (int)HeadM.Invoke(null, args)!;
        var bpv = F<double[]>(sc, "F2Bp");
        for (int j = 0; j < Foods.Length; j++) if (canned || Foods[j] != Catalog.CannedFoodId) Assert.Equal(px[j], bpv[Foods[j]]);   // 対照：買い値＝試験が置いた値（楔 0）
        return (r, sc, cost, n);
    }

    /// <summary>(1944) 試験の手の式：POP i の主食の市場の必要＝人数×Σ主食の格の財 e×max(0, 1−自給率×その財の自給の印)（月の後の自給率と自給の印＝入力を読む・e＝BaseNeed・発見の門は 1 と置く）。</summary>
    static double HandM(Region r, object sc, int i)
    {
        double hh = F<double>(sc, "SsHh"); var p = r.Pops[i]; double m = 0;   // (2104) c315ss M＝N×(1−α×ĥ)
        foreach (var g in r.Goods) if (g.Nutrition > 0 && g.Tier == GoodTier.Staple && g.BaseNeed > 0) m += g.BaseNeed * p.Size * (1.0 - p.SubsistenceShare * hh);
        return m;
    }
    /// <summary>(1944) 試験の手の数え：家計の記した食の需要の和＝食の財の LastDemand から家計の外の需要（投入・投資・軍需・反乱・トリクル・効率化）を引いた和。</summary>
    static double HandRec(Region r, object sc)
    {
        double s = 0;
        foreach (var g in r.Goods)
        {
            if (!(g.Nutrition > 0)) continue; int id = g.Id;
            s += r.Markets[id].LastDemand - F<double[]>(sc, "InputNeed")[id] - F<double[]>(sc, "InvestDemand")[id] - F<double[]>(sc, "MilitaryDemand")[id]
               - F<double[]>(sc, "RebelDemand")[id] - F<double[]>(sc, "InputTrickle")[id] - F<double[]>(sc, "EffDemand")[id];
        }
        return s;
    }

    static int[] Judged(Region r) => Enumerable.Range(0, r.Pops.Count).Where(i => r.Pops[i].Size > 1e-3).Take(2).ToArray();

    /// <summary>POP i の 1 回目の欲しい量（財の番号の順＝Foods の順に並べ直す）。</summary>
    static double[] Q(object sc, int i, int n)
    {
        var q1 = F<double[]>(sc, "F2Q1"); var pos = F<int[]>(sc, "F2Pos");
        return Foods.Select(id => pos[id] > 0 ? q1[i * n + pos[id] - 1] : 0.0).ToArray();
    }
    static double MarketNeed(Region r, int i) => 1.10 * r.Pops[i].Size;   // 自給率 0 と置く POP の市場の必要＝主食 5 財の BaseNeed の和（literal）×人数

    [Theory]
    [InlineData(5.0)]    // P が 2 財の両方より上
    [InlineData(0.55)]   // 間
    [InlineData(0.02)]   // 両方より下
    public void T1_値段について連続(double p)
    {
        // 米の値を野菜（0.5）を跨いで細かく動かす：欲しい量の差は刻みに比例して小さい
        var lo = (double[])Px.Clone(); var hi = (double[])Px.Clone();
        lo[1] = 0.5 - 1e-7; hi[1] = 0.5 + 1e-7;
        var (sl, _) = Mix(lo, E, p); var (sh, _) = Mix(hi, E, p);
        for (int j = 0; j < Foods.Length; j++) Assert.True(Math.Abs(sl[j] - sh[j]) < 1e-4, $"財 {j}：{sl[j]:R}→{sh[j]:R}（P={p}）");
        Assert.True(sl[1] > 0.05 && sh[1] > 0.05, $"米の割合 {sl[1]:R}・{sh[1]:R}（跨ぐ所で消えない）");
    }

    [Fact]
    public void T2_端_P0で最安へ_同じ値はeの比_ふつうのPで全て正()
    {
        var (s0, c0) = Mix(Px, E, 1e-6);
        Assert.True(s0[2] > 1 - 1e-9, $"P→0 の野菜の割合 {s0[2]:R}");
        Assert.True(double.IsFinite(c0) && s0.All(double.IsFinite), "小さい P で非有限");
        var eq = (double[])Px.Clone(); eq[3] = 0.5;   // ジャガイモを野菜と同じ値に
        var (se, _) = Mix(eq, E, 1e-6);
        Assert.Equal(0.25 / 0.31, se[2], 9); Assert.Equal(0.06 / 0.31, se[3], 9);
        var (s1, _) = Mix(Px, E, 1.0);
        Assert.All(s1, v => Assert.True(v > 0));
        var hand = HandShares(Px, E, 1.0);
        for (int j = 0; j < Foods.Length; j++) Assert.Equal(hand[j], s1[j], 12);
    }

    [Fact]
    public void T3_豊かな極限でeの比_缶詰の前の肉は0_22割る1_32()
    {
        var px7 = Px.Take(7).ToArray(); var e7 = E.Take(7).ToArray();
        var (s, _) = Mix(px7, e7, 1e7);
        Assert.Equal(0.22 / 1.32, s[5] + s[6], 5);
        Assert.Equal(0.55 / 1.32, s[0], 5);
    }

    [Fact]
    public void T4_ベネット_肉が最も高い盤面でPを上げると肉の割合が増える()
    {
        double prevMeat = -1, prevRatio = -1;
        foreach (var p in new[] { 0.3, 0.6, 1.2, 2.4, 4.8 })
        {
            var (s, _) = Mix(Px, E, p);
            double meat = s[5] + s[6] + s[7], ratio = s[0] / s[2];   // パン（高い）÷野菜（安い）
            Assert.True(meat > prevMeat, $"P={p} 肉 {meat:R} ≦ 前 {prevMeat:R}");
            Assert.True(ratio > prevRatio, $"P={p} パン÷野菜 {ratio:R} ≦ 前 {prevRatio:R}");
            prevMeat = meat; prevRatio = ratio;
        }
    }

    [Fact]
    public void T5_エンゲル_流れの予算を上げると食費割る予算が下がる()
    {
        double prev = double.PositiveInfinity;
        foreach (var p in new[] { 2.0, 4.0, 8.0, 16.0 })
        {
            var w0 = Head([]);
            int i = Judged(w0.R)[0]; double m = MarketNeed(w0.R, i), b = p * m;
            var (r, sc, _, n) = Head([(i, b, b, 0.0)]);
            var q = Q(sc, i, n); double spend = 0; for (int j = 0; j < Foods.Length; j++) spend += q[j] * Px[j];
            Assert.Equal(m, q.Sum(), 9);
            Assert.True(spend / b < prev, $"P={p} 食費÷予算 {spend / b:R} ≧ 前 {prev:R}");
            prev = spend / b;
        }
    }

    [Fact]
    public void T6_届かない残りXは1回目の残りの比で記す()
    {
        // 2 回目を直に呼ぶ：在庫 0（全て届かない）で、財ごとの 1 回目の残り F2Rj を 0・3・1 と置く＝配りの割合 F2W は R_j÷ΣR
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var r = w.Region; int np = r.Pops.Count, ng = r.Markets.Length;
        int[] ids = [Catalog.VegetableId, Catalog.BreadId, Catalog.PreservedMeatId];
        double[] bp = [0.5, 2.0, 3.0], rj = [0.0, 3.0, 1.0];
        var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
        var fr = new double[np]; var fm = new double[np];
        int i0 = Judged(r)[0];
        for (int i = 0; i < np; i++) { r.Pops[i].RemainingBudget = 0; }
        fr[i0] = 10; fm[i0] = 10; r.Pops[i0].RemainingBudget = 1e6;
        var bpa = new double[ng]; var rja = new double[ng]; var order = new Good[3];
        for (int j = 0; j < 3; j++) { order[j] = r.Goods.First(g => g.Id == ids[j]); bpa[ids[j]] = bp[j]; rja[ids[j]] = rj[j]; r.Markets[ids[j]].Stock = 0; }
        SetF(sc, "F2R", fr); SetF(sc, "F2M", fm); SetF(sc, "F2Q", new double[np]); SetF(sc, "F2W", new double[8]);
        SetF(sc, "F2Bp", bpa); SetF(sc, "F2Rj", rja); SetF(sc, "F2Order", order);
        WantM.Invoke(null, [r, sc, bp[0], 0, 3, null]);
        var fw = F<double[]>(sc, "F2W");
        Assert.Equal(0.0, fw[0], 12); Assert.Equal(0.75, fw[1], 12); Assert.Equal(0.25, fw[2], 12);   // 最も安い 1 財にも、混ざりの比にも集めない

        // 1 か月を回す：品薄の月に家計の記した食の需要の和が市場の必要＋買い占めの分を超えない（2 度記さない）・買えた量以上
        bool saved = Instruments.On; Instruments.On = false;
        try
        {
            var w2 = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            var r2 = w2.Region;
            foreach (var id in Foods) { r2.Markets[id].Stock = 0; r2.Producers.RemoveAll(s => s.GoodId == id); }
            r2.Markets[Catalog.VegetableId].Stock = 5;   // 1 財だけ少し残す
            EconomyStep.Run(r2, w2.Coef, 1.0, w2.Bank, w2);
            var sc2 = ScratchF.GetValue(null)!;
            double rec = (double)ScratchT.GetField("F2HhRec")!.GetValue(sc2)!, mt = (double)ScratchT.GetField("F2MTot")!.GetValue(sc2)!;
            double bought = 0; foreach (var id in Foods) if (r2.Markets[id].PopBought is { } pb) bought += pb.Sum();
            Assert.True(mt > 100, $"市場の必要の和 {mt:R}（盤面が品薄を作る）");
            Assert.True(rec <= mt + 1e-9, $"記した需要の和 {rec:R} ＞ 市場の必要＋買い占め {mt:R}");
            Assert.True(rec >= bought - 1e-9, $"記した需要の和 {rec:R} ＜ 買えた量 {bought:R}");
            Assert.True(rec > bought + 1, $"届かない残り X が記されていない（{rec:R}・{bought:R}）");
        }
        finally { Instruments.On = saved; }
    }

    [Fact]
    public void T8_稼ぎ0で蓄えの多いPOPは市場の必要を全て買う()
    {
        var w0 = Head([]);
        int i = Judged(w0.R)[0]; double m = MarketNeed(w0.R, i);
        var (r, sc, _, n) = Head([(i, 100.0 * m, 0.0, 0.0)]);
        Assert.Equal(m, Q(sc, i, n).Sum(), 9);
    }

    [Fact]
    public void T9_流れで混ぜる_同じ手元の額で稼ぎ0の籠は安い側()
    {
        var w0 = Head([]);
        var js = Judged(w0.R); int a = js[0], z = js[1];
        double ma = MarketNeed(w0.R, a), mz = MarketNeed(w0.R, z);
        var (r, sc, _, n) = Head([(a, 1.0 * ma, 1.0 * ma, 0.0), (z, 1.0 * mz, 0.0, 0.0)]);
        double Unit(int i, double m) { var q = Q(sc, i, n); double c = 0; for (int j = 0; j < Foods.Length; j++) c += q[j] * Px[j]; return c / q.Sum(); }
        double ua = Unit(a, ma), uz = Unit(z, mz);
        Assert.True(ua > uz + 0.05, $"稼ぎのある POP の籠の単価 {ua:R} ≦ 稼ぎ 0 の POP {uz:R}");
    }

    [Fact]
    public void T10_自給の値_自給9割のPOPは同じL割るMで肉が少ない()
    {
        var w0 = Head([]);
        var js = Judged(w0.R); int a = js[0], z = js[1];
        double ma = 1.10 * w0.R.Pops[a].Size * 0.1, mz = 1.10 * w0.R.Pops[z].Size;
        var (r, sc, _, n) = Head([(a, 3.0 * ma, 3.0 * ma, 0.9), (z, 3.0 * mz, 3.0 * mz, 0.0)]);
        double MeatShare(int i) { var q = Q(sc, i, n); double mt = 0; for (int j = 0; j < Foods.Length; j++) if (Meat[j]) mt += q[j]; return mt / q.Sum(); }
        double sa = MeatShare(a), sz = MeatShare(z);
        Assert.True(sa < 0.8 * sz, $"自給 9 割の肉の割合 {sa:R} が自給 0 の {sz:R} の 0.8 倍以上");
    }

    [Fact]
    public void T11_手元の額に届かない籠は手元の額で必要を全て買う_値段の順の入れ替えで連続()
    {
        var w0 = Head([]);
        int i = Judged(w0.R)[0]; double m = MarketNeed(w0.R, i), b = 0.6 * m;   // b≧M×p_min（0.5）・P＝0.6 の籠は 0.6 を超える
        var (_, sc, _, n) = Head([(i, b, b, 0.0)]);
        var q = Q(sc, i, n); double cost = 0; for (int j = 0; j < Foods.Length; j++) cost += q[j] * Px[j];
        Assert.True(Math.Abs(cost - b) <= 1e-9 * b, $"籠の費用 {cost:R} ≠ 手元の額 {b:R}");
        Assert.True(q.Sum() >= m * (1 - 1e-4), $"欲しい量の和 {q.Sum():R} ＜ 市場の必要 {m:R}");   // ニュートン法 4 回の残りの差（κ で縮めた分）は約 4e−6＝許し 1e−4（比例で縮めるだけなら約 0.7 倍＝赤・事前登録の追記 1）
        // ジャガイモ（0.6）を米の値で跨ぐ
        var lo = (double[])Px.Clone(); var hi = (double[])Px.Clone(); lo[1] = 0.6 - 1e-7; hi[1] = 0.6 + 1e-7;
        var ql = Q(Head([(i, b, b, 0.0)], lo).Sc, i, n); var qh = Q(Head([(i, b, b, 0.0)], hi).Sc, i, n);
        for (int j = 0; j < Foods.Length; j++) Assert.True(Math.Abs(ql[j] - qh[j]) <= 1e-4 * m, $"財 {j}：{ql[j]:R}→{qh[j]:R}");
    }

    [Fact]
    public void T16_計算量の台帳_食の混ざりは市場の必要のあるPOPと籠の財の積()
    {
        var w0 = Head([]);
        var js = Judged(w0.R);
        var (r, _, cost, n) = Head([(js[0], 1.0, 1.0, 0.0), (js[1], 1.0, 1.0, 0.0)]);
        long expect = r.Pops.Count(p => p.Size > 0 && p.SubsistenceShare < 1) * 8L;   // 籠＝食の 8 財（缶詰を含む・試験は発見の門を 1 に置く）
        Assert.Equal(8, n);
        Assert.Equal(expect, cost[CostLedger.FoodMixPopGoods]);
        Assert.True(expect > 0);
    }

    [Fact]
    public void T17_買い占めは主食の格の財だけ_肉3財には掛けない()
    {
        var w0 = Head([]);
        int i = Judged(w0.R)[0]; double m = MarketNeed(w0.R, i);
        var (_, s0, _, n) = Head([(i, 100.0 * m, 100.0 * m, 0.0)], panic: 0.0);
        var (_, s1, _, _) = Head([(i, 100.0 * m, 100.0 * m, 0.0)], panic: 0.5);
        var q0 = Q(s0, i, n); var q1 = Q(s1, i, n);
        for (int j = 0; j < Foods.Length; j++)
        {
            double expect = Meat[j] ? q0[j] : q0[j] * 1.5;   // 不足 1：1＋0.5×(1−0.75)×4＝1.5（主食の格だけ）
            Assert.True(Math.Abs(q1[j] - expect) <= 1e-9 * Math.Max(1e-12, expect), $"財 {j}：{q1[j]:R}／期待 {expect:R}");
        }
        Assert.True(q0[5] > 0 && q0[0] > 0, "対照：肉とパンの欲しい量が正");
    }

    [Fact]
    public void T18_必要がEps以下の層も含めて記した需要の和は市場の必要の和を超えない()
    {
        // (1944) c275ff：1 か月を回す。人数のごく小さい層（主食の必要 e×人数が Eps＝1e−9 以下）が 1 回目に買った量も残り R から引かれ、2 回目に同じ量をもう一度記さない。
        // 盤面：英の開幕・食の 8 財の作り手を除き在庫は野菜だけ少し（2 回目に届かない残りが立つ）・買い占めの重み 0（許しは ΣM だけ）・全ての層の人数を小さく（和の丸めが超えより十分小さい）。
        bool saved = Instruments.On; Instruments.On = false;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            var r = w.Region;
            w.Coef.PanicBuyWeight = 0;
            foreach (var id in Foods) { r.Markets[id].Stock = 0; r.Producers.RemoveAll(s => s.GoodId == id); }
            int tiny = Judged(r)[0];
            foreach (var p in r.Pops) { p.Size = p.Size > 0 ? 1e-6 : 0; p.SetSavings(1e6); }
            r.Pops[tiny].Size = 1e-10;   // 主食の必要 e×人数 ≦ 0.55×1e−10＜Eps
            r.Markets[Catalog.VegetableId].Stock = 2e-6;   // 必要の和より少ない（2 回目に届かない残り）・小さい層も配り率で少し買う
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            var sc = ScratchF.GetValue(null)!;
            double rec = (double)ScratchT.GetField("F2HhRec")!.GetValue(sc)!, mt = (double)ScratchT.GetField("F2MTot")!.GetValue(sc)!;
            var fm = F<double[]>(sc, "F2M"); double sumM = 0, handM = 0; for (int i = 0; i < r.Pops.Count; i++) { sumM += fm[i]; handM += HandM(r, sc, i); }
            double handRec = HandRec(r, sc);   // (1944) 反証役の中：許しも記した量も試験の手で数える（エンジンの作業欄 F2MTot・F2HhRec は対照だけ）
            double bought = 0; foreach (var id in Foods) if (r.Markets[id].PopBought is { } pb) bought += pb.Sum();
            double mTiny = HandM(r, sc, tiny);
            Assert.True(mTiny > 0 && mTiny < 1e-9, $"対照：小さい層の市場の必要 {mTiny:R}（0 より大きく Eps より小さい）");
            Assert.True(Math.Abs(handM - sumM) <= 1e-12 * sumM, $"対照：手の式の ΣM {handM:R}＝エンジンの ΣM {sumM:R}");
            Assert.True(Math.Abs(handRec - rec) <= 1e-12 * Math.Max(rec, 1e-300), $"対照：手の数えの記した和 {handRec:R}＝エンジンの数え {rec:R}");
            Assert.Equal(sumM, mt, 15);   // 対照：買い占めの重み 0＝許しは ΣM だけ
            Assert.True(bought > 0 && handRec > bought * 1.5, $"対照：1 回目に買い、2 回目に届かない残りを記した（記した {handRec:R}・買えた {bought:R}）");
            Assert.True(handRec <= handM * (1 + 1e-12), $"記した需要の和 {handRec:R} ＞ 市場の必要の和 {handM:R}（超え {(handRec - handM) / handM:R}）");
        }
        finally { Instruments.On = saved; }
    }

    [Fact]
    public void T19_買い占めで必要を超えて買った分は許しの内()
    {
        // (1944) c275ff：籠を野菜 1 財にした品薄の 1 か月（目標在庫に対し在庫がごく少ない＝買い占めの倍 1.5 近く・在庫は買い占めの分まで足りる）。
        // 層は野菜を必要の約 1.5 倍買う＝記した需要の和は ΣM を超えるが、許し（ΣM＋買い占めの分）の内。許しから買い占めの分を外すと赤（突然変異 MU3）。
        bool saved = Instruments.On; Instruments.On = false;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            var r = w.Region;
            w.Coef.PanicBuyWeight = 0.5;
            foreach (var g in r.Goods) if (g.Nutrition > 0 && g.Id != Catalog.VegetableId) g.BaseNeed = 0;   // 籠は野菜だけ
            foreach (var id in Foods) { r.Markets[id].Stock = 0; r.Producers.RemoveAll(s => s.GoodId == id); }
            foreach (var p in r.Pops) { p.Size = p.Size > 0 ? 1e-6 : 0; p.SetSavings(1e6); }
            r.Markets[Catalog.VegetableId].TargetStock = 1e9; r.Markets[Catalog.VegetableId].Stock = 1.0;   // 不足の度合い 1−1e−9 の近く（月の初めの傷みで在庫が少し減っても）＝倍 1＋0.5×(不足−0.75)×4 は 1.5 の 1e−9 の内
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            var sc = ScratchF.GetValue(null)!;
            double rec = (double)ScratchT.GetField("F2HhRec")!.GetValue(sc)!, mt = (double)ScratchT.GetField("F2MTot")!.GetValue(sc)!;
            var fm = F<double[]>(sc, "F2M"); double sumM = 0, handM = 0; for (int i = 0; i < r.Pops.Count; i++) { sumM += fm[i]; handM += HandM(r, sc, i); }
            // (1944) 反証役の中：許し（ΣM＋買い占めの分）と記した量を試験の手で数える（エンジンの作業欄 F2MTot・F2HhRec は対照だけ）。
            double pan = 1.0 + 0.5 * (1.0 - 0.75) * 4.0;   // 手の式の倍の上の端（不足≦1・重み 0.5）＝1.5（予算は十分＝籠の量は M のまま・置いた不足は 1 の 1e−9 の内）
            double handRec = HandRec(r, sc), allow = handM * pan;
            Assert.True(handM > 0, "対照：市場の必要の和が正");
            Assert.True(Math.Abs(handM - sumM) <= 1e-12 * sumM, $"対照：手の式の ΣM {handM:R}＝エンジンの ΣM {sumM:R}");
            Assert.True(Math.Abs(handRec - rec) <= 1e-12 * rec, $"対照：手の数えの記した和 {handRec:R}＝エンジンの数え {rec:R}");
            Assert.True(handRec > handM * 1.4, $"対照：買い占めで必要を超えて買った（記した {handRec:R}・ΣM {handM:R}）");
            Assert.True(handRec <= allow * (1 + 1e-12), $"記した需要の和 {handRec:R} ＞ ΣM＋買い占めの分（手の式）{allow:R}（エンジンの許し {mt:R}）");
        }
        finally { Instruments.On = saved; }
    }

    [Fact]
    public void T20_計器の自分の数えは手の式と一致し記す行の崩れで鳴る()
    {
        // (1959) c279dr：T18 と同じ盤面を計器 on で 1 か月回す。計器 f2_s の自分の数え（F2SelfCount＝Market.LastDemand−家計の外の需要・許し＝ΣM×買い占めの倍の上の端）が
        // 試験の手の式（HandRec・HandM）に一致し、基線の盤面では dblSelfN・dblSelfExcess が 0。食の財の LastDemand（totalDemand の行の結果）を 2 倍に崩すと数えが超えを返す＝エンジンの F2HhRec・F2MTot は読まない。
        bool saved = Instruments.On; Instruments.On = true;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            var r = w.Region;
            w.Coef.PanicBuyWeight = 0;
            foreach (var id in Foods) { r.Markets[id].Stock = 0; r.Producers.RemoveAll(s => s.GoodId == id); }
            foreach (var p in r.Pops) { p.Size = p.Size > 0 ? 1e-6 : 0; p.SetSavings(1e6); }
            r.Markets[Catalog.VegetableId].Stock = 2e-6;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            var sc = ScratchF.GetValue(null)!;
            var acc = Instruments.F2Of(w)!;
            double handM = 0; for (int i = 0; i < r.Pops.Count; i++) handM += HandM(r, sc, i);
            double handRec = HandRec(r, sc);
            var (rec, allow) = Instruments.F2SelfCount(r, acc.SelfPanMax, sc);
            Assert.True(handRec > 0 && handM > 0, "対照：記した量・必要が正");
            Assert.True(Math.Abs(rec - handRec) <= 1e-12 * handRec, $"計器の記した量 {rec:R}＝手の式 {handRec:R}");
            Assert.True(Math.Abs(allow - handM) <= 1e-12 * handM, $"計器の許し {allow:R}＝手の式 {handM:R}（買い占めの重み 0＝倍 1）");
            Assert.True(acc.SelfN == 0 && acc.SelfExc == 0, $"基線の盤面では鳴らない（SelfN {acc.SelfN}・SelfExc {acc.SelfExc:R}・エンジンの数え DblRealN {acc.DblRealN}）");   // 基線の盤面では鳴らない
            foreach (var id in Foods) r.Markets[id].LastDemand *= 2.0;   // totalDemand の記す行だけが崩れた形
            var (rec2, allow2) = Instruments.F2SelfCount(r, acc.SelfPanMax, sc);
            Assert.True(rec2 > allow2 * (1 + 1e-6), $"崩れた盤面で数えが超えを返す（記した {rec2:R}・許し {allow2:R}）");
            // (1963) c280t20：F2Tail を通した数え（F2Self の呼びと閾値）＝計器の側の配線が壊れると鳴らない
            Assert.True(acc.SelfPanMax == 1.0, $"重み 0 の盤面の買い占めの倍の上の端は 1（{acc.SelfPanMax:R}）");
            double n0 = acc.SelfN;
            Instruments.F2Tail(w, r, null);
            Assert.True(acc.SelfN == n0 + 1, $"崩れた盤面で F2Tail を通すと SelfN が 1 増える（前 {n0:R}・後 {acc.SelfN:R}）");
            Assert.True(acc.SelfExc > 0, $"超えた量が正（{acc.SelfExc:R}）");
        }
        finally { Instruments.On = saved; }
    }

    [Fact]
    public void T21_計器の買い占めの倍の上の端は品薄の盤面で手の式と一致する()
    {
        // (1963) c280t20：目標在庫 1e9 の主食の格の財を、野菜の不足 0.95（倍 1.4）・パンの不足 0.8（倍 1.1）・他は不足 0.4（買い占め無し）に置いて 1 か月回す。
        // 計器 f2_s の SelfPanMax（F2Head が自分で Stock・TargetStock・PanicBuyWeight から数える）が手の式の最大（1.4）に一致。1e9 に固定すると赤（突然変異 c）。
        bool saved = Instruments.On; Instruments.On = true;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            var r = w.Region;
            w.Coef.PanicBuyWeight = 0.5;
            foreach (var id in Foods) r.Producers.RemoveAll(s => s.GoodId == id);
            foreach (var p in r.Pops) { p.Size = p.Size > 0 ? 1e-6 : 0; p.SetSavings(1e6); }
            foreach (var g in r.Goods)
            {
                if (g.Tier != GoodTier.Staple || g.Id >= r.Markets.Length) continue;
                var m = r.Markets[g.Id]; m.TargetStock = 1e9;
                m.Stock = g.Id == Catalog.VegetableId ? 0.05e9 : g.Id == Catalog.BreadId ? 0.2e9 : 0.6e9;
            }
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            var acc = Instruments.F2Of(w)!;
            double hand = 1.0; int panicN = 0;
            foreach (var g in r.Goods)
            {
                if (g.Tier != GoodTier.Staple || g.Id >= r.Markets.Length) continue;
                var m = r.Markets[g.Id]; double sc = 1.0 - Math.Min(1.0, Math.Max(0, m.Stock) / m.TargetStock);
                if (sc > 0.75) { panicN++; hand = Math.Max(hand, 1.0 + w.Coef.PanicBuyWeight * (sc - 0.75) * 4.0); }
            }
            Assert.True(panicN == 2, $"対照：買い占めが掛かる主食の財は野菜とパンの 2 財（{panicN}）");
            Assert.True(Math.Abs(hand - 1.4) <= 0.05, $"対照：手の式の最大 {hand:R}≒1.4（不足 0.95・月の傷みで少し上がる）");
            Assert.True(Math.Abs(acc.SelfPanMax - hand) <= 1e-9 * hand, $"計器の買い占めの倍の上の端 {acc.SelfPanMax:R}＝手の式 {hand:R}");
        }
        finally { Instruments.On = saved; }
    }
}
