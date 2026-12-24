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

    [Fact]
    public void 為替が同じなら値段は1ビットも動かない()
    {
        var (from, to, r) = Board(0.7, 0.7);
        var price = r.Markets.Select(m => m.Price).ToArray(); var wage = r.Markets.Select(m => m.ReservationWage).ToArray();
        Territory.TransferRegion(from, to, r, Territory.Rehoming.Ceded);
        Assert.Equal(price, r.Markets.Select(m => m.Price).ToArray());
        Assert.Equal(wage, r.Markets.Select(m => m.ReservationWage).ToArray());
    }
}
