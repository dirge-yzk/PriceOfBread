using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>国内の資本の逃避（CapitalMarket.Step）は国の並びに依らない：どの国の逃避・引き揚げ・配当も四半期の頭の自分の値だけで決まり、
/// 逃げた金は全ての国の番が済んでから配る。期待値は盤面に置いた数から手で作る（エンジンの口を呼ばない。信用だけは Step が書いた値を読む）。
/// 盤面＝英仏普の 3 国とも不信 1・為替 1.0／0.5／0.8・外資の残高あり。新規の流れと外債の利子は止める。
/// 突然変異：配る輪を国の輪の中へ戻す／全て配ってから引き揚げと配当を決める、のどちらも赤（後の形は並びに依らないので、手の数だけが見分ける）。</summary>
public class CapitalFlightOrderTests
{
    private static readonly string[] Names = ["イギリス", "フランス", "プロイセン"];
    private static readonly double[] Fx = [1.0, 0.5, 0.8], FciShare = [0.2, 0.5, 0.3];

    private static double Savings(World w)
    {
        double s = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (!p.IsSoldier && p.IsModernElite) s += Math.Max(0, p.Savings.Value);
        return s;
    }

    [Theory]
    [InlineData(0, 1, 2)]
    [InlineData(0, 2, 1)]
    [InlineData(1, 0, 2)]
    [InlineData(1, 2, 0)]
    [InlineData(2, 0, 1)]
    [InlineData(2, 1, 0)]
    public void 逃避と引き揚げと配当は国の並びに依らず頭の値の手の数と同じ(int a, int b, int c)
    {
        int[] order = [a, b, c];
        const double DomRate = 0.05, FlightRate = 0.15, DivRate = 0.02;
        var coef = new Coefficients
        {
            CapitalDomesticFlightRatePerQuarter = new RatePerQuarter(DomRate), CapitalFlightRatePerQuarter = new RatePerQuarter(FlightRate),
            CapitalDividendRatePerQuarter = new RatePerQuarter(DivRate), CapitalDividendFromHostRent = 0, CapitalDemandScale = 0,
        };
        var cfg = new NationConfig[3];
        for (int k = 0; k < 3; k++) cfg[k] = OpeningFixture.Named(Names[order[k]]);
        var sim = new MultiNationSim(cfg, 1789, _ => new NullAgent(), coef) { DiplomacyFrozen = true };
        var w = new World[3];
        for (int k = 0; k < 3; k++) w[order[k]] = sim.Nations[k].World;

        double[] sav = new double[3], fci = new double[3], gdp = new double[3];
        for (int i = 0; i < 3; i++)
        {
            w[i].ExchangeRate = Fx[i];
            gdp[i] = w[i].NominalGdpPerMonth.Value; sav[i] = Savings(w[i]); fci[i] = FciShare[i] * sav[i];
            Assert.True(gdp[i] > 0 && sav[i] > 1, $"前提が崩れた：{Names[i]} の名目 GDP {gdp[i]}・投資家の貯蓄 {sav[i]}");
            w[i].CumulativeDevaluation = gdp[i] * 10.0;   // 不信＝1（値域の端）
            w[i].ForeignCapitalIn = new MoneyStock(fci[i]); w[i].ForeignIntPaidThisQuarter = 0;
        }
        double abroad0 = 0; for (int i = 0; i < 3; i++) abroad0 += fci[i] * Fx[i];
        for (int i = 0; i < 3; i++) w[i].CapitalAbroad = new MoneyStock(abroad0 / 3 / Fx[i]);   // 外資の残高の和と同じ額を 3 国が等しく持つ（金建て）

        CapitalMarket.Step(sim.Nations, coef);

        // 手の数：全て四半期の頭の値から
        double[] cred = new double[3], dom = new double[3], back = new double[3], div = new double[3], inflow = new double[3], abroad = new double[3];
        double backGold = 0, divGold = 0, abroadGold = 0;
        for (int i = 0; i < 3; i++)
        {
            cred[i] = w[i].CreditRating;
            Assert.True(cred[i] > 0 && cred[i] < 0.95, $"前提が崩れた：{Names[i]} の信用 {cred[i]}（1 に近いと引き揚げが立たない）");
            dom[i] = DomRate * sav[i];
            back[i] = FlightRate * (1 - cred[i]) * fci[i];
            div[i] = DivRate * (fci[i] - back[i]);
            Assert.True(dom[i] + back[i] + div[i] < sav[i], "前提が崩れた：貯蓄が足りない");
            backGold += back[i] * Fx[i]; divGold += div[i] * Fx[i];
            abroad[i] = abroad0 / 3 / Fx[i] + dom[i]; abroadGold += abroad[i] * Fx[i];
        }
        for (int i = 0; i < 3; i++)
        {
            double weights = 0;
            for (int h = 0; h < 3; h++) if (h != i) weights += cred[h] * gdp[h] * Fx[h];
            for (int h = 0; h < 3; h++) if (h != i) inflow[h] += dom[i] * Fx[i] * (cred[h] * gdp[h] * Fx[h] / weights) / Fx[h];
        }
        for (int i = 0; i < 3; i++)
        {
            double share = abroad[i] * Fx[i] / abroadGold;
            Near(fci[i] - back[i] + inflow[i], w[i].ForeignCapitalIn.Value, $"{Names[i]} の外資の残高");
            Near(abroad[i] - backGold * share / Fx[i], w[i].CapitalAbroad.Value, $"{Names[i]} の対外資産");
            Near(sav[i] - dom[i] - back[i] - div[i] + inflow[i] + (backGold + divGold) * share / Fx[i], Savings(w[i]), $"{Names[i]} の投資家の貯蓄");
        }
    }

    private static void Near(double expect, double actual, string what)
        => Assert.True(Math.Abs(expect - actual) <= 1e-9 * Math.Abs(expect), $"{what}：手の数 {expect:R}・実際 {actual:R}");
}
