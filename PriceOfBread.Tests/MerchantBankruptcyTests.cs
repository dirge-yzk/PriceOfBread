using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>商人の返せない借りの終わり（枝 fx/merchbankrupt・番号は (2327)）：四半期に 1 度、借りのうち〈貯蓄＋店の荷の値打ち〉で覆えない割合だけの商人が破産して工場労働者へ移り、損は国の資本家の貯蓄から消える。
/// 盤＝イギリスとフランス。どの層の貯蓄も借りも 0・商人の荷も 0 に置いてから、読む州だけに数を置く。社会移動のほかの率は 0＝Meritocracy.Step の 1 回で動くのは破産だけ。期待は手の数。
/// 壊し方（どれも赤になる事を確かめた）：資本家から取らずに借りだけ消す・破産した人が借りを持って移る・店の荷を数えない・全員を破産させる・州ごとに順に取る・商人 0 人の州にも掛ける・CapitalMarket.Investors（商人も含む）から取る・Step から呼ばない・Step の頭（人を動かす前）で呼ぶ。</summary>
[Collection("Instruments")]
public class MerchantBankruptcyTests
{
    private static void Is(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(want - got) <= tol, $"{what}：手の数 {want}・実際 {got}");

    private sealed class Board
    {
        public readonly MultiNationSim Sim = new([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };
        public readonly World W;
        public readonly Region A, B;

        /// <param name="still">真＝社会移動のほかの率を 0 に置く。</param>
        public Board(bool still = true)
        {
            var off = new RatePerQuarter(0);
            foreach (var c in Sim.Nations.Select(n => n.World.Coef))   // 社会移動が読むのは国の係数
            {
            if (still) c.JobSearchRatePerQuarter = c.MiddleExitRatePerQuarter = c.CapitalRiseRatePerQuarter = c.UpperFallRatePerQuarter = c.ClergyJoinRatePerQuarter = c.ClergyExitRatePerQuarter = off;
            if (still) c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
            }
            foreach (var n in Sim.Nations) foreach (var r in n.World.Regions)
            {
                foreach (var p in r.Pops) { p.SetSavings(0); p.Debt = default; if (p.IsSoldier) p.Size = 0; }
                foreach (var m in r.Markets) m.MerchantShare = default;
            }
            foreach (var n in Sim.Nations) n.World.Bank!.HouseholdLoans = default;
            W = Sim.Nations[0].World;
            var two = W.Regions.Where(r => r.MerchantPop is not null && r.InvestorPopIndex >= 0 && r.MeritFromIndex >= 0).Take(2).ToArray(); A = two[0]; B = two[1];
            foreach (var r in two) Worker(r).Size = 200;
        }

        public static Pop Mer(Region r) => r.MerchantPop!;
        public static Pop Worker(Region r) => r.Pops[r.MeritFromIndex];
        public static Pop Capital(Region r) => r.Pops[r.InvestorPopIndex];

        /// <summary>商人の人数・借り・貯蓄と、店に在る商人の荷の値打ち（1 つの財の在庫の半分が商人の物）。</summary>
        public Board Put(Region r, double debt, double savings, double shop, double merchants = 100)
        {
            var m = Mer(r); m.Size = merchants; m.SetSavings(savings); W.Bank!.HouseholdLoans += new MoneyStock(debt) - m.Debt; m.Debt = new MoneyStock(debt);
            var g = r.Markets[0]; g.Stock = 8; g.Price = shop / 4; g.MerchantShare = new Share(0.5);
            return this;
        }

        public double Loans => W.Bank!.HouseholdLoans.Value;
        public double Quarter() { double base0 = W.BaseMoney.Value, folk = W.TotalPopulation; SocialBoards.Quarter(W); Is(folk, W.TotalPopulation, "国の人口", 1e-6); return W.BaseMoney.Value - base0; }
    }

