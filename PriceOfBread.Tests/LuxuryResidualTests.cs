using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2242) c347lx 贅沢の財と家事奉仕を、先月の手取りから税・港・必需・建設の払いを引いた残りで買う（事前登録 measurements/m2242_20261224_prereg_lx.txt [3]）。
/// 盤は試験の中で置く：1 州・財は必需 N（1 人 40）・贅沢 L（λ＝1 の費用 5）・家事奉仕 S（同 1）・値段はどれも 1（参照と同じ）・在庫は厚い。期待は手の数（紙の台本 scripts/instruments/c347lx/paper_lx.py）。
/// 土台：先月の手取り 100・税 10・先月の必需 40・建設 20 → 残り 30・λ 5・贅沢 25・家事奉仕 5。突然変異の表は measurements/m2242_20261224_mutants.txt。</summary>
[Collection("Instruments")]
public class LuxuryResidualTests
{
    private const int N = Catalog.ClothingId, L = Catalog.WatchId, S = Catalog.DomesticServiceId, Lab = Catalog.LaborId;
    private const double Near = 1e-9;

    private static Good G(int id, double need, double elasticity = 0.9) => new()
    {
        Id = id, Name = Catalog.Goods[id].Name, Tier = Catalog.Goods[id].Tier, BaseNeed = need, RefPrice = 1.0, Elasticity = elasticity, WearRatePerMonth = 0, NonTradeable = Catalog.Goods[id].NonTradeable,
    };

    /// <summary>試す層 1 つ（並びの 0・人数 <paramref name="size"/>・貯蓄は厚い）の州。先月の必需の払い <paramref name="needPaid"/> は先月の買った量に置く。</summary>
    private static (Region R, Pop P) Board(double earned = 100, double needPaid = 40, double savings = 1e6, double size = 1, double luxCost = 5, double svcCost = 1, Pop? who = null)
    {
        var mk = new Market[Catalog.Goods.Length];
        for (int i = 0; i < mk.Length; i++) mk[i] = new Market { Price = 1.0, Stock = 1e9, TargetStock = 1 };
        var p = who ?? new Pop { ClassId = PopClass.Noble, ClassName = "貴族", IsUrban = false, Size = size, Savings = new MoneyStock(savings), EarnedPerMonth = new MoneyPerMonth(earned) };
        var bought = new double[p.ClassId + 1]; bought[p.ClassId] = needPaid; mk[N].PopBought = bought;
        Good need = G(N, 40 / p.Size), lux = G(L, luxCost), svc = G(S, svcCost, 0.7);
        var r = new Region { Id = 0, Name = "盤", Discovered = Enumerable.Repeat(true, 4096).ToArray(), Goods = [need, lux, svc], Pops = [p], Producers = [], Markets = mk };
        return (r, p);
    }

    private static void Month(Region r, double tax, Coefficients? c = null, World? w = null) => EconomyStep.Run(r, c ?? new Coefficients(), world: w, taxClaims: [tax]);

    private static void Is(double want, double got, string what, double tol = Near) => Assert.True(Math.Abs(want - got) <= tol, $"{what}：手の数 {want}・実際 {got}");

    private static void Orders(Region r, double lux, double svc, string what, double tol = Near)
    {
        Is(lux, r.Markets[L].LastDemand * r.Markets[L].Price, what + "：贅沢の注文の額", tol);
        Is(svc, r.Markets[S].LastDemand * r.Markets[S].Price, what + "：家事奉仕の注文の額", tol);
    }

    // ---------------- 建設の盤（投資家）：建造物・機械・労働力を足し、建てたい額を手で決める
    private static Region InvestorBoard(double earned, double needPaid, double savings, double lux = 5, double svc = 1)
    {
        var (r, p) = Board(earned, needPaid, savings, luxCost: lux, svcCost: svc, who: new Pop { ClassId = PopClass.Capitalist, ClassName = "資本家", IsUrban = true, Size = 1, Savings = new MoneyStock(savings), EarnedPerMonth = new MoneyPerMonth(earned) });
        Good building = G(Catalog.BuildingId, 0), machine = G(new Coefficients().MachineGoodId, 0), labor = G(Lab, 0);
        r.Goods = [.. r.Goods, building, machine, labor];
        r.Pops = [p, new Pop { ClassId = PopClass.Worker, ClassName = "労働者", IsUrban = true, Size = 1, Savings = new MoneyStock(1e6) }];
        r.Producers = [new Producer { GoodId = Lab, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 1 }];
        r.InvestorPopIndex = 0; r.CapitalEnabled = true;
        return r;
    }

