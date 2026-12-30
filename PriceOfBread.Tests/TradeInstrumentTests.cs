using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1003) 線 c92tg：貿易の計器 C1 <c>nationgood_s</c>・C2 <c>tradeskip_s</c>（読むだけ）の番人。事前登録 measurements/m1003_20261110_prereg_tg.txt [3]。
/// G1＝C1 の越境の額（国×財）が World.ImportsByGood・ExportsByGood（エンジンの別の欄・四半期の末＝最後の清算 1 回分）と合う（計器の蓄えは TradeDeal の引数から積む＝同じ欄を読んでいない）。
/// G2＝C2 の行の結果の排他（rows＝4 つの結果の和・rowScan＝3 つの和・Σrows＝エンジンの台帳 Cost[ClearingRows] の増分）。G3＝xPairs の和・R2 の 4 区分の和。
/// G4＝crossImportQty×priceMeanGold と crossImportValue が 10 倍以内。T4＝関税 0 の盤面で R2a（関税を抜けば通る）＝0・関税 &gt;0 の盤面で &gt;0（正の対照）。T5＝計器を切ると蓄えが作られない。
/// 何もしない計器は 0 で緑になる＝全ての門に〈正の行が 1 つ以上ある〉対照を置く。
/// </summary>
[Collection("Instruments")]
public class TradeInstrumentTests
{
    private static MultiNationSim Make(bool still = false, ulong seed = 1789UL) => new([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], seed, still ? null : _ => new UtilityAgent());   // still＝AI を置かない（関税を盤面で固定する試験）
    private const ulong Seed = 1789UL;

