using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(2061) c303lb 線 B（台帳 A110・形 S・腕 D）：その月に届いた投入で作った量だけを売る。
/// 投入を持つ作り手は自分の財の清算の直前に〈計画×その月の届いた比の最小〉を作り、同じ清算で売る。使わなかった投入は売り手の在庫へ戻す。
/// 輪の財の作り手の労働力は 1 段目の比 r1（名のある例外 1）・家計の順の取り置き（名のある例外 2）・売上の分けと組合の比はその月に作った量の比・望む在庫は州の傷みを読む。
/// 盤面は試験の中で置く（事前登録 measurements/m2061_20261219_prereg_lb.txt・突然変異の表は m2061_20261219_mut_lb.txt）。</summary>
[Collection("Instruments")]
public class ProduceAtClearingTests
{
    private readonly ITestOutputHelper _out;
    public ProduceAtClearingTests(ITestOutputHelper o) { _out = o; }

    private const int X = Catalog.LumberId, Y = Catalog.FurnitureId, L = Catalog.LaborId, COAL = Catalog.CoalId, E = Catalog.ElectricityId, CL = Catalog.ClothingId;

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
    private static Pop Worker(double n = 1000) => new() { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = n, Savings = new MoneyStock(1e6) };
    private static Pop Capi(string nm = "資本家") => new() { ClassId = 3, ClassName = nm, IsUrban = true, Size = 20, Savings = new MoneyStock(1e6) };
    private static Pop Peas(double n = 100) => new() { ClassId = 1, ClassName = "農民", IsUrban = false, Size = n, Savings = new MoneyStock(1e5) };

    /// <summary>盤 1：製材（投入なし）→家具（製材 1.0＋労働力 0.5）・衣料（労働力 1.0）。製材が足りない（配り率が 1 未満）＝家具の労働力は余って戻る。</summary>
    private static (Region r, Producer pl, Producer px, Producer py, Producer pc) Board1(double xProd)
    {
        var mk = Markets(); mk[Y].Price = 10.0; mk[CL].Price = 10.0;
        var pl = new Producer { GoodId = L, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 0 };
        var px = new Producer { GoodId = X, Productivity = xProd, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 100 * xProd };
        var py = new Producer { GoodId = Y, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 10, Inputs = [new Input(X, 1.0), new Input(L, 0.5)] };
        var pc = new Producer { GoodId = CL, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 3, OwnerPopIndex = 3, RentShare = default, Output = 10, Inputs = [new Input(L, 1.0)] };
        var r = new Region { Id = 0, Name = "盤1", Goods = [Gd(X), Gd(Y), Gd(L), Gd(CL)], Pops = [Worker(), Capi(), Peas(), Capi("資本家3")], Producers = [pl, px, py, pc], Markets = mk };
        return (r, pl, px, py, pc);
    }

    /// <summary>盤 C（輪）：労働力＝人力＋電動（電力 0.25）・電力＝石炭 0.42＋労働力 0.5（電力は輪の財）・石炭（投入なし）・家具＝労働力 2.0。</summary>
    private static (Region r, Producer human, Producer mach, Producer coal, Producer elec, Producer furn) BoardC(double coalProd, double humanProd, double machProd)
    {
        var mk = Markets(); mk[Y].Price = 10.0; mk[E].Price = 2.0; mk[L].Price = 1.0;
        var human = new Producer { GoodId = L, Productivity = humanProd, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 300 * humanProd };
        var elab = new Producer { GoodId = L, RecipeName = "電動", Productivity = machProd, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 50, Inputs = [new Input(E, 0.25)] };
        var coal = new Producer { GoodId = COAL, Productivity = coalProd, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 100 * coalProd };
        var elec = new Producer { GoodId = E, Productivity = 4.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 30, Inputs = [new Input(COAL, 0.42), new Input(L, 0.5)] };
        var furn = new Producer { GoodId = Y, Productivity = 10.0, MarginalCost = 0.1, LaborPopIndex = 3, OwnerPopIndex = 3, RentShare = default, Output = 50, Inputs = [new Input(L, 2.0)] };
        var r = new Region { Discovered = Enumerable.Repeat(true, 4096).ToArray(), Id = 0, Name = "盤C", Goods = [Gd(COAL), Gd(E), Gd(Y), Gd(L)], Pops = [Worker(400), Capi(), Peas(), Capi("資本家2")], Producers = [human, elab, coal, elec, furn], Markets = mk };
        return (r, human, elab, coal, elec, furn);
    }

    private static double MoneyOf(Region r) { double s = 0; foreach (var p in r.Pops) s += p.Savings.Value; return s; }
    private static double GoodsErr(Region r)
    {
        double gerr = 0;
        foreach (var g in r.Goods) { var m = r.Markets[g.Id]; gerr = Math.Max(gerr, Math.Abs(m.Stock - (m.PrevStock + m.LastProduced + m.LastImport - m.LastSold - m.LastExport))); }
        return gerr;
    }
    private static double Fill(Region r, Producer s) { double f = 1.0; foreach (var i in s.Inputs) f = Math.Min(f, r.Markets[i.GoodId].LastRation.Value); return f; }

    /// <summary>T1・T2・T3：作った量＝計画×その月の届いた比の最小（公の欄の配り率から手で組んだ値とビットが同じ）。製材の能力が落ちる月・0 の月・戻る月を含む。
    /// 突然変異〈作る量を計画に戻す〉〈充足を前の月の充足に戻す〉で赤。</summary>
    [Fact]
    public void T2_MadeEqualsPlanTimesThisMonthsReceivedRatio()
    {
        var (r, _, px, py, pc) = Board1(0.1);
        var c = new Coefficients();
        int checkedMonths = 0, fallMonths = 0, zeroMonths = 0, wakeMade = 0;
        for (int t = 0; t < 200; t++)
        {
            if (t == 120) { px.Productivity = 0.05; r.Markets[X].Stock = 0; }   // 落ちる月
            if (t == 150) { px.Productivity = 0.0; r.Markets[X].Stock = 0; }    // 製材 0
            if (t == 170) px.Productivity = 0.16;                               // 起きる月
            double prevFill = py.LastInputFill;
            EconomyStep.Run(r, c);
            var mk = r.Markets;
            double hand = py.Output * Fill(r, py);
            Assert.Equal(BitConverter.DoubleToInt64Bits(hand), BitConverter.DoubleToInt64Bits(mk[Y].LastProduced));
            double handC = pc.Output * Fill(r, pc);
            Assert.Equal(BitConverter.DoubleToInt64Bits(handC), BitConverter.DoubleToInt64Bits(mk[CL].LastProduced));
            Assert.True(mk[Y].LastProduced <= mk[X].LastSold / 1.0 + 1e-12 * (1 + mk[X].LastSold), $"t={t}：作った {mk[Y].LastProduced:R} が届いた製材 {mk[X].LastSold:R} を超えた");
            checkedMonths++;
            if (t >= 120 && t < 150 && Math.Abs(Fill(r, py) - prevFill) > 1e-6) fallMonths++;
            if (t >= 150 && t < 170 && mk[X].LastProduced == 0 && mk[X].PrevStock == 0) { zeroMonths++; Assert.Equal(0.0, mk[Y].LastProduced); }
            if (t == 170) { Assert.True(mk[X].LastProduced > 0); if (mk[Y].LastProduced > 0) wakeMade++; }
        }
        _out.WriteLine($"確かめた月 {checkedMonths}・充足が前の月と違った落ちる月 {fallMonths}・製材 0 の月 {zeroMonths}・起きた月に作った {wakeMade}");
        Assert.True(fallMonths >= 2, "対照が効かない：充足が前の月と同じ月しか無い（前の月の充足に戻す突然変異が見えない）");
        Assert.True(zeroMonths >= 5, "前提が崩れた：製材 0 の月が無い");
        Assert.Equal(1, wakeMade);   // 製材が起きた月に、同じ月に作って売る
    }

