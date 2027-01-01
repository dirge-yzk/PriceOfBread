using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>食でない日用の財の買い方：手持ちが足りる月は欲しい量そのまま、足りない月は払う額を〈必要×参照の値段〉の比で分け、欲しい量に届いた財は抜ける。
/// 届かなかった財のお金は、まだ清算していない日用の財へ同じ比で回る。盤は試験の中で置き（1 州・参照の値段 1・在庫は厚い）、期待は手の数で書く。
/// 式を壊すと赤になる事の表は D:/PoB_work/goodsbuy_fix/mut.txt。</summary>
public class DailyGoodsShareTests
{
    private const int Cloth = Catalog.ClothingId, Furn = Catalog.FurnitureId, Pottery = Catalog.PorcelainId, Soap = Catalog.SoapId, Med = Catalog.MedicineId, House = Catalog.HousingId,
        News = Catalog.NewspaperId, Edu = Catalog.EducationId, Health = Catalog.HealthcareId, Watch = Catalog.WatchId, Veg = Catalog.VegetableId, Meat = Catalog.PreservedMeatId;

    private static Good G(int id, double need, double elasticity = 0.6) => new()
    {
        Id = id, Name = Catalog.Goods[id].Name, Tier = Catalog.Goods[id].Tier, BaseNeed = need, RefPrice = 1.0, Elasticity = elasticity, WearRatePerMonth = 0,
        NonTradeable = Catalog.Goods[id].NonTradeable, Nutrition = Catalog.Goods[id].Nutrition > 0 ? 1 : 0,
    };

    private static Pop P(int cls, double size, double savings, bool urban = false) => new() { ClassId = cls, ClassName = "層" + cls, IsUrban = urban, Size = size, Savings = new MoneyStock(savings) };

    private static Region Board(Good[] goods, params Pop[] pops)
    {
        var mk = new Market[Catalog.Goods.Length];
        for (int i = 0; i < mk.Length; i++) mk[i] = new Market { Price = 1.0, Stock = 1e9, TargetStock = 1 };
        return new Region { Id = 0, Name = "盤", Discovered = Enumerable.Repeat(true, 4096).ToArray(), Goods = [.. goods], Pops = [.. pops], Producers = [], Markets = mk };
    }

    private static double Got(Region r, int good, int cls = PopClass.Noble) => r.Markets[good].PopBought is { } b && cls < b.Length ? b[cls] : 0;

    private static void Near(double want, double got, string what, double tol = 1e-9) => Assert.True(Math.Abs(want - got) <= tol * Math.Max(1, Math.Abs(want)), $"{what}：手の数 {want:R}・実際 {got:R}");

    /// <summary>1 人あたりの必要 0.1・100 人＝どの財も必要 10。貴族 1 層の手持ち <paramref name="money"/> で 1 か月買い、財ごとの量を返す。</summary>
    private static double[] Buy(double money, params (int Good, double Price)[] goods)
    {
        var r = Board([.. goods.Select(g => G(g.Good, 0.1))], P(PopClass.Noble, 100, money));
        foreach (var (g, price) in goods) r.Markets[g].Price = price;
        EconomyStep.Run(r, new Coefficients());
        return [.. goods.Select(g => Got(r, g.Good))];
    }

    // ---------------- 足りない月の分け方

    [Theory]
    [InlineData(1.0, 1.0, 5.0, 5.0)]
    [InlineData(1.0, 1.01, 5.0, 4.9504950495)]     // 5÷1.01
    [InlineData(1.01, 1.0, 4.9504950495, 5.0)]     // 値段の並びが入れ替わっても量は 1% しか動かない（1 個の安い順なら 0 と 10 が入れ替わる）
    [InlineData(1.0, 1000.0, 5.0, 0.005)]          // 値が跳ねた財が取る額は、ふつうの分け前まで
    [InlineData(1.0, 0.5, 5.0, 10.0)]              // 片方が半値：その財の量だけが 2 倍になり、もう片方は動かない
    public void 手持ちが半分の月は払う額を同じ額ずつに分ける(double p1, double p2, double q1, double q2)
    {
        var q = Buy(10, (Cloth, p1), (Furn, p2));
        Near(q1, q[0], "衣料"); Near(q2, q[1], "家具");
    }

    [Fact]
    public void 割安な財が欲しい量に届いた後は残りがほかの財へ回る()
    {
        double full = 10 * Math.Pow(0.5, -0.6);          // 半値の家具の欲しい量 15.157・代金 7.579
        var q = Buy(16, (Cloth, 1), (Furn, 0.5));        // 同じ額ずつなら 8＞7.579 ＝ 家具は満ちる
        Near(full, q[1], "家具は欲しい量"); Near(16 - full * 0.5, q[0], "衣料は残りの全部");
    }

    [Fact]
    public void 分け前は必要と参照の値段の掛け算の比()
    {
        var a = G(Cloth, 0.1); var b = G(Furn, 0.05); b.RefPrice = 6;   // 重み 10 と 5×6＝30
        var r = Board([a, b], P(PopClass.Noble, 100, 20)); r.Markets[Furn].Price = 6;
        EconomyStep.Run(r, new Coefficients());
        Near(5, Got(r, Cloth), "衣料（20×10÷40）"); Near(15.0 / 6, Got(r, Furn), "家具（20×30÷40＝15 を値段 6 で）");
    }

    /// <summary>要る人の数が財で違う層：衣料は 100 人で 10・新聞は字を読める 4 割で 4・住居は都市の人だけ（農村の貴族は 0）。値段 1。手持ち 14.5 なら全部足り、7 なら 5 と 2。</summary>
    [Theory]
    [InlineData(14.5, 10, 4)]
    [InlineData(7, 5, 2)]
    public void 分け前は財ごとに要る人の数で決まる(double money, double cloth, double news)
    {
        var noble = P(PopClass.Noble, 100, money); noble.Literacy = 0.4;
        var r = Board([G(Cloth, 0.1), G(News, 0.1), G(House, 0)], noble, P(PopClass.Worker, 300, 0, urban: true));
        EconomyStep.Run(r, new Coefficients());
        Near(cloth, Got(r, Cloth), "衣料"); Near(news, Got(r, News), "新聞"); Near(0, Got(r, House), "住居");
    }

