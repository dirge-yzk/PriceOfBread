using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1810) c241js 株式会社の発見の必要性の比＝資本家の層が持つ民間の席の値打ち÷資本家の層の持ち金（2 の 56）の機構の番人。盤面は試験の中で置く。
/// 事前登録 measurements/m1810_20261212_prereg_js.txt の門 G1〜G4。突然変異 μ1（sw の形〈Eligible の Scale の和×P÷年の所得〉へ戻す）・
/// μ2（席の道・持ち主・民間の絞りを外す）・μ3（分子と分母を入れ替える）・μ4（Saturate の +∞ の極限の行を外す）は G1〜G4 のどれかで赤。
/// 比は試験の側で作り手と層の欄から数え直す（エンジンの比の関数を呼ばない・席 1 つの値段 P の掛け方だけ既存の関数を使う）。
/// </summary>
public class JointStockNeedTests
{
    static World Britain(out Coefficients c)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41, sharedWorld: true), new NullAgent());
        sim.Run(2);
        c = sim.World.Coef;
        return sim.World;
    }

    static double Need(World w, Coefficients c) => Discovery.Evaluate(w, null, c, includeKnown: true)[Discovery.JointStockRow].Need;

    static double N(double s, Coefficients c) => Discovery.TermMax * s / (s + c.DiscoveryNeedHalfInstitution);

    static bool SeatPath(Producer p, Coefficients c)
        => c.FactorySlots > 0 && c.RecipeEquipment > 0 && p.BuysLabor && !p.IsRgo && p.GoodId >= 0 && p.GoodId < Catalog.Goods.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service;

    /// <summary>資本家の層が持つ民間の席の値打ち W と資本家の層の持ち金 S。honor＝置きの前の州と倒産の作り手を外す（エンジンの規則）・偽＝外さない（対照）。</summary>
    static (double W, double S) Parts(World w, Coefficients c, bool honor = true)
    {
        double W = 0, S = 0;
        double perSeat = FactoryEquipment.SlotBundleCount(c) * (1.0 + c.ConstructionLaborWageFrac);
        foreach (var r in w.Regions)
        {
            int ci = r.InvestorPopIndex;
            if (ci < 0) continue;
            double seats = 0;
            foreach (var p in r.Producers)
            {
                if (p.OwnerPopIndex != ci || !SeatPath(p, c) || !(p.Scale > 0)) continue;
                if (honor && (!r.SlotsPlaced || p.Bankrupt)) continue;
                double priv = p.Scale - System.Math.Min(p.BuiltScale, p.Scale);
                if (priv > 0) seats += priv;
            }
            if (seats > 0) W += seats * perSeat * EconomyStep.BundleCost(r, c);
            double sv = r.Pops[ci].Savings.Value;
            if (sv > 0) S += sv;
        }
        return (W, S);
    }

    static double Ratio(World w, Coefficients c, bool honor = true) { var (W, S) = Parts(w, c, honor); return W / S; }

    /// <summary>G1：開幕の型の盤面（英・2 四半期）で比は半分点 0.5 の下（飽和しない）・必要性は TermMax·s÷(s＋半分点)。旧の形（μ1）で落ちるのは必要性＝N(s) の一致の Assert（試験の側の s は新しい式・エンジンは旧の式）。〈s＜0.5〉の Assert は盤面の性質の確かめで、機構の門は N(s) の一致（腕の前の反証 低 2）。</summary>
    [Fact]
    public void G1_開幕の盤面で比は半分点の下()
    {
        var w = Britain(out var c);
        var (W, S) = Parts(w, c);
        Assert.True(W > 0 && S > 0, $"前提が崩れた：資本家の持つ席の値打ち {W}・持ち金 {S}");
        double s = W / S;
        Assert.True(s < c.DiscoveryNeedHalfInstitution, $"開幕の盤面で比 {s} が半分点 {c.DiscoveryNeedHalfInstitution} の上");
        Assert.Equal(N(s, c), Need(w, c), 9);
    }

    /// <summary>G2：(a) 資本家の持つ作り手の Scale と BuiltScale を共に 2 倍（民間の席がちょうど 2 倍）→ 比が 2 倍。(b) 資本家の持ち金を半分 → 比が 2 倍。</summary>
    [Fact]
    public void G2_分子を倍か分母を半分にすると比が倍()
    {
        var w = Britain(out var c);
        double s0 = Ratio(w, c);
        int doubled = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
                if (r.InvestorPopIndex >= 0 && p.OwnerPopIndex == r.InvestorPopIndex && SeatPath(p, c) && p.Scale > 0) { p.Scale *= 2.0; p.BuiltScale *= 2.0; doubled++; }
        Assert.True(doubled >= 5, $"前提が崩れた：資本家の持つ席のある作り手 {doubled}");
        double s1 = Ratio(w, c);
        Assert.Equal(2.0 * s0, s1, 12);
        Assert.Equal(N(2.0 * s0, c), Need(w, c), 9);

        var w2 = Britain(out var c2);
        double t0 = Ratio(w2, c2);
        int halved = 0;
        foreach (var r in w2.Regions)
            if (r.InvestorPopIndex >= 0) { var cp = r.Pops[r.InvestorPopIndex]; cp.SetSavings(cp.Savings.Value * 0.5); halved++; }
        Assert.True(halved >= 3 && t0 > 0, $"前提が崩れた：資本家の層のある州 {halved}・比 {t0}");
        Assert.Equal(N(2.0 * t0, c2), Need(w2, c2), 9);
    }

    /// <summary>G3：端。(a) 資本家の持つ席 0 かつ持ち金 0 → 必要性 0（有限）。(b) 席が正で持ち金 0 → 極限の TermMax（有限）。(c) 所得 0 → 必要性は変わらない。</summary>
    [Fact]
    public void G3_席0と持ち金0と所得0で有限()
    {
        var w = Britain(out var c);
        foreach (var r in w.Regions)
            if (r.InvestorPopIndex >= 0) r.Pops[r.InvestorPopIndex].SetSavings(0);
        double nb = Need(w, c);
        Assert.True(double.IsFinite(nb), $"持ち金 0 で必要性が非有限 {nb}");
        Assert.Equal(Discovery.TermMax, nb);
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
                if (r.InvestorPopIndex >= 0 && p.OwnerPopIndex == r.InvestorPopIndex && SeatPath(p, c)) { p.Scale = 0; p.BuiltScale = 0; }
        Assert.Equal(0.0, Parts(w, c).W);
        double na = Need(w, c);
        Assert.True(double.IsFinite(na) && na == 0.0, $"席 0・持ち金 0 で必要性 {na}");

        var w3 = Britain(out var c3);
        double n0 = Need(w3, c3);
        int zeroed = 0;
        foreach (var r in w3.Regions) foreach (var p in r.Pops) { p.LastEarnedPerMonth = new MoneyPerMonth(0); zeroed++; }
        Assert.True(zeroed > 10 && n0 > 0, $"前提が崩れた：層 {zeroed}・必要性 {n0}");
        double n1 = Need(w3, c3);
        Assert.True(BitConverter.DoubleToInt64Bits(n0) == BitConverter.DoubleToInt64Bits(n1), $"所得を 0 にして必要性が動いた（{n0:R}→{n1:R}）");
    }

    /// <summary>G4：置きの前の州と倒産の作り手の席は分子に入らない。1 州を置きの前に戻し、別の州の 1 つの作り手を倒産にする＝外した数と一致し、外さない数とは違う。</summary>
    [Fact]
    public void G4_置く前の州と倒産の席は分子に入らない()
    {
        var w = Britain(out var c);
        Region? unplaced = null; Producer? broke = null;
        foreach (var r in w.Regions)
        {
            int ci = r.InvestorPopIndex;
            if (ci < 0 || !r.SlotsPlaced) continue;
            foreach (var p in r.Producers)
            {
                if (p.OwnerPopIndex != ci || !SeatPath(p, c) || p.Bankrupt || !(p.Scale - System.Math.Min(p.BuiltScale, p.Scale) > 0)) continue;
                if (unplaced is null) { unplaced = r; break; }
                if (broke is null && r != unplaced) { broke = p; break; }
            }
            if (unplaced is not null && broke is not null) break;
        }
        Assert.True(unplaced is not null && broke is not null, "前提が崩れた：資本家の持つ民間の席のある置き済みの州が 2 つ無い");
        unplaced!.SlotsPlaced = false;
        broke!.Bankrupt = true;
        double sIn = Ratio(w, c, honor: false), sEx = Ratio(w, c, honor: true);
        Assert.True(sEx < sIn, $"外した州と作り手が席を持っていない（外した {sEx}・外さない {sIn}）");
        Assert.Equal(N(sEx, c), Need(w, c), 9);
        Assert.NotEqual(N(sIn, c), Need(w, c), 9);
    }

    /// <summary>G5（腕の前の追記・μ2 が G2 で緑だった分）：国営の持ち分（BuiltScale）と資本家でない持ち主の席は分子に入らない。
    /// 開幕の英の盤面は資本家の持つ民間の席ばかり＝1 つの作り手の半分を国営の持ち分にし、別の 1 つの持ち主を資本家でない層へ替える＝試験の側の数え直しと一致し、
    /// 持ち分と持ち主を問わない数とは違う。⚠壊し方＝民間の席の代わりに Scale を足す・持ち主の絞りを外す → 赤。</summary>
    [Fact]
    public void G5_国営の持ち分と資本家でない持ち主の席は分子に入らない()
    {
        var w = Britain(out var c);
        Producer? halfState = null, otherOwner = null; int otherIdx = -1;
        foreach (var r in w.Regions)
        {
            int ci = r.InvestorPopIndex;
            if (ci < 0 || !r.SlotsPlaced) continue;
            foreach (var p in r.Producers)
            {
                if (p.OwnerPopIndex != ci || !SeatPath(p, c) || p.Bankrupt || !(p.Scale > 0) || p.BuiltScale > 0) continue;
                if (halfState is null) { halfState = p; continue; }
                if (otherOwner is null) { otherOwner = p; otherIdx = ci == 0 ? 1 : 0; break; }
            }
            if (otherOwner is not null) break;
        }
        Assert.True(halfState is not null && otherOwner is not null, "前提が崩れた：資本家の持つ国営の持ち分の無い作り手が 2 つ無い");
        double before = Ratio(w, c);
        halfState!.BuiltScale = 0.5 * halfState.Scale;
        otherOwner!.OwnerPopIndex = otherIdx;
        double after = Ratio(w, c);
        Assert.True(after < before, $"国営の持ち分と持ち主の替えで比が下がらない（{before}→{after}）");
        Assert.Equal(N(after, c), Need(w, c), 9);
        Assert.NotEqual(N(before, c), Need(w, c), 9);
    }
}
