using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1970) c282cb 線 B（名簿 338・339）：債権は〈世界の外債の束への持ち分〉。四半期の末の合わせ（CapitalMarket.AlignClaims）が全ての保有国の債権を
/// 同じ倍率で〔Σ(外債−未決の借入)×為替〕へそろえ、貸し手の口（MultiNationSim.SettleForeignBorrows）が未決の借入を貸し手の払った額で付ける。
/// 盤面は試験の中で置く（英仏普・外債以外の国際金融の流れは止めた係数）。突然変異の表は measurements/m1970_20261217_prereg_cb.txt §5。</summary>
public class ForeignClaimsAlignTests
{
    private static readonly string[] Names = ["イギリス", "フランス", "プロイセン"];

    private static MultiNationSim Board(string[] order)
    {
        var coef = new Coefficients { CapitalFlightRatePerQuarter = new RatePerQuarter(0), CapitalDividendRatePerQuarter = new RatePerQuarter(0), CapitalDemandScale = 0, CapitalDomesticFlightRatePerQuarter = new RatePerQuarter(0) };
        var cfg = new NationConfig[order.Length];
        for (int i = 0; i < order.Length; i++) cfg[i] = OpeningFixture.Named(order[i]);
        return new MultiNationSim(cfg, 1789, _ => new NullAgent(), coef) { DiplomacyFrozen = true };
    }

    private static World W(MultiNationSim sim, string[] order, string name) => sim.Nations[System.Array.IndexOf(order, name)].World;

    private static double Gold(MultiNationSim sim, System.Func<World, double> f)
    {
        double s = 0;
        foreach (var n in sim.Nations) s += f(n.World) * n.World.FxRate;
        return s;
    }

    /// <summary>外国から借りた形を置く（Fiscal.Borrow の外国の取り分と同じ 4 つ：国庫へ・国債・外債・未決の借入）。</summary>
    private static void Borrow(World w, double x)
    {
        World.Transfer((null, null), (w, null, null), x, TreasuryCat.Borrow);
        w.GovDebt += new MoneyStock(x); w.ForeignDebt += new MoneyStock(x); w.PendingForeignBorrow += x;
    }

    /// <summary>T1：借入のあった四半期の末に Σ債権×為替＝Σ外債×為替。合わせの直後は Σ(外債−未決)、未決は貸し手の口の後で付き 0 に戻る。
    /// 盤面＝為替 1.0／0.5／0.8・債権と外債の金建ての和がずれた形（為替が動いた後の形）。⚠突然変異 m1（未決を引かない）・m2（自国を外す）で赤。</summary>
    [Fact]
    public void T1_借入のあった四半期の末に債権の和は外債の和にそろう()
    {
        var sim = Board(Names);
        var br = W(sim, Names, "イギリス"); var fr = W(sim, Names, "フランス"); var pr = W(sim, Names, "プロイセン");
        br.ExchangeRate = 1.0; fr.ExchangeRate = 0.5; pr.ExchangeRate = 0.8;
        foreach (var n in sim.Nations) { n.World.ForeignDebt = default; n.World.PendingForeignBorrow = 0; }
        fr.ForeignDebt = new MoneyStock(1000); br.ForeignBondClaims = new MoneyStock(300); fr.ForeignBondClaims = new MoneyStock(200); pr.ForeignBondClaims = new MoneyStock(100);
        double owe = 0.2 * CapitalMarket.InvestorSavings(br);
        Assert.True(owe > 1, $"前提が崩れた：英の投資家の貯蓄が小さい（{CapitalMarket.InvestorSavings(br)}）");
        Borrow(pr, owe / 0.8);   // 普がこの四半期に外国から借りた（未決）
        double clBr0 = br.ForeignBondClaims.Value;
        CapitalMarket.AlignClaims(sim.Nations);
        double after = Gold(sim, w => w.ForeignBondClaims.Value), target = Gold(sim, w => w.ForeignDebt.Value - w.PendingForeignBorrow);
        Assert.True(Math.Abs(after - target) <= 1e-9 * target, $"合わせの直後の債権の和 {after} ≠ Σ(外債−未決) {target}");
        Assert.True(Math.Abs(br.ForeignBondClaims.Value - clBr0) > 1e-6, "前提が崩れた：合わせで英の債権が動かない");
        double clBr1 = br.ForeignBondClaims.Value;
        sim.SettleForeignBorrows();
        foreach (var n in sim.Nations) Assert.Equal(0.0, n.World.PendingForeignBorrow);
        Assert.True(br.ForeignBondClaims.Value - clBr1 > 0.1 * owe, $"未決の借入が貸し手の口で英の債権に付いていない（{clBr1}→{br.ForeignBondClaims.Value}）");
        double gc = Gold(sim, w => w.ForeignBondClaims.Value), gd = Gold(sim, w => w.ForeignDebt.Value);
        Assert.True(Math.Abs(gc - gd) <= 1e-9 * gd, $"四半期の末の債権の和 {gc} ≠ 外債の和 {gd}（金建て）");
    }