    // ---------------- 足りる月

    [Fact]
    public void 手持ちが足りる月は欲しい量とビットまで同じ()
    {
        (int, double)[] goods = [(Cloth, 0.9), (Furn, 3.0), (Pottery, 1.0), (Soap, 0.01)];
        double[] want = [.. goods.Select(g => 0.1 * 100 * Math.Min(DetMath.Pow(1.0 / g.Item2, 0.6), 2.5))];
        double cost = 0; for (int i = 0; i < want.Length; i++) cost += want[i] * goods[i].Item2;
        foreach (double money in new[] { cost * (1 + 1e-12), cost * 2, 1e6 })
        {
            var q = Buy(money, goods);
            for (int i = 0; i < want.Length; i++) Assert.Equal(BitConverter.DoubleToInt64Bits(want[i]), BitConverter.DoubleToInt64Bits(q[i]));
        }
    }

    [Fact]
    public void 払いは手持ちを超えず_手持ちに連続で_増えればどの財も減らない()
    {
        (int, double)[] goods = [(Cloth, 0.7), (Furn, 3.0), (Pottery, 1.3), (Soap, 0.2)];
        double[]? prev = null; int filled = 0, partial = 0;
        for (int i = 0; i <= 600; i++)
        {
            double money = i * 0.1; var q = Buy(money, goods); double paid = 0;
            for (int k = 0; k < q.Length; k++)
            {
                paid += q[k] * goods[k].Item2;
                if (prev is null) continue;
                double step = (q[k] - prev[k]) * goods[k].Item2;
                Assert.True(step >= -1e-9, $"手持ち {money}：財 {k} が減った（{prev[k]:R}→{q[k]:R}）");
                Assert.True(step <= 0.1 + 1e-9, $"手持ち {money}：財 {k} の払いが 0.1 の増えに対して {step:R} 跳んだ");
            }
            Assert.True(paid <= money + 1e-9, $"手持ち {money} に払い {paid:R}");
            if (paid < money - 1e-6) filled++; else partial++;
            prev = q;
        }
        Assert.True(filled > 20 && partial > 100, $"前提が崩れた：足りる点 {filled}・足りない点 {partial}");
    }

    // ---------------- 財の並び・層

    [Fact]
    public void 結果は財の並びに依らず_満ちる順は人数と必要の大きさに依らない()
    {
        (int, double)[] goods = [(Cloth, 0.7), (Furn, 3.0), (Pottery, 1.3), (Soap, 0.2)];   // 割高さ＝値段^0.4 の順：石鹸・衣料・陶磁器・家具
        (int, double)[] back = [.. goods.Reverse()];
        int[] fillOrder = [3, 0, 2, 1]; var seen = new HashSet<int>();
        for (double money = 1; money < 60; money += 1.7)
        {
            var q = Buy(money, goods); var b = Buy(money, back);
            for (int k = 0; k < 4; k++) Assert.Equal(BitConverter.DoubleToInt64Bits(q[k]), BitConverter.DoubleToInt64Bits(b[3 - k]));
            foreach (double size in new[] { 100.0, 37.0 })
            {
                var r = Board([.. goods.Select(g => G(g.Item1, 0.1))], P(PopClass.Noble, 1000, 1e6), P(PopClass.Worker, size, money));
                foreach (var (g, price) in goods) r.Markets[g].Price = price;
                EconomyStep.Run(r, new Coefficients());
                int n = 0;
                for (int k = 0; k < 4; k++)
                {
                    var (g, price) = goods[fillOrder[k]]; bool full = Got(r, g, PopClass.Worker) >= 0.1 * size * Math.Min(Math.Pow(price, -0.6), 2.5) * (1 - 1e-9);
                    if (full) { Assert.True(n == k, $"手持ち {money}・人数 {size}：{k} 番目の財が前の財より先に満ちた"); n++; }
                }
                seen.Add(n);
            }
        }
        Assert.Equal([0, 1, 2, 3, 4], seen.Order());   // 0〜4 財が満ちた盤を全部通った
    }

    // ---------------- 届かない財のお金

    /// <summary>必要 10 ずつの 3 財・手持ち 10・値段 1（同じ割高さ＝番号の小さい財から清算）。</summary>
    [Fact]
    public void 先に清算した財が届かなければお金は残りの財へ同じ比で回り_最後に清算した財なら手元に残る()
    {
        (double[] Q, double Left) Month(int missing)
        {
            var r = Board([G(Cloth, 0.1), G(Furn, 0.1), G(Pottery, 0.1)], P(PopClass.Noble, 100, 10));
            if (missing >= 0) r.Markets[missing].Stock = 0;
            EconomyStep.Run(r, new Coefficients());
            return ([Got(r, Cloth), Got(r, Furn), Got(r, Pottery)], 10 - r.Pops[0].PaidPerMonth.Value);
        }
        var all = Month(-1); foreach (double q in all.Q) Near(10.0 / 3, q, "全部届く月"); Near(0, all.Left, "全部届く月の残り");
        var first = Month(Cloth); Near(0, first.Q[0], "衣料"); Near(5, first.Q[1], "家具"); Near(5, first.Q[2], "陶磁器"); Near(0, first.Left, "先の財が届かない月の残り");
        var last = Month(Pottery); Near(10.0 / 3, last.Q[0], "衣料"); Near(10.0 / 3, last.Q[1], "家具"); Near(0, last.Q[2], "陶磁器"); Near(10.0 / 3, last.Left, "最後の財が届かない月の残り");
    }

    /// <summary>荷の無い財は値が跳ねて割高＝番号が後ろでも先に清算する＝そのお金は残りの財へ回る。</summary>
    [Fact]
    public void 割高な財から清算する()
    {
        var r = Board([G(Cloth, 0.1), G(Furn, 0.1), G(Pottery, 0.1)], P(PopClass.Noble, 100, 10));
        r.Markets[Pottery].Price = 40; r.Markets[Pottery].Stock = 0;
        EconomyStep.Run(r, new Coefficients());
        Near(5, Got(r, Cloth), "衣料"); Near(5, Got(r, Furn), "家具"); Near(10, r.Pops[0].PaidPerMonth.Value, "払い");
    }

