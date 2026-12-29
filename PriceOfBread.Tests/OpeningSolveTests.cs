using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1712) c210os 開幕の在庫と銀行の企業への貸しを、助走の最初の四半期の後に今の仕組みの式で解く（旗 OpeningStockCreditSolved）の機構の試験。
/// 期待値は試験が自分の式で書く（在庫＝TargetStockBuffer×前の月の需要・貸し＝min(準備×(乗数−1), 投資家の年の所得×年数)×信頼×意欲）＝エンジンの関数から作らない。
/// 盤面は試験の中で置く（全ての国の世界・助走 1 四半期・2 国の盤面）。旗は試験の中で置く。
/// </summary>
public class OpeningSolveTests
{
    private static MultiNationSim Warm(IReadOnlyList<NationConfig>? cfgs = null, Func<NationConfig, INationAgent>? agents = null)
    {
        var sim = new MultiNationSim(cfgs ?? WorldData.Nations(), 1789UL, agents ?? (_ => new UtilityAgent()));
        sim.WarmupEconomy(1);
        return sim;
    }

    private static readonly Lazy<MultiNationSim> On = new(() => SharedRunGuard.Register("OpeningSolveTests.On", Warm()));

    /// <summary>試験が自分で書く在庫の目標（MarketFlow の式の写しではなく、係数と需要から直に）。</summary>
    private static double StockTarget(Coefficients c, Market m) => c.TargetStockBuffer * m.LastDemand;

    /// <summary>助走の最後の四半期の後（助走 1 四半期では os の直後）に、海へ出る港の在る州の帆船（汽船の門が閉じた開幕に選ばれる船の財）の市場の在庫を、商船の注文で置き直す＝その市場か（海運の解きの市場か）。</summary>
    private static bool TeMarket(World w, Region r, int g) => g == Catalog.SailingShipId && double.IsFinite(Transport.SeaPortKm(r));

    /// <summary>商船の注文の州の重み＝os が置いた在庫＋造船所の〈能力×前の月の材料の届き〉。</summary>
    private static double Weight(World w, Region r) => StockTarget(w.Coef, r.Markets[Catalog.SailingShipId]) + r.Producers.Where(p => p.GoodId == Catalog.SailingShipId && Discovery.Gate(r, p) > 0).Sum(p => p.Capacity * p.LastInputFill);

    /// <summary>解いた後の在庫の期待：海運の解きの市場は、国の保ちの買い（OpeningTransportTests.KeepWantOf＝試験の自前の式）を重みの比で割った注文の覆い（重みが国じゅうで 0 なら投資家の居る港の州へ均等）・買いの無い国と他の市場は os の目標。</summary>
    private static double StockWant(World w, Region r, int g)
    {
        double os = StockTarget(w.Coef, r.Markets[g]), keep = TeMarket(w, r, g) ? OpeningTransportTests.KeepWantOf(w) : 0;
        if (!(keep > 0)) return os;
        var ports = w.Regions.Where(x => TeMarket(w, x, g)).ToArray(); double tot = ports.Sum(x => Weight(w, x));
        double share = tot > 0 ? Weight(w, r) / tot : r.InvestorPopIndex >= 0 ? 1.0 / ports.Count(x => x.InvestorPopIndex >= 0) : 0;
        return share > 0 ? w.Coef.TargetStockBuffer * keep * share : os;
    }

    /// <summary>試験が自分で書く貸しの目標。</summary>
    private static (double target, bool repayBinds) LoanTarget(World w)
    {
        var c = w.Coef; var bank = w.Bank!;
        double hoard = Math.Max(0, c.CurrencyHoldingRatio.Value * (1.0 + c.HoardPanicWeight * (1.0 - bank.Confidence)));
        double gold = Math.Max(0, w.BaseMoney.Value) * (1.0 - hoard);
        double reserve = gold * (c.CreditMultiplier - 1);
        double repay = double.PositiveInfinity;
        var home = w.Region;
        if (home.InvestorPopIndex >= 0 && home.InvestorPopIndex < home.Pops.Count)
            repay = 12.0 * Math.Max(0, home.Pops[home.InvestorPopIndex].LastEarnedPerMonth.Value) * c.CreditRepayableYears;
        double appetite = Math.Clamp(1.0 - c.InterestRateEffect * w.InterestRate, 0, 1);
        return (Math.Min(reserve, repay) * bank.Confidence * appetite, repay < reserve);
    }

