using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2302) c359el AI の国は、国の無い土地を、増える税と専売が行政と補給の船の費用を上回る時だけ取る。事前登録 measurements/m2302_20261226_prereg_el.txt の試験 ①〜⑩。
/// 見込みは手本の州（今持つ植民地・無ければ本国）の実の値で読む（版 3）：専売＝農民が実際に買った分、行政＝実際に買えた分、充足は 3 つとも手本の値。
/// 盤面は試験の中で置く：自国は 1 州・農民 800（千人）と労働者 200・所得税 0.1・農民の稼ぎは千人あたり 1・行政の充足 0.5・酒の専売 0.3（届き 1−0.6×0.5＝0.7 で 0.21）を農民が 80÷0.21 の額だけ買い、労働者も同じ額を買う（読まれない事を見る）・行政の値段 4・船の容量 4,500 と負担 0.5（塞がっていない船腹 3,000）・帆船の参照の値段×物価水準＝10（市場の値段は 25＝読まれない事を見る）。
/// 手の数：税 0.1／千人・専売 80÷800＝0.1／千人・行政 0.04×0.5×4＝0.08／千人・船 3,000×0.02×10÷30＝20／負担 1。土地の届きは 0.1×(0.7＋0.3×0.5)＋0.5×0.7＝0.435（統治の区分のある土地）。距離だけは Geo の物差しで読む。</summary>
[Collection("Instruments")]   // ⑩ が計器の静的な状態を使う
public class EmptyLandGainTests
{
    private const double Unit = 567.0;   // 植民地 1 単位の人口（千人・試験で置く）

    private static Colony Land(string name, double popK)
    {
        var (lat, lon) = Places.Coord(name);
        return new Colony { Name = name, Resources = [], PopSize = popK, Population = popK / Unit, Latitude = lat, Longitude = lon };
    }

    private static Power Empty(Diplomacy d, string name, double military, params Colony[] lands)
    {
        var p = new Power { Id = d.Powers.Max(x => x.Id) + 1, Name = name, BaseName = name, Military = military, GdpPerMonth = new RealGdpPerMonth(0) };
        p.ColonyList.AddRange(lands);
        d.Powers.Add(p);
        return p;
    }

