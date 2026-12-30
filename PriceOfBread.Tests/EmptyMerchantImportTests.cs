using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>商人が 0 人の州の輸入（(2318)・設計 root1226_emptymerch.md の線 1・〈AI の推奨・確認待ち〉）：荷の代金は州の人の居る層が人数の比で、自分の〈貯蓄−借り〉まで手形で払い、残った借りは相続する人が継ぐ。
/// 盤＝ジェノヴァとトスカーナ・動く財は 1 つ・売り手の州 1 つと買い手の州 1 つ。金の単位は〈商人が 1 人居る州の最初の荷の代金＝10〉。期待は手の数で、エンジンの関数から作らない。直接税の無い盤＝返しの頭で残す次の税は 0（税を残す側は MerchantBillTests の〈次の税も〉の 2 本と BillBackTaxTests）。
/// 清算は Market.Step・売り上げの渡しは EmptyPopEstate.PassIncome と Pop.SettleMonth・相続は EmptyPopEstate.Step を通す。</summary>
[Collection("Instruments")]
public class EmptyMerchantImportTests
{
    private const int Peasant = PopClass.Peasant, Worker = PopClass.Worker, Artisan = PopClass.Artisan, Soldier = -1, Merchant = -2;

    private sealed class Board
    {
        public readonly MultiNationSim Sim = new([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
        public readonly List<Region> All = [];
        public readonly Region Seller, Buyer;
        public readonly World SellerWorld, BuyerWorld;
        public readonly Good G;
        public readonly double Unit;
        private readonly double _wp;

        public Board(bool costs = false)
        {
            var c = Sim.Coef; c.ClearingIdleSearchQuarters = 1;
            if (!costs) { c.FreightRatePer10Mm = 0; c.PortFeeRate = 0; }
            G = Sim.Nations[0].World.Region.Goods.First(g => !g.IsColonial && !g.NonTradeable && g.Tier != GoodTier.Staple && !g.GrainChain
                && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, g.Id) < 0);
            _wp = Sim.Market.Price[G.Id];
            foreach (var n in Sim.Nations) { MerchantBillTests.NoTax(n.World); n.World.Tariff = costs ? 0.2 : 0; n.World.ShipCapacity = 1e9; foreach (var r in n.World.Regions) { r.RailTrack = 1e9; All.Add(r); } }
            Sim.Coef.ShipCrewPerLoad = 0;   // 船の賃金は見ない盤（10 億の船腹の乗組は雇えず、運賃の配りが国ごとに偏る）
            Seller = All.First(r => r.IsPort && Has(r));
            SellerWorld = Sim.Nations.First(n => n.World.Regions.Contains(Seller)).World;
            Buyer = All.First(r => !SellerWorld.Regions.Contains(r) && Has(r));   // 国をまたぐ取引
            BuyerWorld = Sim.Nations.First(n => n.World.Regions.Contains(Buyer)).World;
            foreach (var r in All) foreach (var p in r.Pops) { p.Debt = default; p.SetSavings(0); }
            foreach (var n in Sim.Nations) n.World.Bank!.HouseholdLoans = default;
            Put(Buyer, (Merchant, 1, 0, 0), (Peasant, 1, 0, 0));
            Unit = 1; Clear(10); Unit = P(Merchant).Debt.Value / 10;
            Assert.True(Unit > 1e-6, "前提が崩れた：最初の荷が動いていない");
            Put(Buyer);
        }

        private static bool Has(Region r) => r.MerchantPop is not null && new[] { Peasant, Worker, Artisan, Soldier }.All(k => Find(r, k) is not null);
        private static Pop? Find(Region r, int k) => k == Merchant ? r.MerchantPop : r.Pops.FirstOrDefault(p => k == Soldier ? p.IsSoldier : p.ClassId == k && !p.IsSoldier);
        public Pop P(int k) => Find(Buyer, k)!;
        public double S(int k) => P(k).Savings.Value / Unit;
        public double D(int k) => P(k).Debt.Value / Unit;
        public double E(int k) => P(k).EarnedPerMonth.Value / Unit;

        /// <summary>州の層を全部空にしてから、名指しの層だけ（人数・貯蓄・借り）を置く。銀行の家計の与信も借りの和へ合わせる。</summary>
        public void Put(Region r, params (int Class, double Size, double Savings, double Debt)[] set)
        {
            foreach (var p in r.Pops) { p.Size = 0; p.Debt = default; p.SetSavings(0); p.EarnedPerMonth = default; p.PaidPerMonth = default; p.BondHoldings = default; }
            foreach (var x in set) { var p = Find(r, x.Class)!; p.Size = x.Size; p.SetSavings(x.Savings * Unit); p.Debt = new MoneyStock(x.Debt * Unit); }
            foreach (var n in Sim.Nations) n.World.Bank!.HouseholdLoans = new MoneyStock(n.World.Regions.Sum(q => q.Pops.Sum(p => p.Debt.Value)));
        }

        /// <summary>欲しい荷 <paramref name="load"/>（単位）で 1 回清算し、買い手の州の人の〈貯蓄−借り〉の減り＝荷の代金を返す（空の層も数える）。</summary>
        public double Clear(double load)
        {
            foreach (var r in All)
            {
                r.LastTradePotential = 0; r.LastTradeThrottle = 1;
                foreach (var m in r.Markets) { m.Stock = 0; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 0; m.LastExport = 0; m.LastImport = 0; m.PrevImport = 0; m.PrevExport = 0; m.LastShortage = 0; m.ClearFailLp = 0; m.ClearPartners = null; m.MerchantShare = default; }
                var g = r.Markets[G.Id];
                g.Price = ReferenceEquals(r, Seller) ? 0.5 * _wp : ReferenceEquals(r, Buyer) ? 2.0 * _wp : _wp;
                if (ReferenceEquals(r, Seller)) { g.Stock = 0.5 * load + 10; g.TargetStock = 10; g.LastProduced = 1e6; }
                if (ReferenceEquals(r, Buyer)) { g.TargetStock = 50; g.LastDemand = 1e5; }
            }
            double net0 = Net(Buyer);
            Sim.Market.Step(Sim.Nations, Sim.Coef, firstClearingOfQuarter: true);
            return (net0 - Net(Buyer)) / Unit;
        }
        private static double Net(Region r) => r.Pops.Sum(p => (p.Savings - p.Debt).Value);

        /// <summary>荷が <paramref name="x"/> で売れた月：本体と同じく商人の層の欄に立ち、決済の前に人の居る層へ渡り、貯蓄へ入る。</summary>
        public void Sell(double x)
        {
            foreach (var p in Buyer.Pops) { p.EarnedPerMonth = default; p.PaidPerMonth = default; }
            P(Merchant).EarnedPerMonth = new MoneyPerMonth(x * Unit);
            EmptyPopEstate.PassIncome(BuyerWorld, Buyer, null, null);
            foreach (var p in Buyer.Pops) p.SettleMonth();
        }

        public double Loans => Sim.Nations.Sum(n => n.World.Bank!.HouseholdLoans.Value);
        public double Debts => All.Sum(r => r.Pops.Sum(p => p.Debt.Value));
    }