    /// <summary>T8：使わなかった投入は売り手の在庫へ戻る（労働力の売れた量＝作り手が使った量の和）・お金と財の帳が丸めの桁で合う。突然変異〈戻しを 0 にする〉で赤。</summary>
    [Fact]
    public void T8_UnusedInputsReturnToSellerAndLedgersClose()
    {
        Assert.Equal(0.0, Catalog.Goods[L].BaseNeed);   // 前提：家計は労働力を買わない＝労働力の売れ＝作り手の使った量
        var (r, _, _, py, pc) = Board1(0.1);
        var c = new Coefficients();
        int retMonths = 0;
        for (int t = 0; t < 150; t++)
        {
            double m0 = MoneyOf(r);
            EconomyStep.Run(r, c);
            var mk = r.Markets;
            double used = py.Output * 0.5 * Fill(r, py) + pc.Output * 1.0 * Fill(r, pc);
            double got = py.Output * 0.5 * mk[L].LastRation.Value + pc.Output * 1.0 * mk[L].LastRation.Value;
            Assert.True(Math.Abs(mk[L].LastSold - used) <= 1e-12 * (1 + used), $"t={t}：労働力の売れ {mk[L].LastSold:R} が使った量 {used:R} と合わない");
            if (got - used > 1e-6 * got) retMonths++;
            Assert.True(Math.Abs(MoneyOf(r) - m0) <= 1e-9 * m0, $"t={t}：お金の差 {MoneyOf(r) - m0:G3}");
            Assert.True(GoodsErr(r) <= 1e-9, $"t={t}：財の帳の差 {GoodsErr(r):G3}");
            foreach (var g in r.Goods) Assert.True(mk[g.Id].Stock >= 0);
        }
        Assert.True(retMonths >= 100, $"対照が効かない：戻した月 {retMonths}");
    }

    /// <summary>T18：労働力の 2 段の 1 段目の比 r1＝min(1, 分子÷(全ての注文−賄われる分))（分子＝労働力の在庫＋人力の労働力・賄われる分＝min(機械の労働力の計画, 全ての注文−輪の注文)）を
    /// 公の欄から手で出した値と相対 1e-12 で合う（輪の財＝電力の作り手の充足＝min(石炭の配り率, r1)）。突然変異〈分母を全ての注文に戻す〉〈輪の切りを前の月の配り率に戻す〉で赤。</summary>
    [Fact]
    public void T18_LaborTwoStageR1MatchesHandFormula()
    {
        var (r, human, mach, coal, elec, furn) = BoardC(2.0, 0.3, 0.5);
        var c = new Coefficients();
        int bound = 0, denDiff = 0, machLag = 0;
        for (int t = 0; t < 120; t++)
        {
            double machFillPrev = mach.LastInputFill;   // (2102) c314lb 手で写す試験（事前登録 8.）：mach は機械の労働力の作る量の見込み＝計画×前の月の届いた比（Run の前の欄）
            EconomyStep.Run(r, c);
            var mk = r.Markets;
            foreach (var s in new[] { elec, furn }) Assert.True(s.Output >= c.ReignitionDemandFrac.Value * s.DesiredOutput, "前提が崩れた：再点火の注文がある（手の計算の外）");
            double av0 = mk[L].PrevStock + human.Output;
            double tot = elec.Output * 0.5 + furn.Output * 2.0;
            double cyc = elec.Output * 0.5;
            double machPlan = mach.Output * machFillPrev;
            double den = tot - Math.Min(machPlan, tot - cyc);
            double denPlan = tot - Math.Min(mach.Output, tot - cyc);   // 対照：計画の和で読む旧の mach
            double r1Plan = denPlan > 1e-12 ? Math.Min(1.0, av0 / denPlan) : 1.0;
            if (machFillPrev < 1.0 && Math.Abs(r1Plan - (den > 1e-12 ? Math.Min(1.0, av0 / den) : 1.0)) > 1e-9) machLag++;
            double r1 = den > 1e-12 ? Math.Min(1.0, av0 / den) : 1.0;
            double r1Wrong = tot > 1e-12 ? Math.Min(1.0, av0 / tot) : 1.0;   // 分母を全ての注文にした比（対照）
            double want = Math.Min(Math.Min(1.0, mk[COAL].LastRation.Value), r1);
            Assert.True(Math.Abs(elec.LastInputFill - want) <= 1e-12 * want, $"t={t}：電力の充足 {elec.LastInputFill:R} が手の r1 {r1:R}（石炭 {mk[COAL].LastRation.Value:R}）と合わない");
            Assert.Equal(BitConverter.DoubleToInt64Bits(elec.Output * elec.LastInputFill), BitConverter.DoubleToInt64Bits(mk[E].LastProduced));
            if (t < 4 || t % 20 == 0) _out.WriteLine($"t={t} av0={av0:G6} tot={tot:G6} cyc={cyc:G6} mach={machPlan:G6} r1={r1:G6} 石炭={mk[COAL].LastRation.Value:G6} 人力={human.Output:G6} 家具={furn.Output:G6} 電力={elec.Output:G6}");
            if (r1 < 1.0 && mk[COAL].LastRation.Value >= 1.0) bound++;
            if (r1 < 1.0 && Math.Abs(r1Wrong - r1) > 1e-6 * r1) denDiff++;
        }
        _out.WriteLine($"r1 が電力を縛った月 {bound}・分母を全ての注文にした比と違った月 {denDiff}・前の月の比で mach が計画と違って r1 が動いた月 {machLag}");
        Assert.True(bound >= 30, $"対照が効かない：r1 が 1 未満で電力を縛った月 {bound}");
        Assert.True(denDiff >= 30, $"対照が効かない：機械の労働力の賄う分が効いた月 {denDiff}");
    }

    /// <summary>T17・T21：番人の 2 列（前の月の配り率を読んだ作り手×月＝0・0 に留めた量の和＝丸めの桁）と、輪のある盤で作り過ぎ・足りない投入が 0（受け取った比の口が r1 を渡す）。
    /// 突然変異〈輪の切りを前の月の配り率に戻す〉で lagProdMonths が正（赤）。</summary>
    [Fact]
    public void T17_GuardColumnsLagZeroClampTinyOverZeroOnCycleBoard()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pac_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("prodguard_s");
            var (r, _, _, _, _, _) = BoardC(2.0, 0.3, 0.5);
            var w = new World([r], new Coefficients());
            for (int t = 0; t < 60; t++) EconomyStep.Run(r, w.Coef, 1.0, null, w);
            var q = Instruments.ProdGuardRaw(w, r);
            _out.WriteLine($"months={q[0]} madeV={q[1]:G6} overV={q[2]:G3} underV={q[3]:G3} got={q[5]:G6} short={q[6]:G3} retTie={q[10]:G3} lag={q[15]} clamp={q[16]:G3}");
            Assert.Equal(60.0, q[0]);
            Assert.True(q[1] > 0 && q[5] > 0);
            Assert.Equal(0.0, q[15]);
            Assert.True(q[16] <= 1e-9, $"0 に留めた量の和 {q[16]:G3}");
            Assert.True(q[2] <= 1e-12 * q[1] && q[3] <= 1e-12 * q[1], $"作り過ぎ {q[2]:G3}・作り足りない {q[3]:G3}");
            Assert.True(q[6] <= 1e-12 * q[5] && q[10] <= 1e-12 * q[5], $"足りない投入 {q[6]:G3}・戻しの合い {q[10]:G3}");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>T13：望む在庫は州の傷み（冷蔵の効きを含む）を読む＝望む在庫×(1−傷み)。突然変異〈傷みを外す〉で赤。</summary>
    [Fact]
    public void T13_DesiredInventoryReadsRegionWear()
    {
        var c = new Coefficients();
        Assert.True(c.InventoryAdjustGain > 0 && c.DesiredInventoryCover > 0, "前提：在庫の調整が効く係数");
        int g = -1;
        foreach (var gd in Catalog.Goods) if (gd.WearRatePerMonth > 0 && gd.WearRatePerMonth < 1 && !Catalog.IsRefrigerable(gd.Id)) { g = gd.Id; break; }
        Assert.True(g >= 0, "前提：傷みが 0 と 1 の間の冷やさない財がある");
        var mk = Markets(); mk[g].LastDemand = 100; mk[g].Stock = 30;
        var r = new Region { Id = 0, Name = "傷みの盤", Goods = [Gd(g)], Pops = [], Producers = [], Markets = mk };
        double wr = Catalog.Goods[g].WearRatePerMonth;
        double desired = c.DesiredInventoryCover * 100.0 * (1.0 - wr);
        double gap = (desired - 30.0) / (desired + 30.0 + 1e-9);
        double want = Math.Max(0.0, 1.0 + c.InventoryAdjustGain * gap);
        double desired0 = c.DesiredInventoryCover * 100.0;
        double want0 = Math.Max(0.0, 1.0 + c.InventoryAdjustGain * (desired0 - 30.0) / (desired0 + 30.0 + 1e-9));
        double got = EconomyStep.InventoryAdjust(r, g, c);
        Assert.True(Math.Abs(got - want) <= 1e-9 * want, $"在庫の調整 {got:R}（手 {want:R}・傷みを読まない旧 {want0:R}）");
        Assert.True(Math.Abs(want - want0) > 1e-6, "対照が効かない：傷みの有無で値が同じ");
        Assert.Equal(EconomyStep.RegionWearRate(r, g, c), wr);
    }

