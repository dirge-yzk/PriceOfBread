using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(1734) c218so 食の 2 段の段 1 の 2 回目の配り（旗 StapleTwoTierSpread）の機構の試験 T1〜T6。事前登録 measurements/m1734_20261209_prereg_so.txt。
/// 盤面は英国（T6 は仏と日）の開幕の首都の州（単一の州）に、主食 5 財の値・在庫・POP の貯蓄を置いた 1 か月（EconomyStep.Run）。商人の取り分・専売・買い占めを 0 にした＝買い値は m.Price。
/// 期待はエンジンの関数を呼ばず、試験が置いた在庫と、試験が回した較正の月の記帳（計器 f2_s の 2 回目に売れた量・LastDemand・LastSold）から書き下す。</summary>
[Collection("Instruments")]
public class StapleSpreadTests
{
    readonly ITestOutputHelper _out;
    public StapleSpreadTests(ITestOutputHelper o) => _out = o;

    static readonly int[] Staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly double[] E = [0.55, 0.20, 0.25, 0.06, 0.04];   // goods.json の主食 5 財の基礎の必要量（literal）
    static readonly double[] Px = [2.0, 1.5, 0.5, 0.6, 0.7];        // 試験が置く値（パンが最も高く野菜が最も安い）

    static bool Judged(Region r, int i)
    {
        var p = r.Pops[i];
        if (!(p.Size > 1e-6) || p.ClassId == PopClass.Peasant || i == r.InvestorPopIndex) return false;   // (2104) c315ss 自給の担い手＝農民（割合の基準の欄は消えた）
        foreach (var s in r.Producers) if (s.OwnerPopIndex == i) return false;
        return true;
    }

    static void NoStapleMaker(Region r) => r.Producers.RemoveAll(s => Array.IndexOf(Staples, s.GoodId) >= 0);

    static void Board(World w, Action<Coefficients>? coef)
    {
        w.Coef.MerchantMargin = 0; w.Coef.PanicBuyWeight = 0;
        coef?.Invoke(w.Coef);
        var r = w.Region;
        r.ArableLand = 1e9; r.HarvestFactor = 1.0; r.WeatherBandFactor = 1.0; r.StateMonopolyMargins = null;
        NoStapleMaker(r);   // 主食 5 財の作り手を外す＝1 回目に買える量は試験が置いた在庫だけ
    }

    /// <summary>1 か月だけ消費を回す。stock＝主食 5 財の在庫・budgetPerHead＝判定する POP の 1 人あたりの貯蓄・otherBudget＝他の POP の貯蓄。</summary>
    static (World W, Region R) Month(double[] stock, double budgetPerHead, Action<Coefficients>? coef = null, NationConfig? nation = null, INationAgent? agent = null,
        bool ins = false, double[]? px = null, double otherBudget = 1e12, Func<World, Action>? guard = null, bool otherPerHead = false)
    {
        bool saved = Instruments.On;
        Instruments.On = ins;
        try
        {
            var w = new Simulation((nation ?? NationConfig.Britain()).ToScenario(41), agent ?? new NullAgent()).World;
            Board(w, coef);
            var r = w.Region;
            for (int i = 0; i < 5; i++) { r.Markets[Staples[i]].Price = (px ?? Px)[i]; r.Markets[Staples[i]].Stock = stock[i]; }
            StapleTwoTierTests.NoMeat(r);   // (1935) c273ff ㉜ の改め：肉 3 財を籠に効かせない盤面（StapleTwoTierTests.NoMeat の注）
            for (int i = 0; i < r.Pops.Count; i++) r.Pops[i].SetSavings(Judged(r, i) ? budgetPerHead * r.Pops[i].Size : otherPerHead ? otherBudget * r.Pops[i].Size : otherBudget);   // (1769) otherPerHead＝判定しない POP も 1 人あたり
            var post = guard?.Invoke(w);   // (1769) 保存の確かめ（月の前に基準を取り、月の後に確かめる）
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            post?.Invoke();
            return (w, r);
        }
        finally { Instruments.On = saved; }
    }

    static double Wear(Region r, int g) => r.Goods.First(x => x.Id == g).WearRatePerMonth;

    static void Rel(double expect, double actual, double tol, string what)
        => Assert.True(Math.Abs(expect - actual) <= tol * Math.Max(1e-12, Math.Abs(expect)), $"{what}：期待 {expect:R}／実際 {actual:R}");

    // ---------------------------------------------------------------- T1
    /// <summary>T1（門・往復）：主食 5 財の作り手を外し、パン・米・野菜の在庫 0・ジャガイモとトウモロコシの在庫 1（どちらも必要より少ない）・予算は全て 1e12（λ＝1）。
    /// ジャガイモとトウモロコシの値を月ごとに 0.60／0.61 と入れ替えて 6 か月回す（値と在庫と貯蓄は試験が毎月置き直す）。
    /// 2 財の LastDemand の隣り合う月の比（大÷小）の最大が 8 未満。旗 0（最も安い財に届かない残りの全てを記す）は 8 以上＝対照（盤面が往復を立てる）。</summary>
    [Fact]
    public void T1_値の近い2財が月ごとに最安を入れ替えても記した需要の月の比は8倍の線を越えない()
    {
        double s1 = MaxSwing();
        _out.WriteLine($"隣り合う月の LastDemand の比の最大：{s1:G6}");
        Assert.True(s1 < 8, $"記した需要の月の比の最大が 8 倍の線を越えた（{s1:G6}）");
    }