    private static void Is(double want, double got, string what, double tol = 1e-6)
        => Assert.True(Math.Abs(want - got) <= tol, $"{what}：手の数 {want}・実際 {got}");
    private static double Left(Region r) => r.Pops.Where(p => !(p.Size > 1e-12)).Sum(p => Math.Abs(p.Savings.Value) + Math.Abs(p.Debt.Value));

    [Fact]
    public void A_荷の代金は人の居る層が人数の比で手形で払い_売り手は全額を受け取る()
    {
        var b = new Board(); b.Put(b.Buyer, (Peasant, 30, 90, 0), (Artisan, 10, 30, 0));
        double sel0 = b.SellerWorld.Regions.Sum(r => r.Pops.Sum(p => p.Savings.Value));
        Is(20, b.Clear(20), "荷の代金");
        Is(90, b.S(Peasant), "農民の貯蓄（翌月まで残る）"); Is(30, b.S(Artisan), "職人の貯蓄");
        Is(15, b.D(Peasant), "農民の借り"); Is(5, b.D(Artisan), "職人の借り"); Is(0, b.D(Merchant), "空の商人の借り");
        Is(20, (b.SellerWorld.Regions.Sum(r => r.Pops.Sum(p => p.Savings.Value)) - sel0) / b.Unit, "売り手の国の受け取り");
    }

