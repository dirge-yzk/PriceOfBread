using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2237) c343mb 商人の輸入の荷の代金は全額を手形で払い、次の清算の頭で返す。返した代金はその月の稼ぎから引き、職の選びは清算まで済んだ先月の手取りを読む（事前登録 measurements/m2237_20261224_prereg_mn.txt の門 G1〜G11。G1〜G7 は前の形 c343mb から）。
/// 盤＝ジェノヴァとトスカーナ・動く財は 1 つ・売り手の州 1 つと買い手の州 1 つ。金の単位は〈最初の荷の代金＝10〉。期待は手の数（紙の台本 scripts/instruments/c343mb/paper_mb.py・c346mn/paper_mn.py と同じ式）で、エンジンの関数から作らない。
/// 返す額は翌月の食の代金を残した分だけ（門 F1〜F4）。棚に食を置かない盤（Shelf を呼ばない G の門）は食の代金 0＝貯蓄の全部から返す。
/// 清算は Market.Step・社会移動は Meritocracy.Step を通す。食べる・荷を売るは試験が貯蓄を動かす（G7 だけは食の買いも EconomyStep.Run を通す）。</summary>
[Collection("Instruments")]
public class MerchantBillTests
{
    private const double Near = 1e-6;   // 単位（最初の荷＝10）で見る許し

    /// <summary>直接税の無い盤＝返しの頭で次の税を残す分が 0（手の数は食の代金だけで決まる）。税を残す側は〈次の税も〉の 2 本と BillBackTaxTests が見る。</summary>
    internal static void NoTax(World w) { w.TaxRate = default; w.ProgressiveTax = 0; w.PollTax = 0; w.LandTax = 0; w.Coef.TitheRate = default; }

    private sealed class Board
    {
        public readonly MultiNationSim Sim = new([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
        public readonly List<Region> All = [];
        public readonly Region Seller, Buyer;
        public readonly World BuyerWorld;
        public readonly Pop Mer;
        public double Unit = 1;
        private readonly Good _g;
        private readonly double _wp;
        private const double BaseLoad = 5;
        private double _bread;   // 棚の主食の値段（0＝棚は空）

        public Board(bool costs = false)
        {
            var c = Sim.Coef;
            c.ClearingIdleSearchQuarters = 1;
            if (!costs) { c.FreightRatePer10Mm = 0; c.PortFeeRate = 0; }
            _g = Sim.Nations[0].World.Region.Goods.First(g => !g.IsColonial && !g.NonTradeable && g.Tier != GoodTier.Staple && !g.GrainChain
                && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, g.Id) < 0);
            _wp = Sim.Market.Price[_g.Id];
            foreach (var n in Sim.Nations) { NoTax(n.World); n.World.Tariff = costs ? 0.2 : 0; n.World.ShipCapacity = 1e9; foreach (var r in n.World.Regions) { r.RailTrack = 1e9; All.Add(r); } }
            Sim.Coef.ShipCrewPerLoad = 0;   // 船の賃金は見ない盤（10 億の船腹の乗組は雇えず、運賃の配りが国ごとに偏る）
            Seller = All.First(r => r.IsPort);
            Buyer = All.First(r => !ReferenceEquals(r, Seller) && r.MerchantPopIndex >= 0 && r.MerchantPopIndex < r.Pops.Count && r.Pops[r.MerchantPopIndex].Size > 1e-6
                && !Sim.Nations.Any(n => n.World.Regions.Contains(r) && n.World.Regions.Contains(Seller)));   // 国をまたぐ取引（関税が掛かる）
            BuyerWorld = Sim.Nations.First(n => n.World.Regions.Contains(Buyer)).World;
            Mer = Buyer.Pops[Buyer.MerchantPopIndex];
            foreach (var r in All) foreach (var p in r.Pops) { p.Debt = default; p.SetSavings(0); }
            Clear(10); Unit = Mer.Debt.Value / 10;   // 元手 0・借り 0 から最初の荷を買う＝代金の全てが借りになる（運賃 0 の盤では着手前の木でも同じ）
            Assert.True(Unit > 1e-6, "前提が崩れた：最初の荷が動いていない");
            Set(0, 0);
        }

        /// <summary>棚に主食を余るほど置き、商人の翌月の食の代金を <paramref name="food"/> 単位にする：代金＝主食 5 財の必要の和 1.1×人数×値段×小売の取り分 1.04。</summary>
        public Board Shelf(double food)
        {
            Buyer.StateMonopolyMargins = null; BuyerWorld.Coef.MerchantMargin = 0.04; BuyerWorld.WorldDiscovered = Enumerable.Repeat(true, Catalog.Discoveries.Length).ToArray();
            _bread = food * Unit / (1.1 * 1.04 * Mer.Size);
            return this;
        }

        public double S => Mer.Savings.Value / Unit;
        public double D => Mer.Debt.Value / Unit;
        public void Set(double s, double d) { Mer.SetSavings(s * Unit); Mer.Debt = new MoneyStock(d * Unit); }
        public void Add(double x) => Mer.SetSavings((S + x) * Unit);
        public double Eat(double want) { double e = Math.Min(want, Math.Max(0, S)); Add(-e); return e; }

        /// <summary>欲しい荷 <paramref name="load"/>（単位）で 1 回清算し、買い手の商人の S−D の減り＝荷の代金を返す。</summary>
        public double Clear(double load)
        {
            foreach (var r in All)
            {
                r.LastTradePotential = 0; r.LastTradeThrottle = 1;
                foreach (var m in r.Markets) { m.Stock = 0; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 0; m.LastExport = 0; m.LastImport = 0; m.PrevImport = 0; m.PrevExport = 0; m.LastShortage = 0; m.ClearFailLp = 0; m.ClearPartners = null; }
                var g = r.Markets[_g.Id];
                g.Price = ReferenceEquals(r, Seller) ? 0.5 * _wp : ReferenceEquals(r, Buyer) ? 2.0 * _wp : _wp;
                if (ReferenceEquals(r, Seller)) { g.Stock = BaseLoad * load / 10 + 10; g.TargetStock = 10; g.LastProduced = 1e6; }
                if (ReferenceEquals(r, Buyer)) { g.TargetStock = 50; g.LastDemand = 1e5; }
                if (_bread > 0 && ReferenceEquals(r, Buyer)) foreach (var fg in r.Goods) if (fg.Nutrition > 0) { var m = r.Markets[fg.Id]; m.Price = _bread; m.Stock = m.TargetStock = 1e9; }
            }
            double net0 = (Mer.Savings - Mer.Debt).Value;
            Sim.Market.Step(Sim.Nations, Sim.Coef, firstClearingOfQuarter: true);
            return (net0 - (Mer.Savings - Mer.Debt).Value) / Unit;
        }
    }

