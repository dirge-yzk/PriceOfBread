using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2438) 財の値段の歩は、月の清算が全部終わった後に 1 回だけ走る（1 国だけの道は月の締めの直後）。
/// 期待の値段は、試験の側の写し（<see cref="OldGoodsWalk.GoodsStep"/>）に、歩の前の値段と清算の後の在庫・需要・産出・輸出を渡して作る＝エンジンの歩を期待に使わない（G7 だけは、清算の先読みと歩の突き合わせ）。
/// 盤は試験の中で置く。役務と労働は清算を通らないので、月末の日の初めに動くまま。事前登録 measurements/m2438_20270101_prereg_c390pst.txt。</summary>
[Collection("Instruments")]
public class PriceAfterClearingTests
{
    private const int Uk = 0, Fr = 1;

    private static List<Region> Ports(SeaLandFreightTests.Bd b, int n) => b.Sim.Nations[n].World.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null && Climate.CityCoord(r.Name) != default).ToList();
    private static double Rp(Region r, int g) => r.Goods.First(x => x.Id == g).RefPrice * r.PriceLevel;

    /// <summary>1 か月の歩の期待（30 日を 1 回・試験の写し）。返す値は国の通貨の値段。</summary>
    private static double Walk(Coefficients c, double p0, double d, double q, double s, double x, double rp)
        => d < 1e-9 && q < 1e-9 ? p0 : OldGoodsWalk.GoodsStep(c, -DetMath.Log(c.PriceFloorFactor), DetMath.Log(c.PriceCeilFactor), p0, d, q, s, x, Math.Max(rp, 1e-9), Calendar.DaysPerMonth, out _);

    private static double After(SeaLandFreightTests.Bd b, Region r, int g, double p0)
    {
        var m = r.Markets[g]; return Walk(b.Nation(r).Coef, p0, m.LastDemand, m.LastProduced, m.Stock, m.LastExport, Rp(r, g));
    }

    private static void Same(double want, double got, string what) => Assert.True(Math.Abs(got / want - 1) <= 1e-9, $"{what}：期待 {want:R}・実際 {got:R}（比 {got / want:R}）");

    private static void Put(Region r, int g, double times, double d, double q, double s)
    {
        var m = r.Markets[g]; m.Price = times * Rp(r, g); m.LastDemand = d; m.TargetStock = d; m.LastProduced = q; m.Stock = s; m.LastExport = 0; m.LastImport = 0; m.PrevImport = 1; m.LastShortage = 0;
    }

    private static void Rich(Region r) { r.MerchantPop!.SetSavings(1e12); r.MerchantPop!.Debt = default; }

    /// <summary>売り手 s（安い・在庫が前の月の目標より多い）と買い手 t（高い・在庫が無い）の 2 州の盤。</summary>
    private static (SeaLandFreightTests.Bd B, Region S, Region T) Two()
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0];
        b.Sim.Coef.TransportWeightMarginScale = 4.0;
        Put(s, b.G, 0.5, 1000, 400, 620); b.M(s).TargetStock = 20; Put(t, b.G, 4.0, 1000, 200, 0); Rich(t);   // 売り手の目標は前の月の小さい需要の物＝荷を出した後の在庫が今の需要を覆わない（輸出の足しが値段に効く盤）
        return (b, s, t);
    }

    /// <summary>G1：荷が着いた後（売り手は荷を出した後）の在庫と輸出で決まる値段になる。清算の前の在庫・輸出で歩いた値段とは 1% 以上違う盤。
    /// ⚠突然変異：清算の前に歩く・歩が輸出を 0 と読む → 赤。</summary>
    [Fact]
    public void G1_値段は荷が着いた後の在庫と輸出で決まる()
    {
        var (b, s, t) = Two(); var ms = b.M(s); var mt = b.M(t); double ps = ms.Price, pt = mt.Price, c0 = After(b, s, b.G, ps), d0 = After(b, t, b.G, pt);
        b.Step();
        Assert.True(mt.LastImport > 300 && ms.LastExport == mt.LastImport && ms.Stock < 320, $"盤の前提：荷が動かない（{mt.LastImport}・{ms.LastExport}）");
        double ws = After(b, s, b.G, ps), wt = After(b, t, b.G, pt);
        double noX = Walk(b.Nation(s).Coef, ps, ms.LastDemand, ms.LastProduced, ms.Stock, 0, Rp(s, b.G));
        Assert.True(Math.Abs(ws / c0 - 1) > 0.01 && Math.Abs(wt / d0 - 1) > 0.01 && Math.Abs(ws / noX - 1) > 0.01, $"盤の前提：清算の前と後が分かれない（{ws / c0}・{wt / d0}・{ws / noX}）");
        Same(ws, ms.Price, "売り手の値段"); Same(wt, mt.Price, "買い手の値段");
        Assert.True(mt.Price < d0, "荷が着いた州の値段が、荷の無い時より下がっていない");
    }

    /// <summary>1 国の盤の全ての財の市場（州の順・財の順）。</summary>
    private static List<(Region R, Good G, Market M)> Goods(World w) => w.Regions.SelectMany(r => r.Goods.Where(g => g.Tier != GoodTier.Service).Select(g => (r, g, r.Markets[g.Id]))).ToList();

    /// <summary>G2：1 国だけの道。月の締めの直後（30 日目の終わり）の値段は、もう 1 か月待って次の月末に歩いた値段（移す前の時点）と同じ。
    /// 片方の盤は 30 日を <c>StepDay</c> で、もう片方は 59 日を段に分けて（清算も締めの後の歩も無い）進める：歩が読む 5 つの欄は 29 日の間に 1 ビットも動かない。
    /// ⚠突然変異：1 国の道で歩を呼ばない → 赤。</summary>
    [Fact]
    public void G2_一国の道の締めの直後の値段は次の月末に歩いた値段と同じ()
    {
        var a = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()); var b = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        for (int d = 0; d < Calendar.DaysPerMonth; d++) a.StepDay();
        for (int d = 0; d < 2 * Calendar.DaysPerMonth - 1; d++) { b.StepDayOpen(); b.StepDayDaily(); b.StepDayClose(); }
        var ga = Goods(a.World); var gb = Goods(b.World); int moved = 0; Assert.Equal(ga.Count, gb.Count);
        for (int i = 0; i < ga.Count; i++)
        {
            var (r, g, m) = ga[i]; var n = gb[i].M; string what = $"{r.Name}・{g.Name}";
            foreach (var (x, y) in new[] { (m.LastDemand, n.LastDemand), (m.LastProduced, n.LastProduced), (m.Stock, n.Stock), (m.LastExport, n.LastExport), (r.PriceLevel, gb[i].R.PriceLevel) })
                Assert.True(BitConverter.DoubleToInt64Bits(x) == BitConverter.DoubleToInt64Bits(y), $"{what}：歩が読む欄が月の間に動いた（{x:R}・{y:R}）");
            double want = Walk(a.World.Coef, n.Price, n.LastDemand, n.LastProduced, n.Stock, n.LastExport, g.RefPrice * r.PriceLevel);
            Same(want, m.Price, what); if (Math.Abs(want / n.Price - 1) > 1e-6) moved++;
        }
        Assert.True(moved > 20, $"盤の前提：動いた市場が {moved}");
    }

    /// <summary>G3：清算が飛ばす財（肉・電力・建造物・住居）と、道のつながらない州も歩く。需要も産出も 0 の財は、在庫が在っても動かない。
    /// ⚠突然変異：清算を通らない財を飛ばす・つながらない州を飛ばす → 赤。</summary>
    [Fact]
    public void G3_清算を通らない財とつながらない州も歩く()
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0];
        var lone = b.Sim.Nations[Fr].World.Regions.First(r => !r.IsPort && r.Tier != RegionTier.Colonial && r.MerchantPop is not null);
        lone.Name = "どこにも無い地"; lone.NearestPortName = ""; lone.TransitPortName = ""; lone.TransitPort2Name = ""; Assert.Equal(default, Climate.CityCoord(lone.Name));
        int[] home = [Catalog.MeatId, Catalog.ElectricityId, Catalog.BuildingId, Catalog.HousingId];
        foreach (int g in home) { Assert.True(t.GoodOf(g)!.NonTradeable); Put(t, g, 2.0, 1000, 300, 100); }
        int dead = t.Goods.First(g => g.Tier != GoodTier.Service && !g.NonTradeable && g.Id != b.G && g.RefPrice > 0).Id;
        Put(s, b.G, 0.5, 0, 1000, 1e6); Put(lone, b.G, 4.0, 1000, 200, 0); Rich(lone); Put(t, dead, 3.0, 0, 0, 500);
        double p0 = Rp(t, home[0]) * 2.0, l0 = b.M(lone).Price, dead0 = t.Markets[dead].Price; var was = home.Select(g => t.Markets[g].Price).ToArray();
        b.Step();
        Assert.Equal(0.0, b.M(lone).LastImport);   // 盤の前提：安い売り手が居ても届かない
        for (int i = 0; i < home.Length; i++)
        {
            double want = After(b, t, home[i], was[i]); Assert.True(Math.Abs(want / was[i] - 1) > 0.01, $"盤の前提：{Catalog.Goods[home[i]].Name} が動かない盤");
            Same(want, t.Markets[home[i]].Price, Catalog.Goods[home[i]].Name);
        }
        double wl = After(b, lone, b.G, l0); Assert.True(Math.Abs(wl / l0 - 1) > 0.01); Same(wl, b.M(lone).Price, "つながらない州");
        Assert.Equal(dead0, t.Markets[dead].Price);
    }

    /// <summary>G3 の 2 つ目：冬に港が凍った州の値段も動く。</summary>
    [Fact]
    public void G3_港の凍った州も歩く()
    {
        var b = SeaLandFreightTests.Make(first: "ロシア"); ClearingScopeTests.SetCalendar(b.Sim, 1800, 1);
        b.Step(); var ice = b.Node.First(r => r.IsPort && r.LastPortFrozen && r.MerchantPop is not null);
        Put(ice, b.G, 3.0, 1000, 400, 50); Rich(ice); double p0 = b.M(ice).Price; b.Step();
        Assert.True(ice.LastPortFrozen); double w = After(b, ice, b.G, p0); Assert.True(Math.Abs(w / p0 - 1) > 0.01); Same(w, b.M(ice).Price, ice.Name);
    }

    /// <summary>G4：財のループの途中で歩かない。清算の順（値段÷重さの高い順）の先頭・真ん中・末尾の財を同じ盤に並べ、どの財も〈歩の前の値段で払い、清算の後の在庫で歩く〉。
    /// ループの途中で全ての財を歩かせると、まだ清算していない財が荷の着く前の在庫で歩き、歩いた後の値段で払う。⚠突然変異：ループの真ん中で歩く → 赤。
    /// (2448) 4 倍の値段の州へ満額の荷が着くと、先の値段が払いを割る＝先読みが切る盤。売り手は〈先の値段＝払い〉まで単価を下げ（許し 3%）、量はその単価での売り手の側（産出 900×単価−需要 1000）。だから代金は、着いた量からこの式で戻した単価×量。</summary>
    [Fact]
    public void G4_どの順の財も清算の前の値段で払い後の在庫で歩く()
    {
        var b = SeaLandFreightTests.Make(); var s = Ports(b, Uk)[0]; var t = Ports(b, Fr)[0]; b.Sim.Coef.TransportWeightMarginScale = 0;
        var byDensity = t.Goods.Where(g => g.Tier != GoodTier.Service && !g.NonTradeable && !g.IsColonial && g.Tier != GoodTier.Staple && !g.GrainChain && g.RefPrice > 0
                && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, g.Id) < 0)
            .OrderByDescending(g => g.RefPrice / Math.Max(1e-9, Catalog.TransportWeight(g.Id))).ThenBy(g => g.Id).ToList();
        Assert.True(byDensity.Count > 20, $"財 {byDensity.Count}"); int[] pick = [byDensity[0].Id, byDensity[byDensity.Count / 2].Id, byDensity[^1].Id];
        foreach (int g in pick) { Put(s, g, 0.5, 1000, 900, 2600); Put(t, g, 4.0, 1000, 200, 0); }
        Rich(t); var ps = pick.Select(g => s.Markets[g].Price).ToArray(); var pt = pick.Select(g => t.Markets[g].Price).ToArray();
        var before = pick.Select((g, i) => After(b, t, g, pt[i])).ToArray(); b.Step(); double paid = 0;
        for (int i = 0; i < pick.Length; i++)
        {
            string n = Catalog.Goods[pick[i]].Name; var m = t.Markets[pick[i]]; Assert.True(m.LastImport > 50, $"盤の前提：{n} の荷が動かない（{m.LastImport}）"); Assert.True(Math.Abs(After(b, t, pick[i], pt[i]) / before[i] - 1) > 0.01, $"盤の前提：{n} の清算の前と後が分かれない");
            Same(After(b, s, pick[i], ps[i]), s.Markets[pick[i]].Price, $"売り手の{n}"); Same(After(b, t, pick[i], pt[i]), m.Price, $"買い手の{n}");
            double rp = Rp(t, pick[i]), k = Rp(s, pick[i]) * b.Fx(s) / (rp * b.Fx(t)), unit = (m.LastImport + 1000) * k / 900, lo = 1000.0 / 900 * k, hi = 4.0;   // 単価（買い手の基準の倍）。lo＝売り手の側が 0 を離れる所。必要の側は 1000＋1000÷√単価（盤に作り手が居ない＝来月の産出の見込み 0）・残りは 2600−目標 1000
            for (int j = 0; j < 60; j++) { double u = (lo + hi) / 2, x = Math.Min(900 * u / k - 1000, 1000 + 1000 / Math.Sqrt(u)); if (Walk(b.Nation(t).Coef, pt[i], 1000, 200, x, 0, rp) >= u * rp) lo = u; else hi = u; }
            Assert.True(900 * lo / k - 1000 < Math.Min(1600, 1000 + 1000 / Math.Sqrt(lo)), $"盤の前提：{n} の量が売り手の側で決まらない（単価 {lo}・着いた量 {m.LastImport}）"); Assert.True(Math.Abs(unit / lo - 1) < 0.031, $"{n} の単価 {unit}・手の数 {lo}"); Assert.InRange(m.Price / (unit * rp), 0.97, 1.031);
            paid += m.LastImport * unit * rp;
        }
        Same(paid, t.MerchantPop!.Debt.Value, "荷の代金（売り手が 1 人で距離の費用が 0＝払いは単価そのもの）");
    }

    /// <summary>生きた市場（役務を除く・だけ）の数。</summary>
    private static long Live(IEnumerable<World> ws, bool service) => ws.Sum(w => w.Regions.Sum(r => r.Goods.Count(g => (g.Tier == GoodTier.Service) == service && !(r.Markets[g.Id].LastDemand < 1e-9 && r.Markets[g.Id].LastProduced < 1e-9))));

    /// <summary>1 日ずつ進め、月末でない日は財の値段が 1 つも動かず、月末の日は全ての財が〈前の日の値段から、日の終わりの欄で 1 回だけ歩いた値段〉になる。計算量の件数は生きた市場の数だけ増える。</summary>
    private static void OncePerMonth(List<World> ws, Action day, int days)
    {
        int moved = 0;
        for (int d = 0; d < days; d++)
        {
            var was = ws.ConvertAll(w => Goods(w).ConvertAll(x => x.M.Price)); long svc = Live(ws, true), n0 = ws.Sum(w => w.Cost[CostLedger.PriceGoods]);
            day();
            bool end = d % Calendar.DaysPerMonth == Calendar.DaysPerMonth - 1; long dn = ws.Sum(w => w.Cost[CostLedger.PriceGoods]) - n0;
            Assert.Equal(end ? svc + Live(ws, false) : 0L, dn);
            for (int i = 0; i < ws.Count; i++)
            {
                var now = Goods(ws[i]);
                for (int k = 0; k < now.Count; k++)
                {
                    var (r, g, m) = now[k]; double p0 = was[i][k], want = end ? Walk(ws[i].Coef, p0, m.LastDemand, m.LastProduced, m.Stock, m.LastExport, g.RefPrice * r.PriceLevel) : p0;
                    Same(want, m.Price, $"日 {d}・{r.Name}・{g.Name}"); if (Math.Abs(want / p0 - 1) > 1e-6) moved++;
                }
            }
        }
        Assert.True(moved > 200, $"盤の前提：動いた市場が {moved}");
    }

    /// <summary>G5：1 か月に 1 市場 1 回だけ歩く（多国の道・四半期の末を含む 4 か月）。⚠突然変異：月末の日の初めの財の歩も残す（二重）・ループの途中で歩く → 赤。</summary>
    [Fact]
    public void G5_多国の道は一か月に一回だけ歩く()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789, _ => new NullAgent());
        OncePerMonth(sim.Nations.ConvertAll(n => n.World), () => sim.StepDay(), 4 * Calendar.DaysPerMonth);
        Assert.Contains(sim.Nations.SelectMany(n => n.World.Regions), r => r.Markets.Any(m => m.LastImport > 0));   // 盤の前提：荷が動いている
    }

    /// <summary>G5 の 2 つ目：1 国だけの道も同じ。</summary>
    [Fact]
    public void G5_一国の道も一か月に一回だけ歩く()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()); OncePerMonth([sim.World], () => sim.StepDay(), 4 * Calendar.DaysPerMonth);
    }

    /// <summary>G6：買い手の国の通貨が 2 倍の重さで、物価と値段の数字が半分の盤（金で見れば同じ盤）は、金建ての値段が同じだけ動く。</summary>
    [Fact]
    public void G6_為替が違っても金建ての値段の動きは同じ()
    {
        double[] Gold(double fx)
        {
            var (b, s, t) = Two(); b.Nation(t).ExchangeRate = fx; foreach (var r in b.Nation(t).Regions) r.PriceLevel /= fx; Put(t, b.G, 4.0, 1000, 200, 0);
            double p0 = b.M(t).Price * b.Fx(t); b.Step(); double p1 = b.M(t).Price * b.Fx(t); Assert.True(b.M(t).LastImport > 300); Assert.True(Math.Abs(p1 / p0 - 1) > 0.01, $"値段が動かない（{p0}→{p1}）");
            return [p0, p1, b.M(t).LastImport, b.M(s).Price];
        }
        var one = Gold(1.0); var two = Gold(2.0); for (int i = 0; i < one.Length; i++) Same(one[i], two[i], $"金建ての数 {i}");
    }

    /// <summary>G7：清算の買い手の先読みが、着いた後の在庫で見込んだ値段＝歩が書いた値段（ビットで同じ）。先読みで止まる盤では、書いた値段が払いの 0.97 倍を割らない。
    /// (2448) 売り手は言い値 8.5 まで下げ、荷は〈次の月末の値段が 8.5 になる量〉まで着く（前は払い 17 の所で止まる 50〜100）。</summary>
    [Fact]
    public void G7_先読みの見込んだ値段と歩の書いた値段は同じ()
    {
        var (b, s, t) = Two(); Put(t, b.G, 20.0, 1000, 0, 0); Put(s, b.G, 0.5, 0, 1000, 1e9); b.Sim.Coef.TransportWeightMarginScale = 40.0; double f40 = b.F(s, t, false); b.Sim.Coef.TransportWeightMarginScale = 40.0 * (20.0 / 17 - 1) / (f40 - 1);
        b.M(s).Price = 8.5 * Rp(t, b.G) * b.Fx(t) / b.Fx(s);
        var m = b.M(t); var ahead = new MarketFlow.Ahead(); ahead.Begin(new MarketFlow.GoodsK(b.Nation(t).Coef), m, Rp(t, b.G));
        double p0 = m.Price, lo = 0, hi = 1300, rp = Rp(t, b.G); for (int i = 0; i < 60; i++) { double x = (lo + hi) / 2; if (Walk(b.Nation(t).Coef, p0, 1000, 0, x, 0, rp) >= 8.5 * rp) lo = x; else hi = x; }
        b.Step(); Assert.True(lo > 100 && lo < 1000, $"盤の前提：手の量 {lo}"); Assert.InRange(m.LastImport / lo, 0.94, 1.06); Same(8.5 * rp, t.MerchantPop!.Debt.Value / m.LastImport, "払い＝言い値");   // 必要の側（約 1.3 か月分）でなく先読みで止まる
        double want = ahead.PriceAt(m.Stock);
        Assert.True(BitConverter.DoubleToInt64Bits(want) == BitConverter.DoubleToInt64Bits(m.Price), $"先読み {want:R}・歩 {m.Price:R}");
        Assert.True(m.Price >= 0.97 * t.MerchantPop!.Debt.Value / m.LastImport, "書いた値段が払いを割った");
    }
}
