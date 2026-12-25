using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(2287) 人の居ない層にお金が残らない事を、手置きの盤で見る（世界を回す番人 ConservationTests.人の居ない層にお金と借りが残らない の、軌道に依らない相棒）。
/// 事前登録 measurements/m2287_20261226_prereg_em.txt。盤は州 2 つ。1 つ目の州に階級を 1 層ずつ置き、階級を 1 つずつ人数 0 にして月の経済（EconomyStep.Run）と相続の段（EmptyPopEstate.Step）を通す。
/// 期待の数は下の表（値段・必要・人数・割合）から手で組む＝エンジンの関数を呼ばない。突然変異の表は measurements/m2287_20261226/mutation.txt。</summary>
public class EmptyPopBoardTests(ITestOutputHelper output)
{
    private const double Dust = 1e-9;        // 按分の引き算の端数
    private const double EmptyLine = 1e-12;  // これ以下の人数は人の居ない層（EmptyPopEstate と同じ線）
    private const double Margin = 0.25;      // 流通のマージン（盤の係数）

    // ───────── 盤 ─────────

    private const int Noble = 0, Peasant = 1, Worker = 2, Capitalist = 3, Engineer = 4, Soldier = 5, Clergy = 6, Teacher = 7, Bureaucrat = 8, Doctor = 9, Merchant = 10, Artisan = 11, Servant = 12, Criminal = 13;
    private static readonly (string Name, double Size, double Savings)[] Classes =
    [
        ("貴族", 2, 4096), ("農民", 256, 65536), ("労働者", 128, 32768), ("資本家", 4, 8192), ("技師", 8, 4096), ("兵士", 16, 4096), ("聖職者", 4, 2048),
        ("教師", 8, 2048), ("官僚", 8, 2048), ("医者", 4, 2048), ("商人", 16, 8192), ("職人", 32, 8192), ("使用人", 16, 4096), ("犯罪者", 8, 2048),
    ];

    /// <summary>作り手の表：財・値段・1 人の必要・働き手・持ち主・地代の割合・補助の率。働き手 −1＝作り手の居ない舶来の財（売上は商人へ）。</summary>
    private static readonly (int Good, double Price, double Need, int Labor, int Owner, double Rent, double Subsidy)[] Makers =
    [
        (Catalog.TimberId,       2, 0.5,   Peasant,    Noble,      0.5,  0),      // 産地＝地代は下の持ち分で 4 つの層へ
        (Catalog.ClothingId,     4, 0.25,  Worker,     Capitalist, 0.5,  0.25),   // 工場（国庫が補助する）
        (Catalog.FurnitureId,    8, 0.125, Artisan,    Artisan,    0.25, 0),
        (Catalog.WatchId,        4, 0.125, Engineer,   Engineer,   0,    0),
        (Catalog.BookId,         2, 0.125, Teacher,    Teacher,    0,    0),
        (Catalog.PaperId,        2, 0.25,  Bureaucrat, Bureaucrat, 0,    0),
        (Catalog.SoapId,         1, 0.25,  Doctor,     Doctor,     0,    0),
        (Catalog.LeatherGoodsId, 1, 0.5,   Servant,    Servant,    0,    0),
        (Catalog.PorcelainId,    2, 0.25,  -1,         -1,         0,    0),
    ];
    private static readonly double[] LandShares = [0.5, 0.25, 0.125, 0.125];                 // 持ち主・聖職者・働き手・投資家
    private static readonly int[] LandShareClass = [Noble, Clergy, Peasant, Capitalist];
    private const int LossGood = Catalog.LumberId, LossInput = Catalog.LeatherId;             // 売れない財を作り、仕入れの代金だけが出る作り手
    private const double LossInputPrice = 8;

    private sealed record Hand(World W, Region Home, Region Far);

    private static Region NewRegion(int id, List<Pop> pops) => new()
    {
        Id = id, Name = "盤" + id, Pops = pops, SlotsPlaced = true,
        Discovered = [.. Enumerable.Repeat(true, Catalog.Discoveries.Length)],
        Markets = [.. Catalog.Goods.Select(_ => new Market { Price = 1.0, TargetStock = 1 })],
    };

