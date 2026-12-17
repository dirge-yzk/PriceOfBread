using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(1990) c286pb 植民地の不在地主の産地の再点火の注文（事前登録 measurements/m1990_20261217_prereg_pb.txt の P1〜P5）。
/// 規則：不在地主の産地（Colonial.AbsenteeRgo・首都の投資家が居る州）の注文の充足＝min(1, 首都の投資家の持ち高÷州の不在地主の注文の和)・在地の持ち主の予算は通さない・
/// 請求は在地の口座の支払いに載せず、④で持ち主へ払う地代と送る正味から引く（正味が負なら Colonial.RemitAbsenteeRent が首都の投資家から埋める）。
/// 請求の額は売り手の側（首都の投資家と在地の持ち主の外の全ての層の貯蓄の増え）で読む＝エンジンの作業配列も在地の支払いの欄も読まない。
/// 盤面は試験の中で置く：英とスペイン（種 83）のスペインのペルー州（銀の産地）で、不在地主の産地の産出を 0・作りたい量を正にし、在地の資本家の貯蓄を 0 にする。
/// 期待は規則の式から手で決める（エンジンの作業配列を読まない）。突然変異の表は measurements/m1990_20261217/mutation_pb.txt。</summary>
public class AbsenteeReignitionTests
{
    private readonly ITestOutputHelper _out;
    public AbsenteeReignitionTests(ITestOutputHelper o) { _out = o; }

    private sealed record Board(World W, Region Col, Pop Local, Pop Inv, List<Producer> Abs);