    private static void Is(double want, double got, string what, double tol = Near)
        => Assert.True(Math.Abs(want - got) <= tol, $"{what}：手の数 {want}・実際 {got}");

    // ---------------- G1
    [Fact]
    public void G1_荷が倍になった翌月も商人の食費が残る()
    {
        var b = new Board();
        b.Set(16, 0);
        Is(10, b.Clear(10), "1 回目の荷の代金");
        Is(16, b.S, "1 回目の決済の後の貯蓄"); Is(10, b.D, "1 回目の決済の後の借り");
        Is(3, b.Eat(3), "1 月目の食");
        b.Add(14);   // 荷 10 を 1.4 倍で売る
        Is(27, b.S, "売った後の貯蓄");
        Is(20, b.Clear(20), "2 回目の荷の代金");
        Is(17, b.S, "倍の荷を買った後の貯蓄"); Is(20, b.D, "倍の荷を買った後の借り");
        Is(3, b.Eat(3), "倍の荷を買った翌月の食");
    }

    // ---------------- G2
    [Fact]
    public void G2_棚が空の州で返し残した商人は返した額だけ次の荷を買い借りは膨らまない()
    {
        var b = new Board();
        b.Set(4, 10);
        Is(4, b.Clear(100), "4 を返して 6 が残る月の荷"); Is(0, b.S, "貯蓄"); Is(10, b.D, "借り（返す前と同じ）");
        Is(0, b.Clear(100), "稼ぎが 0 の月の荷"); Is(10, b.D, "稼ぎが 0 の月の借り");
        b.Add(3);
        Is(3, b.Clear(100), "3 だけ稼いだ月の荷（止まった次の月に動き出す）"); Is(10, b.D, "借り");
        b.Add(12);   // 10 を返し切れる
        Is(100, b.Clear(100), "返し切った月の荷は欲しいだけ", 1e-4); Is(2, b.S, "返した残りの貯蓄"); Is(100, b.D, "借り＝荷の全額", 1e-4);
    }

    [Fact]
    public void G2_貯蓄も借りも0の商人は輸入を始められる()
    {
        var b = new Board();
        b.Set(0, 0);
        Is(10, b.Clear(10), "荷の代金"); Is(0, b.S, "貯蓄"); Is(10, b.D, "借り");
    }

    // ---------------- F1〜F4（翌月の食の代金を残して返す・次の荷の枠は食の分を残さなければ返せた額）
    /// <summary>返す額＝min(借り, max(0, 貯蓄−食))・返し残した月の荷の枠＝返す前の min(借り, 貯蓄)・返し切れば欲しいだけ（100）。
    /// 突然変異：食を引かない・2 度引く・枠を返した額に戻す・枠を返した後の貯蓄で読む→赤。</summary>
    [Theory]
    [InlineData(10, 3, 60, 7, 10)]
    [InlineData(2, 3, 60, 0, 2)]      // 返せない月も荷は止まらない
    [InlineData(62, 3, 60, 59, 60)]   // 食の分だけ返し残す
    [InlineData(80, 3, 60, 60, 100)]  // 返し切る
    [InlineData(0, 3, 60, 0, 0)]
    [InlineData(10, 0, 60, 10, 10)]   // 棚が空＝食の代金 0
    public void F1_商人は翌月の食の代金を残して返し_次の荷は返す前に払えた額まで買う(double savings, double food, double debt, double back, double load)
    {
        var b = new Board(); if (food > 0) b.Shelf(food);
        b.Set(savings, debt); b.Mer.EarnedPerMonth = new MoneyPerMonth(0);
        double loans = b.BuyerWorld.Bank!.HouseholdLoans.Value;
        Is(load, b.Clear(100), "新しい荷の代金", 1e-4);
        Is(savings - back, b.S, "返した後の貯蓄"); Is(debt - back + load, b.D, "借り＝残り＋新しい荷", 1e-4);
        Is(-back, b.Mer.EarnedPerMonth.Value / b.Unit, "稼ぎから引く額＝返した額");
        Is(b.D - debt, (b.BuyerWorld.Bank!.HouseholdLoans.Value - loans) / b.Unit, "家計の与信の増え＝借りの増え");
    }

    /// <summary>荷の借りを継いだ人も、自分の人数の分の食の代金を残して返す（商人の 2 倍の人数＝代金 6）。</summary>
    [Fact]
    public void F2_荷の借りを継いだ人も自分の食の代金を残して返す()
    {
        var b = new Board().Shelf(3);
        var w = b.Buyer.Pops[b.Buyer.MeritFromIndex]; w.Size = 2 * b.Mer.Size;
        w.SetSavings(8 * b.Unit); w.Debt = new MoneyStock(5 * b.Unit); w.EarnedPerMonth = new MoneyPerMonth(9 * b.Unit);
        b.Clear(0);
        Is(7, w.EarnedPerMonth.Value / b.Unit, "9 を稼ぎ 8−6＝2 を返した労働者"); Is(3, w.Debt.Value / b.Unit, "残った借り"); Is(6, w.Savings.Value / b.Unit, "残った貯蓄＝食の代金");
    }

