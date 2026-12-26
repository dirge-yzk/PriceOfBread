using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2288) c356ep 人の居ない層（人数 1e-12 以下）に、稼ぎ・赤字・地代・国債が入らない。事前登録 measurements/m2288_20261226_prereg_ep.txt の門①〜⑤⑦⑧。
/// 期待は作り手の帳（売上と支出）と人数から試験が手で組む＝配りの関数の答えを写さない。突然変異の表は measurements/m2288_20261226/mut_ep.txt。</summary>
public class EmptyPopReceiptsTests
{
    private const double Tol = 1e-9;
    private const int MerchantClass = 10;   // 商人
    private static void Near(double want, double got, string what)
        => Assert.True(Math.Abs(got - want) <= Tol * Math.Max(1, Math.Abs(want)), $"{what}：{got:R} ≠ 手の値 {want:R}");
    private static bool Empty(Pop p) => !(p.Size > 1e-12);
    private static double E(Pop p) => p.EarnedPerMonth.Value;
    private static double Profit(Producer s) => s.LastRevenue - s.LastCost;   // 持ち主の取り分（投入の無い作り手・国の持ち分 0）
    private static double Wages(Producer s) => s.LastCost;                     // 働き手の取り分（投入の無い作り手）

    /// <summary>小さな国（放任経済の盤）：農民 700・工場労働者 250・資本家 50、4 番目の層（<paramref name="extra"/>）、産地 1 つと工場 1 つ（どちらも持ち主の割合 0.4）。</summary>
    private static (World W, Region R, Producer Farm, Producer Mill) Toy(int extra)
    {
        var sim = new Simulation(new Scenario { Seed = 7, Kind = ScenarioKind.LaissezFaire }, new NullAgent());
        var w = sim.World; var r = w.Region;
        r.Pops.Add(new Pop { ClassId = extra, ClassName = "四番目", Size = 50, Savings = new MoneyStock(50_000) });
        var farm = r.Producers[0]; var mill = r.Producers[1];
        farm.IsRgo = true; r.FarmRentCap = new Share(1.0);
        farm.RentShare = new Share(0.4); mill.RentShare = new Share(0.4);
        return (w, r, farm, mill);
    }

