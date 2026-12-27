using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1513) 線 c167pt：役務（教育・医療）は階層の順（大衆 → 近代の上層 → その他）に在庫を埋め、家事奉仕だけは買いたい量に比例して配る。
/// ServiceEconomyTests は教育だけを不等号で読む＝医療の順・量・同じ盤面での家事奉仕の比例をここで固定する。
/// 盤面は試験の中で置く：財は試す役務の 1 つだけ・生産者なし（供給＝市場の在庫＝試験が直に決める）・POP は 3 階層を順位の逆の並びで置く。
/// 期待値は手の算術（エンジンの関数を呼ばない）：値段 4・基準の値段 1・弾力 0.5 ＝ 値段の係数 (1/4)^0.5＝0.5。買いたい量 D＝必要 N×0.5（貯蓄は厚く予算は拘束しない）。
/// 在庫 A＝D_下層＋D_中流÷2 を 1 回配る。優先配分なら Fill は 下層 0.5・中流 0.25・上流 0。比例なら 3 階層とも 買えた量÷D＝A÷(D の和)。
/// 突然変異（結果は measurements/m1513_20261202/mutation.txt）：μ1 順位のループを逆順 μ2 医療を優先配分の条件から外す μ3 家事奉仕を優先配分へ戻す。</summary>
public class ServicePriorityOrderTests
{
    private const double Price = 4.0, PriceFactor = 0.5;   // (基準の値段 1 ÷ 値段 4)^弾力 0.5
    private const double BaseNeed = 0.05;                  // 医療と家事奉仕の 1 人あたりの必要
    private const double EduPerChild = 0.3;                // 教育：試験が置く係数（学齢の子供 1 人あたり）

    private sealed record Board(Region Region, Market Market, Pop Mass, Pop Mid, Pop Top, double DMass, double DMid, double DTop, double Stock);

    private static int GoodId(string kind) => kind switch
    {
        "教育" => Catalog.EducationId,
        "医療" => Catalog.HealthcareId,
        _ => Catalog.DomesticServiceId,
    };

    /// <summary>必要 N の手の算術（配りの結果を読まない＝盤面に置いた入力だけ）。</summary>
    private static double Need(string kind, Pop p) => kind switch
    {
        "教育" => EduPerChild * p.AgeShareSpan(AgeSpan.School5To15) * p.Size,   // 学齢の割合は POP の年齢の表（盤面の入力）
        _ => BaseNeed * p.Size,
    };

