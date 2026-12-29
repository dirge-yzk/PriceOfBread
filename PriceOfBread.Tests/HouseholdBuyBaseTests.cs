using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>家計の買いの分母（B4・B184）。
/// 石鹸の充足＝家計に届いた量（層ごとに必要まで）÷家計の必要。値段と予算で縮んだ後の注文に対する率ではない。
/// 授業の注文＝必要の量×値段の因子（1 まで）。必要の量は学齢の子が全員通う授業の量＝安くてもそれを超えて買わない。取り置きも同じ因子を読む。
/// 盤は試験の中で置く：1 州・参照の値段 1・在庫は厚い。期待は手の算術で書く。</summary>
public class HouseholdBuyBaseTests
{
    private const int Soap = Catalog.SoapId, Cloth = Catalog.ClothingId, Edu = Catalog.EducationId, Health = Catalog.HealthcareId;

    private static Good G(int id, double need, double elasticity) => new()
    {
        Id = id, Name = Catalog.Goods[id].Name, Tier = Catalog.Goods[id].Tier, BaseNeed = need, RefPrice = 1.0, Elasticity = elasticity, WearRatePerMonth = 0, NonTradeable = Catalog.Goods[id].NonTradeable,
    };

    private static Pop P(int cls, double size, double savings) => new() { ClassId = cls, ClassName = "層" + cls, IsUrban = false, Size = size, Savings = new MoneyStock(savings) };

    private static Region Board(Good[] goods, params Pop[] pops)
    {
        var mk = new Market[Catalog.Goods.Length];
        for (int i = 0; i < mk.Length; i++) mk[i] = new Market { Price = 1.0, Stock = 1e9, TargetStock = 1 };
        return new Region { Id = 0, Name = "盤", Discovered = Enumerable.Repeat(true, 4096).ToArray(), Goods = [.. goods], Pops = [.. pops], Producers = [], Markets = mk };
    }

    /// <summary>財 <paramref name="input"/> を <paramref name="made"/> の投入にする（農民の層を 1 つ足す）。</summary>
    private static void AddProducer(Region r, int made, int input, double qty)
    {
        r.Pops = [.. r.Pops, P(PopClass.Peasant, 1, 1e6)];
        int k = r.Pops.Count - 1;
        // 盤の州は全ての発見を知る＝昔の診療は退いて何も買わないので、医療の作り手は〈消毒の診療〉
        r.Producers = [new Producer { GoodId = made, RecipeName = made == Health ? "消毒の診療" : "", Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = k, OwnerPopIndex = k, RentShare = default, Output = 1, Scale = 1, Inputs = [new Input(input, qty)] }];
    }

    private static void Near(double want, double got, string what) => Assert.True(Math.Abs(want - got) <= 1e-9 * Math.Max(1, Math.Abs(want)), $"{what}：手の数 {want}・実際 {got}");

    // ---------------- 石鹸

    [Fact]
    public void 予算で必要の1割しか買えない石鹸の充足は1割()
    {
        var r = Board([G(Soap, 0.08, 0.6)], P(PopClass.Noble, 100, 0.8));   // 必要 8・手元 0.8・値段 1
        EconomyStep.Run(r, new Coefficients());
        Near(0.8, r.Markets[Soap].PopBought![PopClass.Noble], "買った量（盤の前提）");
        Near(0.1, r.SoapFill, "石鹸の充足");
    }

    [Fact]
    public void 値段が高くて買い控えた分も充足に数えない()
    {
        var r = Board([G(Soap, 0.08, 0.6)], P(PopClass.Noble, 100, 1e6));
        r.Markets[Soap].Price = 8;
        EconomyStep.Run(r, new Coefficients());
        Near(Math.Pow(8, -0.6), r.SoapFill, "値段が参照の 8 倍");   // 0.287
    }

    [Fact]
    public void 富む層の買い過ぎは買えない層の足りなさを埋めない()
    {
        var r = Board([G(Soap, 0.08, 0.6)], P(PopClass.Noble, 100, 1e6), P(PopClass.Worker, 300, 0));   // 必要 8 と 24・労働者は無一文
        r.Markets[Soap].Price = 1.0 / 8;
        EconomyStep.Run(r, new Coefficients());
        Assert.True(r.Markets[Soap].PopBought![PopClass.Noble] > 8 * 1.5, "前提が崩れた：富む層が必要を超えて買っていない");
        Near(0.25, r.SoapFill, "石鹸の充足");
    }