    /// <summary>清算の順は、全部届く月の量を変えない（投入の決まりで割安な財を先に清算させる）。</summary>
    [Fact]
    public void 全部届く月は清算の順を替えても量は同じ()
    {
        double[] Month(bool swap)
        {
            var r = Board([G(Cloth, 0.1), G(Furn, 0.1), G(Pottery, 0.1)], P(PopClass.Noble, 100, 14));
            r.Markets[Cloth].Price = 0.5; r.Markets[Furn].Price = 2;
            if (swap) MakeFirst(r, Cloth, Furn);
            EconomyStep.Run(r, new Coefficients());
            return [Got(r, Cloth), Got(r, Furn), Got(r, Pottery)];
        }
        var a = Month(false); var b = Month(true);
        for (int k = 0; k < 3; k++) Near(a[k], b[k], "財 " + k);
        Near(14, a[0] * 0.5 + a[1] * 2 + a[2], "払い");
    }

    /// <summary>野菜（1 人 0.25・100 人＝25）と翌月の食の代金 25 を除いた 10 が日用のお金。野菜が半分しか届かなくても、届かなかった食の代金は日用へ流れない。</summary>
    [Theory]
    [InlineData(1e9, 25)]
    [InlineData(12.5, 12.5)]
    public void 食の留めた分は日用へ回らない(double vegStock, double vegGot)
    {
        var r = Board([G(Veg, 0.25), G(Cloth, 0.1), G(Furn, 0.1), G(Pottery, 0.1)], P(PopClass.Noble, 100, 60));
        r.Markets[Veg].Stock = vegStock; r.Markets[Cloth].Stock = 0;
        EconomyStep.Run(r, new Coefficients());
        Near(vegGot, Got(r, Veg), "野菜"); Near(0, Got(r, Cloth), "衣料は荷が無い");
        Near(5, Got(r, Furn), "家具"); Near(5, Got(r, Pottery), "陶磁器");
    }

    /// <summary>衣料が野菜の投入で、食より先に清算される月も、食の代金と翌月の食の代金を除いた 10 を日用で分ける。</summary>
    [Fact]
    public void 食より先に清算される日用の財も食の代金を取り置く()
    {
        var r = Board([G(Veg, 0.25), G(Cloth, 0.1), G(Furn, 0.1)], P(PopClass.Noble, 100, 60));
        MakeFirst(r, Cloth, Veg);
        EconomyStep.Run(r, new Coefficients());
        Near(5, Got(r, Cloth), "衣料", 1e-7); Near(25, Got(r, Veg), "野菜", 1e-7); Near(5, Got(r, Furn), "家具", 1e-7);
    }

    /// <summary>もう清算した財は、後で境が動いても組から二重に引かない。割安な衣料（必要 10・値段 1）が野菜の投入で食より先に清算され、その時の日用のお金（20 と 23 の間）では満ちる。その後、棚の野菜が足りずに値段 2 の加工肉を買い足し、日用のお金が見込みより減る
    /// ＝s は衣料の割高さ 1 より下へ下がり、境は清算済みの衣料を越える。組に残るのは家具だけ＝残ったお金の全部が家具へ行く。期待は、衣料の無い盤で手持ちを衣料の代金 10 だけ減らした月の家具の量（衣料をもう一度引くと、家具の分け前は半分になる）。</summary>
    [Fact]
    public void 先に清算して満ちた財は後でお金が減っても組から二重に引かない()
    {
        Region Month(double money, bool cloth, double veg)
        {
            var r = Board([G(Veg, 0.25), G(Meat, 0.1), .. cloth ? new[] { G(Cloth, 0.1) } : [], G(Furn, 0.1)], P(PopClass.Noble, 100, money));
            r.Markets[Meat].Price = 2; r.Markets[Furn].Price = 2; r.Markets[Veg].Stock = veg;
            if (cloth) MakeFirst(r, Cloth, Veg);
            EconomyStep.Run(r, new Coefficients()); return r;
        }
        var with = Month(76, true, 20); double veg = 20 + with.Markets[Veg].LastProduced;   // 衣料を投入にする作り手が野菜を少し作る＝比べる盤の棚へ同じ量を足す
        double furn = Got(Month(66, false, veg), Furn), rich = Got(Month(66, false, 1e9), Furn);
        Assert.True(rich * 2 > 10 && furn * 2 > 1 && furn * 2 < 10, $"前提が崩れた：家具の代金は、野菜が足りる月 {rich * 2:R}・足りない月 {furn * 2:R}（s＝代金÷10 が 1 を跨いで下がる）");
        Near(10, Got(with, Cloth), "衣料は先に清算して満ちる", 1e-7); Near(furn, Got(with, Furn), "家具は残りの全部", 1e-7);
    }

    /// <summary>満ちる財の境は、お金が余った側へも動く：いちばん割高な陶磁器（値段 2）が届かない月、前は満ちなかった石鹸と家具が満ち、その残りの全部が衣料へ回る。必要 10 ずつ・手持ち＝21＋家具の欲しい額 7.579。
    /// 初めの s＝手持ち÷40＝0.714 はどの財の割高さ（家具 0.758・石鹸 1・衣料 1.176）よりも小さい。陶磁器の後は 家具 7.579＋石鹸 10＋衣料 11。</summary>
    [Fact]
    public void 届かなかったお金で次の財が満ちる()
    {
        double furn = 10 * Math.Pow(0.5, -0.6), money = 21 + furn * 0.5;
        var r = Board([G(Cloth, 0.1), G(Furn, 0.1), G(Pottery, 0.1), G(Soap, 0.1)], P(PopClass.Noble, 100, money));
        r.Markets[Pottery].Price = 2; r.Markets[Pottery].Stock = 0; r.Markets[Furn].Price = 0.5; r.Markets[Cloth].Price = 1.5;
        EconomyStep.Run(r, new Coefficients());
        Near(money / 40 * 10 / 2, r.Markets[Pottery].LastDemand, "陶磁器の注文"); Near(11 / 1.5, Got(r, Cloth), "衣料"); Near(10, Got(r, Soap), "石鹸"); Near(furn, Got(r, Furn), "家具");
    }