    /// <summary>同じ国の 3 つの州で食の値段が 1・3・7：どの州の商人も、自分の州の値段の代金（主食の必要 1.1×人数×値段×1.04）を残して返す。突然変異：国の最初の州の値段で全ての州に返させる→赤。</summary>
    [Fact]
    public void F4_残す額は商人の居る州の食の値段で決まる()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; w.WorldDiscovered = Enumerable.Repeat(true, Catalog.Discoveries.Length).ToArray(); sim.Coef.MerchantMargin = 0.04;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
        {
            foreach (var p in r.Pops) { p.Debt = default; p.SetSavings(0); }
            foreach (var m in r.Markets) { m.Stock = 0; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 0; m.LastExport = 0; m.LastImport = 0; m.PrevImport = 0; m.PrevExport = 0; m.LastShortage = 0; m.ClearPartners = null; }
        }
        var at = w.Regions.Where(r => r.MerchantPop is { Size: > 1e-6 }).Take(3).ToArray(); double[] price = [1, 3, 7]; Assert.Equal(3, at.Length);
        double Food(int i) => 1.1 * 1.04 * price[i] * at[i].MerchantPop!.Size;
        for (int i = 0; i < 3; i++)
        {
            at[i].StateMonopolyMargins = null; foreach (var g in at[i].Goods) if (g.Nutrition > 0) { var m = at[i].Markets[g.Id]; m.Price = price[i]; m.Stock = m.TargetStock = 1e9; }
            at[i].MerchantPop!.SetSavings(20 * Food(i)); at[i].MerchantPop!.Debt = new MoneyStock(100 * Food(i));
        }
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        for (int i = 0; i < 3; i++) { Is(1, at[i].MerchantPop!.Savings.Value / Food(i), $"{at[i].Name}：残した貯蓄÷自分の州の食の代金"); Is(81, at[i].MerchantPop!.Debt.Value / Food(i), $"{at[i].Name}：残った借り"); }
    }

    /// <summary>計器 mbill_s は、本体が決めた荷の枠を受け取る：貯蓄 62・借り 60・食 3＝貯蓄は借りに足りたが 1 を返し残し、枠は 60。欲しい荷 100 なら枠いっぱい、5 なら枠の内。突然変異：枠を渡さない→赤。</summary>
    [Theory]
    [InlineData(100, true)]
    [InlineData(5, false)]
    public void F5_計器は枠いっぱいまで買った商人だけを数える(double want, bool full)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mbill_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("mbill_s");
        try
        {
            var b = new Board().Shelf(3); b.Set(62, 60); string[] head = Instruments.MbillHeaderText.Split('\t')[4..];
            Instruments.MbillHead(b.BuyerWorld, b.Buyer); b.Clear(want); Instruments.MbillHead(b.BuyerWorld, b.Buyer);
            var v = Instruments.MbillGet(b.Buyer)!; double k = b.Mer.Size;
            Is(k, v[Array.IndexOf(head, "payableK")], "貯蓄は借りに足りた商人"); Is(full ? k : 0, v[Array.IndexOf(head, "payableFullK")], "枠いっぱいまで買った商人"); Is(0, v[Array.IndexOf(head, "shortFullK")], "貯蓄が借りに足りない側");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>36 か月・元手 5・食の必要 3＝食の代金 3（紙の台本 D:/PoB_work/spare_1205/root1226_merchhunger_work/impl/paper_food.py）。食の分まで返す形（棚が空の盤の数）は、大損の盤 0.838・荷 390、赤字の盤 0.051・荷 66.9。
    /// 2 行目は形の限界を数で固定する：稼ぎが食の代金に届かない商人は、足りない分を荷の借りで持ち越し続け、借りが積む（この盤は清算だけ。覆えない分を終わらせるのは四半期の社会移動の頭＝MerchantBankruptcyTests）。</summary>
    [Theory]
    [InlineData(1.4, 0.3, 0.99537, 390.0, 40.0, 17)]
    [InlineData(0.6, 0.6, 0.51931, 66.875, 61.835, 35)]
    public void F3_大きな荷で損をした月の次も食べられ荷は止まらない(double sell, double sellBig, double fill, double load, double debtMax, int left)
    {
        var want = Enumerable.Repeat(10.0, 36).ToArray(); if (sellBig != sell) want[4] = 40;
        var mult = Enumerable.Repeat(sell, 36).ToArray(); mult[5] = sellBig;
        var r = Months(want, mult, shelf: true);
        Assert.Equal(0, r.Stopped); Is(fill, r.Fill, "36 か月の食の充足", 1e-3); Is(load, r.Load, "荷の計", 0.05); Is(debtMax, r.DebtMax, "借りの山", 0.05); Assert.Equal(left, r.Left);
    }

    // ---------------- G3
    /// <summary>月の順＝食べる（min(必要, 貯蓄)）→先月の荷を売る（×倍率）＋0.5→清算（頭で返し、枠の内で買う）。元手 5。Left＝返しても借りが残った月の数。</summary>
    private static (double Fill, int Stopped, double Load, double DebtMax, int Left) Months(double[] want, double[] mult, double need = 3, bool shelf = false)
    {
        var b = new Board(); if (shelf) b.Shelf(need); b.Set(5, 0);
        double prev = 0, ate = 0, load = 0, top = 0; int stopped = 0, left = 0;
        for (int i = 0; i < want.Length; i++)
        {
            ate += b.Eat(need); b.Add(prev * mult[i] + 0.5); if (b.D - Math.Max(0, b.S - (shelf ? need : 0)) > Near) left++;
            prev = b.Clear(want[i]); load += prev; if (prev < 1e-9) stopped++;
            top = Math.Max(top, b.D);
        }
        return (ate / need / want.Length, stopped, load, top, left);
    }

    [Fact]
    public void G3_荷が4倍の月に大損しても輸入は止まらず食が戻る()
    {
        var want = Enumerable.Repeat(10.0, 36).ToArray(); want[4] = 40;
        var mult = Enumerable.Repeat(1.4, 36).ToArray(); mult[5] = 0.3;
        var r = Months(want, mult);
        Assert.Equal(0, r.Stopped); Is(0.83796, r.Fill, "36 か月の食の充足", 1e-3); Is(390, r.Load, "荷の計", 1e-2);
    }

    [Fact]
    public void G3_ずっと損をする商人の借りは最初の荷を超えて膨らまない()
    {
        var r = Months(Enumerable.Repeat(10.0, 36).ToArray(), Enumerable.Repeat(0.6, 36).ToArray());
        Is(10, r.DebtMax, "借りの山", 1e-4); Is(0.0509, r.Fill, "食の充足", 1e-3); Is(66.9, r.Load, "荷の計", 0.1);
    }

    // ---------------- G7
    [Fact]
    public void G7_荷が倍になった翌月に商人は本体の市場で食を買える()
    {
        double Fill(double s, double d, double load)
        {
            var b = new Board();
            b.Mer.Size = 1e-3;   // 必要の額を手元の 17 単位より小さく置く＝お金が有れば必要の全部を買える
            b.Set(s, d);
            if (load > 0) Is(load, b.Clear(load), "荷の代金"); else b.Clear(0);
            foreach (var g in b.Buyer.Goods) if (g.Nutrition > 0) { var m = b.Buyer.Markets[g.Id]; m.Stock = 1e9; m.TargetStock = 1e9; }   // 食の在庫は足りる
            EconomyStep.Run(b.Buyer, b.BuyerWorld.Coef, 1.0, b.BuyerWorld.Bank, b.BuyerWorld);
            Assert.True(b.Mer.FoodNeed > 0, "前提が崩れた：商人の食の必要が 0");
            return b.Mer.FoodFill;
        }
        Is(0, Fill(0, 0, 0), "対照：貯蓄 0 の商人の食の充足", 1e-9);
        Is(1, Fill(27, 10, 20), "倍の荷を買った翌月の食の充足", 1e-6);
    }

    // ---------------- G4
    private static (double Net, double Others, double[] Treasury) Ledger(double start)
    {
        var b = new Board(costs: true);
        b.Set(start, 0);
        double Pops() { double s = 0; foreach (var r in b.All) foreach (var p in r.Pops) if (!ReferenceEquals(p, b.Mer)) s += (p.Savings - p.Debt).Value; return s; }
        double[] Tre() => b.Sim.Nations.Select(n => n.World.Treasury.Value).ToArray();
        double p0 = Pops(); var t0 = Tre();
        double[] credit0 = b.Sim.Nations.Select(n => n.World.Bank!.HouseholdLoans.Value).ToArray(), debt0 = b.Sim.Nations.Select(Debts).ToArray();
        double net = b.Clear(10);
        for (int i = 0; i < b.Sim.Nations.Count; i++)
        {
            double credit = b.Sim.Nations[i].World.Bank!.HouseholdLoans.Value - credit0[i], debt = Debts(b.Sim.Nations[i]) - debt0[i];
            Is(debt / b.Unit, credit / b.Unit, $"{b.Sim.Nations[i].World.SelfPower?.Name} の家計の与信の増え（借りの増えと同じ）", 1e-9);
        }
        var t1 = Tre();
        return (net, (Pops() - p0) / b.Unit, t1.Select((v, i) => (v - t0[i]) / b.Unit).ToArray());
        static double Debts(Simulation n) { double s = 0; foreach (var r in n.World.Regions) foreach (var p in r.Pops) s += p.Debt.Value; return s; }
    }

    [Fact]
    public void G4_売り手と関税と運賃と港は元手に依らず全額を受け取り与信は借りの和と同じ()
    {
        var poor = Ledger(0); var rich = Ledger(100);
        Is(10, poor.Net, "荷の代金から自分の船の運賃の戻りを引いた額", 0.1);
        Assert.True(poor.Others > 1, $"売り手の受け取りが無い（{poor.Others}）");
        Assert.True(poor.Treasury.Max() > 0.1, "関税が入っていない（盤の前提）");
        Is(rich.Net, poor.Net, "貯蓄−借り の減り（元手 0 と 100）"); Is(rich.Others, poor.Others, "ほかの人の受け取り");
        for (int i = 0; i < rich.Treasury.Length; i++) Is(rich.Treasury[i], poor.Treasury[i], $"国庫 {i} の受け取り");
    }

    // ---------------- G5
    private static (World W, Region R) Society(Action<Region> set, EducationLaw law = EducationLaw.Religious)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; w.EducationLaw = law; NoTax(w);
        var r = w.Regions.First(x => x.MeritFromIndex >= 0 && x.MeritToIndex >= 0 && x.MerchantPopIndex >= 0 && x.ArtisanPopIndex >= 0 && x.InvestorPopIndex >= 0 && x.ClergyPopIndex >= 0);
        foreach (var p in r.Pops) { p.Size = 10; p.SetSavings(170); p.Debt = default; p.EarnedPerMonth = new MoneyPerMonth(100); p.LastEarnedPerMonth = new MoneyPerMonth(100); p.UnemploymentRate = new Share(0.1); }
        r.Pops[r.MeritFromIndex].EarnedPerMonth = r.Pops[r.MeritFromIndex].LastEarnedPerMonth = new MoneyPerMonth(10);
        set(r);
        return (w, r);
    }

