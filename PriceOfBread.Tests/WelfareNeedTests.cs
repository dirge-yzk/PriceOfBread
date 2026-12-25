using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2277) 社会保障を足りない分から決める線：式と数え方の側（Fiscal.Relief・ReliefOf・AloneShare・FoodBills）。
/// ⚠突然変異：C−S を C に替える→ReliefOf の試験と手持ちの足りている層の試験が赤／届きを掛けない→届きの試験が赤／K＝S−稼ぎ に戻す→K の試験が赤／
/// FoodBills の傷む率を外す・安い順の詰めを全量の代金にする→物が足りない時の試験が赤。</summary>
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
        Assert.Equal(0.0, Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.PoorLaw, false));
        Assert.Equal(0.0, Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.WorkersComp, false));
        double u1 = Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.Unemployment, false);
        double part = LaborSupply.FemaleParticipation(r, w.Coef, 1.0);
        Assert.Equal(LaborSupply.AdultWork(p.Ages, w.Coef, part, 1.0), u1, 12);
        Assert.True(u1 > 0 && u1 < p.AgeShare(15, 60) + p.AgeShare(60, double.PositiveInfinity), "働きに出ない女と子まで数えている");
        double up = Fiscal.AloneShare(r, p, w.Coef, SocialSecurityLaw.Pension, true);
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
            var p = r.Pops[k];
            EconomyStep.FoodBills(r, w, w.Coef, new double[r.Pops.Count], out double u);
            var bills = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bills, out u);
            double C = bills[k]; Assert.True(C > 0 && u > 0);
            p.FoodNeed = u * p.Size; p.UnemploymentRate = new Share(0.5);
            p.SetSavings(0.9 * C); p.LastEarnedPerMonth = new MoneyPerMonth(earned * p.Size);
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
}
