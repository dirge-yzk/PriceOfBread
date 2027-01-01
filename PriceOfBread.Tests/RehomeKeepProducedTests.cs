using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2057) c302tx：州が移る時（Territory.Rehome）に市場の月の帳（作った分・売れた量・輸入・輸出・不足・世帯の買い・前の在庫）を 0 に戻さない。帳は移す前に閉じている。
/// 試験の形は (2052) c301tr（作った分だけ残す形・保留）から写した。事前登録 measurements/m2057_20261219_prereg_tx.txt [5]。門 1＝盤 2（探り root1218 t1_probe3b の R4_Rehome を、探りの旗と試験の口の無い形へ写した物）・門 2＝本番の世界で持ち主を変えずに Rehome だけを呼ぶ。
/// 旧の 0 戻しに戻す突然変異（μ1）で門 1a（家具 +519.65%）と門 2 が赤・前の在庫＝在庫だけを書く突然変異（μ2）で門 1b（帳）が赤・作った分だけ残す形（μ3）と作った分と輸出を残す形（μ4）で門 2 が赤。</summary>
public class RehomeKeepProducedTests
{
    private const int Y = Catalog.FurnitureId, L = Catalog.LaborId, COAL = Catalog.CoalId, E = Catalog.ElectricityId;

    private static Good Gd(int id)
    {
        var d = Catalog.Goods[id];
        return new Good { Id = id, Name = d.Name, Tier = d.Tier, BaseNeed = d.BaseNeed, RefPrice = 1.0, Elasticity = d.Elasticity, WearRatePerMonth = d.WearRatePerMonth, NonTradeable = d.NonTradeable, Nutrition = d.Nutrition > 0 ? d.Nutrition : 0, GrainChain = d.GrainChain };
    }
    private static Market[] Markets()
    {
        int n = Catalog.Goods.Length;
        var m = new Market[n];
        for (int i = 0; i < n; i++) m[i] = new Market { Price = 1.0, Stock = 0, TargetStock = 1 };
        return m;
    }
    private static Pop Worker() => new() { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 1000, Savings = new MoneyStock(1e6) };
    private static Pop Capi(string nm) => new() { ClassId = 3, ClassName = nm, IsUrban = true, Size = 20, Savings = new MoneyStock(1e6) };
    private static Pop Peas() => new() { ClassId = 1, ClassName = "農民", IsUrban = false, Size = 100, Savings = new MoneyStock(1e5) };

    /// <summary>盤 2：石炭→電力→家具の鎖と労働（州 1 つ・交易と国なし）。</summary>
    private static (Region R, Coefficients C) Board2()
    {
        const double cProd = 0.04, eProd = 1.0, zProd = 0.5;
        var mk = Markets(); mk[Y].Price = 10.0; mk[E].Price = 3.0;
        var pl = new Producer { GoodId = L, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default };
        var pc = new Producer { GoodId = COAL, Productivity = cProd, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 100 * cProd };
        var pe = new Producer { GoodId = E, Productivity = eProd, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 20 * eProd * 0.5, Inputs = [new Input(COAL, 0.42), new Input(L, 0.5)] };
        var pz = new Producer { GoodId = Y, Productivity = zProd, MarginalCost = 0.1, LaborPopIndex = 3, OwnerPopIndex = 3, RentShare = default, Output = 20 * zProd * 0.5, Inputs = [new Input(E, 0.5)] };
        var r = new Region { Discovered = Enumerable.Repeat(true, 4096).ToArray(), Id = 0, Name = "盤2", Goods = [Gd(COAL), Gd(E), Gd(Y), Gd(L)], Pops = [Worker(), Capi("資本家"), Peas(), Capi("資本家2")], Producers = [pl, pc, pe, pz], Markets = mk };
        return (r, new Coefficients());
    }
    private static double GoodsErr(Region r)
    {
        double e = 0;
        foreach (var g in r.Goods) { var m = r.Markets[g.Id]; e = Math.Max(e, Math.Abs(m.Stock - (m.PrevStock + m.LastProduced + m.LastImport - m.LastSold - m.LastExport))); }
        return e;
    }
    private static void Price(Region r, Coefficients c) { MarketFlow.StepDay(r, c, 30); MarketFlow.StepGoods(r, c, 30); }