    /// <summary>組合の比（UnionBargaining.Prepare）はその月に作った量の比：同じ財の作り手 2 つ（計画は同じ 1・作った量 1 と 0.5）で、
    /// 作った量の比では 2 つ目の付加価値が負（対象外）になり、平均は 1 つ目だけ。突然変異〈計画の比に戻す〉で赤（計画の比では 2 つ目も対象＝平均が変わる）。</summary>
    [Fact]
    public void UnionShareUsesMadeRatio()
    {
        var cfg = NationConfig.Russia().ShallowClone(); cfg.LandOwnership = null;
        var sim = new Simulation(cfg.ToScenario(41), new NullAgent());
        sim.Run(2);
        var w = sim.World; var r = w.Region;
        int np = r.Producers.Count;
        int a = -1, b = -1;
        for (int i = 0; i < np && b < 0; i++)
        {
            var p = r.Producers[i]; if (!p.BuysLabor || p.IsRgo) continue;
            if (a < 0) a = i; else if (r.Producers[i].GoodId != r.Producers[a].GoodId) { b = i; }
        }
        Assert.True(a >= 0 && b >= 0, "前提が崩れた：工場が 2 つ無い");
        // 作り手 a と b はそれぞれの財の〈作った量の和 1.5〉の内の 1 と 0.5（同じ財のもう 1 つの作り手は眠らせた外の分）。計画はどちらも 1。
        var pa = r.Producers[a]; var pb = r.Producers[b];
        int ga = pa.GoodId, gb = pb.GoodId;
        var lz = new byte[np]; Array.Fill(lz, (byte)1); lz[a] = 0; lz[b] = 0;
        var made = new double[np]; var madeSum = new double[Catalog.Goods.Length]; var revenue = new double[Catalog.Goods.Length]; var ic = new double[np];
        pa.Output = 1.0; pb.Output = 1.0; pa.HeadsLastMonth = 1; pb.HeadsLastMonth = 1;
        pa.SubsidyRate = new Share(0.0); pb.SubsidyRate = new Share(0.0);
        made[a] = 1.0; made[b] = 0.5; madeSum[ga] = 1.5; madeSum[gb] = 1.5; revenue[ga] = 90; revenue[gb] = 90; ic[a] = 0; ic[b] = 40;
        var cx = UnionBargaining.Prepare(w, r, np, lz, made, madeSum, revenue, ic);
        // 作った量の比：a＝90×(1÷1.5)＝60（頭 1）・b＝90×(0.5÷1.5)−40＝−10（対象外）→ 平均 60。計画の比なら a＝60・b＝60−40＝20 → 平均 40
        Assert.True(cx.Any);
        double va = 90.0 * (1.0 / 1.5);
        Assert.Equal(BitConverter.DoubleToInt64Bits(va), BitConverter.DoubleToInt64Bits(cx.AvgVaPerHead));
    }

    /// <summary>T11：商人の取り分＝売り上げ×商人の在庫÷(在庫＋その月に作った量)・売上の分け＝その月に作った量の比。
    /// 盤 1 に家具の第 2 の作り手（労働力だけ＝製材に縛られない）と輸入の家具 50・商人の層を置く（小売の取り分は 0＝商人の稼ぎは輸入の捌きだけ）。
    /// 突然変異〈分母を計画の量にする〉〈売上の分けを計画の比に戻す〉で赤。</summary>
    [Fact]
    public void T11_MerchantAndRevenueShareUseMadeQuantity()
    {
        var (r, _, _, py, _) = Board1(0.03);   // 製材が足りない盤（家具の第 1 の作り手は製材に縛られる）
        var py2 = new Producer { GoodId = Y, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 10, Inputs = [new Input(L, 0.5)] };
        r.Producers.Add(py2);
        r.Pops.Add(new Pop { ClassId = 4, ClassName = "商人", IsUrban = true, Size = 10, Savings = new MoneyStock(1e5) });
        r.MerchantPopIndex = r.Pops.Count - 1;
        var c = new Coefficients(); c.MerchantMargin = 0;
        int checkedMonths = 0, cutMonths = 0, splitMonths = 0; double mine = 0;
        for (int t = 0; t < 60; t++)
        {
            r.Markets[Y].ReceiveCargo(50); mine += 50; double had = r.Markets[Y].Stock;   // 前の月に輸入した家具
            EconomyStep.Run(r, c);
            var mk = r.Markets; double p = mk[Y].Price;
            double earned = r.Pops[r.MerchantPopIndex].EarnedPerMonth.Value;
            double made = mk[Y].LastProduced, rev = mk[Y].LastSold * p, h = mine * (mk[Y].PrevStock / had) / (mk[Y].PrevStock + made);   // 商人の量を試験の帳で追う（傷んだ後の在庫に作った量が混ざる）
            double cut = rev * h; mine = h * mk[Y].Stock;
            if (cut > 1e-9) { cutMonths++; Assert.True(Math.Abs(earned - cut) <= 1e-9 * (1 + cut), $"t={t}：商人の稼ぎ {earned:R} が手の値 {cut:R} と違う"); }
            double a1 = py.Output * Fill(r, py), a2 = py2.Output * Fill(r, py2);
            if (py.LastRevenue > 0 && py2.LastRevenue > 0)
            {
                Assert.True(Math.Abs(py.LastRevenue / py2.LastRevenue - a1 / a2) <= 1e-9 * (a1 / a2), $"t={t}：売上の比 {py.LastRevenue / py2.LastRevenue:R} が作った量の比 {a1 / a2:R} と違う");
                if (Math.Abs(a1 / a2 - py.Output / py2.Output) > 1e-3 * (a1 / a2)) splitMonths++;
            }
            checkedMonths++;
        }
        _out.WriteLine($"月 {checkedMonths}・商人の取り分がある月 {cutMonths}・作った量の比が計画の比と違う月 {splitMonths}・製材の配り率 {r.Markets[X].LastRation.Value:G4}・労働力 {r.Markets[L].LastRation.Value:G4}");
        Assert.True(cutMonths >= 30, $"対照が効かない：商人の取り分がある月 {cutMonths}");
        Assert.True(splitMonths >= 30, $"対照が効かない：作った量の比が計画の比と違う月 {splitMonths}");
    }

