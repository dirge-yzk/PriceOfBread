using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(504) 線 fd：食料の台帳を栄養の和へ（旗 StapleLedgerSum・HarvestShortfallToMarket は c201fc で焼き込み＝旗 0 の盤面を固定していた番人は、計器の OldMet・Carry と手の算術へ移した）の番人。事前登録 measurements/fd504_20261023_prereg.txt の T0〜T5。
/// 期待は実装の式を呼ばず、試験の側に書き下した手の算術（主食 5 財の必要量 0.55・0.20・0.25・0.06・0.04〔goods.json〕と値段比から、相対価格の冪・配り直しの係数・満たせた量を組む）。
/// 盤面は英国の開幕（単一の州）に在庫・値段・貯蓄を置いた 1 か月。自給率 0 の POP（非農民）は手の算術と突き合わせ、自給率 0.7 の農民は保存と向きだけを見る。
/// 計器 FdDiag（静的な旗 <see cref="Instruments.On"/> を触る）を使う試験があるので`Instruments` 収集で直列に回す。</summary>
[Collection("Instruments")]
public class FoodLedgerTests
{
    static readonly int[] Staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly double[] E = [0.55, 0.20, 0.25, 0.06, 0.04];   // goods.json の主食 5 財の基礎の必要量（literal）