    [Fact]
    public void T1_解いた後の全ての市場で在庫は需要の目標と同じ()
    {
        int markets = 0, positive = 0, nations = 0, te = 0, invRegions = 0;
        foreach (var n in On.Value.Nations)
        {
            var w = n.World; nations++;
            foreach (var r in w.Regions)
            {
                if (TeMarket(w, r, Catalog.SailingShipId)) invRegions++;
                for (int g = 0; g < r.Markets.Length; g++)
                {
                    var m = r.Markets[g];
                    double want = StockWant(w, r, g);
                    Assert.True(Math.Abs(m.Stock - want) <= 1e-9 * Math.Max(1.0, want), $"{w.Region.Name}/{r.Name}: 在庫 {m.Stock} ≠ 目標 {want}");
                    if (TeMarket(w, r, g)) { te++; Assert.True(Math.Abs(m.TargetStock - StockTarget(w.Coef, m)) <= 1e-9 * Math.Max(1.0, m.TargetStock), $"{w.Region.Name}/{r.Name}: 海運の解きの市場の目標は os の目標のまま"); }
                    else Assert.Equal(m.Stock, m.TargetStock);
                    markets++; if (want > 0) positive++;
                }
            }
        }
        Assert.True(nations >= 30 && markets > 10000, $"対照：調べた国 {nations}・市場 {markets} が少なすぎる");
        Assert.Equal(invRegions, te); Assert.True(te >= 100, $"対照：海運の解きの市場 {te} が少なすぎる");
        Assert.True(positive > markets / 10, $"対照：需要のある市場 {positive}/{markets} が少なすぎる（0 ばかりでは式を試せない）");
    }

    [Fact]
    public void T2_解いた貸しは信用の目標と同じで呼び直しても差が無い()
    {
        int checkedN = 0, repayBinds = 0, reserveBinds = 0;
        foreach (var n in On.Value.Nations)
        {
            var w = n.World;
            if (w.Bank is null) continue;
            var (want, rb) = LoanTarget(w);
            Assert.True(Math.Abs(w.Bank!.Loans.Value - want) <= 1e-9 * Math.Max(1.0, want), $"{w.Region.Name}: 貸し {w.Bank.Loans.Value} ≠ 目標 {want}");
            var t = Credit.TargetLoans(w, w.Coef, w.Bank, Credit.GoldOf(w, w.Coef, w.Bank), w.Bank.Confidence);
            Assert.True(Math.Abs(t.Target - w.Bank.Loans.Value) <= 1e-12 * Math.Max(1.0, t.Target), $"{w.Region.Name}: 呼び直した目標との差 {t.Target - w.Bank.Loans.Value}");   // 同じ盤面で目標を呼び直しても差が無い（月は進めない＝作りの上でほぼ自明・台帳の足し算の丸めだけ残る・1 か月後の釣り合いは門にしない）
            checkedN++; if (rb) repayBinds++; else reserveBinds++;
        }
        Assert.True(checkedN >= 20, $"対照：調べた国 {checkedN} が少なすぎる");
        // 開幕は返せる額の側が必ず縛る（準備×(乗数−1) は GDP の 36〜60 倍・返せる額は 0.2〜0.9 倍＝(1712) の事前登録の §0）＝準備の側は開幕の盤面では試せない（記録）
        Assert.True(repayBinds >= 20, $"対照：返せる額の側が縛る国 {repayBinds} が少なすぎる（準備の側 {reserveBinds}）");
    }