    [Fact]
    public void 門1_盤で移した州の値段は移さない州と同じで帳は閉じる()
    {
        var a = Board2(); var b = Board2(); var o = Board2();
        for (int t = 0; t < 120; t++) { foreach (var x in new[] { a, b, o }) { EconomyStep.Run(x.R, x.C); Price(x.R, x.C); } }
        foreach (var x in new[] { a, b, o }) EconomyStep.Run(x.R, x.C);
        Assert.True(a.R.Markets[Y].LastProduced > 1e-6 && a.R.Markets[E].LastProduced > 1e-6, $"前提が崩れた：家具か電力がその月に作られていない（家具 {a.R.Markets[Y].LastProduced:G6}・電力 {a.R.Markets[E].LastProduced:G6}）");
        Territory.Rehome(a.R, Territory.Rehoming.Ceded);
        // 門 1c の対照：旧の 0 戻しを試験が手で書いて当てる（エンジンの関数を呼ばない）
        foreach (var m in o.R.Markets) { m.PrevStock = m.Stock; m.LastProduced = m.LastSold = m.LastImport = m.LastExport = m.LastShortage = 0; m.PopBought = null; }
        Assert.True(GoodsErr(a.R) <= 1e-12, $"門 1b：移した直後の財の帳の差 {GoodsErr(a.R):G6}");
        foreach (var g in a.R.Goods) Assert.True(a.R.Markets[g.Id].Stock >= 0, $"本当の在庫が負：{g.Name} {a.R.Markets[g.Id].Stock:G6}");
        double py0 = b.R.Markets[Y].Price;
        Price(a.R, a.C); Price(b.R, b.C); Price(o.R, o.C);
        Assert.True(o.R.Markets[Y].Price / py0 - 1 > 5.0, $"門 1c（対照）：旧の 0 戻しで家具が +500% を超えて跳ねない（{o.R.Markets[Y].Price / py0 - 1:P2}）＝盤が 0 戻しに敏感でない");
        for (int t = 0; t <= 3; t++)
        {
            if (t > 0)
            {
                EconomyStep.Run(a.R, a.C); EconomyStep.Run(b.R, b.C);
                Assert.True(GoodsErr(a.R) <= 1e-12, $"門 1b：+{t} か月の財の帳の差 {GoodsErr(a.R):G6}");
                Price(a.R, a.C); Price(b.R, b.C);
            }
            foreach (int g in new[] { Y, E })
                Assert.True(Math.Round(a.R.Markets[g].Price, 4) == Math.Round(b.R.Markets[g].Price, 4), $"門 1a：+{t} か月 {Catalog.Goods[g].Name} 移した {a.R.Markets[g].Price:F6} 対 移さない {b.R.Markets[g].Price:F6}");
        }
    }

    private const ulong Seed = 1789UL;
    private static MultiNationSim Make() => new([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], Seed, _ => new UtilityAgent(), null);

    [Fact]
    public void 門2_本番の世界で持ち主を変えずにRehomeした交易のある州の値段は呼ばない世界と同じ()
    {
        var sa = Make(); var sb = Make();
        sa.StartWarmup(); sb.StartWarmup();
        for (int q = 0; q < 4; q++) { sa.StepQuarter(); sb.StepQuarter(); }
        int ni = -1, ri = -1;
        for (int i = 0; i < sa.Nations.Count && ni < 0; i++)
        {
            var regs = sa.Nations[i].World.Regions;
            for (int j = 0; j < regs.Count; j++)
            {
                var r = regs[j];
                if (r.Tier == RegionTier.Core || r.TierInParent is not null) continue;
                if (!r.Markets.Any(m => m.LastExport > 0 || m.LastImport > 0)) continue;
                ni = i; ri = j; break;
            }
        }
        Assert.True(ni >= 0, "前提が崩れた：本土でなく分離の時点の格が無い、交易のある州が無い");
        var ra = sa.Nations[ni].World.Regions[ri]; var rb = sb.Nations[ni].World.Regions[ri];
        Assert.Equal(ra.Name, rb.Name);
        var tier0 = ra.Tier; var core0 = ra.Pops.Select(p => p.CoreEthnicShare.Value).ToArray();
        Territory.Rehome(ra, Territory.Rehoming.Ceded, sameCore: true);
        Assert.Equal(tier0, ra.Tier); Assert.Null(ra.TierInParent);
        Assert.Equal(core0, ra.Pops.Select(p => p.CoreEthnicShare.Value).ToArray());
        int checkedGoods = 0, bad = 0; double worst = 0; var first = new List<string>();
        var exp0 = string.Join("・", Enumerable.Range(0, ra.Markets.Length).Where(g => ra.Markets.Length > g && rb.Markets[g].LastExport > 0).Select(g => Catalog.Goods[g].Name));
        var expIds = Enumerable.Range(0, rb.Markets.Length).Where(g => rb.Markets[g].LastExport > 0).ToArray(); var exp1 = new List<string>();   // 突然変異の表のため：輸出のあった財ごとの 1 か月目の相対差（Assert は変えない）
        for (int month = 1; month <= 4; month++)
        {
            for (int d = 0; d < Calendar.DaysPerMonth; d++) { sa.StepDay(); sb.StepDay(); }
            int badM = 0;
            for (int g = 0; g < ra.Markets.Length; g++)
            {
                double pa = ra.Markets[g].Price, pb = rb.Markets[g].Price;
                bool same = pa == pb || Math.Abs(pa - pb) <= 1e-9 * Math.Max(Math.Abs(pa), Math.Abs(pb)) || Math.Abs(pa - pb) <= 1e-12;
                if (pb > 0) checkedGoods++;
                if (same) continue;
                bad++; badM++; double rel = Math.Abs(pa - pb) / Math.Max(Math.Abs(pb), 1e-300); worst = Math.Max(worst, rel);
                if (first.Count < 8) first.Add($"{month} か月目 {Catalog.Goods[g].Name} {pa:G8} 対 {pb:G8}（{rel:G3}）");
            }
            first.Add($"[{month} か月目の食い違い {badM} 財]");
            if (month == 1) foreach (int g in expIds) exp1.Add($"{Catalog.Goods[g].Name} {(ra.Markets[g].Price - rb.Markets[g].Price) / Math.Max(Math.Abs(rb.Markets[g].Price), 1e-300):P2}");
        }
        Assert.True(checkedGoods >= 4 * 10, $"対照：値段が正の財を調べた件数が少ない {checkedGoods}");
        Assert.True(bad == 0, $"門 2：{ra.Name}（国 {ni}・州 {ri}・{ra.Tier}）で呼んだ世界と呼ばない世界の値段が食い違う 財×月 {bad}／調べた {checkedGoods}・最大の相対差 {worst:G3}・呼ぶ前に輸出のあった財 {exp0}・その 1 か月目の相対差 {string.Join("・", exp1)}｜" + string.Join("／", first));
    }
}