    [Fact]
    public void B_荷が売れた月は返した代金が稼ぎから引かれ_次の荷も同じだけ買える()
    {
        var b = new Board(); b.Put(b.Buyer, (Peasant, 30, 90, 0), (Artisan, 10, 30, 0));
        b.Clear(20); b.Sell(28);
        Is(20, b.Clear(20), "次の荷");
        Is(96, b.S(Peasant), "農民の貯蓄（90＋21−15）"); Is(32, b.S(Artisan), "職人の貯蓄（30＋7−5）");
        Is(6, b.E(Peasant), "農民の手取り"); Is(2, b.E(Artisan), "職人の手取り");
    }

    [Fact]
    public void C_荷は州の人の貯蓄から借りを引いた和まで()
    {
        var b = new Board(); b.Put(b.Buyer, (Peasant, 30, 90, 0), (Artisan, 10, 30, 0));
        Is(120, b.Clear(500), "荷の代金", 1e-4); Is(90, b.D(Peasant), "農民の借り", 1e-4); Is(30, b.D(Artisan), "職人の借り", 1e-4);
    }

    [Fact]
    public void D_返し残した層はほかの層の貯蓄で買い足さず_返し切った層だけが次の荷を引く()
    {
        Board New() { var b = new Board(); b.Put(b.Buyer, (Peasant, 20, 6, 15), (Artisan, 10, 30, 5)); return b; }
        var a = New(); Is(4, a.Clear(4), "荷 4");
        Is(9, a.D(Peasant), "農民の借り（6 を返した残り）"); Is(0, a.S(Peasant), "農民の貯蓄"); Is(4, a.D(Artisan), "職人の借り（返し切った後の荷）"); Is(25, a.S(Artisan), "職人の貯蓄");
        var z = New(); Is(25, z.Clear(500), "荷の上限＝職人の貯蓄 25 だけ"); Is(9, z.D(Peasant), "農民の借り"); Is(25, z.D(Artisan), "職人の借り");
    }

    [Fact]
    public void D2_ごく小さい貧しい層が居ても州の荷は止まらない()
    {
        var b = new Board(); b.Put(b.Buyer, (Peasant, 1000, 600, 0), (Worker, 0.001, 0, 0));
        Is(6, b.Clear(6), "1 か月目"); Is(6, b.Clear(6), "2 か月目"); Is(0, b.D(Worker), "工場労働者の借り", 0); Is(594, b.S(Peasant), "農民の貯蓄（1 回だけ返した）", 1e-4);
    }

    [Fact]
    public void D3_払えない層の分は払える層が人数の比で持つ()
    {
        var b = new Board(); b.Put(b.Buyer, (Peasant, 1000, 0, 0), (Soldier, 10, 300, 0));
        Is(6, b.Clear(6), "荷"); Is(0, b.D(Peasant), "農民の借り", 0); Is(6, b.D(Soldier), "兵士の借り");
        var c = new Board(); c.Put(c.Buyer, (Peasant, 30, 3, 0), (Soldier, 10, 200, 0), (Artisan, 5, 200, 0));
        Is(18, c.Clear(18), "荷"); Is(3, c.D(Peasant), "農民は 3 まで"); Is(10, c.D(Soldier), "残り 15 を人数の比で"); Is(5, c.D(Artisan), "残り 15 を人数の比で");
    }