    /// <summary>ペルー州の不在地主の産地を止める（産出 0・作りたい量 <paramref name="want"/>）。在地の資本家の貯蓄は 0・首都の投資家の貯蓄は <paramref name="capSavings"/>。</summary>
    private static Board Peru(double capSavings, double want = 50.0)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[1].World;
        var col = w.Regions.First(r => r.Name == "ペルー");
        Assert.Equal(RegionTier.Colonial, col.Tier);
        var abs = col.Producers.Where(p => Colonial.AbsenteeRgo(col, p)).ToList();
        Assert.True(abs.Count >= 1, "前提が崩れた：ペルー州に不在地主の産地が無い");
        Assert.Contains(abs, p => p.GoodId == Catalog.SilverId);
        int oi = abs[0].OwnerPopIndex;
        Assert.All(abs, p => Assert.Equal(oi, p.OwnerPopIndex));
        foreach (var p in abs)
        {   // 採算を正に置く（値段＝単位費用の 3 倍）＝作りたい量が月の頭で 0 に書き直されない
            p.Output = 0; p.DesiredOutput = want; p.LastInputFill = 0;   // 錠の形＝先月の投入の充足 0（産出の目標 0）・採算は正（作りたい量が正）
            double mc = EconomyStep.MineralSelfCost(p, col, w.Coef, w) + EconomyStep.InputCostPerUnit(p, col, col, w.Coef);
            Assert.True(mc > 0, "前提が崩れた：単位費用が正でない");
            col.Markets[p.GoodId].Price = Math.Max(col.Markets[p.GoodId].Price, 3 * mc);
        }
        foreach (var p in abs)
            foreach (var inp in p.Inputs) col.Markets[inp.GoodId].Stock = Math.Max(col.Markets[inp.GoodId].Stock, 1e6);
        var local = col.Pops[oi];
        local.SetSavings(0);
        var inv = w.Region.Pops[w.Region.InvestorPopIndex];
        Assert.False(ReferenceEquals(inv, local));
        inv.SetSavings(capSavings);
        return new Board(w, col, local, inv, abs);
    }

    /// <summary>売り手の受け取りの和の丸めの床（全ての層の貯蓄の和の差＝1e-13 の桁の雑音が出る・請求は 243 の桁）。</summary>
    private const double Noise = 1e-6;

    private static double AbsRent(Board b) { double r = 0; foreach (var p in b.Abs) r += p.LastRevenue - p.LastCost; return r; }

    /// <summary>1 か月を回し、売り手の側の受け取り（首都の投資家と在地の持ち主の外の全ての層の貯蓄の増えの和）と、国のお金の和（全ての層の貯蓄＋国庫）の増減を返す。</summary>
    private static (double Receipt, double DMoney, double DInv, double DLocal) RunMonth(Board b)
    {
        var others = b.W.AllPops().Where(p => !ReferenceEquals(p, b.Inv) && !ReferenceEquals(p, b.Local)).ToList();
        var s0 = others.Select(p => p.Savings.Value).ToArray();
        double i0 = b.Inv.Savings.Value, l0 = b.Local.Savings.Value, m0 = b.W.TotalMoney.Value + b.W.Treasury.Value;
        EconomyStep.Run(b.Col, b.W.Coef, 1.0, b.W.Bank, b.W);
        double rec = 0; for (int k = 0; k < others.Count; k++) rec += others[k].Savings.Value - s0[k];
        return (rec, b.W.TotalMoney.Value + b.W.Treasury.Value - m0, b.Inv.Savings.Value - i0, b.Local.Savings.Value - l0);
    }

    /// <summary>P1：在地の持ち主の予算が 0 でも、首都の投資家が払えるなら止まった不在地主の産地の注文が払われる（売り手の側の受け取りが正・在地の支払いの欄には載らない）。
    /// 対照（同じ盤面で首都の投資家の持ち高 0）は払われない。⚠突然変異 m3（B′ を外す＝在地の予算を通す旧の規則）で赤。</summary>
    [Fact]
    public void P1_在地の予算が0でも首都の投資家が払えるなら注文は払われる()
    {
        var rich = Peru(1e6);
        var r1 = RunMonth(rich);
        var none = Peru(0);
        var r0 = RunMonth(none);
        _out.WriteLine($"受け取り（持ち高 1e6）={r1.Receipt:G6}・受け取り（持ち高 0）={r0.Receipt:G6}・在地の払い {rich.Local.PaidPerMonth.Value:G6}・不在地主の産地 {rich.Abs.Count}・作りたい量 "
            + string.Join(",", rich.Abs.Select(p => $"{Catalog.Goods[p.GoodId].Name}:{p.DesiredOutput:G4}/{p.Output:G4}")));
        Assert.True(r1.Receipt > Noise, $"首都の投資家が払えるのに注文が払われない（売り手の受け取り {r1.Receipt:G6}）");
        Assert.Equal(0.0, rich.Local.PaidPerMonth.Value);
        Assert.True(Math.Abs(r0.Receipt) < Noise, $"首都の投資家の持ち高 0 なのに売り手が受け取った（{r0.Receipt:G6}）");
    }

    /// <summary>P2＋P3：払った請求の額だけ首都の投資家へ着く正味が減り（首都の投資家の増減＝不在地主の地代−請求）、在地の口座は素通しで増減 0（負に残らない）。
    /// ペルー州は産出 0 で地代がほぼ 0＝正味は負＝首都の投資家が既にある送金の道で埋める（湧かない＝首都の投資家の減りと請求−地代が同じ額）。
    /// 在地の持ち主の所得・支払い・地代の欄は請求の分だけ膨らまない（盤面の地代 0＝旧の止まった形と同じ 0）。国のお金の和は増減 0（湧かない）。
    /// ⚠突然変異 m1（正味から引かない）と m5（請求を在地の支払いに載せる前の形）で赤。</summary>
    [Fact]
    public void P2_P3_請求は送る正味から引かれ在地の口座は素通しで首都の投資家が埋める()
    {
        var b = Peru(1e6);   // 持ち高は注文（約 243）より厚く・貯蓄の桁を小さく（1e9 の桁は丸めが 1e-7）
        var (bill, dm, di, dl) = RunMonth(b);
        double rent = AbsRent(b);
        _out.WriteLine($"請求（売り手の受け取り）={bill:G6}・地代={rent:G6}・首都の投資家の増減={di:G6}・在地の増減={dl:G6}・お金の和の増減={dm:G6}・在地の所得 {b.Local.EarnedPerMonth.Value:G6}・支払い {b.Local.PaidPerMonth.Value:G6}・地代 {b.Local.LandRentPerMonth.Value:G6}");
        Assert.True(bill > Noise, $"前提が崩れた：請求が立たない（{bill:G6}）");
        Assert.True(rent - bill < 0, $"前提が崩れた：正味が負でない（地代 {rent:G6}・請求 {bill:G6}）");
        Assert.Equal(0.0, dm, 6);
        Assert.Equal(rent - bill, di, 6);
        Assert.Equal(0.0, dl, 6);
        Assert.Equal(0.0, b.Local.EarnedPerMonth.Value, 9);
        Assert.Equal(0.0, b.Local.PaidPerMonth.Value, 9);
        Assert.Equal(0.0, b.Local.LandRentPerMonth.Value, 9);
        Assert.True(b.Local.Savings.Value >= 0, $"在地の口座が負に残った（{b.Local.Savings.Value:G6}）");
    }

    /// <summary>P4：不在地主でない作り手の充足は旧と同じ（持ち主の予算で決まる）。本国の州（植民地格でない＝不在地主の区分が立たない）で、止めた工場の持ち主の予算を 0 にすると請求 0・
    /// 予算を厚くすると請求が正（旧の規則の式 min(1, 予算÷注文) のまま）。⚠突然変異「不在地主でない作り手も首都の投資家で払う」で赤。</summary>
    [Fact]
    public void P4_不在地主でない作り手は持ち主の予算のまま()
    {
        foreach (double ownerSavings in new[] { 0.0, 1e9 })
        {
            var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
            var w = sim.Nations[1].World;
            var r = w.Regions.First(x => x.Tier != RegionTier.Colonial && !ReferenceEquals(x, w.Region)
                && x.Producers.Any(p => !p.IsRgo && p.OwnerPopIndex >= 0 && p.Inputs.Any(i => i.QtyPerOutput > 0)));
            var owner = r.Pops[r.Producers.First(p => !p.IsRgo && p.OwnerPopIndex >= 0 && p.Inputs.Any(i => i.QtyPerOutput > 0)).OwnerPopIndex];
            var mine = r.Producers.Where(p => p.OwnerPopIndex >= 0 && ReferenceEquals(r.Pops[p.OwnerPopIndex], owner) && !p.Bankrupt).ToList();
            foreach (var p in mine)
            {   // ペルーの盤面と同じ錠の形（産出 0・先月の投入の充足 0・採算正）＝注文が立つ
                p.Output = 0; p.DesiredOutput = Math.Max(p.DesiredOutput, 10.0); p.LastInputFill = 0;
                double mc = EconomyStep.MineralSelfCost(p, r, w.Coef, w) + EconomyStep.InputCostPerUnit(p, r, r, w.Coef);
                if (mc > 0) r.Markets[p.GoodId].Price = Math.Max(r.Markets[p.GoodId].Price, 3 * mc);
                foreach (var inp in p.Inputs) r.Markets[inp.GoodId].Stock = Math.Max(r.Markets[inp.GoodId].Stock, 1e6);
            }
            owner.SetSavings(ownerSavings);
            var inv = w.Region.Pops[w.Region.InvestorPopIndex];
            inv.SetSavings(1e12);   // 首都の投資家が厚くても、不在地主でない作り手の注文は持ち主の予算だけで決まる
            double i0 = inv.Savings.Value;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            int ordered = mine.Count(p => p.Output == 0 && p.DesiredOutput > 0);
            _out.WriteLine($"{r.Name}：持ち主の貯蓄 {ownerSavings:G3}・持ち主の払い {owner.PaidPerMonth.Value:G6}・注文の立つ作り手 {ordered}");
            Assert.True(ordered >= 1, "前提が崩れた：注文の立つ作り手が無い");
            if (ownerSavings == 0) Assert.Equal(0.0, owner.PaidPerMonth.Value);
            else Assert.True(owner.PaidPerMonth.Value > 0, "持ち主の予算が厚いのに止めた工場の注文が払われない");
            Assert.Equal(i0, inv.Savings.Value);
        }
    }

    /// <summary>P5：充足は首都の投資家の持ち高に連続（0 から 1 へ跳ばない）。持ち高を満額の請求の 1/4 にすると、請求は持ち高以下で正・満額の請求より小さい
    /// （規則＝請求≦充足×注文＝持ち高）。持ち高 0 の極限で請求 0。⚠突然変異 m2（充足を常に 1）で赤。</summary>
    [Fact]
    public void P5_充足は首都の投資家の持ち高に連続()
    {
        var full = Peru(1e6);
        double billFull = RunMonth(full).Receipt;
        Assert.True(billFull > Noise, "前提が崩れた：満額の請求が立たない");
        double held = billFull / 4;
        var part = Peru(held);
        double billPart = RunMonth(part).Receipt;
        _out.WriteLine($"満額の請求={billFull:G6}・持ち高 {held:G6} の請求={billPart:G6}・首都の投資家の残り={part.Inv.Savings.Value:G6}");
        Assert.True(billPart > Noise, $"持ち高が正なのに請求が 0（{billPart:G6}）＝連続でない");
        Assert.True(billPart <= held * (1 + 1e-9), $"請求 {billPart:G6} が首都の投資家の持ち高 {held:G6} を超えた＝払えない注文を作った");
        Assert.True(billPart < billFull, "持ち高が満額の 1/4 なのに請求が満額＝充足が持ち高に連続でない");
        Assert.True(part.Local.Savings.Value >= -1e-9, $"在地の口座が負に残った（{part.Local.Savings.Value:G6}）");
    }
}
