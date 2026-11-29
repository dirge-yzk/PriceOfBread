using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1466) 線 c158ro 旗 <see cref="Coefficients.RailOpsFromTrack"/>（鉄道の石炭と運行要員の需要を、工業化の資本の保守から外し、州の線路の摩耗 RailTrack×TransportDecay から読む）の機構の試験。
/// 事前登録 measurements/m1466_20261130_prereg_ro.txt。盤面は試験の中で置く（仏 seed 21・8 か月の後・工業化度 5・投資家の貯蓄 1e7＝予算は縛らない）。
/// 鉄道の部分 X＝同じ盤面で RailCoalRate・MaintAdvLaborRate・MaintLaborRate を 0 にした対照との LastDemand の差（3 つの率は EconomyStep の保守と運行の枝だけが読む）。
/// 期待は試験が置いた線路の量と、生きている係数（TransportDecay・3 つの率）から作る。旗 0 では T1・T2・T3 が赤（旧の規則は線路を読まず、運行要員に発見の門が無い）。
/// </summary>
public class RailOpsFromTrackTests
{
    const double Track = 1000.0;
    static readonly int[] Goods = [Catalog.CoalId, Catalog.AdvLaborId, Catalog.LaborId];

    static Simulation Board(double track, bool locoKnown)
    {
        var s = new Simulation(new Scenario { Seed = 21, Kind = ScenarioKind.France }, new NullAgent());
        s.Run(8);
        var r = s.World.Region;
        r.CapitalEnabled = true;
        r.Industrialization = 5.0;                               // 工業化の資本（旧の規則では保守と運行の量）
        r.Pops[r.InvestorPopIndex].SetSavings(10_000_000);       // 投資予算を潤沢に（予算の縮みを避ける）
        r.RailTrack = track;
        s.World.Discovered[Discovery.LocomotiveRow] = locoKnown;
        r.Discovered = s.World.Discovered;                       // 月の頭（Simulation の州の設定）と同じ＝国の配列への参照
        return s;
    }

    static Coefficients Coef(double flag, bool zeroRates)
    {
        var c = new Coefficients { RailOpsFromTrack = flag };
        if (zeroRates) { c.RailCoalRate = 0; c.MaintAdvLaborRate = 0; c.MaintLaborRate = 0; }
        return c;
    }

    static Simulation Step(double flag, double track, bool locoKnown, bool zeroRates)
    {
        var s = Board(track, locoKnown);
        EconomyStep.Run(s.World.Region, Coef(flag, zeroRates), 1.0, s.World.Bank, s.World);
        return s;
    }

    /// <summary>鉄道の部分 X（石炭・高度労働力・労働力の順）。</summary>
    static double[] RailPart(double flag, double track, bool locoKnown)
    {
        var a = Step(flag, track, locoKnown, false).World.Region;
        var ctl = Step(flag, track, locoKnown, true).World.Region;
        var x = new double[Goods.Length];
        for (int k = 0; k < Goods.Length; k++) x[k] = a.Markets[Goods[k]].LastDemand - ctl.Markets[Goods[k]].LastDemand;
        return x;
    }

    static double D(World w) => w.BaseMoney.Value - w.CumulativeTradeFlow.Value - w.CumulativeGoldMinted.Value - w.CumulativeFiatIssued.Value;

    [Theory]
    [InlineData(1.0)]
    public void T1_工業化の量が同じで線路が2倍なら鉄道の石炭と運行要員が2倍(double flag)
    {
        var c = new Coefficients();
        double[] rate = [c.RailCoalRate, c.MaintAdvLaborRate, c.MaintLaborRate];
        var x1 = RailPart(flag, Track, true);
        var x2 = RailPart(flag, 2 * Track, true);
        for (int k = 0; k < Goods.Length; k++)
        {
            double want = Track * c.TransportDecay * rate[k];   // 線路の摩耗 1 単位あたりの率（予算は縛らない盤面）
            Assert.True(want > 1.0, $"前提：期待 {want:R}");
            Assert.True(System.Math.Abs(x1[k] - want) <= 1e-6 * want, $"財 {Goods[k]}：線路 {Track} の鉄道の部分 {x1[k]:R}（期待 {want:R}）");
            Assert.True(System.Math.Abs(x2[k] - 2 * want) <= 1e-6 * want, $"財 {Goods[k]}：線路 {2 * Track} の鉄道の部分 {x2[k]:R}（期待 {2 * want:R}）");
        }
    }

    [Theory]
    [InlineData(1.0)]
    public void T2_線路0の州では工業化度が正でも鉄道の石炭と運行要員が0(double flag)
    {
        var s = Board(0.0, true);
        Assert.True(s.World.Region.TotalIndustrialization > 0, "前提：工業化度が 0");
        var x = RailPart(flag, 0.0, true);
        for (int k = 0; k < Goods.Length; k++) Assert.True(x[k] == 0.0, $"財 {Goods[k]}：線路 0 の鉄道の部分 {x[k]:R}");
    }

    [Theory]
    [InlineData(1.0)]
    public void T3_機関車が未発見なら線路があっても鉄道の石炭と運行要員が0(double flag)
    {
        var s = Board(Track, false);
        Assert.False(Discovery.RailTransport(s.World.Region.Discovered), "前提：機関車が未発見");
        var x = RailPart(flag, Track, false);
        for (int k = 0; k < Goods.Length; k++) Assert.True(x[k] == 0.0, $"財 {Goods[k]}：未発見の鉄道の部分 {x[k]:R}");
    }

    [Fact]
    public void T4_運行の払いは売上へ移り貨幣は保存される()
    {
        var s = Board(Track, true);
        double d0 = D(s.World);
        EconomyStep.Run(s.World.Region, Coef(1.0, false), 1.0, s.World.Bank, s.World);
        var ctl = Step(1.0, Track, true, true);
        var x = RailPart(1.0, Track, true);
        Assert.True(x[0] > 1.0 && x[1] > 1.0, $"前提：運行の需要が立っていない（石炭 {x[0]:R}・技師 {x[1]:R}）");
        double scale = System.Math.Abs(d0) + 1.0;
        Assert.True(System.Math.Abs(D(s.World) - d0) <= 1e-9 * scale, $"EconomyStep の前後で貨幣が動いた（{d0:R}→{D(s.World):R}）");
        var inv = s.World.Region.Pops[s.World.Region.InvestorPopIndex].Savings.Value;
        var invCtl = ctl.World.Region.Pops[ctl.World.Region.InvestorPopIndex].Savings.Value;
        Assert.True(inv < invCtl - 1.0, $"投資家が運行を払っていない（{inv:R} vs 対照 {invCtl:R}）");
        Assert.True(System.Math.Abs(s.World.BaseMoney.Value - ctl.World.BaseMoney.Value) <= 1e-9 * scale,
            $"運行の払いと売上の和が合わない（基礎貨幣 {s.World.BaseMoney.Value:R} vs 対照 {ctl.World.BaseMoney.Value:R}）");
    }
}
