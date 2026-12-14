using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1457) 線 c157lg 旗 RailBuyGateWorld（Transport の線路と機関車を買う門を、自国の発見から世界の発見の和へ）の機構の試験。事前登録 measurements/m1457_20261129_prereg_lg.txt。
/// 盤面は試験の中で置く（英と仏の 2 国・seed 1789・外交は凍結・1 四半期回した後）。英＝機関車を発見済みの売り手・仏＝買い手（未発見か発見済み）。
/// 鎖：仏の Transport.Step が機関車を買いに行く（在庫 0 の州＝需要だけが立つ）→ 清算 Market.Step で英から輸入 → AccumulateDiscovery の接触 → 次の Transport.Step で輸入した在庫を買って線路。
/// 清算の行の眠り（ClearingIdleSearchQuarters＝4 の順番）は盤面で 0 に置く（1 回の清算で行を必ず読む）。売り手の州には在庫と産出の流れ（LastProduced）を置く（清算の売りの上界は流れで決まる）。
/// T1：未発見の仏が機関車を輸入し、機関車の行の接触（DiscoveryImportQ）が機関車の越境の額以上に立ち、線路が敷かれる（(1485) c161tb で旗を焼き込み、旗 0 の行〔需要も輸入も接触も線路も 0〕を消した）。
/// T2：世界に発見済みの国が無い盤面（単独の国・世界の和に機関車の行なし）では、在庫と貯蓄があっても買わない（対照＝同じ盤面で世界の和に機関車の行を立てると買う）。
/// T3：買い手が発見済みなら、機関車を輸入しても接触は貯まらない（BilateralMarket.AccumulateDiscovery の述語）。
/// 突然変異（使い捨て・measurements/m1457_20261129_mut/）：M1 railGate を自国の発見へ戻す→T1 赤／M2 railGate を常に 1→T2 赤／M3 接触の述語の !Known(kb) を外す→T3 赤／M4 買った機関車を線路に足さない→T1(旗1) 赤（(1473) の後の盤面＝2 回目の Step の前に線路の財を各州に 1e4 置き線路を 0 へ戻す・線路は線路の財と機関車を対で買った分だけ立つ＝(1457) の〈線路の財の在庫を 0 に置く〉盤面は旧の規則）。
/// </summary>
public class RailBuyGateWorldTests
{
    private const int Seed = 1789;
    private static readonly int LocoRow = Discovery.LocomotiveRow;

    private static double RailSum(World w) { double s = 0; foreach (var r in w.Regions) s += r.RailTrack; return s; }

    private static double Sum(World w, System.Func<Market, double> f) { double s = 0; foreach (var r in w.Regions) s += f(r.Markets[w.Coef.LocoGoodId]); return s; }