    /// <summary>300 の盤（財 2〜9・値段 0.05〜50 倍・棚が足りない財が混じる・3 層〔字を読める割合と都市が違う〕）で、試験の側で書いた解き方（割高な財から 1 つずつ清算し、買うたびに s を二分法で解く）と、財と層ごとの量が同じ。</summary>
    [Fact]
    public void 棚の足りない盤でも買うたびに解き直した量と同じ()
    {
        int[] ids = [Cloth, Furn, Pottery, Soap, Med, News, House, Catalog.PaperId, Catalog.TobaccoId]; var rnd = new Random(7); int partial = 0, refill = 0;
        for (int b = 0; b < 300; b++)
        {
            int[] g = [.. ids.OrderBy(_ => rnd.Next()).Take(rnd.Next(2, 10)).Order()];
            Pop[] pops = [P(PopClass.Noble, 50 + 100 * rnd.NextDouble(), 0), P(PopClass.Worker, 300, 0, urban: true), P(PopClass.Peasant, 400 * rnd.NextDouble() + 1, 0)];
            var c = new Coefficients(); var need = new double[g.Length, 3]; var price = new double[g.Length]; var refP = new double[g.Length]; var stock = new double[g.Length];
            for (int i = 0; i < 3; i++) { pops[i].Literacy = rnd.NextDouble(); pops[i].SetSavings(Math.Exp(8 * rnd.NextDouble() - 1)); }
            var money = pops.Select(p => p.Savings.Value).ToArray();
            var goods = g.Select(id => G(id, id == House ? 0 : 0.02 + 0.2 * rnd.NextDouble())).ToArray(); double urban = pops[1].Size / pops.Sum(p => p.Size);
            for (int k = 0; k < g.Length; k++)
            {
                refP[k] = goods[k].RefPrice = Math.Exp(2 * rnd.NextDouble() - 1); price[k] = refP[k] * Math.Exp(7 * rnd.NextDouble() - 3); stock[k] = rnd.Next(3) == 0 ? 20 * rnd.NextDouble() : 1e9;
                for (int i = 0; i < 3; i++) need[k, i] = g[k] == House ? (i == 1 && urban > c.HousingUrbanThreshold ? c.HousingNeedPerUrban * pops[i].Size : 0) : goods[k].BaseNeed * pops[i].Size * (g[k] == News ? pops[i].Literacy : 1);
            }
            var r = Board(goods, pops); for (int k = 0; k < g.Length; k++) { r.Markets[g[k]].Price = price[k]; r.Markets[g[k]].Stock = stock[k]; }
            EconomyStep.Run(r, c);
            double[] f = [.. price.Select((p, k) => Math.Min(Math.Pow(refP[k] / p, 0.6), 2.5))]; var left = (double[])money.Clone();
            int[] order = [.. Enumerable.Range(0, g.Length).OrderByDescending(k => price[k] / refP[k] * f[k]).ThenBy(k => g[k])];
            for (int o = 0; o < order.Length; o++)
            {
                var want = new double[3];
                for (int i = 0; i < 3; i++)
                {
                    double Pay(int k, double s) => Math.Min(need[k, i] * f[k] * price[k], s * need[k, i] * refP[k]);
                    double all = order[o..].Sum(k => need[k, i] * f[k] * price[k]), lo = 0, hi = 1e6;
                    if (all > left[i]) { partial++; for (int it = 0; it < 200; it++) { double mid = 0.5 * (lo + hi); if (order[o..].Sum(k => Pay(k, mid)) > left[i]) hi = mid; else lo = mid; } }
                    else { lo = double.PositiveInfinity; if (order.Sum(k => need[k, i] * f[k] * price[k]) > money[i]) refill++; }
                    want[i] = double.IsPositiveInfinity(lo) ? need[order[o], i] * f[order[o]] : Pay(order[o], lo) / price[order[o]];
                }
                double ration = want.Sum() > 1e-12 ? Math.Min(1, stock[order[o]] / want.Sum()) : 0;
                for (int i = 0; i < 3; i++)
                {
                    double q = want[i] * ration; left[i] -= q * price[order[o]];
                    Assert.True(Math.Abs(q - Got(r, g[order[o]], pops[i].ClassId)) <= 1e-7 * Math.Max(1e-3, q), $"盤 {b}・{goods[order[o]].Name}・{pops[i].ClassName}：解き直した量 {q:R}・実際 {Got(r, g[order[o]], pops[i].ClassId):R}");
                }
            }
        }
        Assert.True(partial > 500 && refill > 20, $"前提が崩れた：足りない買い {partial}・届かないお金で全部足りるようになった買い {refill}");
    }

    // ---------------- 食の格と、食でない日用の財

    /// <summary>組で同時に買う財の名簿（財の表の日用の格 24 財から、食の加工肉・干物・缶詰を抜いた 21 財）。食の塊の中の順と、贅沢・役務の順は安い順のまま。</summary>
    [Fact]
    public void 組で買う財は食でない日用の21財()
    {
        string[] want = ["衣料", "家具", "紙", "酒", "灯油", "煙草", "革製品", "陶磁器", "石鹸", "茶", "コーヒー", "防水布", "医薬品", "キニーネ", "チーズ", "書籍", "ガス", "住居", "自転車", "新聞", "ラジオ"];
        var got = Catalog.Goods.Select((d, i) => G(i, d.BaseNeed)).Where(EconomyStep.IsDailyShare).Select(g => g.Name);
        Assert.Equal(want, got);
    }

