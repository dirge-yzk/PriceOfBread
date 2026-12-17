using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

// (2018) c291fa 線 A（名簿 340）：再併合と併合で、吸う国の債権のうち自分の外債に向く分を国内の国債の保有へ戻す（分離の振り替えの逆の形）。
// 盤面は試験の中で置く：英・仏の 2 国、英の州 1 を反乱国として建て、外債（GovDebt も同額）と債権を手で置き、未決の借入を 0 にして束に合わせてから
// MultiNationSim.DissolveNation を直に踏む。期待値は吸う前の値と事前登録の式（x1＝C_r×D_p/ΣD・x2＝C_p×D_r/ΣD）から試験の中で作る（エンジンの関数を呼ばない）。
public class SelfClaimReturnTests
{
    private static double Sum(System.Collections.Generic.IEnumerable<World> ws, System.Func<World, double> f) { double s = 0; foreach (var w in ws) s += f(w); return s; }
    private static double Held(World w) { double h = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) h += p.BondHoldings.Value; return h; }

    private sealed record Pre(double SumD, double CR, double CP, double DR, double DP, double Rho, double Pcl, double Pfd, double Pgd, double Rcl, double Rfd, double Rgd, double GapGold, double Scale);

    // 反乱国（rw）を建て、外債と債権を置いて束に合わせる。dX は規模に対する外債の割合、cX は債権の重み（合わせで束の和へ写る）。
    private static (MultiNationSim Sim, World Pw, World Rw, World Fw) Board(double dP, double dR, double dF, double cP, double cR, double cF)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var pw = sim.Nations[0].World; var fw = sim.Nations[1].World;
        pw.PendingRebelRegions = [pw.Regions[1]]; pw.PendingRebelPolity = Polity.Republic;
        sim.StepQuarter();
        Assert.True(sim.Nations.Count == 3, "前提が崩れた：反乱国家が建っていない");
        var rw = sim.Nations[2].World;
        rw.ExchangeRate = pw.FxRate * 0.8;   // 反乱国の通貨は親の 0.8 倍＝換算の取り違えが値で割れる
        double scale = System.Math.Max(1.0, pw.TotalMoney.Value);
        foreach (var (w, d) in new[] { (pw, dP), (rw, dR), (fw, dF) }) { w.ForeignDebt += new MoneyStock(d * scale); w.GovDebt += new MoneyStock(d * scale); }
        pw.ForeignBondClaims = new MoneyStock(cP * scale); rw.ForeignBondClaims = new MoneyStock(cR * scale); fw.ForeignBondClaims = new MoneyStock(cF * scale);
        foreach (var n in sim.Nations) n.World.PendingForeignBorrow = 0;
        CapitalMarket.AlignClaims(sim.Nations);   // 合併は四半期末の合わせと貸し手の口の後＝債権の和＝外債の束（金建て）
        double gotC = Sum(sim.Nations.ConvertAll(n => n.World), w => w.ForeignBondClaims.Value * w.FxRate), gotD = Sum(sim.Nations.ConvertAll(n => n.World), w => w.ForeignDebt.Value * w.FxRate);
        Assert.True(System.Math.Abs(gotC - gotD) <= 1e-9 * gotD, $"前提が崩れた：債権の和 {gotC} ≠ 外債の束 {gotD}");
        foreach (var n in sim.Nations) new BondLedger().Check(n.World);
        return (sim, pw, rw, fw);
    }

    private static Pre Before(MultiNationSim sim, World pw, World rw, bool parentDebtRepudiated)
    {
        var all = sim.Nations.ConvertAll(n => n.World);
        double sumD = Sum(all, w => w.ForeignDebt.Value * w.FxRate);
        double gap = Sum(all, w => (w.ForeignBondClaims.Value - w.ForeignDebt.Value) * w.FxRate);
        return new Pre(sumD, rw.ForeignBondClaims.Value * rw.FxRate, pw.ForeignBondClaims.Value * pw.FxRate, rw.ForeignDebt.Value * rw.FxRate,
            parentDebtRepudiated ? 0 : pw.ForeignDebt.Value * pw.FxRate, rw.FxRate / pw.FxRate,
            pw.ForeignBondClaims.Value, pw.ForeignDebt.Value, pw.GovDebt.Value, rw.ForeignBondClaims.Value, rw.ForeignDebt.Value, rw.GovDebt.Value, gap,
            System.Math.Max(1.0, pw.TotalMoney.Value));
    }

    // 事前登録の式（親の通貨）：y＝(x1＋x2)÷親の為替
    private static double Y(Pre b, bool inherits, World pw) => (b.CR * b.DP / b.SumD + (inherits ? b.CP * b.DR / b.SumD : 0)) / pw.FxRate;

    private static void AssertReturned(MultiNationSim sim, World pw, Pre b, bool inherits, bool parentDebtRepudiated, bool checkWorldGap)
    {
        double y = Y(b, inherits, pw), tol = 1e-9 * b.Scale;
        Assert.True(y > 1e-3 * b.Scale, $"前提が崩れた：戻す額 {y} が小さい（何もしない実装でも通る盤面）");
        // A1 親の債権＝前＋吸われる国の債権×換算−y
        Assert.True(System.Math.Abs(pw.ForeignBondClaims.Value - (b.Pcl + b.Rcl * b.Rho - y)) <= tol, $"A1 親の債権 {pw.ForeignBondClaims.Value} ≠ {b.Pcl + b.Rcl * b.Rho - y}（y＝{y}）");
        // A2 親の外債＝(否認されなければ前)＋(引き継げば吸われる国の外債×換算)−y・GovDebt は y で動かない
        double fdExp = (parentDebtRepudiated ? 0 : b.Pfd) + (inherits ? b.Rfd * b.Rho : 0) - y;
        double gdExp = (parentDebtRepudiated ? 0 : b.Pgd) + (inherits ? b.Rgd * b.Rho : 0);
        Assert.True(System.Math.Abs(pw.ForeignDebt.Value - fdExp) <= tol, $"A2 親の外債 {pw.ForeignDebt.Value} ≠ {fdExp}");
        Assert.True(System.Math.Abs(pw.GovDebt.Value - gdExp) <= tol, $"A2 親の国債 {pw.GovDebt.Value} ≠ {gdExp}（GovDebt は動かさない）");
        Assert.True(pw.ForeignDebt.Value >= -tol, $"親の外債が負 {pw.ForeignDebt.Value}");
        // A3 Σ保有＝GovDebt−ForeignDebt（戻した分は国内の保有）
        Assert.True(System.Math.Abs(Held(pw) - (pw.GovDebt.Value - pw.ForeignDebt.Value)) <= tol, $"A3 Σ保有 {Held(pw)} ≠ GovDebt−ForeignDebt {pw.GovDebt.Value - pw.ForeignDebt.Value}");
        new BondLedger().Check(pw);
        // A4 世界の(債権−外債)の金建ての和は前後で同じ（為替一定・否認で消えた吸われる国の外債の分だけ差が開く）
        if (checkWorldGap)
        {
            double gap1 = Sum(sim.Nations.ConvertAll(n => n.World), w => (w.ForeignBondClaims.Value - w.ForeignDebt.Value) * w.FxRate);
            double repudiated = inherits ? 0 : b.DR;
            Assert.True(System.Math.Abs(gap1 - (b.GapGold + repudiated)) <= 1e-9 * b.SumD, $"A4 世界の(債権−外債) {gap1} ≠ 前 {b.GapGold}＋否認 {repudiated}");
        }
    }

    [Fact]
    public void T1_親が勝つ再併合で吸われる国の債権のうち親の外債に向く分が国内の保有へ戻る()
    {
        var (sim, pw, rw, _) = Board(dP: 0.2, dR: 0, dF: 0.1, cP: 0.1, cR: 0.6, cF: 0.3);
        var b = Before(sim, pw, rw, false);
        sim.DissolveNation(pw.SelfPower!, rw.SelfPower!, 0, 2, rebelWon: false, Polity.Republic, null);
        AssertReturned(sim, pw, b, inherits: false, parentDebtRepudiated: false, checkWorldGap: true);
    }

    [Fact]
    public void T2_反乱の勝ちは吸われる国の外債を引き継ぐので親の債権のうちその外債に向く分も戻る()
    {
        var (sim, pw, rw, _) = Board(dP: 0.2, dR: 0.15, dF: 0.1, cP: 0.4, cR: 0.4, cF: 0.2);
        var b = Before(sim, pw, rw, false);
        Assert.True(b.CP * b.DR / b.SumD > 1e-3 * b.Scale * pw.FxRate, "前提が崩れた：x2 が小さい");
        sim.DissolveNation(pw.SelfPower!, rw.SelfPower!, 0, 2, rebelWon: true, Polity.Republic, null);
        AssertReturned(sim, pw, b, inherits: true, parentDebtRepudiated: false, checkWorldGap: true);
    }

    [Fact]
    public void T3_統一の併合の道でも同じ額が戻る()
    {
        var (sim, pw, rw, _) = Board(dP: 0.2, dR: 0.15, dF: 0.1, cP: 0.4, cR: 0.4, cF: 0.2);
        var b = Before(sim, pw, rw, false);
        sim.DissolveNation(pw.SelfPower!, rw.SelfPower!, 0, 2, rebelWon: true, pw.Polity, peaceful: null, annex: true);
        AssertReturned(sim, pw, b, inherits: true, parentDebtRepudiated: false, checkWorldGap: true);
    }

    [Fact]
    public void T4_急進革命の勝ちで親の国債が否認されたら親の外債に向く分は戻さず外債は負にならない()
    {
        var (sim, pw, rw, _) = Board(dP: 0.2, dR: 0.15, dF: 0.1, cP: 0.4, cR: 0.4, cF: 0.2);
        var b = Before(sim, pw, rw, parentDebtRepudiated: true);
        sim.DissolveNation(pw.SelfPower!, rw.SelfPower!, 0, 2, rebelWon: true, Polity.ProletarianDictatorship, null);
        AssertReturned(sim, pw, b, inherits: true, parentDebtRepudiated: true, checkWorldGap: false);
    }

    [Fact]
    public void T5_次の四半期末の合わせは戻した分を作り直さない()
    {
        var (sim, pw, rw, fw) = Board(dP: 0.2, dR: 0.15, dF: 0.1, cP: 0.4, cR: 0.4, cF: 0.2);
        var b = Before(sim, pw, rw, false);
        sim.DissolveNation(pw.SelfPower!, rw.SelfPower!, 0, 2, rebelWon: true, Polity.Republic, null);
        Assert.True(Y(b, true, pw) > 1e-3 * b.Scale, "前提が崩れた：戻す額が小さい");
        double pc = pw.ForeignBondClaims.Value, fc = fw.ForeignBondClaims.Value, pd = pw.ForeignDebt.Value;
        CapitalMarket.AlignClaims(sim.Nations);
        Assert.True(System.Math.Abs(pw.ForeignBondClaims.Value - pc) <= 1e-9 * System.Math.Max(1.0, pc), $"合わせで親の債権が {pc}→{pw.ForeignBondClaims.Value}（倍率が 1 でない＝戻した分が作り直された／消えた）");
        Assert.True(System.Math.Abs(fw.ForeignBondClaims.Value - fc) <= 1e-9 * System.Math.Max(1.0, fc), $"合わせで仏の債権が {fc}→{fw.ForeignBondClaims.Value}");
        Assert.Equal(pd, pw.ForeignDebt.Value);
    }

    [Fact]
    public void T6_戻す額は投資家の貯蓄の比で配り外債と債権を同じ額下げ国債は動かさない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        double scale = System.Math.Max(1.0, w.TotalMoney.Value), g = 0.05 * scale;
        w.ForeignDebt += new MoneyStock(0.1 * scale); w.GovDebt += new MoneyStock(0.1 * scale); w.ForeignBondClaims += new MoneyStock(0.1 * scale);
        w.ExchangeRate = 1.25;
        double fd0 = w.ForeignDebt.Value, cl0 = w.ForeignBondClaims.Value, gd0 = w.GovDebt.Value, invSav = 0; int inv = 0, non = 0;
        var h0 = new System.Collections.Generic.Dictionary<Pop, double>();
        foreach (var r in w.Regions) foreach (var p in r.Pops) { h0[p] = p.BondHoldings.Value; if (CapitalMarket.IsInvestor(p)) { invSav += System.Math.Max(0, p.Savings.Value); inv++; } else non++; }
        Assert.True(invSav > 0 && inv > 1 && non > 0, $"前提が崩れた：投資家 {inv}・貯蓄 {invSav}・投資家でない層 {non}");
        MultiNationSim.ReturnSelfClaims(w, g);
        double y = g / w.FxRate, tol = 1e-12 * scale;
        Assert.True(System.Math.Abs(w.ForeignDebt.Value - (fd0 - y)) <= tol, "外債が y だけ下がっていない");
        Assert.True(System.Math.Abs(w.ForeignBondClaims.Value - (cl0 - y)) <= tol, "債権が y だけ下がっていない");
        Assert.Equal(gd0, w.GovDebt.Value);
        double sumInc = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                double inc = p.BondHoldings.Value - h0[p]; sumInc += inc;
                double exp = CapitalMarket.IsInvestor(p) ? y * System.Math.Max(0, p.Savings.Value) / invSav : 0;
                Assert.True(System.Math.Abs(inc - exp) <= tol, $"{p.ClassName} の保有の増え {inc} ≠ 貯蓄の比 {exp}");
            }
        Assert.True(System.Math.Abs(sumInc - y) <= tol, $"保有の増えの和 {sumInc} ≠ y {y}");
        MultiNationSim.ReturnSelfClaims(w, 0);   // 0 は何もしない
        Assert.True(System.Math.Abs(w.ForeignDebt.Value - (fd0 - y)) <= tol, "0 で外債が動いた");
    }
}