    /// <summary>商人 100・借り 60・貯蓄 10・店の荷 20・資本家 1,000＝覆えない 30 が消え、半分の 50 人が労働者へ。残った人の 1 人あたりの借りは 0.6 のまま。</summary>
    [Fact]
    public void 覆えない割合だけの商人が破産し_同じ額が資本家の貯蓄から消える()
    {
        var b = new Board(); b.Put(b.A, 60, 10, 20); Board.Capital(b.A).SetSavings(1000);
        Is(0, b.Quarter(), "基礎の貨幣の動き");
        var m = Board.Mer(b.A);
        Is(30, m.Debt.Value, "残った借り"); Is(30, b.Loans, "家計の与信"); Is(970, Board.Capital(b.A).Savings.Value, "資本家の貯蓄"); Is(50, m.Size, "商人"); Is(250, Board.Worker(b.A).Size, "工場労働者");
        Is(10, m.Savings.Value, "商人の貯蓄"); Is(0.6, m.Debt.Value / m.Size, "1 人あたりの借り"); Is(0, Board.Worker(b.A).Debt.Value, "工場労働者の借り"); Is(0, Board.Worker(b.A).Savings.Value, "工場労働者の貯蓄");
        Is(0, b.Quarter(), "次の四半期の基礎の貨幣の動き"); Is(30, m.Debt.Value, "次の四半期の借り（覆える分は残る）"); Is(50, m.Size, "次の四半期の商人");
    }

    /// <summary>覆えない額が 0 なら破産 0・0.3 だけなら 100×0.3÷30.3 人（段が無い）。</summary>
    [Theory]
    [InlineData(30, 0, 30)]
    [InlineData(12, 0, 12)]
    [InlineData(30.3, 0.99009900990099, 30)]
    [InlineData(30.0003, 0.0009999900001, 30)]
    public void 覆えない額が小さければ破産も小さい(double debt, double gone, double left)
    {
        var b = new Board(); b.Put(b.A, debt, 10, 20); Board.Capital(b.A).SetSavings(1000); b.Quarter();
        Is(100 - gone, Board.Mer(b.A).Size, "商人"); Is(left, Board.Mer(b.A).Debt.Value, "残った借り"); Is(1000 - (debt - left), Board.Capital(b.A).Savings.Value, "資本家の貯蓄");
    }

    [Fact]
    public void 資本家の貯蓄が足りなければ取れた分だけ終わる()
    {
        var b = new Board(); b.Put(b.A, 60, 10, 20); Board.Capital(b.A).SetSavings(12); Is(0, b.Quarter(), "基礎の貨幣の動き");
        Is(48, Board.Mer(b.A).Debt.Value, "残った借り"); Is(80, Board.Mer(b.A).Size, "商人"); Is(0, Board.Capital(b.A).Savings.Value, "資本家の貯蓄"); Is(48, b.Loans, "家計の与信");
    }

    /// <summary>覆えない額 30 と 10 の 2 州・資本家は 2 州に 5 と 15＝消えるのは 15 と 5。州の並びを入れ替えても同じ。</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 足りない時はどの州も同じ割りで消え_州の並びに依らない(bool swap)
    {
        var b = new Board(); b.Put(b.A, 60, 10, 20); b.Put(b.B, 40, 10, 20); Board.Capital(b.A).SetSavings(5); Board.Capital(b.B).SetSavings(15);
        if (swap) b.W.Regions.Reverse();
        Meritocracy.EndUncoveredBills(b.W);
        Is(45, Board.Mer(b.A).Debt.Value, "覆えない 30 の州の借り"); Is(35, Board.Mer(b.B).Debt.Value, "覆えない 10 の州の借り"); Is(75, Board.Mer(b.A).Size, "商人（30 の州）"); Is(87.5, Board.Mer(b.B).Size, "商人（10 の州）");
        Is(0, Board.Capital(b.A).Savings.Value + Board.Capital(b.B).Savings.Value, "資本家の貯蓄"); Is(80, b.Loans, "家計の与信");
    }

    [Fact]
    public void 手元の国債は覆いに数えず_破産した人は持って行かない()
    {
        var b = new Board(); b.Put(b.A, 60, 10, 20); Board.Mer(b.A).BondHoldings = new MoneyStock(100); Board.Capital(b.A).SetSavings(1000);
        Meritocracy.EndUncoveredBills(b.W);
        Is(30, Board.Mer(b.A).Debt.Value, "残った借り"); Is(50, Board.Mer(b.A).Size, "商人"); Is(970, Board.Capital(b.A).Savings.Value, "資本家の貯蓄"); Is(100, Board.Mer(b.A).BondHoldings.Value, "商人の国債"); Is(0, Board.Worker(b.A).BondHoldings.Value, "工場労働者の国債");
    }