    /// <summary>加工肉は日用の格の食＝食の塊で先に買い、日用の財の組に入らない：日用の財を盤に足しても引いても、どの手持ちでも加工肉と野菜の量は同じ。
    /// 食の必要 25（どちらも値段 1）＋翌月の食の代金 25 を除いた 10 が日用のお金。</summary>
    [Fact]
    public void 日用の格の食は日用の財と分け合わない()
    {
        Region Month(double money, bool daily)
        {
            var r = Board([G(Veg, 0.25), G(Meat, 0.1), .. daily ? new[] { G(Cloth, 0.3), G(Furn, 0.3) } : []], P(PopClass.Noble, 100, money));
            r.Markets[Meat].Price = 2; r.Markets[Veg].Stock = 12;   // 野菜が足りない＝加工肉も買う
            EconomyStep.Run(r, new Coefficients()); return r;
        }
        int meatMonths = 0;
        foreach (double money in new[] { 3.0, 8, 14, 20, 26, 40, 60, 1e6 })
        {
            var with = Month(money, true); var without = Month(money, false);
            Near(Got(without, Veg), Got(with, Veg), $"手持ち {money} の野菜"); Near(Got(without, Meat), Got(with, Meat), $"手持ち {money} の加工肉");
            if (Got(with, Meat) > 0.5) meatMonths++;
        }
        Assert.True(meatMonths >= 4, $"前提が崩れた：加工肉を買った盤が {meatMonths}");
        var poor = Board([G(Veg, 0.25), G(Meat, 0.1), G(Cloth, 0.1), G(Furn, 0.1)], P(PopClass.Noble, 100, 60)); EconomyStep.Run(poor, new Coefficients());
        Near(25, Got(poor, Meat) + Got(poor, Veg), "食の量"); Near(5, Got(poor, Cloth), "衣料"); Near(5, Got(poor, Furn), "家具");
    }

    /// <summary>加工肉と衣料の量を直に見る。食が全部届く＝届かない食の代金の留めが働かない盤：野菜（値段 1・必要 25）は棚に余るほど在り、手持ち 60 は食の代金と翌月の食の代金を引くと日用に 10 しか残らない（欲しい日用は衣料と家具で 600）。
    /// 衣料が加工肉の投入＝加工肉より先に清算される月も、後の月も、衣料は 5・家具は 5。加工肉の量は、日用の財が盤に無い月と同じ。加工肉を組に入れると、先に清算される衣料の分け前が減る（加工肉そのものの量は食の 2 回目の買いが埋めるので動かない）。</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 棚に食が余る月も加工肉と衣料の量は動かない(bool clothFirst)
    {
        Region Month(bool daily)
        {
            var r = Board([G(Veg, 0.25), G(Meat, 0.1), .. daily ? new[] { G(Cloth, 3.0), G(Furn, 3.0) } : []], P(PopClass.Noble, 100, 60));
            if (clothFirst && daily) MakeFirst(r, Cloth, Meat);
            EconomyStep.Run(r, new Coefficients()); return r;
        }
        var with = Month(true); double meat = Got(Month(false), Meat);
        Assert.True(meat > 1, $"前提が崩れた：加工肉の量 {meat:R}");
        Near(meat, Got(with, Meat), "加工肉", 1e-7); Near(25 - meat, Got(with, Veg), "野菜", 1e-7); Near(5, Got(with, Cloth), "衣料", 1e-7); Near(5, Got(with, Furn), "家具", 1e-7);
    }

    // ---------------- 買う所と取り置きが同じ必要を読む

    /// <summary>財 <paramref name="first"/> を <paramref name="user"/> の投入にする（ほんの少し）＝清算の順で先に来る。盤の州は全ての発見を知る＝医療を作るのは〈消毒の診療〉（昔の診療は細菌学で退き、それだけの盤では医療の必要も 0 になる）。</summary>
    private static void MakeFirst(Region r, int first, int user)
    {
        r.Pops = [.. r.Pops, P(PopClass.Peasant, 1e-6, 1e6)];
        int k = r.Pops.Count - 1;
        r.Producers = [new Producer { GoodId = user, RecipeName = user == Health ? "消毒の診療" : "", Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = k, OwnerPopIndex = k, RentShare = default, Output = 1, Scale = 1, Inputs = [new Input(first, 1e-9)] }];
    }

    /// <summary>後ろの格の財が投入の決まりで先に清算される月：前の財 good の代金をちょうど取り置く＝手持ち（good の代金＋2）で、先の財は 2 の分だけ、good は欲しい量だけ買える。</summary>
    [Theory]
    [InlineData("医薬品")]
    [InlineData("住居")]
    [InlineData("新聞")]
    [InlineData("医療")]
    [InlineData("授業")]
    [InlineData("衣料")]
    public void 取り置きは買う所の欲しい量とちょうど同じ(string name)
    {
        var c = new Coefficients(); int good = name switch { "医薬品" => Med, "住居" => House, "新聞" => News, "医療" => Health, "授業" => Edu, _ => Cloth };
        int first = good == Health ? Edu : Health;   // 役務の並びは安い順＝先に来る財を高くする
        var p = P(PopClass.Noble, 1000, 0, urban: true); p.Literacy = 0.4;
        double perHead = good == House ? 0 : 0.1;
        var r = Board([G(good, perHead), G(first, 0.1, 0.8)], p);
        r.InfraFill = 0; r.SoapFill = 0;
        r.Markets[good].Price = 0.5; r.Markets[first].Price = 4;
        double need = good == House ? 1000 * c.HousingNeedPerUrban
            : good == News ? 100 * 0.4
            : good == Health ? 100 * (1 + c.HealthCrowdingBoost)      // 全員が都市・衛生 0＝疫病圧 1
            : good == Edu ? c.EduPerChild * p.AgeShareSpan(AgeSpan.School5To15) * 1000 : 100;
        double want = need * (good == Edu ? 1.0 : good == Health ? Math.Min(c.PriceFactorMax, Math.Pow(2, 0.6)) : Math.Pow(2, 0.6));
        p.SetSavings(want * 0.5 + 2);
        MakeFirst(r, first, good);
        EconomyStep.Run(r, c);
        Near(0.5, Got(r, first), "先に清算した財（残した 2 を値段 4 で）", 1e-7); Near(want, Got(r, good), name, 1e-7);
    }

