using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1834) c248wp2 恒等（速さ）の番人。月の請求が組んだ兵の給与の和を艦の予算の鎖へ引数で渡した結果が、渡さない道（Military.SoldierPayFull を呼ぶ）とビットで同じ。
/// Meritocracy.Step の頭で共有する州の賃金の和（EstablishmentOf が組む）から出る単価が、RecruitWage を直に呼んだ値とビットで同じ。
/// 期待値の出所＝試験の中で独立に (size×単価)×mult を州の順に足した和（SoldierPayFull を呼ばない）。</summary>
public class SoldierPayPassThroughTests
{
    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    private static (World w, Coefficients c, MultiNationSim sim) Board(ConscriptionLaw law)
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(new[] { "イギリス", "フランス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var c = w.Coef;
        for (int d = 0; d < 60; d++) sim.StepDay();
        w.ConscriptionLaw = law; c.MaxSoldierFraction = new Share(1e-12);   // 席をほぼ 0＝空席の分の給与が立たない盤（空席の在る盤は VolunteerPayTests）
        foreach (var r in w.Regions) { r.NationHasPort = true; r.IsPort = false; r.LastPortThroughput = 0; r.Tier = RegionTier.Core; }
        w.Regions[1].IsPort = true; w.Regions[1].LastPortThroughput = 3;
        w.Regions[2].IsPort = true; w.Regions[2].LastPortThroughput = 1;
        w.SelfPower!.NeedSea = 0.4; w.SelfPower.NavySkillMul = 1.0;
        foreach (int fg in c.FleetGoodIds) { w.Regions[1].Markets[fg].Price = 10; w.Regions[2].Markets[fg].Price = 30; w.Regions.Find(r => r.Id == 0)!.Markets[fg].Price = 100; }
        return (w, c, sim);
    }

    /// <summary>独立の和（請求のループと同じ結合 (size×単価)×mult・州の順）。</summary>
    private static double PayOf(World w, Coefficients c, bool keep)
    {
        double pay = 0;
        foreach (var r in w.Regions)
        {
            if (r.SoldierPopIndex < 0) continue;
            Military.RecruitWages(r, c, w, out double reg, out double kept, out _);
            pay += r.Pops[r.SoldierPopIndex].Size * (keep ? kept : reg);
        }
        return pay;
    }

    [Theory]
    [InlineData(ConscriptionLaw.Volunteer)]
    [InlineData(ConscriptionLaw.Selective)]
    public void 艦の予算に渡した兵の給与の和は渡さない道とビットで同じ(ConscriptionLaw law)
    {
        var (w, c, _) = Board(law);
        bool keep = law >= ConscriptionLaw.Selective;
        double pay = PayOf(w, c, keep), payOther = PayOf(w, c, !keep);
        Assert.True(pay > 0, "前提が崩れた：兵の給与の和が0");
        // 艦の予算が給与の後の残りで切られる盤面（器＝給与の 1.5 倍）
        w.LastRevenuePerMonth = new MoneyPerMonth(1e12);
        double env1 = Military.EnvelopeOf(w, c);
        Assert.True(env1 > 0);
        w.LastRevenuePerMonth = new MoneyPerMonth(1e12 * (pay * 1.5 / env1));
        Assert.Equal(Bits(pay), Bits(Military.SoldierPayFull(w, c)));
        var s0 = new double[w.Regions.Count]; var b0 = new double[w.Regions.Count];
        var s1 = new double[w.Regions.Count]; var b1 = new double[w.Regions.Count];
        var q0 = EconomyStep.NavalPortSplit(w, c, s0, b0, out double n0);
        var q1 = EconomyStep.NavalPortSplit(w, c, s1, b1, out double n1, pay);
        Assert.NotNull(q0); Assert.NotNull(q1);
        Assert.Equal(Bits(n0), Bits(n1));
        for (int i = 0; i < s0.Length; i++) { Assert.Equal(Bits(s0[i]), Bits(s1[i])); Assert.Equal(Bits(b0[i]), Bits(b1[i])); }
        Assert.Equal(q0!.Length, q1!.Length);
        for (int k = 0; k < q0.Length; k++) Assert.Equal(Bits(q0[k]), Bits(q1[k]));
        Assert.Equal(Bits(EconomyStep.FleetAffordableCost(w, c)), Bits(EconomyStep.FleetAffordableCost(w, c, pay)));
        double room = Military.EnvelopeOf(w, c) - pay, spoil = Catalog.WearRatePerMonthOf(c.WarshipGoodId);   // 独立の期待値（式の写し＝器−給与の残り×海の割合÷劣化）
        Assert.True(room > 0 && spoil > 1e-12, "前提が崩れた：払える残りが無い");
        Assert.Equal(Bits(room * w.NavalSpendShare.Value / spoil), Bits(EconomyStep.FleetAffordableCost(w, c, pay)));
        // 盤面が給与に感度を持つ（別の値を渡せば変わる＝渡した値が使われている）
        Assert.NotEqual(Bits(EconomyStep.FleetAffordableCost(w, c)), Bits(EconomyStep.FleetAffordableCost(w, c, pay * 0.5)));
        if (Bits(pay) != Bits(payOther)) Assert.NotEqual(Bits(n0), Bits(EconomyStepNeed(w, c, payOther)));
    }

    /// <summary>空席の在る志願の国：月の請求が州ごとに組んだ給与の和を渡しても、渡さずに組んでも、艦の予算はビットで同じ。席を大きく置いて空席の分の給与が立ち、艦の発注が予算で切られる盤。</summary>
    [Fact]
    public void 空席の在る志願の国でも渡した給与の和は渡さない道とビットで同じ()
    {
        var (w, c, _) = Board(ConscriptionLaw.Volunteer); c.MaxSoldierFraction = new Share(0.5); w.SelfPower!.NeedSea = 1e9; w.LastRevenuePerMonth = new MoneyPerMonth(1e12);
        double all = Military.SoldierPayFull(w, c); w.LastRevenuePerMonth = new MoneyPerMonth(1e12 * (all * 1.5 / Military.EnvelopeOf(w, c)));
        var basePay = new double[w.Regions.Count]; double pay = Military.SoldierPay(w, c, w.MilitarySpending.Value, out _, basePay, new double[w.Regions.Count]), plain = PayOf(w, c, false), sum = 0; foreach (double x in basePay) sum += x;
        Assert.True(plain > 0 && pay > 1.2 * plain && Military.EnvelopeOf(w, c) > pay, $"前提が崩れた：空席の分の給与が立たない（{pay:R}／{plain:R}）");
        Assert.Equal(Bits(sum), Bits(pay)); Assert.Equal(Bits(pay), Bits(Military.SoldierPayFull(w, c)));
        double[] s0 = new double[basePay.Length], b0 = new double[basePay.Length], s1 = new double[basePay.Length], b1 = new double[basePay.Length];
        var q0 = EconomyStep.NavalPortSplit(w, c, s0, b0, out double n0); var q1 = EconomyStep.NavalPortSplit(w, c, s1, b1, out double n1, pay); Assert.NotNull(q0); Assert.NotNull(q1); Assert.True(n0 > 0, "前提が崩れた：艦の発注が無い");
        Assert.Equal(Bits(n0), Bits(n1)); Assert.Equal(System.Array.ConvertAll(q0!, Bits), System.Array.ConvertAll(q1!, Bits)); Assert.Equal(System.Array.ConvertAll(b0, Bits), System.Array.ConvertAll(b1, Bits));
        Assert.Equal(Bits(EconomyStep.FleetAffordableCost(w, c)), Bits(EconomyStep.FleetAffordableCost(w, c, pay))); Assert.NotEqual(Bits(n0), Bits(EconomyStepNeed(w, c, plain)));   // 空席の分を落とした和を渡せば変わる
    }

    private static double EconomyStepNeed(World w, Coefficients c, double pay)
    {
        var s = new double[w.Regions.Count]; var b = new double[w.Regions.Count];
        EconomyStep.NavalPortSplit(w, c, s, b, out double n, pay);
        return n;
    }

    [Theory]
    [InlineData(ConscriptionLaw.Volunteer)]
    [InlineData(ConscriptionLaw.Selective)]
    public void 共有した州の賃金の和から出る単価は直に呼んだ値とビットで同じ(ConscriptionLaw law)
    {
        var (w, c, _) = Board(law);
        var memo = new double[Military.PoolMemoWidth * w.Regions.Count]; var have = new bool[w.Regions.Count];
        double e0 = Military.EstablishmentOf(w, c, out double m0);
        double e1 = Military.EstablishmentOf(w, c, out double m1, null, out _, memo, have);
        Assert.Equal(Bits(e0), Bits(e1)); Assert.Equal(Bits(m0), Bits(m1));
        int n = 0, food = 0;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            if (!have[ri]) continue;
            n++; int at = Military.PoolMemoWidth * ri;
            if (memo[at + 3] > 0) food++;
            Military.RecruitWages(w.Regions[ri], c, w, out double reg, out double kept, out double cash);
            Military.RecruitWagesOf(memo[at], memo[at + 1], memo[at + 2], memo[at + 3], memo[at + 4], out double mReg, out double mKept, out double mCash);
            Assert.Equal((Bits(reg), Bits(kept), Bits(cash)), (Bits(mReg), Bits(mKept), Bits(mCash)));
        }
        Assert.True(n >= 3, $"前提が崩れた：共有した州が {n}");
        Assert.True(food >= 1, "前提が崩れた：食の費用のある州が無い（食の分の控えが見えない盤面）");
    }
}
