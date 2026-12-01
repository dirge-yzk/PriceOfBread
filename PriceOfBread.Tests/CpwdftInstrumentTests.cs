using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1517) c168g6：計器 cpwdft_s の〈旧の規則の額〉の列 woOldIndex の番人（突然変異 μ6＝写しの額を 0 に固定、で緑だった穴）。
/// 盤面は CapitalCouponWriteDownTests と同じ（英仏・仏が受け皿・為替 1・逃避 0・利札だけ・外資の負債＝仏の投資家の貯蓄の 100 倍・率 0.02）。
/// 期待は試験が置いた数から作る：請求＝0.02×F・払い＝仏の投資家の貯蓄の減り・旧の規則の額＝請求−払い（計器の式もエンジンの局所の値も読まない）。</summary>
[Collection("Instruments")]
public class CpwdftInstrumentTests
{
    [Fact]
    public void 利札の落としの行は旧の規則の額と台帳の差を書く()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_cpwdft_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var coef = new Coefficients
        {
            CapitalDividendRatePerQuarter = new RatePerQuarter(0.02),
            CapitalFlightRatePerQuarter = new RatePerQuarter(0), CapitalDemandScale = 0,
            CapitalDomesticFlightRatePerQuarter = new RatePerQuarter(0),
        };
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789, _ => new NullAgent(), coef) { DiplomacyFrozen = true };
        double f, paid; string france;
        try
        {
            CapitalMarket.Step(sim.Nations, coef);   // 開始盤面の繰上げを 1 回
            Instruments.Quarter(sim, 1789UL, 0);
            var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
            france = Instruments.NameOf(fr);
            uk.ExchangeRate = 1.0; fr.ExchangeRate = 1.0;
            foreach (var w in new[] { uk, fr }) { w.Coef.CapitalFlightRatePerQuarter = new RatePerQuarter(0); w.Coef.CapitalDividendRatePerQuarter = new RatePerQuarter(0.02); }   // 計器の写しは国の係数を読む（World.Coef は国ごと）
            foreach (var w in new[] { uk, fr }) { w.ForeignIntPaidThisQuarter = 0; w.ForeignCapitalIn = default; w.CapitalAbroad = default; }
            double s = CapitalMarket.InvestorSavings(fr);
            Assert.True(s > 0, "前提が崩れた：仏の投資家の貯蓄が 0");
            f = 100.0 * s;
            fr.ForeignCapitalIn = new MoneyStock(f); uk.CapitalAbroad = new MoneyStock(f);
            CapitalMarket.Step(sim.Nations, coef);
            paid = s - CapitalMarket.InvestorSavings(fr);
            Instruments.Quarter(sim, 1789UL, 1);
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        try
        {
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "cpwdft_s1789.tsv"));
            var h = lines[0].Split('\t');
            int Ix(string c) { int i = Array.IndexOf(h, c); Assert.True(i >= 0, "列が無い " + c); return i; }
            double V(string[] c, string col) => double.Parse(c[Ix(col)], System.Globalization.CultureInfo.InvariantCulture);
            var rows = lines.Skip(1).Select(l => l.Split('\t')).Where(c => c[Ix("quarter")] == "1" && c[Ix("nation")] == france).ToList();
            Assert.Single(rows);
            var r = rows[0];
            double claim = 0.02 * f, unpaid = claim - paid;
            Assert.True(paid > 0 && unpaid > 0.25 * claim, $"前提が崩れた：払い {paid}・未払い {unpaid}（請求 {claim}）");
            Assert.True(Math.Abs(V(r, "woOldIndex") - unpaid) <= 1e-9 * claim, $"旧の規則の額の列 {V(r, "woOldIndex")} ≠ 手の未払い {unpaid}");
            Assert.True(Math.Abs(V(r, "woLedgerIndex") - unpaid) <= 1e-9 * claim, $"台帳の差の列 {V(r, "woLedgerIndex")} ≠ 手の未払い {unpaid}");
            Assert.Equal(0.0, V(r, "flightOldIndex"));
            Assert.Equal(f, V(r, "fciAtCoupon"));
            Assert.Equal("0", r[Ix("absorbedCoupon")]);
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