    private const int Fac = Catalog.FurnitureId;

    /// <summary>民間の建てたい額がちょうど <paramref name="want"/> になる工場を投資家の盤へ足す：先月の儲け＝want÷0.6（割合＝傷み 0.003÷(国債の基礎金利の月の率 0.002＋0.003)）。
    /// 2 スロット在るので見込みは立たず、原価（労働 100）が値段 1 を超えるので今月は作らず・買わない。持ち主は労働者＝投資家の払いには出ない。</summary>
    private static Region Wanting(Region r, double want)
    {
        r.Goods = [.. r.Goods, G(Fac, 0)]; r.SlotsPlaced = true;
        r.Producers.Add(new Producer { GoodId = Fac, BuysLabor = true, Scale = 2, Productivity = 1.0, MarginalCost = 1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, LastRevenue = want / 0.6, Inputs = [new Input(Lab, 100)] });
        return r;
    }

    [Fact]
    public void 盤1_残りは贅沢と家事奉仕に全部割り当てる_必需はそのまま()
    {
        var r = Wanting(InvestorBoard(100, 40, 1e6), 20); Month(r, 10);
        Orders(r, 25, 5, "盤 1"); Is(40, r.Markets[N].PopBought![PopClass.Capitalist], "必需の量");
        Is(90, r.Pops[0].PaidPerMonth.Value, "払いの和（必需 40＋建設 20＋贅沢と家事奉仕 30）", 1e-6);
    }

    [Theory]
    [InlineData(100, 10.8, 59.2)]   // 盤 2：先月の必需 10.8（建設 20 は税の並びに足して置く）
    [InlineData(60, 40, 0)]         // 盤 3：残りが無い（60−30−40＜0）
    [InlineData(100, 40, 30)]
    [InlineData(100, 70, 0)]        // 残りがちょうど 0
    [InlineData(100, 69.99, 0.01)]  // 0 の手前とつながる
    public void 盤2と3_残りが無ければ買わず_必需は買う(double earned, double needPaid, double left)
    {
        var (r, _) = Board(earned, needPaid); Month(r, 30);
        Orders(r, left * 5 / 6, left / 6, $"稼ぎ {earned}・必需 {needPaid}"); Is(40, r.Markets[N].LastDemand, "必需の注文");
    }

    [Fact]
    public void 盤4_建てたい額が残りを超えれば買わない()
    {
        var r = Wanting(InvestorBoard(100, 40, 1e6), 60); Month(r, 10);
        Orders(r, 0, 0, "建てたい額 60"); var r2 = Wanting(InvestorBoard(100, 40, 1e6), 50); Month(r2, 10); Orders(r2, 0, 0, "建てたい額 50（残りちょうど 0）", 1e-6);
    }

    [Fact]
    public void 盤5_値段が参照の100分の1でも量は有限で払いの和は残り()
    {
        var (r, _) = Board(); r.Markets[L].Price = 0.01; Month(r, 30);
        Orders(r, 22.779412, 7.220588, "値段 100 分の 1", 1e-5); Is(30, r.Markets[L].LastDemand * 0.01 + r.Markets[S].LastDemand, "払いの和", 1e-6);
    }

    [Fact]
    public void 盤6_贅沢の財が無い州は何も起きない()
    {
        var (r, p) = Board(luxCost: 0, svcCost: 0); Month(r, 30);
        Orders(r, 0, 0, "贅沢の財が無い"); Is(40, p.PaidPerMonth.Value, "払いは必需だけ"); Assert.True(double.IsFinite(p.Savings.Value));
        Assert.Equal(0.0, LuxuryResidual.Lambda(30, 0)); Assert.Equal(0.0, LuxuryResidual.Allot(double.NaN));
    }

