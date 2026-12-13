using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(1714) c211f2 食の 2 段の段 1（旗 StapleTwoTier）の機構の試験 T1〜T7。事前登録 measurements/m1714_20261208_prereg_f2.txt。
/// 盤面は英国の開幕の首都の州（単一の州）に、主食 5 財の値・在庫・POP の貯蓄を置いた 1 か月（EconomyStep.Run）。商人の取り分と専売を 0 にした＝買い値は m.Price。
/// 期待はエンジンの関数を呼ばず、試験の側に書き下した手の算術（主食 5 財の必要量 0.55・0.20・0.25・0.06・0.04〔goods.json〕と試験が置いた値）。
/// 判定するのは自給率 0・投資家でない・生産者の持ち主でない POP（予算が主食の前に他へ引かれない）。計器の静的な旗を触る試験があるので Instruments 収集で直列に回す。</summary>
[Collection("Instruments")]
public class StapleTwoTierTests
{
    readonly ITestOutputHelper _out;
    public StapleTwoTierTests(ITestOutputHelper o) => _out = o;

    static readonly int[] Staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly double[] E = [0.55, 0.20, 0.25, 0.06, 0.04];   // goods.json の主食 5 財の基礎の必要量（literal）
    static readonly double[] Px = [2.0, 1.5, 0.5, 0.6, 0.7];        // 試験が置く値（パンが最も高く野菜が最も安い）
    const double NeedSum = 1.10;

    static bool Judged(Region r, int i)
    {
        var p = r.Pops[i];
        if (!(p.Size > 1e-6) || p.SubsistenceBasis > 0 || i == r.InvestorPopIndex) return false;
        foreach (var s in r.Producers) if (s.OwnerPopIndex == i) return false;
        return true;
    }

    /// <summary>手の算術：自給率 0 の POP の 1 人あたりの好む食の費用・安い食の費用（avail＝在庫のある財）。</summary>
    static (double CPref, double CMin, double PMin) Costs(bool[] avail)
    {
        double cPref = 0, pMin = double.PositiveInfinity;
        for (int i = 0; i < 5; i++) { cPref += E[i] * Px[i]; if (avail[i] && Px[i] < pMin) pMin = Px[i]; }
        return (cPref, NeedSum * pMin, pMin);
    }

    /// <summary>1 か月だけ消費を回す。flag＝StapleTwoTier・stock＝在庫（0 の財は作り手も外す）・budgetPerHead＝判定する POP の 1 人あたりの貯蓄（他の POP は 1e12）。</summary>
    static (World W, Region R, double[] B) Month(double flag, double[] stock, double budgetPerHead, Action<Coefficients>? coef = null, NationConfig? nation = null, INationAgent? agent = null, bool ins = false, Action<Region>? board = null)
    {
        bool saved = Instruments.On;
        Instruments.On = ins;
        try
        {
            var w = new Simulation((nation ?? NationConfig.Britain()).ToScenario(41), agent ?? new NullAgent()).World;
            w.Coef.StapleTwoTier = flag; w.Coef.MerchantMargin = 0; w.Coef.GuildRentPremium = 0;
            coef?.Invoke(w.Coef);
            var r = w.Region;
            r.ArableLand = 1e9; r.HarvestFactor = 1.0; r.WeatherBandFactor = 1.0; r.StateMonopolyMargins = null;
            for (int i = 0; i < 5; i++)
            {
                int g = Staples[i];
                r.Markets[g].Price = Px[i];
                r.Markets[g].Stock = stock[i];
                if (stock[i] == 0) r.Producers.RemoveAll(s => s.GoodId == g);   // 在庫 0 の財は産出も 0（作り手を外す）
            }
            board?.Invoke(r);
            var b = new double[r.Pops.Count];
            for (int i = 0; i < r.Pops.Count; i++) { b[i] = Judged(r, i) ? budgetPerHead * r.Pops[i].Size : 1e12; r.Pops[i].SetSavings(b[i]); r.Pops[i].EarnedPerMonth = new MoneyPerMonth(b[i]); }
            // (1838) c249hl ㉜ の改め：λ は月の流れ B_λ＝min(B, 前の月の稼ぎ＋B×r)（EconomyStep.StapleLamBudget）で解く＝この盤面は前の月の稼ぎを B と同じに置く＝B_λ＝B。
            //   下の試験の λ と予算の式（B で解く）は新の規則の式のまま成り立つ。稼ぎの行を外すと B_λ＜B で λ が下がり T2・T7・T9・T13・T14 ほかが赤（フルスイートの 2 回目で確かめた）。
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return (w, r, b);
        }
        finally { Instruments.On = saved; }
    }

    static readonly double[] Plenty = [1e9, 1e9, 1e9, 1e9, 1e9];
    static readonly double[] NoBread = [0, 1e9, 1e9, 1e9, 1e9];

    static void Rel(double expect, double actual, double tol, string what)
        => Assert.True(Math.Abs(expect - actual) <= tol * Math.Max(1e-12, Math.Abs(expect)), $"{what}：期待 {expect:R}／実際 {actual:R}");