    /// <summary>1 か月だけ消費を回す。ratio＝値段÷参照価格・stock＝在庫（null＝1e9 で十分）・harvest＝州の収穫係数・計器を点けるか。</summary>
    static (World W, Region R) Month(Action<Coefficients> coef, double[]? ratio = null, double[]? stock = null, double harvest = 1.0, bool ins = false, Action<Region>? setup = null)
    {
        bool saved = Instruments.On;
        Instruments.On = ins;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            coef(w.Coef);
            var r = w.Region;
            r.ArableLand = 1e9; r.HarvestFactor = harvest; r.WeatherBandFactor = 1.0;
            foreach (var p in r.Pops) p.SetSavings(1e12);
            for (int i = 0; i < Staples.Length; i++)
            {
                int g = Staples[i];
                r.Markets[g].Price = (ratio?[i] ?? 1.0) * Catalog.RefPrices[g];
                r.Markets[g].Stock = stock?[i] ?? 1e9;
                if (stock is not null && stock[i] == 0) r.Producers.RemoveAll(s => s.GoodId == g);   // 在庫 0 の財は産出も 0（作り手を外す）＝買えない財の盤面
            }
            setup?.Invoke(r);
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return (w, r);
        }
        finally { Instruments.On = saved; }
    }

    // 値段比：パンが 10 倍（高い）・野菜が 0.1 倍（安い）・他は参照価格。幾何平均は 1。パンの在庫は 0（買えない）。
    static readonly double[] Ratio = [10, 1, 0.1, 1, 1];
    static readonly double[] Stock = [0, 1e9, 1e9, 1e9, 1e9];

    [Fact]
    public void 前提_係数は番人の手の算術が置いた値()
    {
        var c = new Coefficients();
        Assert.Equal(1.4, c.PriceFactorMax);   // (1939) 下の留めは係数ごと消した（主食の手の算術は留めを読まない）
        for (int i = 0; i < 5; i++) Assert.Equal(E[i], Catalog.Goods[Staples[i]].BaseNeed);
    }

    [Fact]
    public void T1_全ての主食が満たされたPOPには台帳が丸めの1ulpを足さない()
    {
        // 値段＝参照価格・在庫は十分・貯蓄は十分＝全員が全ての主食を満たす盤面（農民は自給率 0.7＝足し算の丸めで過分と不足が 1 ulp ずつ出る）。
        // 農民の人口は、自給＋買えた量が必要量から財ごとに逆向きに 1 ulp ずれる値（766.1368727868479 で パン・トウモロコシ=+1ulp・ジャガイモ=−1ulp〔Python の倍精度で確かめた〕）。
        //   丸めの許容が無いと過分と不足が 1 ulp ずつ立って台帳が 1 ulp を足す（突然変異 m7）＝計器の Carry（台帳が足した量の和）が 0 でなくなる。
        void Noisy(Region r) { foreach (var p in r.Pops) if (p.ClassId == PopClass.Peasant) p.Size = 766.1368727868479; }   // (2104) c315ss 農家の層＝農民（割合の基準の欄は消えた）
        var (_, r) = Month(c => { }, setup: Noisy, ins: true);
        var d = Instruments.FdDiagOf(r);
        Assert.NotNull(d);
        int fed = 0, farmers = 0;
        foreach (var p in r.Pops)
        {
            if (!(p.FoodNeed > 1e-9)) continue;
            Assert.True(Math.Abs(p.FoodMet - p.FoodNeed) <= 1e-9 * p.FoodNeed, $"前提：{p.ClassName} が満たされていない {p.FoodMet}/{p.FoodNeed}");
            fed++; if (p.SubsistenceShare > 0) farmers++;
        }
        Assert.True(fed >= 8 && farmers >= 1, $"前提が崩れた：満たされた POP {fed}・農民 {farmers}");
        Assert.Equal(0.0, d!.Carry);   // 台帳は何も足さない（丸めの 1 ulp も）
    }

    [Fact]
    public void T4_凶作で市場の主食の需要が増え_豊作で減り_平年では旧の式と変わらない()
    {
        (double Market, double Old, double Extra) Run(double harvest)
        {
            var (_, r) = Month(c => { }, harvest: harvest, ins: true);
            double old = r.Pops.Sum(p => p.Size * E.Sum() * (1.0 - p.SubsistenceShare));   // 独立に組んだ旧の式（自給率だけ・収穫係数なし）
            double extra = r.Pops.Sum(p => p.Size * E.Sum() * p.SubsistenceShare);
            return (Instruments.FdDiagOf(r)?.MarketNeed ?? double.NaN, old, extra);
        }
        var bad = Run(0.7); var normal = Run(1.0); var good = Run(1.3);
        Assert.True(bad.Market > bad.Old * 1.04, $"凶作で市場の需要が増えない {bad.Market} vs {bad.Old}");
        Assert.Equal(normal.Old, normal.Market, 9);   // 平年は旧の式と同じ
        // (2104) c315ss 自給を先に（台帳 A114）：豊作でも必要より多くは食べない（ĥ＝min(h,1)）＝市場の需要は平年と同じ・余りは売る道で市場の供給へ（旧＝自給の増え分だけ需要が減る）
        Assert.True(good.Extra > 0, "前提：自給のある層がいない");
        Assert.Equal(good.Old, good.Market, 9);
        // 凶作の増え方の手の算術：Σ Size×E×自給率×(1−0.7) だけ増える
        Assert.Equal(bad.Old + bad.Extra * 0.3, bad.Market, 9);
    }

    [Fact]
    public void 不変条件_充足は台帳の前以上で必要量を超えない()
    {
        // 台帳が実際に足す盤面：パンと米が 100 倍で在庫わずか・野菜とジャガイモとトウモロコシが 0.01 倍で在庫十分＋農民＋凶作。
        //   過分（安い財を買い過ぎ）と不足（高い財が買えない）が同じ POP に立つ＝台帳が足す。Ratio の盤面や米の在庫 0 の盤面は ua の後は足す量が 0 で、突然変異（台帳の符号・過分の取り方）が通ってしまう（c263fi の探索）。
        //   台帳が足す量は盤面によって 0 になりうる（ua の後）ので Carry>0 は要求しない。
        double[] ratio = [100, 100, 0.01, 0.01, 0.01];
        double[] stock = [1, 1, 1e9, 1e9, 1e9];
        var (_, b) = Month(c => { }, ratio, stock, harvest: 0.8, ins: true);
        var d = Instruments.FdDiagOf(b);
        Assert.NotNull(d);
        int checkedPops = 0;
        foreach (var p in b.Pops)
        {
            Assert.True(double.IsFinite(p.FoodMet), $"{p.ClassName} 充足が有限でない {p.FoodMet}");
            Assert.True(p.FoodMet <= p.FoodNeed * (1 + 1e-9) + 1e-12, $"{p.ClassName} 充足が必要量を超えた {p.FoodMet}/{p.FoodNeed}");
            checkedPops++;
        }
        Assert.True(checkedPops >= 8, $"前提：調べた POP が少ない {checkedPops}");
        Assert.True(d!.StapleNeed > 0 && d.PopK > 0, "前提：盤面に主食の必要がある");
        double metSum = b.Pops.Sum(p => p.FoodMet);
        Assert.True(metSum >= d.OldMet - 1e-9 * d.StapleNeed, $"台帳の後の充足が台帳の前を下回った {metSum} < {d.OldMet}");   // 台帳は充足を下げない（足すだけ）
        Assert.Equal(0.0, d.OverNeedPopK);   // 計器の観測（FoodMet が必要量を超えた POP の人口）も 0
    }

    [Fact]
    public void 計器を点けなければ蓄えを書かない()
    {
        var (_, r) = Month(c => { }, Ratio, Stock, ins: false);
        var d = Instruments.FdDiagOf(r);
        Assert.True(d is null || !d.Written);
    }

    // ---- T0 ラチェット（事前登録 [5]）：FoodMet への書き手の行数。基点の 3 行（月初のゼロ化・主食の足し込み・動物性タンパクの足し込み）に ①の締めの 1 行を足した 4 行。増えたら赤。
    private static string SimCoreDir([CallerFilePath] string self = "")
        => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(self))!, "PriceOfBread.SimCore");

    [Fact]
    public void T0_ラチェット_FoodMetの書き手は増えない()
    {
        var rx = new Regex(@"\bFoodMet\s*(\+=|-=|\*=|/=|=(?![=>]))");
        int n = 0;
        foreach (var f in InstrumentsPlacementTests.TopAndInstruments(SimCoreDir()))
            foreach (var line in File.ReadLines(f))
            {
                int c = line.IndexOf("//", StringComparison.Ordinal);
                if (rx.IsMatch(c >= 0 ? line[..c] : line)) n++;
            }
        Assert.True(n <= 2, $"FoodMet の書き手が増えた {n} > 2（増やすなら基準値の更新を宣言する）");
        Assert.True(n >= 2, $"FoodMet の書き手が減った {n} < 2（①の締めを消したなら基準値を下げる）");
    }
}