    /// <summary>T2：全ての外債が 0 なら債権も 0。外債−未決が 0 以下でも債権は負にならない。全て 0 の盤面で NaN を出さない。
    /// 債権の和が 0 で外債が正の時は、債務国を除く国の投資家が持つ（債務国自身は持たない）。⚠突然変異 m4（合わせを呼ばない）・m5（負の倍率）で赤。</summary>
    [Fact]
    public void T2_外債が無ければ債権も無く負にならない()
    {
        var sim = Board(Names);
        var br = W(sim, Names, "イギリス"); var fr = W(sim, Names, "フランス"); var pr = W(sim, Names, "プロイセン");
        br.ExchangeRate = 1.0; fr.ExchangeRate = 0.5; pr.ExchangeRate = 0.8;
        foreach (var n in sim.Nations) { n.World.ForeignDebt = default; n.World.PendingForeignBorrow = 0; }
        br.ForeignBondClaims = new MoneyStock(300); fr.ForeignBondClaims = new MoneyStock(200); pr.ForeignBondClaims = new MoneyStock(100);
        CapitalMarket.AlignClaims(sim.Nations);
        foreach (var n in sim.Nations) Assert.Equal(0.0, n.World.ForeignBondClaims.Value);
        // 未決が外債を上回る（その四半期の返済が借入を食った形）＝債権は負にならない
        br.ForeignBondClaims = new MoneyStock(300); fr.ForeignBondClaims = new MoneyStock(200);
        fr.ForeignDebt = new MoneyStock(10); fr.PendingForeignBorrow = 100;
        CapitalMarket.AlignClaims(sim.Nations);
        foreach (var n in sim.Nations) Assert.True(n.World.ForeignBondClaims.Value == 0.0, $"債権が {n.World.ForeignBondClaims.Value}（0 のはず）");
        fr.PendingForeignBorrow = 0; fr.ForeignDebt = default;
        // 全て 0：NaN を出さない
        CapitalMarket.AlignClaims(sim.Nations);
        foreach (var n in sim.Nations) Assert.Equal(0.0, n.World.ForeignBondClaims.Value);
        // 債権の和が 0 で外債が正（開幕の形）：債務国（仏）を除く国の投資家の貯蓄の比で持つ
        fr.ForeignDebt = new MoneyStock(1000);
        CapitalMarket.AlignClaims(sim.Nations);
        Assert.Equal(0.0, fr.ForeignBondClaims.Value);
        double sB = CapitalMarket.InvestorSavings(br) * br.FxRate, sP = CapitalMarket.InvestorSavings(pr) * pr.FxRate;
        Assert.True(sB > 0 && sP > 0, "前提が崩れた：英か普の投資家の貯蓄が 0");
        Assert.True(Math.Abs(br.ForeignBondClaims.Value * 1.0 + pr.ForeignBondClaims.Value * 0.8 - 500.0) <= 1e-9 * 500.0, "債権の和が仏の外債（金建て 500）にならない");
        Assert.True(Math.Abs(br.ForeignBondClaims.Value * 1.0 / (pr.ForeignBondClaims.Value * 0.8) - sB / sP) <= 1e-9 * (sB / sP), "英と普の債権が投資家の貯蓄の比でない");
    }