    /// <summary>贅沢 L が必需 N の投入＝清算は L が先。手元 45 のうち必需の 40 を取り置く。</summary>
    [Theory]
    [InlineData(56, 5)]    // 残り 6・λ 1
    [InlineData(80, 5)]    // 残り 30・λ 5（25 欲しいが、手元の残りは 5）
    public void 盤7_贅沢が必需より先に清算される月も必需の量は変わらない(double earned, double lux)
    {
        var (r, _) = Board(earned, 40, 45); r.Markets[L].LastRation = new Share(1); First(r, L, N);
        Month(r, 10);
        Is(lux, r.Markets[L].PopBought![PopClass.Noble], "贅沢の量", 1e-6); Is(40, r.Markets[N].PopBought![PopClass.Noble], "必需の量", 1e-6);
    }

    /// <summary>財 <paramref name="first"/> を <paramref name="user"/> の投入にする（ほんの少し）＝清算の順で先に来る。</summary>
    private static void First(Region r, int first, int user)
    {
        r.Pops = [.. r.Pops, new Pop { ClassId = PopClass.Peasant, ClassName = "農民", IsUrban = false, Size = 1, Savings = new MoneyStock(1e6) }];
        r.Producers = [new Producer { GoodId = user, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = r.Pops.Count - 1, OwnerPopIndex = r.Pops.Count - 1, RentShare = default, Output = 1, Scale = 1, Inputs = [new Input(first, 1e-6)] }];
    }

    [Fact]
    public void 盤17_家事奉仕が先に清算される月は贅沢の分を同じ倍率で取り置く()
    {
        var (r, _) = Board(80, 40, 27); r.Goods.First(g => g.Id == N).BaseNeed = 0;   // 必需は済み（先月の払い 40 は残る）
        First(r, S, L); Month(r, 10);
        Is(2, r.Markets[S].PopBought![PopClass.Noble], "家事奉仕の量（27−取り置き 25）", 1e-6); Is(25, r.Markets[L].PopBought![PopClass.Noble], "贅沢の量", 1e-6);
    }

    /// <summary>医療（値段 2・家事奉仕より高い＝家計の順では後）が家事奉仕の投入で先に清算される月：手元 34−贅沢 25−家事奉仕の取り置き 5＝4 だけ医療に使う（量 2）。取り置きに λ が無いと 8（量 4）で、家事奉仕が 1 しか買えない。</summary>
    [Fact]
    public void 盤21_家事奉仕の取り置きも同じ倍率()
    {
        var (r, _) = Board(80, 40, 34); r.Goods.First(g => g.Id == N).BaseNeed = 0;
        var health = G(Catalog.HealthcareId, 20); r.Goods = [.. r.Goods, health]; r.Markets[Catalog.HealthcareId].Price = 2; First(r, Catalog.HealthcareId, S); Month(r, 10);
        Is(25, r.Markets[L].PopBought![PopClass.Noble], "贅沢の量", 1e-6); Is(2, r.Markets[Catalog.HealthcareId].PopBought![PopClass.Noble], "医療の量", 1e-5); Is(5, r.Markets[S].PopBought![PopClass.Noble], "家事奉仕の量", 1e-5);
    }

