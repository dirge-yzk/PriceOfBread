using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>州や国ごと移ったお金（貯蓄・与信・分けた国庫）は取引でない＝為替の偏りが読む〈今期の貿易収支〉（累計の台帳−前の締めの累計）を動かさない。取引と賠償の払いは今どおり読む。</summary>
[Collection("Instruments")]
public class RegionMoveNotTradeTests
{
    private static readonly FieldInfo Prev = typeof(World).GetField("_prevTradeFlow", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static double Balance(World w) => (w.CumulativeTradeFlow - (MoneyStock)Prev.GetValue(w)!).Value;
    private static MultiNationSim Board() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
    private static void Same(double want, double got, double scale, string what) => Assert.True(Math.Abs(want - got) <= 1e-9 * Math.Max(1.0, scale), $"{what}：前 {want:R}・後 {got:R}");

    [Fact]
    public void 割譲は出した国と受けた国の貿易収支を動かさない()
    {
        var sim = Board(); sim.Run(3);
        var (a, b) = (sim.Nations[0].World, sim.Nations[1].World);
        a.ExchangeRate = 1.0; b.ExchangeRate = 0.5;
        var r = a.Regions.First(x => x.Id != 0);
        double moved = r.SumSavings().Value, a0 = Balance(a), b0 = Balance(b), la = a.CumulativeTradeFlow.Value;
        Assert.True(moved > 0.2 * a.NominalGdpPerMonth.Value, "前提：動く貯蓄が月の GDP に比べて大きい");
        Territory.TransferRegion(a, b, r, Territory.Rehoming.Ceded);
        Assert.True(a.CumulativeTradeFlow.Value < la, "前提：累計の台帳には今どおり載る（保存則の基準）");
        Same(a0, Balance(a), moved, "出した国の貿易収支"); Same(b0, Balance(b), 2 * moved, "受けた国の貿易収支");
        // 対照：国庫から国庫への払い（賠償）は今どおり貿易収支に入る
        World.Transfer((a, null), (b, null, null), 10.0, TreasuryCat.WarCost);
        Same(a0 - 10, Balance(a), moved, "払った国の貿易収支");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]   // 反乱国の国庫が赤字
    public void 建国と再併合は親の貿易収支を動かさない(bool deficit)
    {
        var sim = Board(); sim.Run(3);
        var pw = sim.Nations[0].World;
        double scale = pw.TotalMoney.Value + Math.Abs(pw.Treasury.Value), p0 = Balance(pw), l0 = pw.CumulativeTradeFlow.Value;
        pw.SetTreasuryRaw(0.05 * scale);   // 分ける国庫を正に置く
        pw.PendingRebelRegions = [pw.Regions[1]]; pw.PendingRebelPolity = Polity.Republic;
        sim.SpawnSecededNations();
        Assert.True(sim.Nations.Count == 3 && Math.Abs(pw.CumulativeTradeFlow.Value - l0) > 1, "前提が崩れた：反乱国家が建っていない・国庫と貯蓄が動いていない");
        Same(p0, Balance(pw), scale, "建国の後の親の貿易収支");

        var rw = sim.Nations[2].World;
        rw.ExchangeRate = 0.8 * pw.FxRate; rw.Bank!.Loans += new MoneyStock(0.01 * scale);
        if (deficit) rw.SetTreasuryRaw(-0.02 * scale);
        sim.DissolveNation(pw.SelfPower!, rw.SelfPower!, 0, 2, rebelWon: false, Polity.Republic, null);
        Same(p0, Balance(pw), scale, "再併合の後の親の貿易収支");
    }
}