    [Fact]
    public void 棚が足りない月は届いた分だけ()
    {
        var r = Board([G(Soap, 0.08, 0.6)], P(PopClass.Noble, 100, 1e6));
        r.Markets[Soap].Stock = 2;
        EconomyStep.Run(r, new Coefficients());
        Near(0.25, r.SoapFill, "必要 8 に在庫 2");
        var full = Board([G(Soap, 0.08, 0.6)], P(PopClass.Noble, 100, 1e6));   // 同じ盤で在庫だけ厚い＝全員が買える
        EconomyStep.Run(full, new Coefficients());
        Near(1.0, full.SoapFill, "全員が必要を買えた月");
    }

    /// <summary>家計の必要が 0 で、作り手の投入だけが石鹸を買う月（盤の中だけの作り手＝今の財の表に石鹸を買う作り手は無い）。衣料を先に清算する＝層の作業欄には衣料の必要が残っている。</summary>
    [Fact]
    public void 家計の必要が0の月は0で前の財の値を読まない()
    {
        var r = Board([G(Cloth, 0.4, 0.6), G(Soap, 0, 0.6), G(Health, 0, 0.8)], P(PopClass.Noble, 100, 1e6));
        r.SoapFill = 0.7; r.Markets[Soap].Price = 2;
        AddProducer(r, Health, Soap, 0.05);
        EconomyStep.Run(r, new Coefficients());
        Assert.True(r.Markets[Cloth].LastSold > 0, "前提が崩れた：衣料が売れていない");
        Assert.True(r.Markets[Soap].LastSold > 0, "前提が崩れた：作り手が石鹸を買っていない");
        Assert.Equal(0.0, r.SoapFill);
    }

    // ---------------- ほかの財（値段の因子は前と同じ：日用品は 2.5 まで・医療は 1.4 まで・高い側に下の留めは無い）

    [Theory]
    [InlineData(Soap, 0.08, 0.6, 0.125, 2.5)]                 // 8^0.6＝3.48 → 2.5
    [InlineData(Soap, 0.08, 0.6, 0.9, 1.065257239460203)]       // 0.9^−0.6
    [InlineData(Health, 0.05, 0.8, 0.125, 1.4)]               // 8^0.8＝5.28 → 1.4
    [InlineData(Health, 0.05, 0.8, 0.9, 1.08794262484553)]    // 0.9^−0.8
    [InlineData(Health, 0.05, 0.8, 2.0, 0.574349177498517)]   // 2^−0.8
    public void ほかの財の因子は変わらない(int good, double perHead, double elasticity, double price, double factor)
    {
        var r = Board([G(good, perHead, elasticity)], P(PopClass.Noble, 1000, 1e6));
        r.Markets[good].Price = price;
        EconomyStep.Run(r, new Coefficients());
        Near(perHead * 1000 * factor, r.Markets[good].LastDemand, "注文");
    }

    // ---------------- 授業

    private static double EduNeed(Pop p, Coefficients c) => c.EduPerChild * p.AgeShareSpan(AgeSpan.School5To15) * p.Size;

    [Theory]
    [InlineData(0.125, 1.0)]      // 参照の 8 分の 1（留めが 1.4 なら 1.4 倍を注文する）
    [InlineData(0.9, 1.0)]        // 少し安い（弾力 0.8 で 1.088 倍を注文していた）
    [InlineData(1.0, 1.0)]
    [InlineData(2.0, 0.574349177498517)]   // 2^−0.8＝高い側は前と同じだけ減る
    public void 授業の注文は全員が通う量まで(double price, double factor)
    {
        var c = new Coefficients(); var p = P(PopClass.Noble, 1000, 1e6);
        var r = Board([G(Edu, 0.06, 0.8)], p);
        r.Markets[Edu].Price = price;
        double need = EduNeed(p, c);
        Assert.True(need > 1, "前提が崩れた：学齢の子がいない");
        EconomyStep.Run(r, c);
        Near(need * factor, r.Markets[Edu].LastDemand, "授業の注文");
        Near(need * factor * price, p.PaidPerMonth.Value, "授業料");
        Near(factor, p.EducationFill, "就学");
    }

    /// <summary>医療が授業の投入で先に清算される月：家計の順で前の授業（値段 1/8）の分を、全員が通う量だけ取り置く。手元＝授業の代金＋2 → 医療（値段 2）は 1。</summary>
    [Fact]
    public void 授業の取り置きも全員が通う量まで()
    {
        var c = new Coefficients(); var p = P(PopClass.Noble, 1000, 0);
        double need = EduNeed(p, c);
        p.SetSavings(need / 8 + 2);
        var r = Board([G(Edu, 0.06, 0.8), G(Health, 0.05, 0.8)], p);
        r.Markets[Edu].Price = 1.0 / 8; r.Markets[Health].Price = 2;
        AddProducer(r, Edu, Health, 1e-6);
        EconomyStep.Run(r, c);
        Near(1, r.Markets[Health].PopBought![PopClass.Noble], "医療の量");
        Near(need, r.Markets[Edu].PopBought![PopClass.Noble], "授業の量");
    }
}