    /// <summary>港の四半期の額 36＝月割 12。門が閉じている（国の船が足りている）州は引かない。</summary>
    [Theory]
    [InlineData(0.5, 18)]
    [InlineData(1.0, 30)]
    public void 盤8_港の投資は月割で引く(double throttle, double left)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789); var w = sim.Nations[0].World;
        var known = Enumerable.Repeat(true, Math.Max(4096, w.Discovered?.Length ?? 0)).ToArray(); w.Discovered = known; w.WarmupFrozen = false;
        double savings = 36 / w.Coef.PortInvestFrac.Value;
        var (r, _) = Board(100, 40, savings); r.IsPort = true; w.ShipCapacity = 1; foreach (var x in w.Regions) x.LastTradeThrottle = throttle; r.LastTradePotential = r.PortCapacity + 1; r.InvestorPopIndex = 0;
        Month(r, 30, w.Coef, w);
        Orders(r, left * 5 / 6, left / 6, $"混み {throttle}");
    }

    [Fact]
    public void 盤9_建てたいが予算で切られた分も贅沢へ回さない()
    {
        double savings = 15 / 0.05;   // 予算＝貯金×0.05＝15
        var r = Wanting(InvestorBoard(100, 40, savings), 20); Month(r, 10);
        Orders(r, 25, 5, "建てたい額 20・予算 15", 1e-6); Is(85, r.Pops[0].PaidPerMonth.Value, "払いの和（必需 40＋建設 15＋30）", 1e-6);
    }

    /// <summary>まだ 1 スロット無い工場の見込みは稼ぎに入っていないお金＝予算で切られても贅沢の割り当てから取り置かない（実際に出した建設の払いは引く）。</summary>
    [Fact]
    public void 盤22_予算で切られた見込みの分は稼ぎから取り置かない()
    {
        var r = Wanting(InvestorBoard(100, 40, 200), 0); var p = r.Producers[^1]; p.Scale = 0; p.LastInputFill = 1; r.Markets[Fac].Price = 1e4;   // 見込み≫予算 10
        Month(r, 10); Orders(r, 40.0 * 5 / 6, 40.0 / 6, "残り＝100−10−40−建設 10", 1e-6);
    }

    [Fact]
    public void 盤10_建材が半分しか届かなかった月の次は半分だけ引く()
    {
        var c = new Coefficients(); var r = Wanting(InvestorBoard(100, 40, 1e6), 20);
        foreach (int g in new[] { Catalog.BuildingId, c.MachineGoodId, Lab }) r.Markets[g].LastRation = new Share(0.5);
        Month(r, 10, c); Orders(r, 40.0 * 5 / 6, 40.0 / 6, "届いた割合 0.5", 1e-6);
    }

    [Fact]
    public void 盤11_前の月から持ち越した建材の分は引かない()
    {
        var r = Wanting(InvestorBoard(100, 40, 1e6), 20);
        r.ConstructionCarryover = new double[r.Markets.Length]; r.ConstructionCarryover[Catalog.BuildingId] = 4;
        Month(r, 10); Orders(r, 34.0 * 5 / 6, 34.0 / 6, "持ち越し 4", 1e-6);
    }

    /// <summary>商人：額面 100。本物の清算の頭で、先月の荷の代金を返す（返した額は稼ぎから引かれる）。その後の借りは次の荷の代金＝割り当ては読まない。</summary>
    [Theory]
    [InlineData(45, 1000, 55, 5, 5)]      // 盤 12：手取り 55・残り 5
    [InlineData(120, 30, 70, 20, 0)]      // 盤 13：30 だけ返す・手取り 70・残り 20・使えるお金 0 なので注文 0
    public void 盤12と13_返した荷の代金は1度だけ引く(double debt, double savings, double net, double left, double order)
    {
        var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
        var home = sim.Nations.SelectMany(n => n.World.Regions).First(r => r.MerchantPop is { } m && m.Size > 1e-6);
        foreach (var r0 in sim.Nations.SelectMany(n => n.World.Regions)) foreach (var m in r0.Markets) { m.Stock = 0; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 0; }   // 荷は動かない
        foreach (var n in sim.Nations) { n.World.TaxRate = default; n.World.ProgressiveTax = 0; n.World.PollTax = 0; n.World.LandTax = 0; }   // 直接税の無い盤＝返しの頭で残す次の税は 0
        var p = home.MerchantPop!; p.Size = 1; p.SetSavings(savings); p.Debt = new MoneyStock(debt); p.EarnedPerMonth = new MoneyPerMonth(100);
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        Is(net, p.EarnedPerMonth.Value, "手取り"); Is(savings - (100 - net), p.Savings.Value, "返した後の貯蓄"); Is(debt - (100 - net), p.Debt.Value, "返し残し");
        p.Debt = new MoneyStock(p.Debt.Value + 45);   // 次の荷の代金
        double cash = p.Savings.Value;
        var (r, _) = Board(who: p); Month(r, 10); Orders(r, order * 5 / 6, order / 6, $"借り {debt}", 1e-6);
        if (order < left)
        {   // 同じ層に使えるお金が在れば、残り 20 を全部注文する＝0 は割り当てでなく手元のお金のため
            Assert.Equal(0.0, cash, 9);
            p.EarnedPerMonth = new MoneyPerMonth(net); p.SetSavings(1e6); var (r2, _) = Board(who: p); Month(r2, 10); Orders(r2, left * 5 / 6, left / 6, "使えるお金が在る対照", 1e-6);
        }
    }

    [Fact]
    public void 盤14_半分しか届かない月が12か月続いても注文は膨らまず使い残しは貯金になる()
    {
        var (r, p) = Board(80, 40, 1000);
        for (int m = 1; m <= 12; m++)
        {
            p.EarnedPerMonth = new MoneyPerMonth(80); r.Markets[N].Stock = 1e6; r.Markets[L].Stock = 12.5; r.Markets[S].Stock = 2.5;
            Month(r, 10);
            Orders(r, 25, 5, $"{m} か月目", 1e-6); Is(55, p.PaidPerMonth.Value, "払い（必需 40＋届いた贅沢 12.5＋2.5）", 1e-6);
            p.SetSavings(p.Savings.Value - p.PaidPerMonth.Value + 80 - 10);   // 月の締め（払い・今月の稼ぎ・税）は試験が動かす
            Is(1000 + 15 * m, p.Savings.Value, "貯金は毎月 15 増える", 1e-6);
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-5, 0)]
    [InlineData(0.01, 0.01)]
    public void 盤15_稼ぎが0以下なら買わず_小さい正の稼ぎとつながる(double earned, double left)
    {
        var (r, _) = Board(earned, 0); Month(r, 0); Orders(r, left * 5 / 6, left / 6, $"稼ぎ {earned}");
    }

    [Fact]
    public void 人数が2でも割り当ての和は同じ()
    {
        var (r, _) = Board(size: 2); Month(r, 30); Orders(r, 25, 5, "人数 2");   // 費用が 2 倍・λ は半分
    }

    [Fact]
    public void 今月の稼ぎと税の並びの無い呼びは割り当てに影響しない()
    {
        var (r, _) = Board(); EconomyStep.Run(r, new Coefficients()); Orders(r, 50, 10, "税の並びが無い＝税 0（残り 60）");
    }

    /// <summary>止まった工場の再開の発注（持ち主が払う）も建設と同じに引く。発注の額は、贅沢の無い同じ盤の持ち主の払いから取る。</summary>
    [Fact]
    public void 盤18_止まった工場の再開の発注も引く()
    {
        const int In = Catalog.LumberId, Out = Catalog.FurnitureId;
        Region Make(double lux, double svc, double needBought, double needBase)
        {
            var (r, p) = Board(100, needBought, 1e6, luxCost: lux, svcCost: svc);
            r.Goods.First(g => g.Id == N).BaseNeed = needBase; Good input = G(In, 0), output = G(Out, 0); r.Goods = [.. r.Goods, input, output];
            r.Pops = [p, new Pop { ClassId = PopClass.Worker, ClassName = "労働者", IsUrban = true, Size = 1000, Savings = new MoneyStock(0) }];
            r.Markets[Out].Price = 50; r.Markets[In].Price = 1;
            r.Producers = [new Producer { GoodId = Out, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 0, RentShare = default, Output = 0.001, Scale = 1, Inputs = [new Input(In, 0.01)] }];
            return r;
        }
        var c = new Coefficients { ReignitionDemandFrac = new(2.0) };   // 作りたい量の 2 倍まで発注する＝産出が追いつかない
        var bare = Make(0, 0, 0, 0); Month(bare, 0, c); double bill = bare.Pops[0].PaidPerMonth.Value;
        Assert.True(bill > 0.01 && bill < 45, $"前提が崩れた：再開の発注 {bill}");
        var full = Make(5, 1, 40, 40); Month(full, 10, c);
        Orders(full, (50 - bill) * 5 / 6, (50 - bill) / 6, $"再開の発注 {bill}", 1e-6);
    }

    // ---------------- 盤 19：税の請求
    /// <summary>所得税 10%・稼ぎ 100・支配の届き 0.63・領主の取り分 0.27（AdminServesRuleTests G2b と同じ支配の配り 0.5／0.4／0.1・行政 0）＝国庫 6.3＋領主 2.7＝9。請求はその層だけに立つ。</summary>
    [Fact]
    public void 盤19_税の請求は国庫と領主の取り分の和()
    {
        var w = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()).World;
        w.TaxRate = new Share(0.1); w.ProgressiveTax = 0; w.PollTax = 0; w.LandTax = 0; w.Coef.TitheRate = default; w.Coef.TaxConsentWeight = 0;   // 請求は査定の全額
        foreach (var q in w.AllPops()) { q.EarnedPerMonth = default; q.LandRentPerMonth = default; }
        int ri = w.Regions.Count - 1, k = w.Regions[ri].Pops.FindIndex(q => q.Size > 1e-6 && q.ClassId == PopClass.Worker); Assert.True(ri > 0 && k >= 0);
        foreach (var g in w.Regions) { g.Rule = [0.5, 0.4, 0.1, 0.0]; g.AdminFill = 0.0; }
        Assert.Contains(w.Regions[ri].Pops, q => q.ClassId == PopClass.Noble && q.Size > 1e-6);   // 前提：領主の居る州
        w.Regions[ri].Pops[k].EarnedPerMonth = new MoneyPerMonth(100);
        var by = Fiscal.TaxBook.Of(w, w.Coef).ByRegion;
        Assert.Equal(w.Regions.Count, by.Length);
        double sum = 0; foreach (var x in by) foreach (double v in x) sum += v;
        Is(sum, by[ri][k], "請求はこの層だけ"); Is(9, by[ri][k], "請求の額");
    }

    [Fact]
    public void 盤19と20_多国の世界で税は自分の州の分が渡り_欲しい額の和は割り当てと合い_返し残しは落ちない()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_lux_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("lux_s");
            var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ"), NationConfig.France()], seed: 1789);
            foreach (var n in sim.Nations) n.TelemetryEnabled = false;
            var want = new Dictionary<Region, double>(); int months = 0, taxed = 0; double allot = 0, orders = 0, repaid = 0, left = 0, taken = 0, claimed = 0, needSeen = 0, needPaid = 0, treasury = 0;
            for (int d = 0; d < 5 * Calendar.DaysPerMonth; d++)   // 5 か月（積算を行へ移すのは成績表の口だけ＝ここでは溜まったまま）
            {
                bool monthEnd = (d + 1) % Calendar.DaysPerMonth == 0;
                if (monthEnd)
                    foreach (var n in sim.Nations)
                    {   // 月の締めの直前の盤面から、州ごとの請求の和を取る
                        var by = Fiscal.TaxBook.Of(n.World, n.World.Coef).ByRegion;
                        for (int i = 0; i < by.Length; i++) want[n.World.Regions[i]] = want.GetValueOrDefault(n.World.Regions[i]) + by[i].Sum();
                    }
                sim.StepDay();
                if (monthEnd) foreach (var n in sim.Nations) treasury += (n.World.LastTaxIncomePerMonth + n.World.LastTaxProgressivePerMonth + n.World.LastTaxPollPerMonth + n.World.LastTaxLandPerMonth).Value;   // 国庫が受けた直接税（割り当てが引くのと同じ 5 か月）
                if (monthEnd && ++months == 2) foreach (var n in sim.Nations) foreach (var r in n.World.Regions) if (r.MerchantPop is { } mp) mp.Debt = new MoneyStock(0.5 * Math.Max(0, mp.Savings.Value));   // 次の清算の頭で返す借り
            }
            Assert.True(months == 5, $"前提：月の締め {months}");
            foreach (var (r, t) in want)
            {
                var v = Instruments.LuxRaw(r); if (v is null) continue;
                double Sum(int col) { double s = 0; for (int i = 0; i < v.GetLength(0); i++) s += v[i, col]; return s; }
                Is(t, Sum(2), $"{r.Name} の税", 1e-6 * Math.Max(1, t)); if (t > 0) taxed++;
                Is(Sum(8) - Sum(18), Sum(14), $"{r.Name} の欲しい額の和＝割り当て", 1e-6 * Math.Max(1, Sum(8)));
                Is(Sum(14) - Sum(15), Sum(16), $"{r.Name} の注文＝欲しい額−切れた額", 1e-6 * Math.Max(1, Sum(14)));
                Assert.Equal(0.0, Sum(21)); Assert.Equal(0.0, Sum(22)); Assert.Equal(0.0, Sum(23));
                taken += Sum(25); claimed += Sum(2); needSeen += Sum(4); needPaid += Sum(24);
                allot += Sum(8); orders += Sum(16); repaid += Sum(10); left += Sum(11);
            }
            Assert.True(taxed > 3 && allot > 0 && orders > 0, $"前提が崩れた：税の在る州 {taxed}・割り当て {allot}・注文 {orders}");
            Assert.True(treasury > 0 && taken >= treasury * (1 - 1e-9) && taken <= claimed * (1 + 1e-9), $"実際に取った額は、国庫の直接税以上（領主の取り分と十分の一税が載る）で請求の満額以下：{taken}・国庫 {treasury}・請求 {claimed}"); Assert.InRange(needPaid / needSeen, 0.8, 1.25);   // 計器：必需の見込みと実の払いは同じ桁
            Assert.True(repaid > 0, $"前提が崩れた：返した額 {repaid}・返し残し {left}");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 盤20_計器の返し残しは返す額が0の月も落ちず_商人の返しも数える()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_lux_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("lux_s");
            var w = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789).Nations[0].World; w.WarmupFrozen = false;
            var r = w.Regions.First(x => x.MerchantPop is not null); var m = r.MerchantPop!;
            foreach (var q in r.Pops) q.Debt = default;
            Instruments.CearnBillSettle(r, m, 7); Assert.Null(Instruments.LuxRaw(r));   // 積算の無い州（助走）は数えない
            Instruments.LuxMonth(w, r); m.Debt = new MoneyStock(90);
            Instruments.CearnImportHead(r, 0);   // 返す額が 0 の月
            var v = Instruments.LuxRaw(r)!; Is(0, v[m.ClassId, 10], "返した額"); Is(90, v[m.ClassId, 11], "返し残し");
            m.Debt = new MoneyStock(60); Instruments.CearnBillSettle(r, m, 30); Instruments.CearnImportHead(r, 30);
            Is(30, v[m.ClassId, 10], "返した額"); Is(150, v[m.ClassId, 11], "返し残しの月の和");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 計器の奢侈品の輸出額はLuxury階層の和でアヘンを含み他の階層を含まない_手の算術()
    {
        // 期待値は手で決める：Luxury 階層の（アヘンでない）財 2 つに 3 と 5・アヘンに 100・主食に 1000 を置く ⇒ 108（(1849) 阿片は普通の奢侈品）。
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var lux = Catalog.Goods.Where(g => g.Tier == GoodTier.Luxury && g.Id != Catalog.OpiumId).Select(g => g.Id).ToArray();
        Assert.True(lux.Length >= 2, "前提が崩れた：アヘン以外の Luxury の財が 2 つ無い（主張が空洞）");
        int staple = Catalog.Goods.First(g => g.Tier == GoodTier.Staple).Id;
        var eg = new double[Catalog.Goods.Length];
        eg[lux[0]] = 3; eg[lux[1]] = 5; eg[Catalog.OpiumId] = 100; eg[staple] = 1000;
        w.ExportsByGood = eg;
        var cols = Instruments.Extras329(w);
        Assert.Equal("luxuryExportsPerClearing", Assert.Single(cols).Name);
        Assert.Equal(108.0, double.Parse(cols[0].Value, System.Globalization.CultureInfo.InvariantCulture), 9);
    }
}
