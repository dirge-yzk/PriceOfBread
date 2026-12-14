using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1881) c260tt 商船と鉄道の目標（Transport.Target）＝州の取引の潜在量の和（正の物）×(1＋植民地の船の負担)。脅威の掛け算と混雑の項は係数ごと消した。
/// 盤面は試験の中で置く（仏の 1 国・清算の前・州ごとの潜在量 10, 20, 30, …・1 州だけ負・律速率 0.5・脅威は自分の分母の 3 倍・船の負担 1.5）。
/// 期待値は試験が州を回して自分で足す（Transport の関数を写さない）。
/// ⚠壊し方（measurements/m1881_20261214_mut_tt.txt）＝脅威の掛け算を戻す（A・E 赤）・混雑の項を戻す（D・E 赤）・人口×係数の目標に戻す（B・E 赤）・(1＋負担) を落とす（B・E 赤）・max(0,·) を落とす（B・E 赤）。
/// </summary>
public class TransportTargetTests
{
    private static World Board()
    {
        var w = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }.Nations[0].World;
        int k = 0;
        foreach (var r in w.Regions) { r.LastTradePotential = 10.0 * ++k; r.LastTradeThrottle = 0.5; }
        w.Regions[1].LastTradePotential = -5.0;   // 負の潜在量の州は 0 で数える
        w.SecurityThreatOwnMass = 100.0; w.SecurityThreat = 300.0;
        w.ColonialShipBurden = 1.5;
        Assert.True(w.Regions.Count >= 3, "前提：州が 3 つ以上");
        Assert.True(w.TotalPopulation > 0, "前提：人口が 0");
        return w;
    }

    /// <summary>試験が自分で足す目標：正の潜在量の和×(1＋負担)。</summary>
    private static double Expect(World w)
    {
        double s = 0;
        foreach (var r in w.Regions) if (r.LastTradePotential > 0) s += r.LastTradePotential;
        return s * (1.0 + w.ColonialShipBurden);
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
    public void B_潜在量を2倍で目標も2倍_船の負担を掛ける()
    {
        var w = Board(); var c = w.Coef;
        double e1 = Expect(w), t1 = Transport.Target(w, c);
        Assert.True(System.Math.Abs(t1 - e1) <= 1e-12 * e1, $"目標 {t1}・試験の足した値 {e1}");
        foreach (var r in w.Regions) r.LastTradePotential *= 2.0;
        double t2 = Transport.Target(w, c);
        Assert.True(System.Math.Abs(t2 - 2.0 * t1) <= 1e-12 * t1, $"潜在量 2 倍：{t2}・2×{t1}");
        w.ColonialShipBurden = 0.0;
        double b0 = Transport.Target(w, c);
        w.ColonialShipBurden = 1.5;
        double b15 = Transport.Target(w, c);
        Assert.True(System.Math.Abs(b15 - 2.5 * b0) <= 1e-12 * b15, $"負担 1.5：{b15}・2.5×{b0}");
        double sumPos = 0; foreach (var r in w.Regions) sumPos += r.LastTradePotential > 0 ? r.LastTradePotential : 0.0;
        Assert.True(System.Math.Abs(b0 - sumPos) <= 1e-12 * sumPos, $"負担 0：{b0}・正の潜在量の和 {sumPos}（負の州は 0）");
    }

    [Fact]
    public void C_清算の陸の容量の基は目標の替えで変わらない()
    {
        var w = Board(); var c = w.Coef;
        double want = w.TotalPopulation * c.TransportTargetPerPop;
        double p0 = Transport.PreRailCapacity(w, c);
        foreach (var r in w.Regions) { r.LastTradePotential *= 7.0; r.LastTradeThrottle = 0.1; }
        w.SecurityThreat = 0.0; w.ColonialShipBurden = 4.0;
        double p1 = Transport.PreRailCapacity(w, c);
        Assert.Equal(Bits(want), Bits(p0));
        Assert.Equal(Bits(p0), Bits(p1));
        Assert.NotEqual(Bits(p0), Bits(Transport.Target(w, c)));   // 対照：目標と陸の容量は別の量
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
        double rr = c.TransportBuildRate, d = c.TransportDecay;
        double want = rr * Expect(w) / (1.0 - (1.0 - rr) * (1.0 - d));
        double got = Transport.ShipFixedPoint(w, c);
        Assert.True(System.Math.Abs(got - want) <= 1e-12 * want, $"不動点 {got}・試験の式 {want}");
    }
    /// <summary>(1881) 反証役の中：鉄道の目標は (1＋植民地の船の負担) を掛けない（清算の陸の容量は負担で割られない）。純関数の側（RailTarget）＝正の潜在量の和・負担で変わらない。</summary>
    [Fact]
    public void F_鉄道の目標は船の負担を掛けない()
    {
        var w = Board();
        double sumPos = 0; foreach (var r in w.Regions) if (r.LastTradePotential > 0) sumPos += r.LastTradePotential;
        w.ColonialShipBurden = 0.0;
        double r0 = Transport.RailTarget(w);
        w.ColonialShipBurden = 15.0;
        double r15 = Transport.RailTarget(w);
        Assert.Equal(Bits(r0), Bits(r15));
        Assert.True(System.Math.Abs(r0 - sumPos) <= 1e-12 * sumPos, $"鉄道の目標 {r0}・正の潜在量の和 {sumPos}");
        Assert.True(Transport.Target(w, w.Coef) > 2.0 * r15, "対照：船の目標は負担 15 で鉄道の目標より大きい");
    }

    /// <summary>(1881) 反証役の中：月の歩（Transport.Step）の線路の買いは、植民地の船の負担を 0 と 15 にしてもビットで同じ（線路の財と機関車と貯蓄で縛らない盤面）。
    /// 盤面：単独の仏（1 四半期回した後）・機関車は自国と世界で発見済み・線路 0・全ての州に線路の財と機関車の在庫 1e12（値段 1）・投資家の貯蓄 1e15・船の容量 1e18（船は買わない）・燃料 0。</summary>
    [Fact]
    public void G_線路の買いは船の負担で変わらない()
    {
        static double Laid(double burden)
        {
            var sim = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
            sim.StepQuarter();
            var w = sim.Nations[0].World; var c = w.Coef;
            foreach (var r in w.Regions) r.LastTradePotential = w.Coef.TransportTargetPerPop * w.TotalPopulation / System.Math.Max(1, w.Regions.Count);   // (1881) c260tt 盤面の前提：目標は州の潜在量の和＝最初の四半期の清算は潜在量を書かない（0）＝RailInfraTransportTests と同じ均等の潜在量を置く
            c.ShipFuelRate = 0; w.ShipCapacity = 1e18;
            w.Discovered[Discovery.LocomotiveRow] = true;
            Assert.NotNull(w.WorldDiscovered);
            w.WorldDiscovered![Discovery.LocomotiveRow] = true;
            Assert.True(Transport.RailBuyGate(w), "前提：鉄道の買いの門が閉じている");
            foreach (var r in w.Regions)
            {
                r.RailTrack = 0;
                foreach (int gi in new[] { c.RailGoodId, c.LocoGoodId }) if (gi < r.Markets.Length) { r.Markets[gi].Stock = 1e12; r.Markets[gi].Price = 1.0; }
                if (r.InvestorPopIndex >= 0 && r.InvestorPopIndex < r.Pops.Count) r.Pops[r.InvestorPopIndex].SetSavings(1e15);
            }
            Assert.True(Transport.RailTarget(w) > 0, "前提：鉄道の目標が 0");
            w.ColonialShipBurden = burden;
            Transport.Step(w, c);
            double s = 0; foreach (var r in w.Regions) s += r.RailTrack;
            return s;
        }
        double l0 = Laid(0.0), l15 = Laid(15.0);
        Assert.True(l0 > 0, "対照：線路を敷いていない");
        Assert.Equal(Bits(l0), Bits(l15));
    }
    /// <summary>(1881) 反証役の中：清算の φ の need（BilateralMarket の railTgtN）は植民地の船の負担を掛けない。
    /// 盤面：単独の仏（2 四半期回した後＝潜在量は清算が書いた物）・船の容量 1e18（州の海運は陸の容量で決まる＝負担で変わらない）・全ての州の線路＝鉄道の目標×1e-3（φ＜1）。
    /// 負担 0 と 15 で、清算 1 回の後の州の潜在量・律速率・全ての市場の輸入がビットで同じ（負担は清算の海運と運賃の分け前だけを割る＝単独の国では効かない）。</summary>
    [Fact]
    public void H_清算の鉄道のneedは船の負担で変わらない()
    {
        static double[] Run(double burden)
        {
            var sim = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
            sim.StepQuarter(); sim.StepQuarter();
            var w = sim.Nations[0].World; var c = w.Coef;
            double rt = Transport.RailTarget(w);
            Assert.True(rt > 0, "前提：鉄道の目標が 0");
            w.ShipCapacity = 1e18;
            foreach (var r in w.Regions) r.RailTrack = 1e-3 * rt;
            w.ColonialShipBurden = burden;
            sim.Market.Step(sim.Nations, c, firstClearingOfQuarter: true);
            var xs = new System.Collections.Generic.List<double>();
            foreach (var r in w.Regions) { xs.Add(r.LastTradePotential); xs.Add(r.LastTradeThrottle); foreach (var m in r.Markets) xs.Add(m.LastImport); }
            return xs.ToArray();
        }
        double[] a = Run(0.0), b = Run(15.0);
        Assert.Equal(a.Length, b.Length);
        int pos = 0;
        for (int i = 0; i < a.Length; i++) { Assert.True(Bits(a[i]) == Bits(b[i]), $"{i}：負担 0 {a[i]:R}・負担 15 {b[i]:R}"); if (a[i] > 0) pos++; }
        Assert.True(pos >= 10, $"対照：正の値 {pos}（清算が成約していない）");
    }
}