    static double MaxSwing()
    {
        bool saved = Instruments.On;
        Instruments.On = false;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            Board(w, null);
            var r = w.Region;
            int pot = Catalog.PotatoId, mz = Catalog.MaizeId;
            double[]? prev = null; double worst = 1; int pairs = 0;
            for (int k = 0; k < 6; k++)
            {
                double[] px = [2.0, 1.5, 1.0, k % 2 == 0 ? 0.60 : 0.61, k % 2 == 0 ? 0.61 : 0.60];
                double[] st = [0, 0, 0, 1, 1];
                for (int i = 0; i < 5; i++) { r.Markets[Staples[i]].Price = px[i]; r.Markets[Staples[i]].Stock = st[i]; }
                foreach (var p in r.Pops) p.SetSavings(1e12);
                EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
                double[] cur = [r.Markets[pot].LastDemand, r.Markets[mz].LastDemand];
                if (prev is not null)
                    for (int j = 0; j < 2; j++)
                    {
                        double a = prev[j], b = cur[j], lo = Math.Min(a, b), hi = Math.Max(a, b);
                        double ratio = lo > 0 ? hi / lo : double.PositiveInfinity;
                        if (!(ratio <= worst)) worst = ratio;
                        pairs++;
                    }
                prev = cur;
            }
            Assert.True(pairs == 10, $"対照：比べた組 {pairs}");
            return worst;
        }
        finally { Instruments.On = saved; }
    }

    // ---------------------------------------------------------------- T2・T4・T6 の盤面
    /// <summary>較正の月（パンと米の在庫 0・野菜とジャガイモとトウモロコシ 1e9）で、2 回目に野菜で売れた量 rc0（縛られない層の 2 回目の残りの必要の和）と、
    /// 3 財の 1 回目の需要 d1（LastDemand−2 回目に売れた量）と 1 回目に売れた量 p1 を読む。次の月に 3 財の在庫を p1＋f×rc0（傷みを戻した量）に置く
    /// ＝2 回目の初めの残りが f×rc0。2 回目の記した需要＝その月の LastDemand−較正の月の 1 回目の需要（パンと米は 1 回目に在庫 0＝較正の月の LastDemand−0）。</summary>
    static (double Rc0, double[] D2, double[] Got2, double[] Rest2, double Unmet1) Spread3(double fv, double fp, double fm, double judgedBudget,
        Action<Coefficients>? coef = null, NationConfig? nation = null, INationAgent? agent = null)
    {
        var (wc, rc) = Month([0, 0, 1e9, 1e9, 1e9], judgedBudget, coef, nation, agent, ins: true);
        var ac = Instruments.F2Of(wc)!;
        double rc0 = ac.Got2Good[2];
        Assert.True(rc0 > 0 && ac.Got2Good[3] == 0 && ac.Got2Good[4] == 0, $"較正の月が立たない（2 回目の野菜 {rc0}・ジャガイモ {ac.Got2Good[3]}・トウモロコシ {ac.Got2Good[4]}）");
        var d1 = new double[5]; var st = new double[5]; double[] f = [0, 0, fv, fp, fm];
        for (int k = 0; k < 5; k++)
        {
            int g = Staples[k];
            d1[k] = rc.Markets[g].LastDemand - ac.Got2Good[k];
            st[k] = k < 2 ? 0 : (rc.Markets[g].LastSold - ac.Got2Good[k] + f[k] * rc0) / (1 - Wear(rc, g));
        }
        var (w, r) = Month(st, judgedBudget, coef, nation, agent, ins: true);
        var a = Instruments.F2Of(w)!;
        var d2 = new double[5]; var got = new double[5]; var rest = new double[5];
        for (int k = 0; k < 5; k++) { d2[k] = r.Markets[Staples[k]].LastDemand - d1[k]; got[k] = a.Got2Good[k]; rest[k] = a.Rest2Good[k]; }
        return (rc0, d2, got, rest, ac.Unmet);
    }

    static void AssertIdentity(string where, double fv, double fp, double fm, (double Rc0, double[] D2, double[] Got2, double[] Rest2, double Unmet1) t)
    {
        double[] f = [0, 0, fv, fp, fm];
        for (int k = 2; k < 5; k++) Rel(f[k] * t.Rc0, t.Rest2[k], 1e-6, $"{where}：対照 2 回目の初めの残りの在庫（置いた {f[k]}×rc0・財 {k}）");
        double sold = t.Got2.Sum(), restSum = t.Rest2.Sum(), rec = t.D2.Sum();
        Rel(restSum, sold, 1e-6, $"{where}：2 回目に売れた量の和が残りの在庫の和（籠の全体が足りない＝全て買われる）");
        double unmet = t.Rc0 - sold;   // 届かない残りの必要（縛られない層の 2 回目の残り−2 回目に買えた量）
        Assert.True(unmet > 0.1 * t.Rc0, $"{where}：対照 届かない残りが立たない {unmet}");
        Rel(sold + unmet, rec, 1e-9, $"{where}：記した需要の和＝買えた量＋届かない残りの必要");
        Assert.True(t.D2[2] < t.Rc0 - 0.1 * unmet, $"{where}：最も安い野菜に残りの必要の全てが記された（{t.D2[2]:R}・rc0 {t.Rc0:R}）");
        // (1935) c273ff ㉜ の改め（旧：どの財にも届かない残りの分が記される＝市場の必要の和の割合）＝新しい規則の式：届かない残りは財ごとの 1 回目の残り R_j の比で記す。
        //   この盤面の 1 回目の残りはパンと米（在庫 0）だけ（野菜・ジャガイモ・トウモロコシは 1 回目に較正の月と同じだけ売れる）＝3 財には記さず、パンと米に e の比 0.55:0.20 で記す（予算 1e12＝P は桁で大きい・手の算術）。
        for (int k = 2; k < 5; k++)
            Assert.True(Math.Abs(t.D2[k] - t.Rest2[k]) <= 1e-9 * unmet, $"{where}：1 回目に残りの無い財 {k} に届かない残りが記された（記した {t.D2[k]:R}・残りの在庫 {t.Rest2[k]:R}）");
        Assert.True(t.D2[0] > 1e-6 * unmet && t.D2[1] > 1e-6 * unmet, $"{where}：パンと米に届かない残りが記されない（{t.D2[0]:R}・{t.D2[1]:R}）");
        Rel(0.55 / 0.20, t.D2[0] / t.D2[1], 1e-6, $"{where}：パンと米に記した届かない残りの比＝1 回目の残りの比（e の比）");
    }

    // ---------------------------------------------------------------- T2
    /// <summary>T2（門・二重計上なし）：2 回目の初めの残りの在庫を野菜 0.1・ジャガイモ 0.3・トウモロコシ 0.2（×rc0）に置く（籠の全体が足りない・届かない残り 0.4×rc0）。
    /// 旗 1：5 財の 2 回目の記した需要の和＝2 回目に買えた量＋届かない残りの必要（1e-9）・どの財にも届かない残りの分が記される・最も安い財に全てを記さない。
    /// 旗 0（最も安い財に残りの全て＋次の財に残りの在庫）は記した需要の和が rc0＋0.5×rc0＝対照で赤を確かめる（旗 0 は二重計上を持つ）。</summary>
    [Fact]
    public void T2_記した需要の和は買えた量と届かない残りの必要の和()
    {
        var t1 = Spread3(0.1, 0.3, 0.2, 1e12);
        AssertIdentity("英", 0.1, 0.3, 0.2, t1);
        _out.WriteLine($"記した需要の和−rc0 {t1.D2.Sum() - t1.Rc0:G6}");
    }

    // ---------------------------------------------------------------- T3
    /// <summary>T3（門・飢饉の月の留め＝作者 2026-09-20 の番人の性質）：主食 5 財の在庫 0（作り手も外す）の月は、在庫 1e9 の月より、判定する POP の日用品の NeedMet と満足度が上がらない。
    /// 予算は好む食の費用の 1.05 倍（1 人あたり）。旗 1 と旗 0 の両方。留めを外す形は赤。</summary>
    [Fact]
    public void T3_旗1でも主食の在庫切れの月に浮いた主食の代金が日用品へ流れない()
    {
        double cPref = 0; for (int i = 0; i < 5; i++) cPref += E[i] * Px[i];
        {
            var (_, rf) = Month([1e9, 1e9, 1e9, 1e9, 1e9], 1.05 * cPref);
            var (_, rs) = Month([0, 0, 0, 0, 0], 1.05 * cPref);
            int n = 0;
            for (int i = 0; i < rs.Pops.Count; i++)
            {
                if (!Judged(rs, i) || !Judged(rf, i)) continue;
                var f = rf.Pops[i]; var s = rs.Pops[i];
                n++;
                Assert.True(s.FoodFill < f.FoodFill - 0.1, $"前提が崩れた（{s.ClassName} の FoodFill 足りた月 {f.FoodFill}・飢饉の月 {s.FoodFill}）");
                Assert.True(s.NeedMet <= f.NeedMet + 1e-9 * Math.Max(1.0, f.NeedTotal), $"飢饉の月に浮いた主食の代金が日用品へ流れた（{s.ClassName} の NeedMet {f.NeedMet:R}→{s.NeedMet:R}）");
                Assert.True(s.Satisfaction <= f.Satisfaction + 1e-9, $"飢饉の月に満足度が上がった（{s.ClassName} {f.Satisfaction:R}→{s.Satisfaction:R}）");
            }
            Assert.True(n >= 3, $"判定した POP が少ない {n}");
        }
    }

    // ---------------------------------------------------------------- T4
    /// <summary>T4（門・(b) 配りの分母）：判定する POP の予算 0（家計の借りも 0＝2 回目に何も買えない層）・他の POP は 1e12（縛られない層）。
    /// 2 回目の初めの残りの在庫を野菜 0.2・ジャガイモ 0.4・トウモロコシ 0.3（×rc0・中の財も足りない・和 0.9×rc0＜縛られない層の残りの必要 rc0）に置く。
    /// 2 回目に売れた量の和＝min(残りの在庫の和, 縛られない層の残りの必要の和)＝残りの在庫の和。縛られた層を配りの分母に入れる形はジャガイモとトウモロコシが売れ残る＝赤。</summary>
    [Fact]
    public void T4_予算0の層が混ざる州で2回目に売れた量の和は残りの在庫の和と縛られない層の残りの必要の小さい方()
    {
        Action<Coefficients> noDebt = c => c.PopDebtDriven = 0;
        var t = Spread3(0.2, 0.4, 0.3, 0, noDebt);
        Assert.True(t.Unmet1 > 1e-3 * t.Rc0, $"対照：較正の月に縛られた層の不足が立たない {t.Unmet1}");
        double[] f = [0, 0, 0.2, 0.4, 0.3];
        for (int k = 2; k < 5; k++) Rel(f[k] * t.Rc0, t.Rest2[k], 1e-6, $"対照 2 回目の初めの残りの在庫（置いた {f[k]}×rc0・財 {k}）");
        double expect = Math.Min(t.Rest2.Sum(), t.Rc0);
        Rel(expect, t.Got2.Sum(), 1e-6, "2 回目に売れた量の和＝min(残りの在庫の和, 縛られない層の残りの必要の和)");
        Rel(0.4 * t.Rc0, t.Got2[3], 1e-6, "中の財（ジャガイモ）は残りの在庫まで売れる");
    }

    /// <summary>T4b（門・(b) の段差なし＝追記 2）：T4 と同じ盤面で、判定する POP の予算を 1 人あたり 1e-9（家計の借りも 0＝2 回目にごく少しだけ買える層）にする。
    /// 配りの分母はその層の買える分 min(R, 予算÷最初の財の買い値) だけ＝2 回目に売れた量の和＝min(残りの在庫の和, rc0)（1e-6）。
    /// 予算が正なら残りの必要の全量を分母に入れる形（前半の形）は、縛られた層の残りの必要（較正の月の不足＞1e-3×rc0）で配りが薄まり売れ残る＝赤。</summary>
    [Fact]
    public void T4b_予算がごく小さい層が混ざる州でも2回目に売れた量の和は残りの在庫の和と残りの必要の小さい方()
    {
        Action<Coefficients> noDebt = c => c.PopDebtDriven = 0;
        var t = Spread3(0.2, 0.4, 0.3, 1e-9, noDebt);
        Assert.True(t.Unmet1 > 1e-3 * t.Rc0, $"対照：較正の月に縛られた層の不足が立たない {t.Unmet1}");
        double[] f = [0, 0, 0.2, 0.4, 0.3];
        for (int k = 2; k < 5; k++) Rel(f[k] * t.Rc0, t.Rest2[k], 1e-6, $"対照 2 回目の初めの残りの在庫（置いた {f[k]}×rc0・財 {k}）");
        double expect = Math.Min(t.Rest2.Sum(), t.Rc0);
        Rel(expect, t.Got2.Sum(), 1e-6, "2 回目に売れた量の和＝min(残りの在庫の和, 残りの必要の和)");
    }

    // ---------------------------------------------------------------- T5
    /// <summary>T5（門・端）：主食 5 財の在庫 0・値 0・全ての POP の予算 0 の月と、同じ盤面で判定しない POP だけ予算 1e12 の月。旗 1 で、市場の値・在庫・LastDemand・LastShortage と
    /// POP の FoodMet・FoodFill・残りの予算・満足度に非有限が 0。</summary>
    [Fact]
    public void T5_在庫0値0予算0でも非有限が出ない()
    {
        foreach (double other in new[] { 0.0, 1e12 })
        {
            var (_, r) = Month([0, 0, 0, 0, 0], 0, px: [0, 0, 0, 0, 0], otherBudget: other);
            int bad = 0, seen = 0;
            foreach (var m in r.Markets) { seen++; if (!double.IsFinite(m.Price) || !double.IsFinite(m.Stock) || !double.IsFinite(m.LastDemand) || !double.IsFinite(m.LastShortage)) bad++; }
            foreach (var p in r.Pops) { seen++; if (!double.IsFinite(p.FoodMet) || !double.IsFinite(p.FoodFill) || !double.IsFinite(p.RemainingBudget) || !double.IsFinite(p.Satisfaction)) bad++; }
            Assert.True(seen > 10, $"対照：読んだ数 {seen}");
            Assert.True(bad == 0, $"他の POP の予算 {other}：非有限 {bad}");
        }
    }

    // ---------------------------------------------------------------- T6
    /// <summary>T6（門・対称と保存）：プレイヤーの仏（NullAgent）と AI の日（UtilityAgent）で T2 と同じ式（記した需要の和＝買えた量＋届かない残り）。
    /// 主食 5 財の在庫 0 の首都で旗 1 のまま 1 四半期回しても、貨幣・人口・財の収支が閉じ、在庫は負にならず有限（前提：締めの後の不足が正・2 回目に買った量が正）。</summary>
    [Fact]
    public void T6_仏と日で同じ式_保存_主食5財の在庫0の首都で1四半期回しても貨幣と人口と財の収支が閉じる()
    {
        AssertIdentity("仏", 0.1, 0.3, 0.2, Spread3(0.1, 0.3, 0.2, 1e12, null, NationConfig.France(), new NullAgent()));
        AssertIdentity("日", 0.1, 0.3, 0.2, Spread3(0.1, 0.3, 0.2, 1e12, null, NationConfig.Japan(), new UtilityAgent()));
        foreach (var (name, cfg, agent) in new (string, NationConfig, Func<INationAgent>)[] { ("仏", NationConfig.France(), () => new NullAgent()), ("日", NationConfig.Japan(), () => new UtilityAgent()) })
        {
            bool saved = Instruments.On;
            Instruments.On = true;
            try
            {
                var sim = new Simulation(cfg.ToScenario(41), agent());
                var w = sim.World;
                foreach (int g in Staples) { w.Region.Markets[g].Stock = 0; w.Region.Markets[g].PrevStock = 0; }
                var mc = new MoneyConservation(w);
                var pc = new PopulationConservation(w);
                sim.Run(1);
                mc.Check(w);
                pc.Check(w);
                new GoodsBalance().Check(w);
                foreach (var rr in w.Regions) foreach (var m in rr.Markets) Assert.True(m.Stock >= 0 && double.IsFinite(m.Stock), $"{name}：{rr.Name} の在庫 {m.Stock}");
                var a = Instruments.F2Of(w);
                Assert.True(a is not null && a.Got2 > 0 && a.Unmet > 0, $"{name}：前提が崩れた：2 回目に買った量 {a?.Got2}・締めの後の不足 {a?.Unmet}");
            }
            finally { Instruments.On = saved; }
        }
    }

    // ---------------------------------------------------------------- (1769) c228fq (b′)
    // 事前登録 measurements/m1769_20261210_prereg_fq.txt（追記 1 で B1・B3 の盤面を改めた）。一部だけ縛られる層（2 回目の初めの予算が残りの必要×最も安い財の買い値には届くが、籠の値には届かない層）の盤面。
    // 縛られる組＝判定しない POP（州の残りの必要の大半）に 1 人あたりの貯蓄 b を段に分けて置く・縛られない組＝判定する POP（1e12）。家計の借りは 0（PopDebtDriven＝0）。

    static readonly double[] Levels = Enumerable.Range(0, 121).Select(k => 0.2 + 0.01 * k).ToArray();   // 縛られる組の 1 人あたりの貯蓄の段（試験の盤面の値）
    static readonly double[] PxB = [0.45, 0.45, 0.5, 0.6, 0.7];   // パンと米（在庫 0）を野菜より安く置く＝好む食の費用≦安い食の費用＝λ＝1（1 回目は較正の月と本番の月で同じ）・2 回目の最初の財の買い値 bp0＝0.45

    readonly record struct BindRun(double Rc0u, double Rcb, double BoundUnmetA, double[] Got2, double[] Rest2, double BoundUnmet, double FreeUnmet);

    /// <summary>締めの後の食の不足 FoodNeed−FoodMet の和（判定する POP・それ以外）。</summary>
    static (double J, double U) Unmet(Region r)
    {
        double j = 0, u = 0;
        for (int i = 0; i < r.Pops.Count; i++) { double d = r.Pops[i].FoodNeed - r.Pops[i].FoodMet; if (!(d > 0)) continue; if (Judged(r, i)) j += d; else u += d; }
        return (j, u);
    }

    /// <summary>較正の月 2 本（縛られる組の貯蓄 0 と b・野菜とジャガイモとトウモロコシの在庫 1e9＝2 回目は野菜だけ）と本番の月 1 本。
    /// 本番の 2 回目の初めの残りの在庫を f×rcb（rcb＝貯蓄 b の較正の月の 2 回目の野菜＝縛られない組の残りの必要＋縛られる組が野菜の値で買える量）に置く（1 回目に売れた量は較正の月と同じ）。</summary>
    static BindRun Bind(double[] f, double b, Func<World, Action>? guard = null, Action<Region>? inspect = null)
    {
        Action<Coefficients> noDebt = c => c.PopDebtDriven = 0;
        double[] big = [0, 0, 1e9, 1e9, 1e9];
        var (w0, _) = Month(big, 1e12, noDebt, ins: true, px: PxB, otherBudget: 0);
        double rc0u = Instruments.F2Of(w0)!.Got2Good[2];
        var (wa, ra) = Month(big, 1e12, noDebt, ins: true, px: PxB, otherBudget: b, otherPerHead: true);
        var aa = Instruments.F2Of(wa)!;
        double rcb = aa.Got2Good[2];
        Assert.True(rc0u > 0 && rcb >= rc0u && aa.Got2Good[3] == 0 && aa.Got2Good[4] == 0, $"較正の月が立たない（rc0u {rc0u}・rcb {rcb}・ジャガイモ {aa.Got2Good[3]}・トウモロコシ {aa.Got2Good[4]}）");
        var st = new double[5];
        for (int k = 2; k < 5; k++) { int g = Staples[k]; st[k] = (ra.Markets[g].LastSold - aa.Got2Good[k] + f[k] * rcb) / (1 - Wear(ra, g)); }
        var (w, r) = Month(st, 1e12, noDebt, ins: true, px: PxB, otherBudget: b, otherPerHead: true, guard: guard);
        inspect?.Invoke(r);
        var a = Instruments.F2Of(w)!;
        var got = new double[5]; var rest = new double[5];
        for (int k = 0; k < 5; k++) { got[k] = a.Got2Good[k]; rest[k] = a.Rest2Good[k]; }
        var (j, u) = Unmet(r);
        return new BindRun(rc0u, rcb, Unmet(ra).U, got, rest, u, j);
    }

    /// <summary>一部だけ縛られる段：較正の月（最も安い在庫の財〔野菜〕が十分）に縛られる組が足り（予算≧R×野菜の買い値≧R×bp0）、本番の月の縛られる組の不足が
    /// 最も高い段の不足（縛られない＝在庫の割り当てだけの不足）より多い（予算＜籠の値で R を買う費用）。</summary>
    static bool Partial(BindRun t, double unboundLevel) => t.BoundUnmetA <= 1e-9 * t.Rcb && t.BoundUnmet > unboundLevel + 1e-6 * t.Rcb;

    /// <summary>(b′) B1（門・一部だけ縛られる層）：値は PxB。2 回目の初めの残りの在庫を野菜 0.2・ジャガイモ 0.4・トウモロコシ 0.3（×rcb）。
    /// 全ての段で、2 回目に売れ残り（残りの在庫の和−2 回目に売れた量の和＝実際に移った量）と縛られない組の不足が同居しない＝
    /// 2 回目に売れた量の和＝min(残りの在庫の和, 縛られない組の残りの必要＋縛られる組が籠の値で買える量)（縛られない組に不足が残る段は残りの在庫の和・1e-6）。
    /// 対照：一部だけ縛られる段が 1 つ以上・そのうち縛られない組に不足が残る段が 1 つ以上・最も高い 2 段で縛られる組の不足が同じ。
    /// 最も安い財の値で縛る形（(1735) の形）は、一部だけ縛られる層が F2Q に届く前に予算が尽き高い財が売れ残る＝赤（突然変異 μ1）。</summary>
    [Fact]
    public void B1_一部だけ縛られる層が混ざる州で2回目に売れた量の和は残りの在庫の和_最も安い財の値で縛る形は売れ残る()
    {
        double[] f = [0, 0, 0.2, 0.4, 0.3];
        var ts = Levels.Select(b => Bind(f, b)).ToArray();
        double top = ts[^1].BoundUnmet;
        Rel(ts[^2].BoundUnmet, top, 1e-6, "対照：最も高い 2 段で縛られる組の不足が同じ（縛られない＝在庫の割り当てだけの不足）");   // (1935) c273ff ㉜ の改め：対照の幅 1e-9→1e-6（新しい規則は混ざりが L＝min(b, 稼ぎ＋b×r) を通して段の b で動く＝段 1.39 と 1.40 の差は相対 2.5e-7・Partial の余り 1e-6×rcb の内）
        int partial = 0, partialShort = 0;
        for (int l = 0; l < Levels.Length; l++)
        {
            double b = Levels[l]; var t = ts[l];
            for (int k = 2; k < 5; k++) Rel(f[k] * t.Rcb, t.Rest2[k], 1e-2, $"段 {b:G4}：対照 2 回目の初めの残りの在庫（置いた {f[k]}×rcb・財 {k}）");   // (1935) c273ff ㉜ の改め：盤面の対照の幅 1e-6→1e-2（自給のある POP の P は自給を安い食の単価〔在庫で詰める〕で数える＝較正の月と本番の月で在庫が違うと 1 回目の混ざりが動き、残りの在庫が 0.3% ずれる・下の Assert は計器の実際の残り Rest2 で読む）
            double restSum = t.Rest2.Sum(), sold = t.Got2.Sum(), unsold = restSum - sold;
            bool part = Partial(t, top), freeShort = t.FreeUnmet > 1e-6 * t.Rcb;
            if (part) { partial++; if (freeShort) partialShort++; }
            _out.WriteLine($"段 {b:G4}：rc0u {t.Rc0u:G6}・rcb {t.Rcb:G6}・較正の縛られる組の不足 {t.BoundUnmetA:G6}・本番の縛られる組の不足 {t.BoundUnmet:G6}・縛られない組の不足 {t.FreeUnmet:G6}・売れた {sold:G6}・残りの在庫 {restSum:G6}・一部 {part}");
            if (freeShort) Rel(restSum, sold, 1e-6, $"段 {b:G4}：縛られない組に不足 {t.FreeUnmet:G6} が残るのに 2 回目に在庫が売れ残った（売れ残り {unsold:G6}・一部 {part}）");
        }
        Assert.True(partial >= 1 && partialShort >= 1, $"対照：一部だけ縛られる段 {partial}・そのうち縛られない組に不足が残る段 {partialShort}");
    }

    /// <summary>(b′) B4（門・縛りすぎない）：籠の全体が足りる盤面（2 回目の初めの残りの在庫を野菜 0.3・ジャガイモ 0.4・トウモロコシ 0.6〔×rcb〕＝届かない残り 0）。
    /// 一部だけ縛られる段（較正の月に縛られる組が足りる）で、締めの後に不足が残る縛られる組の POP は、主食に払った額（財ごとの PopBought×試験が置いた値の和）が月初に置いた貯蓄 b×人数に届く（1e-6）＝籠の値で買える量を買い切る。
    /// 対照：その POP が 1 つ以上・その段で 2 回目に在庫が売れ残る。籠の最も高い買い値で縛る形・二分の向きを違えた形は予算を余して不足を残す＝赤（μ2・μ4）。</summary>
    [Fact]
    public void B4_籠の全体が足りる州で不足が残る縛られる層は籠の値で買える量を買い切る_縛りすぎる形は予算を余す()
    {
        double[] f = [0, 0, 0.3, 0.4, 0.6];
        int n = 0;
        foreach (double b in Levels)
        {
            var rows = new List<(string Cls, double Unmet, double Spent, double Sav)>();
            var t = Bind(f, b, inspect: r =>
            {
                for (int i = 0; i < r.Pops.Count; i++)
                {
                    var p = r.Pops[i];
                    if (Judged(r, i) || !(p.Size > 1e-6) || !(p.FoodNeed - p.FoodMet > 1e-9 * p.FoodNeed)) continue;
                    if (i == r.InvestorPopIndex) continue;   // 投資家は貯蓄の一部（1−IndInvestmentFrac）だけを月の予算にする（貯蓄 b×人数が予算でない）＝読まない
                    double spent = 0;
                    for (int k = 0; k < 5; k++) if (r.Markets[Staples[k]].PopBought is { } pb && i < pb.Length) spent += pb[i] * PxB[k];
                    rows.Add((p.ClassName, p.FoodNeed - p.FoodMet, spent, b * p.Size));
                }
            });
            if (!(t.BoundUnmetA <= 1e-9 * t.Rcb) || rows.Count == 0) continue;   // 一部だけ縛られる段（較正の月に縛られる組が足りる＝予算≧R×最も安い在庫の財の買い値）だけを読む
            Assert.True(t.Rest2.Sum() - t.Got2.Sum() > 1e-6 * t.Rcb, $"段 {b:G4}：対照 2 回目に在庫が売れ残らない（籠の全体が足りる盤面でない）");
            foreach (var (cls, unmet, spent, sav) in rows)
            {
                n++;
                _out.WriteLine($"段 {b:G4}：{cls} 不足 {unmet:G6}・主食に払った額 {spent:G8}・貯蓄 {sav:G8}");
                Assert.True(spent >= (1 - 1e-6) * sav, $"段 {b:G4}：{cls} は不足 {unmet:G6} を残して主食に {spent:R}（貯蓄 {sav:R}）しか払わない");
            }
        }
        Assert.True(n >= 1, $"対照：不足が残る縛られる組の POP が無い（{n}）");
    }

    /// <summary>(b′) B2（門・縛りが効かない時は変わらない）：野菜・ジャガイモ・トウモロコシの在庫 1e9（2 回目は最も安い野菜だけ・籠の値＝最も安い買い値）・パンの値 6.0（籠の最も高い買い値）。
    /// 判定する POP の 1 人あたりの貯蓄を好む食の費用（試験の値と goods.json の基礎の必要量）の 1.1 倍に置く＝籠の値で残りの必要を買える。判定する POP の締めの後の不足 0・2 回目に売れた量は野菜だけ（(1735) の形と同じ）。
    /// 籠の値ではなく籠の最も高い財の値で縛る形は、その層を縛って不足を残す＝赤（突然変異 μ2）。</summary>
    [Fact]
    public void B2_全ての層の予算が籠の費用以上なら縛らない_籠の最も高い財の値で縛る形は不足を残す()
    {
        double[] px = [6.0, 1.5, 0.5, 0.6, 0.7];
        double cPref = 0; for (int i = 0; i < 5; i++) cPref += E[i] * px[i];
        var (w, r) = Month([0, 0, 1e9, 1e9, 1e9], 1.1 * cPref, c => c.PopDebtDriven = 0, ins: true, px: px);
        var a = Instruments.F2Of(w)!;
        var (uj, _) = Unmet(r);
        int n = 0; double need = 0;
        for (int i = 0; i < r.Pops.Count; i++) if (Judged(r, i)) { n++; need += r.Pops[i].FoodNeed; }
        _out.WriteLine($"判定の POP {n}・必要 {need:G6}・不足 {uj:G6}・2 回目 野菜 {a.Got2Good[2]:G6}・ジャガイモ {a.Got2Good[3]:G6}・トウモロコシ {a.Got2Good[4]:G6}");
        Assert.True(n >= 3 && need > 0 && a.Got2Good[2] > 0, $"対照：判定の POP {n}・必要 {need}・2 回目の野菜 {a.Got2Good[2]}");
        Assert.True(uj <= 1e-9 * need, $"籠の値で買える層に不足が残った {uj:R}（必要 {need:R}）");
        Assert.True(a.Got2Good[3] == 0 && a.Got2Good[4] == 0, $"2 回目に野菜より高い財が売れた（ジャガイモ {a.Got2Good[3]}・トウモロコシ {a.Got2Good[4]}）");
    }

    /// <summary>(b′) B3（門・保存）：B1 の全ての段の本番の月で、基礎貨幣（MoneyConservation）が閉じ、主食 5 財の 2 回目に売れた量が 2 回目の初めの在庫を超えず、
    /// 在庫が負にならず POP の残りの予算が丸めの外で負にならず（−1e-9）有限。対照：一部だけ縛られる段が 1 つ以上（B1 と同じ判定）。
    /// （GoodsBalance は月 1 本の EconomyStep では前の在庫が置かれない市場があり使えない＝主食の売れた量≦在庫で読む）</summary>
    [Fact]
    public void B3_一部だけ縛られる層が混ざる州で貨幣と財の収支が閉じる()
    {
        double[] f = [0, 0, 0.2, 0.4, 0.3];
        var ts = new List<BindRun>();
        foreach (double b in Levels)
        {
            var t = Bind(f, b, guard: w =>
            {
                var mc = new MoneyConservation(w);
                return () =>
                {
                    mc.Check(w);
                    foreach (var m in w.Region.Markets) Assert.True(m.Stock >= 0 && double.IsFinite(m.Stock), $"段 {b}：在庫 {m.Stock}");
                    foreach (var p in w.Region.Pops) Assert.True(p.RemainingBudget >= -1e-9 && double.IsFinite(p.RemainingBudget), $"段 {b}：{p.ClassName} の残りの予算 {p.RemainingBudget}");
                };
            });
            for (int k = 0; k < 5; k++) Assert.True(t.Got2[k] >= 0 && t.Got2[k] <= t.Rest2[k] * (1 + 1e-12), $"段 {b:G4}：財 {k} の 2 回目に売れた量 {t.Got2[k]:R} が 2 回目の初めの在庫 {t.Rest2[k]:R} を超えた");
            ts.Add(t);
        }
        int partial = ts.Count(t => Partial(t, ts[^1].BoundUnmet));
        Assert.True(partial >= 1, $"対照：一部だけ縛られる段が無い（{partial}）");
    }
    /// <summary>(b′) B5（門・届かない残りのある月に縛りすぎない・事前登録の追記 3）：値はパンと米（在庫 0）0.45・野菜 0.9・ジャガイモ 1.0・トウモロコシ 1.1（払う単価が最も安い財の値 bp0 を必ず超える）。
    /// 縛られる組＝判定する POP（1 人あたりの貯蓄 b）・縛られない組＝判定しない POP（1e12）。較正の月（野菜とジャガイモとトウモロコシの在庫 1e9）の 2 回目の野菜 rcb の f 倍を本番の 2 回目の初めの在庫に置く。
    /// 2 回目に在庫が全て売れて縛られない組に不足が残る段（届かない残り U＞0）で、不足が残る判定する POP の残した額（置いた貯蓄−主食に払った額）≦0.03×置いた貯蓄。
    /// 対照：その段が 1 つ以上・その POP が 1 つ以上。籠の値に U の項を入れて縛る形（4b433e30c の形）は予算を余す＝赤（突然変異 μ5）。</summary>
    [Fact]
    public void B5_届かない残りのある州で不足が残る縛られる層は予算を余さない_籠の値にUの項を入れて縛る形は予算を余す()
    {
        double[] px = [0.45, 0.45, 0.9, 1.0, 1.1];
        double[] f = [0, 0, 0.3, 0.3, 0.3];
        Action<Coefficients> noDebt = c => c.PopDebtDriven = 0;
        double[] big = [0, 0, 1e9, 1e9, 1e9];
        int lv = 0, n = 0;
        foreach (double b in new[] { 0.45, 0.55, 0.65, 0.75 })
        {
            var (wa, ra) = Month(big, b, noDebt, ins: true, px: px);
            var aa = Instruments.F2Of(wa)!;
            double rcb = aa.Got2Good[2];
            Assert.True(rcb > 0 && aa.Got2Good[3] == 0 && aa.Got2Good[4] == 0, $"段 {b}：較正の月が立たない（rcb {rcb}）");
            var st = new double[5];
            for (int k = 2; k < 5; k++) { int g = Staples[k]; st[k] = (ra.Markets[g].LastSold - aa.Got2Good[k] + f[k] * rcb) / (1 - Wear(ra, g)); }
            var (w, r) = Month(st, b, noDebt, ins: true, px: px);
            var a = Instruments.F2Of(w)!;
            var (uj, uu) = Unmet(r);
            double restSum = 0, sold = 0;
            for (int k = 0; k < 5; k++) { restSum += a.Rest2Good[k]; sold += a.Got2Good[k]; }
            bool uPos = restSum - sold <= 1e-6 * rcb && uu > 1e-6 * rcb;
            _out.WriteLine($"段 {b:G4}：rcb {rcb:G6}・残りの在庫 {restSum:G6}・売れた {sold:G6}・縛られる組の不足 {uj:G6}・縛られない組の不足 {uu:G6}・U＞0 {uPos}");
            if (!uPos) continue;
            lv++;
            for (int i = 0; i < r.Pops.Count; i++)
            {
                var p = r.Pops[i];
                if (!Judged(r, i) || !(p.Size > 1e-6) || !(p.FoodNeed - p.FoodMet > 1e-9 * p.FoodNeed) || i == r.InvestorPopIndex) continue;
                double spent = 0;
                for (int k = 0; k < 5; k++) if (r.Markets[Staples[k]].PopBought is { } pb && i < pb.Length) spent += pb[i] * px[k];
                double sav = b * p.Size;
                n++;
                _out.WriteLine($"段 {b:G4}：{p.ClassName} 不足 {p.FoodNeed - p.FoodMet:G6}・払った {spent:G8}・貯蓄 {sav:G8}・残した割合 {(sav - spent) / sav:G4}");
                Assert.True(sav - spent <= 0.03 * sav, $"段 {b:G4}：{p.ClassName} は不足を残して貯蓄 {sav:R} のうち {sav - spent:R} を余した");
            }
        }
        Assert.True(lv >= 1 && n >= 1, $"対照：U＞0 の段 {lv}・不足が残る縛られる組の POP {n}");
    }

    /// <summary>(1909) c267sw 新 6（門・月の道の配り・事前登録 measurements/m1909_20261215_prereg_sw.txt の追記 3・追記 5）：B5 の盤面（値はパンと米〔在庫 0〕0.45・野菜 0.9・ジャガイモ 1.0・トウモロコシ 1.1・
    /// 縛られる組＝判定する POP 1 人あたり b・縛られない組＝判定しない POP 1e12）で、2 回目の初めの残りの在庫を 3 財とも較正の月の 2 回目の野菜 rcb の 0.3 倍に置いた 1 か月。
    /// 縛られる組の階級は、野菜とジャガイモとトウモロコシの 2 回目の買えた量の和（市場の PopBought から、同じ段で 2 回目の初めの在庫を 0 に置いた月〔1 回目は同じ〕の PopBought を引く）
    /// ≧ Σ_k ρ'_k×Σ_{i∈階級} F2Q_i×F2W_k ×(1−1e-9)（ρ'_k＝min(1, 2 回目の初めの在庫÷Σ_i F2Q_i×F2W_k)＝試験の中の式・在庫は計器の Rest2Good）。
    /// 記帳だけを縛り配りを w×配り率のまま残す形（突然変異 M6＝呼び手が StapleTake2 を呼ばない）は、縛られない層の届かない分が配りの分母に残り縛られる層を 2 度削る＝赤。
    /// 対照：3 財の 2 回目の買えた量の階級の和＝計器の 2 回目に売れた量（相対 1e-6）・調べた階級 1 以上・τ＜1 の POP を含む階級 1 以上（記帳を縛られる層）・0＜ρ'＜1 の財 1 以上。</summary>
    [Fact]
    public void B6_縛られない層が混ざり在庫が足りない州で縛られる層は届く見込みの分を受け取る_配りを記帳のまま比で割る形は縛られる層を2度削る()
    {
        double[] px = [0.45, 0.45, 0.9, 1.0, 1.1];
        Action<Coefficients> noDebt = c => c.PopDebtDriven = 0;
        double[] big = [0, 0, 1e9, 1e9, 1e9];
        var scF = typeof(EconomyStep).GetField("_scratch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        double[] Arr(object sc, string n) => (double[])((double[])sc.GetType().GetField(n)!.GetValue(sc)!).Clone();
        double[][] Bought(Region r) => Staples.Select(id => r.Markets[id].PopBought is { } pb ? (double[])pb.Clone() : []).ToArray();
        int classes = 0, partGoods = 0, tight = 0; double takeN = 0, takeGain = 0, takeMove = 0;   // (1913) 計器 f2_s の swTake*（配りの旧と新）
        foreach (double b in new[] { 0.45, 0.55, 0.65, 0.75 })
        {
            var (wa, ra) = Month(big, b, noDebt, ins: true, px: px);
            var aa = Instruments.F2Of(wa)!;
            double rcb = aa.Got2Good[2];
            Assert.True(rcb > 0, $"段 {b}：較正の月が立たない（rcb {rcb}）");
            double[] St(double f) { var st = new double[5]; for (int k = 2; k < 5; k++) { int g = Staples[k]; st[k] = (ra.Markets[g].LastSold - aa.Got2Good[k] + f * rcb) / (1 - Wear(ra, g)); } return st; }
            var (_, r0) = Month(St(0), b, noDebt, ins: true, px: px);
            var bought0 = Bought(r0);
            var (w, rr) = Month(St(0.3), b, noDebt, ins: true, px: px);
            var sc = scF.GetValue(null)!;
            double[] q = Arr(sc, "F2Q"), wv = Arr(sc, "F2W"), tau = Arr(sc, "F2Tau");
            var order = (Good[])sc.GetType().GetField("F2Order")!.GetValue(sc)!;
            var bought = Bought(rr);
            var a = Instruments.F2Of(w)!;
            Assert.True(aa.SwTakeN == 0 && aa.SwTakeGain == 0 && aa.SwTakeMove == 0, $"段 {b:G4}：較正の月（在庫が足りるか 0 の財だけ）で計器が配りの旧と新の差を数えた（{aa.SwTakeN}・{aa.SwTakeGain}・{aa.SwTakeMove:R}）");   // (1913)
            takeN += a.SwTakeN; takeGain += a.SwTakeGain; takeMove += a.SwTakeMove;
            int np = rr.Pops.Count;
            double B2(int k, int c) => (c < bought[k].Length ? bought[k][c] : 0) - (c < bought0[k].Length ? bought0[k][c] : 0);
            double boughtAll = 0, got2All = 0;
            for (int k = 2; k < 5; k++) { for (int c = 0; c < bought[k].Length; c++) boughtAll += B2(k, c); got2All += a.Got2Good[k]; }
            Rel(got2All, boughtAll, 1e-6, $"段 {b:G4}：対照 3 財の 2 回目の買えた量の階級の和＝2 回目に売れた量");
            var rho = new double[5]; var pos = new int[5];
            for (int k = 2; k < 5; k++)
            {
                int id = Staples[k]; pos[k] = Array.FindIndex(order, g => g is not null && g.Id == id);
                Assert.True(pos[k] >= 0, $"段 {b:G4}：財 {k} が 2 回目の順に無い");
                double cs = 0; for (int i = 0; i < np; i++) cs += q[i] * wv[pos[k]];
                rho[k] = cs > 0 ? Math.Min(1.0, a.Rest2Good[k] / cs) : 1;
                if (rho[k] > 0 && rho[k] < 1) partGoods++;
            }
            foreach (var cls in Enumerable.Range(0, np).GroupBy(i => rr.Pops[i].ClassId))
            {
                var ids = cls.ToArray();
                if (ids.Any(i => !Judged(rr, i))) continue;
                double floor = 0, got = 0;
                for (int k = 2; k < 5; k++) { foreach (int i in ids) floor += rho[k] * q[i] * wv[pos[k]]; got += B2(k, cls.Key); }
                if (!(floor > 1e-9)) continue;
                classes++; if (ids.Any(i => tau[i] < 1)) tight++;
                _out.WriteLine($"段 {b:G4}：階級 {cls.Key} 買えた {got:G8}・届く見込みの分 {floor:G8}・比 {got / floor:G6}・τ の最小 {ids.Min(i => tau[i]):G4}");
                Assert.True(got >= floor * (1 - 1e-9), $"段 {b:G4}：階級 {cls.Key} の買えた量 {got:R}＜届く見込みの分 {floor:R}");
            }
        }
        _out.WriteLine($"調べた階級 {classes}・τ＜1 の POP を含む階級 {tight}・0＜ρ'＜1 の財 {partGoods}・計器の配りの旧と新が違う財×月 {takeN}・増えた行 {takeGain}・動いた量 {takeMove:G6}");
        // (1935) c273ff ㉜ の改め：(1913) の計器 swTake*（配りの旧と新の差）の対照は記録へ移した＝新しい規則では届かない残りを 1 回目の残り R_j の比で記す
        //   ＝この盤面の 3 財（1 回目に較正の月と同じだけ売れる）には届かない残りを記さず、記した需要は届く見込みの分と同じ＝旧と新の配りが同じ（0・0・0）。機構の Assert（買えた量≧届く見込みの分）は残す。
        _out.WriteLine($"記録：(1913) 計器 f2_s の swTake*（{takeN}・{takeGain}・{takeMove:R}）");
        // (1935) c273ff ㉜ の改め：対照〈0＜ρ'＜1 の財 1 以上〉は記録へ移した＝新しい規則では届かない残りを 1 回目の残り R_j の比（在庫 0 のパンと米）に記し、3 財の 2 回目は届く量だけ＝ρ'＝1。
        //   配りが縛られる層を 2 度削らないこと（StapleTake2）の働きは StapleBudgetBindTests の N 系（作業欄を試験が置く単体）が見る（突然変異 M6 で G1・G4・N2・N5・N8・N9 が赤）。
        _out.WriteLine($"記録：0＜ρ'＜1 の財 {partGoods}");
        Assert.True(classes >= 1 && tight >= 1, $"対照：調べた階級 {classes}・τ＜1 の POP を含む階級 {tight}");
    }
}