    /// <summary>T3：国の並びの 6 通り（英仏普）で、合わせと貸し手の口の後の国ごとの債権が同じ。各国が借り手（未決の借入）で、他の 2 国が貸し手。
    /// 借入は貸し手の貯蓄の 3 割の桁（前の借り手の引き落としが次の借り手の貸し手の比を変えうる大きさ）。⚠突然変異 m3（貸し手の余力を借り手ごとに読み直す）で赤。</summary>
    [Fact]
    public void T3_国の並びの6通りで各国の債権が同じ()
    {
        string[][] orders =
        [
            ["イギリス", "フランス", "プロイセン"], ["イギリス", "プロイセン", "フランス"], ["フランス", "イギリス", "プロイセン"],
            ["フランス", "プロイセン", "イギリス"], ["プロイセン", "イギリス", "フランス"], ["プロイセン", "フランス", "イギリス"],
        ];
        var fx = new Dictionary<string, double> { ["イギリス"] = 1.0, ["フランス"] = 0.5, ["プロイセン"] = 0.8 };
        var claims0 = new Dictionary<string, double> { ["イギリス"] = 300, ["フランス"] = 200, ["プロイセン"] = 100 };
        var debt0 = new Dictionary<string, double> { ["イギリス"] = 150, ["フランス"] = 500, ["プロイセン"] = 200 };
        Dictionary<string, double>? first = null;
        foreach (var order in orders)
        {
            var sim = Board(order);
            foreach (var name in order)
            {
                var w = W(sim, order, name);
                w.ExchangeRate = fx[name]; w.ForeignDebt = new MoneyStock(debt0[name]); w.PendingForeignBorrow = 0; w.ForeignBondClaims = new MoneyStock(claims0[name]);
            }
            double sMin = double.MaxValue;
            foreach (var name in order) sMin = Math.Min(sMin, CapitalMarket.InvestorSavings(W(sim, order, name)) * fx[name]);
            Assert.True(sMin > 1, "前提が崩れた：投資家の貯蓄が 0 の国がある");
            foreach (var name in order) Borrow(W(sim, order, name), 0.3 * sMin / fx[name]);   // 金建てで同じ額をどの国も借りた
            CapitalMarket.AlignClaims(sim.Nations);
            var mid = new Dictionary<string, double>();
            foreach (var name in order) mid[name] = W(sim, order, name).ForeignBondClaims.Value;
            sim.SettleForeignBorrows();
            var got = new Dictionary<string, double>(); double gain = 0;
            foreach (var name in order) { got[name] = W(sim, order, name).ForeignBondClaims.Value; gain += (got[name] - mid[name]) * fx[name]; }
            Assert.True(gain > 0.5 * 3 * 0.3 * sMin, $"前提が崩れた：貸し手の払いが借入の半分に届かない（{gain}）");
            if (first is null) { first = got; continue; }
            foreach (var name in Names)
                Assert.True(Math.Abs(got[name] - first[name]) <= 1e-12 * first[name], $"並び {string.Join("・", order)} で {name} の債権 {got[name]} ≠ {first[name]}");
        }
    }

    /// <summary>T4（(1998) c287dt）：全ての外債が 0 になった次の期以降も債権は 0 のまま戻らない。T2 は合わせの口を 1 度呼んで 0 を見るだけで、月を進めた次の四半期に戻る道（新しい借入・配り直し）を見ない。
    /// 盤面＝外債・未決の借入を 0・債権だけ正（古い債権が残った形）に置き、外国の借入を止めて（ForeignBondCapacity＝0）四半期を 2 回進める。債権の書き手は全て止めてある＝外国の借入（ForeignBondCapacity＝0）・移民の国債の持ち分（BondHoldings と GovDebt を 0）・外交（凍結）・資本の逃避と配当（係数 0）。
    /// 動く書き手は四半期の末の合わせ（CapitalMarket.AlignClaims）だけ＝この試験は合わせの口の呼びを消すと赤（債権が 100 のまま残る）。第三国の保全は〈和では満たすが持ち手ごとは相手つきの帳簿（台帳 A063）まで満たさない〉＝この試験は和（全て 0）だけを見る。
    /// ⚠突然変異 m6（外債の和が 0 の時に合わせの口が早く戻って債権を 0 にしない）で赤。1 期目だけ見る写しでは m7（次の期に債権を足す）が見えない＝2 期目も数える。</summary>
    [Fact]
    public void T4_外債が全て0になった次の期も債権は戻らない()
    {
        var sim = Board(Names);
        sim.Coef.ForeignBondCapacity = new Share(0);
        foreach (var n in sim.Nations) { n.World.Coef.ForeignBondCapacity = new Share(0); n.World.ForeignDebt = default; n.World.PendingForeignBorrow = 0; n.World.ForeignBondClaims = new MoneyStock(100); }
        // 国債の持ち分を持つ移民が国境を越えると外債が増える（MoveAbroad→BookForeignDebt）＝この書き手は T4 の対象外なので、持ち分と国債の元本を 0 に置いて止める（保有台帳の和＝国内元本を保つ）。
        foreach (var n in sim.Nations) { foreach (var r in n.World.Regions) foreach (var p in r.Pops) p.BondHoldings = default; n.World.GovDebt = default; }
        int checkedQuarters = 0;
        for (int q = 0; q < 2; q++)
        {
            sim.StepQuarter();
            foreach (var n in sim.Nations)
            {
                Assert.True(n.World.ForeignDebt.Value == 0.0, $"{q + 1} 期目：外債が {n.World.ForeignDebt.Value} に戻った（0 のはず）");
                Assert.True(n.World.ForeignBondClaims.Value == 0.0, $"{q + 1} 期目：債権が {n.World.ForeignBondClaims.Value} に戻った（0 のはず）");
            }
            checkedQuarters++;
        }
        Assert.Equal(2, checkedQuarters);
    }
}