    private static double[] Sizes(Action<Region> set)
    {
        var (w, r) = Society(set);
        Meritocracy.Step(w, w.Coef);
        return r.Pops.Select(p => p.Size).ToArray();
    }

    [Fact]
    public void G5_借りと貯蓄が同じだけ増えても資産で決まる出入りは変わらない()
    {
        // 層ごとに違う 1 人あたりの純資産（5〜5+4k）を置き、同じ額の借りと貯蓄（10〜10+7k）を足す。稼ぎは借りよりずっと大きく置く＝職の選びの x は頭打ちの側で同じ（稼ぎの側は G9）
        void Net(Region r) { for (int i = 0; i < r.Pops.Count; i++) { r.Pops[i].SetSavings(10 * (5 + 4 * i)); if (i != r.MeritFromIndex) r.Pops[i].EarnedPerMonth = r.Pops[i].LastEarnedPerMonth = new MoneyPerMonth(1e5); } }
        void Gross(Region r) { Net(r); for (int i = 0; i < r.Pops.Count; i++) r.Pops[i].SetSavings(r.Pops[i].Savings.Value + 10 * (10 + 7 * i)); }
        void Both(Region r) { Gross(r); for (int i = 0; i < r.Pops.Count; i++) r.Pops[i].Debt = new MoneyStock(10 * (10 + 7 * i)); }
        double[] Go(Action<Region> set)
        {
            var (w, r) = Society(set); var c = w.Coef; var off = new RatePerQuarter(0);
            c.JobSearchRatePerQuarter = off; c.PromotionSpeedPerQuarter = off; c.MiddleExitRatePerQuarter = off;
            Meritocracy.Step(w, c);
            return r.Pops.Where((p, i) => p.Closed || i == r.InvestorPopIndex || i == r.MerchantPopIndex).Select(p => p.Size).ToArray();   // 資産で出入りが決まる層だけ（受け皿の層は稼ぎの比べで決まる）
        }
        double[] a = Go(Net), b = Go(Both), g = Go(Gross);
        Assert.True(a.Length >= 4 && a.Any(x => Math.Abs(x - 10) > 1e-3), "前提が崩れた：社会移動が起きていない");
        Assert.True(a.Zip(g).Any(x => Math.Abs(x.First - x.Second) > 1e-3), "対照：貯蓄だけ足しても人数が変わらない＝盤が資産を読んでいない");
        for (int i = 0; i < a.Length; i++) Is(a[i], b[i], $"層 {i} の人数（純資産は同じ）", 1e-9);
    }