    /// <summary>退いた昔の診療が並んでいても、医療の取り置きは 1 回だけ：門の閉じた作り手を足した盤（並びの前と後ろ）と足さない盤で、授業と医療の量・払いがビットまで同じ。
    /// 昔の診療だけの盤は、どこの国も作れない財と同じで医療の必要が 0 になり、お金は授業へ全部回る。</summary>
    [Fact]
    public void 門の閉じた昔の診療は医療の取り置きを増やしも減らしもしない()
    {
        double want = 100 * (1 + new Coefficients().HealthCrowdingBoost) * new Coefficients().PriceFactorMax;
        (double Edu, double Care, double Paid) Month(int old)
        {
            var c = new Coefficients(); var p = P(PopClass.Noble, 1000, want * 0.5 + 2, urban: true);
            var r = Board([G(Health, 0.1, 0.8), G(Edu, 0.1, 0.8)], p);
            r.InfraFill = 0; r.SoapFill = 0; r.Markets[Health].Price = 0.5; r.Markets[Edu].Price = 4;
            MakeFirst(r, Edu, Health); var open = r.Producers[0]; int k = r.Pops.Count - 1;
            var shut = new Producer { GoodId = Health, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = k, OwnerPopIndex = k, RentShare = default, Output = 1, Scale = 1, Inputs = [new Input(Edu, 1e-9)] };
            Assert.Equal(1.0, Discovery.Gate(r, open)); Assert.Equal(0.0, Discovery.Gate(r, shut));
            r.Producers = old switch { 0 => [open], 1 => [shut, open], 2 => [open, shut], _ => [shut] };
            EconomyStep.Run(r, c); return (Got(r, Edu), Got(r, Health), p.PaidPerMonth.Value);
        }
        var only = Month(0); Near(0.5, only.Edu, "授業", 1e-7); Near(want, only.Care, "医療", 1e-7);
        Assert.Equal(only, Month(1)); Assert.Equal(only, Month(2));
        var gone = Month(3); Assert.Equal(0.0, gone.Care); Assert.True(gone.Edu > 10, $"医療の無い盤の授業 {gone.Edu:R}");
    }

    /// <summary>石鹸が清算されて衛生が上がる月：医療の必要は取り置いた時も買う時も先月の衛生で決まる。授業（値段 4）→石鹸→医療の順に清算し、手持ち＝石鹸の代金＋医療の代金＋2。</summary>
    [Fact]
    public void 石鹸の充足が清算の途中で変わっても医療の必要は変わらない()
    {
        var c = new Coefficients(); var p = P(PopClass.Noble, 1000, 0, urban: true);
        var r = Board([G(Soap, 0.1), G(Health, 0.1, 0.8), G(Edu, 0.1, 0.8)], p);
        r.InfraFill = 0; r.SoapFill = 0; r.Markets[Edu].Price = 4;
        double health = 100 * (1 + c.HealthCrowdingBoost); p.SetSavings(100 + health + 2);
        MakeFirst(r, Edu, Soap);
        EconomyStep.Run(r, c);
        Near(1, r.SoapFill, "石鹸の充足（盤の前提：清算の途中で 0→1 に動いた）"); Assert.True(c.SoapSanitationWeight > 0);
        Near(0.5, Got(r, Edu), "授業", 1e-7); Near(100, Got(r, Soap), "石鹸", 1e-7); Near(health, Got(r, Health), "医療", 1e-7);
    }

    /// <summary>保険の肩代わりが 10 割の月：医薬品の買い値は 0。手持ちも 0 の層は 0÷0 にならずに何も買わず、衣料 10 を買ってもお金が余る層は、医薬品の欲しい量（必要 10×値段の因子の留め 2.5）を 0 の払いで買う。注文と貯えは数のまま。</summary>
    [Fact]
    public void 買い値が0で手持ちも0の月は何も買わない()
    {
        var c = new Coefficients(); var r = Board([G(Med, 0.1), G(Cloth, 0.1)], P(PopClass.Noble, 100, 0), P(PopClass.Capitalist, 100, 40));
        r.InsuranceCoverage = 1.0;
        EconomyStep.Run(r, c);
        Assert.Equal(0.0, Got(r, Med)); Assert.Equal(0.0, Got(r, Cloth));
        Near(10 * c.DemandElasticityMaxDaily, Got(r, Med, PopClass.Capitalist), "医薬品"); Near(10, Got(r, Cloth, PopClass.Capitalist), "衣料");
        Near(10 * c.DemandElasticityMaxDaily, r.Markets[Med].LastDemand, "医薬品の注文"); Near(0, r.Pops[0].PaidPerMonth.Value, "手持ち 0 の層の払い"); Near(10, r.Pops[1].PaidPerMonth.Value, "手持ち 40 の層の払い");
        Assert.All(r.Pops, p => Assert.True(double.IsFinite(p.Savings.Value) && double.IsFinite(p.RemainingBudget)));
    }

    /// <summary>(2373) 薬の 1 人あたりの必要は社会保障の法を読まない（法から薬への道は保険の肩代わりの買い値だけ）。フランスを 29 日進めた同じ盤で、法だけを変えて月の締めを通す＝法を州へ配る本体の道ごと見る。
    /// 保険の最大は 0・全ての層の貯蓄は食の代金よりずっと多い（月初の給付 0）・薬の在庫は余る。必要は手の数＝財の必要 0.108×需要の門 1。突然変異：必要に法の倍を掛け直す→赤。</summary>
    [Theory]
    [InlineData(SocialSecurityLaw.WorkersComp)]
    [InlineData(SocialSecurityLaw.Unemployment)]
    [InlineData(SocialSecurityLaw.Pension)]
    public void 薬の必要は社会保障の法で変わらない(SocialSecurityLaw law)
    {
        (double Need, double Bought) Month(SocialSecurityLaw l)
        {
            var sim = new Simulation(NationConfig.France().ToScenario(41), new NullAgent()); var w = sim.World; var r = w.Region;
            for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
            w.SocialSecurityLaw = l; w.SocialSecurity = w.Policy.SocialSecurityTarget = (int)l / 3.0; w.Coef.InsuranceCoverageMax = new Share(0);
            var had = w.BaseMoney; foreach (var p in w.AllPops()) p.SetSavings(1e4 * p.Size);
            w.CumulativeFiatIssued += w.BaseMoney - had;   // 盤で足したお金を発行の台帳へ載せる（月の締めの保存の確かめを通す・2 つの盤で同じ額）
            r.Markets[Med].Stock = 1e9;
            sim.StepDay();
            Assert.True(w.LastWelfareCostPerMonth.Value == 0 && w.LastPensionCostPerMonth.Value == 0 && r.InsuranceCoverage == 0, "前提が崩れた：給付か保険が立った＝手持ちか買い値が法で変わる");
            const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
            object sc = typeof(EconomyStep).GetField("_scratch", all)!.GetValue(null)!;   // 月の買い物の前に書かれた表（買う所と取り置きが読む 1 本）
            return (((double[])sc.GetType().GetField("NeedUnit", all)!.GetValue(sc)!)[Med], r.Markets[Med].PopBought!.Sum());
        }
        var poor = Month(SocialSecurityLaw.PoorLaw); var with = Month(law);
        Near(0.108, poor.Need, "救貧法の国の薬の必要"); Near(0.108, with.Need, law + " の国の薬の必要");
        Assert.True(poor.Bought > 1, $"前提が崩れた：薬の買い {poor.Bought:R}"); Near(poor.Bought, with.Bought, law + " の国の薬の買い");
    }