    /// <summary>手置きの国。<paramref name="empty"/> の層だけ人数 0（貯蓄は残す）。<paramref name="lossStock"/>＞0 なら、資本家が仕入れの代金だけを払う作り手も持つ（赤字＝8×lossStock）。</summary>
    private static Hand Build(int empty, double lossStock = 0)
    {
        var pops = new List<Pop>();
        for (int c = 0; c < Classes.Length; c++)
            pops.Add(new Pop { ClassId = c, ClassName = Classes[c].Name, IsUrban = c != Peasant, Size = c == empty ? 0 : Classes[c].Size, Savings = new MoneyStock(Classes[c].Savings) });
        var home = NewRegion(0, pops);
        home.InvestorPopIndex = Capitalist; home.ClergyPopIndex = Clergy; home.MerchantPopIndex = Merchant; home.ArtisanPopIndex = Artisan;
        foreach (var g in Makers)
        {
            home.Goods.Add(new Good { Id = g.Good, Name = Catalog.Goods[g.Good].Name, Tier = GoodTier.Daily, BaseNeed = g.Need, RefPrice = g.Price, Elasticity = 0 });
            if (g.Labor < 0) continue;
            home.Producers.Add(new Producer
            {
                GoodId = g.Good, Productivity = 1, LaborPopIndex = g.Labor, OwnerPopIndex = g.Owner, RentShare = new Share(g.Rent), SubsidyRate = new Share(g.Subsidy),
                IsRgo = g.Good == Catalog.TimberId, LandShares = g.Good == Catalog.TimberId ? [.. LandShares] : null, RecipeName = "手置き",
            });
        }
        if (lossStock > 0)
        {
            home.Goods.Add(new Good { Id = LossInput, Name = "革", Tier = GoodTier.Intermediate, RefPrice = LossInputPrice });
            home.Goods.Add(new Good { Id = LossGood, Name = "製材", Tier = GoodTier.Intermediate, RefPrice = 1 });
            home.Producers.Add(new Producer { GoodId = LossGood, Productivity = 1, LaborPopIndex = Worker, OwnerPopIndex = Capitalist, RentShare = new Share(0.5), Inputs = [new Input(LossInput, 1)], RecipeName = "手置き" });
        }
        var far = NewRegion(1, [new Pop { ClassId = Noble, ClassName = "貴族", Size = 0, Savings = new MoneyStock(40) },
                                new Pop { ClassId = Peasant, ClassName = "農民", Size = 30, Savings = new MoneyStock(300) },
                                new Pop { ClassId = Worker, ClassName = "労働者", Size = 10, Savings = new MoneyStock(100) }]);
        var w = new World([home, far], new Coefficients { MerchantMargin = Margin }) { Bank = new Bank(), LaborUnion = LaborUnionLaw.Illegal };
        var b = new Hand(w, home, far);
        SetMonth(b, lossStock);
        return b;
    }

    /// <summary>月の頭の市場と作り手を手で置き直す（値段は表の値・在庫は余るほど＝売れる量は 1 人の必要×人の居る層の人数）。</summary>
    private static void SetMonth(Hand b, double lossStock)
    {
        foreach (var g in Makers) { b.Home.Markets[g.Good].Price = g.Price; b.Home.Markets[g.Good].Stock = 1e6; b.Home.Markets[g.Good].TargetStock = 1e6; }
        foreach (var p in b.Home.Producers) { p.Output = 1e5; p.LastInputFill = 1; p.Scale = 1; p.Bankrupt = false; }
        b.Home.Markets[LossInput].Price = LossInputPrice; b.Home.Markets[LossInput].Stock = lossStock;
        b.Home.Markets[LossGood].Price = 1e3;
    }

    /// <summary>1 か月＝月の経済と相続の段（相続は国の全ての州）。</summary>
    private static void Month(Hand b)
    {
        EconomyStep.Run(b.Home, b.W.Coef, 1.0, b.W.Bank, b.W);
        EmptyPopEstate.Step(b.W);
    }

    // ───────── 手の数 ─────────

    /// <summary>1 か月に各階級へ立つ稼ぎ（表から手で組む）と、国庫の補助。</summary>
    private static (double[] Due, double Subsidy) DueByHand(int empty, double lossStock = 0)
    {
        double heads = Classes.Where((_, c) => c != empty).Sum(c => c.Size), subsidy = 0;
        var due = new double[Classes.Length];
        foreach (var g in Makers)
        {
            double sales = g.Price * g.Need * heads;
            due[Merchant] += sales * Margin;
            if (g.Labor < 0) { due[Merchant] += sales; continue; }
            subsidy += sales * g.Subsidy;
            double added = sales * (1 + g.Subsidy), rent = added * g.Rent;
            due[g.Labor] += added - rent;
            if (g.Good == Catalog.TimberId) for (int k = 0; k < 4; k++) due[LandShareClass[k]] += rent * LandShares[k];
            else due[g.Owner] += rent;
        }
        due[Capitalist] -= LossInputPrice * lossStock;   // 仕入れの代金（売上 0 の作り手の赤字）は持ち主が負い
        due[Merchant] += LossInputPrice * lossStock;     // 作り手の居ない財の売上として商人へ
        return (due, subsidy);
    }