    /// <summary>商人だけが 1 人あたり貯蓄 100・借り <paramref name="merchantDebt"/>。ほかの層は 17（純資産も 17）。聖職者の出（貧しさ＝1−自分の純資産÷州の平均）だけを動かした後の聖職者。</summary>
    private static double ClergyLeft(double merchantDebt)
    {
        var (w, r) = Society(r => { var m = r.Pops[r.MerchantPopIndex]; m.SetSavings(1000); m.Debt = new MoneyStock(10 * merchantDebt); });
        var c = w.Coef; var off = new RatePerQuarter(0);
        c.JobSearchRatePerQuarter = off; c.UpperFallRatePerQuarter = off; c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = new RatePerQuarter(0.1);
        Meritocracy.Step(w, c);
        return r.Pops[r.ClergyPopIndex].Size;
    }

    [Fact]
    public void G5_州の平均は商人の次の返しの分を数えない()
    {
        Is(10, ClergyLeft(83), "州の平均と同じ純資産 17 の聖職者（商人の純資産も 17）", 1e-9);
        Assert.True(ClergyLeft(0) < 9.9, "対照：商人の 100 が自分の物なら平均が上がり、聖職者は貧しい側になって出る＝盤が平均を読んでいない");
    }

    /// <summary>商人（貯蓄 100・借り 83）への入り。立て替える元手は、工場労働者の貯蓄−借り。</summary>
    private static double MerchantIn(double workerSav, double workerDebt)
    {
        var (w, r) = Society(r =>
        {
            var m = r.Pops[r.MerchantPopIndex]; m.SetSavings(1000); m.Debt = new MoneyStock(830);
            var f = r.Pops[r.MeritFromIndex]; f.SetSavings(10 * workerSav); f.Debt = new MoneyStock(10 * workerDebt);
        });
        var c = w.Coef; var off = new RatePerQuarter(0);
        c.JobSearchRatePerQuarter = off; c.PromotionSpeedPerQuarter = off; c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = off; c.CapitalRiseRatePerQuarter = off;
        c.UpperFallRatePerQuarter = off; c.SoldierMigrationRatePerMonth = new RatePerMonth(0);
        Meritocracy.Step(w, c);
        return r.Pops[r.MerchantPopIndex].Size - 10;
    }

    [Fact]
    public void G5_労働者の借りた分は元手に数えない()
    {
        double own = MerchantIn(10, 0);
        Is(own, MerchantIn(100, 90), "貯蓄 100・借り 90 の工場労働者からの入り（純資産は同じ 10）", 1e-12);
        Assert.True(own > 1e-3 && MerchantIn(100, 0) > 1.2 * own, "対照：元手の多い工場労働者から多く入らない＝盤が元手を読んでいない");
    }

    [Fact]
    public void G5_借りが貯蓄を超えた聖職者の出は持ち金0と同じ()
    {
        double Stay(double s, double d)
        {
            var (w, r) = Society(r => { var p = r.Pops[r.ClergyPopIndex]; p.SetSavings(10 * s); p.Debt = new MoneyStock(10 * d); });
            var c = w.Coef; var off = new RatePerQuarter(0);
            c.JobSearchRatePerQuarter = off; c.UpperFallRatePerQuarter = off; c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = new RatePerQuarter(0.1);
            Meritocracy.Step(w, c);
            return r.Pops[r.ClergyPopIndex].Size;
        }
        Is(9, Stay(0, 0), "持ち金 0 の聖職者 10 の残り（出＝率 0.1×貧しさ 1）", 1e-9);
        Is(9, Stay(2, 50), "貯蓄 2・借り 50 の聖職者 10 の残り", 1e-9);
    }

    // ---------------- G6
    [Fact]
    public void G6_計器の枠は本体の枠と同じで超過は0()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c346mn_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var b = new Board();
            foreach (var n in b.Sim.Nations) Instruments.Begin(n.World);
            var a = Instruments.CearnAccOf(b.Buyer)!; a.Clear();
            b.Set(4, 10); b.Clear(100); Instruments.CearnImportFoldInto(a);
            Is(4, a.ImpBudget / b.Unit, "枠の列"); Is(0, a.ImpExMax / b.Unit, "清算ごとの超過の最大"); Assert.Equal(1, a.BillBlocked); Assert.Equal(0, a.BillBlockedDust);
            a.Clear(); b.Set(16, 0); b.Clear(10); Instruments.CearnImportFoldInto(a);
            Assert.True(double.IsPositiveInfinity(a.ImpBudget), "借り 0 の枠は上限なし"); Assert.True(double.IsNegativeInfinity(a.ImpExMax), "上限なしの清算は超過を作らない"); Assert.Equal(0, a.BillBlocked);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void G6_計器の州の平均は純資産を読む()
    {
        var (_, r) = Society(r => { var m = r.Pops[r.MerchantPopIndex]; m.SetSavings(1000); m.Debt = new MoneyStock(830); });
        Is(17, Instruments.MerchLocks(r).AvgPerCap, "州の平均（商人の純資産 17・ほかも 17）", 1e-9);
        // 末尾の 14 列（資本家と昇りの写し）：借りと貯蓄が同じだけ乗っても、乗せない盤と同じ数
        var (w0, r0) = Society(_ => { });
        var (w1, r1) = Society(x => { for (int i = 0; i < x.Pops.Count; i++) { x.Pops[i].SetSavings(170 + 100 * (i + 1)); x.Pops[i].Debt = new MoneyStock(100 * (i + 1)); } });
        string[] a = Instruments.RmAnchorTail(w0, r0).Split('\t'), z = Instruments.RmAnchorTail(w1, r1).Split('\t');
        Assert.Equal(14, a.Length); Assert.Equal(a, z);
        Is(17, double.Parse(z[3], System.Globalization.CultureInfo.InvariantCulture), "平民の平均", 1e-9); Is(17, double.Parse(z[5], System.Globalization.CultureInfo.InvariantCulture), "資本家の 1 人の純資産", 1e-9);
    }

