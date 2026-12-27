using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1787) 線 c234sk：台帳の読み口 FactoryEquipment.Holdings と信号の関数（SignalAdd・SignalExcess）と、計器 capvan_s の信号の列・国営の新しい棟の列の番人。
/// 事前登録 measurements/m1787_20261211_prereg_sk.txt [3] T-sk1〜T-sk6。期待値は旧の式の手書き・盤面に置いた数からの手の算術で、実装の関数から作らない。
/// </summary>
[Collection("Instruments")]
public class SkeletonSignalTests
{
    private static int Col(string name) => Array.IndexOf(Instruments.CapvanColNames, name);

    private static Market[] Markets()
    {
        var m = new Market[Catalog.Goods.Length];
        for (int g = 0; g < m.Length; g++) m[g] = new Market { Price = 1.0 };
        return m;
    }

    private static void WithTables(Action a)
    {
        Instruments.SelectTables("capvan_s");
        try { a(); } finally { Instruments.SelectTables(null); }
    }

    /// <summary>旧の World.StateProfitShare の式の手書き（World.cs の移す前の 3 行と同じ順）。</summary>
    private static double OldShare(double built, double scale, double[]? ls)
    {
        double f = built > 1e-9 ? Math.Min(1.0, built / Math.Max(scale, 1e-9)) : 0.0;
        if (ls is { Length: 5 }) f += (1.0 - f) * ls[4];
        return f;
    }

    [Fact]
    public void Tsk1_国の取り分は旧の式とビットで一致し席は足して合う()
    {
        double[] king3 = [0, 0, 0, 0, 0.3], king4 = [0.1, 0.2, 0.1, 0.1, 0.4];
        (double built, double scale, double[]? ls)[] boards =
        [
            (0, 4, null), (2, 4, null), (4, 4, null), (6, 4, null), (3, 0, null), (0, 4, king3), (2, 4, king4), (5e-10, 4, null), (1.7, 3.1, king4),
        ];
        int n = 0;
        foreach (var (built, scale, ls) in boards)
        {
            var p = new Producer { GoodId = Catalog.FlourId, BuiltScale = built, Scale = scale, LandShares = ls, OwnerPopIndex = 3 };
            double want = OldShare(built, scale, ls);
            var h = FactoryEquipment.Holdings(p);
            Assert.Equal(BitConverter.DoubleToInt64Bits(want), BitConverter.DoubleToInt64Bits(h.StateShare));
            Assert.Equal(BitConverter.DoubleToInt64Bits(want), BitConverter.DoubleToInt64Bits(World.StateProfitShare(p)));
            Assert.Equal(built, h.StateSeats);
            Assert.Equal(3, h.OwnerPop);
            if (built <= scale) Assert.Equal(scale, h.StateSeats + h.PrivateSeats, 12);   // 国の席＋民間の席＝Scale
            else Assert.Equal(0.0, h.PrivateSeats);   // 国が席より多い盤面でも民間の席は負にならない
            n++;
        }
        Assert.Equal(9, n);   // 対照：調べた盤面の数
        // 王の枠の足しが効く盤面（旧の式から王の枠の足しを外した値と食い違う）
        var k = new Producer { GoodId = Catalog.FlourId, BuiltScale = 2, Scale = 4, LandShares = king4 };
        Assert.True(Math.Abs(FactoryEquipment.Holdings(k).StateShare - 0.5) > 0.1, "対照：王の枠で 0.5 から動く");
    }

    /// <summary>資本家の層 0 と、席の道の小麦粉の工場 1 つ（席 Scale・前の環の帳 revenue−cost）だけの盤面。</summary>
    private static (World w, Region r, Producer p, double P) Board(double scale, double revenue, double cost, double built = 0, bool counted = true)
    {
        var cap = new Pop { Size = 100, ClassId = PopClass.Capitalist, RemainingBudget = 0 };
        var p = new Producer { GoodId = Catalog.FlourId, BuysLabor = true, OwnerPopIndex = 0, Output = 4, Scale = scale, BuiltScale = built, LastRevenue = revenue, LastCost = cost };
        var r = new Region { Name = "盤", Markets = Markets(), Pops = [cap], InvestorPopIndex = 0, Producers = [p], SlotsPlaced = true };
        var w = new World([r], new Coefficients());
        var c = w.Coef;
        Assert.Equal(counted, FactoryEquipment.SignalCounts(p, c, r.SlotsPlaced));   // 対照：信号に数える工場かどうか
        double P = FactoryEquipment.SlotBundleCount(c) * EconomyStep.BundleCost(r, c) * (1.0 + c.ConstructionLaborWageFrac);
        Assert.True(P > 0);
        return (w, r, p, P);
    }

    [Fact]
    public void Tsk2_信号は前の環の帳に後から届いた代金を足した値()
    {
        WithTables(() =>
        {
            var (w, r, p, P) = Board(2.0, 9, 3);
            Instruments.CapvanAlloc(w, p, 5.0, 1.0, 9, 3);   // 他州と外国への売りの代金 5・工賃 1（帳へは載せていない＝帳の値は revBefore と同じ）
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            double pi = (9.0 - 3.0) + (5.0 - 1.0);   // 前の環の帳 6 ＋ 後から届いた代金の分 4
            double h = w.GovBondRatePerYear.Value / 12.0;
            Assert.Equal(1.0, a[Col("sigCellN")]);
            Assert.Equal(pi, a[Col("sigProfit")], 12);
            Assert.Equal(2.0, a[Col("sigSeats")], 12);
            Assert.Equal(pi - h * (2.0 * P), a[Col("sigNet")], 9);
            Assert.Equal(pi - h * (2.0 * P), a[Col("sigWant")], 9);
            Assert.True(a[Col("sigNet")] > 0 && Math.Abs(pi - 6.0) > 1, "対照：載せる前の帳 6 とは違う盤面");
        });
    }