    /// <summary>戻り値：仏の機関車の需要（1 回目の Transport.Step の後）・機関車の越境の額（DiscoveryGoodFlowQ）・仏の機関車の行の接触（DiscoveryImportQ）・仏の機関車の輸入の量・仏の線路の和（2 回目の Transport.Step の後）。</summary>
    private static (double Demand, double Flow, double Contact, double Import, double Rail) Chain(bool buyerKnows)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: Seed, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();   // 産出と値段が載った盤面（世界の和もここで配られる）
        foreach (var n in sim.Nations) n.World.Coef.ClearingIdleSearchQuarters = 0;
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World; var c = fr.Coef;
        sim.StepQuarter();   // (1881) c260tt 盤面の前提：目標は州の潜在量の和＝最初の四半期の清算は潜在量を書かない（0）＝2 四半期目の後の盤面で読む
        uk.Discovered[LocoRow] = true; fr.Discovered[LocoRow] = buyerKnows;
        Assert.NotNull(fr.WorldDiscovered);
        fr.WorldDiscovered![LocoRow] = true;   // 世界の和（全ての国で同じ配列）に英の発見を置く（四半期の終わりの Discovery.UnionInto と同じ値）
        Assert.Same(uk.WorldDiscovered, fr.WorldDiscovered);
        int inv = 0;
        foreach (var r in fr.Regions)
        {
            r.RailTrack = 0;
            var m = r.Markets[c.LocoGoodId]; m.Stock = 0; m.LastImport = 0;   // 開幕の機関車の在庫（州ごとに 140〜180）は買いを国内で満たす＝0 に置いて輸入の側を読む
            if (r.InvestorPopIndex >= 0 && r.InvestorPopIndex < r.Pops.Count) { r.Pops[r.InvestorPopIndex].SetSavings(1e9); inv++; }
        }
        Assert.True(inv > 0, "前提：仏に投資家の居る州が無い");
        Assert.True(Transport.RailTarget(fr) > 0, "前提：仏の鉄道の目標が 0");
        double d0 = Sum(fr, m => m.LastDemand);
        Transport.Step(fr, c);
        double demand = Sum(fr, m => m.LastDemand) - d0;
        foreach (var r in uk.Regions)
        {
            var m = r.Markets[c.LocoGoodId];
            m.Stock = 1e5; m.LastProduced = 1e4; m.LastImport = 0; m.LastDemand = 0; m.LastExport = 0;
            if (m.Price > 0.5) m.Price = 0.5;   // 在庫と流れの多い売り手の安い値段（仏の値段 2.3 前後より下）
        }
        // (1793) c236sq 盤面の前提（㊴・軌道に依る前提）：助走なしの盤面の開幕の在庫の山は、在庫の差 1−√(在庫÷目標) の木では 1 四半期目に多くの財の値段を床の近くへ落とし、
        // この清算で機関車が 1 つも越境しない（他の財の値段を参照に戻すと越境が 2.87 立つ・診断 D:/PoB_work/c236sq_work/diag の new8）。英仏の機関車以外の財の値段を参照の値段に置く（Assert と閾値は同じ）。
        int reset = 0;
        foreach (var w in new[] { uk, fr }) foreach (var r in w.Regions) for (int g = 0; g < r.Markets.Length; g++) if (g != c.LocoGoodId) { r.Markets[g].Price = Catalog.RefPrices[g]; reset++; }
        Assert.True(reset >= 100, $"対照：値段を置いた市場 {reset}");
        sim.Market.DiscoveryGoodFlowQ = null; fr.DiscoveryImportQ = null; uk.DiscoveryImportQ = null;
        sim.Market.Step(sim.Nations, c, firstClearingOfQuarter: true);
        double flow = sim.Market.DiscoveryGoodFlowQ is { } gf ? gf[c.LocoGoodId] : 0.0;
        double contact = fr.DiscoveryImportQ is { } dq ? dq[LocoRow] : 0.0;
        double imp = Sum(fr, m => m.LastImport);
        // (1457) 腕の前の反証の指摘 1：線路の財（Catalog.RailId）には発見の行が無い＝国内の線路の財だけでも線路が立つ。
        // 2 回目の Transport.Step の前に仏の線路の財の在庫を 0 に置き、線路を〈輸入した機関車の在庫を買った分〉だけにする（1 回目の線路も 0 へ戻す）。
        // (1473) c159pr 旗 RailPairedBuy＝1（線路は線路の財と機関車を対で買った分だけ立つ）：上の旧の盤面（線路の財の在庫 0＝輸入した機関車だけで線路）は旧の規則そのもの＝書き換えた。
        // 2 回目の Step の前に線路の財の在庫を各州に 1e4 置き（値段は 1 以上）、線路を 0 に戻す。線路＞0 なら機関車の在庫が減り、線路の財の減りと機関車の減り（州ごとの差の和）が同じ。
        var railGood0 = new double[fr.Regions.Count]; var loco0r = new double[fr.Regions.Count];
        for (int i = 0; i < fr.Regions.Count; i++)
        {
            var r = fr.Regions[i];
            r.Markets[c.RailGoodId].Stock = 1e4; r.Markets[c.RailGoodId].Price = Math.Max(r.Markets[c.RailGoodId].Price, 1.0); r.RailTrack = 0;
            railGood0[i] = r.Markets[c.RailGoodId].Stock; loco0r[i] = r.Markets[c.LocoGoodId].Stock;
        }
        double loco0 = Sum(fr, m => m.Stock);
        Transport.Step(fr, c);
        double railUsed = 0, locoUsed = 0;
        for (int i = 0; i < fr.Regions.Count; i++) { var r = fr.Regions[i]; railUsed += railGood0[i] - r.Markets[c.RailGoodId].Stock; locoUsed += loco0r[i] - r.Markets[c.LocoGoodId].Stock; }
        double rail = RailSum(fr);
        if (rail > 0) Assert.True(loco0 - Sum(fr, m => m.Stock) > 0, $"線路 {rail:R} が機関車の在庫を使わずに立った（前 {loco0:R}）");
        Assert.True(Math.Abs(railUsed - locoUsed) <= 1e-9 * Math.Max(railUsed, locoUsed) + 1e-9, $"線路の財の減り {railUsed:R}・機関車の減り {locoUsed:R}（対で買っていない）");
        return (demand, flow, contact, imp, rail);
    }

    /// <summary>(1485) c161tb：旗 RailBuyGateWorld を焼き込んだ＝旗 0 の行（自国が未発見なら需要も接触も線路も 0）は消した。〈世界が未発見なら買わない〉の対照は T2。</summary>
    [Fact]
    public void T1_未発見の国は機関車を輸入して接触が立ち線路が敷かれる()
    {
        var (demand, flow, contact, imp, rail) = Chain(buyerKnows: false);
        string s = $"需要 {demand:R}・越境の額 {flow:R}・接触 {contact:R}・輸入 {imp:R}・線路 {rail:R}";
        Assert.True(demand > 0, "機関車の需要が立たない " + s);
        Assert.True(imp > 0 && flow > 0, "機関車を輸入していない " + s);
        Assert.True(contact >= flow * (1 - 1e-12), "接触が機関車の越境の額に届かない " + s);
        Assert.True(rail > 0, "線路が敷かれない " + s);
    }

    [Fact]
    public void T2_世界に発見済みの国が無ければ在庫と貯蓄があっても買わず_対照の世界の和で買う()
    {
        foreach (bool worldKnows in new[] { false, true })
        {
            var sim = new MultiNationSim([WorldData.ByName("フランス")], seed: Seed, coef: new Coefficients()) { DiplomacyFrozen = true };
            sim.StepQuarter();
            var w = sim.Nations[0].World; var c = w.Coef;
            foreach (var r in w.Regions) r.LastTradePotential = w.Coef.TransportTargetPerPop * w.TotalPopulation / System.Math.Max(1, w.Regions.Count);   // (1881) c260tt 盤面の前提：目標は州の潜在量の和＝最初の四半期の清算は潜在量を書かない（0）＝RailInfraTransportTests と同じ均等の潜在量を置く
            w.Discovered[LocoRow] = false;
            Assert.NotNull(w.WorldDiscovered);
            w.WorldDiscovered![LocoRow] = worldKnows;
            int inv = 0;
            foreach (var r in w.Regions)
            {
                r.RailTrack = 0;
                foreach (int gi in new[] { c.RailGoodId, c.LocoGoodId }) { r.Markets[gi].Stock = 1e7; r.Markets[gi].Price = Math.Max(r.Markets[gi].Price, 1.0); r.Markets[gi].LastDemand = 0; }
                if (r.InvestorPopIndex >= 0 && r.InvestorPopIndex < r.Pops.Count) { r.Pops[r.InvestorPopIndex].SetSavings(1e9); inv++; }
            }
            Assert.True(inv > 0, "前提：投資家の居る州が無い");
            Assert.True(Transport.RailTarget(w) > 0, "前提：鉄道の目標が 0");
            Transport.Step(w, c);
            double rail = RailSum(w), dem = 0;
            foreach (var r in w.Regions) dem += r.Markets[c.LocoGoodId].LastDemand + r.Markets[c.RailGoodId].LastDemand;
            if (worldKnows)
            {
                Assert.True(rail > 0, $"対照（世界の和に機関車）：線路 {rail:R}");
                Assert.True(dem > 0, $"対照：線路と機関車の需要 {dem:R}");
            }
            else
            {
                Assert.Equal(0.0, rail);
                Assert.Equal(0.0, dem);
            }
        }
    }

    [Fact]
    public void T3_買い手が発見済みなら機関車を輸入しても接触は貯まらない()
    {
        var (demand, flow, contact, imp, rail) = Chain(buyerKnows: true);
        string s = $"需要 {demand:R}・越境の額 {flow:R}・接触 {contact:R}・輸入 {imp:R}・線路 {rail:R}";
        Assert.True(imp > 0 && flow > 0, "前提：発見済みの仏が機関車を輸入していない " + s);
        Assert.True(contact == 0, "発見済みの買い手に接触が貯まった " + s);
    }
}
