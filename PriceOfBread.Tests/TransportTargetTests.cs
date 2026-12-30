using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1881) c260tt 商船と鉄道の目標（Transport.Target）＝州の取引の潜在量の和（正の物）。脅威の掛け算と混雑の項は係数ごと消した。
/// 盤面は試験の中で置く（仏の 1 国・清算の前・州ごとの潜在量 10, 20, 30, …・1 州だけ負・律速率 0.5・脅威は自分の分母の 3 倍）。
/// 期待値は試験が州を回して自分で足す（Transport の関数を写さない）。
/// ⚠壊し方（measurements/m1881_20261214_mut_tt.txt）＝脅威の掛け算を戻す（A・E 赤）・混雑の項を戻す（D・E 赤）・人口×係数の目標に戻す（B・E 赤）・max(0,·) を落とす（B・E 赤）。
/// </summary>
public class TransportTargetTests
{
    private static World Board()
    {
        var w = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }.Nations[0].World;
        int k = 0; SeaBoard.Weight(w.Coef);   // 目標＝荷の時間の和＝潜在量の和になる盤（時間の式は SeaHaulTests）
        foreach (var r in w.Regions) { r.PortCapacity = 0; r.LastTradePotential = 10.0 * ++k; r.LastLandPotential = 7.0 * k + 3.0; r.LastTradeThrottle = 0.5; }   // 海と陸は違う値＝取り違えれば赤
        w.Regions[1].LastTradePotential = -5.0; w.Regions[1].LastLandPotential = -2.0;   // 負の潜在量の州は 0 で数える
        w.SecurityThreatOwnMass = 100.0; w.SecurityThreat = 300.0;
        Assert.True(w.Regions.Count >= 3, "前提：州が 3 つ以上");
        Assert.True(w.TotalPopulation > 0, "前提：人口が 0");
        return w;
    }

    /// <summary>試験が自分で足す目標：正の潜在量の和。</summary>
    private static double Expect(World w)
    {
        double s = 0;
        foreach (var r in w.Regions) if (r.LastTradePotential > 0) s += r.LastTradePotential;
        return s;
    }

    private static long Bits(double x) => System.BitConverter.DoubleToInt64Bits(x);

    [Fact]
    public void A_脅威を0と大きい値にしても目標はビットで同じ()
    {
        var w = Board(); var c = w.Coef;
        w.SecurityThreat = 0.0;
        double t0 = Transport.Target(w, c);
        w.SecurityThreat = 3.0 * w.SecurityThreatOwnMass;
        double t1 = Transport.Target(w, c);
        Assert.Equal(Bits(t0), Bits(t1));
        Assert.True(t0 > 0, "前提：目標が 0");
        // 前提：消した旧の式（試験の中で組む：人口×0.08×(1＋16.6×脅威比)）なら脅威で違う＝この盤面は脅威の掛け算を見分ける
        static double Old(World x, double threat) => x.TotalPopulation * 0.08 * (1.0 + 16.6 * threat / x.SecurityThreatOwnMass);
        Assert.NotEqual(Old(w, 0.0), Old(w, 3.0 * w.SecurityThreatOwnMass));
    }

    [Fact]
    public void B_潜在量を2倍で目標も2倍_負の州は0()
    {
        var w = Board(); var c = w.Coef;
        double e1 = Expect(w), t1 = Transport.Target(w, c);
        Assert.True(System.Math.Abs(t1 - e1) <= 1e-12 * e1, $"目標 {t1}・試験の足した値 {e1}");
        foreach (var r in w.Regions) r.LastTradePotential *= 2.0;
        double t2 = Transport.Target(w, c);
        Assert.True(System.Math.Abs(t2 - 2.0 * t1) <= 1e-12 * t1, $"潜在量 2 倍：{t2}・2×{t1}");
        double sumPos = 0; foreach (var r in w.Regions) sumPos += r.LastTradePotential > 0 ? r.LastTradePotential : 0.0;
        Assert.True(System.Math.Abs(t2 - sumPos) <= 1e-12 * sumPos, $"目標 {t2}・正の潜在量の和 {sumPos}（負の州は 0）");
    }

    [Fact]
    public void D_律速率を1と0にしても目標はビットで同じ()
    {
        var w = Board(); var c = w.Coef;
        foreach (var r in w.Regions) r.LastTradeThrottle = 1.0;
        double t1 = Transport.Target(w, c);
        foreach (var r in w.Regions) r.LastTradeThrottle = 0.0;
        double t0 = Transport.Target(w, c);
        Assert.Equal(Bits(t1), Bits(t0));
    }

    [Fact]
    public void E_海運の不動点は試験の足した目標から()
    {
        var w = Board(); var c = w.Coef;
        bool inv = false; foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0) { inv = true; break; }
        Assert.True(inv, "前提：投資家の居る州");
        double want = Expect(w);   // (1885) c261sr 不動点＝目標（船の買いが沈んだ分を埋めて目標との差を r で縮める）
        double got = Transport.ShipFixedPoint(w, c);
        Assert.True(System.Math.Abs(got - want) <= 1e-12 * want, $"不動点 {got}・試験の式 {want}");
    }
    /// <summary>(1881) 鉄道の目標（RailTarget）＝正の陸の潜在量の和。</summary>
    [Fact]
    public void F_鉄道の目標は陸の潜在量の和()
    {
        var w = Board();
        double sumPos = 0; foreach (var r in w.Regions) if (r.LastLandPotential > 0) sumPos += r.LastLandPotential;
        double r0 = Transport.RailTarget(w);
        Assert.True(sumPos > 0 && System.Math.Abs(r0 - sumPos) <= 1e-12 * sumPos, $"鉄道の目標 {r0}・正の潜在量の和 {sumPos}");
    }
}
