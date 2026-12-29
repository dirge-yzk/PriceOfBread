using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2331) AI の国は、国の無い土地を、取った月から増える税が補給の船の費用の見込みを上回る時だけ取る（設計 root1226_emptyland.md 版 4・root1227_emptyland3.md）。見込みだけが残り、実の船は塞がらない（線 fx/supplyship・設計 root1229_seahaul.md 段 1）。
/// 盤面は試験の中で置く：自国は 1 州・農民 800（千人）と労働者 200・所得税 0.1・農民の稼ぎは千人あたり 1・専売の取り 9,999 と行政の値段 77 と行政の充足 0.5（読まれない事を見る）・船の容量 30,000・帆船の参照の値段×物価水準＝10（市場の値段は 25＝読まれない事を見る）。
/// 手の数：税 0.1／千人・船 30,000×0.02×10÷30＝200／負担 1。土地の届きは 0.7×(0.1＋0.5)＝0.42（統治の区分のある土地）。距離だけは Geo の物差しで読む。</summary>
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
        w.SocialSecurity = 0; w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw; w.FiscalCapacityPerMonth = new MoneyPerMonth(1e9);   // 救貧法の段。給付は月の歩の頭だけで払う＝この盤は月を進めないので 0・見込みの式も読まない
        Array.Clear(r.StateSpent); r.StateSpent[(int)TreasuryCat.StateMonopoly] = -9999; r.AdminFill = 0.5;
        r.LastTradePotential = 777; w.ShipCapacity = 30000; w.CostPriceLevel = 10.0 / Catalog.RefPrices[Catalog.SailingShipId]; w.ShipSteamShare = new Share(0.0); w.FiscalFundingRatio = new Share(1.0);
        r.Markets[Catalog.AdminId].Price = 77;
        foreach (var g in Catalog.Goods) if (g.Nutrition > 0 && !g.NonTradeable) { r.Markets[g.Id].Stock = 1e6; r.Markets[g.Id].Price = 1e-3; }
        r.Markets[Catalog.QuinineId].Stock = 1e6; r.Markets[Catalog.SailingShipId].Stock = 1e6; r.Markets[Catalog.SailingShipId].Price = 25.0; r.Markets[Catalog.SteamshipId].Stock = 0;
        Assert.Equal(0.0, Discovery.GoodGate(r, Catalog.SteamshipId));   // 前提：汽船は未発見＝帆船だけ
        me._fleetDriven = false; me.NavalShare = new Share(0.5); me.Military = 1e9; me.LandSurplus = 1e12; me.IsPlayer = false;
        Move(w, at);
        return (sim, w, me);
    }

    private static void Move(World w, string at) { var (lat, lon) = Places.Coord(at); w.Latitude = lat; w.Longitude = lon; }
    private static double GreatCircle(World w, string to) { var (lat, lon) = Places.Coord(to); return Geo.DistanceKm(w.Latitude, w.Longitude, lat, lon); }
    private static double Sea(World w, string to) { var (lat, lon) = Places.Coord(to); return Geo.SeaDistanceKm(w.Latitude, w.Longitude, lat, lon, w.Diplomacy!.ChokeOpenFor(Diplomacy.SuezId, w.SelfPower), w.Diplomacy.ChokeOpenFor(Diplomacy.PanamaId, w.SelfPower)); }

    private static Diplomacy.LandGain Gain(World w, Power t) => Diplomacy.LandGainOf(w, t, w.Coef, Diplomacy.LandRatesOf(w, w.Coef));
    private static void AiStep(World w) => typeof(Diplomacy).GetMethod("TryAiSubjugate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(w.Diplomacy, [w.SelfPower, w.Coef]);
    private static bool Owns(World w, string land) => w.Regions.Any(r => r.Name == land);
    private static void Near(double expected, double actual, double rel = 1e-9) => Assert.True(Math.Abs(actual - expected) <= rel * Math.Abs(expected), $"期待 {expected:R}・実 {actual:R}");

    [Theory]
    [InlineData("アクモラ", true)]     // 首都が土地と同じ場所＝距離の費用がほぼ無い
    [InlineData("ダニーデン", false)]  // 地球の反対側に近い首都＝補給の船が税を上回る
    public void 近い土地は取り遠い土地は取らない_税と船は手の数に合う(string capital, bool takes)
    {
        var (sim, w, _) = Board(capital);
        var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800));
        var g = Gain(w, t);
        double km = GreatCircle(w, "アクモラ"), sea = Sea(w, "アクモラ");
        Assert.True(takes ? km < 1 : km > 10_000, $"前提が崩れた：大圏 {km} km");
        Near(800 * 0.1 * 0.42, g.Tax); Near(0.12 * sea / 10_000 * 800 / Unit * 200, g.Ship); Near(g.Tax - g.Ship, g.Net);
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
        w.CostPriceLevel = level; w.ShipCapacity = 30000 * up;   // 船腹が同じだけ大きくても同じ
        Near(-0.1 * net0, Gain(w, t).Net, 1e-6);
        AiStep(w); Assert.False(Owns(w, "マレー"), "船腹が大きいのに取った");
        w.ShipCapacity = 30000;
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

    [Fact]
    public void 本国の専売と役人と買い物は見込みを動かさず取った直後の州はどちらも0から始まる()
    {
        var (sim, w, _) = Board("アクモラ"); var r = w.Region;
        var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800));
        var g = Gain(w, t);
        r.StateSpent[(int)TreasuryCat.StateMonopoly] = 0; r.AdminFill = 1; r.Markets[Catalog.AdminId].Price = 1e6;
        foreach (var p in r.Pops) p.PaidPerMonth = new MoneyPerMonth(1e6);
        Assert.Equal(g, Gain(w, t));   // 旧の形は本国の全ての層の買い物から専売を、必要量の満額から行政を写していた
        AiStep(w);
        var col = w.Regions.Single(x => x.Name == "アクモラ");
        Assert.Equal(0.0, col.AdminFill); Assert.Equal(0.0, col.StateSpent[(int)TreasuryCat.Admin]); Assert.Equal(0.0, col.StateSpent[(int)TreasuryCat.StateMonopoly]); Assert.Equal(0.0, col.Pops.Sum(p => p.Savings.Value));
    }

    [Fact]
    public void 取った月に社会保障の請求は増えず見込みも動かず得の土地を取る()
    {
        // 請求は予算表の行で読む（給付の式の名に依らない）。本国の労働者は手持ち 0＝食の代金がそのまま足りない分になる。取った州は役人が居ない（行政の充足 0）＝届き 0 で請求が立たない
        var (sim, w, _) = Board("アクモラ"); w.ShipCapacity = 0; w.FiscalCapacityPerMonth = new MoneyPerMonth(60);
        var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800));
        var g = Gain(w, t);
        w.SocialSecurityLaw = SocialSecurityLaw.Pension; w.SocialSecurity = 1; w.Policy.SocialSecurityTarget = 1;
        Assert.Equal(g, Gain(w, t));
        double Claim()
        {
            w.Region.Pops.First(p => p.ClassId == PopClass.Worker).SetSavings(0);   // 遠征の糧食の買いで動く本国の手持ちと食の在庫は、測る前に同じに戻す
            foreach (var r in w.Regions) foreach (var f in Catalog.Goods) if (f.Nutrition > 0) r.Markets[f.Id].Stock = 1e6;   // 取った州も食が在り手持ちは 0＝役人が居れば給付の受け手
            return FiscalTables.Budget(w, FiscalFlows.Zero).Spend.Where(l => l.Key is "welfare" or "pension").Sum(l => l.Forecast);
        }
        double before = Claim(); Assert.True(before > 0, "前提が崩れた：請求が立たない");
        AiStep(w); Assert.True(Owns(w, "アクモラ"));
        Assert.Equal(1800, w.Regions.Sum(r => r.Pops.Where(p => !p.Closed && !p.IsModernElite).Sum(p => p.Size)), 6);   // 1,000→1,800
        Assert.Equal(before, Claim(), 6);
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
    [InlineData(ColonialSuffrageLaw.None, 0.65)]
    [InlineData(ColonialSuffrageLaw.OwnNationals, 0.65)]
    [InlineData(ColonialSuffrageLaw.Full, 0.825)]
    public void 成年男子の選挙権の国は納税の同意を植民地格の州の法で読む(ColonialSuffrageLaw law, double consent)
    {
        // 本国の農民は全員が自国民・成年の半分が女＝声 0.5 → 同意は 1−0.35×0.5＝0.825。取った土地の住民は、全員に選挙権を与える法の時だけ同じ声を持ち、ほかは声 0 → 1−0.35＝0.65
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_landc_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, null);
            var (sim, w, _) = Board("マノクワリ"); var c = w.Coef;
            Instruments.Phase(sim, 1789UL, "open");
            c.TaxConsentWeight = 0.35; w.Suffrage = Suffrage.AdultMale; w.ColonialSuffrage = law;
            var farmer = w.Region.Pops.First(p => p.ClassId == PopClass.Peasant); farmer.SetAdultFemaleShare(0.5); farmer.CoreEthnicShare = new Share(1.0);
            Assert.NotEqual(RegionTier.Colonial, w.Region.Tier);
            var t = Empty(sim.Diplomacy, "マレー", 0.5, Land("マレー", 550));   // 届き 0.7
            double tax = 550 * 0.1 * 0.7 * consent;
            Near(tax, Gain(w, t).Tax);
            w.ShipCapacity *= 550 * 0.1 * 0.7 * 0.74 / Gain(w, t).Ship;   // 船の費用を同意 0.65 と 0.825 の間に置く＝読みの違いが、取る取らないを分ける
            bool takes = consent > 0.74;
            AiStep(w); Assert.Equal(takes, Owns(w, "マレー"));
            if (!takes) Assert.True(w.Invade(t));   // 下は、取った後の州の本当の算入と、計器の写し
            var r = w.Regions.Single(x => x.Name == "マレー"); var native = r.Pops.First(p => p.ClassId == PopClass.Peasant);
            Assert.Equal(RegionTier.Colonial, r.Tier); Assert.Equal(law == ColonialSuffrageLaw.Full ? 1.0 : 0.0, InterestGroups.SuffrageInclusion(w, r, native));
            Instruments.Close(sim);
            var inv = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "invade_s1789.tsv")); Assert.Equal(2, inv.Length);
            Near(tax, double.Parse(inv[1].Split('\t')[Array.IndexOf(inv[0].Split('\t'), "landTaxPerMonth")], System.Globalization.CultureInfo.InvariantCulture), 1e-6);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>見込みの船の負担は、土地ごとの手の数（海路÷1 万 km×住民×0.12）の和×蒸気の割り引き。取った後の船の目標は、取った土地の荷が立つまで動かない（荷を積まない船は要らない）。</summary>
    [Fact]
    public void 見込みの船の負担は土地ごとの手の数の和で取った後に船は要らない()
    {
        var (sim, w, me) = Board("カンパラ"); var c = w.Coef;
        foreach (var row in Enumerable.Range(0, Catalog.Discoveries.Length).Where(i => Catalog.Discoveries[i].Good == Catalog.SteamshipId)) w.Discovered[row] = true;
        w.Region.Discovered = w.Discovered; w.ShipSteamShare = new Share(0.5); w.Region.Markets[Catalog.CrudeOilId].LastProduced = 0;   // 燃料は石炭
        double relief = 0.5 + 0.5 / c.ShipTier2CapMult;
        Assert.True(c.ShipTier2CapMult > 1 && Discovery.GoodGate(w.Region, Catalog.SteamshipId) == 1.0, "前提が崩れた：汽船の割り引きが無い");
        (string Name, double PopK)[] lands = [("ドンゴラ", 100), ("センナール", 500), ("ファショダ", 300)];
        var t = Empty(sim.Diplomacy, "スーダン", 0.5, [.. lands.Select(l => Land(l.Name, l.PopK))]);
        var rates = Diplomacy.LandRatesOf(w, c); double plan = Diplomacy.LandGainOf(w, t, c, rates).Ship / rates.ShipPerBurden;
        Near(30000 * w.CostPriceLevel * (0.02 * (0.5 * Catalog.RefPrices[Catalog.SailingShipId] / 30 + 0.5 * Catalog.RefPrices[Catalog.SteamshipId] / (30 * c.ShipTier2CapMult)) + 0.5 * 0.0016 * Catalog.RefPrices[Catalog.CoalId]), rates.ShipPerBurden);   // 船の代金は今の船腹の帆船と汽船の割合・燃料は汽船の分だけ
        double hand = lands.Sum(l => 0.12 * Sea(w, l.Name) / 10_000 * l.PopK / Unit) * relief;
        Assert.True(hand > 0); Near(hand, plan);
        Assert.True(w.Invade(t)); Assert.Equal(3, w.Regions.Count(r => r.Tier == RegionTier.Colonial));
        Assert.Equal(777.0, Transport.Target(w, c));
    }

    /// <summary>汽船を発見済み・船腹は全て汽船・燃料は石炭（<paramref name="oil"/> なら原油）の盤。戻り値＝船腹 1 あたりの月の〈船の代金・燃料〉（参照の値段×物価水準・手の数）。</summary>
    private static (double Ship, double Fuel) Steamers(World w, bool oil = false)
    {
        foreach (var row in Enumerable.Range(0, Catalog.Discoveries.Length).Where(i => Catalog.Discoveries[i].Good == Catalog.SteamshipId)) w.Discovered[row] = true;
        var m = w.Region.Markets; w.Region.Discovered = w.Discovered; w.ShipSteamShare = new Share(1.0);
        Assert.Equal(1.0, Discovery.GoodGate(w.Region, Catalog.SteamshipId)); Assert.Equal(0.0016, w.Coef.ShipFuelRate); Assert.Equal(1.5, w.Coef.ColonyFuelOilEnergyRatio); Assert.Equal(2.5, w.Coef.ShipTier2CapMult);
        m[Catalog.CoalId].Price = Catalog.RefPrices[Catalog.CoalId] * w.CostPriceLevel; m[Catalog.CrudeOilId].Price = m[Catalog.CoalId].Price; m[Catalog.CrudeOilId].LastProduced = oil ? 1e9 : 1e-3;   // 同じ値段なら熱量の大きい原油が安い＝船隊に足りる産出がある時だけ選ばれる（わずかな産油では石炭のまま）
        return (0.02 * Catalog.RefPrices[Catalog.SteamshipId] / 75 * w.CostPriceLevel, 0.0016 * (oil ? Catalog.RefPrices[Catalog.CrudeOilId] / 1.5 : Catalog.RefPrices[Catalog.CoalId]) * w.CostPriceLevel);
    }

    [Fact]
    public void 船の代金だけなら得でも燃料まで足すと損の土地は取らない()
    {
        var (sim, w, _) = Board("マノクワリ"); var (ship, fuel) = Steamers(w);
        var t = Empty(sim.Diplomacy, "マレー", 0.5, Land("マレー", 550));
        double tax = 550 * 0.1 * 0.7, burden = 0.12 * Sea(w, "マレー") / 10_000 * 550 / Unit / 2.5;
        Assert.True(fuel > 0.2 * ship, $"前提が崩れた：燃料 {fuel}・船 {ship}");
        w.ShipCapacity = 1.1 * tax / (burden * (ship + fuel));   // 船の代金と燃料の和が税のちょうど 1.1 倍
        Near(1.1 * tax, Gain(w, t).Ship); Assert.True(1.1 * tax * ship / (ship + fuel) < tax, "前提が崩れた：船の代金だけで損");
        AiStep(w); Assert.False(Owns(w, "マレー"), "燃料を数えずに取った");
        w.ShipSteamShare = new Share(1.0); w.Coef.ShipFuelRate = 0;   // 燃料の要らない船
        Near(1.1 * tax * ship / (ship + fuel), Gain(w, t).Ship);
        AiStep(w); Assert.True(Owns(w, "マレー"), "燃料が要らないのに取らない");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 燃料の見込みは手の数と計器の列に合う(bool oil)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_landf_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, null);
            var (sim, w, _) = Board("カンパラ"); var c = w.Coef; var (ship, fuel) = Steamers(w, oil);
            Instruments.Phase(sim, 1789UL, "open");
            var t = Empty(sim.Diplomacy, "スーダン", 0.5, Land("ドンゴラ", 100), Land("センナール", 500));
            double burden = (Sea(w, "ドンゴラ") * 100 + Sea(w, "センナール") * 500) * 0.12 / 10_000 / Unit / 2.5, plan = Gain(w, t).Ship;
            Near(30000 * burden * (ship + fuel), plan);
            Assert.True(w.Invade(t));
            Instruments.Close(sim);
            var inv = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "invade_s1789.tsv")); double G(string col) => double.Parse(inv[1].Split('\t')[Array.IndexOf(inv[0].Split('\t'), col)], System.Globalization.CultureInfo.InvariantCulture);
            Near(30000 * burden * (ship + fuel), G("landShipPerMonth"), 1e-6);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 土地が3つの標的の損得は1つずつの和()
    {
        var (sim, w, _) = Board("アクモラ"); var d = sim.Diplomacy;
        Colony[] lands = [Land("ドンゴラ", 100), Land("センナール", 500), Land("ファショダ", 300)];
        var all = Gain(w, Empty(d, "スーダン", 0.5, lands));
        var one = lands.Select((l, i) => Gain(w, Empty(d, "一つ" + i, 0.5, l))).ToArray();
        Near(one.Sum(g => g.Tax), all.Tax); Near(one.Sum(g => g.Ship), all.Ship);
        Near(900 * 0.1 * 0.42, all.Tax);
        Near(lands.Sum(l => 0.12 * Sea(w, l.Name) / 10_000 * l.PopSize / Unit * 200), all.Ship);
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
    public void 取った直後の州の届きは見込みと同じ()
    {
        var (sim, w, _) = Board("バンダアチェ");
        var t = Empty(sim.Diplomacy, "二つの土地", 0.5, Land("マレー", 550), Land("アクモラ", 800));
        var g = Gain(w, t);
        Assert.True(w.Invade(t));
        var a = w.Regions.Single(r => r.Name == "マレー"); var b = w.Regions.Single(r => r.Name == "アクモラ");
        Near(0.7, Politics.RuleDelivery(a, w.Coef)); Near(0.42, Politics.RuleDelivery(b, w.Coef));
        Near(0.1 * (550 * Politics.RuleDelivery(a, w.Coef) + 800 * Politics.RuleDelivery(b, w.Coef)), g.Tax);
    }

    [Fact]
    public void 農民と船が無くても見込みは有限で農民が戻れば取る()
    {
        var (sim, w, _) = Board("アクモラ");
        var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800));
        var farmer = w.Region.Pops.First(p => p.ClassId == PopClass.Peasant);
        farmer.Size = 0;
        var g = Gain(w, t);
        Assert.Equal(0.0, g.Tax); Assert.True(double.IsFinite(g.Net) && !(g.Net > 0));
        AiStep(w); Assert.False(Owns(w, "アクモラ"));
        farmer.Size = 800;
        w.ShipCapacity = 0;   // 船の無い国
        Assert.Equal(0.0, Gain(w, t).Ship);
        w.ShipCapacity = 30000;
        AiStep(w); Assert.True(Owns(w, "アクモラ"));
    }

    [Fact]
    public void 侵略の表は見込みの税と船と船の負担を書き国のある標的は空()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_land_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, null);
            var (sim, w, _) = Board("カンパラ", state: true); var c = w.Coef;
            Instruments.Phase(sim, 1789UL, "open");
            (string Name, double PopK)[] lands = [("ドンゴラ", 100), ("センナール", 500), ("ファショダ", 300)];
            var t = Empty(sim.Diplomacy, "スーダン", 0.5, [.. lands.Select(l => Land(l.Name, l.PopK))]);
            double burden = lands.Sum(l => 0.12 * Sea(w, l.Name) / 10_000 * l.PopK / Unit);
            double net = Gain(w, t).Net;
            Assert.True(w.Invade(t));
            Assert.True(w.Invade(sim.Nations[1].World.SelfPower!));
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "invade_s1789.tsv"));
            var h = lines[0].Split('\t'); Assert.Equal(3, lines.Length);
            string S(int row, string col) => lines[row].Split('\t')[Array.IndexOf(h, col)];
            double G(string col) => double.Parse(S(1, col), System.Globalization.CultureInfo.InvariantCulture);
            Near(900 * 0.1 * 0.42, G("landTaxPerMonth"), 1e-6); Near(burden * 200, G("landShipPerMonth"), 1e-6); Near(net, G("landEngineNetPerMonth"), 1e-6);
            Near(burden, G("landShipBurdenIndex"), 1e-6); Assert.Equal(3.0, G("landCount"));
            foreach (string col in new[] { "landTaxPerMonth", "landShipPerMonth", "landShipBurdenIndex", "landEngineNetPerMonth", "landCount", "land5yTaxPerMonth" }) Assert.Equal("nan", S(2, col));
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 侵略の表は取った5年後の1年の実の税と専売と払いと持っている土地の数を書く()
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
            for (int m = 0; m < 80; m++)
            {
                w.Tick = start + (long)m * Calendar.DaysPerMonth; bool on = m is >= 60 and < 72;
                a.StateSpent[(int)TreasuryCat.StateMonopoly] = on ? -3 : -99; a.StateSpent[(int)TreasuryCat.Admin] = on ? 5 : 99; w.Region.StateSpent[(int)TreasuryCat.Admin] = 77;   // 本国の分は読まない
                a.StateSpent[(int)TreasuryCat.Education] = on ? 2 : 99; a.StateSpent[(int)TreasuryCat.Subsidy] = on ? 0.5 : 99; a.StateSpent[(int)TreasuryCat.Army] = on ? 6 : 99; a.StateSpent[(int)TreasuryCat.FactoryBuild] = on ? 11 : 99; a.StateSpent[(int)TreasuryCat.StateFactory] = on ? -4 : 99; w.Region.StateSpent[(int)TreasuryCat.FactoryBuild] = 77;
                if (m == 66) w.Regions.Remove(b);   // 途中で 1 つ手放す＝持っている土地の数は 1.5
                Instruments.LandMonth(w);
                Instruments.LandTax(w, [a.Pops[1], w.Region.Pops[1]], [on ? 7 : 99, 55]);
            }
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "invade_s1789.tsv")); var h = lines[0].Split('\t');
            double G(string col) => double.Parse(lines[1].Split('\t')[Array.IndexOf(h, col)], System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(2.0, G("landCount"));
            Near(1.5, G("land5yHeldCount")); Near(7, G("land5yTaxPerMonth")); Near(3, G("land5yMonopolyPerMonth")); Near(5, G("land5yAdminPerMonth"));
            Near(2.5, G("land5yPublicPerMonth")); Near(11, G("land5yBuildPerMonth")); Near(6, G("land5yArmyPerMonth")); Near(-4, G("land5yStateFactoryPerMonth"));
            Assert.True(double.IsNaN(G("land20yTaxPerMonth")));   // まだ来ていない年は空
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 侵略の表の実の税は月の徴税の歩を通して埋まる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_land6_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, null);
            var (sim, w, _) = Board("アクモラ"); var c = w.Coef;
            Instruments.Phase(sim, 1789UL, "open");
            Assert.True(w.Invade(Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800)))); long start = w.Tick;
            for (int m = 60; m < 72; m++)
            {
                w.Tick = start + (long)m * Calendar.DaysPerMonth;
                foreach (var r in w.Regions) foreach (var p in r.Pops) { p.SetSavings(1e6); p.EarnedPerMonth = new MoneyPerMonth(p.Size); p.LandRentPerMonth = default; p.LandTaxBasisAdjPerMonth = default; }
                Instruments.LandMonth(w); TaxedFiscal.Step(w, c);
            }
            Instruments.Close(sim);
            var inv = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "invade_s1789.tsv")); double G(string col) => double.Parse(inv[1].Split('\t')[Array.IndexOf(inv[0].Split('\t'), col)], System.Globalization.CultureInfo.InvariantCulture);
            Near(800 * 0.1 * 0.42, G("landTaxPerMonth"), 1e-6); Near(800 * 0.1 * 0.42, G("land5yTaxPerMonth"), 1e-6); Near(1, G("land5yHeldCount"));   // 本国の税は混ざらない
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>月の見張り（Instruments.LandMonth）を試験から直に呼ばず、本体の月の歩だけで 5 年後の列を埋める＝本体が月に 1 回呼ぶ事を見る。</summary>
    [Fact]
    public void 侵略の表の5年後の土地の数は本体の月の歩だけで埋まる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_land7_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, null);
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("スウェーデン")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };   // 手の盤（Board）は層と州を手で抜く＝お金の保存の検査に当たるので、月を進めるここでは使わない
            sim.StepQuarter();
            var w = sim.Nations[0].World; var me = w.SelfPower!; var r0 = w.Region;
            Instruments.Phase(sim, 1789UL, "open");
            foreach (var g in Catalog.Goods) if (g.Nutrition > 0 && !g.NonTradeable) r0.Markets[g.Id].Stock = 1e6;
            r0.Markets[Catalog.QuinineId].Stock = 1e6; r0.Markets[Catalog.SailingShipId].Stock = 1e6;
            me._fleetDriven = false; me.NavalShare = new Share(0.5); me.Military = 1e9; me.LandSurplus = 1e12;
            var t = Empty(sim.Diplomacy, "カザフ草原", 0.5, Land("アクモラ", 800)); bool can = w.CanInvade(t, out var why); Assert.True(can, $"前提：侵略の門 {why}");
            Assert.True(w.Invade(t));
            foreach (var n in sim.Nations) { n.World.Tick += Calendar.DaysPerYear * 5L - Calendar.DaysPerQuarter; n.World.Year += 5; }   // 窓（取った月から 60〜71 か月）の 1 四半期前へ暦だけをずらす
            for (int q = 0; q < 6; q++) sim.StepQuarter();
            Assert.Equal(RegionTier.Colonial, w.Regions.Single(r => r.Name == "アクモラ").Tier);   // 前提：窓の終わりまで植民地格のまま持っている
            Instruments.Close(sim);
            var inv = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "invade_s1789.tsv")); double G(string col) => double.Parse(inv[1].Split('\t')[Array.IndexOf(inv[0].Split('\t'), col)], System.Globalization.CultureInfo.InvariantCulture);
            Near(1, G("land5yHeldCount")); Assert.True(double.IsNaN(G("land20yHeldCount")));
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