    private static void Kill(Pop p, double size) { p.Size = size; p.SetSavings(0); p.BondHoldings = default; }
    private static void Month(World w, Region r) => EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);

    /// <summary>自分の分 <paramref name="own"/>＋空の層の分 <paramref name="lost"/>×人数の比、が人の居る層の稼ぎ。空の層は稼ぎ・地代・貯蓄が 0。</summary>
    private static void Check(Region r, double[] own, double lost, string what)
    {
        double live = 0; foreach (var p in r.Pops) if (!Empty(p)) live += p.Size;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            var p = r.Pops[i];
            if (Empty(p)) { Assert.Equal(0.0, E(p)); Assert.Equal(0.0, p.LandRentPerMonth.Value); Assert.Equal(0.0, p.IndustrialRentPerMonth.Value); Assert.Equal(0.0, p.PaidPerMonth.Value); Assert.Equal(0.0, p.Savings.Value); }
            else Near(own[i] + lost * p.Size / live, E(p), $"{what}・{p.ClassName} の稼ぎ");
        }
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1e-13)]
    public void 工場の持ち主が空ならその稼ぎは人の居る層へ人数の比で届く(double size)
    {
        var (w, r, farm, mill) = Toy(PopClass.Artisan);
        r.InvestorPopIndex = 2;
        Kill(r.Pops[2], size);
        Month(w, r);
        double lost = Profit(mill);
        Assert.True(lost > 1, $"前提：工場に利益が無い {lost}");
        Check(r, [Profit(farm) + Wages(farm), Wages(mill), 0, 0], lost, "空の持ち主");
        double live = r.Pops.Where(p => !Empty(p)).Sum(p => p.Size);
        Near(lost * 700 / live, r.Pops[0].IndustrialRentPerMonth.Value, "工業レントの記録");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1e-13)]
    public void 商人が空なら流通の取り分は人の居る層へ人数の比で届く(double size)
    {
        var (w, r, farm, mill) = Toy(MerchantClass);
        r.MerchantPopIndex = 3;
        Kill(r.Pops[3], size);
        Month(w, r);
        double lost = r.Pops.Sum(p => p.PaidPerMonth.Value) - farm.LastRevenue - mill.LastRevenue;   // 買い手の払い−作り手の売上＝流通の取り分
        Assert.True(lost > 1, $"前提：流通の取り分が無い {lost}");
        Check(r, [Profit(farm) + Wages(farm), Wages(mill), Profit(mill), 0], lost, "空の商人");
    }

    /// <summary>誰も作らなかった月の売れ残り：商人は自分の割合だけを受け、残りは作り手が規模の比で受ける。作った量が 0 へ近づいた月の商人の受け取りは、ちょうど 0 の月へ近づく（崖が無い）。規模の和が 0 の時だけ商人が全額を受ける。</summary>
    [Fact]
    public void 誰も作らなかった月の売れ残りの代金は作り手が規模の比で受ける()
    {
        (double Sold, double Made, double Merchant, double A, double B) Run1(double scaleA, double scaleB, double output)
        {
            var (w, r, _, a) = Toy(MerchantClass);
            r.MerchantPopIndex = 3; w.Coef.MerchantMargin = 0;
            var b = new Producer { GoodId = a.GoodId, Productivity = a.Productivity, LaborWeight = a.LaborWeight, RentShare = a.RentShare, OwnerPopIndex = a.OwnerPopIndex, LaborPopIndex = a.LaborPopIndex, Inputs = a.Inputs };
            r.Producers.Add(b); a.Scale = scaleA; b.Scale = scaleB;
            foreach (var p in new[] { a, b }) { p.Output = output; p.LastInputFill = output; }   // 前の月に何も届かなかった＝今月の計画も 0（output が正なら、その分だけ作る）
            var m = r.Markets[a.GoodId]; m.ReceiveCargo(m.Stock * 0.25 / 0.75);   // 在庫の 4 分の 1 が商人の物
            Month(w, r);
            return (m.LastSold * m.Price, m.LastProduced, E(r.Pops[3]), a.LastRevenue, b.LastRevenue);
        }
        var o = Run1(1, 3, 0);
        Assert.Equal(0.0, o.Made); Assert.True(o.Sold > 1, $"前提：売れていない {o.Sold}");
        Near(o.Sold * 0.25, o.Merchant, "商人"); Near(o.Sold * 0.75 * 0.25, o.A, "作り手 1"); Near(o.Sold * 0.75 * 0.75, o.B, "作り手 2");
        var d = Run1(1, 3, 1e-9);
        Assert.True(d.Made > 0, "前提：少しは作っている");
        Assert.True(Math.Abs(d.Merchant - o.Merchant) < 1e-6 * o.Sold, $"崖：{d.Merchant:R}（作った量 0 の月 {o.Merchant:R}）"); Near(d.Sold, d.Merchant + d.A + d.B, "売り上げの和");
        var z = Run1(0, 0, 0);
        Near(z.Sold, z.Merchant, "作り手の居ない財"); Assert.Equal(0.0, z.A + z.B);
    }

    /// <summary>着いた荷（商人の物）が売れた代金：商人が空なら、作った量と混ざって売れた分も、作り手が消えて在庫だけが売れた分も、傷んだ後の分も、人の居る層へ人数の比で届く。流通の取り分は 0 に置く＝残りは荷の代金だけ。</summary>
    [Theory]
    [InlineData(0.0, false)]
    [InlineData(1e-13, false)]
    [InlineData(0.0, true)]
    [InlineData(1e-13, true)]
    public void 商人が空なら荷の代金は人の居る層へ人数の比で届く(double size, bool noMaker)
    {
        var (w, r, farm, mill) = Toy(MerchantClass);
        r.MerchantPopIndex = 3; w.Coef.MerchantMargin = 0;
        Kill(r.Pops[3], size);
        var m = r.Markets[mill.GoodId]; double old = m.Stock, cargo = 50 + old;
        m.ReceiveCargo(cargo); if (noMaker) r.Producers.Remove(mill);
        Month(w, r);
        double sold = m.LastSold * m.Price, made = m.LastProduced, lost = noMaker ? sold : sold * (cargo / (cargo + old) * m.PrevStock / (m.PrevStock + made));   // 商人の物÷(傷んだ後の在庫＋作った量)。作り手が居なければ全額
        Assert.True(lost > 1, $"前提：荷が売れていない {lost}");
        if (!noMaker) Near(sold - lost, mill.LastRevenue, "作り手の売上");
        Check(r, [Profit(farm) + Wages(farm), noMaker ? 0 : Wages(mill), noMaker ? 0 : Profit(mill), 0], lost, "空の商人の荷");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1e-13)]
    public void 聖職者が空なら土地の持ち分の地代も記録も人の居る層へ人数の比で届く(double size)
    {
        var (w, r, farm, mill) = Toy(PopClass.Clergy);
        r.ClergyPopIndex = 3;
        farm.LandShares = [0.7, 0.3, 0, 0];
        Kill(r.Pops[3], size);
        Month(w, r);
        double rent = Profit(farm), lost = 0.3 * rent;
        Assert.True(lost > 1, $"前提：地代が無い {lost}");
        Check(r, [0.7 * rent + Wages(farm), Wages(mill), Profit(mill), 0], lost, "空の聖職者");
        Near(0.7 * rent + lost * 700 / 1000, r.Pops[0].LandRentPerMonth.Value, "農民の地代の記録");
        Near(lost * 250 / 1000, r.Pops[1].LandRentPerMonth.Value, "労働者の地代の記録");
        Near(rent, r.Pops.Sum(p => p.LandRentPerMonth.Value), "地代の記録の和");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1e-13)]
    public void 働き手が空なら賃金は人の居る層へ人数の比で届く(double size)
    {
        var (w, r, farm, mill) = Toy(PopClass.Artisan);
        Kill(r.Pops[1], size);
        Month(w, r);
        double lost = Wages(mill);
        Assert.True(lost > 1, $"前提：賃金が無い {lost}");
        Check(r, [Profit(farm) + Wages(farm), 0, Profit(mill), 0], lost, "空の働き手");
    }

    [Fact]
    public void 赤字の月も人の居る層が人数の比で負い国のお金の和は変わらない()
    {
        var (w, r, farm, mill) = Toy(PopClass.Artisan);
        mill.Inputs = [new Input(0, 5.0)];   // 食料を売上より高く使う工場＝付加価値が負
        r.Markets[0].Stock = 1e6;
        Kill(r.Pops[2], 0);
        double before = w.TotalMoney.Value + w.Treasury.Value;
        Month(w, r);
        double loss = Profit(mill);
        Assert.True(loss < -1, $"前提：工場が赤字でない {loss}");
        Check(r, [Profit(farm) + Wages(farm), 0, 0, 0], loss, "空の持ち主の赤字");
        Near(before, w.TotalMoney.Value + w.Treasury.Value, "国のお金の和");
    }

    [Fact]
    public void 空の層に一人戻るとその月から自分で受け取る()
    {
        var (w, r, farm, mill) = Toy(PopClass.Artisan);
        Kill(r.Pops[2], 0);
        Month(w, r);
        Assert.Equal(0.0, E(r.Pops[2]));
        r.Pops[2].Size = 0.001;   // 人数は千人の単位＝1 人
        Month(w, r);
        Assert.True(Profit(mill) > 1);
        Check(r, [Profit(farm) + Wages(farm), Wages(mill), Profit(mill), 0], 0, "一人戻った月");
    }

    [Fact]
    public void 全ての層に人が居る州と人の居ない州には一ビットも書かない()
    {
        foreach (double size in new[] { 1.0, 0.0 })
        {
            var (w, r, _, _) = Toy(PopClass.Artisan);
            int i = 0;
            foreach (var p in r.Pops) { p.Size = size * (i + 1); p.EarnedPerMonth = new MoneyPerMonth(10.1 * ++i); p.LandRentPerMonth = new MoneyPerMonth(3.3 * i); p.LandTaxBasisAdjPerMonth = new MoneyPerMonth(-0.7 * i); p.BondHoldings = new MoneyStock(2.2 * i); }
            double[] Read() => [.. r.Pops.SelectMany(p => new[] { E(p), p.LandRentPerMonth.Value, p.LandTaxBasisAdjPerMonth.Value, p.IndustrialRentPerMonth.Value, p.BondHoldings.Value, p.Savings.Value })];
            var b = Read();
            EmptyPopEstate.PassIncome(w, r, null, null); EmptyPopEstate.Step(w);
            Assert.Equal(b.Select(BitConverter.DoubleToInt64Bits), Read().Select(BitConverter.DoubleToInt64Bits));
        }
    }

    // ---- 国の盤（開幕の世界の州・階級を 1 つずつ空にする） ----

    [Theory]
    [InlineData(PopClass.Artisan)]
    [InlineData(MerchantClass)]
    [InlineData(PopClass.Capitalist)]
    [InlineData(PopClass.Clergy)]
    [InlineData(PopClass.Worker)]
    public void 国の州でどの階級が空でも空の層は何も受け取らず国のお金の和は変わらない(int cls)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var r = w.Region;
        foreach (var p in r.Pops) if (p.ClassId == cls) Kill(p, 0);
        Assert.Contains(r.Pops, p => p.ClassId == cls);
        for (int m = 0; m < 3; m++)
        {
            double before = w.TotalMoney.Value + w.Treasury.Value - r.StateSpent.Sum();
            Month(w, r);
            Near(before, w.TotalMoney.Value + w.Treasury.Value - r.StateSpent.Sum(), $"{m + 1} か月目の国のお金の和");
            foreach (var p in r.Pops.Where(Empty))
                Assert.True(E(p) == 0 && p.LandRentPerMonth.Value == 0 && p.LandTaxBasisAdjPerMonth.Value == 0 && p.IndustrialRentPerMonth.Value == 0 && p.PaidPerMonth.Value == 0 && p.Savings.Value == 0,
                    $"{m + 1} か月目・空の {p.ClassName}：稼ぎ {E(p):R}・地代 {p.LandRentPerMonth.Value:R}・払い {p.PaidPerMonth.Value:R}・貯蓄 {p.Savings.Value:R}");
        }
    }

    // ---- 不在地主 ----

    /// <summary>英のジャマイカ（コーヒーと砂糖の大農園）：在地の資本家を空に・住民へ貯蓄を足して国内の売り先を作る。</summary>
    private static (World W, Region Col, Pop Local, Pop Inv, List<Producer> Abs) Jamaica()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        var col = w.Regions.First(x => x.Tier == RegionTier.Colonial && x.Producers.Any(p => p.GoodId == Catalog.CoffeeId && Colonial.AbsenteeRgo(x, p)));
        double up = 1000.0 / col.SumPopulation();
        foreach (var p in col.Pops) if (p.Size > 1e-9) { p.Size *= up; p.SetSavings(p.Savings.Value + 1e5); }
        Kill(col.Pops[col.InvestorPopIndex], 0);
        return (w, col, col.Pops[col.InvestorPopIndex], w.Region.Pops[w.Region.InvestorPopIndex], [.. col.Producers.Where(p => Colonial.AbsenteeRgo(col, p))]);
    }

    [Fact]
    public void 在地の資本家が空でも首都の投資家は産地の正味を全部受け在地には何も残らない()
    {
        var (w, col, local, inv, abs) = Jamaica();
        double i0 = inv.Savings.Value, e0 = E(inv), l0 = inv.LandRentPerMonth.Value;
        Month(w, col);
        double net = abs.Sum(Profit), pos = abs.Sum(s => Math.Max(0, Profit(s)));
        Assert.True(net > 1e-6, $"前提：大農園に国内の地代が立たない {net}");
        Assert.Equal(net, inv.Savings.Value - i0, 6);
        Assert.Equal(net, E(inv) - e0, 6);
        Assert.Equal(pos, inv.LandRentPerMonth.Value - l0, 6);
        Assert.Equal(0.0, E(local)); Assert.Equal(0.0, local.LandRentPerMonth.Value); Assert.Equal(0.0, local.Savings.Value);
    }

    [Fact]
    public void 首都の投資家が空なら産地の正味は州の人の居る層へ届く()
    {
        var (w, col, local, inv, abs) = Jamaica();
        Kill(inv, 0);
        double all0 = col.Pops.Sum(p => p.Savings.Value), land = 0;
        Month(w, col);
        foreach (var s in abs) land += Math.Max(0, Profit(s));
        Assert.True(land > 1e-6);
        Assert.Equal(0.0, inv.Savings.Value); Assert.Equal(0.0, E(local)); Assert.Equal(0.0, local.Savings.Value);
        Assert.True(col.Pops.Where(p => !Empty(p)).Sum(p => p.LandRentPerMonth.Value) >= land - 1e-6, "地代の記録が州の人へ届いていない");
        Assert.True(Colonial.AbsenteeOwner(w, col) is null);
        var to = new List<Pop>(); var wt = new List<double>();
        EconomyStep.AddRentRecipients(to, wt, w, col, abs[0], 100);
        Assert.DoesNotContain(to, Empty); Assert.Equal(100, wt.Sum(), 9);
    }

    /// <summary>産地の正味が赤字の月：首都の投資家は持ち高まで埋め、残りの赤字は州の人の居る層へ。地代の記録は持ち主へ。手の数：正味 −50・うち正の地代 30・在地の稼ぎは産地の外の 8 と合わせて −42・首都の持ち高 20。</summary>
    [Fact]
    public void 赤字の月は首都の投資家が持ち高まで埋め残りは州の人が負い地代の記録は持ち主へ()
    {
        var (w, col, local, inv, _) = Jamaica();
        foreach (var p in col.Pops) { p.EarnedPerMonth = p.PaidPerMonth = p.LandRentPerMonth = default; }
        inv.SetSavings(20); inv.LandRentPerMonth = default; inv.EarnedPerMonth = default;
        int k = col.InvestorPopIndex;
        var net = new double[col.Pops.Count]; var land = new double[col.Pops.Count];
        net[k] = -50; land[k] = 30;
        local.EarnedPerMonth = new MoneyPerMonth(-42); local.LandRentPerMonth = new MoneyPerMonth(33);   // 産地の外の地代 3
        double live = col.Pops.Where(p => !Empty(p)).Sum(p => p.Size), sum0 = w.TotalMoney.Value;
        EmptyPopEstate.PassIncome(w, col, net, land);
        foreach (var p in col.Pops.Where(p => !Empty(p)))
        {
            Near(-22 * p.Size / live, E(p), $"{p.ClassName} の負う赤字（−42−〔−20〕）");
            Near(3 * p.Size / live, p.LandRentPerMonth.Value, $"{p.ClassName} の地代の記録");
        }
        foreach (var p in col.Pops) p.SettleMonth();
        Colonial.RemitAbsenteeRent(w, col, net);
        Assert.Equal(0.0, inv.Savings.Value, 9); Near(-20, E(inv), "首都の投資家の稼ぎ"); Near(30, inv.LandRentPerMonth.Value, "首都の投資家の地代の記録");
        Assert.Equal(0.0, local.Savings.Value, 9); Assert.Equal(0.0, E(local), 9); Assert.Equal(0.0, local.LandRentPerMonth.Value);
        Near(sum0 - 42, w.TotalMoney.Value, "国のお金の和（決済で出た赤字 42 だけ減る）");
    }

    // ---- 州の月の後の払い ----

    [Fact]
    public void 代金は空の持ち主と空の働き手でなく州の人の居る層へ人数の比で届く()
    {
        var (w, r, _, mill) = Toy(PopClass.Artisan);
        Month(w, r);
        Assert.True(mill.MadeOutput > 0, "前提：工場が作っていない");
        Kill(r.Pops[2], 0); Kill(r.Pops[1], 1e-13);
        var s0 = r.Pops.Select(p => p.Savings.Value).ToArray(); var e0 = r.Pops.Select(E).ToArray();
        double moved = InternationalMarket.PaySales((null, null), r, mill.GoodId, 1000.0, w);
        Near(1000, moved, "動いた額");
        for (int i = 0; i < r.Pops.Count; i++)
        {
            double want = i == 0 ? 1000.0 * 700 / 750 : i == 3 ? 1000.0 * 50 / 750 : 0;
            Assert.Equal(want, r.Pops[i].Savings.Value - s0[i], 6); Assert.Equal(want, E(r.Pops[i]) - e0[i], 6);
        }
    }

    /// <summary>土地の持ち分の枝：空の聖職者の枠の代金も州の人の居る層へ。手の数＝代金 1000・地代 0.4・枠は持ち主と聖職者（王領の盤は国家の枠 0.2 を先に国庫へ）。農民が持ち主と働き手を兼ねる。</summary>
    [Theory]
    [InlineData(0.7, 0.0, 0.0)]
    [InlineData(0.7, 0.0, 1e-13)]
    [InlineData(0.5, 0.2, 0.0)]
    public void 代金のうち空の聖職者の土地の持ち分も州の人の居る層へ人数の比で届く(double ownerSlot, double crownSlot, double size)
    {
        var (w, r, farm, _) = Toy(PopClass.Clergy);
        r.ClergyPopIndex = 3;
        farm.LandShares = crownSlot > 0 ? [ownerSlot, 0.3, 0, 0, crownSlot] : [ownerSlot, 0.3, 0, 0];
        Month(w, r);
        Assert.True(farm.MadeOutput > 0, "前提：農場が作っていない");
        Kill(r.Pops[3], size);
        var s0 = r.Pops.Select(p => p.Savings.Value).ToArray(); double t0 = w.Treasury.Value;
        double moved = InternationalMarket.PaySales((null, null), r, farm.GoodId, 1000.0, w);
        Near(1000, moved, "動いた額");
        double[] want = [600 + 400 * ownerSlot + 120 * 0.7, 120 * 0.25, 120 * 0.05, 0];   // 聖職者の枠 0.3×400＝120 を 700：250：50 で
        for (int i = 0; i < r.Pops.Count; i++) Assert.Equal(want[i], r.Pops[i].Savings.Value - s0[i], 6);
        Assert.Equal(400 * crownSlot, w.Treasury.Value - t0, 6);
    }

    // ---- 商人の居ない州へ商人が入る口（片方向の錠にしない） ----

    /// <summary>空の商人の稼ぎは 0 のまま。家計の買う財が売れている州には、元手のある労働者から商人が入る（率 0.02×労働者 10 人の口の内）。何も売れない州には入らない（対照）。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 商人の居ない州は売り買いがあれば稼ぎの欄が0でも商人が入る(bool trade)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var r = w.Region;
        foreach (var p in r.Pops) { p.Size = 10; p.SetSavings(100); p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(10); }
        r.Pops[r.MeritFromIndex].SetSavings(400);
        var m = r.Pops[r.MerchantPopIndex]; Kill(m, 0); m.EarnedPerMonth = m.LastEarnedPerMonth = default;
        Assert.Contains(r.Markets, x => x.PopBought is not null);
        if (!trade) foreach (var x in r.Markets) x.PopBought = null;   // 家計が何も買わない＝流通の取り分が無い（工場の材料だけが売れても入らない）
        w.Coef.PettyEntryRatePerQuarter = new RatePerQuarter(0.02);
        Meritocracy.Step(w, w.Coef);
        if (trade) Assert.InRange(m.Size, 0.05, 0.4); else Assert.Equal(0.0, m.Size);
    }

    // ---- 国債 ----

    [Fact]
    public void 貯蓄の無い空の層の国債も人の居る層へ人数の比で移る()
    {
        var (w, r, _, _) = Toy(MerchantClass);
        foreach (var p in r.Pops) p.BondHoldings = new MoneyStock(10);
        Kill(r.Pops[2], 0); Kill(r.Pops[3], 1e-13);
        r.Pops[2].BondHoldings = new MoneyStock(60); r.Pops[3].BondHoldings = new MoneyStock(35);
        EmptyPopEstate.Step(w);
        Near(10 + 95.0 * 700 / 950, r.Pops[0].BondHoldings.Value, "農民の国債"); Near(10 + 95.0 * 250 / 950, r.Pops[1].BondHoldings.Value, "労働者の国債");
        Assert.Equal(0.0, r.Pops[2].BondHoldings.Value); Assert.Equal(0.0, r.Pops[3].BondHoldings.Value);
    }

    [Fact]
    public void 開幕の国債は人の居る投資家だけが貯蓄の比で持つ()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        foreach (var p in w.AllPops()) p.BondHoldings = default;
        var inv = w.AllPops().Where(p => p.IsModernElite && !p.IsSoldier).ToList();   // 投資家＝近代の上の層（資本家・商人ほか）
        foreach (var p in inv) { p.Size = 0; p.SetSavings(500); }
        inv[0].Size = 3; inv[0].SetSavings(100); inv[1].Size = 1; inv[1].SetSavings(300); inv[2].Size = 1e-13;
        w.GovDebt = new MoneyStock(1000); w.ForeignDebt = new MoneyStock(200);
        Fiscal.SeedBondHoldings(w);
        Near(200, inv[0].BondHoldings.Value, "貯蓄 100 の投資家"); Near(600, inv[1].BondHoldings.Value, "貯蓄 300 の投資家");
        Near(800, w.AllPops().Sum(p => p.BondHoldings.Value), "保有の和");
        foreach (var p in inv.Skip(2)) Assert.Equal(0.0, p.BondHoldings.Value);
    }
}
