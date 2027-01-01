using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>水の値段は賃金の帯でなく、売り手が出す量（能力×採算）が国の注文に着く所で止まる（線 fx/waterprice・設計 root0102_waterprice 版 3 §5・事前登録 measurements/fx_waterprice_20270102_prereg.txt の [3]・〈AI の推奨・確認待ち〉）。
/// 期待は盤に置いた手の数と設計の盤（必要 100・能力はその 150 倍・1 日の歩は最大 1.6%）。P7（材料の行）は SewerBureauInputsTests。壊しの台本＝scripts/instruments/fxwaterprice/mut_waterprice.py。</summary>
public class WaterPriceTests
{
    private const int Water = Catalog.InfrastructureId, Cement = Catalog.CementId;
    private const double Need = 100, Ref = 0.6;   // 水の参照の値段（その他の役務）
    private const double Stop = 1 + 0.5 / 150;    // 止まり所÷費用＝1＋.5×注文÷能力（能力が必要の 150 倍の盤）
    private static void Near(double want, double got, double rel = 1e-9) => Assert.True(Math.Abs(want - got) <= rel * Math.Abs(want), $"期待 {want:G17}・実 {got:G17}");

    private static Producer Maker(int good, double capacity, double cost, bool hires, params Input[] inputs)
        => new() { GoodId = good, Productivity = 1, Capacity = capacity, MarginalCost = cost, LaborPopIndex = 0, OwnerPopIndex = 0, BuysLabor = hires, LastInputFill = 1, Inputs = [.. inputs] };

    private static Region Board(params Producer[] makers)
    {
        var markets = new Market[Catalog.Goods.Length];
        for (int i = 0; i < markets.Length; i++) markets[i] = new Market { Price = 1.0 };
        return new Region
        {
            Id = 0, Name = "盤", Markets = markets, Producers = [.. makers], Pops = [new Pop { ClassId = 7, ClassName = "作り手", IsUrban = true, Size = 1000 }],
            Goods = [.. makers.Select(p => p.GoodId).Distinct().Select(Good)],
        };
    }

    private static Good Good(int id)
    {
        var d = Catalog.Goods[id];
        return new Good { Id = id, Name = d.Name, Tier = d.Tier, BaseNeed = d.BaseNeed, RefPrice = Catalog.RefPrices[id], Elasticity = d.Elasticity, WearRatePerMonth = d.WearRatePerMonth, NonTradeable = d.NonTradeable };
    }

    private readonly record struct Month(double Price, double Cost, double LastOrder, double Order, double Plan, double Asked, double Fill, double Made)
    {
        public double Sold => Math.Min(Order, Made);
    }

    /// <summary>水道局の月を本体の順で回す：値段の歩→能力の書き直し→計画→材料の注文→届いた分だけ作る→国が買う。<paramref name="fill"/>＝(月, 何単位分の材料を頼んだか)→届いた比・<paramref name="purse"/>＝国の財布。</summary>
    private static List<Month> Run(int months, Func<int, double> cost, double start, Func<int, double, double>? fill = null, Func<int, double>? purse = null, Func<int, double>? cap = null)
    {
        var c = new Coefficients(); var log = new List<Month>(); cap ??= _ => 150 * Need;
        var s = Maker(Water, cap(0), cost(0), true); var r = Board(s); var m = r.Markets[Water];
        m.Price = start; m.LastDemand = m.LastProduced = s.Output = Need;
        for (int t = 0; t < months; t++)
        {
            s.MarginalCost = cost(t);
            MarketFlow.StepDay(r, c, 30);
            double last = m.LastDemand; s.Capacity = cap(t);
            s.Output = EconomyStep.SupplyTargetAt(s, r, c, null, 1.0, out double profit);
            s.DesiredOutput = EconomyStep.WantedOutput(s, r, profit);
            double asked = Math.Max(s.Output, c.ReignitionDemandFrac.Value * s.DesiredOutput);
            s.LastInputFill = asked > 0 && fill is not null ? fill(t, asked) : 1;
            double order = EconomyStep.StateProcureWant(Need, m.Price, 1.0, purse?.Invoke(t) ?? 1e18, out _);
            m.LastDemand = order; m.LastProduced = s.Output * s.LastInputFill;
            log.Add(new(m.Price, cost(t), last, order, s.Output, asked, s.LastInputFill, m.LastProduced));
        }
        return log;
    }

