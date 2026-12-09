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
        if (!(p.Size > 1e-6) || p.SubsistenceBasis > 0 || i == r.InvestorPopIndex) return false;
        foreach (var s in r.Producers) if (s.OwnerPopIndex == i) return false;
        return true;
    }

    static void NoStapleMaker(Region r) => r.Producers.RemoveAll(s => Array.IndexOf(Staples, s.GoodId) >= 0);

    static void Board(World w, double spread, Action<Coefficients>? coef)
    {
        w.Coef.StapleTwoTier = 1; w.Coef.StapleTwoTierStock = 1; w.Coef.StapleTwoTierSpread = spread;
        w.Coef.MerchantMargin = 0; w.Coef.GuildRentPremium = 0; w.Coef.PanicBuyWeight = 0;
        coef?.Invoke(w.Coef);
        var r = w.Region;
        r.ArableLand = 1e9; r.HarvestFactor = 1.0; r.WeatherBandFactor = 1.0; r.StateMonopolyMargins = null;
        NoStapleMaker(r);   // 主食 5 財の作り手を外す＝1 回目に買える量は試験が置いた在庫だけ
    }

    /// <summary>1 か月だけ消費を回す。stock＝主食 5 財の在庫・budgetPerHead＝判定する POP の 1 人あたりの貯蓄・otherBudget＝他の POP の貯蓄。</summary>
    static (World W, Region R) Month(double spread, double[] stock, double budgetPerHead, Action<Coefficients>? coef = null, NationConfig? nation = null, INationAgent? agent = null,
        bool ins = false, double[]? px = null, double otherBudget = 1e12)
    {
        bool saved = Instruments.On;
        Instruments.On = ins;
        try
        {
            var w = new Simulation((nation ?? NationConfig.Britain()).ToScenario(41), agent ?? new NullAgent()).World;
            Board(w, spread, coef);
            var r = w.Region;
            for (int i = 0; i < 5; i++) { r.Markets[Staples[i]].Price = (px ?? Px)[i]; r.Markets[Staples[i]].Stock = stock[i]; }
            for (int i = 0; i < r.Pops.Count; i++) r.Pops[i].SetSavings(Judged(r, i) ? budgetPerHead * r.Pops[i].Size : otherBudget);
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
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
    public void T1_値の近い2財が月ごとに最安を入れ替えても記した需要の月の比は8倍の線を越えない_旗0は越える()
    {
        double s1 = MaxSwing(1), s0 = MaxSwing(0);
        _out.WriteLine($"隣り合う月の LastDemand の比の最大：旗 1 {s1:G6}・旗 0 {s0:G6}");
        Assert.True(s0 >= 8, $"対照：旗 0 で往復が立たない（比の最大 {s0:G6}）");
        Assert.True(s1 < 8, $"旗 1 の記した需要の月の比の最大が 8 倍の線を越えた（{s1:G6}）");
    }

    static double MaxSwing(double spread)
    {
        bool saved = Instruments.On;
        Instruments.On = false;
        try
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            Board(w, spread, null);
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
    static (double Rc0, double[] D2, double[] Got2, double[] Rest2, double Unmet1) Spread3(double spread, double fv, double fp, double fm, double judgedBudget,
        Action<Coefficients>? coef = null, NationConfig? nation = null, INationAgent? agent = null)
    {
        var (wc, rc) = Month(spread, [0, 0, 1e9, 1e9, 1e9], judgedBudget, coef, nation, agent, ins: true);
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
        var (w, r) = Month(spread, st, judgedBudget, coef, nation, agent, ins: true);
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
        for (int k = 0; k < 5; k++)
            Assert.True(t.D2[k] - t.Rest2[k] > 1e-6 * unmet, $"{where}：財 {k} に届かない残りが記されない（記した {t.D2[k]:R}・残りの在庫 {t.Rest2[k]:R}）");
    }

    // ---------------------------------------------------------------- T2
    /// <summary>T2（門・二重計上なし）：2 回目の初めの残りの在庫を野菜 0.1・ジャガイモ 0.3・トウモロコシ 0.2（×rc0）に置く（籠の全体が足りない・届かない残り 0.4×rc0）。
    /// 旗 1：5 財の 2 回目の記した需要の和＝2 回目に買えた量＋届かない残りの必要（1e-9）・どの財にも届かない残りの分が記される・最も安い財に全てを記さない。
    /// 旗 0（最も安い財に残りの全て＋次の財に残りの在庫）は記した需要の和が rc0＋0.5×rc0＝対照で赤を確かめる（旗 0 は二重計上を持つ）。</summary>
    [Fact]
    public void T2_記した需要の和は買えた量と届かない残りの必要の和_旗0は後の財で届く分を二重に記す()
    {
        var t1 = Spread3(1, 0.1, 0.3, 0.2, 1e12);
        AssertIdentity("英・旗 1", 0.1, 0.3, 0.2, t1);
        var t0 = Spread3(0, 0.1, 0.3, 0.2, 1e12);
        double gap = t0.D2.Sum() - t0.Rc0;
        _out.WriteLine($"旗 0：記した需要の和−rc0 {gap:G6}（後の財で届いた量 {t0.Got2[3] + t0.Got2[4]:G6}）・旗 1：{t1.D2.Sum() - t1.Rc0:G6}");
        Rel(t0.Got2[3] + t0.Got2[4], gap, 1e-6, "対照：旗 0 は後の財で届いた量を二重に記す");
    }

    // ---------------------------------------------------------------- T3
    /// <summary>T3（門・飢饉の月の留め＝作者 2026-09-20 の番人の性質）：主食 5 財の在庫 0（作り手も外す）の月は、在庫 1e9 の月より、判定する POP の日用品の NeedMet と満足度が上がらない。
    /// 予算は好む食の費用の 1.05 倍（1 人あたり）。旗 1 と旗 0 の両方。留めを外す形は赤。</summary>
    [Fact]
    public void T3_旗1でも主食の在庫切れの月に浮いた主食の代金が日用品へ流れない()
    {
        double cPref = 0; for (int i = 0; i < 5; i++) cPref += E[i] * Px[i];
        foreach (double spread in new[] { 1.0, 0.0 })
        {
            var (_, rf) = Month(spread, [1e9, 1e9, 1e9, 1e9, 1e9], 1.05 * cPref);
            var (_, rs) = Month(spread, [0, 0, 0, 0, 0], 1.05 * cPref);
            int n = 0;
            for (int i = 0; i < rs.Pops.Count; i++)
            {
                if (!Judged(rs, i) || !Judged(rf, i)) continue;
                var f = rf.Pops[i]; var s = rs.Pops[i];
                n++;
                Assert.True(s.FoodFill < f.FoodFill - 0.1, $"旗 {spread}：前提が崩れた（{s.ClassName} の FoodFill 足りた月 {f.FoodFill}・飢饉の月 {s.FoodFill}）");
                Assert.True(s.NeedMet <= f.NeedMet + 1e-9 * Math.Max(1.0, f.NeedTotal), $"旗 {spread}：飢饉の月に浮いた主食の代金が日用品へ流れた（{s.ClassName} の NeedMet {f.NeedMet:R}→{s.NeedMet:R}）");
                Assert.True(s.Satisfaction <= f.Satisfaction + 1e-9, $"旗 {spread}：飢饉の月に満足度が上がった（{s.ClassName} {f.Satisfaction:R}→{s.Satisfaction:R}）");
            }
            Assert.True(n >= 3, $"旗 {spread}：判定した POP が少ない {n}");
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
        var t = Spread3(1, 0.2, 0.4, 0.3, 0, noDebt);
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
        var t = Spread3(1, 0.2, 0.4, 0.3, 1e-9, noDebt);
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
            var (_, r) = Month(1, [0, 0, 0, 0, 0], 0, px: [0, 0, 0, 0, 0], otherBudget: other);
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
        AssertIdentity("仏", 0.1, 0.3, 0.2, Spread3(1, 0.1, 0.3, 0.2, 1e12, null, NationConfig.France(), new NullAgent()));
        AssertIdentity("日", 0.1, 0.3, 0.2, Spread3(1, 0.1, 0.3, 0.2, 1e12, null, NationConfig.Japan(), new UtilityAgent()));
        foreach (var (name, cfg, agent) in new (string, NationConfig, Func<INationAgent>)[] { ("仏", NationConfig.France(), () => new NullAgent()), ("日", NationConfig.Japan(), () => new UtilityAgent()) })
        {
            bool saved = Instruments.On;
            Instruments.On = true;
            try
            {
                var sim = new Simulation(cfg.ToScenario(41), agent());
                var w = sim.World;
                w.Coef.StapleTwoTier = 1; w.Coef.StapleTwoTierStock = 1; w.Coef.StapleTwoTierSpread = 1;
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
}
