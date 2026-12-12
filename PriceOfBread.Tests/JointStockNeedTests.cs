using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1814) c242js 株式会社の発見の必要性の比＝席 1 つの値段 P÷資本家の 1 人あたりの持ち金 a（2 の 56 の作り直し・形 F）の機構の番人。盤面は試験の中で置く。
/// 事前登録 measurements/m1814_20261212_prereg_js.txt の門 G1〜G5。突然変異 μ1（形 E＝資本家の持つ席の値打ち÷資本家の持ち金）・
/// μ2（今までの形＝全ての席の値打ち÷年の所得）・μ3（分子と分母を入れ替える）・μ4（分母に資本家の席の値打ちを足す）は G1〜G5 のどれかで赤。
/// 比は試験の側で作り手と層の欄から数え直す（エンジンの比の関数を呼ばない・席 1 つの値段の掛け方だけ FactoryEquipment.SlotBundleCount と EconomyStep.BundleCost を使う）。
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

    /// <summary>席の道に数える作り手＝労働を買う・RGO でない・役務でない財（置き・倒産・持ち主を問わない）。</summary>
    static bool Seat(Producer p)
        => p.BuysLabor && !p.IsRgo && p.GoodId >= 0 && p.GoodId < Catalog.Goods.Length && Catalog.Goods[p.GoodId].Tier != GoodTier.Service;

    static double PerSeat(Coefficients c) => FactoryEquipment.SlotBundleCount(c) * (1.0 + c.ConstructionLaborWageFrac);

    /// <summary>席 1 つの値段 P（国の席で重みを付けた州の束の費用×席 1 つの束の数×(1＋工賃の率)）と資本家の 1 人あたりの持ち金 a。</summary>
    static (double P, double A, double Seats, double S, double Size) Parts(World w, Coefficients c)
    {
        double cost = 0, seats = 0, S = 0, size = 0;
        foreach (var r in w.Regions)
        {
            double rs = 0;
            foreach (var p in r.Producers) if (Seat(p)) rs += p.Scale;
            if (rs > 0) { cost += rs * EconomyStep.BundleCost(r, c); seats += rs; }
            if (r.InvestorPopIndex < 0) continue;
            var cp = r.Pops[r.InvestorPopIndex];
            if (cp.Size > 0) size += cp.Size;
            if (cp.Savings.Value > 0) S += cp.Savings.Value;
        }
        double P = seats > 0 ? PerSeat(c) * cost / seats : 0;
        return (P, size > 0 ? S / size : 0, seats, S, size);
    }

    static double Ratio(World w, Coefficients c) { var x = Parts(w, c); return x.P / x.A; }

    /// <summary>G1：開幕の型の盤面（英・2 四半期）で比は半分点 0.5 の下（飽和しない）・必要性は TermMax·s÷(s＋半分点)。
    /// ⚠壊し方＝今までの形（全ての席の値打ち÷年の所得＝英の開幕は 0.5 の上）・入れ替え・分母に席の値打ち → 赤。</summary>
    [Fact]
    public void G1_開幕の盤面で比は半分点の下()
    {
        var w = Britain(out var c);
        var x = Parts(w, c);
        Assert.True(x.P > 0 && x.A > 0 && x.Seats > 0 && x.Size > 0, $"前提が崩れた：P {x.P}・a {x.A}・席 {x.Seats}・資本家 {x.Size}");
        double s = x.P / x.A;
        Assert.True(s < c.DiscoveryNeedHalfInstitution, $"開幕の盤面で比 {s} が半分点 {c.DiscoveryNeedHalfInstitution} の上");
        Assert.Equal(N(s, c), Need(w, c), 9);
    }

    /// <summary>G2（(1813) の反証 v2 の高の機構の門）：資本家の持ち金の半分を同じ州の資本家の持つ席へ移す → 比が上がる（試験の側の数え直しと一致）。
    /// ⚠壊し方＝形 E（席の値打ちが分子に増える）・分母に席の値打ちを足す（移しても分母が動かない）・入れ替え → 赤。</summary>
    [Fact]
    public void G2_持ち金を席へ移すと比が上がる()
    {
        var w = Britain(out var c);
        double s0 = Ratio(w, c), n0 = Need(w, c);
        Assert.Equal(N(s0, c), n0, 9);
        double per = PerSeat(c);
        int moved = 0; double movedSum = 0;
        foreach (var r in w.Regions)
        {
            int ci = r.InvestorPopIndex;
            if (ci < 0) continue;
            var cp = r.Pops[ci];
            if (!(cp.Savings.Value > 0)) continue;
            Producer? target = null;
            foreach (var p in r.Producers) if (p.OwnerPopIndex == ci && Seat(p) && p.Scale > 0) { target = p; break; }
            if (target is null) continue;
            double half = 0.5 * cp.Savings.Value;
            cp.SetSavings(cp.Savings.Value - half);
            target.Scale += half / (per * EconomyStep.BundleCost(r, c));
            moved++; movedSum += half;
        }
        Assert.True(moved >= 3 && movedSum > 0, $"前提が崩れた：移した州 {moved}・額 {movedSum}");
        double s1 = Ratio(w, c), n1 = Need(w, c);
        Assert.True(s1 > 1.2 * s0, $"持ち金を席へ移して比が上がらない（{s0}→{s1}）");
        Assert.Equal(N(s1, c), n1, 9);
        Assert.True(n1 > n0, $"持ち金を席へ移して必要性が上がらない（{n0}→{n1}）");
    }

    /// <summary>G3：一つの事業の値段（席 1 つの束の数）を倍にする → 比が倍。⚠壊し方＝入れ替え（半分）・分母に席の値打ち（倍にならない）→ 赤。</summary>
    [Fact]
    public void G3_事業の値段を倍にすると比が倍()
    {
        var w = Britain(out var c);
        double s0 = Ratio(w, c);
        Assert.True(s0 > 0, $"前提が崩れた：比 {s0}");
        c.SlotCapitalYears *= 2.0;
        double s1 = Ratio(w, c);
        Assert.Equal(2.0 * s0, s1, 12);
        Assert.Equal(N(2.0 * s0, c), Need(w, c), 9);
    }

    /// <summary>G4：端。(a) 持ち金 0 → TermMax（極限・有限）。(b) 資本家の人数 0 → 0。(c) 席 0 → 0。(d) 所得 0 → 必要性はビットで同じ。</summary>
    [Fact]
    public void G4_持ち金0と人数0と席0と所得0で有限()
    {
        var w = Britain(out var c);
        int zeroed = 0;
        foreach (var r in w.Regions)
            if (r.InvestorPopIndex >= 0) { r.Pops[r.InvestorPopIndex].SetSavings(0); zeroed++; }
        Assert.True(zeroed >= 3 && Parts(w, c).P > 0, $"前提が崩れた：資本家の層のある州 {zeroed}");
        double na = Need(w, c);
        Assert.True(double.IsFinite(na), $"持ち金 0 で必要性が非有限 {na}");
        Assert.Equal(Discovery.TermMax, na);

        var wb = Britain(out var cb);
        foreach (var r in wb.Regions)
            if (r.InvestorPopIndex >= 0) r.Pops[r.InvestorPopIndex].Size = 0;
        Assert.True(Parts(wb, cb).S > 0, "前提が崩れた：持ち金が無い");
        double nb = Need(wb, cb);
        Assert.True(double.IsFinite(nb) && nb == 0.0, $"資本家の人数 0 で必要性 {nb}");

        var wc = Britain(out var cc);
        int cut = 0;
        foreach (var r in wc.Regions) foreach (var p in r.Producers) if (Seat(p) && p.Scale > 0) { p.Scale = 0; cut++; }
        Assert.True(cut >= 5, $"前提が崩れた：席のある作り手 {cut}");
        double nc = Need(wc, cc);
        Assert.True(double.IsFinite(nc) && nc == 0.0, $"席 0 で必要性 {nc}");

        var wd = Britain(out var cd);
        double d0 = Need(wd, cd);
        int pops = 0;
        foreach (var r in wd.Regions) foreach (var p in r.Pops) { p.LastEarnedPerMonth = new MoneyPerMonth(0); pops++; }
        Assert.True(pops > 10 && d0 > 0, $"前提が崩れた：層 {pops}・必要性 {d0}");
        double d1 = Need(wd, cd);
        Assert.True(BitConverter.DoubleToInt64Bits(d0) == BitConverter.DoubleToInt64Bits(d1), $"所得を 0 にして必要性が動いた（{d0:R}→{d1:R}）");
    }

    /// <summary>G5：席 1 つの値段は席の場所の重みだけを読む＝置く前の州・倒産・国営の持ち分・持ち主の替えで必要性はビットで動かない。
    /// ⚠壊し方＝形 E（資本家の持つ民間の・置き済みの・倒産でない席を数える）→ 赤。</summary>
    [Fact]
    public void G5_置き倒産国営持ち主で必要性は動かない()
    {
        var w = Britain(out var c);
        Region? unplaced = null; Producer? broke = null, half = null, other = null;
        foreach (var r in w.Regions)
        {
            int ci = r.InvestorPopIndex;
            if (ci < 0 || !r.SlotsPlaced) continue;
            var own = new System.Collections.Generic.List<Producer>();
            foreach (var p in r.Producers) if (p.OwnerPopIndex == ci && Seat(p) && !p.Bankrupt && p.Scale > 0 && !(p.BuiltScale > 0)) own.Add(p);
            if (own.Count == 0) continue;
            if (unplaced is null) { unplaced = r; continue; }
            if (broke is null) { broke = own[0]; if (own.Count > 1) half = own[1]; if (own.Count > 2) other = own[2]; continue; }
            if (half is null) { half = own[0]; if (own.Count > 1) other = own[1]; continue; }
            if (other is null) { other = own[0]; }
            if (other is not null) break;
        }
        Assert.True(unplaced is not null && broke is not null && half is not null && other is not null, "前提が崩れた：資本家の持つ民間の席のある置き済みの州が足りない");
        double n0 = Need(w, c);
        Assert.Equal(N(Ratio(w, c), c), n0, 9);
        unplaced!.SlotsPlaced = false;
        broke!.Bankrupt = true;
        half!.BuiltScale = 0.5 * half.Scale;
        int ci2 = -1;
        foreach (var r in w.Regions) if (r.Producers.Contains(other!)) { ci2 = r.InvestorPopIndex == 0 ? 1 : 0; break; }
        other!.OwnerPopIndex = ci2;
        double n1 = Need(w, c);
        Assert.True(BitConverter.DoubleToInt64Bits(n0) == BitConverter.DoubleToInt64Bits(n1), $"置き・倒産・国営の持ち分・持ち主で必要性が動いた（{n0:R}→{n1:R}）");
    }
}
