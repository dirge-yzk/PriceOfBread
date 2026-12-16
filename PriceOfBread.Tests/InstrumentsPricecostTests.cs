using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1483) c161pc0：値段と費用の手術の段 S0 の計器 5 表（pcost_s・pstaple_s・ppower_s・pband_s・pclear_s）の番人。事前登録 measurements/m1483_20261201_prereg_pc0.txt の [3] の試験 1〜21。
/// 盤面は試験の中で置き、期待値は盤面に置いた数から手で作る（エンジンを呼ぶのは突き合わせの試験 4・18・19 の試験の側だけ）。
/// 計器の静的な切り替え（<see cref="Instruments.On"/>・PcEveryYears・表の選び）を触るので Instruments の収集で直列に回す。</summary>
[Collection("Instruments")]
public class InstrumentsPricecostTests
{
    private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
    // (1488) T21 の年（書く年・書かない年）。財の番号ではない＝GoodIdGuardTests の〈無名の整数の配列〉に当たらない名前つきの宣言に置く。
    private static readonly int[] PcYearsOn = [1790, 1850, 1880, 1913, 1950];
    private static readonly int[] PcYearsOff = [1789, 1791, 1914];
    private static double Num(string s) => s is "nan" or "na" ? double.NaN : double.Parse(s, Inv);
    private static void Near(double expect, double actual, double rel, string what)
        => Assert.True(Math.Abs(expect - actual) <= rel * Math.Max(1.0, Math.Abs(expect)), $"{what}：期待 {expect:R}・実際 {actual:R}");

    private static Market[] Markets(double price = 1.0)
    {
        var m = new Market[Catalog.Goods.Length];
        for (int g = 0; g < m.Length; g++) m[g] = new Market { Price = price };
        return m;
    }
    private static Region Reg(string name, params Producer[] ps) => new Region { Name = name, Markets = Markets(), Pops = [new Pop { Size = 100 }], Producers = [.. ps] };
    private static World Wd(Coefficients c, params Region[] rs) => new World([.. rs], c);
    private static string Name(int g) => Catalog.Goods[g].Name;

    private static Dictionary<string, string> Row(List<string> rows, string header, int nationOrdinal, string good)
    {
        var h = header.Split('\t'); int seen = -1; string? last = null; int idxRow = -1;
        // 手組みの世界は国の名が同じ（単国）なので、行の並び（国→財）の中で財の名の現れた回数で国を数える
        for (int i = 0; i < rows.Count; i++)
        {
            var c = rows[i].Split('\t');
            if (c[2] != good) continue;
            seen++; if (seen == nationOrdinal) { idxRow = i; break; }
            last = c[1];
        }
        Assert.True(idxRow >= 0, $"行が無い：国 {nationOrdinal}・財 {good}（{last}）");
        var cols = rows[idxRow].Split('\t');
        Assert.Equal(h.Length, cols.Length);
        var d = new Dictionary<string, string>();
        for (int k = 0; k < h.Length; k++) d[h[k]] = cols[k];
        return d;
    }
    private static double PowerCol(World w, string col)
    {
        var h = Instruments.PpowerHeaderText.Split('\t'); int k = Array.IndexOf(h, col);
        Assert.True(k >= 2, $"ppower_s の列が無い：{col}");
        return Instruments.PpowerValues(w)[k - 2];
    }

    private static Producer Flour(double cap, double fill, double output, double mc)
        => new Producer { GoodId = Catalog.FlourId, Capacity = cap, LastInputFill = fill, Output = output, MarginalCost = mc, Inputs = [new Input(Catalog.WheatId, 1.0), new Input(Catalog.CoalId, 0.1)] };

    [Fact]
    public void T01_単位費用は能力と投入充足の重みで産出0の生産者も入る()
    {
        var r = Reg("a", Flour(10, 1.0, 5, 0.2), Flour(30, 0.5, 0, 0.5));
        r.Markets[Catalog.WheatId].Price = 2.0; r.Markets[Catalog.CoalId].Price = 3.0;
        var row = Row(Instruments.PcostRows([Wd(new Coefficients(), r)], 1790), Instruments.PcostHeaderText, 0, Name(Catalog.FlourId));
        // c1＝0.2＋2.0＋0.3＝2.5（重み 10）・c2＝0.5＋2.0＋0.3＝2.8（重み 30×0.5＝15）→ (25＋42)÷25＝2.68
        Near(2.68, Num(row["unitCostCapW"]), 1e-9, "unitCostCapW");
        Near(25.0, Num(row["capFillSum"]), 1e-9, "capFillSum");
        Assert.Equal("1", row["regionsWithProducer"]);
    }

    [Fact]
    public void T02_費用の3つの分の和は単位費用で労働の財は労働の分だけに入る()
    {
        var p = new Producer { GoodId = Catalog.FlourId, Capacity = 10, LastInputFill = 1, Output = 5, MarginalCost = 0.2, Inputs = [new Input(Catalog.FarmLaborId, 0.5), new Input(Catalog.WheatId, 1.0)] };
        var r = Reg("a", p);
        r.Markets[Catalog.FarmLaborId].Price = 0.8; r.Markets[Catalog.WheatId].Price = 2.0;
        var row = Row(Instruments.PcostRows([Wd(new Coefficients(), r)], 1790), Instruments.PcostHeaderText, 0, Name(Catalog.FlourId));
        Near(0.2, Num(row["selfPartCapW"]), 1e-9, "self"); Near(0.4, Num(row["laborPartCapW"]), 1e-9, "labor"); Near(2.0, Num(row["inputPartCapW"]), 1e-9, "input");
        Near(2.6, Num(row["unitCostCapW"]), 1e-9, "unit");
    }

    [Fact]
    public void T03_自己の分は費用の物価で動き州の物価では動かない()
    {
        var p = Flour(10, 1, 5, 0.2);
        var r = Reg("a", p); r.PriceLevel = 1.7;
        r.Markets[Catalog.WheatId].Price = 2.0; r.Markets[Catalog.CoalId].Price = 3.0;
        var c = new Coefficients(); var w = Wd(c, r);
        w.CostPriceLevel = 2.0;
        double u2 = Instruments.PcUnitCost(p, r, w, c, out double s2, out double l2, out double i2);
        w.CostPriceLevel = 4.0;
        double u4 = Instruments.PcUnitCost(p, r, w, c, out double s4, out _, out double i4);
        Near(0.4, s2, 1e-12, "自己の分（費用の物価 2.0）"); Near(0.8, s4, 1e-12, "自己の分（費用の物価 4.0）");
        Near(2.3, i2, 1e-12, "投入の分"); Near(i2, i4, 0, "投入の分は不変"); Assert.Equal(0.0, l2);
        Near(2.7, u2, 1e-12, "単位費用（州の物価 1.7 を掛けない）"); Near(3.1, u4, 1e-12, "単位費用");
    }

    [Fact]
    public void T04_計器の単位費用はエンジンの供給の目標の単位費用と一致()
    {
        var c = new Coefficients { MineralCostFollowsGrade = 1.0 };
        var p = new Producer { GoodId = Catalog.CoalId, IsRgo = true, BuysLabor = true, Capacity = 10, LastInputFill = 1, Output = 5, MarginalCost = 0.4,
            Inputs = [new Input(Catalog.LaborId, 0.5), new Input(Catalog.IronId, 0.1)] };
        Assert.True(Catalog.IsMineral(p.GoodId), "盤面の前提：鉱物の財");
        var r = Reg("a", p); r.EnsureMineralDeposits(); { int k0 = Region.MineralSlot(p.GoodId); r.MineralDepositInitial![k0] = 1.0; r.MineralDeposit![k0] = c.DepositGradeKnee.Value * (0.8 - c.DepositGradeFloor) / (1.0 - c.DepositGradeFloor); }   // 品位 0.8 を膝と床から逆に解いた残り÷初めの量（(1781)）   // (1778) 鉱物ごとの鉱脈
        r.Markets[Catalog.LaborId].Price = 0.9; r.Markets[Catalog.IronId].Price = 2.5; r.Markets[Catalog.CoalId].Price = 3.0;
        var w = Wd(c, r); w.CostPriceLevel = 1.6;
        EconomyStep.SupplyTargetAt(p, r, c, w, false, 1.0, out _, out double mcEngine, out _);
        double mc = Instruments.PcUnitCost(p, r, w, c, out double self, out double labor, out _);
        Near(mcEngine, mc, 1e-12, "単位費用（エンジンの mc の出口）");
        // 手の計算：自己＝0.4×1.6÷0.8・労働＝0.9×0.5（(1750) c223se 電化の省人を消した＝名前どおりの量）
        Near(0.4 * 1.6 / 0.8, self, 1e-12, "自己の分（品位）");
        Near(0.9 * 0.5, labor, 1e-12, "労働の分（名前どおりの量）");
    }