    /// <summary>損を持つのは国の資本家の層だけ：別の州の資本家は払い、別の国の資本家と、同じ州の技師・医者などは払わない。</summary>
    [Theory]
    [InlineData("別の州", 30, 50)]
    [InlineData("別の国", 60, 100)]
    [InlineData("ほかの近代の層", 60, 100)]
    public void 損は国の資本家の層だけが持つ(string where, double debt, double merchants)
    {
        var b = new Board(); b.Put(b.A, 60, 10, 20); var fr = b.Sim.Nations[1].World.Regions.First(r => r.InvestorPopIndex >= 0);
        var payer = where switch { "別の州" => new[] { Board.Capital(b.B) }, "別の国" => [Board.Capital(fr)], _ => b.A.Pops.Where((p, i) => i != b.A.InvestorPopIndex && i != b.A.MerchantPopIndex).ToArray() };
        foreach (var p in payer) p.SetSavings(1000);
        Meritocracy.EndUncoveredBills(b.W);
        Is(debt, Board.Mer(b.A).Debt.Value, "残った借り"); Is(merchants, Board.Mer(b.A).Size, "商人"); Is(1000 * payer.Length - (60 - debt), payer.Sum(p => p.Savings.Value), "貯蓄"); Is(10, Board.Mer(b.A).Savings.Value, "商人の貯蓄");
    }

    [Fact]
    public void 商人の居ない州の借りには触れない()
    {
        var b = new Board(); b.Put(b.A, 60, 0, 20, merchants: 0); Board.Capital(b.A).SetSavings(1000); Meritocracy.EndUncoveredBills(b.W);
        Is(60, Board.Mer(b.A).Debt.Value, "借り"); Is(1000, Board.Capital(b.A).Savings.Value, "資本家の貯蓄"); Is(200, Board.Worker(b.A).Size, "工場労働者"); Is(60, b.Loans, "家計の与信");
    }

    /// <summary>何も持たない商人は全員が破産し、人も借りもちょうど 0 になる。資本家が多くの州に分かれ、取った額の和に丸めの端数が出ても残さない（借り 30 通り）。</summary>
    [Fact]
    public void 何も持たない商人は全員が破産し人も借りも0になる()
    {
        for (int k = 1; k <= 30; k++)
        {
            var b = new Board(); b.Put(b.A, 0.7 * k / 3, 0, 0, merchants: 0.1 * k); double each = 1000.0 / 3; foreach (var r in b.W.Regions) if (r.InvestorPopIndex >= 0) { Board.Capital(r).SetSavings(each); each *= 1.1; }
            Meritocracy.EndUncoveredBills(b.W);
            Assert.Equal(0.0, Board.Mer(b.A).Debt.Value); Assert.Equal(0.0, Board.Mer(b.A).Size); Is(200 + 0.1 * k, Board.Worker(b.A).Size, "工場労働者"); Is(0, b.Loans, "家計の与信");
        }
    }