    private static double SpendPerHead() => Makers.Sum(g => g.Price * g.Need * (1 + Margin));

    private static void Near(double want, double got, string what)
        => Assert.True(Math.Abs(want - got) <= 1e-9 * Math.Max(1, Math.Abs(want)), $"{what}：手の数 {want:R}・盤 {got:R}");

    // ───────── 見張りの目 ─────────

    private static readonly Type[] MoneyTypes = [typeof(MoneyStock), typeof(MoneyPerMonth), typeof(MoneyPerYear)];
    private static readonly (FieldInfo F, bool Flow)[] MoneyFields =
        [.. typeof(Pop).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Select(f => (F: f, T: Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType)).Where(x => MoneyTypes.Contains(x.T)).Select(x => (x.F, x.T != typeof(MoneyStock)))];

    /// <summary>人の居る州の、人の居ない層に残る物の一覧。月の欄は、前に見た時も空だった層（<paramref name="before"/>）だけで見る（空いた月の稼ぎは正しい）。</summary>
    private static List<(string Field, Pop P, double V)> Left(World w, HashSet<Pop> before)
    {
        var left = new List<(string, Pop, double)>();
        foreach (var r in w.Regions)
        {
            if (!(r.Pops.Where(p => p.Size > EmptyLine).Sum(p => p.Size) > 1e-9)) continue;
            foreach (var p in r.Pops)
            {
                if (p.Size > EmptyLine) continue;
                foreach (var (f, flow) in MoneyFields)
                {
                    if (flow && !before.Contains(p)) continue;
                    UnitValues.TryToDouble(f.GetValue(p), out double v);
                    if (!(Math.Abs(v) <= Dust)) left.Add((f.Name, p, v));
                }
            }
        }
        return left;
    }

    /// <summary>試験が自分で並べるお金の欄（型の名で拾う＝見張りの一覧とは別の道）。</summary>
    private static List<FieldInfo> FieldsByTypeName()
        => [.. typeof(Pop).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(f => f.FieldType.ToString().Contains("SimCore.Money"))];

    private static object Money(FieldInfo f, double v) => Activator.CreateInstance(Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType, v)!;

    private static World Watched(double emptySize, double restSize)
        => new([NewRegion(0, [.. Classes.Select((c, i) => new Pop { ClassId = i, ClassName = c.Name, Size = i == 0 ? emptySize : restSize })])], new Coefficients());

    [Fact]
    public void A1_全てのお金の欄と全ての階級の残りを1つずつ必ず見つける()
    {
        var fields = FieldsByTypeName();
        foreach (var must in new[] { "_savings", nameof(Pop.Debt), nameof(Pop.BondHoldings), nameof(Pop.EarnedPerMonth), nameof(Pop.LastEarnedPerMonth), nameof(Pop.LandRentPerMonth), nameof(Pop.PaidPerMonth) })
            Assert.Contains(fields, f => f.Name == must);
        var w = Watched(10, 10);
        var pops = w.Regions[0].Pops;
        foreach (var p in pops)
        {
            p.Size = 0;
            Assert.Empty(Left(w, [p]));   // 対照＝空なだけでは当たらない
            foreach (var f in fields)
                foreach (double v in new[] { 1.0, -1.0, 2e-9, double.NaN })
                {
                    f.SetValue(p, Money(f, v));
                    var hit = Left(w, [p]);
                    Assert.True(hit.Count == 1 && hit[0].Field == f.Name && ReferenceEquals(hit[0].P, p), $"{p.ClassName} の {f.Name} に置いた {v} を見つけない（{hit.Count} 件）");
                    f.SetValue(p, Money(f, 0));
                }
            p.Size = 10;
        }
    }