    // ---------------- G8〜G10（手取り＝返した荷の代金をその月の稼ぎから引く。職の選びは清算まで済んだ先月の手取りを読む）
    [Fact]
    public void G8_商人の稼ぎは返した荷の代金を引いた手取りになり貯蓄からは2度引かない()
    {
        var b = new Board();
        double E() => b.Mer.EarnedPerMonth.Value / b.Unit;
        void Sell(double x) { b.Mer.EarnedPerMonth = new MoneyPerMonth(x * b.Unit); b.Add(x); }   // 月の精算：売り上げが稼ぎの欄と貯蓄に入る
        b.Set(16, 0); b.Mer.EarnedPerMonth = new MoneyPerMonth(0);
        b.Clear(10); Is(0, E(), "1 月目（返す物が無い）");
        // 荷 10→20→30→30 を 1.4 倍で売る。新しい荷を引く変異は −6・−2・12、引かない変異は 14・28・42
        Sell(14); b.Clear(20); Is(4, E(), "2 月目の手取り"); Is(20, b.S, "2 月目の貯蓄（16＋14−10）");
        Sell(28); b.Clear(30); Is(8, E(), "3 月目の手取り"); Is(28, b.S, "3 月目の貯蓄");
        Sell(42); b.Clear(30); Is(12, E(), "4 月目の手取り"); Is(40, b.S, "4 月目の貯蓄");
    }

    [Fact]
    public void G8_返し残した分は返した月に引く_赤字の月は負になる()
    {
        var b = new Board();
        double E() => b.Mer.EarnedPerMonth.Value / b.Unit;
        b.Set(4, 10); b.Mer.EarnedPerMonth = new MoneyPerMonth(2 * b.Unit);
        b.Clear(0); Is(-2, E(), "2 を稼ぎ 4 を返した月（残った 6 も引く変異は −8）"); Is(6, b.D, "返し残し");
        b.Mer.EarnedPerMonth = new MoneyPerMonth(9 * b.Unit); b.Add(9);
        b.Clear(0); Is(3, E(), "9 を稼ぎ残りの 6 を返した月"); Is(0, b.D, "返し残し");
    }

    /// <summary>(2401) 清算の頭は、翌月の食 4.5 と〈返した後の稼ぎの税〉を残して返す：手持ち 15・借り 50・稼ぎ 15・所得税 10% → 返し 10・残り 5・返した後の稼ぎ 5（税 0.5）。⚠突然変異：残す額から税を外す→10.5。</summary>
    [Fact]
    public void G8_清算の頭は返した後の稼ぎの税も残して返す()
    {
        var b = new Board().Shelf(4.5); var w = b.BuyerWorld;
        w.TaxRate = new Share(0.1); w.Coef.TaxConsentWeight = 0; b.Buyer.Rule = [1.0, 0.0, 0.0, 0.0]; b.Buyer.AdminFill = 1.0;
        b.Set(15, 50); b.Mer.EarnedPerMonth = new MoneyPerMonth(15 * b.Unit);
        b.Clear(0); Is(5, b.S, "残り"); Is(40, b.D, "借り"); Is(5, b.Mer.EarnedPerMonth.Value / b.Unit, "返した後の稼ぎ");
    }

    [Fact]
    public void G8_荷の借りを継いだ人が返しても同じだけ引く()
    {
        var b = new Board();
        var w = b.Buyer.Pops[b.Buyer.MeritFromIndex];
        w.SetSavings(20 * b.Unit); w.Debt = new MoneyStock(3 * b.Unit); w.EarnedPerMonth = new MoneyPerMonth(9 * b.Unit);
        b.Clear(0); Is(6, w.EarnedPerMonth.Value / b.Unit, "9 を稼ぎ 3 を返した労働者"); Is(0, w.Debt.Value / b.Unit, "借り");
    }

    /// <summary>次の清算の頭で返す額＝min(借り, max(0, 貯蓄−翌月の食の代金))・返し残した時の次の荷の枠＝min(借り, 貯蓄)。清算の頭は貯蓄を超えて引けないので、切りを外す変異は清算の盤では見えない＝値そのものを手の数で見張る。</summary>
    [Theory]
    [InlineData(80, 3, 60, 60, 60)]
    [InlineData(20, 3, 60, 17, 20)]
    [InlineData(20, 0, 60, 20, 20)]
    [InlineData(2, 3, 60, 0, 2)]
    [InlineData(-5, 3, 60, 0, 0)]
    [InlineData(20, 3, 0, 0, 0)]
    public void G8_この後返す額は食の代金を残した貯蓄と借りの小さい方(double savings, double food, double debt, double back, double room)
    {
        var p = new Pop { Size = 10, Savings = new MoneyStock(savings), Debt = new MoneyStock(debt) };
        Assert.Equal(back, p.BillBack(food, default)); Assert.Equal(room, p.BillDue);
    }

    [Fact]
    public void G9_転職の比べが読む1人の所得は清算まで済んだ先月の手取り()
    {
        var (_, r) = Society(_ => { });
        Pop m = r.Pops[r.MerchantPopIndex], w = r.Pops[r.MeritFromIndex], s = r.Pops.First(p => p.IsSoldier);
        void Set(Pop p, double last, double now, double debt) { p.LastEarnedPerMonth = new MoneyPerMonth(last); p.EarnedPerMonth = new MoneyPerMonth(now); p.SetSavings(170); p.Debt = new MoneyStock(debt); }
        double Living(double last, double now, double debt) { Set(m, last, now, debt); return Meritocracy.JobIncome(m, w); }   // 民間どうし＝1 人あたりの暮らしの所得
        Is(4, Living(40, 40, 0), "先月の手取り 40・10 人"); Is(4, Living(40, 100, 60), "今月の売り上げ 100・借り 60 は読まない"); Is(4, Living(40, 700, 0), "今月の額面だけ大きい"); Is(0, Living(-60, 100, 0), "先月が赤字");
        double Job(double last, double now, double debt) { Set(w, last, now, debt); return Meritocracy.JobIncome(w, s); }
        double plain = Job(40, 40, 0); Assert.True(plain > 0, "前提が崩れた：行き先の所得が 0"); Is(plain, Job(40, 100, 60), "兵から見た行き先の所得", 1e-9); Is(plain / 2, Job(20, 40, 0), "先月が半分なら半分", 1e-9);
    }