    [Fact]
    public void T1_好む食の財が在庫0でも同じ月に安い主食で買い直し予算が足りれば満たされる_旗0は半分()
    {
        var (cPref, _, _) = Costs([false, true, true, true, true]);
        double head = cPref * (1 + 1e-9);   // λ＝1（予算は好む食の費用をわずかに超える）
        var (_, r, _) = Month(1, NoBread, head);
        var (_, r0, _) = Month(0, NoBread, head);
        int n = 0;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            n++;
            Rel(1.0, r.Pops[i].FoodFill, 1e-9, $"旗 1 の {r.Pops[i].ClassName} の FoodFill");
            Assert.True(r0.Pops[i].FoodFill < 0.9, $"旗 0 の {r0.Pops[i].ClassName} の FoodFill {r0.Pops[i].FoodFill} が 0.9 以上＝旗 0 で門が落ちない");
        }
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
    }

    [Fact]
    public void T2_予算が安い食の費用と好む食の費用の間なら満たされ予算を使い切る_旗0は飢える()
    {
        var (cPref, cMin, _) = Costs([true, true, true, true, true]);
        double head = 0.5 * (cPref + cMin);
        var (_, r, b) = Month(1, Plenty, head);
        var (_, r0, _) = Month(0, Plenty, head);
        int n = 0;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            n++;
            var p = r.Pops[i];
            Rel(1.0, p.FoodFill, 1e-9, $"旗 1 の {p.ClassName} の FoodFill");
            Assert.True(Math.Abs(p.RemainingBudget) <= 1e-9 * b[i], $"旗 1 の {p.ClassName} の残りの予算 {p.RemainingBudget} が 0 でない（B {b[i]}）");
            Assert.True(r0.Pops[i].FoodFill < 1 - 1e-3, $"旗 0 の {r0.Pops[i].ClassName} の FoodFill {r0.Pops[i].FoodFill} が満たされた＝旗 0 で門が落ちない");
        }
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
    }

    /// <summary>(1714) 追記 3（反証の中 1・記録の試験＝門ではない）：最も安い野菜の在庫を〈全て足りる時に売れた野菜の量−2 回目の不足の和の半分〉に置く（野菜の作り手は外す）。
    /// 予算は安い食の費用と好む食の費用の中点（λ＝0.5）。安い食の費用 C_min は在庫の量を見ないので、予算≧C_min でも満たされない分が出うる＝その大きさを出す。Assert は対照（野菜が尽きた・在庫≧0・件数）だけ。</summary>
    [Fact]
    public void T8_記録_最も安い財の在庫が2回目の不足の半分しか無い時の予算が安い食の費用以上のPOPの充足()
    {
        var (cPref, cMin, _) = Costs([true, true, true, true, true]);
        double head = 0.5 * (cPref + cMin);
        int veg = Catalog.VegetableId;
        Action<Region> noVegMaker = rg => rg.Producers.RemoveAll(s => s.GoodId == veg);
        var (_, rf, _) = Month(1, Plenty, head, board: noVegMaker);
        double rSum = 0;
        for (int i = 0; i < rf.Pops.Count; i++) if (Judged(rf, i)) rSum += 0.5 * NeedSum * rf.Pops[i].Size;   // λ＝0.5 → R＝(1−λ)×M（自給率 0 の POP）
        double x = rf.Markets[veg].LastSold - 0.5 * rSum;
        Assert.True(rSum > 0 && x > 0, $"盤面が立たない（R の和 {rSum}・野菜の在庫 {x}）");
        var (w, r, b) = Month(1, [1e9, 1e9, x, 1e9, 1e9], head, board: noVegMaker, ins: true);
        Assert.True(r.Markets[veg].Stock <= 1e-6 * x, $"対照：野菜が尽きない（残り {r.Markets[veg].Stock}・置いた {x}）");
        foreach (int g in Staples) Assert.True(r.Markets[g].Stock >= 0, $"財 {g} の在庫が負 {r.Markets[g].Stock}");
        int n = 0; double fMin = double.PositiveInfinity, fSum = 0, spent = 0, bSum = 0, judgedUnmet = 0;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            n++;
            var p = r.Pops[i];
            fMin = Math.Min(fMin, p.FoodFill); fSum += p.FoodFill; spent += b[i] - p.RemainingBudget; bSum += b[i];
            judgedUnmet += Math.Max(0, p.FoodNeed - p.FoodMet);
            _out.WriteLine($"{p.ClassName}：FoodFill {p.FoodFill:G6}・使った金÷予算 {(b[i] - p.RemainingBudget) / b[i]:G6}");
        }
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        // 計器 f2_s の追記 3 の列（unmetAboveMinQty）：判定した POP は手の算術で予算≧安い食の費用（中点）＝その不足は全て〈予算≧安い食の費用〉の側に入る。不足の全体を超えない。
        var a = Instruments.F2Of(w);
        Assert.True(judgedUnmet > 0, $"対照：判定した POP に不足が無い＝この盤面の記録が立たない（{judgedUnmet}）");
        Assert.True(a is not null && a.UnmetAboveMin >= judgedUnmet * (1 - 1e-9) && a.UnmetAboveMin <= a.Unmet * (1 + 1e-9),
            $"計器の不足の列が合わない：予算≧安い食の費用の分 {a?.UnmetAboveMin}・不足の全体 {a?.Unmet}・判定した POP の不足 {judgedUnmet}");
        _out.WriteLine($"記録：判定した POP {n}・FoodFill の最小 {fMin:G6}・平均 {fSum / n:G6}・使った金÷予算 {spent / bSum:G6}（R の和 {rSum:G6}・野菜の在庫 {x:G6}）");
    }

    [Fact]
    public void T3_予算が安い食の費用に届かなければ安い食だけを予算の分だけ買う()
    {
        var (_, cMin, pMin) = Costs([true, true, true, true, true]);
        double head = 0.5 * cMin;
        var (_, r, b) = Month(1, Plenty, head);
        var (_, r0, _) = Month(0, Plenty, head);
        int n = 0;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            n++;
            var p = r.Pops[i];
            double expect = b[i] / pMin / (NeedSum * p.Size);
            Rel(expect, p.FoodFill, 1e-9, $"旗 1 の {p.ClassName} の FoodFill");
            Assert.True(Math.Abs(p.RemainingBudget) <= 1e-9 * b[i], $"旗 1 の {p.ClassName} の残りの予算 {p.RemainingBudget} が 0 でない");
            Assert.True(Math.Abs(r0.Pops[i].FoodFill - expect) > 1e-3 * expect, $"旗 0 の {r0.Pops[i].ClassName} の FoodFill {r0.Pops[i].FoodFill} が旗 1 の式と同じ＝旗 0 で門が落ちない");
        }
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
    }

    [Fact]
    public void T4a_保存_パンの在庫0の首都で1四半期回しても貨幣と財の収支が閉じ在庫は負にならない_2回目が働く()
    {
        bool saved = Instruments.On;
        Instruments.On = true;
        try
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
            var w = sim.World;
            w.Coef.StapleTwoTier = 1;
            w.Region.Markets[Catalog.BreadId].Stock = 0;
            w.Region.Markets[Catalog.BreadId].PrevStock = 0;
            var mc = new MoneyConservation(w);
            sim.Run(1);
            mc.Check(w);
            new GoodsBalance().Check(w);
            foreach (var rr in w.Regions) foreach (var m in rr.Markets) Assert.True(m.Stock >= 0, $"{rr.Name} の在庫が負 {m.Stock}");
            var a = Instruments.F2Of(w);
            Assert.True(a is not null && a.Got2 > 0, $"前提が崩れた：2 回目に買った量が 0（{a?.Got2}）");
            Assert.True(a!.RegionMonths > 0 && double.IsFinite(a.DlnCheap3) && double.IsFinite(a.DlnPref2) && a.CheapSwitches <= a.RegionMonths,
                $"計器 f2_s の追記 3 の列（州×月 {a.RegionMonths}・入れ替わり {a.CheapSwitches}・値の差 {a.DlnPref2}／{a.DlnCheap3}）");
        }
        finally { Instruments.On = saved; }
    }

    [Fact]
    public void T4b_2回目に買いに来た量はLastDemandに入る_最も安い主食の需要の差はパンの市場の必要の和()
    {
        var (_, rNo, _) = Month(1, NoBread, 1e12);
        var (_, rYes, _) = Month(1, Plenty, 1e12);
        double expect = 0; int n = 0;
        foreach (var p in rNo.Pops)
        {
            if (!(p.Size > 1e-6)) continue;
            expect += E[0] * p.Size * Math.Max(0.0, 1.0 - p.SubsistenceShare);   // 収穫の掛け目 1（盤面）
            n++;
        }
        double d = rNo.Markets[Catalog.VegetableId].LastDemand - rYes.Markets[Catalog.VegetableId].LastDemand;
        Rel(expect, d, 1e-9, "野菜の LastDemand の差（2 回目にパンの代わりに買いに来た量）");
        Assert.True(n >= 5 && expect > 0, $"対照が少ない {n}・{expect}");
    }

    [Fact]
    public void T5_揺れ_安い3財の値と売れた量の割合の月の振れは後半が前半以下_旗0と並べる()
    {
        var f1 = Swing(1); var f0 = Swing(0);
        _out.WriteLine($"旗 1：値の振れ 前半 {f1.P1:G6}・後半 {f1.P2:G6}／割合の振れ 前半 {f1.S1:G6}・後半 {f1.S2:G6}");
        _out.WriteLine($"旗 0：値の振れ 前半 {f0.P1:G6}・後半 {f0.P2:G6}／割合の振れ 前半 {f0.S1:G6}・後半 {f0.S2:G6}（記録）");
        _out.WriteLine($"旗 1÷旗 0（記録・追記 3）：値の振れ 前半 {f1.P1 / f0.P1:G4}・後半 {f1.P2 / f0.P2:G4}／割合の振れ 前半 {f1.S1 / f0.S1:G4}・後半 {f1.S2 / f0.S2:G4}");
        Assert.True(f1.P2 <= f1.P1, $"旗 1 の値の振れが後半で減らない（前半 {f1.P1:G6}・後半 {f1.P2:G6}）");
        Assert.True(f1.S2 <= f1.S1, $"旗 1 の売れた量の割合の振れが後半で減らない（前半 {f1.S1:G6}・後半 {f1.S2:G6}）");
    }

    /// <summary>英国の世界（助走 0）を 120 か月回し、首都の州の野菜・ジャガイモ・トウモロコシの月末の値の対数の差の絶対値の平均と、3 財の売れた量の割合の差の絶対値の平均を前半と後半で返す。</summary>
    static (double P1, double P2, double S1, double S2) Swing(double flag)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.World.Coef.StapleTwoTier = flag;
        int[] g3 = [Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
        var lp = new double[121, 3]; var sh = new double[121, 3];
        void Take(int k)
        {
            var r = sim.World.Region; double tot = 0;
            for (int j = 0; j < 3; j++) tot += r.Markets[g3[j]].LastSold;
            for (int j = 0; j < 3; j++) { lp[k, j] = Math.Log(Math.Max(r.Markets[g3[j]].Price, 1e-12)); sh[k, j] = tot > 0 ? r.Markets[g3[j]].LastSold / tot : 0; }
        }
        int month = 0;
        for (int d = 0; month < 121; d++)
        {
            if (d > 0 && d % Calendar.DaysPerMonth == 0) { Take(month); month++; if (month == 121) break; }
            sim.StepDay();
        }
        double P(int a, int b) { double s = 0; int c = 0; for (int k = a + 1; k <= b; k++) for (int j = 0; j < 3; j++) { s += Math.Abs(lp[k, j] - lp[k - 1, j]); c++; } return s / c; }
        double S(int a, int b) { double s = 0; int c = 0; for (int k = a + 1; k <= b; k++) for (int j = 0; j < 3; j++) { s += Math.Abs(sh[k, j] - sh[k - 1, j]); c++; } return s / c; }
        return (P(0, 60), P(60, 120), S(0, 60), S(60, 120));
    }

    [Fact]
    public void T6_旗1は主食で交差の弾力と削りと動物性の道を読まない_旗0の対照は読む()
    {
        var (cPref, cMin, _) = Costs([true, true, true, true, true]);
        double head = 0.5 * (cPref + cMin);
        var (_, a, _) = Month(1, Plenty, head);
        Action<Coefficients>[] vary =
        [
            c => c.CrossElasticity = 0.0,
            c => c.CrossElasticity = 1.2,
            c => { c.PriceFactorMin = 0.9; c.PriceFactorMax = 1.1; },
            c => c.FoodIncludesAnimalProtein = 1.0,
        ];
        foreach (var v in vary)
        {
            var (_, b, _) = Month(1, Plenty, head, v);
            for (int i = 0; i < a.Pops.Count; i++)
            {
                Assert.Equal(a.Pops[i].FoodMet, b.Pops[i].FoodMet);
                Assert.Equal(a.Pops[i].FoodNeed, b.Pops[i].FoodNeed);
            }
            foreach (int g in Staples)
            {
                Assert.Equal(a.Markets[g].LastDemand, b.Markets[g].LastDemand);
                Assert.Equal(a.Markets[g].Stock, b.Markets[g].Stock);
                Assert.Equal(a.Markets[g].LastSold, b.Markets[g].LastSold);
            }
        }
        // 対照：旗 0 では交差の弾力を変えると主食の需要が変わる（読む道がある）
        var (_, z1, _) = Month(0, Plenty, head);
        var (_, z2, _) = Month(0, Plenty, head, c => c.CrossElasticity = 1.2);
        Assert.NotEqual(z1.Markets[Catalog.VegetableId].LastDemand, z2.Markets[Catalog.VegetableId].LastDemand);
    }

    [Fact]
    public void T7_プレイヤーの仏とAIの日で同じ式_予算が間なら満たされ使い切る()
    {
        var (cPref, cMin, _) = Costs([true, true, true, true, true]);
        double head = 0.5 * (cPref + cMin);
        foreach (var (nat, agent) in new (NationConfig, INationAgent)[] { (NationConfig.France(), new NullAgent()), (NationConfig.Japan(), new UtilityAgent()) })
        {
            var (w, r, b) = Month(1, Plenty, head, nation: nat, agent: agent);
            int n = 0;
            for (int i = 0; i < r.Pops.Count; i++)
            {
                if (!Judged(r, i)) continue;
                n++;
                Rel(1.0, r.Pops[i].FoodFill, 1e-9, $"{w.Region.Name} の {r.Pops[i].ClassName} の FoodFill");
                Assert.True(Math.Abs(r.Pops[i].RemainingBudget) <= 1e-9 * b[i], $"{w.Region.Name} の {r.Pops[i].ClassName} の残りの予算 {r.Pops[i].RemainingBudget}");
            }
            Assert.True(n >= 3, $"{w.Region.Name} の判定した POP が少ない {n}");
        }
    }

    // ---- (1718) c213fb 食の 2 段の段 1 の 2 回目（旗 StapleTwoTierStock）。事前登録 measurements/m1718_20261208_prereg_fb.txt。----
    // 期待は試験の側の手の算術（主食の必要量 E・試験が置いた値 Px・試験が置いた在庫）と、試験が回した別の盤面の記帳（計器 f2_s の 2 回目に売れた量・LastSold・LastDemand）から作る。エンジンの関数は呼ばない。

    /// <summary>財の月の傷み（goods.json の WearRatePerMonth＝データ）。消費の前に在庫に掛かる＝置いた在庫×(1−傷み) が頭と 1 回目に見える。</summary>
    static double Wear(Region r, int g) => r.Goods.First(x => x.Id == g).WearRatePerMonth;

    /// <summary>州の市場の必要の和（較正の月の計器 f2_s の marketNeedQty＝計器の自分の式・エンジンの関数を呼ばない）。盤面は Plenty・予算 0・野菜の作り手を外す。</summary>
    static double MarketNeedOf(NationConfig? nation = null, INationAgent? agent = null)
    {
        var (w, _, _) = Month(1, Plenty, 0, c => c.PanicBuyWeight = 0, nation, agent, ins: true, board: rg => rg.Producers.RemoveAll(s => s.GoodId == Catalog.VegetableId));
        return Instruments.F2Of(w)!.MarketNeed;
    }

    static double JudgedSize(Region r)
    {
        double s = 0;
        for (int i = 0; i < r.Pops.Count; i++) if (Judged(r, i)) s += r.Pops[i].Size;
        return s;
    }

    /// <summary>野菜（最も安い 0.5）の頭で見える在庫を vegQty に置き（置く量＝vegQty÷(1−傷み)）、野菜の作り手を外す。ほかの主食は Plenty（次に安いジャガイモ 0.6）。買い占めは 0。</summary>
    static (World W, Region R, double[] B) VegMonth(double stockFlag, double budgetPerHead, double vegQty, bool ins = false)
        => Month(1, Plenty, budgetPerHead, c => { c.StapleTwoTierStock = stockFlag; c.PanicBuyWeight = 0; }, ins: ins,
            board: rg => { rg.Producers.RemoveAll(s => s.GoodId == Catalog.VegetableId); rg.Markets[Catalog.VegetableId].Stock = vegQty / (1 - Wear(rg, Catalog.VegetableId)); });

    /// <summary>T9（門 T1）：野菜の在庫が州の必要の和の半分なら、1 人あたりの安い食の費用＝NeedSum×(半分×0.5＋半分×0.6)。予算をその 1.1 倍に置き、判定する POP のパンの買い（1 回目の好む食だけが買う）から λ を読む。
    /// λ＝(B−C_min)÷(C_pref−C_min) の手の算術と残差 1e-9。旗 0 の C_min＝NeedSum×0.5 では λ が違う＝赤。</summary>
    [Fact]
    public void T9_旗Stock_在庫で詰めた安い食の費用_最も安い財の在庫が必要の和の半分なら半分ずつの段の和()
    {
        var (cPref, _, _) = Costs([true, true, true, true, true]);
        double cMinStock = NeedSum * (0.5 * 0.5 + 0.5 * 0.6);
        double head = 1.1 * cMinStock, half = 0.5 * MarketNeedOf();
        var (_, ra, _) = VegMonth(1, head, half);
        var (_, rz, _) = VegMonth(1, 0, half);
        double lam = (head - cMinStock) / (cPref - cMinStock);
        double expect = lam * E[0] * JudgedSize(ra);
        double got = ra.Markets[Catalog.BreadId].LastSold - rz.Markets[Catalog.BreadId].LastSold;
        Assert.True(JudgedSize(ra) > 0 && lam > 0.01 && lam < 0.99, $"盤面が立たない（判定の人数 {JudgedSize(ra)}・λ {lam}）");
        Rel(expect, got, 1e-9, $"判定した POP のパンの買い（λ＝{lam:G6}）");
    }

    /// <summary>T13（門 T5）：旗 Stock＝0 は (1714) の形のまま＝同じ盤面で C_min＝NeedSum×最安の値 0.5 の λ（T9 の旗 0 の対照）。</summary>
    [Fact]
    public void T13_旗Stock0_今のf2の形_安い食の費用はMかける最安の値_2回目は最も安い財に残りの必要を全て記す()
    {
        var (cPref, cMinOld, _) = Costs([true, true, true, true, true]);
        double head = 1.1 * NeedSum * (0.5 * 0.5 + 0.5 * 0.6), half = 0.5 * MarketNeedOf();
        var (_, ra, _) = VegMonth(0, head, half);
        var (_, rz, _) = VegMonth(0, 0, half);
        double lam = (head - cMinOld) / (cPref - cMinOld);
        double got = ra.Markets[Catalog.BreadId].LastSold - rz.Markets[Catalog.BreadId].LastSold;
        Rel(lam * E[0] * JudgedSize(ra), got, 1e-9, $"旗 0 の判定した POP のパンの買い（λ＝{lam:G6}）");
        var t2 = Share2Board(0, NationConfig.Britain(), new NullAgent());
        Rel(t2.Rc0, t2.D2Veg, 1e-6, "旗 0 の 2 回目の野菜の需要（州の残りの必要を全て記す）");
        Rel(t2.Rc0 - t2.Sold2Veg, t2.D2Pot, 1e-6, "旗 0 の 2 回目のジャガイモの需要（野菜で届かない分を持ち越す）");
    }

    /// <summary>2 回目の配りの盤面：パン・米・トウモロコシの在庫 0（作り手も外す）・野菜とジャガイモの作り手を外す・予算は全て 1e12（λ＝1）・買い占め 0。
    /// 較正の月（野菜とジャガイモの在庫 1e9）で 1 回目に売れた量 p1 と 2 回目の残りの必要の和 Rc0（2 回目に野菜で売れた量）を読み、
    /// 野菜を p1＋0.1×Rc0・ジャガイモを p1＋0.3×Rc0 に置いた月を回す（2 回目の初めの残りの在庫が 1:3・和 0.4×Rc0＜Rc0＝州の全体が足りない）。
    /// 2 回目の需要＝その月の LastDemand−較正の月の 1 回目の需要（LastDemand−2 回目に売れた量）。</summary>
    static (double Rc0, double D2Veg, double D2Pot, double Sold2Veg, double Sold2Pot, double ShVeg, double ShPot, double Rest2Veg, double Rest2Pot) Share2Board(double stockFlag, NationConfig nation, INationAgent agent)
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId;
        Action<Coefficients> cf = c => { c.StapleTwoTierStock = stockFlag; c.PanicBuyWeight = 0; };
        Action<Region> noMaker = rg => rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
        var (wc, rc, _) = Month(1, [0, 0, 1e9, 1e9, 0], 1e12, cf, nation, agent, ins: true, board: noMaker);
        var ac = Instruments.F2Of(wc)!;
        double rc0 = ac.Got2Good[2];
        double p1v = rc.Markets[veg].LastSold - ac.Got2Good[2], p1p = rc.Markets[pot].LastSold - ac.Got2Good[3];
        double d1v = rc.Markets[veg].LastDemand - ac.Got2Good[2], d1p = rc.Markets[pot].LastDemand - ac.Got2Good[3];
        Assert.True(rc0 > 0 && ac.Got2Good[3] == 0, $"較正の月が立たない（2 回目の野菜 {rc0}・ジャガイモ {ac.Got2Good[3]}）");
        double kv = 1 - Wear(rc, veg), kp = 1 - Wear(rc, pot);
        var (w, r, _) = Month(1, [0, 0, (p1v + 0.1 * rc0) / kv, (p1p + 0.3 * rc0) / kp, 0], 1e12, cf, nation, agent, ins: true, board: noMaker);
        var a = Instruments.F2Of(w)!;
        return (rc0, r.Markets[veg].LastDemand - d1v, r.Markets[pot].LastDemand - d1p, a.Got2Good[2], a.Got2Good[3],
            r.Markets[veg].LastShortage, r.Markets[pot].LastShortage, a.Rest2Good[2], a.Rest2Good[3]);
    }

    static void AssertShare2(string where, (double Rc0, double D2Veg, double D2Pot, double Sold2Veg, double Sold2Pot, double ShVeg, double ShPot, double Rest2Veg, double Rest2Pot) t)
    {
        Rel(0.1 * t.Rc0, t.Rest2Veg, 1e-6, $"{where}：対照 2 回目の初めの野菜の残り（置いた 0.1×Rc0）");
        Rel(0.3 * t.Rc0, t.Rest2Pot, 1e-6, $"{where}：対照 2 回目の初めのジャガイモの残り（置いた 0.3×Rc0）");
        // (1734) c218so ㉜ の書き換え（旧：最も安い野菜に残りの必要の全て・ジャガイモは残りの在庫まで・足りない量は野菜だけ）＝旗 StapleTwoTierSpread 1 の規則の式：
        //   届かない残り u（パン・米・トウモロコシの在庫 0＝Rc0−野菜とジャガイモの残りの在庫）を籠の財へ市場の必要の和の割合で記す＝各財の足りない量はその財に記した届かない残り（記した需要−残りの在庫）。
        double u = t.Rc0 - t.Rest2Veg - t.Rest2Pot;
        Rel(t.D2Veg - t.Rest2Veg, t.ShVeg, 1e-6, $"{where}：野菜の足りない量＝野菜に記した届かない残り（2 回目の需要−残りの在庫）");
        Rel(t.D2Pot - t.Rest2Pot, t.ShPot, 1e-6, $"{where}：ジャガイモの足りない量＝ジャガイモに記した届かない残り（2 回目の需要−残りの在庫）");
        Assert.True(t.ShVeg > 1e-6 * u && t.ShPot > 1e-6 * u, $"{where}：届かない残りが野菜とジャガイモの両方に記されない（{t.ShVeg}・{t.ShPot}・u {u}）");
        Assert.True(t.ShVeg + t.ShPot <= u * (1 + 1e-6), $"{where}：2 財の足りない量の和が届かない残りを超えた（同じ飢えを 2 度記した・{t.ShVeg + t.ShPot}・u {u}）");
        Assert.True(t.D2Veg < t.Rc0 - 0.5 * u, $"{where}：最も安い野菜に残りの必要の全てが記された（{t.D2Veg}・Rc0 {t.Rc0}）");
        Rel(t.Rest2Veg + t.Rest2Pot, t.Sold2Veg + t.Sold2Pot, 1e-6, $"{where}：2 回目に売れた量の和が残りの在庫の和（全て買われる）");
    }

    /// <summary>T10（門 T2）：2 回目の初めの残りの在庫が 1:3 で州の全体が足りない盤面。(1734) で旗 StapleTwoTierSpread 1 の規則へ書き換えた：
    /// 届かない残りは籠の財に配って記す（各財の足りない量＝その財に記した届かない残り・和は届かない残り以下・最も安い財に全てを記さない）。2 回目に売れた量の和は残りの在庫の和。
    /// 最も安い財に残りの全てを記す形（旗 Spread 0）は赤。</summary>
    [Fact]
    public void T10_旗Stock_州の全体が足りない時_届かない残りを籠の財に配って記す_売れた量は残りの在庫の和()
        => AssertShare2("英", Share2Board(1, NationConfig.Britain(), new NullAgent()));

    /// <summary>T10b（門 T2 の詰めの側）：野菜の残りが州の残りの必要の 0.2・ジャガイモ 0.3・トウモロコシは十分（州の全体は足りる＝届かない残り 0）。
    /// (1734) で旗 StapleTwoTierSpread 1 の規則へ書き換えた：野菜の 2 回目の需要は残りの在庫 0.2 まで（足りない量 0）、ジャガイモは 0.3（足りない量 0）、トウモロコシは詰めの残り 0.5、売れた量の和は残りの必要。
    /// 最も安い財に残りの必要の全てを記す形（旗 Spread 0＝野菜に 1.0・足りない量 0.8）は赤。</summary>
    [Fact]
    public void T10b_旗Stock_州の全体が足りる時_各財は詰めた量だけ記す_足りない量は0()
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId, mz = Catalog.MaizeId;
        Action<Coefficients> cf = c => { c.StapleTwoTierStock = 1; c.PanicBuyWeight = 0; };
        Action<Region> noMaker = rg => rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
        var (wc, rc, _) = Month(1, [0, 0, 1e9, 1e9, 1e9], 1e12, cf, ins: true, board: noMaker);
        var ac = Instruments.F2Of(wc)!;
        double rc0 = ac.Got2Good[2];
        Assert.True(rc0 > 0 && ac.Got2Good[3] == 0 && ac.Got2Good[4] == 0, $"較正の月が立たない（2 回目の野菜 {rc0}・ジャガイモ {ac.Got2Good[3]}・トウモロコシ {ac.Got2Good[4]}）");
        double p1v = rc.Markets[veg].LastSold - rc0, p1p = rc.Markets[pot].LastSold;
        double d1v = rc.Markets[veg].LastDemand - rc0, d1p = rc.Markets[pot].LastDemand, d1m = rc.Markets[mz].LastDemand;
        var (w, r, _) = Month(1, [0, 0, (p1v + 0.2 * rc0) / (1 - Wear(rc, veg)), (p1p + 0.3 * rc0) / (1 - Wear(rc, pot)), 1e9], 1e12, cf, ins: true, board: noMaker);
        var a = Instruments.F2Of(w)!;
        Rel(0.2 * rc0, a.Rest2Good[2], 1e-6, "対照 2 回目の初めの野菜の残り（置いた 0.2×Rc0）");
        Rel(0.3 * rc0, a.Rest2Good[3], 1e-6, "対照 2 回目の初めのジャガイモの残り（置いた 0.3×Rc0）");
        Rel(0.2 * rc0, r.Markets[veg].LastDemand - d1v, 1e-6, "野菜の 2 回目の需要（残りの在庫まで・(1734) の書き換え）");
        Assert.True(r.Markets[veg].LastShortage <= 1e-9 * rc0, $"野菜に足りない量が記された（州の全体は足りる・(1734) の書き換え）{r.Markets[veg].LastShortage}");
        Rel(0.3 * rc0, r.Markets[pot].LastDemand - d1p, 1e-6, "ジャガイモの 2 回目の需要（残りの在庫まで）");
        Assert.True(r.Markets[pot].LastShortage <= 1e-9 * rc0, $"ジャガイモに足りない量が記された {r.Markets[pot].LastShortage}");
        Rel(0.5 * rc0, r.Markets[mz].LastDemand - d1m, 1e-6, "トウモロコシの 2 回目の需要（詰めの残り）");
        Rel(rc0, a.Got2Good[2] + a.Got2Good[3] + a.Got2Good[4], 1e-6, "2 回目に売れた量の和（全て満たされる）");
    }

    /// <summary>T11（門 T3）：較正の月（野菜 1e9・判定する POP の予算 0）で 1 回目に売れた野菜 p1 を読み、頭で見える野菜を p1＋0.6×Rj（Rj＝判定する POP の市場の必要の和＝NeedSum×人数）に置く。
    /// 予算を在庫で詰めた安い食の費用（x＝野菜÷州の必要の和・NeedSum×(0.5x＋0.6(1−x))）に置くと、旗 1 は λ≒0 で 2 回目に野菜 0.6・ジャガイモ 0.4 を買い満たされる（費用 NeedSum×0.54≦予算）。
    /// 旗 0 は C_min＝NeedSum×0.5 で λ が正＝1 回目に好む食へ使い、2 回目に野菜が尽きてジャガイモの分の金が足りない＝FoodFill が下がる。</summary>
    [Fact]
    public void T11_旗Stock_最も安い財が足りない盤面で予算が在庫で詰めた安い食の費用ならFoodFillが旗0より上がる()
    {
        int veg = Catalog.VegetableId;
        double mAll = MarketNeedOf();
        var (wc, rc, _) = VegMonth(1, 0, 1e9 * (1 - 0.2), ins: true);
        double p1v = rc.Markets[veg].LastSold - Instruments.F2Of(wc)!.Got2Good[2];
        double rj = NeedSum * JudgedSize(rc);
        double vegQty = p1v + 0.6 * rj, x = vegQty / mAll;
        Assert.True(x > 0 && x < 0.6 && rj > 0, $"盤面が立たない（x {x}・Rj {rj}・p1 {p1v}）");
        double head = NeedSum * (0.5 * x + 0.6 * (1 - x)) * (1 + 1e-9);
        var (_, r1, _) = VegMonth(1, head, vegQty);
        var (_, r0, _) = VegMonth(0, head, vegQty);
        int n = 0; double f1 = 0, f0 = 0;
        for (int i = 0; i < r1.Pops.Count; i++)
        {
            if (!Judged(r1, i)) continue;
            n++; f1 += r1.Pops[i].FoodFill; f0 += r0.Pops[i].FoodFill;
            Rel(1.0, r1.Pops[i].FoodFill, 1e-6, $"旗 1 の {r1.Pops[i].ClassName} の FoodFill");
        }
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        _out.WriteLine($"判定した POP の FoodFill の平均：旗 1 {f1 / n:G6}・旗 0 {f0 / n:G6}（x {x:G6}）");
        Assert.True(f1 / n > f0 / n + 1e-3, $"FoodFill が旗 0 より上がらない（旗 1 {f1 / n}・旗 0 {f0 / n}）");
    }

    /// <summary>T11b（門 T3 の保存）：パンの在庫 0 の首都で旗 Stock＝1 のまま 1 四半期回しても、貨幣と財の収支が閉じ在庫は負にならない・2 回目が働く。</summary>
    [Fact]
    public void T11b_旗Stock_保存_パンの在庫0の首都で1四半期回しても貨幣と財の収支が閉じる()
    {
        bool saved = Instruments.On;
        Instruments.On = true;
        try
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
            var w = sim.World;
            w.Coef.StapleTwoTier = 1; w.Coef.StapleTwoTierStock = 1;
            w.Region.Markets[Catalog.BreadId].Stock = 0;
            w.Region.Markets[Catalog.BreadId].PrevStock = 0;
            var mc = new MoneyConservation(w);
            sim.Run(1);
            mc.Check(w);
            new GoodsBalance().Check(w);
            foreach (var rr in w.Regions) foreach (var m in rr.Markets) Assert.True(m.Stock >= 0 && double.IsFinite(m.Stock), $"{rr.Name} の在庫 {m.Stock}");
            var a = Instruments.F2Of(w);
            Assert.True(a is not null && a.Got2 > 0, $"前提が崩れた：2 回目に買った量が 0（{a?.Got2}）");
        }
        finally { Instruments.On = saved; }
    }

    /// <summary>T12（門 T4）：プレイヤー（NullAgent）の仏と AI（UtilityAgent）の日で、同じ T10 の盤面が同じ式で配られる。</summary>
    [Fact]
    public void T12_旗Stock_プレイヤーの仏とAIの日で同じ式_届かない残りを籠の財に配って記す()
    {
        AssertShare2("仏", Share2Board(1, NationConfig.France(), new NullAgent()));
        AssertShare2("日", Share2Board(1, NationConfig.Japan(), new UtilityAgent()));
    }

    /// <summary>T14（門 T1 の籠の全体が届かない側・反証の中 2）：パン・米・トウモロコシの在庫 0（作り手も外す）・頭で見える野菜とジャガイモを同じ量 k（作り手を外す）に置き、
    /// 2k を州の必要の和の 0.2 と 0.4 にした 2 つの盤面（どちらも籠の全体が届かない）。安い食の費用の単価は届いた量の平均の値 (0.5k＋0.6k)÷2k＝0.55＝在庫の量の倍率によらない。
    /// 予算を NeedSum×0.55＋0.3×(C_pref−NeedSum×0.55) に置くと λ＝0.3 が 2 つの盤面で同じ。判定する POP のパンの 1 回目の需要の差（予算 0 の盤面との差）＝λ×0.55×人数。
    /// (1734) c218so ㉜：1 回目の需要は計器の Dem1Good（1 回目の中核の需要）で読む（旧はパンの LastDemand＝〈2 回目は在庫 0 のパンに記さない〉旧の規則の前提＝旗 StapleTwoTierSpread 1 は届かない残りをパンにも記す）。
    /// 旗 0（C_min＝NeedSum×0.5）と、届かない分を費用に入れない形（費用÷必要の和＝単価が k に比例）は赤。</summary>
    [Fact]
    public void T14_旗Stock_籠の全体が届かない時_安い食の費用の単価は届いた量の平均の値_λは在庫の量の倍率で動かない()
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId;
        var (cPref, _, _) = Costs([true, true, true, true, true]);
        double cMinS = NeedSum * 0.55, head = cMinS + 0.3 * (cPref - cMinS);
        double mAll = MarketNeedOf();
        foreach (double frac in new[] { 0.1, 0.2 })
        {
            double k = frac * mAll;
            (World, Region, double[]) Run(double budget) => Month(1, [0, 0, 1, 1, 0], budget, c => { c.StapleTwoTierStock = 1; c.PanicBuyWeight = 0; }, ins: true,
                board: rg =>
                {
                    rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
                    rg.Markets[veg].Stock = k / (1 - Wear(rg, veg));
                    rg.Markets[pot].Stock = k / (1 - Wear(rg, pot));
                });
            var (wa, ra, _) = Run(head);
            var (wz, _, _) = Run(0);
            double need = Instruments.F2Of(wa)!.MarketNeed;
            Assert.True(2 * k < 0.9 * need && JudgedSize(ra) > 0, $"盤面が立たない（2k {2 * k}・州の必要 {need}・判定の人数 {JudgedSize(ra)}）");
            double got = Instruments.F2Of(wa)!.Dem1Good[0] - Instruments.F2Of(wz)!.Dem1Good[0];   // (1734) 1 回目の需要の口（2 回目の記帳の規則に依らない）
            Rel(0.3 * E[0] * JudgedSize(ra), got, 1e-9, $"2k＝州の必要の和の {2 * frac} の盤面の判定した POP のパンの 1 回目の需要（λ＝0.3）");
        }
    }

    // ---- (1723) c214fb 食の 2 段の段 1 の 2 回目の直し（旗 StapleTwoTierStock の中）。事前登録 measurements/m1723_20261209_prereg_fb.txt。----
    // 期待は試験の側の手の算術と、試験が回した別の盤面（足りた月・較正の月）の記帳から作る。エンジンの関数は呼ばない。

    /// <summary>飢饉の盤面：パン・米・トウモロコシの在庫 0（作り手も外す）・頭で見える野菜とジャガイモを州の必要の和の 0.1 ずつ（作り手を外す）＝籠の全体が届かない。</summary>
    static (World W, Region R, double[] B) FamineMonth(double stockFlag, double budgetPerHead, double mAll, NationConfig? nation = null, INationAgent? agent = null)
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId;
        double k = 0.1 * mAll;
        return Month(1, [0, 0, 1, 1, 0], budgetPerHead, c => { c.StapleTwoTierStock = stockFlag; c.PanicBuyWeight = 0; }, nation, agent, ins: true,
            board: rg =>
            {
                rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
                rg.Markets[veg].Stock = k / (1 - Wear(rg, veg));
                rg.Markets[pot].Stock = k / (1 - Wear(rg, pot));
            });
    }

    /// <summary>作者 2026-09-20 2' の番人 (d) の性質を籠 2 財以上で：同じ予算の POP が、足りた月（主食 5 財とも在庫 1e9）より飢饉の月に日用品と嗜好品の台帳（NeedMet）と満足度を上げない。
    /// 両方の盤面で判定する POP（予算が同じ）だけを比べる。前提：飢饉の月の FoodFill が足りた月より 0.1 以上低い・判定した POP が 3 以上。</summary>
    static void AssertFamineHold(string where, double stockFlag, double budgetPerHead, NationConfig? nation = null, INationAgent? agent = null)
    {
        double mAll = MarketNeedOf(nation, agent);
        var (_, rf, _) = Month(1, Plenty, budgetPerHead, c => { c.StapleTwoTierStock = stockFlag; c.PanicBuyWeight = 0; }, nation, agent);
        var (_, rs, _) = FamineMonth(stockFlag, budgetPerHead, mAll, nation, agent);
        int n = 0;
        for (int i = 0; i < rs.Pops.Count; i++)
        {
            if (!Judged(rs, i) || !Judged(rf, i)) continue;
            var f = rf.Pops[i]; var s = rs.Pops[i];
            n++;
            Assert.True(s.FoodFill < f.FoodFill - 0.1, $"{where}：前提が崩れた（{s.ClassName} の FoodFill 足りた月 {f.FoodFill}・飢饉の月 {s.FoodFill}）");
            Assert.True(s.NeedMet <= f.NeedMet + 1e-9 * Math.Max(1.0, f.NeedTotal), $"{where}：飢饉の月に浮いた主食の代金が日用品へ流れた（{s.ClassName} の NeedMet 足りた月 {f.NeedMet:R}・飢饉の月 {s.NeedMet:R}）");
            Assert.True(s.Satisfaction <= f.Satisfaction + 1e-9, $"{where}：飢饉の月に満足度が上がった（{s.ClassName} {f.Satisfaction:R}→{s.Satisfaction:R}）");
        }
        Assert.True(n >= 3, $"{where}：判定した POP が少ない {n}");
    }

    /// <summary>U1（門・(a) 飢饉の月の留め）：籠 2 財以上・籠の全体が在庫で届かない・予算が縛る盤面（安い食の費用と好む食の費用の中点）と、予算が好む食の費用の 1.05 倍の盤面。
    /// 旗 Stock＝1 で、飢饉の月の日用品の NeedMet と満足度が足りた月以下。旗 0（(1714) の留め＝最後の財で残りを留める）でも緑。
    /// 直す前の fb（最後の財の欲しい量は届く量まで＝留めが 0）と、留めを外す形と、留めの値を最も安い財の買い値にする形は赤。</summary>
    [Fact]
    public void U1_旗Stock_籠2財以上の飢饉の月は浮いた主食の代金が日用品へ流れない_番人dの性質()
    {
        var (cPref, cMinOld, _) = Costs([true, true, true, true, true]);
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            AssertFamineHold($"旗 Stock {flag}・予算は安い食と好む食の費用の中点", flag, 0.5 * (cMinOld + cPref));
            AssertFamineHold($"旗 Stock {flag}・予算は好む食の費用の 1.05 倍", flag, 1.05 * cPref);
        }
    }

    /// <summary>U2（門・(b) 2 回目の欲しい量の上限）：パン・米・トウモロコシの在庫 0・野菜とジャガイモの作り手を外す。判定する POP の予算 0（2 回目に何も買えない層）・他の POP は 1e12（縛られない層）。
    /// 較正の月（野菜とジャガイモ 1e9）で 2 回目に野菜で売れた量 rc0（縛られない層の残りの必要の和）を読み、2 回目の初めの野菜の残りを 0.5×rc0 に置く。
    /// 縛られない層は野菜で残りの半分を届き、ジャガイモは残りの必要まで＝ジャガイモの 2 回目＝0.5×rc0。直す前の形（min に今の残りが無い）は rc0×(1−0.5×rc0÷Rc)＝赤。</summary>
    [Fact]
    public void U2_旗Stock_予算の縛られたPOPと混ざる州で縛られないPOPは2回目に残りの必要を超えて買わない()
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId;
        Action<Coefficients> cf = c => { c.StapleTwoTierStock = 1; c.PanicBuyWeight = 0; };
        Action<Region> noMaker = rg => rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
        var (wc, rc, _) = Month(1, [0, 0, 1e9, 1e9, 0], 0, cf, ins: true, board: noMaker);
        var ac = Instruments.F2Of(wc)!;
        double rc0 = ac.Got2Good[2];
        Assert.True(rc0 > 0 && ac.Got2Good[3] == 0 && ac.Unmet > 1e-3 * rc0, $"較正の月が立たない（2 回目の野菜 {rc0}・ジャガイモ {ac.Got2Good[3]}・縛られた層の不足 {ac.Unmet}）");
        double p1v = rc.Markets[veg].LastSold - rc0;
        var (w, _, _) = Month(1, [0, 0, (p1v + 0.5 * rc0) / (1 - Wear(rc, veg)), 1e9, 0], 0, cf, ins: true, board: noMaker);
        var a = Instruments.F2Of(w)!;
        Rel(0.5 * rc0, a.Rest2Good[2], 1e-6, "対照 2 回目の初めの野菜の残り（置いた 0.5×rc0）");
        Rel(0.5 * rc0, a.Got2Good[3], 1e-6, "2 回目のジャガイモ（縛られない層の残りの必要まで）");
        Rel(rc0, a.Got2Good[2] + a.Got2Good[3], 1e-6, "2 回目に売れた量の和（縛られない層の残りの必要の和）");
    }

    /// <summary>U3（門・保存）：主食 5 財の在庫 0 の英国の首都で旗 Stock＝1 のまま 1 四半期回しても、貨幣と財の収支が閉じ在庫は負にならず有限。前提：締めの後の不足が正・2 回目に買った量が正。</summary>
    [Fact]
    public void U3_旗Stock_保存_主食5財の在庫0の首都で1四半期回しても貨幣と財の収支が閉じる()
    {
        bool saved = Instruments.On;
        Instruments.On = true;
        try
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
            var w = sim.World;
            w.Coef.StapleTwoTier = 1; w.Coef.StapleTwoTierStock = 1;
            foreach (int g in Staples) { w.Region.Markets[g].Stock = 0; w.Region.Markets[g].PrevStock = 0; }
            var mc = new MoneyConservation(w);
            sim.Run(1);
            mc.Check(w);
            new GoodsBalance().Check(w);
            foreach (var rr in w.Regions) foreach (var m in rr.Markets) Assert.True(m.Stock >= 0 && double.IsFinite(m.Stock), $"{rr.Name} の在庫 {m.Stock}");
            var a = Instruments.F2Of(w);
            Assert.True(a is not null && a.Got2 > 0 && a.Unmet > 0, $"前提が崩れた：2 回目に買った量 {a?.Got2}・締めの後の不足 {a?.Unmet}");
        }
        finally { Instruments.On = saved; }
    }

    /// <summary>判定する POP ごとの〈予算から出たが払いでない金〉＝b−残りの予算−払い（留めの和）。</summary>
    static double[] HeldOf(Region r, double[] b)
    {
        var h = new double[r.Pops.Count];
        for (int i = 0; i < r.Pops.Count; i++) h[i] = Judged(r, i) ? b[i] - r.Pops[i].RemainingBudget - r.Pops[i].PaidPerMonth.Value : double.NaN;
        return h;
    }

    /// <summary>U5（門・(a) 留めの量の両側・反証役の中 1 を受けて腕の前に足した）：予算が縛らない盤面（判定する POP の予算は好む食の費用の 50 倍）で、
    /// 飢饉の月と足りた月の〈b−残りの予算−払い〉の差＝主食の留め＝POP の届かなかった残りの必要×最後の財（籠の最も高いパン 2.0）の買い値。
    /// (A) 主食 5 財の在庫 0（作り手も外す）：残りの必要＝主食の必要の和 1.10×人数（手の算術）＝差は 2.0×1.10×人数（相対 1e-9）＝上と下の両側。
    /// (B) 野菜とジャガイモだけ州の必要の和の 0.1 ずつ（籠の一部だけ届く）：判定する POP の 1 人あたりの差がそろい（相対 1e-9）、0 より大きく 2.0×1.10 より小さく、2.0×1.10×0.8（全ての POP が縛られない州は届いた量が州の必要の和の 0.2）に相対 1e-9 で一致。
    /// 前提：両方の月の月末に判定する POP の残りの予算が正（予算が縛らない）。旗 Stock 0 と 1 で同じ。
    /// 〈残りの必要が正なら残りの予算を全て留める〉形・留めを外す形・最も安い値で留める形・全ての財で留める形は赤。</summary>
    [Fact]
    public void U5_旗Stock_予算が縛らない飢饉の月の留めは届かなかった残りの必要に最後の財の買い値を掛けた額だけ()
    {
        var (cPref, _, _) = Costs([true, true, true, true, true]);
        double budget = 50 * cPref, pLast = Px[0];
        double mAll = MarketNeedOf();
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            Action<Coefficients> cf = c => { c.StapleTwoTierStock = flag; c.PanicBuyWeight = 0; };
            var (_, rp, bp) = Month(1, Plenty, budget, cf);
            var (_, ra, ba) = Month(1, [0, 0, 0, 0, 0], budget, cf);
            var (_, rb, bb) = FamineMonth(flag, budget, mAll);
            var hp = HeldOf(rp, bp); var ha = HeldOf(ra, ba); var hb = HeldOf(rb, bb);
            int n = 0; double perHeadB = double.NaN;
            for (int i = 0; i < ra.Pops.Count; i++)
            {
                if (!Judged(ra, i) || !Judged(rp, i) || !Judged(rb, i)) continue;
                n++;
                double size = ra.Pops[i].Size;
                // 値の Assert を前提の Assert より先に置く（留めすぎの形は月末の残りの予算を 0 にする＝前提でなく値で赤にする）
                Rel(pLast * NeedSum * size, ha[i] - hp[i], 1e-9, $"旗 Stock {flag}・在庫 0 の月の {ra.Pops[i].ClassName} の留め（2.0×1.10×人数）");
                double dB = (hb[i] - hp[i]) / size;
                Assert.True(dB > 0 && dB < pLast * NeedSum, $"旗 Stock {flag}・一部が届く月の {rb.Pops[i].ClassName} の 1 人あたりの留め {dB:R} が (0, {pLast * NeedSum}) の外");
                Rel(pLast * NeedSum * (1 - 0.2), dB, 1e-9, $"旗 Stock {flag}・一部が届く月の {rb.Pops[i].ClassName} の 1 人あたりの留め（縛られない州は届いた量が州の必要の和の 0.2＝残りの必要 1.10×0.8・手の算術）");
                if (double.IsNaN(perHeadB)) perHeadB = dB; else Rel(perHeadB, dB, 1e-9, $"旗 Stock {flag}・一部が届く月の 1 人あたりの留めがそろわない（{rb.Pops[i].ClassName}）");
                Assert.True(rp.Pops[i].RemainingBudget > 0 && ra.Pops[i].RemainingBudget > 0 && rb.Pops[i].RemainingBudget > 0,
                    $"旗 Stock {flag}：前提が崩れた（予算が縛った・{ra.Pops[i].ClassName} の月末の残りの予算 足りた月 {rp.Pops[i].RemainingBudget}・在庫 0 {ra.Pops[i].RemainingBudget}・一部 {rb.Pops[i].RemainingBudget}）");
            }
            Assert.True(n >= 3, $"旗 Stock {flag}：判定した POP が少ない {n}");
            _out.WriteLine($"旗 Stock {flag}：判定した POP {n}・一部が届く月の 1 人あたりの留め {perHeadB:R}（在庫 0 の月は {pLast * NeedSum}）");
        }
    }

    /// <summary>U4（門・対称）：U1 の判定（予算は安い食と好む食の費用の中点）を、プレイヤー（NullAgent）の仏と AI（UtilityAgent）の日で同じ Assert。</summary>
    [Fact]
    public void U4_旗Stock_プレイヤーの仏とAIの日で同じ式_飢饉の月の留め()
    {
        var (cPref, cMinOld, _) = Costs([true, true, true, true, true]);
        AssertFamineHold("仏", 1, 0.5 * (cMinOld + cPref), NationConfig.France(), new NullAgent());
        AssertFamineHold("日", 1, 0.5 * (cMinOld + cPref), NationConfig.Japan(), new UtilityAgent());
    }
}