    [Fact]
    public void T3_解きの前後で貨幣と財の収支が閉じ貸しの差は貯蓄に同額()
    {
        // 拘束が効くのは貨幣の保存と〈貸しの差＝貯蓄の差〉だけ。財の側は構築の 200 と同じ外からの置きで、GoodsBalance の緑は解きが前在庫を同じだけ書き直すことによる＝証拠ではない（(1712) 反証役の指摘）
        var sim = Warm();
        int moved = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            foreach (var r in w.Regions) foreach (var m in r.Markets) { double d = 0.5 * m.Stock; m.Stock -= d; m.PrevStock -= d; }   // 解く前の盤面を手で作る（在庫を半分へ・前在庫も同じだけ）
            if (w.Bank is { } bk0) { List<Pop>? all0 = null; Credit.MoveLoans(w, bk0, -0.5 * bk0.Loans.Value, () => all0 ??= [.. w.Regions.SelectMany(r => r.Pops)]); }   // 貸しを半分へ（貯蓄へ同額）
            var mc = new MoneyConservation(w);
            new GoodsBalance().Check(w);
            double loans0 = w.Bank?.Loans.Value ?? 0;
            double sav0 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav0 += p.Savings.Value;
            n.SolveOpeningStockCredit();
            mc.Check(w);
            new GoodsBalance().Check(w);
            double loans1 = w.Bank?.Loans.Value ?? 0;
            double sav1 = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) sav1 += p.Savings.Value;
            double dl = loans1 - loans0, ds = sav1 - sav0;
            Assert.True(Math.Abs(dl - ds) <= 1e-7 * Math.Max(1.0, Math.Abs(dl)), $"{w.Region.Name}: 貸しの差 {dl} ≠ 貯蓄の差 {ds}");
            if (Math.Abs(dl) > 1e-6) moved++;
        }
        Assert.True(moved >= 20, $"対照：貸しが動いた国 {moved} が少なすぎる");
    }

    [Fact]
    public void T4_プレイヤーの国とAIの国で同じ式()
    {
        var all = WorldData.Nations();
        var two = new[] { all.First(x => x.Name == "フランス"), all.First(x => x.Name == "日本") };
        var made = new List<INationAgent>();
        var sim = Warm(two, cfg => { INationAgent a = cfg.Name == "フランス" ? new NullAgent() : new UtilityAgent(); made.Add(a); return a; });
        Assert.Equal(2, sim.Nations.Count);
        Assert.Single(made.OfType<NullAgent>());      // プレイヤー（NullAgent）の国が 1 つ
        Assert.Single(made.OfType<UtilityAgent>());   // AI の国が 1 つ
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            foreach (var r in w.Regions) for (int g = 0; g < r.Markets.Length; g++)
                Assert.True(Math.Abs(r.Markets[g].Stock - StockWant(w, r, g)) <= 1e-9 * Math.Max(1.0, r.Markets[g].Stock), $"{w.Region.Name}/{r.Name}");   // (1725) 海運の解きの市場は保ちの買い
            double want = LoanTarget(w).target;
            Assert.True(want > 0, $"{w.Region.Name}: 対照：目標が 0");
            Assert.True(Math.Abs(w.Bank!.Loans.Value - want) <= 1e-9 * want, $"{w.Region.Name}: 貸し {w.Bank.Loans.Value} ≠ 目標 {want}");
        }
    }

    private static double ArsenalMonthly(World w, Coefficients c, int good)
    {
        double man = 0;
        foreach (var r in w.Regions) { double keep = r.AdminFill; r.AdminFill = 1.0; man += Military.RegionManpower(r, c); r.AdminFill = keep; }
        int b = Array.IndexOf(c.MilitaryGoods, good);
        return c.MilitaryUpkeepScale * c.MaxSoldierFraction.Value * man * c.MilitaryRates[b];
    }

    [Fact]
    public void T5_首都の軍需の在庫は1か月の目標()
    {
        int above = 0, seen = 0;
        foreach (var cfg in WorldData.Nations())
        {
            var sc = cfg.ToScenario(29);
            var w = new Simulation(sc, new NullAgent()).World;
            if (w.Regions.Any(r => r.Tier == RegionTier.Colonial)) continue;   // 植民地の州は構築のあとで足される（備蓄の式が見た州は本国の州だけ）
            foreach (int g in new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId })
            {
                double monthly = ArsenalMonthly(w, w.Coef, g);
                double want = Math.Max(200.0, monthly);
                var m = w.Regions[0].Markets[g];
                Assert.Equal(want, m.Stock, 6);
                Assert.Equal(Math.Max(200.0, monthly), m.TargetStock, 6);
                if (want > 200.0 + 1e-9) above++;
                seen++;
            }
        }
        Assert.True(seen > 60, $"対照：調べた国×財 {seen} が少なすぎる");
        Assert.True(above >= 3, $"対照：式が床（200）を超える国×財 {above} が少なすぎる＝式の経路が試されていない");
    }

    [Fact]
    public void T6_構築で足した植民地の州も同じ式で解く()
    {
        int colonial = 0, positive = 0;
        foreach (var n in On.Value.Nations)
            foreach (var r in n.World.Regions)
            {
                if (r.Tier != RegionTier.Colonial) continue;
                colonial++;
                for (int g = 0; g < r.Markets.Length; g++)
                {
                    var m = r.Markets[g];
                    double want = StockWant(n.World, r, g);   // (1725) 海運の解きの市場は保ちの買い
                    Assert.True(Math.Abs(m.Stock - want) <= 1e-9 * Math.Max(1.0, want), $"{n.World.Region.Name}/{r.Name}: 在庫 {m.Stock} ≠ 目標 {want}");
                    if (want > 0) positive++;
                }
            }
        Assert.True(colonial >= 5 && positive > 0, $"対照：植民地の州 {colonial}・需要のある市場 {positive} が少なすぎる");
    }
}
