using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/shiplux：商船の代金と乗組の賃金の見込みを、払い手（商人・居ない州は投資家）の贅沢の割り当てから月に 1 度だけ引く（事前登録 measurements/fx_shiplux_20270101_prereg.txt の 2・設計 root0101_shiplux.md の 7 節）。
/// 割り当ての盤は LuxuryResidualTests の 1 州（値段は全部 1・贅沢と家事奉仕は 5：1）、見込みの盤は ShipCrewTests のフランス（港 A・B だけに貯蓄）。期待は手の数。</summary>
[Collection("Instruments")]
public class ShipLuxuryTests
{
    private const int Sail = Catalog.SailingShipId, Lab = Catalog.LaborId, N = Catalog.ClothingId, MerchantClass = 10;
    private static void Near(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(got - want) <= tol * Math.Max(1e-9, Math.Abs(want)), $"{what}：期待 {want:R}・実際 {got:R}");
    /// <summary>商人の流通の取り分を 0 に置く（買い値＝値段 1。取り分が付くと同じ割り当てで量だけが減り、手の数が見えない）。</summary>
    private static Coefficients Flat => new() { MerchantMargin = 0 };
    private static Pop Merchant(double earned = 100, double savings = 1e6) => new() { ClassId = MerchantClass, ClassName = "商人", IsUrban = true, Size = 1, Savings = new MoneyStock(savings), EarnedPerMonth = new MoneyPerMonth(earned) };
    private static void Left(Region r, double left, string what) => LuxuryResidualTests.Orders(r, left * 5 / 6, left / 6, what);
    private static double Held(Region r) => r.Pops[r.MerchantPopIndex].Savings.Value;

    /// <summary>注文を手で置く：州 r の帆船 q 隻（港までの運賃の率 fr・見込みの元 seen）。</summary>
    private static Transport.ShipOrder Row(Region r, double q, double fr, double seen) => new(r, [q, 0], new(r, 0, fr, 0, 0, 0, 0), [seen, 0]);
    private static Transport.ShipOrders Orders(Transport.ShipOrder[] rows, params (Region R, double Q)[] crew) => new([.. rows], [30, 75], 0, 0, [.. crew]);

    [Theory]
    [InlineData(12, 38)]
    [InlineData(60, 0)]   // D4 船が残りを超える月は贅沢だけが 0
    [InlineData(0, 50)]
    public void D1とD4_商人の残りから船の分を1度だけ引き_必需は変わらず_翌月へ持ち越さない(double ship, double left)
    {
        var (r, p) = LuxuryResidualTests.Board(who: Merchant()); r.MerchantPopIndex = 0;
        EconomyStep.Run(r, Flat, taxClaims: [10], shipDue: ship); Left(r, left, $"船 {ship}"); Near(40, r.Markets[N].PopBought![MerchantClass], "必需の量");
        p.EarnedPerMonth = new MoneyPerMonth(100); EconomyStep.Run(r, Flat, taxClaims: [10]); Left(r, 50, "船の無い翌月");
    }

    /// <summary>D2：商人の居る州の貴族は払い手でない＝残り 50 のまま（商人は稼ぎ 0 で贅沢の注文が無い）。</summary>
    [Fact]
    public void D2_払い手でない層からは引かない()
    {
        var (r, _) = LuxuryResidualTests.Board(); r.Pops = [.. r.Pops, Merchant(0)]; r.MerchantPopIndex = 1;
        EconomyStep.Run(r, Flat, taxClaims: [10, 0], shipDue: 12); Left(r, 50, "貴族");
    }