    [Theory]
    [InlineData(10.0, 0.68)]   // u＝(1＋1)÷10＝0.2・(1793) g＝3.6923×0.1÷2.1＝0.17582→(1−g)²＝0.6793（旧 (1−g)÷(1＋g)＝0.70）
    [InlineData(2.0, 0.07)]    // u＝(1＋1)÷2＝1・(1793) g＝3.6923×0.5÷2.5＝0.73846→(1−g)²＝0.0684（旧 0.15）
    public void T05_在庫の見込みfはuから決まり輸出がuに入る(double capacity, double expect)
    {
        var r = Reg("a", Flour(capacity, 1, 1, 0.2));
        r.Markets[Catalog.FlourId].LastDemand = 1.0; r.Markets[Catalog.FlourId].LastExport = 1.0;
        var row = Row(Instruments.PcostRows([Wd(new Coefficients(), r)], 1790), Instruments.PcostHeaderText, 0, Name(Catalog.FlourId));
        Near(2.0 / capacity, Num(row["uP50"]), 1e-9, "uP50");
        Assert.Equal(expect, Math.Round(Num(row["restStockOverTargetP50"]), 2));
    }

    [Fact]
    public void T06_寄せた形の支点は需要と輸出と腐りを読む()
    {
        var r = Reg("a", Flour(10, 1, 5, 0.2));
        r.Markets[Catalog.WheatId].Price = 2.0; r.Markets[Catalog.CoalId].Price = 3.0;
        var m = r.Markets[Catalog.FlourId]; m.LastDemand = 4.0; m.LastExport = 1.0;
        for (int k = 0; k < 12; k++) m.SpoilLog[k] = 0.6;   // 月の腐り 0.6（前の 12 か月の和÷12）
        var c = new Coefficients();
        var row = Row(Instruments.PcostRows([Wd(c, r)], 1790), Instruments.PcostHeaderText, 0, Name(Catalog.FlourId));
        Near(2.5 * (1 + c.SupplySlope * (4.0 + 1.0 + 0.6) / 10.0), Num(row["pivotShiftedDemW"]), 1e-9, "pivotShiftedDemW");
    }

    [Fact]
    public void T07_腹あたりの最安は候補1で米になり候補0では野菜()
    {
        var r = Reg("a");
        r.Markets[Catalog.VegetableId].Price = 0.3; r.Markets[Catalog.BreadId].Price = 1.2; r.Markets[Catalog.RiceId].Price = 1.0;
        r.Markets[Catalog.PotatoId].Price = 5.0; r.Markets[Catalog.MaizeId].Price = 5.0;
        double per1 = Instruments.PcBelly(r, 1, out int g1, out double r1, out double need1, out _);
        Assert.Equal(Catalog.RiceId, g1); Near(1.0, per1, 1e-12, "候補 1 の最安"); Near(1.2, r1, 1e-12, "R");
        Near(0.3 / 0.08, 0.3 / Instruments.PcNut(1, Catalog.VegetableId), 1e-12, "野菜の腹あたり 3.75");
        double per0 = Instruments.PcBelly(r, 0, out int g0, out _, out double need0, out _);
        Assert.Equal(Catalog.VegetableId, g0); Near(0.3, per0, 1e-12, "候補 0 の最安");
        Instruments.PcBelly(r, 3, out int g3, out _, out double need3, out _);
        Assert.Equal(Catalog.RiceId, g3);
        // 腹の必要の和：候補 0＝1.10・候補 1＝0.55＋0.20＋0.04＋0.06×0.21＋0.25×0.08・候補 3＝野菜を外す
        Near(1.10, need0, 1e-12, "腹の必要の和（候補 0）"); Near(0.79 + 0.06 * 0.21 + 0.25 * 0.08, need1, 1e-12, "候補 1"); Near(0.79 + 0.06 * 0.21, need3, 1e-12, "候補 3");
    }

