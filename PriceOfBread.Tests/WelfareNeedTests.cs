using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2277) 社会保障を足りない分から決める線：式と数え方の側（Fiscal.Relief・ReliefOf・AloneShare・FoodBills）。
/// ⚠突然変異：C−S を C に替える→ReliefOf の試験と手持ちの足りている層の試験が赤／届きを掛けない→届きの試験が赤／K＝S−稼ぎ に戻す→K の試験が赤／
/// FoodBills の傷む率を外す・安い順の詰めを全量の代金にする→物が足りない時の試験が赤／代金を州の平均の単価で割り振る形へ戻す→安い食の試験が赤。</summary>
public class WelfareNeedTests
{
    private static World Board(SocialSecurityLaw law, double savingsPerHead, double reach = 1.0)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        w.TaxRate = new Share(0); w.LandTax = 0; w.ProgressiveTax = 0; w.PollTax = 0; w.Coef.TitheRate = new Share(0);
        foreach (var r in w.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = reach; }
        w.SocialSecurityLaw = law; w.SocialSecurity = (int)law / 3.0;
        foreach (var p in w.AllPops()) { p.BondHoldings = new MoneyStock(0); p.SetSavings(savingsPerHead * p.Size); }
        return w;
    }

    [Fact]
    public void ReliefOfは足りない分だけで_足りていれば0()
    {
        Assert.Equal(40.0, Fiscal.ReliefOf(100, 60, 0, 0), 9);                 // C=100・S=60 → 40
        Assert.Equal(0.0, Fiscal.ReliefOf(100, 200, 200, 0.3), 9);             // 手持ちが代金を超える＝x が何でも 0
        Assert.Equal(50.0, Fiscal.ReliefOf(100, 150, 0, 0.5), 9);              // 1 人ずつ数える人の分 x×(C−K)
        Assert.Equal(0.0, Fiscal.ReliefOf(double.NaN, 1, 0, 0.5));
        Assert.Equal(0.0, Fiscal.ReliefOf(100, double.NaN, 0, 0));
        // 試験 9：年金の行＝x を u1＋o に上げて増えた額。C=100・S=60・K=0・o=0.1・u1=0 なら年金 0・社会保障 40
        double wel = Fiscal.ReliefOf(100, 60, 0, 0), all = Fiscal.ReliefOf(100, 60, 0, 0.1);
        Assert.Equal(40.0, wel, 9); Assert.Equal(0.0, all - wel, 9);
        // x が大きいほど増えない・減らない（単調）
        Assert.True(Fiscal.ReliefOf(100, 60, 20, 0.9) >= Fiscal.ReliefOf(100, 60, 20, 0.1));
    }

    [Fact]
    public void 段は誰を1人ずつ数えるかだけを決め_働きに出ない人は数えない()
    {
        var w = Board(SocialSecurityLaw.PoorLaw, 0);
        var r = w.Regions[0]; var p = r.Pops.First(x => x.Size > 0 && !x.IsSoldier);
        p.UnemploymentRate = new Share(1.0);
        Assert.Equal(0.0, Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.PoorLaw));
        Assert.Equal(0.0, Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.WorkersComp));
        double u1 = Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.Unemployment);
        double part = LaborSupply.FemaleParticipation(r, w.Coef, p.SupplyFill);
        Assert.Equal(LaborSupply.AdultWork(p.Ages, w.Coef, part, 1.0), u1, 12);
        Assert.True(u1 > 0 && u1 < p.AgeShare(15, 60) + p.AgeShare(60, double.PositiveInfinity), "働きに出ない女と子まで数えている");
        double up = Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.Pension);
        Assert.True(up >= u1 && up <= 1.0 && up - u1 <= p.AgeShare(60, double.PositiveInfinity) + 1e-12);
    }

    [Fact]
    public void 救貧法の段の請求は手持ちゼロで食の代金_足りた層は0()
    {
        var w = Board(SocialSecurityLaw.PoorLaw, 0);
        var plan = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw);
        Assert.True(plan.WelfareClaim > 0 && plan.PensionClaim == 0);
        var rich = Board(SocialSecurityLaw.PoorLaw, 1e9);
        Assert.True(Fiscal.Relief(rich, rich.Coef, SocialSecurityLaw.Pension).Empty);
    }

    [Fact]
    public void 届きを半分にすると請求も半分()
    {
        var a = Board(SocialSecurityLaw.PoorLaw, 0, 1.0); var b = Board(SocialSecurityLaw.PoorLaw, 0, 0.5);
        double ca = Fiscal.Relief(a, a.Coef, SocialSecurityLaw.PoorLaw).WelfareClaim, cb = Fiscal.Relief(b, b.Coef, SocialSecurityLaw.PoorLaw).WelfareClaim;
        Assert.True(ca > 0);
        Assert.Equal(ca * 0.5, cb, 6);
    }

    /// <summary>届きのもう 1 つの因子＝国が直に治める割合。⚠突然変異：Fiscal.Relief の届きから Politics.RuleReach を外す→赤。</summary>
    [Fact]
    public void 国が直に治める割合を半分にすると請求も半分()
    {
        var a = Board(SocialSecurityLaw.PoorLaw, 0); var b = Board(SocialSecurityLaw.PoorLaw, 0);
        foreach (var r in b.Regions) r.Rule = [0.5, 0.5, 0.0, 0.0];
        double ca = Fiscal.Relief(a, a.Coef, SocialSecurityLaw.PoorLaw).WelfareClaim, cb = Fiscal.Relief(b, b.Coef, SocialSecurityLaw.PoorLaw).WelfareClaim;
        Assert.True(ca > 0);
        Assert.Equal(ca * 0.5, cb, 6);
    }

    /// <summary>先月の自給が必要の半分だった農家の層は、1 人あたりの代金がほかの層の半分（買うのは市場の分だけ）。自給 0 なら同じ。
    /// ⚠突然変異：EconomyStep.FoodBills の (1−自給の率) を外す→赤。</summary>
    [Fact]
    public void 農家の代金は自給の分だけ減る()
    {
        double PerHead(double share)
        {
            var w = Board(SocialSecurityLaw.PoorLaw, 0); int tried = 0; double worst = double.NaN;
            foreach (var r in w.Regions)
            {
                int fi = EconomyStep.SubsistencePop(r); if (fi < 0 || !(r.Pops[fi].Size > 0)) continue;
                int k = r.Pops.FindIndex(x => x.Size > 0 && r.Pops.IndexOf(x) != fi); if (k < 0) continue;
                r.Pops[fi].FoodNeed = 100; r.LastSubsistenceOutput = 100 * share;
                var bill = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bill, out _); if (!(bill[k] > 0)) continue;
                double v = bill[fi] / r.Pops[fi].Size / (bill[k] / r.Pops[k].Size);
                Assert.True(tried == 0 || Math.Abs(v - worst) < 1e-9, "州で割合が違う"); worst = v; tried++;
            }
            Assert.True(tried > 0, "前提が崩れた：農家の層が無い盤"); return worst;
        }
        Assert.Equal(1.0, PerHead(0), 9);
        Assert.Equal(0.5, PerHead(0.5), 9);
    }

    /// <summary>財政の閉じた国は請求 0（⚠突然変異：Fiscal.Relief の FiscalEnabled の条件を外す→赤）。</summary>
    [Fact]
    public void 財政の閉じた国は請求が0()
    {
        var w = Board(SocialSecurityLaw.PoorLaw, 0);
        Assert.False(Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw).Empty);
        w.FiscalEnabled = false;
        Assert.True(Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw).Empty);
    }

    /// <summary>試験 9 の数え方：年金の段が足す人＝働いていない 60 歳以上。60〜64 歳は働きに出ない女だけ・65 歳以上は働き手の割引（0.75）の残りも。手の計算は性と年齢の帯ごとに〈働かない割合〉を足す（本体は〈全体−働く人〉）。
    /// ⚠突然変異：AloneShare が 60 歳以上の全員を足す（働く人を引かない）→赤。</summary>
    [Fact]
    public void 年金の段が足すのは働いていない老人だけ()
    {
        var w = Board(SocialSecurityLaw.Pension, 0); int seen = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops.Where(x => x.Size > 0 && !x.IsSoldier))
            {
                p.UnemploymentRate = new Share(0.2);
                double part = LaborSupply.FemaleParticipation(r, w.Coef, p.SupplyFill), inf = double.PositiveInfinity, old = w.Coef.OldLaborFactor;
                double idle = Pop.AgeShareOf(p.Ages, 60, 65, 1) * (1 - part) + Pop.AgeShareOf(p.Ages, 65, inf, 0) * (1 - old) + Pop.AgeShareOf(p.Ages, 65, inf, 1) * (1 - old * part);
                double added = Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.Pension) - Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.Unemployment);
                Assert.Equal(idle, added, 12);
                if (part > 0 && added > 0 && added < p.AgeShare(60, inf) - 1e-6) seen++;
            }
        Assert.True(seen > 0, "前提が崩れた：働く老人の居る層が無い");
    }

    [Fact]
    public void 助走の間は請求も払いも0で盤を書かない()
    {
        var w = Board(SocialSecurityLaw.PoorLaw, 0);
        double sav = w.AllPops().Sum(p => p.Savings.Value), tr = w.Treasury.Value;
        var live = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw);
        Assert.False(live.Empty);
        Assert.Equal(sav, w.AllPops().Sum(p => p.Savings.Value));   // Relief は盤を書かない
        Assert.Equal(tr, w.Treasury.Value);
        w.WarmupFrozen = true;
        Assert.True(Fiscal.Relief(w, w.Coef, SocialSecurityLaw.Pension).Empty);
    }

    [Fact]
    public void 払いは支払い率を掛けて国庫から層へ移り稼ぎに数えない()
    {
        var w = Board(SocialSecurityLaw.PoorLaw, 0);
        var plan = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw);
        double sav = w.AllPops().Sum(p => p.Savings.Value), tr = w.Treasury.Value, earn = w.AllPops().Sum(p => p.EarnedPerMonth.Value);
        Fiscal.PayRelief(w, plan, 0.5);
        Assert.Equal(plan.WelfareClaim * 0.5, w.AllPops().Sum(p => p.Savings.Value) - sav, 3);
        Assert.Equal(plan.WelfareClaim * 0.5, tr - w.Treasury.Value, 3);
        Assert.Equal(earn, w.AllPops().Sum(p => p.EarnedPerMonth.Value));
    }

    [Fact]
    public void 食の値段を2倍にすると請求が増え_日用品の値段では動かない()
    {
        double Claim(System.Action<World> f) { var w = Board(SocialSecurityLaw.PoorLaw, 0); f(w); return Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw).WelfareClaim; }
        double b0 = Claim(_ => { });
        double bFood = Claim(w => { foreach (var r in w.Regions) foreach (var g in r.Goods) if (g.Nutrition > 0) r.Markets[g.Id].Price *= 2; });
        double bMed = Claim(w => { foreach (var r in w.Regions) r.Markets[Catalog.MedicineId].Price *= 2; });
        Assert.True(bFood > b0 * 1.5, $"食の値段 2 倍で請求が増えない {b0} → {bFood}");
        Assert.Equal(b0, bMed);
    }

    [Fact]
    public void 物が足りない時は在る分の代金まで_在庫を半分にして請求が増えない()
    {
        double Claim(double f) { var w = Board(SocialSecurityLaw.PoorLaw, 0); foreach (var r in w.Regions) foreach (var g in r.Goods) { r.Markets[g.Id].Stock *= f; r.Markets[g.Id].LastProduced *= f; } return Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw).WelfareClaim; }
        double full = Claim(1.0), none = Claim(0.0);
        Assert.True(full > 0);
        Assert.True(Claim(0.5) <= full * (1 + 1e-12));
        Assert.Equal(0.0, none);   // 在る分が無ければ代金も 0＝品物の無い分に現金を配らない
    }

    /// <summary>代金は〈手持ち÷必要〉の小さい層から安い在庫を当てた費用。安い食が一番貧しい層の必要ちょうどだけ在り、残りは高い食の盤：その層の代金＝必要×安い食の買い値、ほかの層＝必要×高い食の買い値（手の計算）。貧しい層を替えると、安い単価もその層へ移る。
    /// ⚠突然変異：FoodBills が手持ちに 0 を渡す・州の平均の単価で割り振る（旧の形）→赤。</summary>
    [Fact]
    public void 一番貧しい層の代金は安い食の分で_ほかの層は残りの高い食の分()
    {
        var w = Board(SocialSecurityLaw.PoorLaw, 0); var r = w.Regions[0]; int fi = EconomyStep.SubsistencePop(r), tried = 0;
        r.LastSubsistenceOutput = 0;
        foreach (var g in r.Goods) if (g.Nutrition > 0) { r.Markets[g.Id].Stock = 0; r.Markets[g.Id].LastProduced = 0; }
        var foods = r.Goods.Where(g => g.Tier == GoodTier.Staple && g.BaseNeed > 0).Take(2).ToArray(); Assert.Equal(2, foods.Length);
        double Bp(Good g) { var (sm, dm, mr, ins) = EconomyStep.BuyerWedge(r, w.Coef, g.Id, false); return r.Markets[g.Id].Price * (1 + sm + dm + mr) * (1 - ins); }
        r.Markets[foods[0].Id].Price = 1; r.Markets[foods[1].Id].Price = 3; r.Markets[foods[1].Id].LastProduced = 1e12;   // 傷む率の掛からない〈先月の産出〉に置く
        double cheap = Bp(foods[0]), dear = Bp(foods[1]); Assert.True(dear > 2 * cheap);
        for (int k = 0; k < r.Pops.Count; k++)
        {
            var p = r.Pops[k]; if (p.IsSoldier || k == fi || !(p.Size > 1e-6)) continue;
            foreach (var q in r.Pops) q.SetSavings(1e9 * q.Size * (1 + r.Pops.IndexOf(q)));
            p.SetSavings(0.1 * p.Size * cheap);
            var bill = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bill, out double u); if (!(u > 0)) break;
            r.Markets[foods[0].Id].LastProduced = u * p.Size;   // 安い食は、この層の必要ちょうど
            EconomyStep.FoodBills(r, w, w.Coef, bill, out u);
            for (int i = 0; i < bill.Length; i++)
            {
                double want = u * r.Pops[i].Size * (i == k ? cheap : dear);
                Assert.True(Math.Abs(bill[i] - want) <= 1e-9 * Math.Max(1, want), $"貧しい層 {p.ClassName}・層 {r.Pops[i].ClassName}：代金 {bill[i]:R}・手の計算 {want:R}");
            }
            double ask = bill[k] - p.Savings.Value; Assert.True(ask > 0 && Math.Abs(Paid(w, p, SocialSecurityLaw.PoorLaw) - ask) <= 1e-9 * bill[k], $"{p.ClassName}：請求が、安い食の代金−手持ち {ask:R} と違う");
            tried++;
        }
        Assert.True(tried >= 3, $"前提が崩れた：試した層が {tried}");
    }

    /// <summary>手持ちが負の層と 0 の層は、どちらも〈手持ちが無い〉＝同じ比 0 で同じ単価になる（負の深い層が安い食を先に取らない）。安い食は 1 層の必要の分だけ在る盤＝並びに差が付けば単価が分かれる。
    /// ⚠突然変異：FoodBills の手持ちの写しで負を 0 にしない→赤。</summary>
    [Fact]
    public void 手持ちが負の層と0の層は同じ単価になる()
    {
        var w = Board(SocialSecurityLaw.PoorLaw, 0); var r = w.Regions[0]; int fi = EconomyStep.SubsistencePop(r);
        r.LastSubsistenceOutput = 0;
        foreach (var g in r.Goods) if (g.Nutrition > 0) { r.Markets[g.Id].Stock = 0; r.Markets[g.Id].LastProduced = 0; }
        var foods = r.Goods.Where(g => g.Tier == GoodTier.Staple && g.BaseNeed > 0).Take(2).ToArray(); Assert.Equal(2, foods.Length);
        r.Markets[foods[0].Id].Price = 1; r.Markets[foods[1].Id].Price = 3; r.Markets[foods[1].Id].LastProduced = 1e12;
        foreach (var q in r.Pops) q.SetSavings(1e9 * q.Size);
        var two = Enumerable.Range(0, r.Pops.Count).Where(k => k != fi && !r.Pops[k].IsSoldier && r.Pops[k].Size > 1e-6).Take(2).ToArray(); Assert.Equal(2, two.Length);
        var (zero, minus) = (r.Pops[two[0]], r.Pops[two[1]]);
        var bill = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bill, out double u); Assert.True(u > 0);
        r.Markets[foods[0].Id].LastProduced = u * minus.Size;
        zero.SetSavings(0); minus.SetSavings(-5 * minus.Size);
        EconomyStep.FoodBills(r, w, w.Coef, bill, out _);
        double a = bill[two[0]] / zero.Size, b = bill[two[1]] / minus.Size;
        Assert.True(a > 0 && Math.Abs(a - b) <= 1e-9 * a, $"1 人あたりの代金：手持ち 0 の層 {a:R}・負の層 {b:R}");
    }

    /// <summary>州の代金の和は、手持ちがどの層に在るかで動かない（割り振りだけが動く）。⚠突然変異：SplitFoodCost が前の層までの代金を引かない→赤。</summary>
    [Fact]
    public void 州の代金の和は手持ちの配りで動かず_層への割り振りだけが動く()
    {
        var w = Board(SocialSecurityLaw.PoorLaw, 0); var rnd = new Random(11); int moved = 0, seen = 0;
        double[][] Bills() => [.. w.Regions.Select(r => { var b = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, b, out _); return b; })];
        var even = Bills();   // 手持ちが全て 0＝どの層も州の平均の単価
        for (int t = 0; t < 5; t++)
        {
            foreach (var p in w.AllPops()) p.SetSavings(rnd.NextDouble() * 10 * p.Size);
            var now = Bills();
            for (int i = 0; i < even.Length; i++)
            {
                double a = even[i].Sum(), b = now[i].Sum(); if (!(a > 0)) continue; seen++;
                Assert.True(Math.Abs(a - b) <= 1e-10 * a, $"{w.Regions[i].Name}：代金の和が動いた {a:R} → {b:R}");
                if (Enumerable.Range(0, now[i].Length).Any(k => Math.Abs(now[i][k] - even[i][k]) > 0.01 * even[i][k])) moved++;
            }
        }
        Assert.True(seen > 0 && moved > 0, $"前提が崩れた：代金の在る州 {seen}・割り振りの動いた州 {moved}");
    }

    [Fact]
    public void 同じ盤で呼び直しても層ごとの請求が1ビットも違わない()
    {
        var w = Board(SocialSecurityLaw.Pension, 0);
        var a = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.Pension); var b = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.Pension);
        Assert.Equal(a.Welfare, b.Welfare); Assert.Equal(a.Pension, b.Pension);
        Assert.Equal(System.BitConverter.DoubleToInt64Bits(a.WelfareClaim), System.BitConverter.DoubleToInt64Bits(b.WelfareClaim));
    }

    [Fact]
    public void 稼ぎで足りている層の不足は稼ぎの残りを引いた手持ちで決まる()
    {
        // 失業保険の段：稼ぎ E が大きい層は K＝0（手持ちは稼ぎの分）＝x×C が出る・稼ぎが 0 の層は K＝S
        double Run(double earned)
        {
            var w = Board(SocialSecurityLaw.Unemployment, 0);
            var r = w.Regions[0]; int k = r.Pops.FindIndex(x => x.Size > 0 && !x.IsSoldier);
            foreach (var rg in w.Regions) foreach (var q in rg.Pops) { q.SetSavings(1e12 * q.Size); }   // 他の層は足りている
            var p = r.Pops[k]; p.SetSavings(0);   // 代金は〈手持ち÷必要〉の並びで決まる＝この層を一番貧しい側に置いてから控える（下の 0.9C でも並びは同じ）
            EconomyStep.FoodBills(r, w, w.Coef, new double[r.Pops.Count], out double u);
            var bills = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bills, out u);
            double C = bills[k]; Assert.True(C > 0 && u > 0);
            p.FoodNeed = u * p.Size; p.UnemploymentRate = new Share(0.5);
            p.SetSavings(0.9 * C); p.EarnedPerMonth = new MoneyPerMonth(earned * p.Size);
            var plan = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.Unemployment);
            int i = plan.Pops.IndexOf(p); Assert.True(i >= 0);
            return plan.Welfare[i] / C;
        }
        double withEarn = Run(1e12), noEarn = Run(0);
        Assert.True(withEarn > noEarn + 1e-9, $"稼ぎの残りが K を下げない {withEarn} {noEarn}");
        Assert.Equal(0.1, noEarn, 6);   // 稼ぎが無ければ K＝S＝0.9C ＝ max(x×0.1C, 0.1C)＝0.1C
    }

    [Fact]
    public void Reliefを呼ぶ所は本体と予算表の2か所だけ()
    {
        string root = GoodIdGuardTests.RepoRoot(); int sim = 0, tab = 0, other = 0;
        foreach (var proj in new[] { "PriceOfBread.SimCore", "PriceOfBread.Display", "PriceOfBread.Runner", "PriceOfBread.App" })
            foreach (var f in Directory.EnumerateFiles(Path.Combine(root, proj), "*.cs", SearchOption.AllDirectories))
            {
                if (f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")) continue;
                foreach (var line in File.ReadAllLines(f))
                {
                    var t = line.TrimStart(); if (t.StartsWith("//")) continue;
                    int n = Regex.Matches(line, @"Fiscal\.Relief\(").Count; if (n == 0) continue;
                    string name = Path.GetFileName(f);
                    if (name == "Simulation.cs") sim += n; else if (name == "FiscalTables.cs") tab += n; else other += n;
                }
            }
        Assert.Equal((1, 1, 0), (sim, tab, other));
    }

    /// <summary>試験 3：手持ちが食の代金以上の層は、4 つの段の全部で 0 円（貯蓄の厚い層も・貯蓄が負の層の請求は代金を超えない）。お金を作らずに自然の盤で見る。</summary>
    [Theory]
    [InlineData(SocialSecurityLaw.PoorLaw)]
    [InlineData(SocialSecurityLaw.WorkersComp)]
    [InlineData(SocialSecurityLaw.Unemployment)]
    [InlineData(SocialSecurityLaw.Pension)]
    public void 手持ちが代金以上の層は全ての段で0円で_請求は代金を超えない(SocialSecurityLaw law)
    {
        var w = Board(law, 0);
        var rnd = new System.Random(5);
        foreach (var p in w.AllPops()) p.SetSavings((rnd.NextDouble() < 0.5 ? 1e6 : -50.0) * p.Size);
        var plan = Fiscal.Relief(w, w.Coef, law);
        int checkedPops = 0;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri]; var bill = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bill, out _);
            for (int k = 0; k < r.Pops.Count; k++)
            {
                var p = r.Pops[k]; if (p.IsSoldier || bill[k] <= 0) continue;
                int i = plan.Pops.IndexOf(p); double paid = i < 0 ? 0 : plan.Welfare[i] + plan.Pension[i];
                if (p.Savings.Value >= bill[k]) { Assert.Equal(0.0, paid); checkedPops++; }
                else Assert.True(paid <= bill[k] * (1 + 1e-12), $"請求が代金を超える {paid} {bill[k]}");
            }
        }
        Assert.True(checkedPops > 0, "前提が崩れた：手持ちの足りている層が無い");
    }

    /// <summary>試験 2：救貧法と労災で現金が同じ（段は x だけを決める・歳入の余りの枠は無い）。</summary>
    [Fact]
    public void 救貧法と労災で現金が同じ()
    {
        var w = Board(SocialSecurityLaw.PoorLaw, 0);
        w.FiscalCapacityPerMonth = new MoneyPerMonth(1e-9);
        var a = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw); var b = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.WorkersComp);
        Assert.True(a.WelfareClaim > 0);
        Assert.Equal(a.Welfare, b.Welfare); Assert.Equal(0.0, b.PensionClaim);
    }

    /// <summary>層 k だけを受け手の候補にした盤（ほかの層の手持ちは厚い）。FoodNeed は今の人数に合わせ、食の代金 C を返す。</summary>
    private static (World W, Region R, Pop P, double Bill) OnePop(SocialSecurityLaw law)
    {
        var w = Board(law, 0);
        foreach (var q in w.AllPops()) { q.SetSavings(1e9 * q.Size); q.Debt = default; }
        var r = w.Regions[0]; int fi = EconomyStep.SubsistencePop(r);
        int k = r.Pops.FindIndex(x => x.Size > 1 && !x.IsSoldier && r.Pops.IndexOf(x) != fi);
        r.Pops[k].SetSavings(0);   // 代金は〈手持ち÷必要〉の並びで決まる＝この層を一番貧しい側に置いてから控える（試験が後で置く手持ちは、ほかの層よりずっと薄い）
        var bills = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bills, out double u);
        var p = r.Pops[k]; p.FoodNeed = u * p.Size; p.UnemploymentRate = new Share(0.5);
        Assert.True(bills[k] > 0 && u > 0, "前提が崩れた：食の代金が立たない盤");
        return (w, r, p, bills[k]);
    }

    private static double Paid(World w, Pop p, SocialSecurityLaw law)
    {
        var plan = Fiscal.Relief(w, w.Coef, law); int i = plan.Pops.IndexOf(p);
        return i < 0 ? 0 : plan.Welfare[i] + plan.Pension[i];
    }

    /// <summary>試験 4：足りている層は、州の計算の後に人が出ても入っても（貯蓄は Pop.Blend で一緒に動く・入る人の 1 人あたりの貯蓄は同じ）、4 つの段の全部で 0 円のまま。
    /// 手持ち＝稼ぎ＋代金×1.02＝稼ぎを抜いても足りる。⚠突然変異：N を先月の FoodNeed で数える→出た時に赤（全ての段）／稼ぎの人数の直しを外す→出た時に赤（失業保険と年金の段）。</summary>
    [Theory]
    [InlineData(SocialSecurityLaw.PoorLaw)]
    [InlineData(SocialSecurityLaw.WorkersComp)]
    [InlineData(SocialSecurityLaw.Unemployment)]
    [InlineData(SocialSecurityLaw.Pension)]
    public void 足りている層は人が1割出ても1割入っても0円のまま(SocialSecurityLaw law)
    {
        foreach (bool earner in new[] { false, true })
            foreach (bool leave in new[] { true, false })
            {
                var (w, r, p, bill) = OnePop(law);
                double earned = earner ? 3 * bill : 0, held = earned + 1.02 * bill, n = 0.1 * p.Size;
                p.EarnedPerMonth = new MoneyPerMonth(earned); p.SetSavings(held);
                Assert.Equal(0.0, Paid(w, p, law));   // 動く前も 0 円
                var other = r.Pops.First(q => !ReferenceEquals(q, p) && !q.IsSoldier && q.Size > 2 * n);
                other.SetSavings((leave ? 1e9 : held / p.Size) * other.Size);
                double size0 = p.Size;
                Pop.Blend(leave ? p : other, leave ? other : p, n);
                Assert.Equal(size0 + (leave ? -n : n), p.Size, 6);
                Assert.True(Paid(w, p, law) == 0.0, $"段 {law}・稼ぎ {earned}・{(leave ? "出た" : "入った")}：足りている層に {Paid(w, p, law)}（代金 {bill}）");
            }
        // 対照：手持ちが代金に届かない層には、同じ動きの後も出る
        var (w2, r2, p2, b2) = OnePop(law);
        p2.EarnedPerMonth = default; p2.SetSavings(0.5 * b2);
        Pop.Blend(p2, r2.Pops.First(q => !ReferenceEquals(q, p2) && !q.IsSoldier && q.Size > 0), 0.1 * p2.Size);
        Assert.True(Paid(w2, p2, law) > 0, "前提が崩れた：足りない層にも出ない");
    }

    /// <summary>試験 7：食の代金に入る量は、その月の州の計算が実際に売る量（傷んだ後の在庫＋産出）と同じ。産出を 0 にした（作り手は全て倒産＝先月も今月も 0）、傷む食の財 1 つだけの州で、冷蔵の発見の前と後。
    /// ⚠突然変異：FoodBills の在る量から傷む率を外す→赤。</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 代金に入る量は傷んだ後に実際に売れる量と同じ(bool refrigeration)
    {
        int tried = 0, chilled = 0;
        foreach (var good in Catalog.Goods.Where(g => g.Nutrition > 0 && g.WearRatePerMonth > 0))
        {
            var w = Board(SocialSecurityLaw.PoorLaw, 0); var r = w.Regions[0];
            r.Discovered = (bool[])r.Discovered!.Clone(); r.Discovered[Discovery.ReeferRow] = refrigeration;
            foreach (var p in w.AllPops()) p.SetSavings(1e9 * p.Size);
            foreach (var s in r.Producers) s.Bankrupt = true;
            foreach (var g in r.Goods) if (g.Nutrition > 0) { r.Markets[g.Id].Stock = 0; r.Markets[g.Id].LastProduced = 0; }
            var m = r.Markets[good.Id]; m.Stock = 1e-3 * r.Pops.Sum(p => p.Size);   // 必要よりずっと少ない＝在る分が全部売れる
            var bills = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bills, out _);
            if (!(bills.Sum() > 0)) continue;   // 発見の門が閉じている財
            var (sm, dm, mr, ins) = EconomyStep.BuyerWedge(r, w.Coef, good.Id, false);
            double counted = bills.Sum() / (m.Price * (1 + sm + dm + mr) * (1 - ins));
            EconomyStep.Run(r, w.Coef, world: w);
            Assert.Equal(0.0, m.LastProduced);
            Assert.True(m.LastSold > 0 && m.Stock < 1e-9 * m.LastSold, $"前提が崩れた：{good.Name} が売り切れない（売れた {m.LastSold}・残り {m.Stock}）");
            Assert.True(Math.Abs(counted - m.LastSold) <= 1e-9 * m.LastSold, $"{good.Name}：代金に入る量 {counted:R}・売れた量 {m.LastSold:R}");
            tried++; if (refrigeration && Catalog.IsRefrigerable(good.Id)) chilled++;
        }
        Assert.True(tried >= 2, $"前提が崩れた：試した財が {tried}");
        if (refrigeration) Assert.True(chilled > 0, "前提が崩れた：冷やせる食の財を試していない");
    }

    /// <summary>試験 10：税だけが違う 2 つの盤（徴収の前の手持ち 110・先月の稼ぎ 100・税 10 か 0）で、稼ぎを抜いた手持ち K は 10 と 10（税は手持ちと稼ぎの両方から同じ額を引く）。失業保険の段の請求 x×(C−K) から K を戻して見る。
    /// ⚠突然変異：稼ぎからだけ税を引かない→0 で赤／手持ちからだけ税を引かない→20 で赤／2 か月前の稼ぎの欄 LastEarnedPerMonth を読む→赤（2 つの欄に別の額を置く）。</summary>
    [Fact]
    public void 稼ぎを抜いた手持ちは税を引いた稼ぎで決まる()
    {
        double Kept(bool taxed)
        {
            var (w, r, p, bill) = OnePop(SocialSecurityLaw.Unemployment);
            double unit = bill / 80;   // 代金 80・手持ち 110（税を引いて 100）＝層としては足りている
            p.SetSavings(110 * unit); p.EarnedPerMonth = new MoneyPerMonth(100 * unit); p.LastEarnedPerMonth = new MoneyPerMonth(55 * unit);
            int k = r.Pops.IndexOf(p);
            if (taxed)
            {   // 税の率は、この層のこれから取る税がちょうど 10 になる率（所得税は EarnedPerMonth に比例）
                w.TaxRate = new Share(0.01); double t = Fiscal.TaxBook.Of(w, w.Coef).ByRegion[0][k];
                Assert.True(t > 0, "前提が崩れた：税が立たない");
                w.TaxRate = new Share(0.01 * 10 * unit / t);
                Assert.Equal(10 * unit, Fiscal.TaxBook.Of(w, w.Coef).ByRegion[0][k], 6 * unit > 1 ? 6 : 9);
            }
            else Assert.Equal(0.0, Fiscal.TaxBook.Of(w, w.Coef).ByRegion[0][k]);
            double x = Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.Unemployment);
            return (bill - Paid(w, p, SocialSecurityLaw.Unemployment) / x) / unit;
        }
        Assert.Equal(10.0, Kept(false), 6);
        Assert.Equal(10.0, Kept(true), 6);
    }

    /// <summary>試験 15：層ごとの請求は、州の並び順を逆にしても、同じスレッドで別の世界の州の計算を先に走らせても、1 ビットも違わない（作業欄に残った別の州の籠を読まない）。
    /// 締めの並列・逐次・逆順は CloseParallelTests が計器の全表（relief_s を含む）と国ごとの欄で見る。⚠突然変異：FoodBills が籠を作らずに州の計算の作業欄（F2Order・F2Bp）を読む→赤。</summary>
    [Theory]
    [InlineData(SocialSecurityLaw.PoorLaw)]
    [InlineData(SocialSecurityLaw.Pension)]
    public void 層ごとの請求は州の並び順にも先に走らせた別の州の計算にも依らない(SocialSecurityLaw law)
    {
        var w = Board(law, 0);
        foreach (var r in w.Regions) foreach (var g in r.Goods) if (g.Nutrition > 0) r.Markets[g.Id].Price *= 1 + 0.1 * ((r.Id * 7 + g.Id * 3) % 11);   // 州ごとに安い順が違う盤
        foreach (var r in w.Regions) for (int k = 0; k < r.Pops.Count; k++) r.Pops[k].SetSavings(1e-3 * r.Pops[k].Size * ((r.Id * 5 + k * 7) % 13));   // 層の並び（手持ち÷必要）も州ごとに違う
        Dictionary<Pop, (long, long)> Bits()
        {
            var plan = Fiscal.Relief(w, w.Coef, law); var d = new Dictionary<Pop, (long, long)>(ReferenceEqualityComparer.Instance);
            for (int i = 0; i < plan.Pops.Count; i++) d[plan.Pops[i]] = (BitConverter.DoubleToInt64Bits(plan.Welfare[i]), BitConverter.DoubleToInt64Bits(plan.Pension[i]));
            return d;
        }
        void Same(Dictionary<Pop, (long, long)> a, Dictionary<Pop, (long, long)> b, string what)
        {
            Assert.Equal(a.Count, b.Count);
            foreach (var (p, v) in a) Assert.True(b.TryGetValue(p, out var x) && x == v, $"{what}：{p.ClassName} の請求のビットが違う");
        }
        Assert.True(w.Regions.Count >= 3, "前提が崩れた：州が 3 つ無い");
        var first = Bits(); Assert.True(first.Count > w.Regions.Count, "前提が崩れた：請求の立つ層が少ない");
        w.Regions.Reverse(); Same(first, Bits(), "州の並びを逆"); w.Regions.Reverse();
        var other = Board(SocialSecurityLaw.PoorLaw, 1.0); var r0 = other.Regions[0];
        foreach (var g in r0.Goods) if (g.Nutrition > 0) r0.Markets[g.Id].Price *= 1 + g.Id % 5;
        EconomyStep.Run(r0, other.Coef, world: other);
        Same(first, Bits(), "別の世界の州の計算の後");
    }

    /// <summary>試験 14（見張り）：建国の最初の月は、請求が立っても、支払い率・借り・切り下げが、届きを 0 にして給付を断った同じ盤と 1% 以内。次の月は払える額に歳入が入る。
    /// ⚠見ているのは、分けてもらった国庫が請求より厚い盤だけ（国庫 23,777・請求 135）。国庫が請求より薄い建国の月に安全だという証拠ではない。</summary>
    [Fact]
    public void 建国の月の給付は支払い率と借りと切り下げを動かさない()
    {
        (World Child, MultiNationSim Sim) Born(bool cut)
        {
            var sim = new MultiNationSim(WorldData.Nations(), 1789, _ => new NullAgent()) { DiplomacyFrozen = true };
            sim.StartWarmup(); for (int q = 0; q < 14; q++) sim.StepQuarter();   // イギリスの植民地の州に請求が立つ頃（自然の盤）
            var parent = sim.Nations.First(n => n.World.SelfPower?.Name == "イギリス"); var pw = parent.World;
            var plan = Fiscal.Relief(pw, pw.Coef, pw.SocialSecurityLaw); var ask = new Dictionary<Pop, double>(ReferenceEqualityComparer.Instance);
            for (int i = 0; i < plan.Pops.Count; i++) ask[plan.Pops[i]] = plan.Welfare[i];
            var reg = pw.Regions.Where(r => r.Id != 0).OrderByDescending(r => r.Pops.Sum(p => ask.GetValueOrDefault(p))).First();   // 請求の一番大きい州が独立する
            typeof(MultiNationSim).GetMethod("SpawnNation", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .Invoke(sim, [parent, new List<Region> { reg }, null]);
            var child = sim.Nations[^1].World; Assert.NotSame(pw, child);
            if (cut) foreach (var r in child.Regions) r.AdminFill = 0; else foreach (var r in child.Regions) { r.AdminFill = 1; r.Rule = [1.0, 0.0, 0.0, 0.0]; }
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            return (child, sim);
        }
        var (a, simA) = Born(false); var (b, _) = Born(true);
        Assert.True(a.LastWelfareCostPerMonth.Value > 0, "前提が崩れた：建国の月に請求が立たない"); Assert.Equal(0.0, b.LastWelfareCostPerMonth.Value);
        double scale = Math.Max(1e-9, a.LastWelfareCostPerMonth.Value + a.LastSoldierPayPerMonth.Value + a.LastMilitaryClaimPerMonth.Value + a.LastAdminClaimPerMonth.Value);
        string all = $"支払い率 {a.FiscalFundingRatio.Value} と {b.FiscalFundingRatio.Value}・国債 {a.GovDebt.Value} と {b.GovDebt.Value}・切り下げ {a.CumulativeDevaluation} と {b.CumulativeDevaluation}・請求 {a.LastWelfareCostPerMonth.Value}（大きさの物差し {scale}・国庫 {a.Treasury.Value}）";
        Assert.True(Math.Abs(a.FiscalFundingRatio.Value - b.FiscalFundingRatio.Value) <= 0.01, all);
        Assert.True(Math.Abs(a.GovDebt.Value - b.GovDebt.Value) <= 0.01 * scale, all);
        Assert.True(Math.Abs(a.CumulativeDevaluation - b.CumulativeDevaluation) <= 0.01 * scale, all);
        Assert.True(a.LastRevenuePerMonth.Value > 0, "次の月の払える額に歳入が入らない");
    }
}