    private static double MerchantExit(double last, double now, double debt, double workerLast = 10, double workerNow = 10, double merchants = 10) => MerchantExitTo(last, now, debt, workerLast, workerNow, merchants).Out;

    private static (double Out, double ToMiddle) MerchantExitTo(double last, double now, double debt, double workerLast = 10, double workerNow = 10, double merchants = 10)
    {
        var (w, r) = Society(r =>
        {
            var m = r.Pops[r.MerchantPopIndex]; m.Size = merchants; m.LastEarnedPerMonth = new MoneyPerMonth(last); m.EarnedPerMonth = new MoneyPerMonth(now); m.Debt = new MoneyStock(debt);
            var f = r.Pops[r.MeritFromIndex]; f.LastEarnedPerMonth = new MoneyPerMonth(workerLast); f.EarnedPerMonth = new MoneyPerMonth(workerNow);
        });
        var c = w.Coef; var off = new RatePerQuarter(0);
        c.JobSearchRatePerQuarter = off; c.PromotionSpeedPerQuarter = off; c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = off; c.CapitalRiseRatePerQuarter = off;
        c.UpperFallRatePerQuarter = off; c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.MiddleExitRatePerQuarter = new RatePerQuarter(0.03);
        double Middle() { double s = 0; for (int i = 0; i < r.Pops.Count; i++) if (i != r.MerchantPopIndex && Meritocracy.ClassOf(r, i) == 1) s += r.Pops[i].Size; return s; }
        double m0 = Middle(); Meritocracy.Step(w, c);
        return (merchants - r.Pops[r.MerchantPopIndex].Size, Middle() - m0);
    }

    /// <summary>職を出た商人は、元の稼ぎの 1.5 倍を超える同じ段の職（盤では 1 人 10）が在ればそこへ入る。元の稼ぎは先月の手取り 1＝線 1.5。今月の売り上げ 37 で読む変異は線 55.5＝同じ段へ入る人は 0（全員が下の段へ落ちる）。</summary>
    [Fact]
    public void G9_職を出た商人の元の稼ぎも先月の手取りで読む()
    {
        var (o, mid) = MerchantExitTo(10, 400, 30);
        Is(0.06, o, "商人の出", 1e-6);   // 行き先 20×10÷(10＋15)＝8 人
        Assert.True(mid > 0.006, $"同じ段の職へ入れない（{mid}）＝元の稼ぎを今月の売り上げで読んでいる");   // 入る人数は席の門（識字・学び・教育法）で出の一部だけになる
    }

    /// <summary>労働者 10 人の稼ぎ 10＝点 1.5（1 人の純資産 17）。商人 10 人の先月の手取り E を変え、今月の売り上げはいつも 400・借り 30。出＝0.03×(10−20×E÷(E＋15))・負は入り（元手の効き 340÷370 が掛かる）。</summary>
    [Theory]
    [InlineData(40, -0.125307)]  // 行き先 14.545 人：入る（0.13636×340÷370）
    [InlineData(10, 0.06)]       // 行き先 8 人（今月の額面 400 で読む変異は入る側）
    [InlineData(1e-6, 0.3)]      // 0 の手前＝出の率の全部（0 で跳ばない）
    [InlineData(-60, 0.3)]       // 赤字の月：x 0
    public void G9_先月の手取りが労働者に届かない商人は職を出る(double last, double exit) => Is(exit, MerchantExit(last, 400, 30), "商人の出", 1e-6);

    [Fact]
    public void G9_比べる相手の労働者の稼ぎも清算まで済んだ先月の物で読む()
    {
        Is(0.06, MerchantExit(10, 10, 0), "労働者の先月 10・商人 10 の出", 1e-6);
        Is(0.06, MerchantExit(10, 10, 0, workerLast: 10, workerNow: 40), "労働者の今月だけ 40（今月で読む変異は 0.214286）", 1e-6);
        Is(0.214286, MerchantExit(10, 10, 0, workerLast: 40, workerNow: 10), "労働者の先月 40（行き先 20×10÷70）", 1e-6);
    }

    [Fact]
    public void G9_上の層の貧しさの物差しも荷の売り上げと同じ額の返しでは動かない()
    {
        double Stay(double e, double sav, double debt, double food = 0)
        {
            var (w, r) = Society(r => { var p = r.Pops[r.InvestorPopIndex]; p.EarnedPerMonth = new MoneyPerMonth(e); p.LastEarnedPerMonth = new MoneyPerMonth(0); p.SetSavings(sav); p.Debt = new MoneyStock(debt); });
            var c = w.Coef; var off = new RatePerQuarter(0);
            c.JobSearchRatePerQuarter = off; c.PromotionSpeedPerQuarter = off; c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = off; c.CapitalRiseRatePerQuarter = off;
            c.MiddleExitRatePerQuarter = off; c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.FallAnchorReform = 1;
            r.StateMonopolyMargins = null; c.MerchantMargin = 0.04; w.WorldDiscovered = Enumerable.Repeat(true, Catalog.Discoveries.Length).ToArray();
            foreach (var g in r.Goods) if (g.Nutrition > 0) { r.Markets[g.Id].Price = food / (1.1 * 1.04 * 10); r.Markets[g.Id].Stock = food > 0 ? 1e9 : 0; r.Markets[g.Id].LastProduced = 0; }   // 資本家 10 人の翌月の食の代金＝food
            Meritocracy.Step(w, c);
            return r.Pops[r.InvestorPopIndex].Size;
        }
        double plain = Stay(100, 20, 0), billed = Stay(160, 80, 60), gross = Stay(160, 20, 0);
        Assert.True(plain < 10 && Math.Abs(plain - gross) > 1e-6, $"前提が崩れた：資本家の転落が稼ぎで変わらない（{plain}・{gross}）");
        Is(plain, billed, "資本家の残り（手取り 100・純資産 20 は同じ）", 1e-9);
        Is(Stay(130, 20, 0), Stay(160, 80, 60, food: 50), "食の代金 50 を残すと返すのは 30＝手取り 130（純資産 20 は同じ）", 1e-9);
    }