    /// <summary>費用が参照の 3.3 倍＝賃金の帯の上の止まり所（参照の 2.355 倍）より高い州。</summary>
    [Fact]
    public void P1_費用が参照の3倍を超えても_12か月の内に注文の全量が届き_値段は費用に着く()
    {
        var log = Run(36, _ => 3.3 * Ref, Ref);
        Assert.True(log[0].Price < log[0].Cost, "前提が崩れた：初めの月は値段が費用の下");
        Assert.All(log.Skip(11), x => { Near(Need, x.Sold, 1e-6); Assert.InRange(x.Price / x.Cost, 1.0, 1.01); Near(Stop, x.Price / x.Cost, 1e-12); });   // 幅の中で揺れるのでなく、止まり所にちょうど居る
    }

    /// <summary>材料 40・水の必要 100。水道局だけが買うなら 40 が全部水になる。ほかの買い手が 100 頼む盤は、計画 x＝100×届き・届き＝40÷(100＋x) → x＝30.6・水 9.4（計画から届きを外すと 20）。</summary>
    [Theory]
    [InlineData(0, 40)]
    [InlineData(100, 9.4)]
    public void P2_材料が足りない時は_計画が届きに合わせて縮む(double others, double water)
    {
        const double stock = 40;
        var log = Run(240, _ => 1.5, 1.5, (_, asked) => Math.Min(1, stock / (others + asked)));
        Assert.All(log, x => Assert.True(x.Asked * x.Fill <= stock * (1 + 1e-12), "在る量より多くの材料を使った"));
        Assert.InRange(log.Skip(120).Average(x => x.Sold), water - 0.5, water + 0.5);
    }

    [Fact]
    public void P3_費用が4分の1へ落ちたら_3か月の内に値段も費用へ着く()
    {
        var log = Run(40, t => t < 12 ? 2.0 : 0.5, 2.0);
        Assert.InRange(log[11].Price / 2.0, 1.0, 1.01);
        Assert.True(log[12].Price / 0.5 > 2, "前提が崩れた：1 か月では着かない");
        Assert.All(log.Skip(14), x => { Assert.InRange(x.Price / x.Cost, 1.0, 1.01); Near(Stop, x.Price / x.Cost, 1e-12); Near(Need, x.Sold, 1e-6); });
        Assert.All(log, x => Assert.True(x.Plan <= x.LastOrder, $"計画 {x.Plan} が先月の注文 {x.LastOrder} を超えた"));
    }

    [Fact]
    public void P4_財布が費用に足りない州は_財布で買える分だけ注文し_払いは財布を超えない()
    {
        const double cost = 2.0, purse = 0.5 * Need * cost;
        var log = Run(48, _ => cost, Ref, purse: _ => purse);
        Assert.All(log, x => Assert.True(x.Order * x.Price <= purse * (1 + 1e-12), $"払い {x.Order * x.Price} が財布 {purse} を超えた"));
        Assert.All(log.Skip(12), x => { Near(purse / cost, x.Order, 0.01); Near(x.Order, x.Sold, 0.01); });
    }