    private static Board Run(string kind)
    {
        int gi = GoodId(kind);
        int n = Catalog.Goods.Length;
        var markets = new Market[n];
        for (int i = 0; i < n; i++) markets[i] = new Market { Price = 1.0, Stock = 0, TargetStock = 1 };
        var good = new Good { Id = gi, Name = kind, Tier = GoodTier.Service, BaseNeed = BaseNeed, RefPrice = 1.0, Elasticity = 0.5, WearRatePerMonth = 0.0, NonTradeable = true };
        // 並びは順位の逆（上流 → 中流 → 下層）＝リストの順に配る実装では通らない。
        var top  = new Pop { ClassId = 0, ClassName = "貴族", IsUrban = false, Size = 40, Closed = true, Literacy = 1.0 };
        var mid  = new Pop { ClassId = 4, ClassName = "技師", IsUrban = true, Size = 60, IsModernElite = true, Literacy = 0.8 };
        var mass = new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 100, Literacy = 0.5 };
        foreach (var p in new[] { top, mid, mass }) { p.SetSavings(1e9); p.EarnedPerMonth = new MoneyPerMonth(BaseNeed * p.Size * PriceFactor * Price); }   // (2242) 先月の稼ぎ＝家事奉仕を D だけ買う費用（λ＝1）。教育と医療は稼ぎを読まない
        var r = new Region { Id = 0, Name = "テスト", Goods = [good], Pops = [top, mid, mass], Producers = [], Markets = markets };
        double dMass = Need(kind, mass) * PriceFactor, dMid = Need(kind, mid) * PriceFactor, dTop = Need(kind, top) * PriceFactor;
        double stock = dMass + dMid / 2.0;
        markets[gi].Price = Price;
        markets[gi].Stock = stock;
        EconomyStep.Run(r, new Coefficients { EduPerChild = EduPerChild });
        return new Board(r, markets[gi], mass, mid, top, dMass, dMid, dTop, stock);
    }

    private static double Fill(string kind, Pop p) => kind switch { "教育" => p.EducationFill, "医療" => p.HealthFill, _ => throw new System.ArgumentException(kind) };

    [Theory]
    [InlineData("教育")]
    [InlineData("医療")]
    public void 役務は下層から順に在庫を埋める_下層は全量_中流は半分_上流は0(string kind)
    {
        var b = Run(kind);
        // 前提：3 階層とも欲しがっている・在庫は全員には足りない（上流の 0 が〈欲しがっていない〉の 0 でない事）。
        Assert.True(b.DMass > 0.1 && b.DMid > 0.1 && b.DTop > 0.1, $"前提が崩れた：買いたい量が立っていない（{b.DMass}・{b.DMid}・{b.DTop}）");
        Assert.True(b.Stock < b.DMass + b.DMid + b.DTop);
        // ① Fill＝買えた量÷必要：下層 D÷N＝0.5・中流はその半分・上流 0。
        Assert.Equal(0.5, Fill(kind, b.Mass), 9);
        Assert.Equal(0.25, Fill(kind, b.Mid), 9);
        Assert.Equal(0.0, Fill(kind, b.Top), 9);
        var bought = b.Market.PopBought;
        Assert.NotNull(bought);
        Assert.Equal(b.DMass, bought![b.Mass.ClassId], 9);
        Assert.Equal(b.DMid / 2.0, bought[b.Mid.ClassId], 9);
        Assert.Equal(0.0, bought[b.Top.ClassId], 9);
        // ② 売れた量＝在庫・支払いの和＝売上＝在庫×値段（生産者も商人も居ない盤面＝売上は POP の受け取りへ）。
        Assert.Equal(b.Stock, b.Market.LastSold, 9);
        Assert.Equal(0.0, b.Market.Stock, 9);
        Assert.Equal(b.Stock * Price, b.Region.Pops.Sum(p => p.PaidPerMonth.Value), 9);
        Assert.Equal(b.DMass * Price, b.Mass.PaidPerMonth.Value, 9);
        Assert.Equal(0.0, b.Top.PaidPerMonth.Value, 9);
        Assert.Equal(b.Stock * Price, b.Region.Pops.Sum(p => p.EarnedPerMonth.Value), 9);
    }

    [Fact]
    public void 家事奉仕は同じ盤面で買いたい量に比例して配る_3階層の割合が同じ()
    {
        var b = Run("家事奉仕");
        Assert.True(b.DMass > 0.1 && b.DMid > 0.1 && b.DTop > 0.1, $"前提が崩れた：買いたい量が立っていない（{b.DMass}・{b.DMid}・{b.DTop}）");
        double share = b.Stock / (b.DMass + b.DMid + b.DTop);   // 手の算術：(2.5＋0.75)÷(2.5＋1.5＋1.0)＝0.65
        Assert.Equal(0.65, share, 12);
        var bought = b.Market.PopBought;
        Assert.NotNull(bought);
        // ③ 3 階層の 買えた量÷買いたい量 が同じ（優先配分なら 1・0.5・0）。
        Assert.Equal(share, bought![b.Mass.ClassId] / b.DMass, 9);
        Assert.Equal(share, bought[b.Mid.ClassId] / b.DMid, 9);
        Assert.Equal(share, bought[b.Top.ClassId] / b.DTop, 9);
        Assert.Equal(b.Stock, b.Market.LastSold, 9);
        Assert.Equal(b.Stock * Price, b.Region.Pops.Sum(p => p.PaidPerMonth.Value), 9);
    }

    // ---- (2332) 必要量が 0 の層（事前登録 measurements/m2332_20261227_prereg_nn.txt の F）

    /// <summary>在庫が全員の買いたい量の 2 倍＝配給が最後の順位まで届く盤。<paramref name="extra"/>＝必要量 0 の層（教育＝学齢の子の居ない兵士・医療＝人の居ない貴族）を並びの頭に置く。</summary>
    private static (Region R, Market M, Pop Extra, Pop[] Others) Ample(string kind, bool extra)
    {
        int gi = GoodId(kind), n = Catalog.Goods.Length;
        var markets = new Market[n];
        for (int i = 0; i < n; i++) markets[i] = new Market { Price = 1.0, Stock = 0, TargetStock = 1 };
        var good = new Good { Id = gi, Name = kind, Tier = GoodTier.Service, BaseNeed = BaseNeed, RefPrice = 1.0, Elasticity = 0.5, WearRatePerMonth = 0.0, NonTradeable = true };
        var none = kind == "教育"
            ? new Pop { ClassId = 5, ClassName = "兵士", IsSoldier = true, Size = 30, Literacy = 0.3, SchoolingConvStock = 0.15, Ages = Pop.SoldierAges() }
            : new Pop { ClassId = 1, ClassName = "地主", Size = 0, Closed = true };
        var top  = new Pop { ClassId = 0, ClassName = "貴族", IsUrban = false, Size = 40, Closed = true, Literacy = 1.0 };
        var mid  = new Pop { ClassId = 4, ClassName = "技師", IsUrban = true, Size = 60, IsModernElite = true, Literacy = 0.8 };
        var mass = new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 100, Literacy = 0.5 };
        Pop[] rest = [top, mid, mass];
        foreach (var p in rest) p.SetSavings(1e9);
        none.SetSavings(1e9);
        var r = new Region { Id = 0, Name = "テスト", Goods = [good], Pops = extra ? [none, .. rest] : [.. rest], Producers = [], Markets = markets };
        markets[gi].Price = Price;
        markets[gi].Stock = 2 * rest.Sum(p => Need(kind, p) * PriceFactor);
        EconomyStep.Run(r, new Coefficients { EduPerChild = EduPerChild });
        return (r, markets[gi], none, rest);
    }

    [Theory]
    [InlineData("教育")]
    [InlineData("医療")]
    public void F_必要の無い層は配給が最後まで届いても充足0で_識字も上がらない(string kind)
    {
        var (r, m, none, rest) = Ample(kind, extra: true);
        Assert.Equal(0.0, Need(kind, none));                                   // 前提：必要量 0
        Assert.True(m.Stock > 1, $"前提：配った後に在庫が残る（{m.Stock}）");
        Assert.True(Fill(kind, rest[0]) > 0, "前提：最後の順位まで届いた");
        Assert.Equal(0.0, Fill(kind, none));
        Assert.Equal(0.0, none.PaidPerMonth.Value); Assert.Equal(0.0, m.PopBought![none.ClassId]);
        if (kind != "教育") return;
        var w = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()).World;
        w.EducationLaw = EducationLaw.Public; w.Regions.Clear(); w.Regions.Add(r);
        TechEducation.GrowLiteracy(w, w.Coef);
        Assert.Equal(0.3, none.Literacy); Assert.Equal(0.15, none.SchoolingConvStock, 12);
        Assert.True(rest[0].Literacy < 1.0 && rest[2].Literacy != 0.5, "前提：識字の歩が回った");
    }

    [Theory]
    [InlineData("教育")]
    [InlineData("医療")]
    public void F0_対照_必要の在る層の充足と払いと売れた量は_必要の無い層が居ても同じビット(string kind)
    {
        var a = Ample(kind, extra: true); var b = Ample(kind, extra: false);
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(0.5, Fill(kind, a.Others[i]), 12);
            Assert.Equal(Fill(kind, b.Others[i]), Fill(kind, a.Others[i]));
            Assert.Equal(b.Others[i].PaidPerMonth.Value, a.Others[i].PaidPerMonth.Value);
            Assert.Equal(b.M.PopBought![b.Others[i].ClassId], a.M.PopBought![a.Others[i].ClassId]);
        }
        Assert.Equal(b.M.LastSold, a.M.LastSold); Assert.Equal(b.M.Stock, a.M.Stock);
        Assert.Equal(a.Others.Sum(p => Need(kind, p)) * PriceFactor, a.M.LastSold, 9);
    }
}