    // ---------------- 翌月の食の代金の取り置きと重なる所（食の線と 1 組にした時・fx/foodgoods）

    /// <summary>手持ちを 0 から 0.5 ずつ増やす：今月の食 25 → 翌月の食の代金 25 → 日用（衣料と、値段 3 の家具）の順に埋まり、どの境目でも払いは跳ばず、どの財も減らない。日用に使えるお金は手持ち−50 で、
    /// 家具の欲しい額 30×3^-0.6 と衣料の 10 が満ちるまで同じ額ずつ（家具の分け前の比も参照の値段 1）。</summary>
    [Fact]
    public void 手持ちを増やすと今月の食_翌月の食の代金_日用の順に埋まる()
    {
        double furn = 30 * Math.Pow(3, -0.6); double[]? prev = null; int held = 0, shared = 0, full = 0;
        for (int i = 0; i <= 180; i++)
        {
            double money = i * 0.5, day = Math.Max(0, money - 50);
            var r = Board([G(Veg, 0.25), G(Cloth, 0.1), G(Furn, 0.1)], P(PopClass.Noble, 100, money)); r.Markets[Furn].Price = 3;
            EconomyStep.Run(r, new Coefficients());
            double[] pay = [Got(r, Veg), Got(r, Cloth), Got(r, Furn) * 3], want = [Math.Min(money, 25), Math.Min(10, day / 2), Math.Min(furn, day <= 20 ? day / 2 : day - 10)];
            for (int k = 0; k < 3; k++)
            {
                Near(want[k], pay[k], $"手持ち {money} の財 {k} の払い", 1e-7);
                if (prev is not null) Assert.True(pay[k] - prev[k] is >= -1e-7 and <= 0.5 + 1e-7, $"手持ち {money}：財 {k} の払いが {prev[k]:R}→{pay[k]:R}");
            }
            if (day == 0 && money > 25) held++; else if (day > 0 && day < 10 + furn) shared++; else if (day > 0) full++;
            prev = pay;
        }
        Assert.True(held == 50 && shared > 40 && full > 20, $"前提が崩れた：留めるだけ {held}・分け合う {shared}・足りる {full}");
    }

    /// <summary>医療が野菜の投入で、食より先に清算される月。医療に使えるのは、今月の食 25・翌月の食の代金 25・まだ清算していない衣料の満額 10 を、それぞれ 1 回ずつだけ除いた余り。
    /// どれかを 2 度取り置けば医療は 0、どれかを忘れれば医療が増えて衣料か翌月の代金が欠ける。</summary>
    [Theory]
    [InlineData(62, 2, 10)]
    [InlineData(60, 0, 10)]
    [InlineData(56, 0, 6)]
    [InlineData(45, 0, 0)]
    public void 先に清算される役務は食と翌月の食と日用を1回ずつだけ取り置く(double money, double health, double cloth)
    {
        var r = Board([G(Veg, 0.25), G(Cloth, 0.1), G(Health, 0.1, 0.8)], P(PopClass.Noble, 100, money)); r.Markets[Health].Price = 4;
        MakeFirst(r, Health, Veg);
        EconomyStep.Run(r, new Coefficients());
        Near(health / 4, Got(r, Health), "医療", 1e-7); Near(cloth, Got(r, Cloth), "衣料", 1e-7); Near(25, Got(r, Veg), "野菜", 1e-7);
        Near(money - 25 - health - cloth, money - r.Pops[0].PaidPerMonth.Value, "手元に残る分", 1e-7);
    }

    /// <summary>保険の肩代わりが 10 割（医薬品の買い値 0）の月：手元が翌月の食の代金に足りない層も、日用のお金 5 を衣料に使い切った層も、医薬品の番で日用のお金は 0＝0÷0 にならず、翌月の食の代金（15 と 25）に手を付けない。
    /// ただの医薬品も、日用のお金が 0 の家には渡らない（食の線の前から在る形。今の係数の肩代わりは 6 割までなので起きない）。</summary>
    [Fact]
    public void 買い値が0の月も翌月の食の代金は残る()
    {
        var c = new Coefficients(); var r = Board([G(Veg, 0.25), G(Med, 0.1), G(Cloth, 0.1)], P(PopClass.Noble, 100, 40), P(PopClass.Engineer, 100, 55));
        r.InsuranceCoverage = 1.0;
        EconomyStep.Run(r, c);
        foreach (var (i, cls, cloth, left) in new[] { (0, PopClass.Noble, 0.0, 15.0), (1, PopClass.Engineer, 5.0, 25.0) })
        {
            Near(25, Got(r, Veg, cls), "野菜", 1e-7); Near(cloth, Got(r, Cloth, cls), "衣料", 1e-7); Assert.InRange(Got(r, Med, cls), 0, 10 * c.DemandElasticityMaxDaily);   // NaN なら赤
            Near(left, (i == 0 ? 40 : 55) - r.Pops[i].PaidPerMonth.Value, "手元に残る代金", 1e-7); Assert.True(double.IsFinite(r.Pops[i].Savings.Value) && double.IsFinite(r.Pops[i].RemainingBudget));
        }
    }

