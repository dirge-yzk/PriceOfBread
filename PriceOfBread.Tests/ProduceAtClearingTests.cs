using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(2061) c303lb 線 B（台帳 A110・形 S・腕 D）：その月に届いた投入で作った量だけを売る。
/// 投入を持つ作り手は自分の財の清算の直前に〈計画×その月の届いた比の最小〉を作り、同じ清算で売る。使わなかった投入は売り手の在庫へ戻す。
/// 輪の財の作り手の労働力は 1 段目の比 r1（名のある例外 1）・家計の順の取り置き（名のある例外 2）・売上の分けと組合の比はその月に作った量の比・望む在庫は州の傷みを読む。
/// 盤面は試験の中で置く（事前登録 measurements/m2061_20261219_prereg_lb.txt・突然変異の表は m2061_20261219_mut_lb.txt）。</summary>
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
        int bound = 0, denDiff = 0;
        for (int t = 0; t < 120; t++)
        {
            EconomyStep.Run(r, c);
            var mk = r.Markets;
            foreach (var s in new[] { elec, furn }) Assert.True(s.Output >= c.ReignitionDemandFrac.Value * s.DesiredOutput, "前提が崩れた：再点火の注文がある（手の計算の外）");
            double av0 = mk[L].PrevStock + human.Output;
            double tot = elec.Output * 0.5 + furn.Output * 2.0;
            double cyc = elec.Output * 0.5;
            double machPlan = mach.Output;
            double den = tot - Math.Min(machPlan, tot - cyc);
            double r1 = den > 1e-12 ? Math.Min(1.0, av0 / den) : 1.0;
            double r1Wrong = tot > 1e-12 ? Math.Min(1.0, av0 / tot) : 1.0;   // 分母を全ての注文にした比（対照）
            double want = Math.Min(Math.Min(1.0, mk[COAL].LastRation.Value), r1);
            Assert.True(Math.Abs(elec.LastInputFill - want) <= 1e-12 * want, $"t={t}：電力の充足 {elec.LastInputFill:R} が手の r1 {r1:R}（石炭 {mk[COAL].LastRation.Value:R}）と合わない");
            Assert.Equal(BitConverter.DoubleToInt64Bits(elec.Output * elec.LastInputFill), BitConverter.DoubleToInt64Bits(mk[E].LastProduced));
            if (t < 4 || t % 20 == 0) _out.WriteLine($"t={t} av0={av0:G6} tot={tot:G6} cyc={cyc:G6} mach={machPlan:G6} r1={r1:G6} 石炭={mk[COAL].LastRation.Value:G6} 人力={human.Output:G6} 家具={furn.Output:G6} 電力={elec.Output:G6}");
            if (r1 < 1.0 && mk[COAL].LastRation.Value >= 1.0) bound++;
            if (r1 < 1.0 && Math.Abs(r1Wrong - r1) > 1e-6 * r1) denDiff++;
        }
        _out.WriteLine($"r1 が電力を縛った月 {bound}・分母を全ての注文にした比と違った月 {denDiff}");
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
        var made = new double[np]; var madeSum = new double[Catalog.Goods.Length]; var revenue = new double[Catalog.Goods.Length]; var cnt = new int[Catalog.Goods.Length]; var ic = new double[np];
        pa.Output = 1.0; pb.Output = 1.0; pa.HeadsLastMonth = 1; pb.HeadsLastMonth = 1;
        pa.SubsidyRate = new Share(0.0); pb.SubsidyRate = new Share(0.0);
        made[a] = 1.0; made[b] = 0.5; madeSum[ga] = 1.5; madeSum[gb] = 1.5; cnt[ga] = 2; cnt[gb] = 2; revenue[ga] = 90; revenue[gb] = 90; ic[a] = 0; ic[b] = 40;
        var cx = UnionBargaining.Prepare(w, r, np, lz, made, madeSum, cnt, revenue, ic);
        // 作った量の比：a＝90×(1÷1.5)＝60（頭 1）・b＝90×(0.5÷1.5)−40＝−10（対象外）→ 平均 60。計画の比なら a＝60・b＝60−40＝20 → 平均 40
        Assert.True(cx.Any);
        double va = 90.0 * (1.0 / 1.5);
        Assert.Equal(BitConverter.DoubleToInt64Bits(va), BitConverter.DoubleToInt64Bits(cx.AvgVaPerHead));
    }

    /// <summary>T11：商人の国内の値＝その月に作った量×値段（輸入の在庫を売った分だけが商人へ）・売上の分け＝その月に作った量の比。
    /// 盤 1 に家具の第 2 の作り手（労働力だけ＝製材に縛られない）と輸入の家具 50・商人の層を置く（小売の取り分は 0＝商人の稼ぎは輸入の捌きだけ）。
    /// 突然変異〈商人の国内の値を計画に戻す〉〈売上の分けを計画の比に戻す〉で赤。</summary>
    [Fact]
    public void T11_MerchantAndRevenueShareUseMadeQuantity()
    {
        var (r, _, _, py, _) = Board1(0.03);   // 製材が足りない盤（家具の第 1 の作り手は製材に縛られる）
        var py2 = new Producer { GoodId = Y, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 10, Inputs = [new Input(L, 0.5)] };
        r.Producers.Add(py2);
        r.Pops.Add(new Pop { ClassId = 4, ClassName = "商人", IsUrban = true, Size = 10, Savings = new MoneyStock(1e5) });
        r.MerchantPopIndex = r.Pops.Count - 1;
        var c = new Coefficients(); c.MerchantMargin = 0;
        int checkedMonths = 0, cutMonths = 0, splitMonths = 0;
        for (int t = 0; t < 60; t++)
        {
            r.Markets[Y].LastImport = 50; r.Markets[Y].Stock += 50;   // 前の月に輸入した家具（次の Run の頭で PrevImport へ写る）
            EconomyStep.Run(r, c);
            var mk = r.Markets; double p = mk[Y].Price;
            double earned = r.Pops[r.MerchantPopIndex].EarnedPerMonth.Value;
            double domestic = mk[Y].LastProduced * p, rev = mk[Y].LastSold * p, imp = (mk[Y].PrevImport + mk[Y].LastImport) * p;
            double cut = Math.Min(rev - domestic, imp);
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
    /// 取り置きがあれば、飢饉の月に冷蔵庫の買いは平時の買いを超えず、平時の食の充足は 1（贅沢を食より先に払わない）。突然変異〈取り置きを外す〉で赤（盤 4 の数：組 5.29≦20.54・外す 23.30＞23.18）。</summary>
    [Fact]
    public void T20_FamineReserveKeepsHouseholdOrder()
    {
        int V = Catalog.VegetableId, M = Catalog.MeatId, F = Catalog.RefrigeratorId, PM = Catalog.PreservedMeatId;
        var savF = typeof(Pop).GetField("_savings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        (double fridge, double food) FridgeBuy(bool famine, double budget = 60)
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
                savF.SetValue(r.Pops[0], new MoneyStock(budget)); savF.SetValue(r.Pops[2], new MoneyStock(budget * 0.5));
                EconomyStep.Run(r, c);
                MarketFlow.StepDay(r, c, 30);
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
        var (f30, food30) = FridgeBuy(false, 30); var (f20, food20) = FridgeBuy(false, 20);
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
}
