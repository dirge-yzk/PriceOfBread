using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2117) c318tc 裁定 C3 の鎖（実税→可処分所得→充足→生活苦→不満度）の単体の機構の試験。盤を試験の中で置く（★(826) ② の型）。
/// 世界 2 本の差の合計を閾値で読む旧の形（PolicyPoliticsTests.TaxChainCheck）は、充足の差が約 −0.002 で、基線と医薬品の作り方を変えた木の差の動きの 98% が医薬品の外の項
/// （家具・灯油・革製品…の軌道の揺れ・measurements/m2117_20261220_tc_terms.tsv の割合 0.05）だった＝鎖の主張でなく世界の比の揺れに載っていた。
/// ここでは各段を、段ごとに入力を置いて同じ式（Fiscal の人頭税・EconomyStep の充足・Politics.LivingWant と Discontent）の実コードで読む。閾値は緩めない（期待値は係数から手で作る）。
/// </summary>
public class TaxChainMechanismTests
{
    private static World Board(out Simulation sim, int warmQuarters = 8)
    {
        sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        var w = sim.World;
        w.Coef.AusterityStartDebt = new RatioToGdpYear(99);   // 緊縮の逆進フロアを隔離（TaxChainCheck と同じ盤の置き方）
        w.GovDebt = new MoneyStock(0); w.ForeignDebt = new MoneyStock(0); foreach (var rg in w.Regions) foreach (var pp in rg.Pops) pp.BondHoldings = new MoneyStock(0);
        sim.Run(warmQuarters);
        return w;
    }

    private static (double Fill, double Sav, double Size) Mass(World w)
    {
        double fill = 0, sav = 0, size = 0;
        foreach (var p in w.AllPops()) { if (p.Closed || p.IsSoldier || !Politics.IsMassPop(p)) continue; fill += p.NeedFill * p.Size; sav += p.Savings.Value; size += p.Size; }
        return (fill / System.Math.Max(1e-9, size), sav, size);
    }

    // 段 1：実税→可処分所得。同じ盤の 2 本（同じ種・同じ助走）で、片方だけ人頭税を置く（所得税・累進・土地税は 0）。取れた額は請求を超えず、大衆の貯蓄は 3 か月の徴収の半分以上の分だけ細る。
    [Fact]
    public void 段1_人頭税は大衆の貯蓄を削る()
    {
        World Run(double poll, out double claimPerMonth)
        {
            var w = Board(out var sim);
            w.TaxRate = new Share(0); w.ProgressiveTax = 0; w.LandTax = 0; w.Policy.PollTaxTarget = poll; w.PollTax = poll;
            double head = 0; foreach (var p in w.AllPops()) if (!p.IsCriminal && p.IsCommoner) head += p.Size;
            claimPerMonth = w.Coef.PollTaxRate * poll * head;
            sim.Run(1);
            return w;
        }
        var light = Run(0.0, out _); var heavy = Run(0.6, out double claim);
        double paid = heavy.LastTaxPollPerMonth.Value;
        Assert.Equal(0.0, light.LastTaxPollPerMonth.Value);
        Assert.True(paid > 0.3 * claim, $"人頭税が取れていない（月の徴収 {paid:F2}・請求 {claim:F2}）＝税→可処分所得の最初の環が切れている");
        Assert.True(paid <= claim * (1 + 1e-9), $"徴収が請求を超えた（{paid:F2}＞{claim:F2}）");
        double drop = Mass(light).Sav - Mass(heavy).Sav;
        Assert.True(drop >= 0.5 * 3 * paid, $"大衆の貯蓄が 3 か月の徴収の半分も細っていない（差 {drop:F0}・徴収 {paid:F0}/月）＝実税→可処分所得が切れている");
    }

    // 段 3・4：充足→生活苦→不満度。階級の層 1 つに充足の材料（NeedMet・NeedTotal）と参照点（LivingRef）を置き、実コードの NeedFill・Politics.LivingWant・Politics.Discontent を読む。
    //   期待値は係数 WantWeight から手で作る（式の写しではなく、鎖の約束＝参照点より暮らしが悪いほど不満度が高い・良ければ 0・上は 1）。
    [Fact]
    public void 段3と4_充足が参照点より低いほど生活苦が深く不満度が高い()
    {
        var w = Board(out _, 2); var c = w.Coef;
        Pop? pop = null; foreach (var p in w.AllPops()) if (!p.Closed && !p.IsSoldier && Politics.IsMassPop(p)) { pop = p; break; }
        Assert.NotNull(pop);
        double Disc(double met, double total, double refv, out double want, out double fill)
        {
            pop!.NeedMet = met; pop.NeedTotal = total; pop.LivingRef = refv;
            fill = pop.NeedFill; want = Politics.LivingWant(pop);
            return Politics.Discontent(w, c, pop);
        }
        double dLow = Disc(0.1, 1.0, 0.5, out double wantLow, out double fillLow);   // 充足 0.1・参照点 0.5
        double dMid = Disc(0.2, 1.0, 0.5, out double wantMid, out double fillMid);   // 充足 0.2
        double dOk = Disc(0.8, 1.0, 0.5, out double wantOk, out double fillOk);      // 参照点より良い
        double dNone = Disc(0.0, 0.0, 0.5, out double wantNone, out double fillNone);   // 必要が無い層＝充足 1
        Assert.Equal(0.1, fillLow, 12); Assert.Equal(0.2, fillMid, 12);                   // 段 3 の入口：充足＝NeedMet÷NeedTotal
        Assert.Equal(0.4, wantLow, 12); Assert.Equal(0.3, wantMid, 12);                   // 段 3：生活苦＝参照点−充足
        Assert.Equal(-0.3, wantOk, 12);
        Assert.Equal(1.0, fillNone, 12);
        Assert.Equal(0.8 * 0.3, dMid, 12);                                                 // 段 4：不満度＝WantWeight×生活苦（WantWeight 0.8 を係数から読む）
        Assert.Equal(c.WantWeight * 0.3, dMid, 12);
        Assert.True(dLow > dMid, $"生活苦が深いのに不満度が上がらない（{dMid:F4}→{dLow:F4}）");
        Assert.Equal(0.0, dOk);      // 参照点より暮らしが良ければ不満度 0
        Assert.Equal(0.0, dNone);
        Assert.True(wantMid > 0 && dMid > 0, "前提：生活苦が正の盤で不満度が 0");
    }
}