    /// <summary>食・医薬品（保険の肩代わり 5 割）・荷の来ない陶磁器の在る州を 36 か月回す：家計のお金の増えは、国庫が肩代わりした額とちょうど同じ。払いは手持ちを超えず、食の代金を残して日用を買えない月と、日用を分け合う月の両方を通る。</summary>
    [Fact]
    public void 食と保険と日用が重なってもお金は湧かず消えない()
    {
        var pops = new[] { P(PopClass.Worker, 1000, 300, urban: true), P(PopClass.Capitalist, 20, 5000, urban: true), P(PopClass.Peasant, 300, 25) };
        var r = Board([G(Veg, 0.25), G(Cloth, 0.1), G(Furn, 0.1), G(Med, 0.05), G(Pottery, 0.1)], pops); r.InsuranceCoverage = 0.5;
        (int Good, double Price, int Owner, double Out)[] made = [(Veg, 0.5, 2, 300), (Cloth, 1.4, 0, 60), (Furn, 0.6, 1, 60), (Med, 1.0, 0, 40)];
        foreach (var g in r.Goods) r.Markets[g.Id].Stock = 0;
        foreach (var m in made) { r.Markets[m.Good].Stock = m.Out; r.Markets[m.Good].Price = m.Price; }
        r.Markets[Pottery].Price = 30;
        r.Producers = [.. made.Select(m => new Producer { GoodId = m.Good, Productivity = 0.05, MarginalCost = 0.1, LaborPopIndex = m.Owner == 1 ? 0 : m.Owner, OwnerPopIndex = m.Owner, RentShare = default, Output = m.Out, Scale = 1 })];
        double Money() => r.Pops.Sum(p => p.Savings.Value);
        double m0 = Money(), paid = 0; int none = 0, some = 0; var c = new Coefficients();
        for (int t = 0; t < 36; t++)
        {
            var hand = r.Pops.Select(p => p.Savings.Value).ToArray();
            EconomyStep.Run(r, c); paid += r.StateSpent.Sum();
            Assert.True(Math.Abs(Money() - m0 - paid) <= 1e-9 * m0, $"{t} か月目：家計のお金 {m0:R}→{Money():R}・肩代わり {paid:R}");
            for (int i = 0; i < hand.Length; i++) Assert.True(r.Pops[i].PaidPerMonth.Value <= hand[i] * (1 + 1e-9) + 1e-9, $"{t} か月目：{r.Pops[i].ClassName} の払い {r.Pops[i].PaidPerMonth.Value:R} が手持ち {hand[i]:R} を超えた");
            foreach (int cls in new[] { PopClass.Worker, PopClass.Peasant })
            {
                double n = r.Pops.First(p => p.ClassId == cls).Size * 0.1, q = Got(r, Cloth, cls); if (Got(r, Veg, cls) > 1 && q < 1e-9 * n) none++; else if (q > 0.01 * n && q < 0.8 * n) some++;
            }
            foreach (var g in r.Goods) { var m = r.Markets[g.Id]; Near(m.PrevStock + m.LastProduced - m.LastSold, m.Stock, g.Name + " の帳", 1e-9); }
            MarketFlow.StepDay(r, c, 30); MarketFlow.StepGoods(r, c, 30);
        }
        Assert.True(none > 3 && some > 3 && paid > 1, $"前提が崩れた：食だけを買った月 {none}・日用が足りない月 {some}・肩代わり {paid}");
    }

    // ---------------- お金

    /// <summary>貧しい働き手・持ち主・届かない財の在る州を 36 か月回す：お金の和は動かず、財の帳も合う。</summary>
    [Fact]
    public void お金は湧かず消えない()
    {
        var pops = new[] { P(PopClass.Worker, 1000, 40, urban: true), P(PopClass.Capitalist, 20, 5000, urban: true), P(PopClass.Peasant, 300, 25) };
        var r = Board([G(Cloth, 0.1), G(Furn, 0.1), G(Pottery, 0.1), G(Soap, 0.1), G(Watch, 0.05)], pops);
        int[] made = [Cloth, Furn, Soap, Watch]; double[] price = [1.4, 0.6, 1.0, 5];
        foreach (var g in r.Goods) r.Markets[g.Id].Stock = 0;
        for (int i = 0; i < made.Length; i++) { r.Markets[made[i]].Stock = 20; r.Markets[made[i]].Price = price[i]; }
        r.Markets[Pottery].Price = 30;   // 作り手の無い財＝荷が来ない
        r.Producers = [.. made.Select((g, i) => new Producer { GoodId = g, Productivity = 0.05, MarginalCost = 0.1, LaborPopIndex = i % 3, OwnerPopIndex = i == 1 ? 1 : i % 3, RentShare = default, Output = 20, Scale = 1 })];
        double Money() => r.Pops.Sum(p => p.Savings.Value);
        double m0 = Money(); int shortMonths = 0; double traded = 0;
        for (int t = 0; t < 36; t++)
        {
            EconomyStep.Run(r, new Coefficients());
            Assert.True(Math.Abs(Money() - m0) <= 1e-9 * m0, $"{t} か月目：お金 {m0:R}→{Money():R}");
            foreach (var p in r.Pops) Assert.True(p.Savings.Value >= -1e-9, $"{t} か月目：{p.ClassName} の手持ちが負 {p.Savings.Value:R}");
            foreach (var g in r.Goods) { var m = r.Markets[g.Id]; Near(m.PrevStock + m.LastProduced - m.LastSold, m.Stock, g.Name + " の帳", 1e-9); traded += m.LastSold; }
            if (r.Markets[Cloth].PopBought is { } b && b[PopClass.Worker] < 0.1 * r.Pops[0].Size * 0.5) shortMonths++;
            MarketFlow.StepDay(r, new Coefficients(), 30); MarketFlow.StepGoods(r, new Coefficients(), 30);
        }
        Assert.True(shortMonths > 6 && traded > 100, $"前提が崩れた：足りない月 {shortMonths}・売れた量 {traded}");
    }
}