    [Fact]
    public void T08_月の積みは値の変化の反転と品切れの和を数える()
    {
        var c = new Coefficients(); var r = Reg("a"); var w = Wd(c, r);
        int g = Catalog.FlourId, gHit = Catalog.WheatId, gMid = Catalog.CoalId;
        r.Markets[gHit].Price = Catalog.RefPrices[gHit] * Math.Pow(c.PriceCeilFactor, 0.75);
        r.Markets[gMid].Price = Catalog.RefPrices[gMid];
        double[] price = [1.0, 1.2, 1.1, 1.3], shortage = [0, 1, 2, 3];
        for (int k = 0; k < 4; k++) { r.Markets[g].Price = price[k]; r.Markets[g].LastShortage = shortage[k]; r.Markets[g].LastDemand = 10; Instruments.PcMonth(w); }
        var a = Instruments.PcMonthPeek(r, g); Assert.NotNull(a);
        Assert.Equal(4, a.Value.Months); Assert.Equal(2, a.Value.Flip); Assert.Equal(6.0, a.Value.Short); Assert.Equal(40.0, a.Value.Dem);
        Assert.Equal(4, Instruments.PcMonthPeek(r, gHit)!.Value.Hit); Assert.Equal(0, Instruments.PcMonthPeek(r, gMid)!.Value.Hit);
        var row = Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(g));
        Assert.Equal("4", row["regionMonths"]); Assert.Equal("2", row["signFlipMonths"]); Near(6.0, Num(row["shortageQtyYear"]), 1e-9, "shortageQtyYear");
    }

    private static Producer Lab(string recipe, double heads, double cap, double output, params Input[] inputs)
        => new Producer { GoodId = Catalog.LaborId, RecipeName = recipe, LaborPopIndex = 0, HeadsLastMonth = heads, Capacity = cap, Output = output, Productivity = 1.0, MarginalCost = 0.35, Inputs = [.. inputs] };

    [Fact]
    public void T09_頭は能力の側と産出の側で数え能力0の行は0()
    {
        var r = Reg("a", Lab("", 100, 50, 40), Lab("蒸気機関", 100, 80, 20, new Input(Catalog.CoalId, 0.3)), Lab("電動", 100, 0, 0, new Input(Catalog.ElectricityId, 0.25)));
        var w = Wd(new Coefficients(), r);
        // 頭数 100・人力と蒸気が 100 ずつ・発見前の電動も控えは 100（能力 0）→ capHeads の和 300÷100＝3・蒸気までなら 2
        Near(100, PowerCol(w, "headsSum"), 1e-12, "headsSum");
        Near(100, PowerCol(w, "humanCapHeads"), 1e-12, "humanCapHeads"); Near(100, PowerCol(w, "steamCapHeads"), 1e-12, "steamCapHeads");
        Near(2.0, (PowerCol(w, "humanCapHeads") + PowerCol(w, "steamCapHeads")) / PowerCol(w, "headsSum"), 1e-12, "人力と蒸気の重なり＝2");
        Near(3.0, PowerCol(w, "capHeadsOverHeads"), 1e-12, "capHeadsOverHeads");
        // 使われた頭＝100×40÷50＋100×20÷80＋0（能力 0 の行）＝105
        Assert.Equal(0.0, PowerCol(w, "elecUsedHeads"));
        Near(1.05, PowerCol(w, "usedHeadsOverHeads"), 1e-12, "usedHeadsOverHeads");
    }

    [Fact]
    public void T10_需要の内訳は工場のレシピと労働の財のレシピと動力の買いに分かれる()
    {
        var c = new Coefficients();
        var factory = new Producer { GoodId = Catalog.FlourId, Output = 10, BuysLabor = true, Inputs = [new Input(Catalog.CoalId, 0.3)] };
        var steam = Lab("蒸気機関", 100, 80, 4, new Input(Catalog.SteamEngineId, 0.02), new Input(Catalog.CoalId, 0.3));
        var r = Reg("a", factory, steam);
        r.Markets[Catalog.CoalId].LastDemand = 20; r.Markets[Catalog.ElectricityId].LastDemand = 7;
        r.Discovered = Enumerable.Repeat(true, Catalog.Discoveries.Length).ToArray();   // (1578) 電化の買いの見込みは本体と同じ条件（電力が解禁・採算の内）で数える＝その盤面を置く
        r.Markets[Catalog.FlourId].Price = 1.0; r.Markets[Catalog.ElectricityId].Price = 0.001;
        var w = Wd(c, r);
        Near(20, PowerCol(w, "coalDemandQty"), 1e-12, "coalDemandQty");
        Near(3.0, PowerCol(w, "coalRecipeInputQty"), 1e-12, "工場のレシピの石炭＝10×0.3");
        Near(1.2, PowerCol(w, "coalLaborRecipeInputQty"), 1e-12, "労働の財のレシピの石炭＝4×0.3");
        // (1750) c223se 工場の蒸気と電化の買い（倍が払う動力）は消した＝電力が解禁で採算の良い値段の盤面でも見込みは 0
        Assert.Equal(0.0, PowerCol(w, "coalBoostEstQty"));
        Assert.Equal(0.0, PowerCol(w, "electricityBoostEstQty"));
    }

    [Fact]
    public void T22_工場の電化と蒸気の買いの見込みは採算の良い盤面でも0()
    {
        // (1750) c223se 旧 T22（(1578) 電化の買いの見込み）・T23（(1583) 蒸気の買いの見込み）は、本体の工場の電化と蒸気の判断を消したので新しい規則へ書き換えた：
        // 電力と蒸気機関が解禁・財が高く電力と石炭が安い（旧の規則なら数える盤面）でも、労働を買う工場の電力と石炭の買いの見込みは 0。
        var c = new Coefficients();
        var f = new Producer { GoodId = Catalog.FlourId, Output = 10, BuysLabor = true };
        var r = Reg("a", f);
        r.Discovered = Enumerable.Repeat(true, Catalog.Discoveries.Length).ToArray();
        r.Markets[Catalog.FlourId].Price = 100.0; r.Markets[Catalog.ElectricityId].Price = 0.001; r.Markets[Catalog.CoalId].Price = 0.001;
        Assert.True(Discovery.GoodGate(r, Catalog.ElectricityId) > 0 && Discovery.SteamPower(r.Discovered), "盤面の前提：電力と蒸気機関が解禁");
        var w = Wd(c, r);
        Assert.Equal(0.0, PowerCol(w, "electricityBoostEstQty"));
        Assert.Equal(0.0, PowerCol(w, "coalBoostEstQty"));
    }

    private static List<long> NamedBits(MultiNationSim sim)
    {
        var bits = new List<long>();
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
        {
            foreach (var m in r.Markets) { bits.Add(BitConverter.DoubleToInt64Bits(m.Price)); bits.Add(BitConverter.DoubleToInt64Bits(m.Stock)); bits.Add(BitConverter.DoubleToInt64Bits(m.LastProduced)); }
            foreach (var p in r.Producers) { bits.Add(BitConverter.DoubleToInt64Bits(p.Capacity)); bits.Add(BitConverter.DoubleToInt64Bits(p.LastInputFill)); }
        }
        return bits;
    }
    private static (List<long> Bits, int Entries) RunOnce(bool on)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pc0_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(on ? dir : null, on ? "*" : null); Instruments.PcReset();
        try
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1791UL) { DiplomacyFrozen = true };
            try { for (int q = 0; q < 2; q++) { sim.StepQuarter(); if (on) Instruments.Quarter(sim, 1791UL, q); } }
            finally { if (on) Instruments.Close(sim); }
            return (NamedBits(sim), Instruments.PcEntries);
        }
        finally { Instruments.PcReset(); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void T11_切れている時は受け口に入らず名指した欄のビットはOnの時と同じ()
    {
        var (bitsOn, entriesOn) = RunOnce(true);
        var (bitsOff, entriesOff) = RunOnce(false);
        Assert.True(entriesOn > 0, "対照：On の時は受け口に入る");
        Assert.Equal(0, entriesOff);
        Assert.True(bitsOn.Count > 1000, "対照：比べた欄の数");
        Assert.Equal(bitsOn, bitsOff);
    }

    [Fact]
    public void T12_清算の呼びは全てinsOnCのifの中で計器は値の表を進める関数を呼ばない()
    {
        string dir = System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore");
        int calls = 0;
        foreach (var line in System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "BilateralMarket.cs")))
        {
            int at = line.IndexOf("Instruments.Pc", StringComparison.Ordinal);
            if (at < 0) continue;
            calls++;
            int guard = line.IndexOf("if (insOnC)", StringComparison.Ordinal);
            if (guard < 0) guard = line.IndexOf("if (Instruments.On", StringComparison.Ordinal);
            Assert.True(guard >= 0 && guard < at, $"insOnC の if の外の呼び：{line.Trim()}");
        }
        Assert.Equal(2, calls);   // 対照：最良の着値の受け口と行の出口
        string src = System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "Instruments", "InstrumentsPricecost.cs"));
        Assert.DoesNotContain("AdvancePrice", src); Assert.DoesNotContain("AdvanceDiscoveryPrices", src);
        Assert.Contains("PcLandedNationReal", src);   // 対照：読んだのは計器の本体
    }

    [Fact]
    public void T13_州の着値は売り手が1国も居ない財だけ無くセーブの往復と値の表の有無で変わらない()
    {
        // 手組み：財 X（小麦粉）はどの国にも産出が無い・財 Y（麦）は国 2 だけが産む
        var c = new Coefficients();
        var a1 = Reg("a1"); var b1 = Reg("b1");
        a1.Markets[Catalog.FlourId].LastDemand = 3; a1.Markets[Catalog.WheatId].LastDemand = 3;
        b1.Markets[Catalog.WheatId].LastProduced = 5;
        var rows = Instruments.PcostRows([Wd(c, a1), Wd(c, b1)], 1790);
        Assert.Equal("1", Row(rows, Instruments.PcostHeaderText, 0, Name(Catalog.FlourId))["regionsNoLanded"]);
        Assert.Equal("0", Row(rows, Instruments.PcostHeaderText, 0, Name(Catalog.WheatId))["regionsNoLanded"]);
        Assert.False(double.IsNaN(Num(Row(rows, Instruments.PcostHeaderText, 0, Name(Catalog.WheatId))["landedRegionP50"])), "売り手が居る財は州の着値がある");

        // 往復：走らせた世界をセーブして戻し、全ての国の全ての州×財の州の着値がビットで同じ。値の表（DiscoveryPrice）を消しても同じ
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1791UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var before = LandedBits(sim);
        Assert.True(before.Count(b => b != BitConverter.DoubleToInt64Bits(double.NaN)) > 100, "対照：値のある州の着値の数");
        using var ms = new System.IO.MemoryStream();
        SaveGame.Save(sim, ms); ms.Position = 0;
        var sim2 = SaveGame.Load(ms);
        Assert.Equal(before, LandedBits(sim2));
        foreach (var n in sim2.Nations) n.World.DiscoveryPrice = null;
        Assert.Equal(before, LandedBits(sim2));
    }
    private static List<long> LandedBits(MultiNationSim sim)
    {
        var worlds = sim.Nations.Select(n => n.World).ToList();
        Instruments.PcSrc(worlds, out var sw, out var sg);
        var bits = new List<long>();
        for (int bi = 0; bi < worlds.Count; bi++)
            foreach (var r in worlds[bi].Regions)
            {
                var km = new double[worlds.Count]; Array.Fill(km, double.NaN);
                for (int g = 0; g < Catalog.Goods.Length; g++) bits.Add(BitConverter.DoubleToInt64Bits(Instruments.PcLandedRegion(r, bi, worlds, sw[g], sg[g], km)));
            }
        return bits;
    }

    [Fact]
    public void T14_最良の着値は行ごとに入り直しでない最初の1回だけ数える()
    {
        var r = Reg("a"); var w = Wd(new Coefficients(), r);
        int g1 = Catalog.FlourId, g2 = Catalog.WheatId, g3 = Catalog.CoalId;
        // ① 狭い走査から外れて入り直した行：1 回目（入り直し）は数えず、入り直した後の最初の 1 回の値を取り、その後の回は数えない
        Instruments.PcLanded(w, g1, 1, false, -1, double.MaxValue, 1.0, true, true);
        Instruments.PcLanded(w, g1, 2, true, 3, 0.8, 1.0, false, false);
        Instruments.PcLanded(w, g1, 3, true, 4, 0.9, 1.0, false, false);
        // ② 地元より安い売り手の居ない行：値は取らない
        Instruments.PcLanded(w, g2, 1, false, -1, double.MaxValue, 1.0, false, false);
        // ③ 狭い走査のまま成約した行（成約の後の回は数えない）
        Instruments.PcLanded(w, g3, 1, false, 2, 0.5, 1.0, true, false);
        Instruments.PcLanded(w, g3, 2, false, 5, 0.7, 1.0, true, false);
        // 行の出口：枠切れは品切れの量も・予算は数えだけ・成約で終わった行は数えない
        Instruments.PcRowExit(w, g1, Instruments.TsExit.CapMid, 2.5);
        Instruments.PcRowExit(w, g2, Instruments.TsExit.Budget, 9.0);
        Instruments.PcRowExit(w, g3, Instruments.TsExit.Dealt, 9.0);
        var rows = Instruments.PcostRows([w], 1790);
        var x1 = Row(rows, Instruments.PcostHeaderText, 0, Name(g1)); var x2 = Row(rows, Instruments.PcostHeaderText, 0, Name(g2)); var x3 = Row(rows, Instruments.PcostHeaderText, 0, Name(g3));
        Assert.Equal(("1", "0", "0"), (x1["bestDelRows"], x1["bestDelNoneRows"], x1["bestDelNarrowRows"]));
        Near(0.8, Num(x1["bestDelP50"]), 1e-6, "入り直した後の値");
        Near(Math.Log(1.0 / 0.8), Num(x1["lnPriceOverBestDelP10"]), 1e-6, "ln(買い手の値÷最良の着値)");
        Assert.Equal(("0", "1", "0"), (x2["bestDelRows"], x2["bestDelNoneRows"], x2["bestDelNarrowRows"]));
        Assert.True(double.IsNaN(Num(x2["bestDelP50"])), "値の無い行は分位に入らない");
        Assert.Equal(("0", "0", "1"), (x3["bestDelRows"], x3["bestDelNoneRows"], x3["bestDelNarrowRows"]));
        Near(0.5, Num(x3["bestDelP50"]), 1e-6, "狭い走査の中の最良");
        var cl = Instruments.PclearRows([w], 1790);
        var c1 = Row(cl, Instruments.PclearHeaderText, 0, Name(g1)); var c2 = Row(cl, Instruments.PclearHeaderText, 0, Name(g2)); var c3 = Row(cl, Instruments.PclearHeaderText, 0, Name(g3));
        Assert.Equal(("1", "1", "0"), (c1["rows"], c1["capOutRows"], c1["budgetBoundRows"])); Near(2.5, Num(c1["shortageQtyInCapOutRows"]), 1e-9, "枠切れの行の品切れ");
        Assert.Equal(("1", "0", "1"), (c2["rows"], c2["capOutRows"], c2["budgetBoundRows"]));
        Assert.Equal(("1", "0", "0"), (c3["rows"], c3["capOutRows"], c3["budgetBoundRows"]));
    }

    [Fact]
    public void T15_倒産の生産者は能力も費用も読まない()
    {
        var dead = Flour(100, 1.0, 0, 9.0); dead.Bankrupt = true;
        var r = Reg("a", Flour(10, 1.0, 5, 0.2), dead);
        r.Markets[Catalog.WheatId].Price = 2.0; r.Markets[Catalog.CoalId].Price = 3.0;
        var row = Row(Instruments.PcostRows([Wd(new Coefficients(), r)], 1790), Instruments.PcostHeaderText, 0, Name(Catalog.FlourId));
        Near(10.0, Num(row["capFillSum"]), 1e-9, "capFillSum"); Near(2.5, Num(row["unitCostCapW"]), 1e-9, "unitCostCapW");
    }

    private static (string[] Header, List<string[]> Rows) Table(string path)
    {
        var lines = System.IO.File.ReadAllLines(path);
        return (lines[0].Split('\t'), lines.Skip(1).Select(l => l.Split('\t')).ToList());
    }

    [Fact]
    public void T16_通しで5表が出て月の数えは動く州と助走でない月の実数()
    {
        const ulong Seed = 1789UL; const int Quarters = 6;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pc0_" + Guid.NewGuid().ToString("N"));
        int every0 = Instruments.PcEveryYears;
        Instruments.Configure(dir, "*"); Instruments.PcReset(); Instruments.PcEveryYears = 1;
        try
        {
            // 助走の月は数えない（手組みの世界で月の受け口を直に：助走の印が立つ月は溜めが出来ず、印を外した月だけ 1 と数える）
            var hr = Reg("pc0-warm"); var hw = Wd(new Coefficients(), hr);
            hw.WarmupFrozen = true; Instruments.PcMonth(hw); Instruments.PcMonth(hw);
            Assert.Equal(0, Instruments.PcMonthPeek(hr, Catalog.BreadId)?.Months ?? 0);
            hw.WarmupFrozen = false; Instruments.PcMonth(hw);
            Assert.Equal(1, Instruments.PcMonthPeek(hr, Catalog.BreadId)!.Value.Months);
            // 通しの走り（計器を入れてから世界を作る）
            var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia(), NationConfig.Russia()], 1789, _ => new NullAgent()) { DiplomacyFrozen = true };
            var active = new Dictionary<string, int>();
            try
            {
                for (int q = 0; q < Quarters; q++)
                {
                    sim.StepQuarter();
                    if (q == 3) foreach (var n in sim.Nations) active[Instruments.NameOf(n.World)] = n.World.Regions.Count;
                    Instruments.Quarter(sim, Seed, q);
                }
            }
            finally { Instruments.Close(sim); }
            (string Kind, string Header)[] tables = [("pcost", Instruments.PcostHeaderText), ("pstaple", Instruments.PstapleHeaderText), ("ppower", Instruments.PpowerHeaderText), ("pband", Instruments.PbandHeaderText), ("pclear", Instruments.PclearHeaderText)];
            foreach (var (kind, header) in tables)
            {
                string path = System.IO.Path.Combine(dir, $"{kind}_s{Seed}.tsv");
                Assert.True(System.IO.File.Exists(path), $"{kind}_s が出ていない");
                var (h, rows) = Table(path);
                Assert.Equal(header, string.Join('\t', h));
                Assert.True(rows.Count > 0, $"{kind}_s の行が 0");
                Assert.All(rows, r => Assert.Equal(h.Length, r.Length));
            }
            var (bh, brows) = Table(System.IO.Path.Combine(dir, $"pband_s{Seed}.tsv"));
            int cM = Array.IndexOf(bh, "regionMonths"); string year = brows[0][0];
            int checkedRows = 0;
            foreach (var r in brows.Where(r => r[0] == year && r[2] == Name(Catalog.BreadId)))
            {
                Assert.Equal(active[r[1]] * 12, int.Parse(r[cM], Inv));   // 最初の年の 12 か月×動く州（助走の月は入らない）
                checkedRows++;
            }
            Assert.Equal(4, checkedRows);
            var (ph, prows) = Table(System.IO.Path.Combine(dir, $"ppower_s{Seed}.tsv"));
            Assert.Equal(4, prows.Count);   // 6 四半期＝年末は 1 回・4 国
        }
        finally { Instruments.PcEveryYears = every0; Instruments.PcReset(); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void T17_5表のどれを選んでも束の真偽は真でどれも選ばなければ偽()
    {
        try
        {
            foreach (var t in new[] { "pband_s", "pclear_s", "pcost_s", "ppower_s", "pstaple_s" })
            {
                Instruments.SelectTables(t);
                Assert.True(Tg.Pc, $"{t} だけを選んだ時に Tg.Pc が偽");
            }
            Instruments.SelectTables("nation_s");
            Assert.False(Tg.Pc);
        }
        finally { Instruments.SelectTables(null); }
        Assert.True(Tg.Pc);
    }

    [Fact]
    public void T18_働きの重みの写しはエンジンと一致し役の印の立つPOPにだけ機械化の割合を渡す()
    {
        var c = new Coefficients();
        var worker = new Pop { Size = 100, ChildLaborRate = new Share(0.5) }; var peasant = new Pop { Size = 200, ChildLaborRate = new Share(0.4) };
        var human = new Producer { GoodId = Catalog.LaborId, LaborPopIndex = 0, Productivity = 1.0 };
        var farm = new Producer { GoodId = Catalog.FarmLaborId, LaborPopIndex = 1, Productivity = 1.0 };
        // (1750) c223se 今の m＝労働力の産出のうち蒸気機関のレシピの産出 3÷(人力 7＋蒸気機関 3)＝0.3
        human.Output = 7;
        var steamLab = new Producer { GoodId = Catalog.LaborId, RecipeName = "蒸気機関", LaborPopIndex = 0, Productivity = 2.0, Output = 3 };
        var r = new Region { Name = "a", Markets = Markets(), Pops = [worker, peasant], Producers = [human, farm, steamLab] };
        var w = Wd(c, r);
        Near(0.3, EconomyStep.PowerShare(r), 1e-12, "盤面の前提：m＝0.3");
        double part0 = LaborSupply.FemaleParticipation(r, c, worker.SupplyFill), part1 = LaborSupply.FemaleParticipation(r, c, peasant.SupplyFill);
        Near(EconomyStep.WeightedWork(worker, r, c, part0, 0.3), Instruments.PcWork(worker, r, c, part0, 0.3), 1e-12, "写し（m＝0.3）");
        Near(EconomyStep.WeightedWork(worker, r, c, 0.6, 0.0), Instruments.PcWork(worker, r, c, 0.6, 0.0), 1e-12, "写し（m＝0）");
        Assert.True(EconomyStep.WeightedWork(worker, r, c, part0, 0.3) > EconomyStep.WeightedWork(worker, r, c, part0, 0.0), "盤面の前提：m が働きの重みを動かす");
        double now = 100 * EconomyStep.WeightedWork(worker, r, c, part0, 0.3) + 200 * EconomyStep.WeightedWork(peasant, r, c, part1, 0.0);
        double zero = 100 * EconomyStep.WeightedWork(worker, r, c, part0, 0.0) + 200 * EconomyStep.WeightedWork(peasant, r, c, part1, 0.0);
        Near(now, PowerCol(w, "workNowSum"), 1e-12, "workNowSum"); Near(zero, PowerCol(w, "workCase2Sum"), 1e-12, "workCase2Sum");
        Near(0.3, PowerCol(w, "powerShareHeadsW"), 1e-12, "powerShareHeadsW");
    }

    [Fact]
    public void T19_今の国と財の着値は値の表と計算量の台帳を書かずDiscoveryの直の呼びと一致()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1791UL) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var worlds = sim.Nations.Select(n => n.World).ToList();
        List<long> Snap() => worlds.SelectMany(w => (w.DiscoveryPrice ?? []).Select(BitConverter.DoubleToInt64Bits).Append((long)w.Cost[CostLedger.DiscoveryPriceNations])).ToList();
        var before = Snap();
        Assert.True(before.Count > worlds.Count, "対照：値の表がある");
        var got = Instruments.PcLandedNationReal(worlds);
        Assert.Equal(before, Snap());
        // 直の呼び（試験の側）：瞬時の値と LastProduced の和を束ねて Landed
        int gc = Catalog.Goods.Length;
        var obs = worlds.Select(w => { var sold = new double[gc]; foreach (var r in w.Regions) for (int g = 0; g < gc && g < r.Markets.Length; g++) sold[g] += r.Markets[g].LastProduced; return (Discovery.InstantRealPrices(w), sold); }).ToList();
        var wm = Discovery.WorldPrices(worlds, obs);
        int valued = 0;
        for (int i = 0; i < worlds.Count; i++)
        {
            var km = new double[worlds.Count]; Array.Fill(km, double.NaN);
            double duty = Math.Max(0, InternationalMarket.TariffRate(worlds[i], worlds[i].Coef));
            for (int g = 0; g < gc; g++) { double e = wm.Landed(g, worlds[i], duty, km); Assert.Equal(BitConverter.DoubleToInt64Bits(e), BitConverter.DoubleToInt64Bits(got[i][g])); if (e > 0) valued++; }
        }
        Assert.True(valued > 20, $"対照：値のある着値の数 {valued}");
    }

    [Fact]
    public void T20_州の着値は産出の重みの平均と為替と運びと関税で自国の売り手に関税を掛けない()
    {
        var c = new Coefficients(); int g = Catalog.FlourId;
        var a1 = Reg("pc0-a1"); var a2 = Reg("pc0-a2"); var a3 = Reg("pc0-a3"); var b1 = Reg("pc0-b1");
        a1.Markets[g].LastProduced = 10; a1.Markets[g].Price = 2.0; a2.Markets[g].LastProduced = 30; a2.Markets[g].Price = 4.0;
        a3.Markets[g].Price = 9.0; a3.Markets[g].LastDemand = 1.0;
        b1.Markets[g].LastProduced = 20; b1.Markets[g].Price = 3.0;
        var wa = Wd(c, a1, a2, a3); var wb = Wd(c, b1);
        wa.Latitude = 10; wa.Longitude = 20; wb.Latitude = 30; wb.Longitude = 50; wa.ExchangeRate = 1.0; wb.ExchangeRate = 0.5; wa.Tariff = 0.2;
        double duty = Math.Max(0, InternationalMarket.TariffRate(wa, c));
        Near(0.2, duty, 1e-12, "盤面の前提：関税 0.2");
        List<World> worlds = [wa, wb];
        Instruments.PcSrc(worlds, out var sw, out var sg);
        Near(40, sw[g][0], 1e-12, "W（自国）"); Near(3.5, sg[g][0], 1e-12, "G（自国）＝(10×2＋30×4)÷40×為替 1.0");
        Near(20, sw[g][1], 1e-12, "W（他国）"); Near(1.5, sg[g][1], 1e-12, "G（他国）＝3×為替 0.5");
        double Landed() { var km = new double[2]; Array.Fill(km, double.NaN); return Instruments.PcLandedRegion(a3, 0, worlds, sw[g], sg[g], km); }
        // 州の座標は Places に無い名＝国の座標（自国の売り手までの距離 0）
        double kmB = Geo.DistanceKm(10, 20, 30, 50);
        double kA = 1 + c.TransportMargin, kB = 1 + c.TransportMargin * (1 + kmB / Diplomacy.DistanceNormKm) + 0.2;
        double expect = (40 * 3.5 * kA + 20 * 1.5 * kB) / 60;
        Assert.True(c.TransportMargin > 0 && kmB > 100, "盤面の前提：運びの率と距離が正");
        Near(expect, Landed(), 1e-12, "州の着値");
        a3.Markets[g].Price = 90.0; a3.Markets[g].LastDemand = 100;
        Instruments.PcSrc(worlds, out sw, out sg);
        Near(expect, Landed(), 1e-12, "居ない州の値と需要では動かない");
    }

    [Fact]
    public void T21_書く年は10で割り切れる年と1913年で書かない年の後も月の溜めは0に戻る()
    {
        foreach (int y in PcYearsOn) Assert.True(Instruments.PcYear(y), $"{y}");
        foreach (int y in PcYearsOff) Assert.False(Instruments.PcYear(y), $"{y}");
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pc0_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.PcReset();
        try
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1791UL) { DiplomacyFrozen = true };
            var w = sim.Nations[0].World; var r = w.Regions.First();
            Assert.False(Instruments.PcYear(w.Year), "盤面の前提：書かない年");
            try
            {
                for (int year = 0; year < 2; year++)
                {
                    int m0 = Instruments.PcMonthPeek(r, Catalog.BreadId)?.Months ?? 0;
                    Assert.Equal(0, m0);
                    for (int k = 0; k < 12; k++) Instruments.PcMonth(w);
                    Assert.Equal(12, Instruments.PcMonthPeek(r, Catalog.BreadId)!.Value.Months);
                    Instruments.PcLanded(w, Catalog.BreadId, 1, false, 1, 0.5, 1.0, false, false);
                    Instruments.PricecostTable(sim, 1791UL, 3);
                    Assert.Equal(0, Instruments.PcMonthPeek(r, Catalog.BreadId)!.Value.Months);
                    Assert.Equal(0.0, Instruments.PcClearPeek(w, Catalog.BreadId)!.Value.Q[0]);
                    Assert.Empty(Instruments.PcClearPeek(w, Catalog.BreadId)!.Value.Vals);
                }
            }
            finally { Instruments.PricecostClose(sim); }   // 四半期の口を通していない走り＝この表の閉じだけを直に呼ぶ
            Assert.False(System.IO.File.Exists(System.IO.Path.Combine(dir, "pcost_s1791.tsv")), "書かない年に pcost_s が出た");
            Assert.Equal(5, System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "ppower_s1791.tsv")).Length);   // ppower_s は毎年＝見出し＋2 国×2 年
        }
        finally { Instruments.PcReset(); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
    // ───────── (1786) c234pc pcost_s の右端 9 列（事前登録 measurements/m1786_20261211_prereg_pc.txt の T23〜T27） ─────────

    private static Dictionary<string, string> FlourRow(Region r, World? w = null)
        => Row(Instruments.PcostRows([w ?? Wd(new Coefficients(), r)], 1790), Instruments.PcostHeaderText, 0, Name(Catalog.FlourId));

    [Fact]
    public void T23_席の側を充足の側で割ると既存のuP50に戻る()
    {
        var r = Reg("a", Flour(10, 0.5, 1, 0.2));
        r.Markets[Catalog.FlourId].LastDemand = 3.0; r.Markets[Catalog.FlourId].LastExport = 1.0;
        var row = FlourRow(r);
        Near(10.0, Num(row["capSeatSum"]), 1e-12, "capSeatSum");
        Near(4.0 / 10.0, Num(row["uSeatP50"]), 1e-12, "uSeatP50");      // (3＋1)÷Σ能力 10
        Near(4.0 / 10.0, Num(row["uSeatP90"]), 1e-12, "uSeatP90");
        Near(0.5, Num(row["fillSideP50"]), 1e-12, "fillSideP50");       // 能力×充足 5÷能力 10
        Near(0.8, Num(row["uP50"]), 1e-12, "uP50");                     // 4÷5
        Near(Num(row["uP50"]), Num(row["uSeatP50"]) / Num(row["fillSideP50"]), 1e-12, "席の側÷充足の側＝uP50");
    }

    [Fact]
    public void T24_付加価値の費用は自己と労働の財で原料は入らず高度労働は入る()
    {
        var p = Flour(10, 1.0, 5, 0.2);
        p.Inputs = [new Input(Catalog.WheatId, 1.0), new Input(Catalog.CoalId, 0.1), new Input(Catalog.AdvLaborId, 0.3)];
        var r = Reg("a", p);
        r.Markets[Catalog.WheatId].Price = 2.0; r.Markets[Catalog.CoalId].Price = 3.0; r.Markets[Catalog.AdvLaborId].Price = 2.0;
        r.Markets[Catalog.FlourId].LastDemand = 1.0;
        var row = FlourRow(r);
        Near(0.2 + 0.3 * 2.0, Num(row["valueAddedCostCapW"]), 1e-12, "付加価値の費用＝自己 0.2＋高度労働 0.6（原料 2.3 は入らない）");
        Near(Num(row["selfPartCapW"]) + Num(row["laborPartCapW"]), Num(row["valueAddedCostCapW"]), 1e-12, "自己の分＋労働の分");
    }

    [Theory]
    [InlineData(2.0, 1)]    // 値＝費用 2.5×2 は 費用×(1＋0.5×0.5)＝3.125 より上
    [InlineData(1.0, -1)]   // 値＝費用 2.5 は下
    [InlineData(1.25, 0)]   // 値＝費用×1.25 で差は 0
    public void T25_値と費用の比と1プラス0点5uの差の符号(double mult, int sign)
    {
        var r = Reg("a", Flour(10, 1.0, 5, 0.2));
        r.Markets[Catalog.WheatId].Price = 2.0; r.Markets[Catalog.CoalId].Price = 3.0;   // 費用＝0.2＋2.0＋0.3＝2.5
        r.Markets[Catalog.FlourId].LastDemand = 5.0; r.Markets[Catalog.FlourId].Price = 2.5 * mult;   // u＝5÷10＝0.5
        var row = FlourRow(r);
        double gap = Num(row["lnPriceCostGapP50"]);
        Near(Math.Log(mult) - Math.Log(1.0 + 0.5 * 0.5), gap, 1e-9, "差の中央（手で作った ln）");
        if (sign == 0) Assert.True(Math.Abs(gap) < 1e-9); else Assert.Equal(sign, Math.Sign(gap));
    }

    [Fact]
    public void T26_席の差は前の年末との差で初年は非数で平滑の利幅は能力の重みの中央()
    {
        var a = Flour(10, 1.0, 5, 0.2); a.Scale = 3.0; a.SmoothedMargin = 0.1;
        var b = Flour(30, 1.0, 5, 0.2); b.Scale = 4.0; b.SmoothedMargin = 0.4;
        var r = Reg("a", a, b); var w = Wd(new Coefficients(), r);
        r.Markets[Catalog.FlourId].LastDemand = 1.0;
        Instruments.PcSeatStep([w]);
        var row0 = FlourRow(r, w);
        Near(7.0, Num(row0["seatSum"]), 1e-12, "seatSum（初年）");
        Assert.True(double.IsNaN(Num(row0["seatNetYear"])), "初年は前の年が無い");
        Near(0.4, Num(row0["smoothedMarginP50"]), 1e-12, "能力 10 と 30 の重みの中央＝0.4");
        a.Scale = 5.0; b.Scale = 3.5;
        Instruments.PcSeatStep([w]);
        var row1 = FlourRow(r, w);
        Near(8.5, Num(row1["seatSum"]), 1e-12, "seatSum");
        Near(1.5, Num(row1["seatNetYear"]), 1e-12, "前の年末 7 からの差 1.5");
    }

    [Fact]
    public void T27_見出しの右端の9列は既存の列の後ろに並ぶ()
    {
        var h = Instruments.PcostHeaderText.Split('	');
        string[] tail = ["capSeatSum", "uSeatP50", "uSeatP90", "fillSideP50", "valueAddedCostCapW", "lnPriceCostGapP50", "seatSum", "seatNetYear", "smoothedMarginP50"];
        Assert.Equal(tail, h[^11..^2]);   // (1794) 右端に 2 列が増えたので末尾の 2 列を除いて追従
        Assert.Equal("uP90Head", h[^12]);
        Assert.Equal(h.Length, h.Distinct().Count());
        Assert.Equal("year", h[0]); Assert.Equal("uP50", h[19]);
    }

    // (1807) c240pf：値の作られた州×月だけの 7 列（pricedMonths・Priced の分位・DemW・倒産の凍る月と動く月）。盤面は試験の中で置き、期待値は置いた数から手で作る。
    private static double LnOf(Region r, int g, double price) => Math.Log(price / (Catalog.RefPrices[g] * r.PriceLevel));

    [Fact]
    public void T28_需要も産出も0の州の月は値の作られた月に数えず分位と重みの平均から外れる()
    {
        var r = Reg("a", Flour(10, 1.0, 5, 0.2)); var w = Wd(new Coefficients(), r); int g = Catalog.FlourId;
        for (int k = 0; k < 3; k++) { r.Markets[g].Price = 1.0 + k; r.Markets[g].LastDemand = 0; r.Markets[g].LastProduced = 0; Instruments.PcMonth(w); }
        var row = Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(g));
        Assert.Equal("3", row["regionMonths"]);   // 旧の月の数えには入る
        Assert.Equal("0", row["pricedMonths"]);
        foreach (var c in new[] { "lnPriceOverRefPlP10Priced", "lnPriceOverRefPlP50Priced", "lnPriceOverRefPlP90Priced", "lnPriceOverRefPlDemW" }) Assert.True(double.IsNaN(Num(row[c])), c + " は値の作られた月が 0 なら nan");
        Assert.False(double.IsNaN(Num(row["lnPriceOverRefPlP50"])), "旧の列は凍った月の値も数える");
    }

    [Fact]
    public void T29_需要か産出が1e9以上の月は数え判定は前の呼びの値で1e9未満は数えない()
    {
        var r = Reg("a", Flour(10, 1.0, 5, 0.2)); var w = Wd(new Coefficients(), r); int g = Catalog.WheatId; var m = r.Markets[g];
        // 呼びごとに置く（価格・需要・産出）。判定は前の呼びの置いた値（最初の呼びだけ今の値）。
        double[] pr = [1.0, 1.5, 2.0, 3.0, 4.0], d = [0, 5, 0, 1e-10, 0], q = [0, 0, 2e-9, 1e-10, 0];
        for (int k = 0; k < 5; k++) { m.Price = pr[k]; m.LastDemand = d[k]; m.LastProduced = q[k]; Instruments.PcMonth(w); }
        // 数える月＝k2（前の呼びの需要 5）と k3（前の呼びの産出 2e-9）。k0・k1・k4 は前の値が 0・0・(1e-10,1e-10)。
        var row = Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(g));
        Assert.Equal("5", row["regionMonths"]); Assert.Equal("2", row["pricedMonths"]);
        double l2 = LnOf(r, g, 2.0), l3 = LnOf(r, g, 3.0);
        Near(l2, Num(row["lnPriceOverRefPlP10Priced"]), 1e-6, "P10"); Near(l3, Num(row["lnPriceOverRefPlP50Priced"]), 1e-6, "P50"); Near(l3, Num(row["lnPriceOverRefPlP90Priced"]), 1e-6, "P90");
        Near(l2, Num(row["lnPriceOverRefPlDemW"]), 1e-6, "重みは k2 の 5 と k3 の 0＝k2 の ln");
    }

    [Fact]
    public void T30_倒産の作り手は値の凍った州と動く州で2列に分かれる()
    {
        int g = Catalog.FlourId;
        Producer Dead(int good) { var p = Flour(100, 1.0, 0, 9.0); p.GoodId = good; p.Bankrupt = true; return p; }
        var rf = Reg("frozen", Dead(g), Dead(g), Flour(10, 1.0, 5, 0.2), Dead(Catalog.CoalId));
        var rm = Reg("moving", Dead(g));
        rf.Markets[g].LastDemand = 0; rf.Markets[g].LastProduced = 0;
        rm.Markets[g].LastDemand = 3;
        var w = Wd(new Coefficients(), rf, rm);
        Instruments.PcMonth(w); Instruments.PcMonth(w);
        var row = Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(g));
        Assert.Equal("4", row["bankruptFrozenMonths"]);   // 凍った州の 2 つ×2 か月
        Assert.Equal("2", row["bankruptMovingMonths"]);   // 動く州の 1 つ×2 か月
        Assert.Equal("2", row["pricedMonths"]);   // 動く州の 2 か月だけ（凍った州は市場の需要・産出が 0＝作り手の Output は判定に入らない）
    }

    [Fact]
    public void T31_旧の11列は新しい列を足しても盤面から手で作った値と同じ()
    {
        var c = new Coefficients(); var r = Reg("a", Flour(10, 1.0, 5, 0.2)); var w = Wd(c, r); int g = Catalog.FlourId;
        double[] price = [1.0, 1.2, 1.1, 1.3], shortage = [0, 1, 2, 3];
        for (int k = 0; k < 4; k++) { r.Markets[g].Price = price[k]; r.Markets[g].LastShortage = shortage[k]; r.Markets[g].LastDemand = 10; Instruments.PcMonth(w); }
        var rows = Instruments.PbandRows([w], 1790);
        var cols = rows.First(x => x.Split('\t')[2] == Name(g)).Split('\t');
        Assert.Equal(26, cols.Length);   // (1811) 右端に 2 列・(1942) さらに右端に 6 列（件数の番人＝★(743) ②）
        Assert.StartsWith("year\tnation\tgood\tregionMonths\tbandHitMonths\tsignFlipMonths\tlnPriceOverRefPlP10\tlnPriceOverRefPlP50\tlnPriceOverRefPlP90\tshortageQtyYear\tdemandQtyYear\tpricedMonths", Instruments.PbandHeaderText);
        Assert.Equal("4", cols[3]); Assert.Equal("2", cols[5]);
        Near(LnOf(r, g, 1.0), Num(cols[6]), 1e-6, "P10"); Near(LnOf(r, g, 1.2), Num(cols[7]), 1e-6, "P50"); Near(LnOf(r, g, 1.3), Num(cols[8]), 1e-6, "P90");
        Near(6.0, Num(cols[9]), 1e-9, "shortageQtyYear"); Near(40.0, Num(cols[10]), 1e-9, "demandQtyYear");
        Assert.Equal("4", cols[11]);   // 需要 10 の 4 か月はみな値の作られた月
    }

    // (1811) c241pb：.cost の倒産と同じ集団（能力 0・産出 0・建設済み・担い手の人数≠0.0）の作り手×月を値の凍った月と動く月に分けた 2 列。盤面は試験の中で置き、期待値は置いた数から手で作る。
    private static Producer DeadB(int good, double cap = 0.0, double output = 0.0, double left = 0.0, int popIdx = 0)
    { var p = Flour(cap, 1.0, output, 0.2); p.GoodId = good; p.Bankrupt = true; p.ConstructionLeft = left; p.LaborPopIndex = popIdx; return p; }
    private static Dictionary<string, string> DeadRow(World w, int g) => Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(g));

    [Fact]
    public void T32_能力が正の倒産の作り手は新しい列に数えず旧の列には数える()
    {
        int g = Catalog.FlourId;
        var r = Reg("a", DeadB(g), DeadB(g, cap: 5.0));   // 動く州（需要 3）に 2 つ
        r.Markets[g].LastDemand = 3;
        var w = Wd(new Coefficients(), r); Instruments.PcMonth(w);
        var row = DeadRow(w, g);
        Assert.Equal("2", row["bankruptMovingMonths"]); Assert.Equal("1", row["bankruptDeadMovingMonths"]);   // 能力 5 の方は新しい列に入らない
        Assert.Equal("0", row["bankruptDeadFrozenMonths"]);
    }

    [Fact]
    public void T33_担い手の人数0と産出正と建設中の倒産の作り手は新しい列に数えない()
    {
        int g = Catalog.FlourId;
        var r = Reg("a", DeadB(g), DeadB(g, popIdx: 1), DeadB(g, output: 1.0), DeadB(g, left: 3.0), DeadB(g, popIdx: -1), DeadB(g, popIdx: 9));
        r.Pops.Add(new Pop { Size = 0.0 });   // 添字 1 は人数 0.0
        r.Markets[g].LastDemand = 3;
        var w = Wd(new Coefficients(), r); Instruments.PcMonth(w);
        var row = DeadRow(w, g);
        Assert.Equal("6", row["bankruptMovingMonths"]);
        Assert.Equal("3", row["bankruptDeadMovingMonths"]);   // 数えるのは 添字 0（人数 100）・範囲外の -1 と 9（.cost は範囲外なら人数 0 の除外に当たらない）
        r.Pops[1].Size = 7.0; var w2 = Wd(new Coefficients(), r); Instruments.PcMonth(w2);
        Assert.Equal("7", DeadRow(w2, g)["bankruptDeadMovingMonths"]);   // 溜めは州ごと＝前の月の 3 に、人数を 0 でなくした月の 4（添字 1 の作り手も数える）を足す
    }

    [Fact]
    public void T34_凍った州と動く州で新しい2列が分かれる()
    {
        int g = Catalog.FlourId;
        var rf = Reg("frozen", DeadB(g), DeadB(g), DeadB(g, cap: 2.0), DeadB(Catalog.CoalId));
        var rm = Reg("moving", DeadB(g));
        rf.Markets[g].LastDemand = 0; rf.Markets[g].LastProduced = 0; rm.Markets[g].LastDemand = 3;
        var w = Wd(new Coefficients(), rf, rm);
        Instruments.PcMonth(w); Instruments.PcMonth(w);
        var row = DeadRow(w, g);
        Assert.Equal("4", row["bankruptDeadFrozenMonths"]);   // 凍った州の 2 つ×2 か月（能力正と別の財は数えない）
        Assert.Equal("2", row["bankruptDeadMovingMonths"]);   // 動く州の 1 つ×2 か月
        Assert.Equal("6", row["bankruptFrozenMonths"]);       // (1807) の列は能力正も数える
    }

    [Fact]
    public void T35_旧の18列は新しい2列があっても手で作った値と同じで見出しの先頭18列は変わらない()
    {
        int g = Catalog.FlourId;
        var r = Reg("a", DeadB(g), Flour(10, 1.0, 5, 0.2)); var w = Wd(new Coefficients(), r);
        double[] price = [1.0, 1.2, 1.1]; for (int k = 0; k < 3; k++) { r.Markets[g].Price = price[k]; r.Markets[g].LastDemand = 10; r.Markets[g].LastShortage = k; Instruments.PcMonth(w); }
        var h = Instruments.PbandHeaderText.Split('\t');
        Assert.Equal(26, h.Length); Assert.Equal("bankruptMovingMonths", h[17]); Assert.Equal("bankruptDeadFrozenMonths", h[18]); Assert.Equal("bankruptDeadMovingMonths", h[19]);
        var cols = Instruments.PbandRows([w], 1790).First(x => x.Split('\t')[2] == Name(g)).Split('\t');
        Assert.Equal("3", cols[3]); Assert.Equal("1", cols[5]); Assert.Equal("3", cols[11]);
        Near(LnOf(r, g, 1.0), Num(cols[6]), 1e-6, "P10"); Near(LnOf(r, g, 1.2), Num(cols[8]), 1e-6, "P90"); Near(3.0, Num(cols[9]), 1e-9, "shortageQtyYear");
        Assert.Equal("0", cols[16]); Assert.Equal("3", cols[17]); Assert.Equal("0", cols[18]); Assert.Equal("3", cols[19]);
    }

    // (1942) c274bh：役務の財の値段比が 1e3 以上・1e-3 以下の州×月の数（本国と植民地）と、使用人の層の家事奉仕の買い・産出の年の和。盤面は試験の中で置き、期待値は置いた数から手で作る。
    private static readonly int Svc = Catalog.DomesticServiceId;
    private static Region ServReg(string name, RegionTier tier, double price, double[]? popBought = null, double produced = 0)
    {
        var r = Reg(name); r.Tier = tier; r.Markets[Svc].Price = price * Catalog.RefPrices[Svc] * r.PriceLevel; r.Markets[Svc].LastProduced = produced; r.Markets[Svc].LastDemand = 1; r.Markets[Catalog.LaborId].LastDemand = 1;
        if (popBought is not null) { r.Pops = [new Pop { Size = 100, ClassId = 0 }, new Pop { Size = 50, ClassId = 1 }]; r.ServantPopIndex = 1; r.Markets[Svc].PopBought = popBought; }
        return r;
    }

    [Fact]
    public void T36_1e3倍の州の月は数が1で本国と植民地に分かれる()
    {
        var home = ServReg("h", RegionTier.Core, 1000.0); var col = ServReg("c", RegionTier.Colonial, 1000.0);
        var w = Wd(new Coefficients(), home, col); Instruments.PcMonth(w); Instruments.PcMonth(w);
        var row = Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(Svc));
        Assert.Equal("2", row["hi1e3HomeMonths"]); Assert.Equal("2", row["hi1e3ColonyMonths"]);
        Assert.Equal("0", row["lo1e3HomeMonths"]); Assert.Equal("0", row["lo1e3ColonyMonths"]);
        var one = ServReg("h", RegionTier.Core, 1000.0); var w1 = Wd(new Coefficients(), one); Instruments.PcMonth(w1);
        var r1 = Row(Instruments.PbandRows([w1], 1790), Instruments.PbandHeaderText, 0, Name(Svc));
        Assert.Equal("1", r1["hi1e3HomeMonths"]); Assert.Equal("0", r1["hi1e3ColonyMonths"]);
    }

    [Fact]
    public void T37_閾値の境と役務でない財の行は0()
    {
        var lo = ServReg("l", RegionTier.Colonial, 1e-3); var mid = ServReg("m", RegionTier.Core, 999.0);
        var w = Wd(new Coefficients(), lo, mid); Instruments.PcMonth(w);
        var row = Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(Svc));
        Assert.Equal("0", row["hi1e3HomeMonths"]); Assert.Equal("1", row["lo1e3ColonyMonths"]); Assert.Equal("0", row["lo1e3HomeMonths"]);
        var big = ServReg("b", RegionTier.Core, 1.0); big.Markets[Catalog.FlourId].Price = 5000.0 * Catalog.RefPrices[Catalog.FlourId]; big.Markets[Catalog.FlourId].LastDemand = 1;
        var wb = Wd(new Coefficients(), big); Instruments.PcMonth(wb);
        var fr = Row(Instruments.PbandRows([wb], 1790), Instruments.PbandHeaderText, 0, Name(Catalog.FlourId));
        Assert.Equal("0", fr["hi1e3HomeMonths"]);
    }

    [Fact]
    public void T38_使用人の買いと産出の年の和は置いた値の和と一致する()
    {
        var a = ServReg("a", RegionTier.Core, 1.0, [2.5, 9.0, 7.0], 4.0); var b = ServReg("b", RegionTier.Colonial, 1.0, [9.0, 7.0, 1.5], 3.0);
        // 使用人の層の位置と ClassId をずらす（位置で読む実装と ClassId で読む実装が別の値になる盤面）
        a.Pops = [new Pop { Size = 10, ClassId = 1 }, new Pop { Size = 20, ClassId = 2 }, new Pop { Size = 50, ClassId = 0 }]; a.ServantPopIndex = 2;
        b.Pops = [new Pop { Size = 50, ClassId = 2 }, new Pop { Size = 10, ClassId = 1 }, new Pop { Size = 20, ClassId = 0 }]; b.ServantPopIndex = 0;
        var w = Wd(new Coefficients(), a, b); Instruments.PcMonth(w); Instruments.PcMonth(w);
        var row = Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(Svc));
        Near(2 * (2.5 + 1.5), Num(row["servantBoughtDomesticQtyYear"]), 1e-9, "使用人の買い");
        Near(2 * (4.0 + 3.0), Num(row["domesticServiceOutQtyYear"]), 1e-9, "産出");
        var other = Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(Catalog.LaborId));
        Assert.Equal("0", other["servantBoughtDomesticQtyYear"]);
    }

    [Fact]
    public void T39_年の戻しで6列が0に戻る()
    {
        string[] six = ["hi1e3HomeMonths", "hi1e3ColonyMonths", "lo1e3HomeMonths", "lo1e3ColonyMonths", "servantBoughtDomesticQtyYear", "domesticServiceOutQtyYear"];
        var hiH = ServReg("hh", RegionTier.Core, 1000.0, [0.0, 2.0], 4.0); var hiC = ServReg("hc", RegionTier.Colonial, 1000.0, [0.0, 2.0], 4.0);
        var loH = ServReg("lh", RegionTier.Core, 1e-3, [0.0, 2.0], 4.0); var loC = ServReg("lc", RegionTier.Colonial, 1e-3, [0.0, 2.0], 4.0);
        var w = Wd(new Coefficients(), hiH, hiC, loH, loC); Instruments.PcMonth(w);
        // 対照：戻す前は家事奉仕の行があり、6 列が全て置いた値（1 か月×各 1 州・買い 2×4 州・産出 4×4 州）
        var before = Instruments.PbandRows([w], 1790); Assert.Single(before, x => x.Split('\t')[2] == Name(Svc));
        var rb = Row(before, Instruments.PbandHeaderText, 0, Name(Svc));
        for (int k = 0; k < 4; k++) Assert.Equal("1", rb[six[k]]);
        Near(8.0, Num(rb[six[4]]), 1e-9, "戻す前の買い"); Near(16.0, Num(rb[six[5]]), 1e-9, "戻す前の産出");
        Instruments.PcYearReset([w]);
        var after = Instruments.PbandRows([w], 1790); Assert.Single(after, x => x.Split('\t')[2] == Name(Svc));   // 行は残る（需要が正）＝0 は行が消えた結果でない
        var ra = Row(after, Instruments.PbandHeaderText, 0, Name(Svc));
        foreach (var c in six) Assert.Equal("0", ra[c]);
        Instruments.PcMonth(w); Instruments.PcYearReset([w]);   // 月を回してから戻す形
        var ra2 = Row(Instruments.PbandRows([w], 1790), Instruments.PbandHeaderText, 0, Name(Svc));
        foreach (var c in six) Assert.Equal("0", ra2[c]);
    }
}