    /// <summary>D3：商人の居ない州は投資家が払い手。建設 20・船 8 → 100−10−40−20−8＝22。港の月割 12・船 8 → 100−30−40−12−8＝10。</summary>
    [Fact]
    public void D3_商人の居ない州は投資家から_建設と港と船を1回ずつ引く()
    {
        var r = LuxuryResidualTests.Wanting(LuxuryResidualTests.InvestorBoard(100, 40, 1e6), 20); EconomyStep.Run(r, new Coefficients(), taxClaims: [10], shipDue: 8); Left(r, 22, "建設と船");
        var w = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789).Nations[0].World; w.Discovered = Enumerable.Repeat(true, Math.Max(4096, w.Discovered?.Length ?? 0)).ToArray(); w.WarmupFrozen = false;
        var (q, _) = LuxuryResidualTests.Board(100, 40, 36 / w.Coef.PortInvestFrac.Value); q.IsPort = true; q.LastTradePotential = q.PortCapacity + 1e9; q.InvestorPopIndex = 0;
        EconomyStep.Run(q, w.Coef, world: w, taxClaims: [30], ports: new Transport.PortView(1e9, 0), shipDue: 8); Left(q, 10, "港と船");
    }

    /// <summary>D5：乗組 A 9.75×0.5×届いた割合 0.5＝2.4375・B 3.25×0.9＝2.925 の和 5.3625 を、貯蓄 9：1 で分ける。船は在庫も造船所も無い＝0。</summary>
    [Fact]
    public void D5_乗組の見込みは届いた割合を掛けて貯蓄の比で分ける()
    {
        var (w, c, a, b) = ShipCrewTests.Board(); a.Pops[a.MerchantPopIndex].SetSavings(9e5); b.Pops[b.MerchantPopIndex].SetSavings(1e5); a.Markets[Lab].LastRation = new Share(0.5);
        var d = Transport.ShipDues(w, c, Transport.PlanShips(w, c, w.ShipCapacity));
        Near(4.82625, d[w.Regions.IndexOf(a)], "A"); Near(0.53625, d[w.Regions.IndexOf(b)], "B"); Near(5.3625, d.Sum(), "国の和");
    }

    /// <summary>D6：10 隻×0.5×値段 2×(1＋0.1)＝11。D6b：届いた割合が 1 でも、在庫と造船所の見込みが 3 隻なら 3×2×1.1＝6.6。注文を立てる側が控える見込み＝在庫 4＋能力 5×材料の届き 0.6＝7。
    /// D6c：汽船も同じ行に在る＝(帆船 10×0.5×2＋汽船 4×0.25×5)×1.1＝16.5。注文を立てる側は汽船の見込みの元（在庫 3）も控え、帆船 7×2＋汽船 3×5＝29。</summary>
    [Fact]
    public void D6_船の見込みは運賃を含み_在庫と造船所の見込みを超えない()
    {
        var (w, c, a, _) = ShipCrewTests.Board(); var m = a.Markets[Sail]; m.Price = 2; m.LastRation = new Share(0.5);
        Near(11, Transport.ShipDues(w, c, Orders([Row(a, 10, 0.1, 100)])).Sum(), "割合 0.5"); m.LastRation = new Share(1.0);
        Near(6.6, Transport.ShipDues(w, c, Orders([Row(a, 10, 0.1, 3)])).Sum(), "見込みの元 3");
        m.Stock = 4; var y = a.Producers.First(p => p.GoodId == Sail && Discovery.Gate(a, p) > 0); y.Capacity = 5; y.LastInputFill = 0.6; c.ShipCrewPerLoad = 0;
        var o = Transport.PlanShips(w, c, w.ShipCapacity)!; var row = Assert.Single(o.Rows); Assert.True(row.R == a && row.Q[0] > 7, $"前提：注文 {row.Q[0]} が見込みの元 7 を超える"); Near(7, row.Seen[0], "控えた見込みの元"); Near(14, Transport.ShipDues(w, c, o).Sum(), "7 隻×2");
        var s = a.Markets[Catalog.SteamshipId]; s.Price = 5; s.LastRation = new Share(0.25); m.LastRation = new Share(0.5); Assert.Equal([Sail, Catalog.SteamshipId], c.ShipGoodIds);
        Near(16.5, Transport.ShipDues(w, c, Orders([Row(a, 10, 0.1, 100) with { Q = [10, 4], Seen = [100, 100] }])).Sum(), "帆船と汽船"); s.LastRation = m.LastRation = new Share(1.0);
        w.Discovered[Catalog.DiscoveryRowOf(Catalog.SteamshipId, "")] = true; s.Stock = 3; m.Stock = 7; y.Capacity = 0; o = Transport.PlanShips(w, c, w.ShipCapacity)!; row = Assert.Single(o.Rows); Assert.True(row.Q[0] > 7 && row.Q[1] > 3, $"前提：注文 {row.Q[0]}・{row.Q[1]}"); Near(3, row.Seen[1], "汽船の見込みの元"); Near(29, Transport.ShipDues(w, c, o).Sum(), "帆船 7×2＋汽船 3×5");
    }

    /// <summary>D7：州の並びを逆にしても、州ごとの額は全ビット同じ（足す順は州の番号の順）。</summary>
    [Fact]
    public void D7_州の並びに依らない()
    {
        var (w, c, a, _) = ShipCrewTests.Board(); double x = 0.1; foreach (var r in w.Regions) if (r.MerchantPopIndex >= 0) r.Pops[r.MerchantPopIndex].SetSavings(100 + (x = x * 1.37 + 0.1)); a.Markets[Lab].LastRation = new Share(0.3);
        System.Collections.Generic.Dictionary<Region, double> Map() { var d = Transport.ShipDues(w, c, Transport.PlanShips(w, c, w.ShipCapacity)); return Enumerable.Range(0, d.Length).ToDictionary(i => w.Regions[i], i => d[i]); }
        var one = Map(); w.Regions.Reverse(); var two = Map(); Assert.True(one.Values.Count(v => v > 0) > 2, "前提：払い手の州が 3 つ以上"); foreach (var (r, v) in one) Assert.Equal(BitConverter.DoubleToInt64Bits(v), BitConverter.DoubleToInt64Bits(two[r]));
    }

    /// <summary>D8：割合と値段が前の月のままなら、払い手ごとの減り＝見込み。D8b：見込みの後に A の貯蓄だけが買い物で 900→300 に減ると、和 D は同じで、割りは 0.9：0.1 でなく 0.75：0.25＝貯めた州が見込みより多く払う。
    /// D9：払いは貯蓄だけを減らし、払い手の稼ぎと払いの欄（翌月の割り当てと税が読む）を動かさない。D＝乗組 10×0.5＋4×0.9＋船 5×0.5×2＝13.6。</summary>
    [Theory]
    [InlineData(900, 12.24, 1.36)]
    [InlineData(300, 10.2, 3.4)]
    public void D8とD9_実の払いは見込みと同じ割り方で_稼ぎを動かさない(double later, double payA, double payB)
    {
        var (w, c, a, b) = ShipCrewTests.Board(); c.ShipSteamCoalPerMonth = 0; var s = w.Regions.First(r => r != a && r != b && r.Producers.Any(p => p.GoodId == Sail));
        s.Markets[Sail].Price = 2; s.Markets[Sail].Stock = 100; s.Markets[Sail].LastRation = new Share(0.5);
        Pop pa = a.Pops[a.MerchantPopIndex], pb = b.Pops[b.MerchantPopIndex]; pa.SetSavings(900); pb.SetSavings(100);
        var o = Orders([Row(s, 5, 0, 100)], (a, 10), (b, 4)); var d = Transport.ShipDues(w, c, o); Near(12.24, d[w.Regions.IndexOf(a)], "見込み A"); Near(1.36, d[w.Regions.IndexOf(b)], "見込み B");
        pa.SetSavings(later); var keep = new[] { pa, pb }.Select(p => (p.EarnedPerMonth, p.PaidPerMonth, p.LastEarnedPerMonth)).ToArray();
        Transport.Step(w, c, o); Near(payA, later - Held(a), "払い A", 1e-9); Near(payB, 100 - Held(b), "払い B", 1e-9);
        Assert.Equal(keep, new[] { pa, pb }.Select(p => (p.EarnedPerMonth, p.PaidPerMonth, p.LastEarnedPerMonth)).ToArray());
    }

    /// <summary>D10：誰も貯蓄を持たない国と、0 人の商人の層だけの州は 0（数でない値を出さない）。D11：船の注文も乗組も無い国は、全ての州が 0。</summary>
    [Fact]
    public void D10とD11_払い手の貯蓄が無い国と船の無い国は0()
    {
        var (w, c, a, b) = ShipCrewTests.Board(); var o = Orders([Row(a, 10, 0, 100)], (a, 10)); a.Pops[a.MerchantPopIndex].SetSavings(0); a.Pops[a.MerchantPopIndex].Size = 0; Assert.True(Transport.ShipDues(w, c, o).Sum() > 0); Assert.Equal(0.0, Transport.ShipDues(w, c, o)[w.Regions.IndexOf(a)]);
        b.Pops[b.MerchantPopIndex].SetSavings(0); Assert.All(Transport.ShipDues(w, c, o), v => Assert.Equal(0.0, v));
        b.Pops[b.MerchantPopIndex].SetSavings(1e6); w.ShipCapacity = 0; c.ShipSteamPortMonths = 0.8; foreach (var r in w.Regions) SeaBoard.Pot(r, 0); var none = Transport.PlanShips(w, c, 0); Assert.Null(none);
        var z = Transport.ShipDues(w, c, none); Assert.Equal(w.Regions.Count, z.Length); Assert.All(z, v => Assert.Equal(0.0, v));
    }

    private static void WithTables(string tables, Action body)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_shiplux_" + Guid.NewGuid().ToString("N"));
        try { Instruments.Configure(dir, "*"); Instruments.SelectTables(tables); body(); }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>D13：表 lux_s の右から 2 つ目の列 shipDue は、払い手の行に引いた額がそのまま入り、ほかの層の行は 0。</summary>
    [Fact]
    public void D13_計器の列は引いた額() => WithTables("lux_s", () =>
    {
        var w = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789).Nations[0].World; w.WarmupFrozen = false;
        var (r, _) = LuxuryResidualTests.Board(); r.Pops = [.. r.Pops, Merchant()]; r.MerchantPopIndex = 1;
        EconomyStep.Run(r, w.Coef, world: w, taxClaims: [10, 10], shipDue: 12); var v = Instruments.LuxRaw(r)!; var h = Instruments.LuxHeaderText.Split('\t');
        Assert.Equal("shipDue", h[^2]); Assert.Equal("shipCut", h[^1]); Assert.Equal(h.Length - 5, v.GetLength(1)); int k = v.GetLength(1) - 2; Near(12, v[MerchantClass, k], "商人"); Assert.Equal(0.0, v[PopClass.Noble, k]);
    });

    /// <summary>D15：右端の列 shipCut は、船を引かない割り当てと引いた割り当ての差（どちらも 0 で止めた後）。残りより大きい見込みでは残りまで、初めから残りが無い層と贅沢の財が無い州では 0。</summary>
    [Fact]
    public void D15_計器の列は実際に細った額() => WithTables("lux_s", () =>
    {
        var w = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789).Nations[0].World; w.WarmupFrozen = false; double[,] v = new double[0, 0]; Region r = null!;
        (double Allot, double Cut) Go(double ship)
        {
            (r, _) = LuxuryResidualTests.Board(); r.Pops = [.. r.Pops, Merchant()]; r.MerchantPopIndex = 1;
            EconomyStep.Run(r, w.Coef, world: w, taxClaims: [10, 10], shipDue: ship); v = Instruments.LuxRaw(r)!; Assert.Equal(0.0, v[MerchantClass, 18]); Assert.Equal(0.0, v[PopClass.Noble, v.GetLength(1) - 1]); return (v[MerchantClass, 8], v[MerchantClass, v.GetLength(1) - 1]);
        }
        var none = Go(0); var some = Go(12); var over = Go(1e4); Assert.True(none.Allot > 12, "前提：引いても残る"); Assert.Equal(0.0, none.Cut);
        Near(12, some.Cut, "残りの内", 1e-6); Near(none.Allot - some.Allot, some.Cut, "割り当ての差", 1e-6); Assert.Equal(0.0, over.Allot); Near(none.Allot, over.Cut, "残りまで", 1e-6);
        void Put(double unitCost, double before, double ship) { Array.Clear(v); Instruments.LuxPop(r, r.Pops[1], 0, 0, 0, 0, 0, 0, unitCost, before, false, ship); }
        Put(0, 10, 5); Assert.Equal(0.0, v[MerchantClass, v.GetLength(1) - 1]); Put(1, -3, 2); Assert.Equal(0.0, v[MerchantClass, v.GetLength(1) - 1]); Put(1, -3, 10); Near(7, v[MerchantClass, v.GetLength(1) - 1], "一部だけ細る", 1e-6);
    });

    /// <summary>D14：多国の月の歩。貯蓄を持つ払い手が 1 州だけの国では、その州の払い手の行にだけ額が立つ（州の取り違えと渡し忘れの番人）。欲しい額の和＝割り当て。</summary>
    [Fact]
    public void D14_月の歩は州ごとの分をその州へ渡す() => WithTables("lux_s,trnation_s", () =>
    {
        var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ"), NationConfig.France()], seed: 1789); foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        var w = sim.Nations[2].World; for (int d = 0; d < 7 * Calendar.DaysPerMonth - 1; d++) sim.StepDay();
        var x = w.Regions.OrderBy(r => r.Id).Where(r => r.MerchantPopIndex >= 0).ElementAt(1); Assert.True(w.ShipCapacity > 0, "前提：船が在る");
        double all = 0; foreach (var r in w.Regions) { if (Transport.ShipPayerIndex(r) is >= 0 and var i) { all += r.Pops[i].Savings.Value; r.Pops[i].SetSavings(0); } if (Instruments.LuxRaw(r) is { } old) Array.Clear(old); }
        x.Pops[x.MerchantPopIndex].SetSavings(all); Assert.True(all > 0);   // 国の払い手の貯蓄を全部 x の商人へ移す（お金の和は同じ）
        sim.StepDay(); int c = Array.IndexOf(Instruments.LuxHeaderText.Split('\t'), "shipDue") - 5; double at = 0, other = 0;
        foreach (var r in w.Regions) { var v = Instruments.LuxRaw(r)!; for (int i = 0; i < v.GetLength(0); i++) { if (r == x && i == MerchantClass) at += v[i, c]; else other += v[i, c]; Near(v[i, 8] - v[i, 18], v[i, 14], $"{r.Name} の欲しい額＝割り当て", 1e-6); } }
        Assert.True(at > 0 && other <= 1e-3 * at, $"その州の商人 {at}・ほか {other}");
    });
}