    /// <summary>T20：家計の順の取り置き（飢饉の盤・予算 60）。冷蔵庫（贅沢）は冷蔵の加工肉（食）の投入なので清算の順で先に来る。
    /// 取り置きがあれば、飢饉の月に冷蔵庫の買いは平時の買いを超えず、平時の食の充足は 1（贅沢を食より先に払わない）。
    /// 〔線 fx/nextfood〕翌月の食の代金を残す決まりが入った後は、この試験は〈取り置きを外す〉突然変異では赤にならない（残したお金で今月の食を買える＝贅沢が食を飢えさせる道が 2 重に塞がった）。取り置きだけを見分けるのは NextFoodKeepTests の石鹸の試験（突然変異 m8 で赤）。</summary>
    [Fact]
    public void T20_FamineReserveKeepsHouseholdOrder()
    {
        int V = Catalog.VegetableId, M = Catalog.MeatId, F = Catalog.RefrigeratorId, PM = Catalog.PreservedMeatId;
        var savF = typeof(Pop).GetField("_savings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        (double fridge, double food) FridgeBuy(bool famine, double budget = 60, double keep = 30)   // 〔線 fx/nextfood〕keep＝翌月の食の代金の分の貯え（下の盤：予算 30 で平時の食が足りる）。食の外の物はその余り 60 で買う
        {
            var mk = Markets(); mk[V].Price = 1.0; mk[M].Price = 1.0; mk[F].Price = 8.0; mk[PM].Price = 3.0; mk[L].Price = 1.0;
            var pl = new Producer { GoodId = L, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 400 };
            var veg = new Producer { GoodId = V, Productivity = 3.0, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 300, IsRgo = true };
            var meat = new Producer { GoodId = M, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 100, IsRgo = true };
            var fr = new Producer { GoodId = F, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 60, Inputs = [new Input(L, 0.5)] };
            var pm = new Producer { GoodId = PM, RecipeName = "冷蔵の加工肉", Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 3, OwnerPopIndex = 3, RentShare = default, Output = 100, Inputs = [new Input(M, 0.6), new Input(F, 0.15), new Input(L, 2.0)] };
            var r = new Region { Discovered = Enumerable.Repeat(true, 4096).ToArray(), Id = 0, Name = "飢饉の盤", Goods = [Gd(V), Gd(PM), Gd(M), Gd(F), Gd(L)], Pops = [Worker(1000), Capi(), Peas(1000), Capi("資本家2")], Producers = [pl, veg, meat, fr, pm], Markets = mk };
            var c = new Coefficients();
            double sum = 0, food = 0;
            for (int t = 0; t < 22; t++)
            {
                if (t == 18 && famine) veg.Productivity *= 0.15;
                if (t >= 18 && famine) r.Markets[V].Stock = 0;
                savF.SetValue(r.Pops[0], new MoneyStock(budget + keep)); savF.SetValue(r.Pops[2], new MoneyStock((budget + keep) * 0.5));
                r.Pops[0].EarnedPerMonth = new MoneyPerMonth(60); r.Pops[2].EarnedPerMonth = new MoneyPerMonth(30);   // (2242) 先月の稼ぎ（贅沢の割り当ての元・予算とは別に毎月同じ）
                EconomyStep.Run(r, c);
                MarketFlow.StepDay(r, c, 30); MarketFlow.StepGoods(r, c, 30);
                if (t >= 18) { sum += r.Markets[F].PopBought is { } pb && pb.Length > 2 ? pb[2] : 0; food += r.Pops[0].FoodNeed > 0 ? r.Pops[0].FoodMet / r.Pops[0].FoodNeed / 4.0 : 0; }
            }
            return (sum, food);
        }
        var (peace, peaceFood) = FridgeBuy(false); var (famineBuy, famineFood) = FridgeBuy(true);
        _out.WriteLine($"冷蔵庫の買い（19〜22 か月目の和・労働者）：平時 {peace:G6}・飢饉 {famineBuy:G6}・食の充足の平均：平時 {peaceFood:G6}・飢饉 {famineFood:G6}");
        Assert.True(peace > 0, "前提が崩れた：平時に冷蔵庫を買わない");
        Assert.True(famineBuy <= peace, $"飢饉の月に冷蔵庫の買い {famineBuy:G6} が平時 {peace:G6} を超えた（贅沢を食より先に払った）");
        // 家計の順：平時は食が足りる＝予算 60 でも食を先に満たす（盤 4〔4-飢〕：組 1.000・取り置きを外すと 0.875）
        Assert.True(peaceFood >= 0.99, $"平時の労働者の食の充足 {peaceFood:G6}（冷蔵庫が先に予算を使った）");
        // 予算を絞った盤（この木の測り：予算 30 で平時の食の充足 1・予算 20 で食の充足 0.71 かつ冷蔵庫 0／取り置きを外した木：予算 30 で 0.67・予算 20 で冷蔵庫 86）
        var (f30, food30) = FridgeBuy(false, 30, 0); var (f20, food20) = FridgeBuy(false, 20, 0);
        _out.WriteLine($"予算 30：冷蔵庫 {f30:G6}・食の充足 {food30:G6}／予算 20：冷蔵庫 {f20:G6}・食の充足 {food20:G6}");
        Assert.True(food30 >= 0.99, $"予算 30 の平時の食の充足 {food30:G6}（贅沢を食より先に払った）");
        Assert.True(food20 < 0.99, "前提が崩れた：予算 20 でも食が足りる盤");
        Assert.True(f20 <= 1e-9, $"食が足りない予算 20 の月に冷蔵庫を {f20:G6} 買った（家計の順の破れ）");
    }

    /// <summary>T21・T22：本番の世界（ロシアの盤・6 か月）で、番人の止める線の列が丸めの桁（作り過ぎ・作り足りない・足りない投入・戻しの合い・帳の合い）・
    /// 前の月の配り率を読んだ作り手 0・0 に留めた量の和が 1e-6 以下。旧の道（作った＝計画）では作り過ぎが正（事前登録の紙の台本で m2060 の生が赤）。</summary>
    [Fact]
    public void T21_RealWorldGuardColumns()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pac_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("prodguard_s");
            var cfg = NationConfig.Russia().ShallowClone(); cfg.LandOwnership = null;
            var sim = new Simulation(cfg.ToScenario(41), new NullAgent());
            sim.Run(6);
            var w = sim.World;
            var tot = new double[17];
            foreach (var r in w.Regions) { var q = Instruments.ProdGuardRaw(w, r); for (int i = 0; i < 17; i++) tot[i] += q[i]; }
            _out.WriteLine($"months={tot[0]} madeV={tot[1]:G6} over={tot[2]:G3} under={tot[3]:G3} got={tot[5]:G6} short={tot[6]:G3} retTie={tot[10]:G3} book={tot[13]:G3}/{tot[14]:G6} lag={tot[15]} clamp={tot[16]:G3}");
            Assert.True(tot[0] > 0 && tot[1] > 0 && tot[5] > 0, "前提が崩れた：数えた月が無い");
            Assert.True(tot[2] <= 1e-9 * tot[1], $"作り過ぎ {tot[2]:G3}");
            Assert.True(tot[3] <= 1e-9 * tot[1], $"作り足りない {tot[3]:G3}");
            Assert.True(tot[6] <= 1e-9 * tot[5], $"足りない投入 {tot[6]:G3}");
            Assert.True(tot[10] <= 1e-9 * tot[5], $"戻しの合い {tot[10]:G3}");
            Assert.True(tot[13] <= 1e-9 * tot[14], $"帳の合い {tot[13]:G3}");
            Assert.Equal(0.0, tot[15]);
            Assert.True(tot[16] <= 1e-6, $"0 に留めた量の和 {tot[16]:G3}");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
    /// <summary>(2065) c304lb2 U1：役務の働き手の失業の分母は計画の和（働き手の側の量）。投入（製材）が届かず作れない月に、教育の層の失業は 1（売れ 0÷計画）。
    /// 対照：製材が足りる同じ盤で、作った教育が売れて失業は 1 より下。突然変異〈分母を LastProduced（作った量）に戻す〉で投入 0 の盤の失業が 0 になり赤。</summary>
    [Fact]
    public void U1_ServiceUnemploymentDenominatorIsPlanNotMade()
    {
        (double unemp, double plan, double made, double sold) Board(double xProd)
        {
            const int EDU = Catalog.EducationId;
            var mk = Markets(); mk[EDU].Price = 10.0; mk[X].Price = 0.5;
            var px = new Producer { GoodId = X, Productivity = xProd, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 100 * xProd };
            var pe = new Producer { GoodId = EDU, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 10, Inputs = [new Input(X, 0.05)] };
            var r = new Region { Discovered = Enumerable.Repeat(true, 4096).ToArray(), Id = 0, Name = "盤U", Goods = [Gd(X), Gd(EDU), Gd(L)], Pops = [Worker(), Capi("教師"), Peas()], Producers = [px, pe], Markets = mk };
            EconomyStep.Run(r, new Coefficients());
            return (r.Pops[1].UnemploymentRate.Value, pe.Output, r.Markets[EDU].LastProduced, r.Markets[EDU].LastSold);
        }
        var none = Board(0.0); var ample = Board(1.0);
        _out.WriteLine($"製材 0：失業 {none.unemp:G6}・計画 {none.plan:G6}・作った {none.made:G6}・売れ {none.sold:G6}／製材あり：失業 {ample.unemp:G6}・計画 {ample.plan:G6}・作った {ample.made:G6}・売れ {ample.sold:G6}");
        Assert.True(none.plan > 1e-6 && none.made == 0.0, $"前提が崩れた：製材 0 の盤で計画 {none.plan} が正でないか作った {none.made} が 0 でない");
        Assert.True(none.unemp > 0.99, $"投入が届かず作れない教育の層の失業が 1 に近くない（{none.unemp}）");
        Assert.True(ample.made > 1e-6 && ample.sold > 1e-6, $"対照が効かない：製材ありの盤で作った {ample.made}・売れ {ample.sold}");
        Assert.True(ample.unemp < 0.99, $"対照が効かない：製材ありの盤で失業が下がらない（{ample.unemp}）");
    }

    /// <summary>(2102) c314lb T22 の盤：T20 の飢饉の盤（FridgeBuy）の写し（同じ盤）。18 か月を予算 60 で温め、19 か月目だけ予算 budget で回し、その月の冷蔵庫の買いと食の充足を返す（軌道の分かれを 1 か月に絞る）。</summary>
    private static (double fridge, double food) FamineBoardBuy(bool famine, double budget)
    {
        int V = Catalog.VegetableId, M = Catalog.MeatId, F = Catalog.RefrigeratorId, PM = Catalog.PreservedMeatId;
        var savF = typeof(Pop).GetField("_savings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var mk = Markets(); mk[V].Price = 1.0; mk[M].Price = 1.0; mk[F].Price = 8.0; mk[PM].Price = 3.0; mk[L].Price = 1.0;
        var pl = new Producer { GoodId = L, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 400 };
        var veg = new Producer { GoodId = V, Productivity = 3.0, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 300, IsRgo = true };
        var meat = new Producer { GoodId = M, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 100, IsRgo = true };
        var fr = new Producer { GoodId = F, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 60, Inputs = [new Input(L, 0.5)] };
        var pm = new Producer { GoodId = PM, RecipeName = "冷蔵の加工肉", Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 3, OwnerPopIndex = 3, RentShare = default, Output = 100, Inputs = [new Input(M, 0.6), new Input(F, 0.15), new Input(L, 2.0)] };
        var r = new Region { Discovered = Enumerable.Repeat(true, 4096).ToArray(), Id = 0, Name = "飢饉の盤", Goods = [Gd(V), Gd(PM), Gd(M), Gd(F), Gd(L)], Pops = [Worker(1000), Capi(), Peas(1000), Capi("資本家2")], Producers = [pl, veg, meat, fr, pm], Markets = mk };
        var c = new Coefficients();
        double sum = 0, food = 0;
        for (int t = 0; t < 19; t++)
        {
            if (t == 18 && famine) veg.Productivity *= 0.15;
            if (t >= 18 && famine) r.Markets[V].Stock = 0;
            double bud = t < 18 ? 60 : budget;
            savF.SetValue(r.Pops[0], new MoneyStock(bud)); savF.SetValue(r.Pops[2], new MoneyStock(bud * 0.5));
            EconomyStep.Run(r, c);
            MarketFlow.StepDay(r, c, 30); MarketFlow.StepGoods(r, c, 30);
            if (t == 18) { sum = r.Markets[F].PopBought is { } pb && pb.Length > 2 ? pb[2] : 0; food = r.Pops[0].FoodNeed > 0 ? r.Pops[0].FoodMet / r.Pops[0].FoodNeed : 0; }
        }
        return (sum, food);
    }

    /// <summary>T22 取り置きの門（版 3 の 5-2）：家計の取り置きは食の満たされない量 u2 で比例に効く＝飢えが始まる予算の折れ目 p0 の両側 p0×(1−1e-6)・p0×(1＋1e-6) で、
    /// 冷蔵庫の買いと食の充足の差が相対 1e-4 以下（値の上で跳ばない）。この盤は在庫が足りる＝1 回目の届かなかった量 FoodUnmet がほぼ 0 で、u2 の項を縛らない
    /// （腕の前の反証役の指摘・突然変異〈u2＞0 の時に満額を取り置く〉はここで緑）＝u2 の式は T23 が縛る。</summary>
    [Fact]
    public void T22_ReserveDoesNotJumpAtKink()
    {
        double lo = 1, hi = 60;   // 19 か月目の予算：1 で食が足りない・60 で足りる
        Assert.True(FamineBoardBuy(false, lo).food < 0.99 && FamineBoardBuy(false, hi).food >= 1.0, $"前提が崩れた：折れ目が 1〜60 の間に無い（{FamineBoardBuy(false, lo).food:R}・{FamineBoardBuy(false, hi).food:R}）");
        for (int i = 0; i < 40; i++) { double mid = 0.5 * (lo + hi); if (FamineBoardBuy(false, mid).food >= 1.0) hi = mid; else lo = mid; }   // 折れ目＝食の満たされない量 u2 が 0 から正へ移る予算
        double p0 = hi;
        var a = FamineBoardBuy(false, p0 * (1 - 1e-6)); var b = FamineBoardBuy(false, p0 * (1 + 1e-6));
        _out.WriteLine($"折れ目 p0 {p0:R}：下 冷蔵庫 {a.fridge:R}・食 {a.food:R}／上 冷蔵庫 {b.fridge:R}・食 {b.food:R}");
        double scaleF = Math.Max(1e-9, Math.Max(Math.Abs(a.fridge), Math.Abs(b.fridge)));
        Assert.True(Math.Abs(a.fridge - b.fridge) <= 1e-4 * Math.Max(scaleF, 1.0), $"折れ目の両側で冷蔵庫の買いが跳んだ（{a.fridge:R}→{b.fridge:R}）");
        Assert.True(Math.Abs(a.food - b.food) <= 1e-4 * Math.Max(a.food, b.food), $"折れ目の両側で食の充足が跳んだ（{a.food:R}→{b.food:R}）");
    }

    /// <summary>(2102) c314lb T23：取り置きの食の 2 回目の見込み u2＝min(1 回目の届かなかった量 FoodUnmet, 残りの必要 F2R)×留めの単価（名のある例外 2・EconomyStep.ReserveFor）。
    /// 盤を試験の中で置く（作業欄を手で書き、清算の順で前に未清算の財が無い＝食の 2 回目だけが残る位置）。期待値は手の数（同じ出所から作らない）。
    /// 突然変異〈u2＞0 の時に満額 F2R を取り置く〉（M8）・〈u2 の行を外す〉・〈min を max に〉で赤。</summary>
    [Fact]
    public void T23_ReserveSecondFoodRoundIsMinOfUnmetAndRemaining()
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
        var scT = typeof(EconomyStep).GetNestedType("Scratch", bf)!;
        var mi = typeof(EconomyStep).GetMethod("ReserveFor", bf)!;
        (bool on, double res) Call(double unmet, double remain, double hold, bool p2Done, int f2Food)
        {
            var sc = Activator.CreateInstance(scT, nonPublic: true)!;
            scT.GetField("PosC")!.SetValue(sc, new int[4096]);   // 冷蔵庫は家計の順の 0 番＝前に財が無い
            scT.GetField("FoodUnmet")!.SetValue(sc, new[] { unmet });
            scT.GetField("F2R")!.SetValue(sc, new[] { remain });
            scT.GetField("Res")!.SetValue(sc, new[] { double.NaN });
            scT.GetField("F2HoldBp")!.SetValue(sc, hold);
            var r = new Region { Discovered = Enumerable.Repeat(true, 4096).ToArray(), Id = 0, Name = "盤R", Goods = [Gd(Catalog.RefrigeratorId)], Pops = [Worker()], Markets = Markets() };
            var args = new object?[] { r, Catalog.RefrigeratorId, Array.Empty<Good>(), f2Food, 1, p2Done, sc, new Coefficients(), new bool[4096], null, 0L };
            bool on = (bool)mi.Invoke(null, args)!;
            return (on, ((double[])scT.GetField("Res")!.GetValue(sc)!)[0]);
        }
        var a = Call(2.0, 5.0, 3.0, false, 0);    // 1 回目の届かなかった量が縛る：2×3＝6
        var b = Call(5.0, 2.0, 3.0, false, 0);    // 残りの必要が縛る：2×3＝6
        var c = Call(2.0, -1.0, 3.0, false, 0);   // 残りの必要が負（買った量の丸め）＝取り置かない
        var d = Call(2.0, 5.0, 3.0, true, 0);     // 食の 2 回目が済んだ＝未清算の財も無い＝取り置かない
        var e = Call(2.0, 5.0, 3.0, false, 1);    // 食の 2 回目は家計の順で後ろ＝取り置かない
        _out.WriteLine($"a {a}・b {b}・c {c}・d {d}・e {e}");
        Assert.True(a.on && a.res == 6.0, $"FoodUnmet が縛る盤で取り置き {a.res:R}（手の数 6）");
        Assert.True(b.on && b.res == 6.0, $"F2R が縛る盤で取り置き {b.res:R}（手の数 6）");
        Assert.True(c.on && c.res == 0.0, $"残りの必要が負の盤で取り置き {c.res:R}（手の数 0）");
        Assert.False(d.on, "食の 2 回目が済んだ盤で取り置いた");
        Assert.False(e.on, "食の 2 回目が後ろの盤で取り置いた");
    }

    // ===== (2102) c314lb 線 B（版 5 の形 L0R）の機構の試験：2 段目の比（T18a〜T18d）と作った量の読み手（T19）=====
    // 事前登録 measurements/m2102_20261220_prereg_lb.txt の 6.・突然変異の表は m2102_20261220_mut_lb.txt。

    /// <summary>手の式の 2 段目の比＝min(1, (av0＋made−r1×cycOrd)÷(tot−cycOrd))（輪の外の買い手＝機械の労働力ができた後の普通の清算）。</summary>
    private static (double r1, double stage2, double made, double mPrime) HandTwoStage(double av0, double tot, double cyc, double machSeen, double made)
    {
        double mPrime = Math.Min(machSeen, tot - cyc);
        double den = tot - mPrime;
        double r1 = den > 1e-12 ? Math.Min(1.0, av0 / den) : 1.0;
        double st2 = Math.Min(1.0, (av0 + made - r1 * cyc) / (tot - cyc));
        return (r1, st2, made, mPrime);
    }

    /// <summary>T18a・T18b：輪の盤 C で、輪の外の買い手（家具）の労働の配り率が手の式の 2 段目の比と相対 1e-12 で合う。
    /// (a) 石炭が足りる盤（機械の労働力が作れる）・(b) 石炭を切った盤（made＜r1×M′）では 2 段目の比が r1 より低い月がある。
    /// 突然変異〈M′ を 0 に置く〉〈2 段目の比を r1 に置く〉で赤。</summary>
    [Theory]
    [InlineData(2.0, "a")]
    [InlineData(0.02, "b")]
    public void T18ab_LaborStage2RatioMatchesHandFormula(double coalProd, string tag)
    {
        var (r, human, mach, coal, elec, furn) = BoardC(coalProd, 0.3, 0.5);
        var c = new Coefficients();
        int checkedM = 0, below = 0;
        for (int t = 0; t < 120; t++)
        {
            double machFillPrev = mach.LastInputFill;
            EconomyStep.Run(r, c);
            var mk = r.Markets;
            if (elec.Output < c.ReignitionDemandFrac.Value * elec.DesiredOutput || furn.Output < c.ReignitionDemandFrac.Value * furn.DesiredOutput) continue;   // 再点火の注文のある月は手の計算の外
            double av0 = mk[L].PrevStock + human.Output;
            double tot = elec.Output * 0.5 + furn.Output * 2.0;
            double cyc = elec.Output * 0.5;
            if (!(tot - cyc > 1e-12)) continue;
            double made = mach.Output * mach.LastInputFill;   // その月に作った機械の労働力（月の締めの後の欄）
            var h = HandTwoStage(av0, tot, cyc, mach.Output * machFillPrev, made);
            double got = mk[L].LastRation.Value;
            Assert.True(Math.Abs(got - h.stage2) <= 1e-12 * Math.Max(1e-300, h.stage2), $"{tag} t={t}：輪の外の配り率 {got:R} が手の 2 段目の比 {h.stage2:R}（r1 {h.r1:R}・made {made:R}・M′ {h.mPrime:R}）と合わない");
            // (2102) 後半・腕の前の反証役の指摘：労働力の保存（T8 と同じ形）＝売れた量＝輪の作り手（電力）が使った量 Output×0.5×min(石炭の配り率, 手の r1)＋輪の外（家具）の Output×2×2 段目の比
            double used = elec.Output * 0.5 * Math.Min(mk[COAL].LastRation.Value, h.r1) + furn.Output * 2.0 * got;
            Assert.True(Math.Abs(mk[L].LastSold - used) <= 1e-12 * (1 + used), $"{tag} t={t}：労働力の売れ {mk[L].LastSold:R} が使った量 {used:R} と合わない");
            checkedM++;
            if (h.r1 < 1.0 && got < h.r1 - 1e-9) below++;
        }
        _out.WriteLine($"{tag}：調べた月 {checkedM}・2 段目が r1 より低い月 {below}");
        Assert.True(checkedM >= 30, $"{tag}：対照が効かない：調べた月 {checkedM}");
        if (tag == "b") Assert.True(below >= 1, $"b：機械の労働力が作れない盤で 2 段目が r1 より低い月が無い（{below}）");
    }

    /// <summary>T18c・T18d：機械の労働力の作り手の前の月の届いた比を 0.5 に置いた月、輪の財（電力）の充足が〈mach＝計画×0.5〉の r1 と相対 1e-12 で合い（d）、
    /// 計画の和で読んだ r1 とは違う（対照）。電力の受け取る比は r1（c：充足＝min(石炭の配り率, r1)）。突然変異〈mach を計画の和に戻す〉で赤。</summary>
    [Fact]
    public void T18cd_MachReadsPlanTimesPrevFill()
    {
        var (r, human, mach, coal, elec, furn) = BoardC(2.0, 0.3, 0.5);
        var c = new Coefficients();
        for (int t = 0; t < 24; t++) EconomyStep.Run(r, c);
        int checkedM = 0, differ = 0;
        for (int t = 0; t < 24; t++)
        {
            mach.LastInputFill = 0.5;   // 盤を試験の中で置く：前の月の届いた比
            EconomyStep.Run(r, c);
            var mk = r.Markets;
            if (elec.Output < c.ReignitionDemandFrac.Value * elec.DesiredOutput || furn.Output < c.ReignitionDemandFrac.Value * furn.DesiredOutput) continue;
            double av0 = mk[L].PrevStock + human.Output;
            double tot = elec.Output * 0.5 + furn.Output * 2.0;
            double cyc = elec.Output * 0.5;
            var h = HandTwoStage(av0, tot, cyc, mach.Output * 0.5, 0);
            var hp = HandTwoStage(av0, tot, cyc, mach.Output, 0);
            double want = Math.Min(Math.Min(1.0, mk[COAL].LastRation.Value), h.r1);
            Assert.True(Math.Abs(elec.LastInputFill - want) <= 1e-12 * Math.Max(1e-300, want), $"t={t}：電力の充足 {elec.LastInputFill:R} が mach＝計画×0.5 の r1 {h.r1:R} と合わない（計画で読んだ r1 {hp.r1:R}）");
            checkedM++;
            if (Math.Abs(h.r1 - hp.r1) > 1e-9 && mk[COAL].LastRation.Value >= 1.0) differ++;
        }
        _out.WriteLine($"調べた月 {checkedM}・計画で読んだ r1 と違う月 {differ}");
        Assert.True(checkedM >= 12, $"対照が効かない：調べた月 {checkedM}");
        Assert.True(differ >= 6, $"対照が効かない：前の月の比 0.5 が r1 を動かした月 {differ}");
    }

    private static (World w, Region r, int g, Producer a, Producer b) SalesBoard(double fillA, double fillB)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(2);
        var w = sim.World;
        var r = w.Regions.First(x => x.InvestorPopIndex >= 0 && x.InvestorPopIndex < x.Pops.Count && x.MerchantPopIndex >= 0 && x.MerchantPopIndex < x.Pops.Count && x.Pops[x.MerchantPopIndex].Size > 1e-9 && x.Pops.Count >= 3);
        int g = Enumerable.Range(0, r.Markets.Length).First(i => i != Catalog.LaborId && !r.Producers.Any(p => p.GoodId == i));   // その州に売り手の作り手が居ない財
        int labor = Enumerable.Range(0, r.Pops.Count).First(i => i != r.InvestorPopIndex && i != r.MerchantPopIndex);
        Producer Make(double output, double fill) => new() { GoodId = g, Output = output, LastInputFill = fill, OwnerPopIndex = r.InvestorPopIndex, LaborPopIndex = labor, RentShare = new Share(0.4), IsRgo = false, LastRevenue = 10, LastCost = 4 };
        var a = Make(3.0, fillA); var b = Make(1.0, fillB);
        r.Producers.Add(a); r.Producers.Add(b);
        return (w, r, g, a, b);
    }