    /// <summary>自国（イギリス）を 1 州の手の盤へ置き、国の無い標的を全て外す。国のある標的（スウェーデン）は <paramref name="state"/> の時だけ残す＝残すと AI が先にそちらを選び得る。首都は <paramref name="at"/> の土地の場所。</summary>
    private static (MultiNationSim Sim, World W, Power Me) Board(string at, bool state = false)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("スウェーデン")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var d = sim.Diplomacy; var w = sim.Nations[0].World; var me = w.SelfPower!; var c = w.Coef;
        d.Wars.Clear(); d.ColonyUnitPop = Unit;
        d.Powers.RemoveAll(p => p.Nation is null || (p != me && !state));
        w.Regions.RemoveRange(1, w.Regions.Count - 1);
        var r = w.Region;
        foreach (var p in r.Pops)
        {
            p.Size = p.ClassId == PopClass.Peasant ? 800 : p.ClassId == PopClass.Worker ? 200 : 0;
            p.LastEarnedPerMonth = new MoneyPerMonth(p.Size); p.LandRentPerMonth = default; p.LandTaxBasisAdjPerMonth = default;
            p.PaidPerMonth = new MoneyPerMonth(p.ClassId == PopClass.Peasant ? 400 : p.ClassId == PopClass.Worker ? 200 : 0);
        }
        c.TaxConsentWeight = 0; c.PrivilegeTaxDiscount = new Share(0.3); c.DistanceWarDecay = 1.0;
        w.TaxRate = new Share(0.1); w.ProgressiveTax = 0; w.PollTax = 0; w.LandTax = 0;
        Array.Clear(r.StateSpent); r.AdminFill = 0.5; c.StateMonopolyLeakMax = 0.6; c.StateMonopolyMargin = 0.3;
        Array.Clear(w.StateMonopolyMargins); Assert.True(w.SetStateMonopolyOn(Catalog.LiquorId, true)); r.StateMonopolyMargins = w.StateMonopolyMargins;
        foreach (var m in r.Markets) m.PopBought = null;
        r.Markets[Catalog.LiquorId].Price = 5; Drink(r, 80 / 0.21 / 5, 80 / 0.21 / 5);
        r.LastTradePotential = 777; w.ShipCapacity = 4500; w.ColonialShipBurden = 0.5; w.CostPriceLevel = 10.0 / Catalog.RefPrices[Catalog.SailingShipId]; w.ShipSteamShare = new Share(0.0); w.FiscalFundingRatio = new Share(1.0);
        r.Markets[Catalog.AdminId].Price = 4.0;
        foreach (var g in Catalog.Goods) if (g.Nutrition > 0 && !g.NonTradeable) { r.Markets[g.Id].Stock = 1e6; r.Markets[g.Id].Price = 1e-3; }
        r.Markets[Catalog.QuinineId].Stock = 1e6; r.Markets[Catalog.SailingShipId].Stock = 1e6; r.Markets[Catalog.SailingShipId].Price = 25.0; r.Markets[Catalog.SteamshipId].Stock = 0;
        Assert.Equal(0.0, Discovery.GoodGate(r, Catalog.SteamshipId));   // 前提：汽船は未発見＝帆船だけ
        me._fleetDriven = false; me.NavalShare = new Share(0.5); me.Military = 1e9; me.LandSurplus = 1e12; me.IsPlayer = false;
        Move(w, at);
        return (sim, w, me);
    }

    /// <summary>先月に農民と労働者が買った酒の量を置く。</summary>
    private static void Drink(Region r, double farmers, double workers) { var b = new double[(int)PopClass.Worker + 1]; b[PopClass.Peasant] = farmers; b[PopClass.Worker] = workers; r.Markets[Catalog.LiquorId].PopBought = b; }
    private static void Move(World w, string at) { var (lat, lon) = Places.Coord(at); w.Latitude = lat; w.Longitude = lon; }
    private static double GreatCircle(World w, string to) { var (lat, lon) = Places.Coord(to); return Geo.DistanceKm(w.Latitude, w.Longitude, lat, lon); }
    private static double Sea(World w, string to) { var (lat, lon) = Places.Coord(to); return Geo.SeaDistanceKm(w.Latitude, w.Longitude, lat, lon, w.Diplomacy!.ChokeOpenFor(Diplomacy.SuezId, w.SelfPower), w.Diplomacy.ChokeOpenFor(Diplomacy.PanamaId, w.SelfPower)); }

    private static Diplomacy.LandGain Gain(World w, Power t) => Diplomacy.LandGainOf(w, t, w.Coef, Diplomacy.LandRatesOf(w, w.Coef));
    private static void AiStep(World w) => typeof(Diplomacy).GetMethod("TryAiSubjugate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(w.Diplomacy, [w.SelfPower, w.Coef]);
    private static bool Owns(World w, string land) => w.Regions.Any(r => r.Name == land);
    private static void Near(double expected, double actual, double rel = 1e-9) => Assert.True(Math.Abs(actual - expected) <= rel * Math.Abs(expected), $"期待 {expected:R}・実 {actual:R}");

    [Theory]
    [InlineData("アクモラ", true)]     // 首都が土地と同じ場所＝距離の費用がほぼ無い
    [InlineData("ダニーデン", false)]  // 地球の反対側に近い首都＝行政が倍を超え、船も要る
    public void 近い土地は取り遠い土地は取らない_4つの項は手の数に合う(string capital, bool takes)
    {
        var (sim, w, _) = Board(capital);
        var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800));
        var g = Gain(w, t);
        double km = GreatCircle(w, "アクモラ"), sea = Sea(w, "アクモラ");
        Assert.True(takes ? km < 1 : km > 10_000, $"前提が崩れた：大圏 {km} km");
        Near(800 * 0.1 * 0.435, g.Tax); Near(800 * 0.1, g.Monopoly);
        Near(800 * 0.08 * (1 + km / 10_000), g.Admin); Near(0.12 * sea / 10_000 * 800 / Unit * 20, g.Ship);
        Near(g.Tax + g.Monopoly - g.Admin - g.Ship, g.Net);
        AiStep(w);
        Assert.Equal(takes, Owns(w, "アクモラ"));
        Assert.Equal(takes ? 0 : 1, t.ColonyList.Count);
        Assert.Empty(sim.Diplomacy.Wars);
    }

    [Fact]
    public void 船の費用を上げると候補から外れ戻すと戻る()
    {
        var (sim, w, _) = Board("マノクワリ");
        var t = Empty(sim.Diplomacy, "マレー", 0.5, Land("マレー", 550));   // 統治の区分の無い土地＝届き 0.7
        double level = w.CostPriceLevel;
        Near(550 * 0.1 * 0.7, Gain(w, t).Tax);
        double net0 = Gain(w, t).Net, ship0 = Gain(w, t).Ship;
        Assert.True(net0 > 0 && ship0 > 0, $"前提が崩れた：損得 {net0}・船 {ship0}");
        double up = 1 + 1.1 * net0 / ship0;   // 損得のちょうど 1.1 倍だけ船の費用を増やす
        w.CostPriceLevel = level * up;
        Near(-0.1 * net0, Gain(w, t).Net, 1e-6);
        AiStep(w); Assert.False(Owns(w, "マレー"), "船が高いのに取った");
        w.CostPriceLevel = level; w.ShipCapacity = 4500 * up;   // 船腹が同じだけ大きくても同じ
        Near(-0.1 * net0, Gain(w, t).Net, 1e-6);
        AiStep(w); Assert.False(Owns(w, "マレー"), "船腹が大きいのに取った");
        w.ShipCapacity = 4500;
        AiStep(w); Assert.True(Owns(w, "マレー"), "戻しても取らない");
    }

    [Fact]
    public void 市場の船の値段と潜在量が一時に十分の一でも損の土地は取らない()
    {
        var (sim, w, _) = Board("マノクワリ");
        var t = Empty(sim.Diplomacy, "マレー", 0.5, Land("マレー", 550));
        var g = Gain(w, t); w.ShipCapacity *= 1 + 1.1 * g.Net / g.Ship;   // 船の費用だけで損になる盤
        double loss = Gain(w, t).Net; Near(-0.1 * g.Net, loss, 1e-6);
        w.Region.Markets[Catalog.SailingShipId].Price /= 10; w.Region.LastTradePotential /= 10;
        Assert.Equal(loss, Gain(w, t).Net);
        AiStep(w); Assert.False(Owns(w, "マレー"), "安い月の当たりで取った");
    }

    [Theory]
    [InlineData(0.0, 0.42, 0.4)]
    [InlineData(0.5, 0.435, 0.7)]
    [InlineData(1.0, 0.45, 1.0)]
    public void 税と専売と行政は同じ手本の充足で読む(double fill, double delivery, double reach)
    {
        var (sim, w, _) = Board("アクモラ");
        var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800));
        w.Region.AdminFill = fill;
        var g = Gain(w, t);
        Near(800 * 0.1 * delivery, g.Tax); Near(800 * 0.1 * reach / 0.7, g.Monopoly);
        if (fill > 0) Near(800 * 0.04 * fill * 4, g.Admin); else Assert.Equal(0.0, g.Admin);   // 役人が居ない分は払わない
    }

    [Fact]
    public void 専売の見込みは農民の買いだけで読む()
    {
        var (sim, w, _) = Board("アクモラ"); var r = w.Region;
        var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800));
        double q = r.Markets[Catalog.LiquorId].PopBought![PopClass.Peasant];
        foreach (double workers in new[] { 0.0, 10 * q })   // 上の層と町の層がどれだけ買っても同じ
        {
            Drink(r, q, workers); r.StateSpent[(int)TreasuryCat.StateMonopoly] = -0.21 * 5 * (q + workers);
            r.Pops.First(p => p.ClassId == PopClass.Worker).PaidPerMonth = new MoneyPerMonth(200 + 5 * workers);
            Near(80, Gain(w, t).Monopoly);
        }
        Drink(r, 0, 10 * q); Assert.Equal(0.0, Gain(w, t).Monopoly);   // 農民が買わない国は 0
        Assert.False(Gain(w, t).Net > 0); AiStep(w); Assert.False(Owns(w, "アクモラ"), "専売の無い損の土地を取った");
    }

    [Fact]
    public void 植民地を持つ国は植民地の実の専売と行政を手本にする()
    {
        var (sim, w, me) = Board("アクモラ"); var d = sim.Diplomacy;
        var t = Empty(d, "カザフ草原", 0.5, Land("アクモラ", 800));
        var home = Gain(w, t);
        Assert.True(w.Invade(Empty(d, "一つ目", 0.0, Land("マレー", 400))));
        var col = w.Regions.Single(r => r.Name == "マレー");
        col.StateMonopolyMargins = w.StateMonopolyMargins; col.AdminFill = 0.1; col.Markets[Catalog.AdminId].Price = 10; col.Markets[Catalog.LiquorId].Price = 5;
        Drink(col, 4, 0);   // 400 千人の農民が 20 の額を買う：専売 20×0.3×(1−0.6×0.9)＝2.76
        var g = Gain(w, t);
        Near(800 * 2.76 / 400, g.Monopoly); Near(800 * 0.04 * 0.1 * 10, g.Admin);
        Near(home.Tax / 0.435 * 0.423 * 800 / 1200, g.Tax);   // 満額は自国の全ての農民で割る（新しい 400 千人はまだ稼ぎが 0）
    }

    [Fact]
    public void プレイヤーの侵略は損の土地でも通る()
    {
        var (sim, w, me) = Board("ダニーデン");
        var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800));
        Assert.True(Gain(w, t).Net < 0, "前提が崩れた：損の土地でない");
        AiStep(w); Assert.False(Owns(w, "アクモラ"));
        me.IsPlayer = true;
        Assert.True(w.CanInvade(t, out string why), why);
        Assert.True(w.Invade(t));
        Assert.True(Owns(w, "アクモラ"));
    }

    [Theory]
    [InlineData(7, true)]
    [InlineData(8, false)]
    public void 属国の上限は国のある標的だけを断る(int dependents, bool stateOpen)
    {
        var (sim, w, me) = Board("アクモラ", state: true); var d = sim.Diplomacy;
        var land = Empty(d, "カザフ草原", 0.5, Land("アクモラ", 800));
        var state = sim.Nations[1].World.SelfPower!;
        Assert.Equal(PowerRank.Minor, d.RankOf(state));
        for (int i = 0; i < dependents; i++) d.SetDependency(me, Empty(d, "属国" + i, 0.1));
        Assert.Equal(dependents, d.DependentCount(me)); Assert.Equal(8, w.Coef.MaxDependents);
        Assert.Equal(stateOpen, w.CanInvade(state, out string why)); Assert.Equal(stateOpen ? "" : "属国が上限", why);
        Assert.True(w.CanInvade(land, out why), why);
        Assert.Equal(stateOpen ? 0 : 6, Instruments.WarShadowGate(w, d, w.Coef, me, state));
        Assert.Equal(0, Instruments.WarShadowGate(w, d, w.Coef, me, land));
        if (stateOpen) return;
        AiStep(w);   // 上限の下でも、得のある土地は取る
        Assert.True(Owns(w, "アクモラ"));
    }

    [Fact]
    public void 一か所ぶんの負担の和は月の歩の負担で取った後の増えは見込みに合う()
    {
        var (sim, w, me) = Board("カンパラ"); var c = w.Coef;
        foreach (var row in Enumerable.Range(0, Catalog.Discoveries.Length).Where(i => Catalog.Discoveries[i].Good == Catalog.SteamshipId)) w.Discovered[row] = true;
        w.Region.Discovered = w.Discovered; w.ShipSteamShare = new Share(0.5);
        double relief = 0.5 + 0.5 / c.ShipTier2CapMult;
        Assert.True(c.ShipTier2CapMult > 1 && Discovery.GoodGate(w.Region, Catalog.SteamshipId) == 1.0, "前提が崩れた：汽船の割り引きが無い");
        (string Name, double PopK)[] lands = [("ドンゴラ", 100), ("センナール", 500), ("ファショダ", 300)];
        var t = Empty(sim.Diplomacy, "スーダン", 0.5, [.. lands.Select(l => Land(l.Name, l.PopK))]);
        var rates = Diplomacy.LandRatesOf(w, c); double plan = Diplomacy.LandGainOf(w, t, c, rates).Ship / rates.ShipPerBurden;
        Near(3000 * 0.02 * w.CostPriceLevel * (0.5 * Catalog.RefPrices[Catalog.SailingShipId] / 30 + 0.5 * Catalog.RefPrices[Catalog.SteamshipId] / (30 * c.ShipTier2CapMult)), rates.ShipPerBurden);   // 船の代金は今の船腹の帆船と汽船の割合
        Colonial.Step(w, c); double before = w.ColonialShipBurden;
        Assert.True(w.Invade(t)); Assert.Equal(3, w.Regions.Count(r => r.Tier == RegionTier.Colonial));
        Colonial.Step(w, c); double added = w.ColonialShipBurden - before;
        double hand = lands.Sum(l => 0.12 * Sea(w, l.Name) / 10_000 * l.PopK / Unit) * relief;
        Assert.True(hand > 0); Near(hand, added); Near(hand, plan);
        double sum = 0; foreach (var r in w.Regions) if (r.Tier == RegionTier.Colonial) sum += Colonial.ShipBurdenOf(w, c, r.Name, r.SumPopulation());
        Near(w.ColonialShipBurden, sum * Colonial.SteamRelief(w, c).Relief, 1e-12);
    }

    [Fact]
    public void 土地が3つの標的の損得は1つずつの和()
    {
        var (sim, w, _) = Board("アクモラ"); var d = sim.Diplomacy;
        Colony[] lands = [Land("ドンゴラ", 100), Land("センナール", 500), Land("ファショダ", 300)];
        var all = Gain(w, Empty(d, "スーダン", 0.5, lands));
        var one = lands.Select((l, i) => Gain(w, Empty(d, "一つ" + i, 0.5, l))).ToArray();
        Near(one.Sum(g => g.Tax), all.Tax); Near(one.Sum(g => g.Monopoly), all.Monopoly); Near(one.Sum(g => g.Admin), all.Admin); Near(one.Sum(g => g.Ship), all.Ship);
        Near(900 * 0.1 * 0.435, all.Tax); Near(900 * 0.1, all.Monopoly);
        Near(lands.Sum(l => l.PopSize * 0.08 * (1 + GreatCircle(w, l.Name) / 10_000)), all.Admin);
        Near(lands.Sum(l => 0.12 * Sea(w, l.Name) / 10_000 * l.PopSize / Unit * 20), all.Ship);
    }

    [Fact]
    public void 国の無い土地の魅力は土地の数から始まる()
    {
        // 土地 1・軍 0＝1÷1、土地 2・軍 0.8＝2÷1.8＝1.11（旧の〈＋1〉なら 2÷1 と 3÷1.8＝1.67 で前の方を取る）
        var (sim, w, _) = Board("バンダアチェ"); w.Coef.DistanceWarDecay = 0;   // 投射は距離に依らない
        var one = Empty(sim.Diplomacy, "一つの土地", 0.0, Land("バンダアチェ", 500));
        var two = Empty(sim.Diplomacy, "二つの土地", 0.8, Land("ポートモレスビー", 500), Land("マノクワリ", 500));
        Assert.True(Gain(w, one).Net > 0 && Gain(w, two).Net > 0, "前提が崩れた：どちらも得の土地でない");
        double p1 = sim.Diplomacy.Projection(w.SelfPower!, one, w.Coef), p2 = sim.Diplomacy.Projection(w.SelfPower!, two, w.Coef);
        Assert.True(Math.Abs(p1 - p2) < 1e-6 * p1, $"前提が崩れた：投射が違う（{p1}・{p2}）");
        AiStep(w);
        Assert.True(Owns(w, "ポートモレスビー") && Owns(w, "マノクワリ")); Assert.False(Owns(w, "バンダアチェ"));
        AiStep(w); Assert.True(Owns(w, "バンダアチェ"));   // 次の回に残りを取る
    }

    [Fact]
    public void 手本の充足まで育った州の届きと行政の倍率は見込みと同じ()
    {
        var (sim, w, _) = Board("バンダアチェ");
        var t = Empty(sim.Diplomacy, "二つの土地", 0.5, Land("マレー", 550), Land("アクモラ", 800));
        var g = Gain(w, t);
        Assert.True(w.Invade(t));
        var a = w.Regions.Single(r => r.Name == "マレー"); var b = w.Regions.Single(r => r.Name == "アクモラ");
        Near(0.7, Politics.RuleDelivery(a, w.Coef)); Near(0.42, Politics.RuleDelivery(b, w.Coef));   // 取った直後は充足 0
        a.AdminFill = b.AdminFill = 0.5;   // 手本（本国）と同じ充足まで育った時
        Near(0.1 * (550 * Politics.RuleDelivery(a, w.Coef) + 800 * Politics.RuleDelivery(b, w.Coef)), g.Tax);
        Near(0.08 * (550 * Fiscal.AdminDistanceMul(w, a) + 800 * Fiscal.AdminDistanceMul(w, b)), g.Admin);
    }

    [Fact]
    public void 農民と買いと船が無くても見込みは有限で農民が戻れば取る()
    {
        var (sim, w, _) = Board("アクモラ"); var r = w.Region;
        var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800));
        var farmer = r.Pops.First(p => p.ClassId == PopClass.Peasant);
        farmer.Size = 0;
        var g = Gain(w, t);
        Assert.Equal(0.0, g.Tax); Assert.Equal(0.0, g.Monopoly); Assert.True(g.Admin > 0 && double.IsFinite(g.Net) && g.Net < 0);
        AiStep(w); Assert.False(Owns(w, "アクモラ"));
        r.Markets[Catalog.LiquorId].PopBought = null;   // 誰も買わなかった月
        farmer.Size = 800;
        Assert.Equal(0.0, Gain(w, t).Monopoly);
        w.ShipCapacity = 0;   // 船の無い国
        Assert.Equal(0.0, Gain(w, t).Ship);
        w.ShipCapacity = 4500; Drink(r, 80 / 0.21 / 5, 0);
        AiStep(w); Assert.True(Owns(w, "アクモラ"));
    }

    [Fact]
    public void 侵略の表は見込みの4項と見込みと実の船の負担を書き国のある標的は空()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_land_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, null);
            var (sim, w, _) = Board("カンパラ", state: true); var c = w.Coef;
            Instruments.Phase(sim, 1789UL, "open");
            (string Name, double PopK)[] lands = [("ドンゴラ", 100), ("センナール", 500), ("ファショダ", 300)];
            var t = Empty(sim.Diplomacy, "スーダン", 0.5, [.. lands.Select(l => Land(l.Name, l.PopK))]);
            double admin = lands.Sum(l => l.PopK * 0.08 * (1 + GreatCircle(w, l.Name) / 10_000)), burden = lands.Sum(l => 0.12 * Sea(w, l.Name) / 10_000 * l.PopK / Unit);
            Assert.True(w.Invade(t));
            w.Regions.Single(r => r.Name == "ドンゴラ").Pops.First(p => p.ClassId == PopClass.Peasant).Size = 200;   // 月の歩の前に住民が 100 増えた＝実の負担は見込みと別に読む
            double after = burden + 0.12 * Sea(w, "ドンゴラ") / 10_000 * 100 / Unit;
            Colonial.Step(w, c); Colonial.Step(w, c);   // 2 回目の月は足さない
            Assert.True(w.Invade(sim.Nations[1].World.SelfPower!));
            Colonial.Step(w, c);
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "invade_s1789.tsv"));
            var h = lines[0].Split('\t'); Assert.Equal(3, lines.Length);
            string S(int row, string col) => lines[row].Split('\t')[Array.IndexOf(h, col)];
            double G(string col) => double.Parse(S(1, col), System.Globalization.CultureInfo.InvariantCulture);
            Near(900 * 0.1 * 0.435, G("landTaxPerMonth"), 1e-6); Near(90, G("landMonopolyPerMonth"), 1e-6); Near(admin, G("landAdminPerMonth"), 1e-6); Near(burden * 20, G("landShipPerMonth"), 1e-6);
            Near(burden, G("landShipBurdenIndex"), 1e-6); Near(after, G("landShipBurdenAddedIndex"), 1e-6);
            foreach (string col in new[] { "landTaxPerMonth", "landMonopolyPerMonth", "landAdminPerMonth", "landShipPerMonth", "landShipBurdenIndex", "landShipBurdenAddedIndex" }) Assert.Equal("nan", S(2, col));
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 侵略の表は取った5年後の1年の実の税と専売と行政と船と持っている土地の数を書く()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_land5_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, null);
            var (sim, w, _) = Board("カンパラ"); var c = w.Coef;
            Instruments.Phase(sim, 1789UL, "open");
            var t = Empty(sim.Diplomacy, "スーダン", 0.5, Land("ドンゴラ", 100), Land("センナール", 500));
            Assert.True(w.Invade(t)); long start = w.Tick;
            var a = w.Regions.Single(r => r.Name == "ドンゴラ"); var b = w.Regions.Single(r => r.Name == "センナール");
            double ship = 0;
            for (int m = 0; m < 80; m++)
            {
                w.Tick = start + (long)m * Calendar.DaysPerMonth; bool on = m is >= 60 and < 72;
                a.StateSpent[(int)TreasuryCat.StateMonopoly] = on ? -3 : -99; a.StateSpent[(int)TreasuryCat.Admin] = on ? 5 : 99; w.Region.StateSpent[(int)TreasuryCat.Admin] = 77;   // 本国の分は読まない
                if (m == 66) w.Regions.Remove(b);   // 途中で 1 つ手放す＝持っている土地の数は 1.5
                if (on) ship += Diplomacy.LandRatesOf(w, c).ShipPerBurden * (Colonial.ShipBurdenOf(w, c, "ドンゴラ", 100) + (m < 66 ? Colonial.ShipBurdenOf(w, c, "センナール", 500) : 0));   // 月の歩の前の負担で読む
                Colonial.Step(w, c);
                Instruments.LandTax(w, [a.Pops[1], w.Region.Pops[1]], [on ? 7 : 99, 55]);
            }
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "invade_s1789.tsv")); var h = lines[0].Split('\t');
            double G(string col) => double.Parse(lines[1].Split('\t')[Array.IndexOf(h, col)], System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(2.0, G("landCount")); Assert.Equal(2.0, G("landShipBurdenAddedLandCount"));
            Near(1.5, G("land5yHeldCount")); Near(7, G("land5yTaxPerMonth")); Near(3, G("land5yMonopolyPerMonth")); Near(5, G("land5yAdminPerMonth")); Near(ship / 12, G("land5yShipPerMonth"), 1e-6);
            Assert.True(double.IsNaN(G("land20yTaxPerMonth")));   // まだ来ていない年は空
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