    /// <summary>毎四半期、借りが 9 増え、店の荷と貯蓄が減る商人を 40 四半期：段の直後ごとに 借り≦貯蓄＋店の荷。基礎の貨幣と与信＝借りの和はどの四半期も保つ。</summary>
    [Fact]
    public void 損を続ける商人の借りは段の直後ごとに貯蓄と店の荷までに戻る()
    {
        var b = new Board(); b.Put(b.A, 20, 10, 20); b.Put(b.B, 5, 10, 20); Board.Capital(b.A).SetSavings(600); Board.Capital(b.B).SetSavings(400); int broke = 0;
        for (int q = 0; q < 40; q++)
        {
            foreach (var r in new[] { b.A, b.B })
            {
                var m = Board.Mer(r); double shop = r.Markets[0].Price * 4;
                b.Put(r, m.Debt.Value + 9, m.Savings.Value * .9, shop * .97, m.Size); double cover = m.Savings.Value + shop * .97;
                Assert.Equal(m.Debt.Value > cover, Meritocracy.UncoveredBill(r, m).Value > 0);
            }
            double had = Board.Mer(b.A).Size; Is(0, b.Quarter(), $"四半期 {q} の基礎の貨幣の動き");
            foreach (var r in new[] { b.A, b.B }) Assert.True(Board.Mer(r).Debt.Value <= Board.Mer(r).Savings.Value + r.Markets[0].Price * 4 + 1e-9, $"四半期 {q}：{r.Name} の借りが貯蓄と店の荷を超えたまま");
            Is(b.W.Regions.Sum(r => r.Pops.Sum(p => p.Debt.Value)), b.Loans, $"四半期 {q} の与信と借りの和"); if (Board.Mer(b.A).Size < had - 1e-9) broke++;
        }
        Assert.True(broke > 30, $"前提が崩れた：破産した四半期が {broke}"); Assert.True(Board.Mer(b.A).Size > 0, "商人が 1 人も残らない");
    }

    /// <summary>破産は、同じ四半期のほかの移りを変えない：社会移動の率をそのままにした 2 つの盤で、違うのは店の荷のうち商人の物の割合だけ（借りを覆えない・覆える）。商人と工場労働者のほかの全ての層の人数がビットまで同じで、2 つの盤の商人の差＝工場労働者の差。
    /// 工場労働者 1 人の稼ぎ 1・ほかの民の層 2.2＝昇格の比 2.2÷1.5 は頭打ちの手前＝薄まれば入りが増える形。破産を段の頭に置くと赤。</summary>
    [Fact]
    public void 破産した人は同じ四半期の昇格と職探しを変えない()
    {
        Board Make(double share)
        {
            var b = new Board(still: false); b.Put(b.A, 60, 10, 200); b.A.Markets[0].MerchantShare = new Share(share); Board.Capital(b.A).SetSavings(1000); Board.Worker(b.A).SetSavings(400);
            foreach (var r in b.W.Regions) foreach (var p in r.Pops) { p.LastEarnedPerMonth = new MoneyPerMonth((ReferenceEquals(p, Board.Worker(r)) ? 1.0 : ReferenceEquals(p, r.MerchantPop) ? 1.5 : 2.2) * p.Size); p.EducationFill = 0.5; p.Literacy = 0.5; }
            Board.Worker(b.A).UnemploymentEma = new Share(0.1);
            return b;
        }
        Board bad = Make(0.05), good = Make(0.5); double[] before = bad.A.Pops.Select(p => p.Size).ToArray(); Assert.True(Meritocracy.UncoveredBill(bad.A, Board.Mer(bad.A)).Value > 25 && Meritocracy.UncoveredBill(good.A, Board.Mer(good.A)).Value == 0, "前提が崩れた：覆えない額");
        Is(0, bad.Quarter(), "基礎の貨幣の動き", 1e-6); good.Quarter(); int up = 0;
        for (int k = 0; k < bad.W.Regions.Count; k++)
        {
            Region x = bad.W.Regions[k], y = good.W.Regions[k];
            for (int i = 0; i < x.Pops.Count; i++) if (i != x.MerchantPopIndex && i != x.MeritFromIndex) Assert.True(x.Pops[i].Size == y.Pops[i].Size, $"{x.Name} の層 {i}：破産の在る盤 {x.Pops[i].Size}・無い盤 {y.Pops[i].Size}");
        }
        foreach (int i in new[] { bad.A.MeritToIndex, bad.A.TeacherPopIndex, bad.A.DoctorPopIndex, bad.A.ArtisanPopIndex }) if (i >= 0 && bad.A.Pops[i].Size > before[i]) up++;
        double gone = Board.Mer(good.A).Size - Board.Mer(bad.A).Size; Assert.True(gone > 20 && up >= 2, $"前提が崩れた：破産した人 {gone}・入りの在る層 {up}"); Is(gone, Board.Worker(bad.A).Size - Board.Worker(good.A).Size, "工場労働者の差");
    }