    /// <summary>(2401) 上の層の貧しさの物差しも、清算の頭と同じ 1 本の返す額（食と税を残す）で手取りを数える：稼ぎ 150・貯蓄 150・借り 130・食 45・所得税 10% → 返すのは 100＝手取り 50。純資産 20 は対照と同じ。⚠突然変異：残す額から税を外す→手取り 45。</summary>
    [Fact]
    public void G9_上の層の貧しさの物差しは次の税も残した返しで手取りを数える()
    {
        double Stay(double e, double sav, double debt)
        {
            var (w, r) = Society(r => { var p = r.Pops[r.InvestorPopIndex]; p.EarnedPerMonth = new MoneyPerMonth(e); p.LastEarnedPerMonth = new MoneyPerMonth(0); p.SetSavings(sav); p.Debt = new MoneyStock(debt); });
            var c = w.Coef; var off = new RatePerQuarter(0);
            c.JobSearchRatePerQuarter = off; c.PromotionSpeedPerQuarter = off; c.ClergyJoinRatePerQuarter = off; c.ClergyExitRatePerQuarter = off; c.CapitalRiseRatePerQuarter = off;
            c.MiddleExitRatePerQuarter = off; c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.FallAnchorReform = 1;
            w.TaxRate = new Share(0.1); w.ProgressiveTax = 0; w.PollTax = 0; w.LandTax = 0; c.TaxConsentWeight = 0; r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0;
            r.StateMonopolyMargins = null; c.MerchantMargin = 0.04; w.WorldDiscovered = Enumerable.Repeat(true, Catalog.Discoveries.Length).ToArray();
            foreach (var g in r.Goods) if (g.Nutrition > 0) { r.Markets[g.Id].Price = 45 / (1.1 * 1.04 * 10); r.Markets[g.Id].Stock = 1e9; r.Markets[g.Id].LastProduced = 0; }   // 資本家 10 人の翌月の食の代金＝45
            Meritocracy.Step(w, c);
            return r.Pops[r.InvestorPopIndex].Size;
        }
        double want = Stay(50, 20, 0), without = Stay(45, 20, 0); Assert.True(want < 10 && Math.Abs(want - without) > 1e-6, $"前提が崩れた：手取り 50 と 45 で転落が変わらない（{want}・{without}）");
        Is(want, Stay(150, 150, 130), "資本家の残り（手取り 50）", 1e-9);
    }

    [Fact]
    public void G10_次の月に税と主食が読む稼ぎは手取りで赤字の月の所得税は0()
    {
        double Tax(double sell, double owe, out double last)
        {
            var b = new Board(); var w = b.BuyerWorld;
            b.Set(50, owe); b.Mer.EarnedPerMonth = new MoneyPerMonth(sell * b.Unit); b.Clear(0);
            EconomyStep.Run(b.Buyer, w.Coef, 1.0, w.Bank, w);
            last = b.Mer.LastEarnedPerMonth.Value / b.Unit;
            return Fiscal.AssessPop(w, w.Coef, b.Mer, b.Mer.LastEarnedPerMonth.Value, null, 0.1, 0, 0, 0).Income / b.Unit;
        }
        double plain = Tax(4, 0, out _), net = Tax(14, 10, out double e), loss = Tax(4, 10, out double e2);
        Is(4, e, "翌月に読む稼ぎ"); Assert.True(plain > 0, "前提が崩れた：税が立っていない");
        Is(plain, net, "売り上げ 14・返し 10 の税＝稼ぎ 4 の税", 1e-9);
        Is(-6, e2, "赤字の月"); Is(0, loss, "赤字の月の所得税", 1e-12);
    }
    // ---------------- G11（商人が増えて 1 人の稼ぎが薄まる盤）
    /// <summary>労働者は 1 人 1（線 1.5）。先月の手取りの和 20 と今月の売り上げ 400 は同じまま、商人の人数だけを替える：10 人は 1 人 2＝点 1.5 の上で入る（行き先 20×20÷35＝11.43・元手の効き 340÷370）・20 人は 1 人 1＝点の下で出る（行き先 30×20÷35＝17.14）。
    /// 今月の額面で読む式はどちらも入る側（400÷20 は 1.5 を超える）。</summary>
    [Theory]
    [InlineData(10, -0.039382)]
    [InlineData(20, 0.085714)]
    public void G11_増えて1人の稼ぎが薄まった商人は職を出る(double merchants, double exit) => Is(exit, MerchantExit(20, 400, 30, merchants: merchants), "商人の出", 1e-6);

    /// <summary>36 か月・荷 10・月の売りは前の荷の 0.8 倍（0 から数えて偶数の番号）と 1.6 倍（奇数）を交互・元手 5。食の必要 3 は返し残しの無い盤の対照。
    /// 必要 6（人数 2 倍）の行は形の限界を数で固定する：枠は同じ懐具合を前の式より 1 か月早く〈返し残し〉と数えるので、前の式（充足 0.380・荷 360・返し残し 0 か月）より少し悪い＝良くなった証しではない。
    /// 枠を〈返し残せば 0〉にすると 0.276・180、〈いつも上限なし〉にすると 0.426・360。手の数は scripts/instruments/c346mn/paper_mn.py。</summary>
    [Theory]
    [InlineData(3, 0.8380, 360.0, 0)]
    [InlineData(6, 0.3606, 335.0, 17)]
    public void G11_食の必要が2倍の商人は返し残しの月に返した額だけ荷を買う(double need, double fill, double load, int left)
    {
        var r = Months(Enumerable.Repeat(10.0, 36).ToArray(), Enumerable.Range(0, 36).Select(i => i % 2 == 1 ? 1.6 : 0.8).ToArray(), need);
        Is(fill, r.Fill, "36 か月の食の充足", 1e-3); Is(load, r.Load, "荷の計", 0.1); Assert.Equal(left, r.Left);
    }
}