    /// <summary>本体の月末（値段の歩→月の決算の計画）で、歩が読んだ費用と計画が読んだ費用がビットまで同じ。歩が読んだ費用は止まり所（費用×(1＋.5×注文÷能力)）から、計画の費用は写し T1Mc から見る。四半期末（物価の更新）を 8 回またぐ。</summary>
    [Fact]
    public void P5_値段の歩と計画が読む費用は_ビットまで同じ()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(1789), new NullAgent()); var w = sim.World; sim.Run(4);
        int landed = 0, plans = 0, moved = 0; double level = w.CostPriceLevel;
        for (int month = 0; month < 24; month++)
        {
            for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
            sim.StepDayOpen();
            var order = w.Regions.ToDictionary(r => r, r => r.Markets[Water].LastDemand);
            sim.StepDayDaily();
            var seen = new List<(Producer Maker, double Cost)>();
            foreach (var r in w.Regions)
            {
                var s = r.Producers.FirstOrDefault(p => p.GoodId == Water); if (s is null) continue;
                double mc = s.MarginalCost * w.CostPriceLevel, material = 0; foreach (var x in s.Inputs) material += r.Markets[x.GoodId].Price * x.QtyPerOutput; mc += material;
                seen.Add((s, mc));
                double stop = mc * (1 + 0.5 * order[r] / s.Capacity), price = r.Markets[Water].Price;
                if (Math.Abs(price / stop - 1) > 1e-6) continue;   // 止まり所へ向かう途中の州
                Assert.Equal(BitConverter.DoubleToInt64Bits(stop), BitConverter.DoubleToInt64Bits(price)); landed++;
            }
            sim.StepDayClose();
            foreach (var (s, mc) in seen)
            {
                if (s.T1Mc == 0) continue;   // 供給を通らなかった
                Assert.Equal(BitConverter.DoubleToInt64Bits(mc), BitConverter.DoubleToInt64Bits(s.T1Mc)); plans++;
            }
            sim.StepGoodsPrices(); w.FlushLog();
            if (w.CostPriceLevel != level) { moved++; level = w.CostPriceLevel; }
        }
        Assert.True(moved >= 4, $"前提が崩れた：物価が動いた月が {moved}");
        Assert.True(landed >= 12 && plans >= 12, $"前提が崩れた：止まり所に着いた州と月 {landed}・計画を見た州と月 {plans}");
    }

    /// <summary>注文 0 の 12 か月の後、費用は同じか 1.5 倍になっている。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public void P6_注文が1年途切れて戻ると_2か月の内に全量が届く(double rise)
    {
        var log = Run(40, t => t < 18 ? 1.5 : 1.5 * rise, 1.5, purse: t => t is >= 12 and < 24 ? 0 : 1e18);
        Assert.All(log.Skip(12).Take(12), x => Assert.Equal(0, x.Order));
        Assert.All(log, x => Assert.True(x.Price > 0 && double.IsFinite(x.Price), $"値段 {x.Price}"));
        Near(Need, log[24].Order);
        Assert.All(log.Skip(26), x => { Near(Need, x.Sold, 1e-6); Assert.InRange(x.Price / x.Cost, 1.0, 1.01); });
    }

    [Fact]
    public void P8_能力0が24か月続く間は値段が動かず_戻れば2か月の内に全量が費用どおりの値段で届く()
    {
        var log = Run(60, _ => 1.5, 1.5, cap: t => t is >= 12 and < 36 ? 0 : 150 * Need);
        Assert.All(log.Skip(13).Take(23), x => Assert.Equal(log[12].Price, x.Price));
        Assert.True(log[35].Sold < 0.05 * Need, "前提が崩れた：能力 0 の間に作っている");
        Assert.All(log.Skip(37), x => { Near(Need, x.Sold, 1e-6); Assert.InRange(x.Price / x.Cost, 1.0, 1.01); });
    }

    [Fact]
    public void P9_材料の届き0が24か月続いて戻ると_2か月の内に全量が費用どおりの値段で届く()
    {
        var log = Run(60, _ => 1.5, 1.5, (t, _) => t is >= 12 and < 36 ? 0 : 1);
        Assert.Equal(0, log[35].Sold);
        Assert.All(log.Skip(37), x => { Near(Need, x.Sold, 1e-6); Assert.InRange(x.Price / x.Cost, 1.0, 1.01); });
    }

    /// <summary>セメントの買い手が水道局だけで、セメントの作り手の能力が必要の半分のまま増えない州。水の値段は費用に付いて上がるが、セメントの値段が 参照×1.74×(注文÷供給) で止まるので、財布（元の費用の 4 倍）には届かない。
    /// セメントの値段は本体の財の歩（StepGoods）。上の行＝登録の盤（設計 §0・作り手は能力×採算まで＝在庫の加減なし）。下の行＝作り手の計画も本体の式：在庫が空の作り手は在庫の加減で能力の 1.1 倍まで作るので、水は .5×1.1＝.55。</summary>
    [Theory]
    [InlineData(false, 0.50, 0.03)]
    [InlineData(true, 0.55, 0.01)]
    public void P10_セメントの能力が必要の半分の州では_水はその分だけで_値段は財布に届かずに止まる(bool stockAdjust, double want, double width)
    {
        var (water, cement, price, purse) = CementBoard(48, stockAdjust);
        Assert.InRange(water, want - width, want + width); Assert.InRange(cement, 2.3, 2.7);
        Assert.True(price < 0.99 * purse, $"水の値段 {price} が財布 {purse} に届いた");
    }

    /// <summary>戻り＝最後の 12 か月の平均の（水÷必要・セメントの値段÷参照・水の値段）と、必要 1 単位あたりの財布。</summary>
    private static (double Water, double Cement, double Price, double Purse) CementBoard(int months, bool stockAdjust)
    {
        const double other = 0.97, perWater = 0.4; double rc = Catalog.RefPrices[Cement];
        double purse = 4 * (perWater * rc + other);
        var c = new Coefficients(); var w = Maker(Water, 150 * Need, other, true, new Input(Cement, perWater)); var k = Maker(Cement, 0.5 * perWater * Need, rc / 1.05, true);
        var r = Board(w, k); Market mw = r.Markets[Water], mk = r.Markets[Cement];
        mk.Price = rc; mw.Price = perWater * rc + other; mw.LastDemand = mw.LastProduced = w.Output = Need; mk.LastDemand = perWater * Need; mk.LastProduced = k.Output = 0.5 * perWater * Need;
        double water = 0, cement = 0, price = 0; const int tail = 12;
        for (int t = 0; t < months; t++)
        {
            MarketFlow.StepDay(r, c, 30);
            w.Output = EconomyStep.SupplyTargetAt(w, r, c, null, 1.0, out double pw); w.DesiredOutput = EconomyStep.WantedOutput(w, r, pw);
            double plan = EconomyStep.SupplyTargetAt(k, r, c, null, 1.0, out double pk);
            k.Output = stockAdjust ? plan : k.Output + 0.15 * (k.Capacity * pk - k.Output);
            double order = EconomyStep.StateProcureWant(Need, mw.Price, 1.0, Need * purse, out _), want = perWater * Math.Max(w.Output, c.ReignitionDemandFrac.Value * w.DesiredOutput);
            double used = Math.Min(want, mk.Stock + k.Output); w.LastInputFill = want > 0 ? used / want : 1;
            mk.Stock = (mk.Stock + k.Output - used) * (1 - Catalog.Goods[Cement].WearRatePerMonth); mk.LastDemand = want; mk.LastProduced = k.Output;
            mw.LastDemand = order; mw.LastProduced = w.Output * w.LastInputFill;
            MarketFlow.StepGoods(r, c, 30);
            if (t >= months - tail) { water += Math.Min(order, mw.LastProduced) / Need / tail; cement += mk.Price / rc / tail; price += mw.Price / tail; }
        }
        return (water, cement, price, purse);
    }

    /// <summary>自分が働く役務（教師・医者・官僚・使用人）と労働の 3 財の値段の歩は、作り手の採算と能力を読まない＝作り手を置いた盤と置かない盤でビットまで同じ。水だけが違う。</summary>
    [Fact]
    public void 両側_ほかの役務と労働の値段は_作り手の能力と採算を読まない()
    {
        static double Walk(int good, bool hires, bool maker)
        {
            var c = new Coefficients(); var r = Board(Maker(good, 5000, 3.0, hires)); if (!maker) r.Producers.Clear();
            var m = r.Markets[good]; m.Price = 1.1; m.LastDemand = 100; m.LastProduced = 60;
            for (int t = 0; t < 6; t++) MarketFlow.StepDay(r, c, 30);
            return m.Price;
        }
        foreach (int g in new[] { Catalog.EducationId, Catalog.HealthcareId, Catalog.AdminId, Catalog.DomesticServiceId })
            Assert.Equal(BitConverter.DoubleToInt64Bits(Walk(g, false, false)), BitConverter.DoubleToInt64Bits(Walk(g, false, true)));
        foreach (int g in new[] { Catalog.LaborId, Catalog.AdvLaborId, Catalog.FarmLaborId })
            foreach (bool hires in new[] { false, true })
                Assert.Equal(BitConverter.DoubleToInt64Bits(Walk(g, hires, false)), BitConverter.DoubleToInt64Bits(Walk(g, hires, true)));
        Assert.InRange(Walk(Water, true, true) / 3.0, 1.0, 1.02);    // 水は費用 3.0 に着く（止まり所は 1＋.5×100÷5000）
        Assert.True(Walk(Water, true, false) < 2.4 * Ref);           // 作り手の居ない水の市場は前の帯の中
    }

    /// <summary>能力が注文の半分＝売り手が全部出しても足りない。値段は止まり所が無く、毎月上がる（下げるだけの式でない）。作る量は能力の全部＝注文の半分。</summary>
    [Fact]
    public void 両側_能力が注文に足りない州では_値段が費用の上へ上がり続ける()
    {
        var log = Run(61, _ => 1.5, 1.5, cap: _ => 0.5 * Need);
        for (int t = 1; t < log.Count; t++) Assert.True(log[t].Price > 1.05 * log[t - 1].Price, $"{t} か月目に上がらない");
        Assert.True(log[12].Price > 5 * 1.5);
        Near(0.5 * Need, log[60].Sold, 1e-3);   // 初めの計画 100 から月 15% ずつ下がって着く
    }

    /// <summary>1 日ずつ 30 回と、30 日を 1 回は、上がり・下がり・止まりのどれでもビットまで同じ。</summary>
    [Theory]
    [InlineData(0.6)]
    [InlineData(1.49)]
    [InlineData(2.0)]
    [InlineData(6.0)]
    public void 日の刻みを変えても_水の値段は同じ(double start)
    {
        static double Walk(double p, int days, int times)
        {
            var r = Board(Maker(Water, 150 * Need, 1.5, true)); var m = r.Markets[Water]; m.Price = p; m.LastDemand = m.LastProduced = Need;
            for (int i = 0; i < times; i++) MarketFlow.StepDay(r, new Coefficients(), days);
            return m.Price;
        }
        Assert.Equal(BitConverter.DoubleToInt64Bits(Walk(start, 1, 30)), BitConverter.DoubleToInt64Bits(Walk(start, 30, 1)));
    }
}