    [Fact]
    public void Tsk3_ハードルは国債の利回りを月へ直した値()
    {
        WithTables(() =>
        {
            var (w, r, p, P) = Board(2.0, 9, 3);
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            double hMonth = w.GovBondRatePerYear.Value / 12.0;
            double hYear = w.GovBondRatePerYear.Value;
            Assert.True(hYear > 0, "対照：利回りが正");
            Assert.Equal(6.0 - hMonth * 2.0 * P, a[Col("sigNet")], 9);
            Assert.True(Math.Abs((6.0 - hYear * 2.0 * P) - a[Col("sigNet")]) > 1e-6, "対照：年の利回りのままなら違う値");
            // 損の盤面：信号が h を下回る（e＜0）州×財は sigBelowN に数え、望みは 0
            var (w2, r2, p2, P2) = Board(2.0, 3, 9);
            Instruments.PreEconomy(w2, r2);
            var b = Instruments.CapvanAcc(w2, 0);
            Assert.Equal(1.0, b[Col("sigBelowN")]);
            Assert.Equal(0.0, b[Col("sigWant")]);
            Assert.True(b[Col("sigNet")] < 0);
        });
    }

    [Fact]
    public void Tsk4_席が0の州と財は信号なしで数えない()
    {
        var empty = new FactoryEquipment.SignalAcc();
        Assert.True(double.IsNaN(FactoryEquipment.SignalExcess(in empty, 2.0, 0.01)));
        WithTables(() =>
        {
            var (w, r, p, P) = Board(0.0, 9, 3, counted: false);   // 席 0（Scale＝0）の工場しか無い
            Assert.False(FactoryEquipment.SignalCounts(p, w.Coef, r.SlotsPlaced));
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            Assert.Equal(0.0, a[Col("sigCellN")]);
            Assert.Equal(0.0, a[Col("sigNet")]);
            // 同じ州に席のある別の財（小麦粉でない財）が加わると、その財だけが数えに入る
            var q = new Producer { GoodId = Catalog.CementId, BuysLabor = true, OwnerPopIndex = 0, Output = 1, Scale = 1.0, LastRevenue = 2, LastCost = 1 };
            r.Producers = [p, q];
            Instruments.PreEconomy(w, r);
            Assert.Equal(1.0, Instruments.CapvanAcc(w, 0)[Col("sigCellN")]);
        });
    }

    [Fact]
    public void Tsk5_国営の席が0から正になった月だけ数える()
    {
        WithTables(() =>
        {
            var (w, r, p, P) = Board(2.0, 9, 3, built: 0);
            Instruments.PreEconomy(w, r);   // 最初に見た月（国営なし）
            Assert.Equal(0.0, Instruments.CapvanAcc(w, 0)[Col("stateNewN")]);
            p.BuiltScale = 1.0;
            Instruments.PreEconomy(w, r);   // 0→正
            Assert.Equal(1.0, Instruments.CapvanAcc(w, 0)[Col("stateNewN")]);
            Instruments.PreEconomy(w, r);   // 続く月
            Assert.Equal(1.0, Instruments.CapvanAcc(w, 0)[Col("stateNewN")]);
            p.BuiltScale = 0; Instruments.PreEconomy(w, r);
            p.BuiltScale = 1.0; Instruments.PreEconomy(w, r);   // 建て直し＝もう 1 件
            Assert.Equal(2.0, Instruments.CapvanAcc(w, 0)[Col("stateNewN")]);
        });
    }

    [Fact]
    public void Tsk6_消した列は見出しに無く足した列は右端に順どおりにある()
    {
        var names = Instruments.CapvanColNames;
        foreach (var gone in new[] { "sSum", "sSqSum", "sSmSum", "sSmSqSum", "sSwing", "sSwingSm", "cnLostJoint", "cnLostChill", "cnLostAll", "cnChillN", "cnLostAbsorb" }) Assert.DoesNotContain(gone, names);
        string[] added = ["sigCellN", "sigSeats", "sigFillSeats", "sigProfit", "sigWant", "sigNet", "sigBelowN", "stateNewN"];
        Assert.Equal(added, names.Skip(43).Take(added.Length).ToArray());   // (1920) c269cv：信号の 8 列は 43〜50 に順どおり（右端の列は (1920) の列＝CapvanInstrumentTests T10 が末尾の名を見る）
        Assert.Equal(94, names.Length);   // (1789) c235el で 52→51・(1920) c269cv で右端に 48 列を足して 99・(1931) c272js で株式会社の列 cnLostJoint を消して 98・(2220) c342lf で没収の恐れの列 3 本（cnLostChill・cnLostAll・cnChillN）を消して 95・線 fx/invest で吸収の掛け算の列 cnLostAbsorb を消して 94
        Assert.Equal(names.Length, names.Distinct().Count());
    }
}