    [Fact]
    public void A2_人の居る層と端数と誰も居ない州は当たらない()
    {
        var fields = FieldsByTypeName();
        List<(string, Pop, double)> Look(double size, double rest, double v, bool emptyBefore = true)
        {
            var w = Watched(size, rest);
            var p = w.Regions[0].Pops[0];
            foreach (var f in fields) f.SetValue(p, Money(f, v));
            return Left(w, emptyBefore ? [p] : []);
        }
        Assert.Equal(fields.Count, Look(0, 10, 5).Count);        // 対照＝空の層は全ての欄が当たる
        Assert.Equal(fields.Count, Look(1e-12, 10, 5).Count);    // 線の上は空の層
        Assert.Empty(Look(2e-12, 10, 5));                        // 線を超えた層は人の居る層
        Assert.Empty(Look(0.5, 10, 5));
        Assert.Empty(Look(0, 10, 1e-9));                         // 按分の端数
        Assert.Empty(Look(0, 0, 5));                             // 受け取る人の居ない州
        Assert.Equal(3, Look(0, 10, 5, emptyBefore: false).Count);   // 空いたばかりの層は在庫（貯蓄・借り・国債）だけ
    }

    // ───────── 行き先 ─────────

    /// <summary>空の層へ立った稼ぎと地代と、残っていた蓄えは、相続の段の後に同じ州の人の居る層の貯蓄へ手の数どおり入る。
    /// 人の居る層ごとの〈自分の分〉（蓄え＋自分の稼ぎ−払い）を手で引いた残りは、どの層でも負でなく、和が空の層の分に等しい＝途中の道（相続か、払う側の振り替えか）には依らない。</summary>
    [Fact]
    public void B1_空の層の稼ぎと蓄えは同じ州の人へ手の数どおり入る()
    {
        for (int x = 0; x < Classes.Length; x++)
        {
            var b = Build(x);
            var (due, _) = DueByHand(x);
            Assert.True(due[x] > 0 || x is Soldier or Criminal, $"前提：{Classes[x].Name}に稼ぎが立たない盤");
            Month(b);
            double extra = 0;
            for (int c = 0; c < Classes.Length; c++)
            {
                double s = b.Home.Pops[c].Savings.Value;
                if (c == x) { Assert.True(Math.Abs(s) <= Dust, $"空の{Classes[c].Name}に貯蓄 {s:R} が残る"); continue; }
                double own = Classes[c].Savings + due[c] - Classes[c].Size * SpendPerHead();
                Assert.True(s >= own - 1e-6, $"{Classes[x].Name}が空の盤で、{Classes[c].Name}が自分の分 {own:R} より少ない {s:R}");
                extra += s - own;
            }
            Near(Classes[x].Savings + due[x], extra, $"空の{Classes[x].Name}の分が人の居る層へ入った和");
            Near(0, b.Far.Pops[0].Savings.Value, "隣の州の空の層");   // 隣の州の遺産 40 は隣の州の中だけ
            Near(440, b.Far.Pops[1].Savings.Value + b.Far.Pops[2].Savings.Value, "隣の州の人の居る層の貯蓄");
        }
    }

    /// <summary>黒字の作り手と赤字の作り手を持つ層が空の時は、差し引きの分が人の居る層へ入る（赤字の分だけ少なく）。
    /// 差し引きが負の盤の行き先はここでは見ない（相続の段は正の貯蓄だけを動かす＝和だけを C で見る）。</summary>
    [Fact]
    public void B2_空の持ち主の赤字は同じ月の稼ぎから引かれて残りが人へ入る()
    {
        const double lossStock = 4;   // 赤字 8×4＝32
        var b = Build(Capitalist, lossStock);
        var (due, _) = DueByHand(Capitalist, lossStock);
        Assert.True(due[Capitalist] > 0, "前提：差し引きは黒字");
        Near(32, DueByHand(Capitalist).Due[Capitalist] - due[Capitalist], "前提：赤字の大きさ");
        Month(b);
        Near(0, b.Home.Pops[Capitalist].Savings.Value, "空の資本家の貯蓄");
        double own = 0, got = 0;
        for (int c = 0; c < Classes.Length; c++) if (c != Capitalist) { own += Classes[c].Savings + due[c] - Classes[c].Size * SpendPerHead(); got += b.Home.Pops[c].Savings.Value; }
        Near(Classes[Capitalist].Savings + due[Capitalist], got - own, "空の資本家の分");
    }