    /// <summary>T19a：売上の分け（PaySales）は作った量の比＝計画が正で届いた比 0 の作り手の取り分は 0・届いた比 1 の作り手が全額。
    /// 突然変異〈MadeOutput の中身を Output に戻す〉〈売上の分けの重みを計画に戻す〉で赤（0 の作り手が 75 を受ける）。</summary>
    [Fact]
    public void T19a_SalesSplitGivesZeroToUnmadeProducer()
    {
        var (w, r, g, a, b) = SalesBoard(0.0, 1.0);
        Assert.True(a.Output > 0 && a.LastInputFill == 0 && b.LastInputFill == 1, "前提が崩れた");
        double ra = a.LastRevenue, rb = b.LastRevenue;
        double moved = InternationalMarket.PaySales((null, null), r, g, 100.0, w);
        Assert.True(Math.Abs(moved - 100.0) <= 1e-12 * 100.0, $"移した額 {moved:R}");
        Assert.Equal(ra, a.LastRevenue);
        Assert.True(Math.Abs((b.LastRevenue - rb) - 100.0) <= 1e-12 * 100.0, $"届いた比 1 の作り手の売上の増え {b.LastRevenue - rb:R} が 100 でない");
    }

    /// <summary>T19f：州の全ての売り手の届いた比が 0 の盤（作った量の和 0）で、売上は商人の層へ回り、その額が売上と相対 1e-12 で合う。
    /// 盤の前提：州の商人の層の頭数 Size が 1e-9 を越える。突然変異〈商人の層へ回す道を壊す〉で赤。</summary>
    [Fact]
    public void T19f_AllUnmadeSalesGoToMerchant()
    {
        var (w, r, g, a, b) = SalesBoard(0.0, 0.0);
        var mp = r.Pops[r.MerchantPopIndex];
        Assert.True(mp.Size > 1e-9 && a.Output > 0 && b.Output > 0, "前提が崩れた：商人の層が空か計画が 0");
        double m0 = mp.Savings.Value, ra = a.LastRevenue, rb = b.LastRevenue;
        double moved = InternationalMarket.PaySales((null, null), r, g, 100.0, w);
        Assert.True(Math.Abs(moved - 100.0) <= 1e-12 * 100.0, $"移した額 {moved:R}");
        Assert.True(Math.Abs((mp.Savings.Value - m0) - 100.0) <= 1e-12 * Math.Max(100.0, Math.Abs(m0)), $"商人の層の貯えの増え {mp.Savings.Value - m0:R} が売上 100 と合わない");
        Assert.Equal(ra, a.LastRevenue); Assert.Equal(rb, b.LastRevenue);
    }

