using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>為替の違う国へ州が移る時、市場の値段と留保賃金も貯蓄と同じ率で先の通貨へ換算する＝移る前後で〈値段×為替〉（金建ての値段）と〈貯蓄÷値段〉（買える量）が同じ。</summary>
[Collection("Instruments")]
public class RegionPriceRebaseTests
{
    private static (World From, World To, Region R) Board(double fxFrom, double fxTo)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.Run(2);
        var (a, b) = (sim.Nations[0].World, sim.Nations[1].World);
        a.ExchangeRate = fxFrom; b.ExchangeRate = fxTo;
        return (a, b, a.Regions.First(r => r.Id != 0));
    }

    private static void Rel(double want, double got, string what)
        => Assert.True(Math.Abs(want - got) <= 1e-12 * Math.Max(1e-300, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");

    [Theory]
    [InlineData(1.0, 0.5)]
    [InlineData(0.8, 1.3)]
    public void 移る前後で金建ての値段と買える量が同じ(double fxFrom, double fxTo)
    {
        var (from, to, r) = Board(fxFrom, fxTo);
        var gold = r.Markets.Select(m => m.Price * fxFrom).ToArray();
        var wage = r.Markets.Select(m => m.ReservationWage * fxFrom).ToArray();
        var ref0 = r.Markets.First(m => m.Price > 0);
        var buys = r.Pops.Select(p => p.Savings.Value / ref0.Price).ToArray();
        var pay = r.Producers.Select(p => p.ConstructionPayPerDay).ToArray();
        double world0 = from.CumulativeTradeFlow.Value * fxFrom + to.CumulativeTradeFlow.Value * fxTo;
        Assert.True(gold.Count(x => x > 0) > 5 && wage.Any(x => x > 0), "前提：値段と留保賃金が立つ");

        Territory.TransferRegion(from, to, r, Territory.Rehoming.Ceded);

        for (int g = 0; g < gold.Length; g++) { Rel(gold[g], r.Markets[g].Price * fxTo, $"財 {g} の値段×為替"); Rel(wage[g], r.Markets[g].ReservationWage * fxTo, $"財 {g} の留保賃金×為替"); }
        for (int i = 0; i < buys.Length; i++) Rel(buys[i], r.Pops[i].Savings.Value / ref0.Price, $"POP {i} の貯蓄÷値段");
        Assert.Equal(pay, r.Producers.Select(p => p.ConstructionPayPerDay).ToArray());   // 参照価格の単位＝換算しない
        double world1 = from.CumulativeTradeFlow.Value * fxFrom + to.CumulativeTradeFlow.Value * fxTo;
        Assert.True(Math.Abs(world1 - world0) <= 1e-6 * Math.Max(1.0, Math.Abs(world0)), $"金建ての台帳の和 {world0:R}→{world1:R}（値段の換算はお金を作らない）");
    }

    private static double[] Flows(Pop p) => [p.LastEarnedPerMonth.Value, p.EarnedPerMonth.Value, p.PaidPerMonth.Value, p.LandRentPerMonth.Value, p.LandTaxBasisAdjPerMonth.Value, p.IndustrialRentPerMonth.Value, p.SubsistenceValuePerMonth.Value];

    [Theory]
    [InlineData(1.0, 0.5)]
    [InlineData(0.8, 1.3)]
    public void 移る前後で月の流れと作り手の帳と国の支出の金建ての額が同じ(double fxFrom, double fxTo)
    {
        var (from, to, r) = Board(fxFrom, fxTo);
        var flows = r.Pops.Select(Flows).ToArray();
        var books = r.Producers.Select(p => (p.LastRevenue, p.LastCost)).ToArray();
        for (int i = 0; i < r.StateSpent.Length; i++) r.StateSpent[i] = i + 1;   // 精算済みの先月の支出（次の月初の請求の見込みと歳入の基数が読む）
        Assert.True(flows.Count(x => x[1] > 0) > 3 && flows.Any(x => x[3] > 0) && books.Any(x => x.LastRevenue > 0 && x.LastCost > 0), "前提：稼ぎ・地代・作り手の帳が立つ");
        double base0 = from.BaseMoney.Value * fxFrom + to.BaseMoney.Value * fxTo;

        Territory.TransferRegion(from, to, r, Territory.Rehoming.Ceded);

        for (int i = 0; i < flows.Length; i++) { var now = Flows(r.Pops[i]); for (int k = 0; k < now.Length; k++) Rel(flows[i][k] * fxFrom, now[k] * fxTo, $"POP {i} の月の流れ {k}"); }
        for (int i = 0; i < books.Length; i++) { Rel(books[i].LastRevenue * fxFrom, r.Producers[i].LastRevenue * fxTo, $"作り手 {i} の売上"); Rel(books[i].LastCost * fxFrom, r.Producers[i].LastCost * fxTo, $"作り手 {i} の費用"); }
        for (int i = 0; i < r.StateSpent.Length; i++) Rel((i + 1) * fxFrom, r.StateSpent[i] * fxTo, $"国の支出 {i}");
        double base1 = from.BaseMoney.Value * fxFrom + to.BaseMoney.Value * fxTo;
        Assert.True(Math.Abs(base1 - base0) <= 1e-9 * Math.Max(1.0, Math.Abs(base0)), $"金建ての基礎貨幣の和 {base0:R}→{base1:R}（流れの換算はお金を作らない）");
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(2.0)]
    public void 移った次の月の所得税と土地税の請求は通貨の刻みに依らない(double fxTo)
    {
        var (from, to, r) = Board(1.0, fxTo);
        foreach (var p in r.Pops) p.LastEarnedPerMonth = p.EarnedPerMonth;   // 次の月の徴税が読む先月の稼ぎ
        double Claim(Pop p) => Fiscal.AssessPop(to, to.Coef, p, null, 0.1, 0.1, 0.0, 0.1).Total;
        var before = r.Pops.Select(Claim).ToArray();
        Assert.True(before.Count(x => x > 0) > 3, "前提：税の請求が立つ");
        Territory.TransferRegion(from, to, r, Territory.Rehoming.Ceded);
        for (int i = 0; i < before.Length; i++) Rel(before[i], Claim(r.Pops[i]) * fxTo, $"POP {i} の税の請求（金建て）");
    }

    /// <summary>1 州・必需と贅沢と家事奉仕だけの手の盤：先月の手取り 100−税 10−必需 40＝残り 50 を贅沢と家事奉仕に割り当てる。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(0.5)]
    [InlineData(2.0)]
    public void 移った次の月の贅沢の割り当ては金建てで同じ(double fxTo)
    {
        const int N = Catalog.ClothingId, L = Catalog.WatchId, S = Catalog.DomesticServiceId;
        static Good G(int id, double need) => new() { Id = id, Name = Catalog.Goods[id].Name, Tier = Catalog.Goods[id].Tier, BaseNeed = need, RefPrice = 1.0, Elasticity = 0.9, WearRatePerMonth = 0, NonTradeable = Catalog.Goods[id].NonTradeable };
        var (from, to, _) = Board(1.0, fxTo);
        var mk = new Market[Catalog.Goods.Length];
        for (int i = 0; i < mk.Length; i++) mk[i] = new Market { Price = 1.0, Stock = 1e9, TargetStock = 1 };
        var p = new Pop { ClassId = PopClass.Noble, ClassName = "貴族", Size = 1, Savings = new MoneyStock(1e6), EarnedPerMonth = new MoneyPerMonth(100) };
        var bought = new double[p.ClassId + 1]; bought[p.ClassId] = 40; mk[N].PopBought = bought;
        var r = new Region { Id = 99, Name = "盤", Discovered = Enumerable.Repeat(true, 4096).ToArray(), Goods = [G(N, 40.0), G(L, 5.0), G(S, 1.0)], Pops = [p], Producers = [], Markets = mk };
        from.Regions.Add(r);

        Territory.TransferRegion(from, to, r, Territory.Rehoming.Ceded);
        r.Discovered = Enumerable.Repeat(true, 4096).ToArray();
        EconomyStep.Run(r, new Coefficients(), taxClaims: [10 / fxTo]);

        double lux = (mk[L].LastDemand * mk[L].Price + mk[S].LastDemand * mk[S].Price) * fxTo;
        Assert.True(Math.Abs(lux - 50) <= 1e-6, $"贅沢と家事奉仕の注文（金建て）：手の数 50・実際 {lux:R}");
    }

    [Fact]
    public void 為替が同じなら値段は1ビットも動かない()
    {
        var (from, to, r) = Board(0.7, 0.7);
        var price = r.Markets.Select(m => m.Price).ToArray(); var wage = r.Markets.Select(m => m.ReservationWage).ToArray();
        var flows = r.Pops.SelectMany(Flows).ToArray();
        Territory.TransferRegion(from, to, r, Territory.Rehoming.Ceded);
        Assert.Equal(flows, r.Pops.SelectMany(Flows).ToArray());
        Assert.Equal(price, r.Markets.Select(m => m.Price).ToArray());
        Assert.Equal(wage, r.Markets.Select(m => m.ReservationWage).ToArray());
    }
}