    /// <summary>相続の配りは人数の比。1 人に満たない層（0.5 人）も人の居る層＝自分の貯蓄を出さず、取り分を受ける。</summary>
    [Fact]
    public void B3_相続の配りは人数の比()
    {
        var r = NewRegion(0, [new Pop { ClassName = "空", Size = 0, Savings = new MoneyStock(512) },
                              new Pop { ClassName = "甲", Size = 0.5, Savings = new MoneyStock(64) },
                              new Pop { ClassName = "乙", Size = 31.5, Savings = new MoneyStock(7) },
                              new Pop { ClassName = "丙", Size = 96, Savings = new MoneyStock(0) }]);
        EmptyPopEstate.Step(new World([r], new Coefficients()));
        double[] want = [0, 64 + 2, 7 + 126, 384];   // 512÷128 人＝1 人 4
        for (int i = 0; i < 4; i++) Near(want[i], r.Pops[i].Savings.Value, r.Pops[i].ClassName);
    }

    // ───────── 和 ─────────

    /// <summary>人の貯蓄の和は、国庫が払った補助の分だけ増え、ほかには湧かず消えない（3 か月・全ての階級・赤字の作り手の有り無し・差し引きが負の盤も）。借りも立たない。</summary>
    [Fact]
    public void C1_人の貯蓄と国庫の和は手の数どおりで湧かず消えない()
    {
        double start = Classes.Sum(c => c.Savings);
        foreach (double lossStock in new[] { 0.0, 4.0, 2048.0 })
            for (int x = 0; x < Classes.Length; x++)
            {
                if (lossStock > 4 && x != Capitalist) continue;   // 赤字 16384＝資本家の蓄えと稼ぎの和より大きい。人の居る資本家なら貯蓄が負で買えず売上が手の数を外れる＝空の持ち主の盤だけで見る
                var b = Build(x, lossStock);
                double subsidy = DueByHand(x, lossStock).Subsidy;
                Assert.True(subsidy > 0, "前提：国庫が動く盤");
                for (int m = 1; m <= 3; m++)
                {
                    SetMonth(b, lossStock);
                    Month(b);
                    string at = $"{Classes[x].Name}が空・仕入れ {lossStock}・{m} か月目";
                    Near(0, b.Home.Markets[LossInput].Stock, at + "の前提：仕入れは売り切れる（赤字は手の数）");
                    Near(start + m * subsidy, b.Home.Pops.Sum(p => p.Savings.Value), at + "の貯蓄の和");
                    Near(subsidy, b.Home.StateSpent.Sum(), at + "の国庫の払い（その月の欄）");
                    Near(0, b.Home.Pops.Sum(p => p.Debt.Value) + b.W.Bank!.HouseholdLoans.Value, at + "の借り");
                }
                if (x == Capitalist) output.WriteLine($"仕入れ {lossStock}：空の資本家の貯蓄 {b.Home.Pops[x].Savings.Value:G8}");
            }
    }

    // ───────── 種類 ─────────

    /// <summary>空の層に残る欄の種類は、起票の在る月の欄（稼ぎ・先月の稼ぎ・地代＝0 の 327・0 の 328・0 の 358）の内。残らなくなっても緑（残りが 0 である事は払う側を直す線の試験が持つ）。
    /// 資本家の工業の地代（IndustrialRentPerMonth）だけは主張しない：起票が無いが、着手前の木でこの盤に残る（EconomyStep が工場の地代を人の居ない投資家へも記す）＝払う側を直す線へ渡した。</summary>
    [Fact]
    public void D1_空の層に残る欄の種類は起票の在る月の欄の内()
    {
        string[] known = [nameof(Pop.EarnedPerMonth), nameof(Pop.LastEarnedPerMonth), nameof(Pop.LandRentPerMonth)];
        for (int x = 0; x < Classes.Length; x++)
        {
            var b = Build(x);
            HashSet<Pop> before = [];
            for (int m = 1; m <= 4; m++)
            {
                SetMonth(b, 0);
                Month(b);
                var left = Left(b.W, before);
                output.WriteLine($"{Classes[x].Name} {m}: " + string.Join("・", left.Select(l => $"{l.P.ClassName}/{l.Field} {l.V:G6}")));
                left.RemoveAll(l => l.Field == nameof(Pop.IndustrialRentPerMonth) && ReferenceEquals(l.P, b.Home.Pops[Capitalist]));   // 主張しない 1 つ（上の注）
                Assert.All(left, l => Assert.True(known.Contains(l.Field), $"{m} か月目：空の{l.P.ClassName}に起票の無い種類 {l.Field} {l.V:G6} が残る"));
                before = [.. b.W.Regions.SelectMany(r => r.Pops).Where(p => !(p.Size > EmptyLine))];
            }
            Assert.Contains(b.Home.Pops[x], before);   // 対照＝その階級を空の層として見ている
        }
    }
}