    /// <summary>T19e：来月の産出の見込み（InternationalMarket.A1PHat・BilateralMarket.cs）は届いた比を掛ける＝届いた比 0 の作り手は足さない・0.5 は 1 の半分・写しが無い作り手は作った量（計画×比）。
    /// 盤の前提：T1Base が正かつ LastInputFill が 1 未満の作り手を含む。突然変異〈BilateralMarket.cs:329 の × LastInputFill を外す〉〈MadeOutput を Output に戻す〉で赤。</summary>
    [Fact]
    public void T19e_NextMonthForecastUsesFill()
    {
        var cn = new Coefficients();
        Producer P(double fill) => new() { GoodId = X, Output = 8, T1Base = 10, T1OutPrev = 5, T1Mc = 0.1, LastInputFill = fill, MarginalCost = 0.1, Productivity = 1.0 };
        double Hat(params Producer[] ps) { long cnt = 0; return InternationalMarket.A1PHat(ps, [0, ps.Length], 0, 2.0, cn, ref cnt); }
        var p0 = P(0.0); var pH = P(0.5); var p1 = P(1.0);
        Assert.True(pH.T1Base > 0 && pH.LastInputFill < 1, "前提が崩れた");
        double full = Hat(p1);
        Assert.True(full > 0, $"前提が崩れた：届いた比 1 の見込みが正でない {full:R}");
        Assert.Equal(0.0, Hat(p0));
        Assert.True(Math.Abs(Hat(pH) - 0.5 * full) <= 1e-12 * full, $"届いた比 0.5 の見込み {Hat(pH):R} が 1 の半分 {0.5 * full:R} でない");
        var bare = new Producer { GoodId = X, Output = 4, LastInputFill = 0.25 };   // 写しが無い作り手（T1Base・T1OutPrev・T1Mc が 0）
        Assert.Equal(1.0, Hat(bare));
        // 計器の写し（Instruments.T1PHat・InstrumentsBuyShadow.cs）も同じ：届いた比 0 の作り手だけの州で 0・全ての作り手の州でエンジンの和と相対 1e-12（突然変異〈計器の × LastInputFill を外す〉で赤）
        Region Rg(params Producer[] ps) => new() { Id = 0, Name = "見込みの盤", Goods = [Gd(X)], Pops = [Worker()], Producers = [.. ps], Markets = Markets() };
        Assert.Equal(0.0, Instruments.T1PHat(Rg(P(0.0)), X, cn, 2.0));
        double eng = Hat(P(0.0), P(0.5), P(1.0), new Producer { GoodId = X, Output = 4, LastInputFill = 0.25 });
        double ins = Instruments.T1PHat(Rg(P(0.0), P(0.5), P(1.0), new Producer { GoodId = X, Output = 4, LastInputFill = 0.25 }), X, cn, 2.0);
        Assert.True(Math.Abs(ins - eng) <= 1e-12 * eng, $"計器の写し {ins:R} がエンジンの見込み {eng:R} と合わない");
    }