    /// <summary>計器：同じ盤（覆えない 30・資本家 1,000）で、破産した人・消えた借り・半分を超えた州・国の損の割合が手の数。突然変異：前の人数でなく後の人数で割る・損を州の数だけ重ねる→赤。</summary>
    [Fact]
    public void 計器の破産の列は手の数と同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mbank_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("mbill_s");
        try
        {
            var b = new Board(); b.Put(b.A, 60, 10, 20); b.Put(b.B, 100, 10, 20); Board.Capital(b.A).SetSavings(1000); foreach (var r in new[] { b.A, b.B }) Instruments.MbillHead(b.W, r);
            double Food(Region r) => EconomyStep.NextFoodOf(r, b.W).Of(r, r.MerchantPopIndex) / Board.Mer(r).Size; double fa = Food(b.A), fb = Food(b.B); Assert.True(fa > 0 && fb > 0, "前提が崩れた：食の代金が 0");
            Meritocracy.Step(b.W, b.W.Coef); string[] head = Instruments.MbillHeaderText.Split('\t')[4..], nat = Instruments.MbillNationHeaderText.Split('\t')[2..];
            void Col(Region r, string name, double want) { double got = Instruments.MbillGet(r)![Array.IndexOf(head, name)]; Is(1, want == 0 ? 1 + got : got / want, $"{r.Name} の {name}（手の数 {want}）"); }
            Col(b.A, "quarters", 1); Col(b.A, "liveQ", 1); Col(b.A, "lowQ", 0); Col(b.A, "merchQ", 100); Col(b.A, "debtQF", 60 / fa); Col(b.A, "savQF", 10 / fa); Col(b.A, "shopQF", 20 / fa); Col(b.A, "holeQF", 30 / fa); Col(b.A, "lossQF", 30 / fa); Col(b.A, "bankruptK", 50); Col(b.A, "halfQ", 0);
            Col(b.B, "holeQF", 70 / fb); Col(b.B, "lossQF", 70 / fb); Col(b.B, "bankruptK", 70); Col(b.B, "halfQ", 1); Col(b.B, "allQ", 0); Col(b.B, "enterK", 0);
            var v = Instruments.MbillNationGet(b.W)!; void Nat(string name, double want) => Is(want, v[Array.IndexOf(nat, name)], $"国の {name}");
            Assert.Equal(nat.Length, v.Length); Nat("quarters", 1); Nat("investorSavQ", 1000); Nat("merchDebtQ", 160); Nat("holeQ", 100); Nat("lossQ", 100); Nat("lossShareMax", 0.1); Nat("over1Q", 1); Nat("hhLoansQ", 160);
            b = new Board(); b.Put(b.A, 60, 0, 0); Board.Capital(b.A).SetSavings(1000); Instruments.MbillHead(b.W, b.A); Meritocracy.Step(b.W, b.W.Coef); Col(b.A, "allQ", 1); Col(b.A, "halfQ", 1); Col(b.A, "bankruptK", 100);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>(2375) 計器の国×年の表 mbilln_s の右端 3 列（銀行の信頼・金融の過熱度・政策金利）：見出しの最後の 3 つの名と、1 四半期の積みが手で置いた値と同じ（四半期の数 1 の行なので割らずに同じ）・列の数と積みの数が同じ。⚠突然変異：列の並びを 1 つずらす→赤。</summary>
    [Fact]
    public void 計器の国の表の信頼と過熱と政策金利の列は置いた値と同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mbank_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("mbill_s");
        try
        {
            var b = new Board(); b.Put(b.A, 60, 10, 20); b.Put(b.B, 100, 10, 20); Board.Capital(b.A).SetSavings(1000);
            b.W.Bank!.Confidence = 0.625; b.W.Bank!.Heat = 0.375; b.W.InterestRate = 0.0375;
            foreach (var r in new[] { b.A, b.B }) Instruments.MbillHead(b.W, r);
            Meritocracy.Step(b.W, b.W.Coef);
            string[] nat = Instruments.MbillNationHeaderText.Split('\t')[2..];
            Assert.Equal(["confidenceQ", "heatQ", "policyRateQ"], nat[^3..]);
            var v = Instruments.MbillNationGet(b.W)!; Assert.Equal(nat.Length, v.Length);
            Assert.Equal(1, v[Array.IndexOf(nat, "quarters")]);
            Is(0.625, v[Array.IndexOf(nat, "confidenceQ")], "信頼"); Is(0.375, v[Array.IndexOf(nat, "heatQ")], "過熱"); Is(0.0375, v[Array.IndexOf(nat, "policyRateQ")], "政策金利");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>計器：清算の後に残る借り 80 のうち、手元の貯蓄 15 と店の荷 20 で覆えない分は 45（返しで貯蓄と借りが同じだけ減っても変わらない）・手取りと国債は食の代金で割る。</summary>
    [Fact]
    public void 計器の返し残しのうち覆えない分は手の数と同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mbank_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("mbill_s");
        try
        {
            var b = new Board(); b.Put(b.A, 80, 15, 20); var m = Board.Mer(b.A); m.EarnedPerMonth = new MoneyPerMonth(-7); m.BondHoldings = new MoneyStock(3); double f = EconomyStep.NextFoodOf(b.A, b.W).Of(b.A, b.A.MerchantPopIndex) / 100;
            Instruments.MbillHead(b.W, b.A); Instruments.MbillRepay(b.W, b.A, m, 55, 40, 0); Instruments.MbillHead(b.W, b.A);
            string[] head = Instruments.MbillHeaderText.Split('\t')[4..]; var v = Instruments.MbillGet(b.A)!; void Col(string name, double want) => Is(1, v[Array.IndexOf(head, name)] / want, name);
            Col("leftF", 80 / f); Col("uncoverF", 45 / f); Col("netF", -7 / f); Col("bondF", 3 / f);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>計器の国×年と国×年×階級の表：1 年に 4 四半期・階級の人数の和＝国の人口・工場への投資の発注＝lux_s の同じ列の和・破産の損は州の表と同じ国と年にだけ在る。</summary>
    [Fact]
    public void 計器の国の表は階級の表と贅沢の表と合う()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mbank_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("mbill_s,mbilln_s,mbillc_s,lux_s");
        try
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
            Instruments.Phase(sim, 7UL, "open"); Instruments.Phase(sim, 7UL, "warm");
            try { for (int q = 0; q < 6; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 7UL, q); } } finally { Instruments.Close(sim); }
            Dictionary<string, string>[] Read(string t) { var l = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, t + "_s7.tsv")).Select(x => x.Split('\t')).ToArray(); Assert.All(l, x => Assert.Equal(l[0].Length, x.Length)); return l.Skip(1).Select(x => l[0].Zip(x).ToDictionary(k => k.First, k => k.Second)).ToArray(); }
            double D(string s) => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); var nat = Read("mbilln"); var cls = Read("mbillc"); var lux = Read("lux"); var bill = Read("mbill");
            Assert.Equal(4, nat.Length); Assert.Equal(12.0, nat.Sum(x => D(x["quarters"])));
            foreach (var n in nat)
            {
                bool Same(Dictionary<string, string> x) => x["year"] == n["year"] && x["nation"] == n["nation"]; var c = cls.Where(Same).ToArray();
                Is(1, c.Sum(x => D(x["sizeK"])) / D(n["popK"]), "階級の人数の和÷国の人口", 1e-5); Assert.True(D(n["investorSavQ"]) > 0 && D(n["capacityQ"]) > 0 && D(n["broadQ"]) > 0, "国の列が 0");
                Assert.Equal(D(n["lossQ"]) > 0, bill.Where(Same).Sum(x => D(x["bankruptK"])) > 0);
            }
            // lux_s の年は四半期の末に進んだ後の年＝年ごとには並ばないので、走りの全部の和で比べる
            foreach (var g in cls.GroupBy(x => (x["nation"], x["classId"]))) { double got = g.Sum(x => D(x["investQ"])), want = lux.Where(l => (l["nation"], l["classId"]) == g.Key).Sum(l => D(l["construction"])); Is(1, want == 0 ? 1 + got : got / want, $"{g.Key} の投資の発注", 1e-5); }
            Assert.True(cls.Sum(x => D(x["investQ"])) > 0, "投資の発注が 1 件も無い");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
