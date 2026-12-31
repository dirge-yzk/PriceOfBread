using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1806) c240cr 戊（設計 skeleton_1209 design_v3 §1-2）：資本家への昇格を〈持ち金の比〉で連続にした機構の番人。
/// 昇る人数（四半期）＝率×人数×x÷(1＋x)・x＝昇る層の 1 人あたりの持ち金 a ÷〈資本家の値打ちの和 W ÷（資本家の人数＋昇る層の人数）〉・
/// W＝資本家の貯蓄＋資本家の民間の席×P。期待値は試験が盤面から手で数える（席は作り手を試験が自分で選ぶ・式は試験が自分で書く）。
/// 盤面＝英仏の 2 国を 1 四半期回した英国の州。昇格の他の道の率を 0 にし、専門職と職人の貯蓄を 0 にして、商人だけが昇る形にする。</summary>
public class MeritRiseRatioTests
{
    private const double OldLine = 8.0;   // 消した旧の閾値の倍率（試験の盤面の物差しにだけ使う）

    private static (World W, Region R) Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        var c = w.Coef;
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
        c.PromotionSpeedPerQuarter = new RatePerQuarter(0);
        c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0);
        c.UpperFallRatePerQuarter = new RatePerQuarter(0); c.MiddleExitRatePerQuarter = new RatePerQuarter(0); c.JobSearchRatePerQuarter = new RatePerQuarter(0);
        Region? pick = null; double best = 0;
        foreach (var r in w.Regions)
        {
            if (r.InvestorPopIndex < 0 || r.MerchantPopIndex < 0 || r.Pops[r.MerchantPopIndex].Size <= 1e-6 || r.Pops[r.InvestorPopIndex].Size <= 1e-6) continue;
            double s = HandSeats(r);
            if (s > best) { best = s; pick = r; }
        }
        Assert.True(pick is not null && best > 0, "前提：資本家と商人と資本家の民間の席がある州が無い");
        var reg = pick!;
        foreach (var rr in w.Regions)
            for (int i = 0; i < rr.Pops.Count; i++)
                if (i == rr.MeritToIndex || i == rr.TeacherPopIndex || i == rr.BureaucratPopIndex || i == rr.DoctorPopIndex
                    || i == rr.ArtisanPopIndex || (i == rr.MerchantPopIndex && !ReferenceEquals(rr, reg)))
                    rr.Pops[i].SetSavings(0);
        var mt = reg.Pops[reg.MerchantPopIndex];
        mt.EarnedPerMonth = new MoneyPerMonth(0); mt.LastEarnedPerMonth = new MoneyPerMonth(0);   // 旧の線を平民の平均だけで決める
        foreach (var p in reg.Pops) p.Debt = default;   // 持ち金＝貯蓄−借り。四半期の最後の月に着いた荷の手形は商人の借りに残る＝手の式が貯蓄だけで書けるよう、借り 0 を盤で置く（借りの在る形は G8）
        return (w, reg);
    }

    /// <summary>資本家の民間の席（試験が自分で選ぶ：席の置きが済んだ州だけ・持ち主が資本家・労働を買う・RGO でない・役務でない）。</summary>
    private static double HandSeats(Region r)
    {
        double s = 0;
        if (!r.SlotsPlaced) return 0;   // 置きの前の Scale は席でなく取り分（腕の前の反証 所見 1）
        foreach (var p in r.Producers)
        {
            if (p.OwnerPopIndex != r.InvestorPopIndex || !p.BuysLabor || p.IsRgo || p.GoodId < 0 || p.GoodId >= Catalog.Goods.Length || Catalog.Goods[p.GoodId].Tier == GoodTier.Service) continue;
            double priv = p.Scale - Math.Min(p.BuiltScale, p.Scale);
            if (priv > 0) s += priv;
        }
        return s;
    }

    private static double SeatPrice(Region r, Coefficients c)
        => FactoryEquipment.SlotBundleCount(c) * (1.0 + c.ConstructionLaborWageFrac) * EconomyStep.BundleCost(r, c);

    /// <summary>手の式：率×M×a(C＋M)÷(W＋a(C＋M))・W≦0 なら率×M。</summary>
    private static double Hand(double rate, double m, double a, double capK, double worth)
    {
        if (!(a > 0)) return 0;
        double an = a * (capK + m);
        return worth > 0 ? rate * m * an / (worth + an) : rate * m;
    }

    private static double OpenMean(Region r)
    {
        double k = 0, s = 0;
        foreach (var p in r.Pops) if (!p.Closed) { k += p.Size; s += Math.Max(0, p.Savings.Value); }
        return s / k;
    }

    /// <summary>商人の 1 人あたりの持ち金を〈旧の線（8×(1−f)×平民の平均）×mult〉に置く（商人の貯蓄が平均を動かすので不動点まで回す）。</summary>
    private static void PlaceMerchant(World w, Region r, double mult)
    {
        var mt = r.Pops[r.MerchantPopIndex];
        double k = 1 - w.Coef.FallAnchorReform;
        for (int it = 0; it < 60; it++) mt.SetSavings(mult * OldLine * k * OpenMean(r) * mt.Size);
    }

    private static (double Drop, double Expected) StepOnce(World w, Region r)
    {
        var c = w.Coef;
        var mt = r.Pops[r.MerchantPopIndex]; var cap = r.Pops[r.InvestorPopIndex];
        double m0 = mt.Size, a = mt.Savings.Value / mt.Size, worth = cap.Savings.Value + HandSeats(r) * SeatPrice(r, c);
        double exp = Hand(c.CapitalRiseRatePerQuarter.Value, m0, a, cap.Size, worth);
        Meritocracy.Step(w, c);
        return (m0 - r.Pops[r.MerchantPopIndex].Size, exp);
    }

    private static void Near(double exp, double got, string what)
        => Assert.True(Math.Abs(got - exp) <= 1e-9 * Math.Max(1.0, Math.Abs(exp)), $"{what}：減り {got:R} ≠ 手の式 {exp:R}");

    /// <summary>G1：旧の線の 0.98 倍と 1.02 倍で昇る人数の比は持ち金の比（1.02÷0.98）を超えない＝段差が無い・どちらも手の式どおり・持ち金を倍にすると増える。
    /// μ1（閾値の if を戻す）・μ2〜μ4（式の取り違え）で赤。</summary>
    [Fact]
    public void G1_旧の線の上下で段差が無く持ち金が増えると昇る人数が増える()
    {
        double[] drop = new double[3];
        double[] mult = [0.98, 1.02, 2.04];
        for (int k = 0; k < 3; k++)
        {
            var (w, r) = Board();
            PlaceMerchant(w, r, mult[k]);
            var (d, e) = StepOnce(w, r);
            Near(e, d, $"倍率 {mult[k]}");
            drop[k] = d;
        }
        Assert.True(drop[0] > 0, $"旧の線の 0.98 倍で商人が昇らない（減り {drop[0]:R}）＝閾値が残っている");
        Assert.True(drop[1] / drop[0] <= 1.02 / 0.98 + 1e-9, $"旧の線の上下で段差がある（{drop[0]:R}→{drop[1]:R}）");
        Assert.True(drop[2] > drop[1] * (1 + 1e-6), $"持ち金を倍にしても昇る人数が増えない（{drop[1]:R}→{drop[2]:R}）");
    }

    /// <summary>G2：資本家の層がちょうど 0 人の州でも有限で、手の式（分母＝昇る層の人数）と一致。μ2（分母から昇る層を外す）で赤。</summary>
    [Fact]
    public void G2_資本家が0人の州でも有限で式どおり()
    {
        var (w, r) = Board();
        PlaceMerchant(w, r, 1.0);
        var cap = r.Pops[r.InvestorPopIndex];
        cap.Size = 0; cap.SetSavings(0);
        var (d, e) = StepOnce(w, r);
        Assert.True(double.IsFinite(d) && d > 0, $"資本家 0 人の州で昇る人数が有限の正でない（{d:R}）");
        Near(e, d, "資本家 0 人");
    }

    /// <summary>G3：資本家の値打ちの和 W を半分にすると昇る人数が増える（戻りの形）。μ3（物差しを席 1 つの値段にする）・μ4（x を掛けない）で赤。</summary>
    [Fact]
    public void G3_資本家の値打ちが半分なら昇る人数が増える()
    {
        double[] drop = new double[2];
        for (int k = 0; k < 2; k++)
        {
            var (w, r) = Board();
            PlaceMerchant(w, r, 1.0);
            if (k == 1)
            {
                var cap = r.Pops[r.InvestorPopIndex];
                double worth = cap.Savings.Value + HandSeats(r) * SeatPrice(r, w.Coef);
                Assert.True(worth > 0, "前提：資本家の値打ちの和が正");
                cap.SetSavings(cap.Savings.Value - 0.5 * worth);
            }
            var (d, e) = StepOnce(w, r);
            Near(e, d, k == 0 ? "元の W" : "半分の W");
            drop[k] = d;
        }
        Assert.True(drop[1] > drop[0] * (1 + 1e-6), $"W を半分にしても昇る人数が増えない（{drop[0]:R}→{drop[1]:R}）");
    }

    /// <summary>G4：持ち金が 0 以下の層は昇らない。</summary>
    [Fact]
    public void G4_持ち金が0以下の層は昇らない()
    {
        foreach (double sav in new[] { 0.0, -100.0 })
        {
            var (w, r) = Board();
            r.Pops[r.MerchantPopIndex].SetSavings(sav * r.Pops[r.MerchantPopIndex].Size);
            var (d, _) = StepOnce(w, r);
            Assert.True(d == 0, $"持ち金 {sav} の商人が昇った（減り {d:R}）");
        }
    }

    /// <summary>G5：昇格で人数とお金の和が保たれる（州の全ての層の和）。</summary>
    [Fact]
    public void G5_昇格は人数とお金を保つ()
    {
        var (w, r) = Board();
        PlaceMerchant(w, r, 1.5);
        double n0 = 0, s0 = 0;
        foreach (var p in r.Pops) { n0 += p.Size; s0 += p.Savings.Value; }
        var (d, _) = StepOnce(w, r);
        double n1 = 0, s1 = 0;
        foreach (var p in r.Pops) { n1 += p.Size; s1 += p.Savings.Value; }
        Assert.True(d > 0, "対照：商人が昇っていない");
        Assert.True(Math.Abs(n1 - n0) <= 1e-9 * n0, $"人数の和が変わった（{n0:R}→{n1:R}）");
        Assert.True(Math.Abs(s1 - s0) <= 1e-9 * Math.Abs(s0), $"お金の和が変わった（{s0:R}→{s1:R}）");
    }

    /// <summary>G6（(1817) c243cw で書き換え＝㉜ の改め・旧は〈置きの前の州は席を 0 と数える〉）：席の置きの前の州（SlotsPlaced＝false）は、
    /// 資本家の取り分を置きと同じ換算（州の換算 k・頭数のある工場は頭数の席・倒産と門の閉じた工場は 0・国営の比を引く）で席へ直して W に数える。
    /// 期待値の席は試験が手で数える（エンジンの読み口を呼ばない）。W＞貯蓄・昇る人数はその W の手の式どおり・W＝貯蓄だけの旧の規則より少ない。
    /// 残した性質：手の式どおり（保存は G5）。μ1（置く前を 0）・μ2（k を掛けない）・μ4（国営の比を引かない）で赤。</summary>
    [Fact]
    public void G6_席の置きの前の州は置きと同じ換算で席を数え昇る人数が減る()
    {
        var (w, r) = Board();
        PlaceMerchant(w, r, 1.0);
        Assert.True(r.SlotsPlaced && HandSeats(r) * SeatPrice(r, w.Coef) > 0, "前提：置き済みの州で資本家の席の値打ちが正");
        r.SlotsPlaced = false;
        var mt = r.Pops[r.MerchantPopIndex]; var cap = r.Pops[r.InvestorPopIndex];
        double pre = HandPreSeats(r) * SeatPrice(r, w.Coef);
        Assert.True(pre > 0, $"前提：置く前の州の資本家の席の値打ちが正（{pre:R}）");
        double rate = w.Coef.CapitalRiseRatePerQuarter.Value, m0 = mt.Size, a = mt.Savings.Value / mt.Size, capK = cap.Size, sav = cap.Savings.Value;
        double exp = Hand(rate, m0, a, capK, sav + pre);
        double oldRule = Hand(rate, m0, a, capK, sav);
        Meritocracy.Step(w, w.Coef);
        double d = m0 - r.Pops[r.MerchantPopIndex].Size;
        Near(exp, d, "置きの前の州");
        Assert.True(d < oldRule, $"置く前の席を数えると昇る人数が減る：{d:R} ＜ 旧の規則 {oldRule:R}");
    }

    /// <summary>置く前の州の資本家の民間の席（試験の手：州の換算 k＝頭数のある工場の頭数の席の和÷その取り分の和・倒産と門の閉じた工場は 0・眠りは取り分×k・国営の比を引く）。</summary>
    private static double HandPreSeats(Region r)
    {
        static bool Elig(Producer p) => p.BuysLabor && !p.IsRgo && p.GoodId >= 0 && p.GoodId < Catalog.Goods.Length && Catalog.Goods[p.GoodId].Tier != GoodTier.Service;
        static double Head(Producer p)
        {
            double l = double.NaN;
            foreach (var inp in p.Inputs) if (inp.GoodId == Catalog.LaborId && inp.QtyPerOutput > 0) { l = inp.QtyPerOutput; break; }
            if (double.IsNaN(l)) l = Catalog.LaborPerOutputOf(p.GoodId);
            return p.HeadsLastMonth * p.Productivity * l / Simulation.SlotLaborPerHead;
        }
        double seat = 0, share = 0;
        foreach (var p in r.Producers)
        {
            if (!Elig(p) || p.Bankrupt || !(p.HeadsLastMonth > 0) || !(Discovery.Gate(r, p) > 0)) continue;
            double h = Head(p);
            if (h >= 0) { seat += h; share += p.Scale; }
        }
        if (!(seat > 0)) return 0;
        double k = share > 1e-12 ? seat / share : 0.0, s = 0;
        foreach (var p in r.Producers)
        {
            if (p.OwnerPopIndex != r.InvestorPopIndex || !Elig(p)) continue;
            double ns = p.Bankrupt || !(Discovery.Gate(r, p) > 0) ? 0.0 : p.HeadsLastMonth > 0 ? Head(p) : p.Scale * k;
            double nb = p.BuiltScale > 1e-9 ? Math.Min(1.0, p.BuiltScale / Math.Max(p.Scale, 1e-9)) * ns : p.BuiltScale;
            double priv = ns - Math.Min(nb, ns);
            if (priv > 0) s += priv;
        }
        return s;
    }

    /// <summary>G7：専門職の輪（targets）と職人の道も、商人と同じ手の式で昇る（片方の所だけの取り違えを見る）。
    /// 盤面＝商人の貯蓄を 0 にし、職人だけ・専門職 1 つだけに持ち金を置く。μ5（専門職の輪だけ閾値を戻す）・μ6（職人の道だけ席の値打ちを落とす）で赤。</summary>
    [Fact]
    public void G7_専門職と職人も同じ式で昇る()
    {
        int probes = 0;
        for (int k = 0; k < 2; k++)
        {
            var (w, r) = Board();
            r.Pops[r.MerchantPopIndex].SetSavings(0);
            int idx = -1;
            if (k == 0) idx = r.ArtisanPopIndex;
            else
                foreach (int i in new[] { r.TeacherPopIndex, r.BureaucratPopIndex, r.DoctorPopIndex, r.MeritToIndex })
                    if (i >= 0 && i != r.ArtisanPopIndex && r.Pops[i].Size > 1e-6) { idx = i; break; }
            if (idx < 0 || r.Pops[idx].Size <= 1e-6) continue;
            var t = r.Pops[idx]; var cap = r.Pops[r.InvestorPopIndex];
            t.EarnedPerMonth = new MoneyPerMonth(0); t.LastEarnedPerMonth = new MoneyPerMonth(0);
            t.SetSavings(OldLine * OpenMean(r) * t.Size);
            var c = w.Coef;
            double m0 = t.Size;
            double exp = Hand(c.CapitalRiseRatePerQuarter.Value, m0, t.Savings.Value / m0, cap.Size, cap.Savings.Value + HandSeats(r) * SeatPrice(r, c));
            Meritocracy.Step(w, c);
            double d = m0 - r.Pops[idx].Size;
            Assert.True(d > 0, $"{(k == 0 ? "職人" : "専門職")} が昇らない");
            Near(exp, d, k == 0 ? "職人" : "専門職");
            probes++;
        }
        Assert.Equal(2, probes);   // 対照：職人と専門職の両方を調べた
    }

    /// <summary>G8：借りの在る層の持ち金は貯蓄−借り（昇る層の a も、資本家の値打ちの和 W も）。荷の手形が残る商人は、貯蓄だけの式より昇る人数が少ない。借りを数えない壊しで赤。</summary>
    [Fact]
    public void G8_借りは持ち金から引いて昇る人数を決める()
    {
        var (w, r) = Board();
        PlaceMerchant(w, r, 1.0);
        var c = w.Coef; var mt = r.Pops[r.MerchantPopIndex]; var cap = r.Pops[r.InvestorPopIndex];
        double m0 = mt.Size, sav = mt.Savings.Value, seats = HandSeats(r) * SeatPrice(r, c), worth = cap.Savings.Value + seats, rate = c.CapitalRiseRatePerQuarter.Value;
        Assert.True(sav > 0 && worth > 0, $"前提：商人の貯蓄 {sav:R} と資本家の値打ちの和 {worth:R} が正");
        mt.Debt = new MoneyStock(0.5 * sav); cap.Debt = new MoneyStock(0.25 * worth);
        double exp = Hand(rate, m0, 0.5 * sav / m0, cap.Size, 0.75 * worth), noDebt = Hand(rate, m0, sav / m0, cap.Size, worth);
        Meritocracy.Step(w, c);
        double d = m0 - r.Pops[r.MerchantPopIndex].Size;
        Near(exp, d, "借りの在る商人と資本家");
        Assert.True(d < noDebt * (1 - 1e-6), $"借りが昇る人数を減らさない（{d:R}・借り 0 なら {noDebt:R}）");
    }

    /// <summary>式の端（純関数）：W≦0 は率×人数・a が NaN か 0 以下は 0・a が巨大でも NaN にならない。</summary>
    [Fact]
    public void 式の端は有限()
    {
        Assert.Equal(0.01 * 50, Meritocracy.RiseFlow(0.01, 50, 3, 10, 0), 12);
        Assert.Equal(0.01 * 50, Meritocracy.RiseFlow(0.01, 50, 3, 10, -5), 12);
        Assert.Equal(0.0, Meritocracy.RiseFlow(0.01, 50, double.NaN, 10, 100));
        Assert.Equal(0.0, Meritocracy.RiseFlow(0.01, 50, -1, 10, 100));
        Assert.Equal(0.0, Meritocracy.RiseFlow(0.01, 0, 3, 10, 100));
        double big = Meritocracy.RiseFlow(0.01, 50, 1e300, 10, 1e-300);
        Assert.True(double.IsFinite(big) && Math.Abs(big - 0.5) < 1e-12, $"巨大な持ち金で有限の率×人数にならない（{big:R}）");
        Assert.Equal(Hand(0.01, 50, 3, 10, 100), Meritocracy.RiseFlow(0.01, 50, 3, 10, 100), 12);
    }
}
