using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2307) c360mr：州と財ごとに〈在庫のうち商人の物の割合〉を持ち、国内の売り上げと造幣の買いの代金をその割合で商人へ渡す。
/// 期待は、量を 1 件ずつ足し引きする試験の中の帳（商人の量 mine）と手の数で、本体の割合の式から作らない。</summary>
[Collection("Instruments")]
public class MerchantReceiptTests
{
    private const int Y = Catalog.FurnitureId;
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static (Region R, Producer Maker, Pop Mer) Board(double wear)
    {
        var d = Catalog.Goods[Y];
        var good = new Good { Id = Y, Name = d.Name, Tier = d.Tier, BaseNeed = d.BaseNeed, RefPrice = 1.0, Elasticity = d.Elasticity, WearRatePerMonth = wear, NonTradeable = d.NonTradeable };
        var mk = new Market[Catalog.Goods.Length]; for (int i = 0; i < mk.Length; i++) mk[i] = new Market { Price = 1.0, TargetStock = 1 };
        var maker = new Producer { GoodId = Y, Productivity = 0.05, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 1, RentShare = default, Output = 5, IsRgo = true };
        var mer = new Pop { ClassId = 4, ClassName = "商人", IsUrban = true, Size = 10, Savings = new MoneyStock(1e5) };
        var r = new Region { Id = 0, Name = "盤", Goods = [good], Producers = [maker], Markets = mk, MerchantPopIndex = 2,
            Pops = [new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 1000, Savings = new MoneyStock(1e6) }, new Pop { ClassId = 3, ClassName = "資本家", IsUrban = true, Size = 20, Savings = new MoneyStock(1e6) }, mer] };
        return (r, maker, mer);
    }

    /// <summary>荷が着く・傷む・売れ残る・作らない・作り手が消える月を通し、商人の量を試験の帳で追う。商人の側と作り手の側を別々に比べ、和が売り上げになる事も見る。
    /// 荷の無い月に前の荷が売れても商人へ渡る（later）。同じ州で値段を月ごとに変え、売れ残りを作る。</summary>
    [Fact]
    public void 商人の受け取りは量の帳で追った持ち分どおりで和は売り上げ()
    {
        var (r, maker, mer) = Board(0.05); var c = new Coefficients { MerchantMargin = 0 }; var m = r.Markets[Y];
        double[] cargo = [0, 0, 40, 0, 0, 3, 700, 3, 0, 0, 150, 15, 0, 0]; double mine = 0; int mixed = 0, later = 0, idle = 0, gone = 0;
        var idler = new Producer { GoodId = Y, LaborPopIndex = 0, OwnerPopIndex = 1, IsRgo = true };
        for (int t = 0; t < cargo.Length * 3; t++)
        {
            double q = cargo[t % cargo.Length];
            if (t < 38) r.Producers[0] = t % 5 == 4 ? idler : maker; else r.Producers.Clear();
            if (q > 0) { m.ReceiveCargo(q); mine += q; }
            Assert.Equal(mine, m.MerchantShare.Value * m.Stock, 9);
            double before = m.Stock; EconomyStep.Run(r, c);
            if (before > 0) mine *= m.PrevStock / before;   // 傷みは持ち主を選ばない
            double made = m.LastProduced, pool = m.PrevStock + made, rev = m.LastSold * m.Price, h = pool > 0 ? mine / pool : 0, want = r.Producers.Count > 0 ? rev * h : rev;   // 作らなかった月も作り手の物は作り手へ・作り手が消えた月だけ全額
            mine = h * m.Stock;
            Assert.Equal(want, mer.EarnedPerMonth.Value, 9); if (r.Producers.Count > 0) Assert.Equal(rev - want, r.Producers[0].LastRevenue, 9);
            Assert.Equal(mine, m.MerchantShare.Value * m.Stock, 9);
            if (t < 2) Assert.True(rev > 0 && mer.EarnedPerMonth.Value == 0, $"t={t}：荷 0 の月に商人が受け取った {mer.EarnedPerMonth.Value}（売り上げ {rev}）");   // 割合 0 の側
            if (t == 2) Assert.True(rev > 0 && mer.EarnedPerMonth.Value > 0.1 * rev, $"割合 0 から戻れない：{mer.EarnedPerMonth.Value}（売り上げ {rev}）");   // 荷が着いた次の月から受け取る
            Assert.True(mine <= m.Stock * (1 + 1e-12), $"t={t}：商人の量 {mine} ＞ 在庫 {m.Stock}");
            if (!(rev > 0)) continue;
            if (made > 0 && q > 0) mixed++; if (made > 0 && q == 0 && want > 1e-6) later++; if (made <= 0 && r.Producers.Count > 0) idle++; if (r.Producers.Count == 0) gone++;
        }
        Assert.True(mixed >= 10 && later >= 5 && idle >= 3 && gone >= 2, $"対照の件数 {mixed}・{later}・{idle}・{gone}");
    }

    /// <summary>計器 cearn_s の右端の列：流通の取り分を 0 に置くと、商人の層の稼ぎは国内の売り上げの分けだけ＝2 か月の稼ぎの和が四半期の行に出る。</summary>
    [Fact]
    public void 計器の列は商人の層が売り上げから受けた額の四半期の和()
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_c360mr_" + Guid.NewGuid().ToString("N")); Instruments.Configure(dir, "*");
        try
        {
            var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
            var w = sim.Nations[0].World; Instruments.Begin(w); w.Coef.MerchantMargin = 0; double want = 0;
            var r = w.Regions.First(x => x.MerchantPop is { Size: > 1e-6 }); Instruments.CearnAccOf(r)!.Clear();
            foreach (var k in r.Markets) if (k.Stock > 0) k.ReceiveCargo(k.Stock);
            for (int t = 0; t < 2; t++) { EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w); want += r.MerchantPop!.EarnedPerMonth.Value; }
            Assert.True(want > 1, $"前提：荷が売れていない {want}");
            string nation = Instruments.NameOf(w); Instruments.Quarter(sim, 7UL, 0); Instruments.Close(sim);
            var lines = File.ReadAllLines(Directory.GetFiles(dir, "cearn_s*").Single()).Select(l => l.Split('\t')).ToArray();
            int ix = Array.IndexOf(lines[0], "merchantStockSalesPerQuarter"); var row = lines.Skip(1).Single(c => c[2] == nation && c[3] == r.Name);
            double got = double.Parse(row[ix], System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(Math.Abs(got - want) <= 1e-8 * want, $"列 {got:R}・商人の稼ぎ {want:R}");
        }
        finally { Instruments.Configure(null, null); try { Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>1 つも売れない月も、作った量は作り手の物として混ざる（買い手の貯蓄 0。商人の物 30 は動かず、割合だけが薄まる）。</summary>
    [Fact]
    public void 売り上げの無い月も作った量が混ざる()
    {
        var (r, maker, mer) = Board(0); var m = r.Markets[Y]; foreach (var p in r.Pops) p.SetSavings(0);
        m.ReceiveCargo(30); EconomyStep.Run(r, new Coefficients { MerchantMargin = 0 });
        Assert.True(m.LastProduced > 1 && m.LastSold == 0, $"前提が崩れた：作った量 {m.LastProduced}・売れた量 {m.LastSold}");
        Assert.Equal(30, m.MerchantShare.Value * m.Stock, 9); Assert.Equal(30 / (30 + m.LastProduced), m.MerchantShare.Value, 12);
    }

    /// <summary>量は今の欄から導けない：違う来歴の 2 つの市場が、2 か月目の終わりに（割合の他の）全ての欄で同じになり、商人の物は 15 と 5 で違う。</summary>
    [Fact]
    public void 持ち分は今の量から導けない()
    {
        static Market Run(double cargo, double made)
        {
            var m = new Market { Price = 1, TargetStock = 1 };
            void Month(double make, double sell) { m.PrevImport = m.LastImport; m.PrevExport = m.LastExport; m.PrevStock = m.Stock; m.LastImport = 0; m.LastProduced = make; m.LastSold = sell; m.MixOutput(); m.Stock = m.PrevStock + make - sell; }
            m.ReceiveCargo(cargo); Month(made, 0); Month(0, 20); return m;   // 荷と作った量の和は 40、1 か月目は売れない
        }
        var a = Run(30, 10); var b = Run(10, 30);
        foreach (var f in typeof(Market).GetFields(Any)) if (f.Name != nameof(Market.MerchantShare) && f.FieldType.IsValueType) Assert.Equal(f.GetValue(a), f.GetValue(b));
        Assert.Equal(20, a.Stock); Assert.Equal(15, a.MerchantShare.Value * a.Stock, 12); Assert.Equal(5, b.MerchantShare.Value * b.Stock, 12);
    }

    /// <summary>在庫を超えない事は式で成り立つ（削らない）：乱数の来歴でも割合は 0〜1 の外へ 1 ビットも出ない。</summary>
    [Fact]
    public void 割合は0から1の外へ出ない()
    {
        var rng = new Random(7); var m = new Market();
        for (int i = 0; i < 200000; i++)
        {
            if (rng.Next(2) == 0) m.ReceiveCargo(Math.Pow(10, rng.NextDouble() * 24 - 12)); else { m.PrevStock = m.Stock; m.LastProduced = rng.Next(3) == 0 ? 0 : Math.Pow(10, rng.NextDouble() * 24 - 12); m.MixOutput(); m.Stock = m.PrevStock + m.LastProduced; }
            m.Stock *= rng.Next(4) == 0 ? 0 : rng.NextDouble();
            Assert.True(m.MerchantShare.Value >= 0 && m.MerchantShare.Value <= 1, $"{i}：{m.MerchantShare.Value:R}");
        }
    }

    /// <summary>州と州の清算：買い手は着いた分だけ商人の物が増え（在庫 20 のうち 4 が商人の物 → 4＋荷）、作り手の物 16 は変わらない。売り手の割合は変わらない。</summary>
    [Fact]
    public void 清算で着いた荷は商人の物に加わり_売り手の割合は変わらない()
    {
        var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
        var c = sim.Coef; c.ClearingIdleSearchQuarters = 1; c.FreightRatePer10Mm = 0; c.PortFeeRate = 0; var all = new List<Region>();
        var gd = sim.Nations[0].World.Region.Goods.First(g => !g.IsColonial && !g.NonTradeable && g.Tier != GoodTier.Staple && !g.GrainChain && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, g.Id) < 0);
        double wp = sim.Market.Price[gd.Id];
        foreach (var n in sim.Nations) { n.World.Tariff = 0; n.World.ShipCapacity = 1e9; foreach (var r in n.World.Regions) { r.RailTrack = 1e9; all.Add(r); } }
        var seller = all.First(r => r.IsPort); var buyer = all.First(r => !ReferenceEquals(r, seller) && r.MerchantPop is { Size: > 1e-6 } && !sim.Nations.Any(n => n.World.Regions.Contains(r) && n.World.Regions.Contains(seller)));
        foreach (var r in all)
        {
            r.LastTradePotential = 0; r.LastTradeThrottle = 1;
            foreach (var m in r.Markets) { m.Stock = 0; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 0; m.LastExport = 0; m.LastImport = 0; m.PrevImport = 0; m.PrevExport = 0; m.LastShortage = 0; m.ClearFailLp = 0; m.ClearPartners = null; m.MerchantShare = default; }
            var g = r.Markets[gd.Id]; g.Price = ReferenceEquals(r, seller) ? 0.5 * wp : ReferenceEquals(r, buyer) ? 2.0 * wp : wp;
        }
        var s = seller.Markets[gd.Id]; s.Stock = s.PrevStock = 100; s.TargetStock = 10; s.LastProduced = 1e6; s.MerchantShare = new Share(0.3);
        var b = buyer.Markets[gd.Id]; b.Stock = b.PrevStock = 20; b.TargetStock = 500; b.LastDemand = 1e5; b.MerchantShare = new Share(0.2);
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        double q = b.LastImport; Assert.True(q > 1 && s.LastExport > 1, $"前提が崩れた：荷が動いていない（{q}）");
        Assert.Equal(4 + q, b.MerchantShare.Value * b.Stock, 9); Assert.Equal(16, b.Stock - b.MerchantShare.Value * b.Stock, 9);
        Assert.Equal(0.3, s.MerchantShare.Value); Assert.Equal(0.3 * (100 - s.LastExport), s.MerchantShare.Value * s.Stock, 9);
    }

    /// <summary>国庫の準備の金属を商人が買う：買った分だけ商人の物が増える（在庫 10 のうち 2 → 2＋買った量）。州が国を移っても持ち分は州の在庫と一緒に移る。セーブと読み込みで残る。</summary>
    [Fact]
    public void 準備の売り_州の移り_セーブで持ち分が保たれる()
    {
        var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
        var n = sim.Nations[0]; var r = n.World.Regions.First(x => x.GoodOf(Catalog.SilverId) is not null && x.MerchantPop is { Size: > 1e-6 }); var m = r.Markets[Catalog.SilverId];
        r.MerchantPop!.SetSavings(1e9); m.Price = 1; m.Stock = 10; m.LastImport = 0; m.MerchantShare = new Share(0.2);
        double sold = (double)typeof(Simulation).GetMethod("SellReserve", Any)!.Invoke(n, [r, Catalog.SilverId, 5.0, 1.0])!;
        Assert.Equal(5, sold, 9); Assert.Equal(7, m.MerchantShare.Value * m.Stock, 9);
        Territory.Rehome(r, Territory.Rehoming.Ceded); Assert.Equal(7, m.MerchantShare.Value * m.Stock, 9);
        using var ms = new MemoryStream(); SaveGame.Save(sim, ms); ms.Position = 0; var back = SaveGame.Load(ms);
        Assert.Equal(m.MerchantShare.Value, back.Nations[0].World.Regions.First(x => x.Name == r.Name).Markets[Catalog.SilverId].MerchantShare.Value);
    }

    /// <summary>保存の見張り：割合が範囲の外・商人の物が作った量で増えた・作り手の物が荷で増えた盤は、それぞれ止まる。正しい盤は止まらない。</summary>
    [Fact]
    public void 見張りは持ち分の壊れた盤を止める()
    {
        var w = new Simulation(NationConfig.France().ToScenario(1), new NullAgent()).World; var m = w.Region.Markets[Y]; var goods = new StockOwners(); var bounds = new NonNegativeBounds();
        foreach (var r in w.Regions) foreach (var k in r.Markets) k.PrevStock = k.Stock;   // 開幕の置きを閉じる
        void Put(double prev, double made, double import, double sold, double share) { m.PrevStock = prev; m.LastProduced = made; m.LastImport = import; m.LastSold = sold; m.LastExport = 0; m.Stock = prev + made + import - sold; m.MerchantShare = new Share(share); }
        Put(10, 10, 5, 4, 0.5); goods.Check(w); bounds.Check(w);
        Put(10, 10, 0, 0, 0.6); Assert.Contains("商人の在庫", Assert.Throws<InvariantViolationException>(() => goods.Check(w)).Message);   // 商人の物 12 ＞ 前の在庫 10
        Put(10, 0, 10, 0, 0.4); Assert.Contains("作り手の在庫", Assert.Throws<InvariantViolationException>(() => goods.Check(w)).Message);   // 作り手の物 12 ＞ 10
        foreach (double bad in new[] { -1e-9, 1 + 1e-9, double.NaN }) { Put(10, 0, 0, 0, bad); Assert.Contains("割合", Assert.Throws<InvariantViolationException>(() => bounds.Check(w)).Message); }
    }
}