    private static (Simulation sim, Region r, Producer p) SimPick(Func<Region, Producer, bool> pick)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(2);
        foreach (var r in sim.World.Regions) foreach (var p in r.Producers) if (pick(r, p)) return (sim, r, p);
        throw new Xunit.Sdk.XunitException("前提が崩れた：選ぶ作り手が無い");
    }

    /// <summary>T19c：国内総生産（World.GdpPerMonth）は作った量を読む＝届いた比 0 の作り手の盤 B と、同じ作り手の計画を 0 にした盤 C がビットで同じ・元の盤より小さい。
    /// 突然変異〈MadeOutput を Output に戻す〉で赤。</summary>
    [Fact]
    public void T19c_GdpCountsMadeNotPlan()
    {
        static bool Pick(Region r, Producer p) { var gd = r.GoodOf(p.GoodId); return gd is not null && gd.Tier != GoodTier.Service && gd.RefPrice > 0 && p.Output > 1e-3 && p.LastInputFill > 0.5; }
        var (sb, rb, pb) = SimPick(Pick); var (sc, rc, pc) = SimPick(Pick);
        Assert.Equal(pb.GoodId, pc.GoodId);
        double g0 = sb.World.GdpPerMonth.Value;
        pb.LastInputFill = 0; rb.GdpVersion++;   // 月の締めの書きと同じく写しを古くする
        pc.Output = 0; rc.GdpVersion++;
        double gB = sb.World.GdpPerMonth.Value, gC = sc.World.GdpPerMonth.Value;
        Assert.Equal(BitConverter.DoubleToInt64Bits(gC), BitConverter.DoubleToInt64Bits(gB));
        Assert.True(gB < g0, $"対照が効かない：作り手の産出が国内総生産に入っていない（前 {g0:R}・後 {gB:R}）");
    }

    /// <summary>T19b：鉱床の掘り減り（Simulation.StepMineralDeposits）は作った量を読む＝届いた比 0 の鉱物の作り手の盤 B と、同じ作り手の計画を 0 にした盤 C で鉱床がビットで同じ。
    /// 対照：計画のままの盤 A とは違う。突然変異〈MadeOutput を Output に戻す〉で赤。</summary>
    [Fact]
    public void T19b_DepositDepletionCountsMadeNotPlan()
    {
        static bool Pick(Region r, Producer p) => Region.MineralSlot(p.GoodId) >= 0 && p.Output > 1e-3 && p.DesiredOutput > 1e-3 && r.Producers.Count(q => Region.MineralSlot(q.GoodId) == Region.MineralSlot(p.GoodId)) == 1;
        var (sa, ra, pa) = SimPick(Pick); var (sb, rb, pb) = SimPick(Pick); var (sc, rc, pc) = SimPick(Pick);
        foreach (var sm in new[] { sa, sb, sc }) { sm.World.WarmupFrozen = false; sm.World.Diplomacy = new Diplomacy(); }   // 掘り減りの段の門を開ける（MineralDepositTests と同じ置き方）
        pb.LastInputFill = 0; pc.Output = 0;
        var step = typeof(Simulation).GetMethod("StepMineralDeposits", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        foreach (var s in new[] { sa, sb, sc }) { step.Invoke(s, null); }
        int k = Region.MineralSlot(pa.GoodId);
        static double Dep(Region r, int k) => r.MineralMined is { } d ? d[k] : 0.0;   // 欄が無い州は 0（掘っていない）
        Assert.True(ra.MineralMined is not null, "前提が崩れた：計画のままの盤でも鉱床が無い（掘り減りの段が回っていない）");
        Assert.Equal(BitConverter.DoubleToInt64Bits(Dep(rc, k)), BitConverter.DoubleToInt64Bits(Dep(rb, k)));
        Assert.NotEqual(BitConverter.DoubleToInt64Bits(Dep(ra, k)), BitConverter.DoubleToInt64Bits(Dep(rb, k)));
    }

    /// <summary>T19d：造幣（Simulation.MintGold）は作った量を読む＝州に手で置いた金属の作り手が届いた比 0 の盤 B と、計画 0 の盤 C で、州の層の貯えと造幣の累計がビットで同じ。
    /// 対照：届いた比 1 の盤 A とは違う（輸入の分け impShare が作った量の和で替わる）。突然変異〈MadeOutput を Output に戻す〉で赤。</summary>
    [Fact]
    public void T19d_MintCountsMadeNotPlan()
    {
        (Simulation sim, Region r) Build(double output, double fill)
        {
            var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
            sim.Run(2);
            var w = sim.World;
            int metal = w.MonetaryLaw == MonetaryStandardLaw.Silver ? Catalog.SilverId : Catalog.GoldOreId;
            var r = w.Regions.First(x => x.MerchantPopIndex >= 0 && x.MerchantPopIndex < x.Pops.Count && x.Pops[x.MerchantPopIndex].Size > 1e-9 && x.InvestorPopIndex >= 0 && x.InvestorPopIndex < x.Pops.Count && metal < x.Markets.Length);
            foreach (var p in r.Producers) if (p.GoodId == metal) p.Output = 0;   // 州の金属の作り手は手で置く 1 本だけ
            int labor = Enumerable.Range(0, r.Pops.Count).First(i => i != r.InvestorPopIndex && i != r.MerchantPopIndex);
            r.Producers.Add(new Producer { GoodId = metal, Output = output, LastInputFill = fill, OwnerPopIndex = r.InvestorPopIndex, LaborPopIndex = labor, RentShare = new Share(0.4), IsRgo = true });
            var m = r.Markets[metal]; m.Stock = 1000; m.Price = 1e-6; m.LastProduced = 5; m.PrevImport = 0; m.LastImport = 5;   // 床の道（値段が平価より低い）で引き取る盤
            return (sim, r);
        }
        var (sa, ra) = Build(5, 1.0); var (sb, rb) = Build(5, 0.0); var (sc, rc) = Build(0, 1.0);
        Assert.True(sa.World.MonetaryLaw != MonetaryStandardLaw.Fiat, "前提が崩れた：不換の国（造幣しない）");
        var mint = typeof(Simulation).GetMethod("MintGold", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        double a0 = sa.World.CumulativeGoldMinted.Value;
        foreach (var sm in new[] { sa, sb, sc }) mint.Invoke(sm, null);
        Assert.True(sa.World.CumulativeGoldMinted.Value != a0, "前提が崩れた：造幣が起きていない");
        Assert.Equal(BitConverter.DoubleToInt64Bits(sc.World.CumulativeGoldMinted.Value), BitConverter.DoubleToInt64Bits(sb.World.CumulativeGoldMinted.Value));
        bool diffA = false;
        for (int i = 0; i < rb.Pops.Count; i++)
        {
            Assert.Equal(BitConverter.DoubleToInt64Bits(rc.Pops[i].Savings.Value), BitConverter.DoubleToInt64Bits(rb.Pops[i].Savings.Value));
            if (BitConverter.DoubleToInt64Bits(ra.Pops[i].Savings.Value) != BitConverter.DoubleToInt64Bits(rb.Pops[i].Savings.Value)) diffA = true;
        }
        Assert.True(diffA, "対照が効かない：届いた比 1 の盤と層の貯えが同じ");
    }
}