    private sealed class Tab
    {
        public string[] H = []; public List<string[]> R = [];
        public int I(string n) { int i = Array.IndexOf(H, n); Assert.True(i >= 0, "列が無い " + n); return i; }
        public double D(string[] r, string n) { var s = r[I(n)]; return s == "nan" ? double.NaN : double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
        public string S(string[] r, string n) => r[I(n)];
    }
    private static Tab Read(string dir, string kind, ulong seed = Seed)
    {
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"{kind}_s{seed}.tsv"));
        return new Tab { H = lines[0].Split('\t'), R = lines.Skip(1).Select(l => l.Split('\t')).ToList() };
    }

    /// <summary>quarters 四半期回す（q%4==3 の四半期の終わりごとに afterQuarterEnd）。年ごとに調べる（NgEveryYears＝1）。</summary>
    private static (string dir, MultiNationSim sim, Action restore) Run(int quarters, Action<MultiNationSim>? before = null, Action<MultiNationSim, int>? afterStep = null, bool instrumentsOn = true, bool still = false, int every = 1, ulong seed = Seed)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_tg_" + Guid.NewGuid().ToString("N"));
        if (instrumentsOn) Instruments.Configure(dir, "*"); else Instruments.Configure(null, null);
        int every0 = Instruments.NgEveryYears; Instruments.NgEveryYears = every;
        var sim = Make(still, seed);
        foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
        sim.DiplomacyFrozen = true;
        before?.Invoke(sim);
        if (instrumentsOn) Instruments.Phase(sim, seed, "open");
        sim.StartWarmup();
        if (instrumentsOn) Instruments.Phase(sim, seed, "warm");
        before?.Invoke(sim);
        try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); afterStep?.Invoke(sim, q); if (instrumentsOn) Instruments.Quarter(sim, seed, q); before?.Invoke(sim); } }
        finally { if (instrumentsOn) Instruments.Close(sim); }
        return (dir, sim, () => { Instruments.NgEveryYears = every0; Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } });
    }

    private static void Near(double expect, double actual, double rel, string what) => Assert.True(Math.Abs(expect - actual) <= rel * Math.Max(1.0, Math.Abs(expect)), $"{what}：期待 {expect}・実際 {actual}");

    /// <summary>G1：国×財の越境の額が、四半期の末の World.ImportsByGood・ExportsByGood（別の欄）と合う。全ての年・全ての国・全ての財（1e-9）。国内を混ぜる・運賃を落とす・計器を書かないは赤。</summary>
    [Fact]
    public void G1_越境の額はエンジンの輸入と輸出の欄と財ごとに合う()
    {
        var engine = new Dictionary<(int year, string nation, string good), (double imp, double exp)>();
        var (dir, sim, restore) = Run(24, afterStep: (s, q) =>
        {
            if (q % 4 != 3) return;
            foreach (var n in s.Nations)
            {
                var w = n.World; string nm = Instruments.NameOf(w);
                for (int g = 0; g < Catalog.Goods.Length; g++)
                    engine[(w.Year, nm, Catalog.Goods[g].Name)] = (w.ImportsByGood is { } ig && g < ig.Length ? ig[g] : 0, w.ExportsByGood is { } eg && g < eg.Length ? eg[g] : 0);
            }
        });
        try
        {
            var t = Read(dir, "nationgood");
            int rowsCmp = 0; double posImp = 0, posExp = 0; var yearsPos = new HashSet<string>();
            foreach (var r in t.R)
            {
                var key = (int.Parse(t.S(r, "year")), t.S(r, "nation"), t.S(r, "good"));
                Assert.True(engine.TryGetValue(key, out var e), $"エンジンの欄に無い行 {key}");
                double ci = t.D(r, "crossImportValue"), ce = t.D(r, "crossExportValue");
                Near(e.imp, ci, 1e-9, $"輸入 {key}"); Near(e.exp, ce, 1e-9, $"輸出 {key}");
                rowsCmp++; posImp += e.imp; posExp += e.exp; if (e.imp > 0 || e.exp > 0) yearsPos.Add(key.Item1.ToString());
            }
            Assert.True(rowsCmp >= 4 * Catalog.Goods.Length * 5, "行が少ない（年ごとの行が出ていない）");
            Assert.True(posImp > 0 && posExp > 0, "対照：エンジンの輸出入が 0＝この盤面は越境の成約を起こしていない");
            Assert.True(yearsPos.Count >= 3, "対照：越境のある年が 3 年以上ある");
        }
        finally { restore(); }
    }

    /// <summary>G2・G3：tradeskip_s の行の結果の排他と和・台帳との突き合わせ。</summary>
    [Fact]
    public void G2G3_成約0の理由の和は走査した行の数とエンジンの台帳に合う()
    {
        var (dir, sim, restore) = Run(24, every: 2);   // 2 年おき＝C2 の標本の四半期が C1 とずれていると年の印の集合が合わない
        try
        {
            var t = Read(dir, "tradeskip");
            var byYear = new Dictionary<string, (double rows, double ledger)>(); double scan = 0, wedge = 0, cross = 0, noDeal = 0, dealtCross = 0;
            foreach (var r in t.R)
            {
                string y = t.S(r, "year"), nat = t.S(r, "nation"), good = t.S(r, "good");
                double rowsLedger = t.D(r, "rowsLedger"), rows = t.D(r, "rows");
                if (nat == "ALL") { if (good == "ALL") { var c = byYear.GetValueOrDefault(y); byYear[y] = (c.rows, c.ledger + rowsLedger); } continue; }
                // G2：行の結果は排他で全てを数える
                Near(rows, t.D(r, "rowIdle") + t.D(r, "rowNoNeed") + t.D(r, "rowBudget0") + t.D(r, "rowScan"), 0, "行の結果の和");
                Near(t.D(r, "rowScan"), t.D(r, "rowDealtCross") + t.D(r, "rowDealtDomOnly") + t.D(r, "rowNoDeal"), 0, "走査した行の内訳");
                // G3：越境の売り手の最初の門・R2 の区分
                Near(t.D(r, "xPairs"), t.D(r, "xSoldOut") + t.D(r, "xCap") + t.D(r, "xWedge") + t.D(r, "xPass"), 0, "越境の売り手の和");
                Near(t.D(r, "xWedge"), t.D(r, "xWedgeA") + t.D(r, "xWedgeB") + t.D(r, "xWedgeC") + t.D(r, "xWedgeD"), 0, "R2 の区分の和");
                double bins = 0; for (int b = 0; b < 10; b++) bins += t.D(r, "ratioBin" + b);
                Assert.True(bins <= t.D(r, "xPairs") + 1e-9, "値段の比の度数は越境の売り手の数を超えない");
                var cc = byYear.GetValueOrDefault(y); byYear[y] = (cc.rows + rows, cc.ledger);
                scan += t.D(r, "rowScan"); wedge += t.D(r, "xWedge"); cross += t.D(r, "xPairs"); noDeal += t.D(r, "rowNoDeal"); dealtCross += t.D(r, "rowDealtCross");
            }
            Assert.True(byYear.Count >= 3, "対照：調べた年が 3 年以上ある");
            // C1 と C2 は同じ四半期を読む：年の集合が合う（ident の最初の読みで C2 の年の印が 1 年ずれていた＝World.Year は四半期の末で進む・結果を見た後に足した番人）
            var ngYears = Read(dir, "nationgood").R.Select(r => r[0]).ToHashSet();
            Assert.True(byYear.Keys.ToHashSet().SetEquals(ngYears) && ngYears.Count >= 2 && ngYears.All(y => int.Parse(y) % 2 == 0), "tradeskip の年の集合が nationgood の年と違う（四半期のずれ）");
            foreach (var (y, v) in byYear) { Assert.True(v.ledger > 0, "台帳が 0＝対照が空 " + y); Near(v.ledger, v.rows, 0, "Σ行の数＝エンジンの台帳 " + y); }
            Assert.True(scan > 0 && wedge > 0 && cross > 0 && noDeal > 0 && dealtCross > 0, $"対照：走査 {scan}・楔 {wedge}・越境の売り手 {cross}・成約なし {noDeal}・越境の成約 {dealtCross}");
        }
        finally { restore(); }
    }

    /// <summary>G4：越境の単価の単位の取り違えを拾う（量の代わりに額・運賃を足さない・値段を金建てにしない）。行ごとの 10 倍以内の割合は軌道で散る（基準でも 52 種のうち 1 種だけが 7 割）＝門にせず出力の行へ。
    /// 門は構成から成り立つ物と、財の基準の値段（Catalog.RefPrices・goods.json 由来＝計器と別の出所）との比だけ。</summary>
    // 〔履歴〕(1525) c170vd・(1530) c171vd・(1714) c211f2 で種を 3 度選び直した（1789→1795→1793）。(1722) c214g4 で物差しを替え、種は 1793 のまま選び直さない（measurements/m1722_20261209_prereg_g4.txt）。
    private const ulong G4Seed = 1793UL;
    [Fact]
    public void G4_越境の単価は単位を取り違えていない()
    {
        var eng = new Dictionary<string, double>();
        var (dir, sim, restore) = Run(24, before: G4Fx, afterStep: (s, q) => G4Snap(s, q, eng), seed: G4Seed);
        try { G4Check(Read(dir, "nationgood", G4Seed), line => testOut?.WriteLine(line), eng); }
        finally { restore(); }
    }

    /// <summary>盤面に為替の違いを置く（開幕の世界は全ての国で FxRate＝1＝金建ての換算を外しても同じ表になる）：2 番目の国の為替を 0.6 に毎四半期置く。</summary>
    private static void G4Fx(MultiNationSim s) { s.Nations[1].World.ExchangeRate = 0.6; }
    /// <summary>最後の四半期の末（表を書く直前）のエンジンの値：財ごとに Σ国（州の値段の平均×FxRate）。</summary>
    private static void G4Snap(MultiNationSim s, int q, Dictionary<string, double> eng)
    {
        if (q != 23) return;
        for (int gi = 0; gi < Catalog.Goods.Length; gi++)
        {
            double e = 0;
            foreach (var nn in s.Nations) { double sm = 0; int c = 0; foreach (var rg in nn.World.Regions) if (gi < rg.Markets.Length) { sm += rg.Markets[gi].Price; c++; } if (c > 0) e += sm / c * nn.World.FxRate; }
            eng[Catalog.Goods[gi].Name] = e;
        }
    }
    private readonly Xunit.Abstractions.ITestOutputHelper? testOut;
    public TradeInstrumentTests(Xunit.Abstractions.ITestOutputHelper o) { testOut = o; }

    private static void G4Check(Tab t, Action<string> record, Dictionary<string, double> engPrice)
    {
        var ids = new Dictionary<string, int>(); for (int g = 0; g < Catalog.Goods.Length; g++) ids[Catalog.Goods[g].Name] = g;
        var rowRatio = new List<double>(); var pmRef = new List<double>(); var goods = new HashSet<string>();
        var agg = new Dictionary<(string, string), (double imp, double exp, double impV, double expV, double qp, double q)>();
        foreach (var r in t.R)
        {
            string good = t.S(r, "good"); double p = t.D(r, "priceMeanGold"), qi = t.D(r, "crossImportQty"), qe = t.D(r, "crossExportQty"), vi = t.D(r, "crossImportValue");
            if (p > 0 && p < 1e300) pmRef.Add(p / Catalog.RefPrices[ids[good]]);
            if (qi > 0 && vi > 0 && p > 0) { rowRatio.Add(qi * p / vi); goods.Add(good); }
            var k = (t.S(r, "year"), good); var c = agg.GetValueOrDefault(k);
            bool px = qe > 0 && p > 0;
            agg[k] = (c.imp + qi, c.exp + qe, c.impV + vi, c.expV + t.D(r, "crossExportValue"), c.qp + (px ? qe * p : 0), c.q + (px ? qe : 0));
        }
        rowRatio.Sort(); pmRef.Sort(); int n = rowRatio.Count;
        Assert.True(goods.Count >= 30, "対照：正の行の財が 30 以上ある（" + goods.Count + "）");
        Assert.True(n >= 80, "対照：正の行が 80 以上ある（" + n + "）");
        record($"G4 記録：行 {n}・量×平均の値段÷額の中央値 {rowRatio[n / 2]:G4}・10 倍以内の割合 {rowRatio.Count(x => x > 0.1 && x < 10) / (double)n:F3}（門にしない）");
        // (1) 量の保存と CIF≧FOB（年×財）・運賃の分だけ全体で CIF＞FOB（輸入の額に運賃を足し忘れると等しくなる）
        Assert.True(agg.Values.Count(v => v.exp > 0) >= 10, "対照：越境のある年×財が 10 以上ある");
        double sumI = 0, sumE = 0;
        foreach (var (k, v) in agg) { Near(v.exp, v.imp, 1e-9, "量の保存 " + k); Assert.True(v.impV >= v.expV * (1 - 1e-9), "輸入の額（CIF）は輸出の額（FOB）以上 " + k); sumI += v.impV; sumE += v.expV; }
        Assert.True(sumI > sumE * 1.01, $"運賃の分だけ CIF が FOB を上回る（CIF {sumI}・FOB {sumE}）");
        // (2) 平均の値段÷財の基準の値段（別の出所）の中央値は記録だけ（今の世界の帯を門にしない・作者 2026-11-16 ①）。換算の取り違えは (2b) が為替 0.6 の盤面で拾う
        Assert.True(pmRef.Count >= 100, "対照：値段の行が 100 以上ある");
        record($"G4 記録：平均の値段÷基準の値段の中央値 {pmRef[pmRef.Count / 2]:G4}（門にしない）");
        // (2b) 最後の年の平均の値段は、エンジンの州の値段の平均×FxRate（金建て）と財ごとの国の和で合う（為替が 1 の国だけでは換算の抜けが見えない＝G4Fx）
        string lastYear = t.R.Max(r => int.Parse(t.S(r, "year"))).ToString(); int checkedGoods = 0;
        foreach (var gname in goods)
        {
            double tab = 0;
            foreach (var r in t.R) if (t.S(r, "year") == lastYear && t.S(r, "good") == gname) { double pv = t.D(r, "priceMeanGold"); if (!double.IsNaN(pv)) tab += pv; }
            Near(engPrice[gname], tab, 1e-9, "平均の値段の国の和 " + gname); checkedGoods++;
        }
        Assert.True(checkedGoods >= 30, "対照：換算を確かめた財が 30 以上ある（" + checkedGoods + "）");
        // (3) 行の比の中央値は 10 倍の線の内（史実の桁の線）
        Assert.True(rowRatio[n / 2] > 0.1 && rowRatio[n / 2] < 10, "量×平均の値段÷額の中央値 " + rowRatio[n / 2]);
        // (4) 越境の単価（輸出の額÷量）は財ごとの値段の水準に従う＝年×財の対数どうしの相関が正（量の代わりに額を積むと単価が全て 1 で相関 0）
        var xs = new List<double>(); var ys = new List<double>();
        foreach (var v in agg.Values) if (v.exp > 0 && v.expV > 0 && v.q > 0) { xs.Add(Math.Log(v.expV / v.exp)); ys.Add(Math.Log(v.qp / v.q)); }
        Assert.True(xs.Count >= 30, "対照：単価の年×財が 30 以上ある（" + xs.Count + "）");
        double mx = xs.Average(), my = ys.Average(), sxy = 0, sxx = 0, syy = 0;
        for (int i = 0; i < xs.Count; i++) { sxy += (xs[i] - mx) * (ys[i] - my); sxx += (xs[i] - mx) * (xs[i] - mx); syy += (ys[i] - my) * (ys[i] - my); }
        double cor = sxx > 1e-12 && syy > 1e-12 ? sxy / Math.Sqrt(sxx * syy) : 0.0;
        record($"G4 記録：単価と平均の値段の対数の相関 {cor:F3}");
        Assert.True(cor > 0.2, "単価と平均の値段の対数の相関 " + cor);
    }

    /// <summary>T4：R2 の 4 区分の判定を合成の盤面で直接測る（実盤の関税は毎四半期の政策が動かす＝0 に固定できない）。関税 0（duty＝0）では R2a＝0（関税を抜いても何も変わらない）・
    /// 関税 &gt;0 では R2a が正（対照＝a の判定が関税を見ている）。B（運賃を抜けば通る）・C（両方抜いて通る）・D（両方抜いても通らない）も 1 件ずつ数える（期待値は不等式から手で作る）。</summary>
    [Fact]
    public void T4_関税0の盤面では関税を抜けば通る区分が0で関税を掛けると正になる()
    {
        // 状態 0＝買い手（国 0）・状態 1〜4＝売り手（国 1）。lp＝1.0。
        var tr = new (int nation, Region r, double lat, double lon, double landKm, int pool, bool linked, double ownLat, double ownLon, bool seaOk)[5];
        for (int i = 0; i < 5; i++) tr[i] = (i == 0 ? 0 : 1, null!, 0, 0, 0, i < 2 ? i : i + 1, true, 0, 0, true);   // 海の残りの番号＝州ごとに別に置く（2＝国の数は、凍った港の番号なので空ける）
        Instruments.TsAcc Board(double[] prices, double baseMul, double duty, out double[] left, out double[] cap)
        {
            var a = new Instruments.TsAcc { Nn = 2, Gc = 1, C = new int[2 * 1 * (int)Instruments.TsCol.Count], NoSell = new int[1] };
            a.GoodBegin(prices.Length); for (int i = 0; i < prices.Length; i++) a.AddSeller(i + 1, prices[i]);
            left = Enumerable.Repeat(1.0, prices.Length).ToArray(); cap = Enumerable.Repeat(1.0, 6).ToArray();
            a.Row(0, 0); a.Scan(tr, 0, 1.0, left, cap, baseMul, duty /* wedge＝duty（(1823) 売買方針の楔を消した）*/, duty); a.End(0);
            return a;
        }
        int Get(Instruments.TsAcc a, Instruments.TsCol c) => a.At(0, 0, c);
        // 関税 0.3・運賃の倍率 1.05：0.9→A（0.9×1.35≧1・0.9×1.05＜1）・0.95→A・0.98→C（関税を抜いても 1.029≧1・運賃を抜くと 1.274≧1・両方抜くと 0.98＜1）・1.1→D
        var tax = Board([0.9, 0.95, 0.98, 1.1], 1.05, 0.3, out _, out _);
        Assert.Equal(4, Get(tax, Instruments.TsCol.XWedge));
        Assert.Equal(2, Get(tax, Instruments.TsCol.WA)); Assert.Equal(0, Get(tax, Instruments.TsCol.WB)); Assert.Equal(1, Get(tax, Instruments.TsCol.WC)); Assert.Equal(1, Get(tax, Instruments.TsCol.WD));
        // 運賃の倍率 1.5・関税 0.05：0.8→B（関税を抜いても 0.8×1.5＝1.2≧1・運賃を抜くと 0.8×1.05＝0.84＜1）
        var frt = Board([0.8], 1.5, 0.05, out _, out _);
        Assert.Equal(1, Get(frt, Instruments.TsCol.XWedge)); Assert.Equal(1, Get(frt, Instruments.TsCol.WB)); Assert.Equal(0, Get(frt, Instruments.TsCol.WA));
        // 関税 0：同じ売り手でも A は 0（楔で飛ばす売り手は運賃だけのせい）。1.5 倍の運賃で 0.8→B・0.98→D？（1.5×0.98＝1.47≧1・運賃を抜くと 0.98＜1 なので B）
        var zero = Board([0.8, 0.98, 1.1], 1.5, 0.0, out _, out _);
        Assert.Equal(3, Get(zero, Instruments.TsCol.XWedge)); Assert.Equal(0, Get(zero, Instruments.TsCol.WA));
        Assert.Equal(2, Get(zero, Instruments.TsCol.WB)); Assert.Equal(1, Get(zero, Instruments.TsCol.WD));
    }

    /// <summary>T5：計器を切っている間は蓄えが作られず表も書かれない（呼び口が 1 命令も走らない）。</summary>
    [Fact]
    public void T5_計器を切ると蓄えは作られない()
    {
        var (dir, sim, restore) = Run(8, instrumentsOn: false);
        try
        {
            Assert.Null(Instruments.NgSnapshot(sim.Market));
            Assert.Null(Instruments.TsSnapshot(sim.Market));
            Assert.False(System.IO.File.Exists(System.IO.Path.Combine(dir, $"nationgood_s{Seed}.tsv")));
        }
        finally { restore(); }
    }

    // ---------------------------------------------------------------- (1008) 線 c93tq：貿易の段0 の本体の計器（事前登録 measurements/m1008_20261110_prereg_tq.txt [3]）
    private static Instruments.TsAcc Board2(double[] tarEff, double cornPen, double duty, double baseMul, double[] prices, double[]? capLeft = null, double lp = 1.0)
    {
        var tr = new (int nation, Region r, double lat, double lon, double landKm, int pool, bool linked, double ownLat, double ownLon, bool seaOk)[5];
        for (int i = 0; i < 5; i++) tr[i] = (i == 0 ? 0 : 1, null!, 0, 0, 0, i < 2 ? i : i + 1, true, 0, 0, true);
        var a = new Instruments.TsAcc { Nn = 2, Gc = 1, C = new int[2 * (int)Instruments.TsCol.Count], NoSell = new int[1], D = new double[6], TarEff = tarEff };
        a.GoodBegin(prices.Length); for (int i = 0; i < prices.Length; i++) a.AddSeller(i + 1, prices[i]);
        var left = Enumerable.Repeat(1.0, prices.Length).ToArray(); var cap = capLeft ?? Enumerable.Repeat(1.0, 6).ToArray();
        a.Row(0, 0); a.Scan(tr, 0, lp, left, cap, baseMul, duty, duty, cornPen); a.End(0);
        return a;
    }
    private static int Gt(Instruments.TsAcc a, Instruments.TsCol c) => a.At(0, 0, c);

    /// <summary>G5：関税の分＋穀物法の分＝duty。合成の盤面（穀物法 0・関税 0・両方）と実盤の全ての走査した行。xWedgeA の 3 分けの和＝xWedgeA。</summary>
    [Fact]
    public void G5_関税の分と穀物法の分の和はdutyに合う()
    {
        var none = Board2([0.4, 0], 0.0, 0.4, 1.05, [0.8]);   // 穀物法なし
        Assert.Equal(0.0, none.D[2]); Near(none.D[0], none.D[1], 1e-12, "穀物法なし");
        var zero = Board2([0.0, 0], 0.4, 0.4, 1.05, [0.8]);   // 関税 0（穀物法だけ）
        Assert.Equal(0.0, zero.D[1]); Near(zero.D[0], zero.D[2], 1e-12, "関税 0");
        var both = Board2([0.3, 0], 0.1, 0.4, 1.05, [0.8, 0.95]);
        Near(both.D[0], both.D[1] + both.D[2], 1e-12, "両方"); Assert.True(both.D[1] > 0 && both.D[2] > 0, "対照：両方が正");
        Assert.Equal(1, Gt(both, Instruments.TsCol.WAT)); Assert.Equal(1, Gt(both, Instruments.TsCol.WAB)); Assert.Equal(0, Gt(both, Instruments.TsCol.WAC));   // 0.8＝関税を抜けば通る・0.95＝どちらか一方では通らない
        var corn = Board2([0.1, 0], 0.3, 0.4, 1.05, [0.8]);
        Assert.Equal(1, Gt(corn, Instruments.TsCol.WAC));
        // 実盤：穀物法を全面にした国が主食を輸入しようとする行で、行ごとに和が合う
        var (dir, sim, restore) = Run(16, before: s => { foreach (var n in s.Nations) n.World.CornLaws = ReformLevel.Full; });
        try
        {
            var t = Read(dir, "tradeskip"); int cmp = 0; double cornPos = 0, tarPos = 0, wa = 0;
            foreach (var r in t.R)
            {
                if (t.S(r, "nation") == "ALL") continue;
                double d = t.D(r, "dutyMean"), dt = t.D(r, "dutyTariffMean"), dc = t.D(r, "dutyCornMean");
                Near(d, dt + dc, 1e-12, "行の duty の和");
                Near(t.D(r, "xWedgeA"), t.D(r, "xWedgeAT") + t.D(r, "xWedgeAC") + t.D(r, "xWedgeAB"), 0, "xWedgeA の 3 分け");
                if (t.D(r, "rowScan") > 0) cmp++; cornPos += dc; tarPos += dt; wa += t.D(r, "xWedgeA");
            }
            Assert.True(cmp > 50 && cornPos > 0 && tarPos > 0 && wa > 0, $"対照：走査した行 {cmp}・穀物法の平均の和 {cornPos}・関税 {tarPos}・xWedgeA {wa}");
        }
        finally { restore(); }
    }

    /// <summary>G6：国ごとに Σ財(関税の払い＋穀物法の払い)＝World.LastTariffRevenuePerClearing（四半期の末の最後の清算 1 回分・エンジンの別の欄）。tar＜0 の国は輸出補助が同じ欄から引かれるので除く。</summary>
    [Fact]
    public void G6_越境の払いの内訳の和はエンジンの関税収入に合う()
    {
        int compared = 0; double sumCorn = 0, sumTar = 0;
        var (dir, sim, restore) = Run(16, before: s => { foreach (var n in s.Nations) n.World.CornLaws = ReformLevel.Full; }, afterStep: (s, q) =>
        {
            var sn = Instruments.NgDutySnapshot(s.Market); if (sn is null) return;
            for (int i = 0; i < s.Nations.Count; i++)
            {
                if (!(sn.Value.Tar[i] >= 0)) continue;
                double c = 0, tt = 0;
                for (int g = 0; g < sn.Value.Gc; g++) { tt += sn.Value.DutyT[i * sn.Value.Gc + g]; c += sn.Value.DutyC[i * sn.Value.Gc + g]; }
                Near(s.Nations[i].World.LastTariffRevenuePerClearing, tt + c, 1e-9, $"国 {i} 四半期 {q}");
                compared++; sumCorn += c; sumTar += tt;
            }
        });
        try { Assert.True(compared >= 3 && sumCorn > 0 && sumTar > 0, $"対照：比べた国×四半期 {compared}・穀物法の払い {sumCorn}・関税の払い {sumTar}"); }
        finally { restore(); }
    }

    /// <summary>G7：最初の門ごとの度数の和＝旧の ratioBin（全行・全 k）・全ての門の度数＋ratioNaN＝xPairs。</summary>
    [Fact]
    public void G7_門ごとの値段の比の度数は旧の度数と件数に合う()
    {
        var (dir, sim, restore) = Run(16, before: s => { foreach (var n in s.Nations) { n.World.CornLaws = ReformLevel.Full; n.World.ShipCapacity *= 0.3; } });
        try
        {
            var t = Read(dir, "tradeskip"); int rows = 0; double cap = 0, wedge = 0;
            foreach (var r in t.R)
            {
                if (t.S(r, "nation") == "ALL") continue;
                double all = 0, gSold = 0, gCap = 0, gWedge = 0, gPass = 0;
                for (int k = 0; k < 10; k++)
                {
                    double a1 = t.D(r, "xSoldBin" + k), a2 = t.D(r, "xCapBin" + k), a3 = t.D(r, "xWedgeBin" + k), a4 = t.D(r, "xPassBin" + k);
                    Near(t.D(r, "ratioBin" + k), a1 + a2 + a3 + a4, 0, "度数 k=" + k); all += a1 + a2 + a3 + a4;
                    gSold += a1; gCap += a2; gWedge += a3; gPass += a4;
                }
                Near(t.D(r, "xPairs"), all + t.D(r, "ratioNaN"), 0, "度数の総和＋NaN＝xPairs");
                Assert.True(gSold <= t.D(r, "xSoldOut") && gCap <= t.D(r, "xCap") && gWedge <= t.D(r, "xWedge") && gPass <= t.D(r, "xPass"), "門ごとの度数は門の件数を超えない");
                if (t.D(r, "ratioNaN") == 0) { Near(t.D(r, "xCap"), gCap, 0, "xCap の度数の和"); Near(t.D(r, "xWedge"), gWedge, 0, "xWedge の度数の和"); Near(t.D(r, "xPass"), gPass, 0, "xPass の度数の和"); }
                rows++; cap += t.D(r, "xCap"); wedge += t.D(r, "xWedge");
            }
            Assert.True(rows > 50 && cap > 0 && wedge > 0, $"対照：行 {rows}・xCap {cap}・xWedge {wedge}");
        }
        finally { restore(); }
    }

    /// <summary>G8（条約港）：tarEff＝Clamp(tariffNow×treatyScale, TariffFloor, 1)。英の港州に外国の持分を置いた盤面で treatyScale＜1・tarEff＜tariffNow の行がある。</summary>
    [Fact]
    public void G8_実効の関税は条約港の目減りを含む()
    {
        bool done = false;
        var (dir, sim, restore) = Run(12, before: s =>
        {
            if (done) return; done = true;
            foreach (var r in s.Nations[2].World.Regions) if (r.IsPort) Politics.AddForeignShare(r, "テスト国", 0.5);
        });
        try
        {
            var t = Read(dir, "tradeskip"); int cmp = 0, cut = 0;
            foreach (var r in t.R)
            {
                if (t.S(r, "nation") == "ALL") continue;
                double now = t.D(r, "tariffNow"), sc = t.D(r, "treatyScale"), eff = t.D(r, "tarEff");
                Near(Math.Clamp(now * sc, -0.25, 1), eff, 1e-12, "tarEff");
                cmp++; if (sc < 1 - 1e-6 && now > 0.01 && eff < now - 1e-9) cut++;
            }
            Assert.True(cmp > 50 && cut > 0, $"対照：行 {cmp}・条約港で目減りした行 {cut}");
        }
        finally { restore(); }
    }

    /// <summary>G8（床）：関税を床より下へ置いた国の tarEff＝TariffFloor。</summary>
    [Fact]
    public void G8_実効の関税は床で止まる()
    {
        var (dir, sim, restore) = Run(12, before: s => { s.Nations[1].World.Tariff = -0.9; });
        try
        {
            var t = Read(dir, "tradeskip"); int bound = 0, cmp = 0;
            foreach (var r in t.R)
            {
                if (t.S(r, "nation") == "ALL") continue;
                double now = t.D(r, "tariffNow"), sc = t.D(r, "treatyScale"), eff = t.D(r, "tarEff");
                Near(Math.Clamp(now * sc, -0.25, 1), eff, 1e-12, "tarEff"); cmp++;
                if (now * sc <= -0.25 + 1e-12) { bound++; Near(-0.25, eff, 1e-12, "床"); }
            }
            Assert.True(cmp > 50 && bound > 0, $"対照：行 {cmp}・床に当たった行 {bound}");
        }
        finally { restore(); }
    }

    /// <summary>G9：門の順（容量→楔）。両端の国の船がどちらも 0 の売り手は楔にも落ちる値段でも xCap に数える（楔→容量の順に替えると xWedge になる）。</summary>
    [Fact]
    public void G9_門の順は容量が楔より先()
    {
        var capZero = new double[] { 0, 0, -1, 1, 1, 1 };   // 買い手と、最初の売り手（状態 1）の国の船が 0。次の売り手の国には在る（−1 は凍った港の番号）
        var a = Board2([0.4, 0], 0.1, 0.4, 1.05, [0.8, 0.8], capZero);   // 0.8×(1.05＋0.4)＝1.16≧1＝楔でも落ちる
        Assert.Equal(1, Gt(a, Instruments.TsCol.XCap)); Assert.Equal(1, Gt(a, Instruments.TsCol.XWedge));
        Assert.Equal(1, a.C[(int)Instruments.TsCol.GBin0 + 10 + 2]);   // xCapBin の 0.8÷1.0（境 0.8 以上 0.9 未満＝k=2）
    }
}
