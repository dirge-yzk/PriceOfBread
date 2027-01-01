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
        if (!(p.Size > 1e-6) || p.ClassId == PopClass.Peasant || i == r.InvestorPopIndex) return false;   // (2104) c315ss 自給の担い手＝農民（割合の基準の欄は消えた）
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

    /// <summary>1 か月だけ消費を回す。keep＝〔線 fx/nextfood〕判定する POP の貯蓄に足す、1 人あたりの翌月の食の代金（食の外の物と高い食には使えない分・試験の手の数）＝足すと、籠を選ぶ手元が budgetPerHead になる。
    /// stock＝在庫（0 の財は作り手も外す）・budgetPerHead＝判定する POP の 1 人あたりの貯蓄（他の POP は 1e12）。</summary>
    static (World W, Region R, double[] B) Month(double[] stock, double budgetPerHead, Action<Coefficients>? coef = null, NationConfig? nation = null, INationAgent? agent = null, bool ins = false, Action<Region>? board = null, bool meat = false, double keep = 0)
    {
        bool saved = Instruments.On;
        Instruments.On = ins;
        try
        {
            var w = new Simulation((nation ?? NationConfig.Britain()).ToScenario(41), agent ?? new NullAgent()).World;
            w.Coef.MerchantMargin = 0;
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
            NoChurchSchool(r);
            if (!meat) NoMeat(r);   // (1935) 既定は肉 3 財を籠に入れない盤面（U6 だけが肉を入れる）
            board?.Invoke(r);
            var b = new double[r.Pops.Count];
            for (int i = 0; i < r.Pops.Count; i++) { b[i] = Judged(r, i) ? budgetPerHead * r.Pops[i].Size : 1e12; r.Pops[i].SetSavings(Judged(r, i) ? (budgetPerHead + keep) * r.Pops[i].Size : b[i]); r.Pops[i].EarnedPerMonth = new MoneyPerMonth(b[i]); }
            // (1838) c249hl ㉜ の改め：λ は月の流れ B_λ＝min(B, 前の月の稼ぎ＋B×r)（EconomyStep.StapleLamBudget）で解く＝この盤面は前の月の稼ぎを B と同じに置く＝B_λ＝B。
            //   下の試験の λ と予算の式（B で解く）は新の規則の式のまま成り立つ。稼ぎの行を外すと B_λ＜B で λ が下がり T2・T7・T9・T13・T14 ほかが赤（フルスイートの 2 回目で確かめた）。
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return (w, r, b);
        }
        finally { Instruments.On = saved; }
    }

    /// <summary>(1935) c273ff ㉜ の改め：肉 3 財（加工肉・干物・缶詰）を籠に入れない盤面（この世界の財の BaseNeed を 0 に置く＝e＝0 の財は籠に入らない・Good は世界ごとの物）。
    /// 主食 5 財の 2 段の機構（在庫の配り・届かない残り・留め・保存）を見る番人は、新しい規則の下で主食 5 財の籠を見る（肉を含む籠は FoodMixTests が見る）。</summary>
    internal static void NoMeat(Region r)
    {
        foreach (var g in r.Goods)
            if (g.Id == Catalog.PreservedMeatId || g.Id == Catalog.DriedFishId || g.Id == Catalog.CannedFoodId) g.BaseNeed = 0;
    }

    /// <summary>(2213) c341sb 盤の前提の直し（結果の後）：聖職者は〈教会の学校〉の行の持ち主になり、判定する POP（作り手を持たない層）が 3 つから 2 つへ減った。
    /// 食の籠の機構は学校に依らないので、この盤では行を外して判定の層を元の 3 つに置く。Assert と閾値は同じ。</summary>
    internal static void NoChurchSchool(Region r) => r.Producers.RemoveAll(s => s.RecipeName == "教会の学校");

    static readonly double[] Plenty = [1e9, 1e9, 1e9, 1e9, 1e9];
    static readonly double[] NoBread = [0, 1e9, 1e9, 1e9, 1e9];

    static void Rel(double expect, double actual, double tol, string what)
        => Assert.True(Math.Abs(expect - actual) <= tol * Math.Max(1e-12, Math.Abs(expect)), $"{what}：期待 {expect:R}／実際 {actual:R}");

    /// <summary>(1935) c273ff 手の式（エンジンの関数を呼ばない）：主食 5 財の籠（肉 3 財は NoMeat で籠の外）の 1 人あたりの予算 P での財 k の割合 s_k＝e_k×exp(−(p_k−最安)÷P)÷Σ と籠の 1 単位の値段 Σ s p。</summary>
    static (double S, double C) Share5(int k, double pUnit)
    {
        double pm = Px.Min(), sw = 0, sk = 0, c = 0;
        for (int j = 0; j < 5; j++) { double w = E[j] * Math.Exp(-(Px[j] - pm) / pUnit); sw += w; c += w * Px[j]; if (j == k) sk = w; }
        return (sk / sw, c / sw);
    }

    [Fact]
    public void T1_好む食の財が在庫0でも同じ月に安い主食で買い直し予算が足りれば満たされる()
    {
        var (cPref, _, _) = Costs([false, true, true, true, true]);
        double head = cPref * (1 + 1e-9);   // λ＝1（予算は好む食の費用をわずかに超える）
        var (_, r, _) = Month(NoBread, head);
        int n = 0;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            n++;
            Rel(1.0, r.Pops[i].FoodFill, 1e-9, $"旗 1 の {r.Pops[i].ClassName} の FoodFill");
        }
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
    }

    [Fact]
    public void T2_予算が安い食の費用と好む食の費用の間なら満たされ予算を使い切る()
    {
        var (cPref, cMin, _) = Costs([true, true, true, true, true]);
        double head = 0.5 * (cPref + cMin);
        var (_, r, b) = Month(Plenty, head, keep: cMin);
        int n = 0;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            n++;
            var p = r.Pops[i];
            Rel(1.0, p.FoodFill, 1e-9, $"旗 1 の {p.ClassName} の FoodFill");
            Assert.True(Math.Abs(p.RemainingBudget - cMin * p.Size) <= 1e-9 * b[i], $"旗 1 の {p.ClassName} の残りの予算 {p.RemainingBudget} が翌月の食の代金 {cMin * p.Size} でない（B {b[i]}）");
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
        var (_, rf, _) = Month(Plenty, head, board: noVegMaker);
        double rSum = 0;
        for (int i = 0; i < rf.Pops.Count; i++) if (Judged(rf, i)) rSum += 0.5 * NeedSum * rf.Pops[i].Size;   // λ＝0.5 → R＝(1−λ)×M（自給率 0 の POP）
        double x = rf.Markets[veg].LastSold - 0.5 * rSum;
        Assert.True(rSum > 0 && x > 0, $"盤面が立たない（R の和 {rSum}・野菜の在庫 {x}）");
        var (w, r, b) = Month([1e9, 1e9, x, 1e9, 1e9], head, board: noVegMaker, ins: true);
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
        var (_, r, b) = Month(Plenty, head);
        int n = 0;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            if (!Judged(r, i)) continue;
            n++;
            var p = r.Pops[i];
            double expect = b[i] / pMin / (NeedSum * p.Size);
            Rel(expect, p.FoodFill, 1e-9, $"旗 1 の {p.ClassName} の FoodFill");
            Assert.True(Math.Abs(p.RemainingBudget) <= 1e-9 * b[i], $"旗 1 の {p.ClassName} の残りの予算 {p.RemainingBudget} が 0 でない");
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
        var (_, rNo, _) = Month(NoBread, 1e12);
        var (_, rYes, _) = Month(Plenty, 1e12);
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
    public void T5_揺れ_記録_安い3財の値と売れた量の割合の月の振れ()
    {
        // (1935) c273ff ㉜ の改め：英国の世界を 120 か月回した軌道の振れ（後半≦前半）は創発の軌道の性質＝記録へ移した（旧の規則 λ の下の軌道を固定していた）。
        //   同じ心配（主食の需要と値段の振れ）は合流の M と S11 の世界の止める線〈振れ：基線の 2 倍超〉が読む（事前登録 m1935_20261216_prereg_ff.txt §6）。
        //   旧の Assert：値の振れ 後半≦前半・割合の振れ 後半≦前半。新しい規則の木で 値 は通り、割合 は前半 0.0668・後半 0.0761（線の木・記録）。
        var f1 = Swing();
        _out.WriteLine($"記録：値の振れ 前半 {f1.P1:G6}・後半 {f1.P2:G6}／割合の振れ 前半 {f1.S1:G6}・後半 {f1.S2:G6}");
        Assert.True(double.IsFinite(f1.P1) && double.IsFinite(f1.P2) && double.IsFinite(f1.S1) && double.IsFinite(f1.S2) && f1.P1 > 0 && f1.S1 > 0, $"対照：振れが有限で正でない（{f1.P1}・{f1.P2}・{f1.S1}・{f1.S2}）");
    }

    /// <summary>英国の世界（助走 0）を 120 か月回し、首都の州の野菜・ジャガイモ・トウモロコシの月末の値の対数の差の絶対値の平均と、3 財の売れた量の割合の差の絶対値の平均を前半と後半で返す。</summary>
    static (double P1, double P2, double S1, double S2) Swing()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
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
    public void T6_旗1は主食で削りを読まない()
    {
        var (cPref, cMin, _) = Costs([true, true, true, true, true]);
        double head = 0.5 * (cPref + cMin);
        var (_, a, _) = Month(Plenty, head);
        Action<Coefficients>[] vary =
        [
            c => { c.PriceFactorMax = 1.1; },   // (1939) 下の留めは係数ごと消した＝残る上の留めを動かす（主食の因子は 1.0 のまま）
        ];
        foreach (var v in vary)
        {
            var (_, b, _) = Month(Plenty, head, v);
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
    }

    [Fact]
    public void T7_プレイヤーの仏とAIの日で同じ式_予算が間なら満たされ使い切る()
    {
        var (cPref, cMin, _) = Costs([true, true, true, true, true]);
        double head = 0.5 * (cPref + cMin);
        foreach (var (nat, agent) in new (NationConfig, INationAgent)[] { (NationConfig.France(), new NullAgent()), (NationConfig.Japan(), new UtilityAgent()) })
        {
            var (w, r, b) = Month(Plenty, head, nation: nat, agent: agent, keep: cMin);
            int n = 0;
            for (int i = 0; i < r.Pops.Count; i++)
            {
                if (!Judged(r, i)) continue;
                n++;
                Rel(1.0, r.Pops[i].FoodFill, 1e-9, $"{w.Region.Name} の {r.Pops[i].ClassName} の FoodFill");
                Assert.True(Math.Abs(r.Pops[i].RemainingBudget - cMin * r.Pops[i].Size) <= 1e-9 * b[i], $"{w.Region.Name} の {r.Pops[i].ClassName} の残りの予算 {r.Pops[i].RemainingBudget}");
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
        var (w, _, _) = Month(Plenty, 0, null, nation, agent, ins: true, board: rg => rg.Producers.RemoveAll(s => s.GoodId == Catalog.VegetableId));
        return Instruments.F2Of(w)!.MarketNeed;
    }

    static double JudgedSize(Region r)
    {
        double s = 0;
        for (int i = 0; i < r.Pops.Count; i++) if (Judged(r, i)) s += r.Pops[i].Size;
        return s;
    }

    /// <summary>野菜（最も安い 0.5）の頭で見える在庫を vegQty に置き（置く量＝vegQty÷(1−傷み)）、野菜の作り手を外す。ほかの主食は Plenty（次に安いジャガイモ 0.6）。</summary>
    static (World W, Region R, double[] B) VegMonth(double budgetPerHead, double vegQty, bool ins = false, double keep = 0)
        => Month(Plenty, budgetPerHead, ins: ins, keep: keep,
            board: rg => { rg.Producers.RemoveAll(s => s.GoodId == Catalog.VegetableId); rg.Markets[Catalog.VegetableId].Stock = vegQty / (1 - Wear(rg, Catalog.VegetableId)); });

    /// <summary>T9（(1935) c273ff ㉜ の改め・旧：λ は在庫で詰めた安い食の費用で解く）：1 回目の混ざりは買い値と P＝L÷M だけで決まり、最も安い財の在庫の細りで動かない。
    /// 野菜の在庫が州の必要の和の半分の月と十分な月で、予算 head＝1.5×NeedSum（稼ぎ＝予算＝L＝b・籠の費用 c(P)＜手元の額÷M＝縮めない）の判定する POP のパンの買い
    /// （予算 0 の月との差・パンの在庫は十分）が同じで、手の式 NeedSum×人数×s_パン(P＝head÷NeedSum) に一致（相対 1e-9）。旧の規則（λ が在庫で詰めた費用で動く）は赤。</summary>
    [Fact]
    public void T9_旗Stock_1回目の混ざりは値段とPだけ_最も安い財の在庫が必要の和の半分でも十分でも同じ()
    {
        double head = 1.5 * NeedSum, mAll = MarketNeedOf();
        var (sB, c) = Share5(0, head / NeedSum);
        Assert.True(c < head / NeedSum, $"盤面の前提が崩れた：籠の 1 単位の値段 {c} が手元の額÷M {head / NeedSum} 以上");
        foreach (double veg in new[] { 0.5 * mAll, 1e9 })
        {
            double have = Math.Min(1, veg / mAll);   // 野菜 0.5 が必要の和の半分なら、残りはじゃがいも 0.6＝翌月の食の代金の単価 0.55（手の算術）
            var (_, ra, _) = VegMonth(head, veg, keep: NeedSum * (have * 0.5 + (1 - have) * 0.6));
            var (_, rz, _) = VegMonth(0, veg);
            double expect = NeedSum * JudgedSize(ra) * sB;
            double got = ra.Markets[Catalog.BreadId].LastSold - rz.Markets[Catalog.BreadId].LastSold;
            Assert.True(JudgedSize(ra) > 0 && sB > 0.05 && sB < 0.5, $"盤面が立たない（判定の人数 {JudgedSize(ra)}・s_パン {sB}）");
            Rel(expect, got, 1e-9, $"野菜の在庫 {veg:G6} の月の判定した POP のパンの買い（s_パン＝{sB:G6}）");
        }
    }

    /// <summary>2 回目の配りの盤面：パン・米・トウモロコシの在庫 0（作り手も外す）・野菜とジャガイモの作り手を外す・予算は全て 1e12（λ＝1）。
    /// 較正の月（野菜とジャガイモの在庫 1e9）で 1 回目に売れた量 p1 と 2 回目の残りの必要の和 Rc0（2 回目に野菜で売れた量）を読み、
    /// 野菜を p1＋0.1×Rc0・ジャガイモを p1＋0.3×Rc0 に置いた月を回す（2 回目の初めの残りの在庫が 1:3・和 0.4×Rc0＜Rc0＝州の全体が足りない）。
    /// 2 回目の需要＝その月の LastDemand−較正の月の 1 回目の需要（LastDemand−2 回目に売れた量）。</summary>
    static (double Rc0, double D2Veg, double D2Pot, double Sold2Veg, double Sold2Pot, double ShVeg, double ShPot, double Rest2Veg, double Rest2Pot, double ShBread, double ShRice, double ShMaize, double DBread, double DRice, double DMaize) Share2Board(NationConfig nation, INationAgent agent)
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId;
        Action<Region> noMaker = rg => rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
        var (wc, rc, _) = Month([0, 0, 1e9, 1e9, 0], 1e12, null, nation, agent, ins: true, board: noMaker);
        var ac = Instruments.F2Of(wc)!;
        double rc0 = ac.Got2Good[2];
        double p1v = rc.Markets[veg].LastSold - ac.Got2Good[2], p1p = rc.Markets[pot].LastSold - ac.Got2Good[3];
        double d1v = rc.Markets[veg].LastDemand - ac.Got2Good[2], d1p = rc.Markets[pot].LastDemand - ac.Got2Good[3];
        Assert.True(rc0 > 0 && ac.Got2Good[3] == 0, $"較正の月が立たない（2 回目の野菜 {rc0}・ジャガイモ {ac.Got2Good[3]}）");
        double kv = 1 - Wear(rc, veg), kp = 1 - Wear(rc, pot);
        var (w, r, _) = Month([0, 0, (p1v + 0.1 * rc0) / kv, (p1p + 0.3 * rc0) / kp, 0], 1e12, null, nation, agent, ins: true, board: noMaker);
        var a = Instruments.F2Of(w)!;
        return (rc0, r.Markets[veg].LastDemand - d1v, r.Markets[pot].LastDemand - d1p, a.Got2Good[2], a.Got2Good[3],
            r.Markets[veg].LastShortage, r.Markets[pot].LastShortage, a.Rest2Good[2], a.Rest2Good[3],
            r.Markets[Catalog.BreadId].LastShortage, r.Markets[Catalog.RiceId].LastShortage, r.Markets[Catalog.MaizeId].LastShortage,
            r.Markets[Catalog.BreadId].LastDemand, r.Markets[Catalog.RiceId].LastDemand, r.Markets[Catalog.MaizeId].LastDemand);
    }

    static void AssertShare2(string where, (double Rc0, double D2Veg, double D2Pot, double Sold2Veg, double Sold2Pot, double ShVeg, double ShPot, double Rest2Veg, double Rest2Pot, double ShBread, double ShRice, double ShMaize, double DBread, double DRice, double DMaize) t)
    {
        Rel(0.1 * t.Rc0, t.Rest2Veg, 1e-6, $"{where}：対照 2 回目の初めの野菜の残り（置いた 0.1×Rc0）");
        Rel(0.3 * t.Rc0, t.Rest2Pot, 1e-6, $"{where}：対照 2 回目の初めのジャガイモの残り（置いた 0.3×Rc0）");
        // (1935) c273ff ㉜ の改め（旧 (1734)：届かない残り u を籠の財へ市場の必要の和の割合で記す＝野菜とジャガイモにも記す）＝新しい規則の式：
        //   u は財ごとの 1 回目の残り R_j の比で記す。この盤面の 1 回目の残りはパン・米・トウモロコシ（在庫 0）だけ＝野菜とジャガイモには記さない（足りない量 0）・
        //   3 財の需要の欄（在庫 0＝売れた量 0＝2 回目に記した量だけ）の和は u・比は R_j の比＝予算 1e12（P は桁で大きい）の 1 回目の欲しい量の比＝e の比 0.55:0.20:0.04（手の算術）。
        // (2430) c388sho 規則の置き換え：足りない量は 1 回目の注文から数える＝3 財の和は 1 回目に届かなかった量の全部 Rc0（旧＝2 回目に届かない残り u だけ。野菜とジャガイモで済んだ 0.4×Rc0 が欄から落ちていた）。u を 2 度記さない性質は需要の欄で見る。
        double u = t.Rc0 - t.Rest2Veg - t.Rest2Pot;
        Assert.True(u > 0.1 * t.Rc0, $"{where}：対照 届かない残りが立たない {u}");
        Assert.True(Math.Abs(t.D2Veg - t.Rest2Veg) <= 1e-9 * u && Math.Abs(t.ShVeg) <= 1e-9 * u, $"{where}：1 回目に残りの無い野菜に届かない残りが記された（記した−残り {t.D2Veg - t.Rest2Veg:R}・足りない量 {t.ShVeg:R}）");
        Assert.True(Math.Abs(t.D2Pot - t.Rest2Pot) <= 1e-9 * u && Math.Abs(t.ShPot) <= 1e-9 * u, $"{where}：1 回目に残りの無いジャガイモに届かない残りが記された（記した−残り {t.D2Pot - t.Rest2Pot:R}・足りない量 {t.ShPot:R}）");
        Rel(u, t.DBread + t.DRice + t.DMaize, 1e-6, $"{where}：パン・米・トウモロコシの需要の欄の和＝届かない残り u（2 度記さない・落とさない）");
        Rel(0.55 / 0.20, t.DBread / t.DRice, 1e-6, $"{where}：パンと米の需要の欄の比＝1 回目の残りの比（e の比）");
        Rel(0.04 / 0.20, t.DMaize / t.DRice, 1e-6, $"{where}：トウモロコシと米の需要の欄の比＝1 回目の残りの比（e の比）");
        Rel(t.Rc0, t.ShBread + t.ShRice + t.ShMaize, 1e-6, $"{where}：パン・米・トウモロコシの足りない量の和＝1 回目に届かなかった量の全部 Rc0（2 回目の u を足さない）");
        Rel(0.55 / 0.20, t.ShBread / t.ShRice, 1e-6, $"{where}：パンと米の足りない量の比＝1 回目の残りの比（e の比）");
        Rel(0.04 / 0.20, t.ShMaize / t.ShRice, 1e-6, $"{where}：トウモロコシと米の足りない量の比＝1 回目の残りの比（e の比）");
        Assert.True(t.D2Veg < t.Rc0 - 0.5 * u, $"{where}：最も安い野菜に残りの必要の全てが記された（{t.D2Veg}・Rc0 {t.Rc0}）");
        Rel(t.Rest2Veg + t.Rest2Pot, t.Sold2Veg + t.Sold2Pot, 1e-6, $"{where}：2 回目に売れた量の和が残りの在庫の和（全て買われる）");
    }

    /// <summary>T10（門 T2）：2 回目の初めの残りの在庫が 1:3 で州の全体が足りない盤面。(1734) で旗 StapleTwoTierSpread 1 の規則へ書き換えた：
    /// 届かない残りは籠の財に配って記す（和は届かない残り・最も安い財に全てを記さない）。(2430) 足りない量は 1 回目の注文から数える。2 回目に売れた量の和は残りの在庫の和。
    /// 最も安い財に残りの全てを記す形（旗 Spread 0）は赤。</summary>
    [Fact]
    public void T10_旗Stock_州の全体が足りない時_届かない残りを籠の財に配って記す_売れた量は残りの在庫の和()
        => AssertShare2("英", Share2Board(NationConfig.Britain(), new NullAgent()));

    /// <summary>T10b（門 T2 の詰めの側）：野菜の残りが州の残りの必要の 0.2・ジャガイモ 0.3・トウモロコシは十分（州の全体は足りる＝届かない残り 0）。
    /// (1734) で旗 StapleTwoTierSpread 1 の規則へ書き換えた：野菜の 2 回目の需要は残りの在庫 0.2 まで（足りない量 0）、ジャガイモは 0.3（足りない量 0）、トウモロコシは詰めの残り 0.5、売れた量の和は残りの必要。
    /// 最も安い財に残りの必要の全てを記す形（旗 Spread 0＝野菜に 1.0・足りない量 0.8）は赤。</summary>
    [Fact]
    public void T10b_旗Stock_州の全体が足りる時_各財は詰めた量だけ記す_足りない量は0()
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId, mz = Catalog.MaizeId;
        Action<Region> noMaker = rg => rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
        var (wc, rc, _) = Month([0, 0, 1e9, 1e9, 1e9], 1e12, ins: true, board: noMaker);
        var ac = Instruments.F2Of(wc)!;
        double rc0 = ac.Got2Good[2];
        Assert.True(rc0 > 0 && ac.Got2Good[3] == 0 && ac.Got2Good[4] == 0, $"較正の月が立たない（2 回目の野菜 {rc0}・ジャガイモ {ac.Got2Good[3]}・トウモロコシ {ac.Got2Good[4]}）");
        double p1v = rc.Markets[veg].LastSold - rc0, p1p = rc.Markets[pot].LastSold;
        double d1v = rc.Markets[veg].LastDemand - rc0, d1p = rc.Markets[pot].LastDemand, d1m = rc.Markets[mz].LastDemand;
        var (w, r, _) = Month([0, 0, (p1v + 0.2 * rc0) / (1 - Wear(rc, veg)), (p1p + 0.3 * rc0) / (1 - Wear(rc, pot)), 1e9], 1e12, ins: true, board: noMaker);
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

    /// <summary>T11（(1935) c273ff ㉜ の改め・旧：予算が在庫で詰めた安い食の費用なら λ≒0 で満たされる）：最も安い野菜が足りない盤面
    /// （較正の月〔判定する POP の予算 0〕の 1 回目に売れた野菜 p1 に、判定する POP の市場の必要の和 Rj の 0.6 を足した野菜）で、予算 head＝1.5×NeedSum の判定する POP は
    /// 1 回目に野菜を手の式 NeedSum×人数×s_野菜(P＝head÷NeedSum) だけ欲しがり（計器 Dem1Good の較正の月との差・相対 1e-9）、s_野菜＜0.6 で在庫に届く＝FoodFill が満たされる。
    /// 旧の規則の λ（予算＝籠の費用の 1.1 倍で λ が正）や、混ざりを外し最も安い財だけを買う形（s_野菜＝1＞0.6）は Dem1Good が手の式とずれる＝赤。</summary>
    [Fact]
    public void T11_旗Stock_最も安い財が足りない盤面で1回目の野菜は手の式の割合だけ_FoodFillが満たされる()
    {
        int veg = Catalog.VegetableId;
        var (wc, rc, _) = VegMonth(0, 1e9 * (1 - 0.2), ins: true);
        double p1v = rc.Markets[veg].LastSold - Instruments.F2Of(wc)!.Got2Good[2];
        double rj = NeedSum * JudgedSize(rc);
        double vegQty = p1v + 0.6 * rj, head = 1.5 * NeedSum;
        var (sV, c) = Share5(2, head / NeedSum);
        Assert.True(rj > 0 && sV > 0.1 && sV < 0.6 && c < head / NeedSum, $"盤面が立たない（Rj {rj}・s_野菜 {sV}・籠の値 {c}）");
        double have = vegQty / MarketNeedOf();   // 翌月の食の代金の単価＝野菜 0.5 が在る分と、残りのじゃがいも 0.6
        Assert.True(have < 1, $"盤面が立たない（野菜÷州の必要 {have}）");
        var (w1, r1, _) = VegMonth(head, vegQty, ins: true, keep: NeedSum * (have * 0.5 + (1 - have) * 0.6));
        double dem = Instruments.F2Of(w1)!.Dem1Good[2] - Instruments.F2Of(wc)!.Dem1Good[2];
        Rel(rj * sV, dem, 1e-9, $"判定した POP の野菜の 1 回目の欲しい量（s_野菜＝{sV:G6}）");
        int n = 0; double f1 = 0;
        for (int i = 0; i < r1.Pops.Count; i++)
        {
            if (!Judged(r1, i)) continue;
            n++; f1 += r1.Pops[i].FoodFill;
            Rel(1.0, r1.Pops[i].FoodFill, 1e-6, $"{r1.Pops[i].ClassName} の FoodFill");
        }
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
        _out.WriteLine($"判定した POP の FoodFill の平均：{f1 / n:G6}（s_野菜 {sV:G6}）");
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
        AssertShare2("仏", Share2Board(NationConfig.France(), new NullAgent()));
        AssertShare2("日", Share2Board(NationConfig.Japan(), new UtilityAgent()));
    }

    /// <summary>T14（(1935) c273ff ㉜ の改め・旧：籠の全体が届かない時の安い食の費用の単価は届いた量の平均の値＝λ は在庫の量の倍率で動かない）：
    /// パン・米・トウモロコシの在庫 0（作り手も外す）・頭で見える野菜とジャガイモを同じ量 k（作り手を外す）に置き、2k を州の必要の和の 0.2 と 0.4 にした 2 つの盤面（どちらも籠の全体が届かない）。
    /// 予算 head＝1.5×NeedSum（L＝b・縮めない）の判定する POP のパンの 1 回目の需要（計器 Dem1Good の予算 0 の盤面との差）＝NeedSum×人数×s_パン(P＝head÷NeedSum)（相対 1e-9）が 2 つの盤面で同じ
    /// ＝在庫の量の倍率で混ざりが動かない（在庫 0 のパンも 1 回目は欲しい量を数える）。旧の λ の形・在庫の細りで P を下げる形は赤。</summary>
    [Fact]
    public void T14_旗Stock_籠の全体が届かない時_1回目の混ざりは在庫の量の倍率で動かない()
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId;
        double head = 1.5 * NeedSum;
        var (sB, c) = Share5(0, head / NeedSum);
        Assert.True(c < head / NeedSum, $"盤面の前提が崩れた：籠の 1 単位の値段 {c} が手元の額÷M 以上");
        double mAll = MarketNeedOf();
        foreach (double frac in new[] { 0.1, 0.2 })
        {
            double k = frac * mAll;
            (World, Region, double[]) Run(double budget, double keep = 0) => Month([0, 0, 1, 1, 0], budget, ins: true, keep: keep,
                board: rg =>
                {
                    rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
                    rg.Markets[veg].Stock = k / (1 - Wear(rg, veg));
                    rg.Markets[pot].Stock = k / (1 - Wear(rg, pot));
                });
            var (wa, ra, _) = Run(head, NeedSum * 0.55);   // 翌月の食の代金の単価＝同じ量の野菜 0.5 とじゃがいも 0.6 の平均
            var (wz, _, _) = Run(0);
            double need = Instruments.F2Of(wa)!.MarketNeed;
            Assert.True(2 * k < 0.9 * need && JudgedSize(ra) > 0, $"盤面が立たない（2k {2 * k}・州の必要 {need}・判定の人数 {JudgedSize(ra)}）");
            double got = Instruments.F2Of(wa)!.Dem1Good[0] - Instruments.F2Of(wz)!.Dem1Good[0];
            Rel(sB * NeedSum * JudgedSize(ra), got, 1e-9, $"2k＝州の必要の和の {2 * frac} の盤面の判定した POP のパンの 1 回目の需要（s_パン＝{sB:G6}）");
        }
    }

    // ---- (1723) c214fb 食の 2 段の段 1 の 2 回目の直し（旗 StapleTwoTierStock の中）。事前登録 measurements/m1723_20261209_prereg_fb.txt。----
    // 期待は試験の側の手の算術と、試験が回した別の盤面（足りた月・較正の月）の記帳から作る。エンジンの関数は呼ばない。

    /// <summary>飢饉の盤面：パン・米・トウモロコシの在庫 0（作り手も外す）・頭で見える野菜とジャガイモを州の必要の和の 0.1 ずつ（作り手を外す）＝籠の全体が届かない。</summary>
    static (World W, Region R, double[] B) FamineMonth(double budgetPerHead, double mAll, NationConfig? nation = null, INationAgent? agent = null)
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId;
        double k = 0.1 * mAll;
        return Month([0, 0, 1, 1, 0], budgetPerHead, null, nation, agent, ins: true,
            board: rg =>
            {
                rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
                rg.Markets[veg].Stock = k / (1 - Wear(rg, veg));
                rg.Markets[pot].Stock = k / (1 - Wear(rg, pot));
            });
    }

    /// <summary>作者 2026-09-20 2' の番人 (d) の性質を籠 2 財以上で：同じ予算の POP が、足りた月（主食 5 財とも在庫 1e9）より飢饉の月に日用品と嗜好品の台帳（NeedMet）と満足度を上げない。
    /// 両方の盤面で判定する POP（予算が同じ）だけを比べる。前提：飢饉の月の FoodFill が足りた月より 0.1 以上低い・判定した POP が 3 以上。</summary>
    static void AssertFamineHold(string where, double budgetPerHead, NationConfig? nation = null, INationAgent? agent = null)
    {
        double mAll = MarketNeedOf(nation, agent);
        var (_, rf, _) = Month(Plenty, budgetPerHead, null, nation, agent);
        var (_, rs, _) = FamineMonth(budgetPerHead, mAll, nation, agent);
        int n = 0;
        for (int i = 0; i < rs.Pops.Count; i++)
        {
            if (!Judged(rs, i) || !Judged(rf, i)) continue;
            var f = rf.Pops[i]; var s = rs.Pops[i];
            n++;
            Assert.True(s.FoodFill < f.FoodFill - 0.1, $"{where}：前提が崩れた（{s.ClassName} の FoodFill 足りた月 {f.FoodFill}・飢饉の月 {s.FoodFill}）");
            Assert.True(s.NeedMet <= f.NeedMet + 1e-9 * Math.Max(1.0, f.NeedTotal), $"{where}：飢饉の月に浮いた主食の代金が日用品へ流れた（{s.ClassName} の NeedMet 足りた月 {f.NeedMet:R}・飢饉の月 {s.NeedMet:R}）");
            Assert.True(s.NeedFill <= f.NeedFill + 1e-9, $"{where}：飢饉の月に満足度が上がった（{s.ClassName} {f.NeedFill:R}→{s.NeedFill:R}）");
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
        AssertFamineHold("予算は安い食と好む食の費用の中点", 0.5 * (cMinOld + cPref));
        AssertFamineHold("予算は好む食の費用の 1.05 倍", 1.05 * cPref);
    }

    /// <summary>U2（門・(b) 2 回目の欲しい量の上限）：パン・米・トウモロコシの在庫 0・野菜とジャガイモの作り手を外す。判定する POP の予算 0（2 回目に何も買えない層）・他の POP は 1e12（縛られない層）。
    /// 較正の月（野菜とジャガイモ 1e9）で 2 回目に野菜で売れた量 rc0（縛られない層の残りの必要の和）を読み、2 回目の初めの野菜の残りを 0.5×rc0 に置く。
    /// 縛られない層は野菜で残りの半分を届き、ジャガイモは残りの必要まで＝ジャガイモの 2 回目＝0.5×rc0。直す前の形（min に今の残りが無い）は rc0×(1−0.5×rc0÷Rc)＝赤。</summary>
    [Fact]
    public void U2_旗Stock_予算の縛られたPOPと混ざる州で縛られないPOPは2回目に残りの必要を超えて買わない()
    {
        int veg = Catalog.VegetableId, pot = Catalog.PotatoId;
        Action<Region> noMaker = rg => rg.Producers.RemoveAll(s => s.GoodId == veg || s.GoodId == pot);
        var (wc, rc, _) = Month([0, 0, 1e9, 1e9, 0], 0, ins: true, board: noMaker);
        var ac = Instruments.F2Of(wc)!;
        double rc0 = ac.Got2Good[2];
        Assert.True(rc0 > 0 && ac.Got2Good[3] == 0 && ac.Unmet > 1e-3 * rc0, $"較正の月が立たない（2 回目の野菜 {rc0}・ジャガイモ {ac.Got2Good[3]}・縛られた層の不足 {ac.Unmet}）");
        double p1v = rc.Markets[veg].LastSold - rc0;
        var (w, _, _) = Month([0, 0, (p1v + 0.5 * rc0) / (1 - Wear(rc, veg)), 1e9, 0], 0, ins: true, board: noMaker);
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
        {
            var (_, rp, bp) = Month(Plenty, budget);
            var (_, ra, ba) = Month([0, 0, 0, 0, 0], budget);
            var (_, rb, bb) = FamineMonth(budget, mAll);
            var hp = HeldOf(rp, bp); var ha = HeldOf(ra, ba); var hb = HeldOf(rb, bb);
            int n = 0; double perHeadB = double.NaN;
            for (int i = 0; i < ra.Pops.Count; i++)
            {
                if (!Judged(ra, i) || !Judged(rp, i) || !Judged(rb, i)) continue;
                n++;
                double size = ra.Pops[i].Size;
                // 値の Assert を前提の Assert より先に置く（留めすぎの形は月末の残りの予算を 0 にする＝前提でなく値で赤にする）
                Rel(pLast * NeedSum * size, ha[i] - hp[i], 1e-9, $"在庫 0 の月の {ra.Pops[i].ClassName} の留め（2.0×1.10×人数）");
                double dB = (hb[i] - hp[i]) / size;
                Assert.True(dB > 0 && dB < pLast * NeedSum, $"一部が届く月の {rb.Pops[i].ClassName} の 1 人あたりの留め {dB:R} が (0, {pLast * NeedSum}) の外");
                // (1935) c273ff ㉜ の改め（旧：全ての POP が同じ割合で届く＝残りの必要 1.10×0.8）：1 回目の混ざりは POP の P で違う＝届いた量は POP ごと。
                //   留め＝その POP の届かなかった残りの必要（締めの FoodNeed−FoodMet・自給 0・肉は籠の外）×籠の主食の格の最も高い買い値（パン 2.0）。
                var pb = rb.Pops[i];
                Rel(pLast * (pb.FoodNeed - pb.FoodMet) / size, dB, 1e-9, $"一部が届く月の {pb.ClassName} の 1 人あたりの留め（届かなかった残りの必要 {(pb.FoodNeed - pb.FoodMet) / size:R}×2.0）");
                if (double.IsNaN(perHeadB)) perHeadB = dB; else Rel(perHeadB, dB, 1e-9, $"一部が届く月の 1 人あたりの留めがそろわない（{rb.Pops[i].ClassName}）");
                Assert.True(rp.Pops[i].RemainingBudget > 0 && ra.Pops[i].RemainingBudget > 0 && rb.Pops[i].RemainingBudget > 0,
                    $"前提が崩れた（予算が縛った・{ra.Pops[i].ClassName} の月末の残りの予算 足りた月 {rp.Pops[i].RemainingBudget}・在庫 0 {ra.Pops[i].RemainingBudget}・一部 {rb.Pops[i].RemainingBudget}）");
            }
            Assert.True(n >= 3, $"判定した POP が少ない {n}");
            _out.WriteLine($"判定した POP {n}・一部が届く月の 1 人あたりの留め {perHeadB:R}（在庫 0 の月は {pLast * NeedSum}）");
        }
    }

    /// <summary>U6（(1935) c273ff 腕の前の反証役の中 3 を受けて足した）：飢饉の守りの留めの単価は籠の主食の格の財の最も高い買い値（パン 2.0）で、
    /// 籠に入る肉（加工肉 3.0・干物 2.5＝パンより高い）の値では留めない。食の財の在庫を全て 0（作り手も外す）・予算は好む食の費用の 50 倍（縛らない）。
    /// 足りた月（食の財の在庫 1e9）との〈b−残りの予算−払い〉の差＝届かなかった残りの必要（主食の必要の和 1.10×人数＝肉は必要を足さない）×2.0（相対 1e-9）。
    /// 留めを籠の最後の財（最も高い肉）の買い値で掛ける形（(1935) の前の形）は 3.0×1.10×人数＝赤。</summary>
    [Fact]
    public void U6_籠に肉が入っても飢饉の守りは主食の格の最も高い買い値で留める()
    {
        var (cPref, _, _) = Costs([true, true, true, true, true]);
        double budget = 50 * cPref;
        int[] meats = [Catalog.PreservedMeatId, Catalog.DriedFishId];
        Action<Region> meatBoard(double stock) => rg =>
        {
            rg.Markets[Catalog.PreservedMeatId].Price = 3.0; rg.Markets[Catalog.DriedFishId].Price = 2.5;
            foreach (int g in meats) { rg.Markets[g].Stock = stock; if (stock == 0) rg.Producers.RemoveAll(s => s.GoodId == g); }
            if (stock == 0) rg.Producers.RemoveAll(s => Array.IndexOf(Staples, s.GoodId) >= 0);
            foreach (var g in rg.Goods) if (g.Id == Catalog.CannedFoodId) g.BaseNeed = 0;   // 缶詰は籠の外（発見の門に依らない盤面）
        };
        var (_, rp, bp) = Month(Plenty, budget, board: meatBoard(1e9), meat: true);
        var (_, ra, ba) = Month([0, 0, 0, 0, 0], budget, board: meatBoard(0), meat: true);
        var hp = HeldOf(rp, bp); var ha = HeldOf(ra, ba);
        int n = 0;
        for (int i = 0; i < ra.Pops.Count; i++)
        {
            if (!Judged(ra, i) || !Judged(rp, i)) continue;
            n++;
            double size = ra.Pops[i].Size;
            Rel(Px[0] * NeedSum * size, ha[i] - hp[i], 1e-9, $"在庫 0 の月の {ra.Pops[i].ClassName} の留め（2.0×1.10×人数・肉 3.0 の値で留めない）");
            Assert.True(rp.Pops[i].RemainingBudget > 0 && ra.Pops[i].RemainingBudget > 0, $"前提が崩れた（予算が縛った・{ra.Pops[i].ClassName}）");
        }
        Assert.True(n >= 3, $"判定した POP が少ない {n}");
    }

    /// <summary>U4（門・対称）：U1 の判定（予算は安い食と好む食の費用の中点）を、プレイヤー（NullAgent）の仏と AI（UtilityAgent）の日で同じ Assert。</summary>
    [Fact]
    public void U4_旗Stock_プレイヤーの仏とAIの日で同じ式_飢饉の月の留め()
    {
        var (cPref, cMinOld, _) = Costs([true, true, true, true, true]);
        AssertFamineHold("仏", 0.5 * (cMinOld + cPref), NationConfig.France(), new NullAgent());
        AssertFamineHold("日", 0.5 * (cMinOld + cPref), NationConfig.Japan(), new UtilityAgent());
    }
}