    [Fact]
    public void E_商人が死ぬと残った借りは人の居る層が人数の比で継ぎ_銀行の与信は変わらない()
    {
        var b = new Board(); b.Put(b.Buyer, (Merchant, 0, 12, 60), (Peasant, 30, 0, 0), (Artisan, 10, 0, 0));
        b.Clear(0); Is(48, b.D(Merchant), "清算の頭で 12 を返した残り"); Is(48, b.Loans / b.Unit, "家計の与信");
        EmptyPopEstate.Step(b.BuyerWorld);
        Is(0, b.D(Merchant), "空の商人の借り", 0); Is(36, b.D(Peasant), "農民が継ぐ"); Is(12, b.D(Artisan), "職人が継ぐ"); Is(48, b.Loans / b.Unit, "家計の与信（動かない）"); Is(b.Debts / b.Unit, b.Loans / b.Unit, "借りの和");
        // 貯蓄も国債も無く借りだけが在る州でも継ぐ。誰も居ない州は動かさない
        b.Put(b.Buyer, (Merchant, 0, 0, 7), (Soldier, 2, 0, 0)); EmptyPopEstate.Step(b.BuyerWorld); Is(7, b.D(Soldier), "兵士が継ぐ");
        b.Put(b.Buyer, (Merchant, 0, 0, 7)); EmptyPopEstate.Step(b.BuyerWorld); Is(7, b.D(Merchant), "誰も居ない州");
    }

    /// <summary>全ての層の借りが貯蓄を超えて荷が 0 になった州が、稼ぎで借りを返した分だけ荷を取り戻す（錠にならない）。</summary>
    [Fact]
    public void L_全ての層の借りが貯蓄を超えた州も_稼いで返せば荷が戻る()
    {
        var b = new Board(); b.Put(b.Buyer, (Peasant, 30, 3, 15), (Artisan, 10, 1, 5));
        void After(double load, double pS, double pD, double aS, double aD, string when)
        {
            Is(load, b.Clear(20), when + "：荷", 1e-4); Is(pS, b.S(Peasant), when + "：農民の貯蓄", 1e-4); Is(pD, b.D(Peasant), when + "：農民の借り", 1e-4);
            Is(aS, b.S(Artisan), when + "：職人の貯蓄", 1e-4); Is(aD, b.D(Artisan), when + "：職人の借り", 1e-4); Is(b.Debts / b.Unit, b.Loans / b.Unit, when + "：家計の与信＝借りの和");
        }
        After(0, 0, 12, 0, 4, "1 か月目（貯蓄の全部を返しても借りが残る）");
        b.Sell(8); After(0, 0, 6, 0, 2, "2 か月目（稼ぎ 6 と 2 では返し切れない）");
        b.Sell(16); After(8, 6, 6, 2, 2, "3 か月目（返した後の余り 6 と 2 の分だけ戻る）");
        b.Sell(28); After(20, 21, 15, 7, 5, "4 か月目（余り 28 の内＝欲しい荷 20 の全部）");
    }

    [Fact]
    public void F_商人が千分の1人の州と0人の州へ入る荷は同じ()
    {
        double[] Months(double merchants)
        {
            var b = new Board(); b.Put(b.Buyer, (Merchant, merchants, 0, 0), (Peasant, 30, 90, 0), (Artisan, 10, 30, 0));
            var got = new double[4]; for (int i = 0; i < 4; i++) { got[i] = b.Clear(10); b.Sell(14); }
            return got;
        }
        foreach (var x in Months(0.001).Zip(Months(0))) { Is(10, x.First, "商人の居る州の荷"); Is(10, x.Second, "商人の居ない州の荷"); }
    }

    [Fact]
    public void F2_誰も居ない州は荷を引かない()
    {
        var b = new Board(); b.Put(b.Buyer);
        Is(0, b.Clear(10), "荷", 0); Assert.Equal(0.0, b.Buyer.Markets[b.G.Id].LastImport); Assert.Equal(0.0, Left(b.Buyer));
    }

    [Fact]
    public void G_助走の間も空の商人へ手形を貸さない()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new UtilityAgent());
        int seen = 0; double lent = 0, toEmpty = 0;   // 助走の四半期の末ごとに見る（助走の終わりは開幕の値へ置き直す）
        sim.StartWarmup(() =>
        {
            foreach (var r in sim.Nations.SelectMany(n => n.World.Regions))
                if (r.MerchantPop is { } m && !(m.Size > 1e-12)) { seen++; toEmpty += m.Debt.Value; lent += r.Pops.Sum(p => p.Debt.Value); }
        }, quartersOverride: 6);   // 荷が動き始めるのは 3 四半期目
        Assert.True(seen > 0, "前提が崩れた：商人が 0 人の州が無い"); Assert.True(lent > 0, $"前提が崩れた：商人の居ない州で荷が動いていない（{seen} 回見た）");
        Assert.Equal(0.0, toEmpty);
    }

    /// <summary>売り手の州の商人が 0 人・動く財の作り手も居ない＝代金の全部が州の人へ人数の比で入る盤。口銭（輸出の代金の一部を商人へ先に渡す）と、負の関税の輸出の補助（国庫から）が空の商人に落ちない。</summary>
    [Theory]
    [InlineData(0.0, 0.0, false)]
    [InlineData(0.5, 0.0, false)]
    [InlineData(0.5, -0.2, false)]
    [InlineData(0.4, 0.0, true)]
    public void I_輸出の口銭と負の関税の補助は空の商人でなく州の人が人数の比で受け取る(double commission, double tariff, bool maker)
    {
        var b = new Board(); b.Sim.Coef.MerchantTradeMargin = new Share(commission);
        foreach (var r in b.SellerWorld.Regions) b.Put(r);
        b.Put(b.Seller, (Peasant, 30, 0, 0), (Artisan, 10, 0, 0)); b.Put(b.Buyer, (Merchant, 1, 0, 0));
        b.Seller.Producers.RemoveAll(s => s.GoodId == b.G.Id); int hand = b.Seller.Pops.FindIndex(p => p.ClassId == Peasant);
        if (maker) b.Seller.Producers.Add(new Producer { GoodId = b.G.Id, LaborPopIndex = hand, OwnerPopIndex = hand, IsRgo = true, Output = 1, LastInputFill = 1, Scale = 1 });   // 代金から口銭を引いた残りは、作り手の働き手で持ち主の農民へ
        b.SellerWorld.Tariff = tariff; b.SellerWorld.SetTreasuryRaw(1e6 * b.Unit); double t0 = b.SellerWorld.Treasury.Value;
        b.Clear(10); double sub = (t0 - b.SellerWorld.Treasury.Value) / b.Unit;
        Assert.True(tariff < 0 ? sub > 0.1 : sub == 0, $"前提が崩れた：補助 {sub}");
        Assert.Equal(0.0, Left(b.Seller));
        if (maker) { Is(6 + 4 * 0.75, b.Seller.Pops[hand].Savings.Value / b.Unit, "農民＝代金 6 と口銭の 3/4", 1e-5); Is(1, b.Seller.Pops.Sum(p => p.ClassId == Artisan ? p.Savings.Value : 0) / b.Unit, "職人＝口銭の 1/4", 1e-5); return; }
        foreach (var p in b.Seller.Pops) { Is((10 + sub) * p.Size / 40, p.Savings.Value / b.Unit, p.ClassName + "の貯蓄", 1e-5); Is(10 * p.Size / 40, p.EarnedPerMonth.Value / b.Unit, p.ClassName + "の稼ぎの欄（補助は立たない）", 1e-5); }
    }

    /// <summary>関税・運賃・港の料金の掛かる荷：商人が居ても居なくても、国庫と売り手の受け取りは同じ・世界のお金の和（貯蓄＋国庫−借り、共通の通貨）は動かず・家計の与信＝借りの和。</summary>
    [Fact]
    public void J_商人が居なくても関税と代金は全額払われ_お金と借りの和は変わらない()
    {
        (double Seller, double[] Treasury) Run(params (int, double, double, double)[] set)
        {
            var b = new Board(costs: true); b.Put(b.Buyer, set);
            double World() => b.Sim.Nations.Sum(n => n.World.FxRate * (n.World.Treasury.Value + n.World.Regions.Sum(r => r.Pops.Sum(p => (p.Savings - p.Debt).Value))));
            double Sell() => b.Seller.Pops.Where(p => !ReferenceEquals(p, b.Seller.MerchantPop)).Sum(p => p.Savings.Value) / b.Unit;   // 商人は船賃も受けるので除く
            double w0 = World(), s0 = Sell(); var t0 = b.Sim.Nations.Select(n => n.World.Treasury.Value).ToArray();
            b.Clear(20);
            Is(w0 / b.Unit, World() / b.Unit, "世界のお金の和"); Is(b.Debts / b.Unit, b.Loans / b.Unit, "家計の与信＝借りの和"); Assert.True(b.Debts > b.Unit, "前提が崩れた：荷が動いていない");
            if (!(b.P(Merchant).Size > 0)) Assert.Equal(0.0, Left(b.Buyer));
            return (Sell() - s0, b.Sim.Nations.Select((n, i) => (n.World.Treasury.Value - t0[i]) / b.Unit).ToArray());
        }
        var one = Run((Merchant, 1, 0, 0), (Peasant, 30, 90, 0), (Artisan, 10, 30, 0)); var none = Run((Peasant, 30, 90, 0), (Artisan, 10, 30, 0));
        Assert.True(one.Treasury.Max() > 0.1, "前提が崩れた：関税が入っていない"); Is(one.Seller, none.Seller, "売り手の受け取り");
        for (int i = 0; i < one.Treasury.Length; i++) Is(one.Treasury[i], none.Treasury[i], $"国庫 {i}");
    }

    /// <summary>商人の全員が破産した州は、商人 0 人の州と同じに扱う：次の荷は州の人の〈貯蓄−借り〉90 まで（欲しい荷 500）＝枠は上限なしへ跳ばず、消えた借りを誰も 2 度払わない。
    /// 突然変異：枠を〈商人の添字が在る州は借り 0 なら上限なし〉へ戻す→赤・破産で借りを消さない（州の人が継ぐ）→赤。</summary>
    [Fact]
    public void L_商人の全員が破産した州の次の荷は州の人の貯蓄から借りを引いた和まで()
    {
        var b = new Board(); b.Put(b.Buyer, (Merchant, 5, 0, 30), (Worker, 10, 0, 0), (Peasant, 30, 90, 0));
        var rich = b.BuyerWorld.Regions.First(r => r.InvestorPopIndex >= 0 && !ReferenceEquals(r, b.Buyer)); var cap = rich.Pops[rich.InvestorPopIndex]; cap.Size = 1; cap.SetSavings(1000 * b.Unit);
        foreach (var m in b.Buyer.Markets) m.MerchantShare = default;   // 店に商人の荷が無い＝借りの全部が覆えない
        Meritocracy.EndUncoveredBills(b.BuyerWorld);
        Assert.Equal(0.0, b.P(Merchant).Size); Is(0, b.D(Merchant), "破産した商人の借り"); Is(15, b.P(Worker).Size, "工場労働者"); Is(970, cap.Savings.Value / b.Unit, "資本家の貯蓄（借り 30 を持つ）"); Is(0, b.Loans / b.Unit, "家計の与信");
        EmptyPopEstate.Step(b.BuyerWorld);
        Is(90, b.Clear(500), "次の荷", 1e-4); Is(90, b.D(Peasant), "農民の借り", 1e-4); Is(0, b.D(Worker), "貯蓄の無い工場労働者の借り", 1e-4); Is(0, b.D(Merchant), "空の商人の借り");
        Is(b.Debts / b.Unit, b.Loans / b.Unit, "家計の与信＝借りの和"); Is(970, cap.Savings.Value / b.Unit, "資本家は 2 度払わない");
    }

    /// <summary>商人 0 人の州に商人が入っても、前の荷の借りは引き受けた人が 1 度だけ返し、入った商人は次の荷だけを負う。突然変異：商人が居ても州の人も次の荷を負う→赤。</summary>
    [Fact]
    public void M_商人が入った後も前の荷は引き受けた人が1度だけ返す()
    {
        var b = new Board(); b.Put(b.Buyer, (Worker, 10, 0, 0), (Peasant, 30, 90, 0));
        Is(20, b.Clear(20), "州の人の荷"); Is(20, b.D(Peasant), "農民の借り");
        Pop.Blend(b.P(Worker), b.P(Merchant), 1);
        Is(5, b.Clear(5), "入った商人の荷");
        Is(0, b.D(Peasant), "農民の借り（返した）"); Is(70, b.S(Peasant), "農民の貯蓄 90−20"); Is(5, b.D(Merchant), "商人の借り"); Is(0, b.S(Merchant), "商人の貯蓄");
        Is(b.Debts / b.Unit, b.Loans / b.Unit, "家計の与信＝借りの和");
    }

    /// <summary>計器 cearn_s の末尾 3 列：商人の居ない州の清算の数・枠を使い切った数・返した後の借りが州の貯蓄の半分を超えた数。人の居る商人の州と、誰も居ない州は数えない。</summary>
    [Fact]
    public void K_計器の数え()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_emptymerch_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var b = new Board(); foreach (var n in b.Sim.Nations) Instruments.Begin(n.World);
            var a = Instruments.CearnAccOf(b.Buyer)!;
            (int, int, int, int) Count(double load, params (int, double, double, double)[] set) { b.Put(b.Buyer, set); a.Clear(); b.Clear(load); Instruments.CearnImportFoldInto(a); return (a.NoMerch, a.NoMerchSpent, a.NoMerchDebt, a.BillBlocked); }
            Assert.Equal((1, 0, 0, 0), Count(20, (Peasant, 30, 90, 0)));
            Assert.Equal((1, 1, 0, 0), Count(500, (Peasant, 30, 90, 0)));
            Assert.Equal((1, 1, 1, 0), Count(20, (Peasant, 30, 1, 9)));          // 1 を返して 8 が残る・枠 0
            Assert.Equal((1, 0, 0, 0), Count(4, (Peasant, 20, 6, 15), (Artisan, 10, 30, 5)));   // 残り 9 ＜ 貯蓄 25 の半分 12.5
            Assert.Equal((1, 0, 1, 0), Count(4, (Peasant, 20, 6, 15), (Artisan, 10, 30, 14)));   // 残り 9 は貯蓄 16 の半分 8 を超える（全部は超えない）
            Assert.Equal((1, 0, 0, 0), Count(80, (Peasant, 30, 90, 0)));   // 枠 90 の 89%＝使い切りでない
            Assert.Equal((1, 1, 0, 0), Count(89.5, (Peasant, 30, 90, 0)));   // 枠の 99.4%＝使い切り
            Assert.Equal((0, 0, 0, 1), Count(20, (Merchant, 1, 1, 9)));
            Assert.Equal((0, 0, 0, 0), Count(20));
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
