using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1736) 線 c219ci：計器 capvan_s（資本家の損を代金の後で・建設の払い・本当の限界費用・上下水道の持ち主の予算）の番人。事前登録 measurements/m1736_20261209_prereg_ci.txt。
/// T1＝盤面を試験の中で置いて各列が手計算と一致。T2＝列の数＝見出しの数。T3＝計器を切ると表が出ない。T4＝計器の有無で本体の欄がビットで同じ。T5＝計器が本体の欄を書かない（ソースの走査）。
/// </summary>
[Collection("Instruments")]
public class CapvanInstrumentTests
{
    private static Market[] Markets()
    {
        var m = new Market[Catalog.Goods.Length];
        for (int g = 0; g < m.Length; g++) m[g] = new Market { Price = 1.0 };
        return m;
    }

    private static int Col(string name) => Array.IndexOf(Instruments.CapvanColNames, name);

    /// <summary>手計算の盤面（月の積みだけ）。資本家の層 0・非資本家の層 1。</summary>
    private static (World w, Region r) Board()
    {
        var cap = new Pop { Size = 100, ClassId = PopClass.Capitalist, RemainingBudget = 0 };
        cap.PaidPerMonth = new MoneyPerMonth(50);
        var other = new Pop { Size = 100, ClassId = PopClass.Peasant, RemainingBudget = 10 };
        var mk = Markets();
        mk[Catalog.WheatId].Price = 1.5;
        mk[Catalog.CementId].LastRation = new Share(0); mk[Catalog.CementId].Stock = 5;
        var r = new Region { Name = "盤", Markets = mk, Pops = [cap, other], InvestorPopIndex = 0 };
        // P1 赤字（売りの代金なし）・それ以外の工場＝oth
        var p1 = new Producer { GoodId = Catalog.FlourId, BuysLabor = true, OwnerPopIndex = 0, Output = 5, LastRevenue = 10, LastCost = 15 };
        // P2 地の作り手：前＝(15−10)−(11−2)＝−4・売りの代金 10 から賃金 2 を引いて後＝+4（黒字に変わる）
        var p2 = new Producer { GoodId = Catalog.WheatId, IsRgo = true, OwnerPopIndex = 0, Output = 3, LastRevenue = 15, LastCost = 11 };
        // P4 値段 1.0＜本当の限界費用 0.2×物価水準＋小麦 1.5×1.0・生の限界費用 0.2＜値段（食い違う）
        var p4 = new Producer { GoodId = Catalog.FlourId, OwnerPopIndex = 0, Output = 2, MarginalCost = 0.2, Inputs = [new Input(Catalog.WheatId, 1.0)] };
        // P5 上下水道の錠の月：産出 0・望み 3・持ち主の残りの予算 0・投入のセメントは配り率 0 で在庫が正・損 3（役務の段）
        var p5 = new Producer { GoodId = Catalog.InfrastructureId, OwnerPopIndex = 0, Output = 0, DesiredOutput = 3, LastRevenue = 0, LastCost = 3, Inputs = [new Input(Catalog.CementId, 0.4)] };
        // P6 電化インフラの錠の月：持ち主は予算がある層・投入なし
        var p6 = new Producer { GoodId = Catalog.ElecInfraId, OwnerPopIndex = 1, Output = 0, DesiredOutput = 1 };
        // P7 ガスの錠の月：持ち主は予算がある層（予算の符号を逆にすると P6・P7 が数えに入り P5 が抜ける＝数が 1 から 2 に変わる）
        var p7 = new Producer { GoodId = Catalog.GasId, OwnerPopIndex = 1, Output = 0, DesiredOutput = 2 };
        r.Producers = [p1, p2, p4, p5, p6, p7];
        var w = new World([r], new Coefficients());
        return (w, r);
    }

    private static void WithTables(Action a)
    {
        Instruments.SelectTables("capvan_s");
        try { a(); } finally { Instruments.SelectTables(null); }
    }

    [Fact]
    public void T1_各列が手計算と一致する()
    {
        WithTables(() =>
        {
            var (w, r) = Board();
            Instruments.CapvanAlloc(w, r.Producers[1], 10, 2, 5, 9);   // P2 の売りの代金（載せる前の欄 5・9）
            Instruments.CapvanBuild(w, r, 3, 7);                      // 建設 1 回（建てた量 3・払い 7）
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            double cpl = w.CostPriceLevel;
            void Eq(string c, double e) => Assert.True(Math.Abs(a[Col(c)] - e) < 1e-9, $"{c}：期待 {e}・実際 {a[Col(c)]}");
            Eq("months", 1);
            // (a) 前＝P1 5（その他）・P2 4（地）・P5 3（役務）／後＝P1 5・P5 3（P2 は黒字に変わる）
            Eq("lossOldN", 3); Eq("lossNewN", 2);
            Eq("lossOldOth", 5); Eq("lossOldRgo", 4); Eq("lossOldSvc", 3); Eq("lossOldSeat", 0);
            Eq("lossNewOth", 5); Eq("lossNewRgo", 0); Eq("lossNewSvc", 3); Eq("lossNewSeat", 0);
            Eq("lossOldStateReg", 0); Eq("lossNewStateReg", 0);
            // (b)
            Eq("capCons", 7); Eq("capConsBuilt", 3); Eq("capPaidAll", 50); Eq("consMonths", 1);
            // (c) 産出が正の作り手＝P1・P2・P4。P4 だけが値段＜本当の限界費用（0.2×物価水準＋1.5）で、生の限界費用 0.2 では食い違う
            Eq("pmN", 3); Eq("belowTrueN", 1); Eq("belowTrueOut", 2.0 * 1.0); Eq("belowRawN", 0); Eq("mismatchN", 1);
            Assert.True(0.2 * cpl + 1.5 > 1.0, "対照：物価水準が極端でない");
            // (d) 錠の月＝P5（上下水道）・P6（電化インフラ）・P7（ガス）
            Eq("lockN", 3); Eq("lockSewer", 1); Eq("lockElec", 1); Eq("lockGas", 1); Eq("lockBankruptN", 0);
            Eq("lockOwnerBudgetN", 1); Eq("lockInputBlockedN", 1);
            // 植民地格の積みは空
            Assert.All(Instruments.CapvanAcc(w, 1), v => Assert.Equal(0.0, v));
            // 次の月は払い・建設の保留が空・売りの代金の写しが 0 へ戻る＝P2 は前後とも損でない（帳そのまま 15−11）
            Instruments.PreEconomy(w, r);
            var b = Instruments.CapvanAcc(w, 0);
            Assert.Equal(2.0, b[Col("months")]);
            Assert.Equal(7.0, b[Col("capCons")]);
            Assert.Equal(2.0, b[Col("lossOldN")] - a[Col("lossOldN")]);   // 2 か月目の損は P1・P5 だけ（P2 は写しが戻って帳のまま＋4）
        });
    }

    [Fact]
    public void T1b_国営の席を持つ州の損は国営の席の州の列にも入る()
    {
        WithTables(() =>
        {
            var (w, r) = Board();
            r.Producers[0].BuiltScale = 1.0;   // P1 を建てた量のある工場にする（国営の持分の有無は世界の口 StateUnitsOf が決める）
            bool state = w.StateUnitsOf(r.Producers[0], r) > 0;
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            Assert.True(state, "対照：盤面で国営の席が立つ");
            Assert.Equal(5.0 + 3.0, a[Col("lossOldStateReg")], 9);   // 州に国営の席が 1 つでもあれば、その州の資本家の損（P1 5・P5 3・この盤面は売りの代金なし＝P2 は黒字）が全て入る
        });
    }

    private static (MultiNationSim sim, string dir) Run(string tables, bool on, int quarters)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_capvan_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(on ? dir : null, on ? "*" : null);
        if (on) Instruments.SelectTables(tables);
        int every0 = Instruments.NgEveryYears; Instruments.NgEveryYears = 1;
        MultiNationSim sim;
        try
        {
            sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], 1789UL, _ => new UtilityAgent(), null);
            sim.DiplomacyFrozen = true;
            if (on) Instruments.Phase(sim, 1789UL, "open");
            sim.StartWarmup();
            if (on) Instruments.Phase(sim, 1789UL, "warm");
            try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); if (on) Instruments.Quarter(sim, 1789UL, q); } }
            finally { if (on) Instruments.Close(sim); }
        }
        finally { Instruments.NgEveryYears = every0; Instruments.SelectTables(null); Instruments.Configure(null, null); }
        return (sim, dir);
    }

    [Fact]
    public void T2_行の列の数は見出しの列の数と同じで表が出る()
    {
        var (_, dir) = Run("capvan_s", true, 4);
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "capvan_s1789.tsv"));
        Assert.True(lines.Length >= 3, "見出しと行：" + lines.Length);
        Assert.Equal(Instruments.CapvanHeaderText, lines[0]);
        Assert.Equal(5 + Instruments.CapvanColNames.Length, lines[0].Split('	').Length);
        for (int i = 1; i < lines.Length; i++) Assert.Equal(lines[0].Split('	').Length, lines[i].Split('	').Length);
        Assert.Contains(lines.Skip(1), l => l.Split('	')[4] == "home" && double.Parse(l.Split('	')[5 + Col("months")], System.Globalization.CultureInfo.InvariantCulture) > 0);
    }

    [Fact]
    public void T3_別の表だけを選ぶとcapvan_sは出ない()
    {
        var (_, dir) = Run("nation_s", true, 4);
        Assert.False(System.IO.File.Exists(System.IO.Path.Combine(dir, "capvan_s1789.tsv")));
        Assert.True(System.IO.Directory.GetFiles(dir, "nation_s*").Length > 0, "対照：選んだ表は出る");
    }

    private static List<long> Bits(MultiNationSim sim)
    {
        var bits = new List<long>();
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
        {
            foreach (var m in r.Markets) { bits.Add(BitConverter.DoubleToInt64Bits(m.Price)); bits.Add(BitConverter.DoubleToInt64Bits(m.Stock)); }
            foreach (var p in r.Producers) { bits.Add(BitConverter.DoubleToInt64Bits(p.Output)); bits.Add(BitConverter.DoubleToInt64Bits(p.LastRevenue)); bits.Add(BitConverter.DoubleToInt64Bits(p.LastCost)); }
            foreach (var p in r.Pops) { bits.Add(BitConverter.DoubleToInt64Bits(p.Savings.Value)); bits.Add(BitConverter.DoubleToInt64Bits(p.RemainingBudget)); }
        }
        return bits;
    }

    [Fact]
    public void T4_計器の有無で本体の欄がビットで同じ()
    {
        var (on, _) = Run("capvan_s", true, 4);
        var (off, _) = Run("capvan_s", false, 4);
        var a = Bits(on); var b = Bits(off);
        Assert.True(a.Count > 1000, "対照：比べた欄の数");
        Assert.Equal(a, b);
    }

    [Fact]
    public void T5_計器は本体の欄を書かない()
    {
        string src = System.IO.File.ReadAllText(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore", "Instruments", "InstrumentsCapvan.cs"));
        var rx = new System.Text.RegularExpressions.Regex(@"\.(Output|DesiredOutput|Savings|RemainingBudget|LastRevenue|LastCost|Price|Stock|PaidPerMonth|EarnedPerMonth|LastRation)\s*([-+*/]?=)(?!=)");
        var code = string.Join("\n", src.Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
        Assert.Empty(rx.Matches(code));
        Assert.Contains("MineralSelfCost", src);   // 対照：読んだのは本当の限界費用の入口
    }

    // === (1757) c225cv：足した列（損の分け・儲けの信号 s・ハードル h・月の振れ・門の時点の予算）。事前登録 measurements/m1757_20261210_prereg_cv.txt T6〜T9 ===

    /// <summary>資本家の層 0（貯蓄 savings）と、小麦 1.5 を投入に持つ小麦粉の作り手 1（産出 4・生の限界費用 0.2）だけの盤面。</summary>
    private static (World w, Region r, Producer p) LossBoard(double savings = 0)
    {
        var cap = new Pop { Size = 100, ClassId = PopClass.Capitalist, RemainingBudget = 0, Savings = new MoneyStock(savings) };
        var mk = Markets();
        mk[Catalog.WheatId].Price = 1.5;
        mk[Catalog.FlourId].Price = 1.0; mk[Catalog.FlourId].LastProduced = 8; mk[Catalog.FlourId].LastSold = 4;   // 売れ行き＝0.5
        var p = new Producer { GoodId = Catalog.FlourId, BuysLabor = true, OwnerPopIndex = 0, Output = 4, MarginalCost = 0.2, Inputs = [new Input(Catalog.WheatId, 1.0)], LastRevenue = 2, LastCost = 6 };
        var r = new Region { Name = "盤", Markets = mk, Pops = [cap], InvestorPopIndex = 0, Producers = [p] };
        return (new World([r], new Coefficients()), r, p);
    }

    [Fact]
    public void T6_損は値段の差の項と売れ残りの項と残りに分かれ和が損と合う()
    {
        WithTables(() =>
        {
            var (w, r, p) = LossBoard();
            double mc = 0.2 * w.CostPriceLevel + 1.5;   // 本当の限界費用（手の式）
            Assert.True(mc > 1.0, "対照：値段 1.0＜mc");
            // 前＝後（売りの代金なし）：損 4・売れた量 4×0.5＝2
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            void Eq(string c, double e) => Assert.True(Math.Abs(a[Col(c)] - e) < 1e-9, $"{c}：期待 {e}・実際 {a[Col(c)]}");
            double gap = (mc - 1.0) * 2.0, uns = (4.0 - 2.0) * mc;
            Eq("lossOldN", 1);
            Eq("lossGapOld", gap); Eq("lossUnsoldOld", uns); Eq("lossResidOld", 4.0 - gap - uns);
            Eq("lossGapNew", gap); Eq("lossUnsoldNew", uns); Eq("lossResidNew", 4.0 - gap - uns);
            Assert.True(uns > 0 && gap > 0, "対照：2 項とも正（旗 0＝全 0 の実装は落ちる）");
            Assert.True(Math.Abs(a[Col("lossGapOld")] + a[Col("lossUnsoldOld")] + a[Col("lossResidOld")] - (a[Col("lossOldSeat")] + a[Col("lossOldSvc")] + a[Col("lossOldRgo")] + a[Col("lossOldOth")])) < 1e-9, "和＝今の損の列");
        });
        WithTables(() =>
        {   // 売りの代金 1（賃金 0.5）が載った後：前＝−4・後＝−3.5・売れた量の後＝2＋1÷1＝3
            var (w, r, p) = LossBoard();
            p.LastRevenue = 3; p.LastCost = 6.5;
            Instruments.CapvanAlloc(w, p, 1.0, 0.5, 2, 6);
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            double mc = 0.2 * w.CostPriceLevel + 1.5;
            double gapN = (mc - 1.0) * 3.0, unsN = (4.0 - 3.0) * mc;
            Assert.True(Math.Abs(a[Col("lossGapNew")] - gapN) < 1e-9, "後の値段の差の項");
            Assert.True(Math.Abs(a[Col("lossUnsoldNew")] - unsN) < 1e-9, "後の売れ残りの項");
            Assert.True(Math.Abs(a[Col("lossResidNew")] - (3.5 - gapN - unsN)) < 1e-9, "後の残り");
            Assert.True(Math.Abs(a[Col("lossGapOld")] - (mc - 1.0) * 2.0) < 1e-9, "前は載せた分を引いた売れ行きのまま");
        });
    }

    /// <summary>席の道の工場（資本家・席 2・前の月の売上 9・費用 3）の盤面。席の置き済み・席の道の旗は既定で立つ。</summary>
    private static (World w, Region r, Producer p, double P) SeatBoard()
    {
        var (w, r, p) = LossBoard();
        r.SlotsPlaced = true; p.Scale = 2.0; p.LastRevenue = 9; p.LastCost = 3;
        var c = w.Coef;
        Assert.True(FactoryEquipment.SeatUnits(p, c, r.SlotsPlaced), "対照：席の道");
        double P = FactoryEquipment.SlotBundleCount(c) * EconomyStep.BundleCost(r, c) * (1.0 + c.ConstructionLaborWageFrac);
        Assert.True(P > 0 && Math.Abs(P - 1.0) > 1e-6);
        return (w, r, p, P);
    }

    [Fact]
    public void T7_儲けの信号と平滑とハードルが手の算術と合う()
    {
        WithTables(() =>
        {
            var (w, r, p, P) = SeatBoard();
            var c = w.Coef;
            double s1 = (9.0 - 3.0) / (2.0 * P);
            double h = w.GovBondRatePerYear.Value / 12.0;
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            void Eq(string n, double e) => Assert.True(Math.Abs(a[Col(n)] - e) < 1e-9 * Math.Max(1, Math.Abs(e)), $"{n}：期待 {e}・実際 {a[Col(n)]}");
            Eq("sN", 1); Eq("sSeats", 2.0); Eq("sProfit", 6.0); Eq("sDen", 2.0 * P);
            Eq("sSum", s1); Eq("sSqSum", s1 * s1); Eq("sSmSum", s1); Eq("sSmSqSum", s1 * s1);   // 初回は平滑あり＝s
            Eq("hSum", h);
            Eq("sAboveH", s1 > h ? 1 : 0); Eq("sSmAboveH", s1 > h ? 1 : 0);
            Assert.True(s1 > h, "対照：この盤面は s＞h（旗 0＝全 0 の実装は落ちる）");
            // 2 か月目：売上を 3 に変えて平滑あり＝Toward の式
            p.LastRevenue = 3;
            double s2 = (3.0 - 3.0) / (2.0 * P);
            double sm2 = s1 + c.FactoryMarginSmoothing * (s2 - s1);
            Instruments.PreEconomy(w, r);
            a = Instruments.CapvanAcc(w, 0);
            Eq("sN", 2); Eq("sSum", s1 + s2); Eq("sSmSum", s1 + sm2); Eq("sSmSqSum", s1 * s1 + sm2 * sm2);
            Eq("sAboveH", 1);   // 2 か月目の s＝0＜h
        });
    }

    [Fact]
    public void T8_月の振れは前の月との差の絶対値で平滑ありは小さい()
    {
        WithTables(() =>
        {
            var (w, r, p, P) = SeatBoard();
            double s1 = 6.0 / (2.0 * P), s2 = 0.0;
            double sm2 = s1 + w.Coef.FactoryMarginSmoothing * (s2 - s1);
            Instruments.PreEconomy(w, r);
            Assert.Equal(0.0, Instruments.CapvanAcc(w, 0)[Col("sSwingN")]);   // 前の月が無い
            p.LastRevenue = 3;
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            Assert.Equal(1.0, a[Col("sSwingN")]);
            Assert.True(Math.Abs(a[Col("sSwing")] - Math.Abs(s2 - s1)) < 1e-9, "平滑なしの振れ");
            Assert.True(Math.Abs(a[Col("sSwingSm")] - Math.Abs(sm2 - s1)) < 1e-9, "平滑ありの振れ");
            Assert.True(a[Col("sSwingSm")] < a[Col("sSwing")], "対照：平滑ありは振れが小さい");
        });
    }

    [Fact]
    public void T9_門の時点の予算が正の持ち主は止まった数に入らない()
    {
        WithTables(() =>
        {
            // 上下水道の錠の月の作り手 3：持ち主＝貯蓄 100 の層・貯蓄 0 の層・貯蓄 −5 の層（どれも月の頭の RemainingBudget は 0＝前の月に使い切った後）
            Pop Own(double sav) => new Pop { Size = 10, ClassId = PopClass.Peasant, RemainingBudget = 0, Savings = new MoneyStock(sav) };
            var mk = Markets();
            Producer Lock(int owner) => new Producer { GoodId = Catalog.InfrastructureId, OwnerPopIndex = owner, Output = 0, DesiredOutput = 3 };
            var r = new Region { Name = "盤", Markets = mk, Pops = [Own(100), Own(0), Own(-5)], InvestorPopIndex = -1, Producers = [Lock(0), Lock(1), Lock(2)] };
            var w = new World([r], new Coefficients());
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            Assert.Equal(3.0, a[Col("lockN")]);
            Assert.Equal(3.0, a[Col("lockOwnerBudgetN")]);       // 月の頭の値＝3 つとも 0 以下
            Assert.Equal(2.0, a[Col("lockOwnerBudgetGateN")]);   // 門の時点の値＝貯蓄 100 の持ち主は発注を払える＝数えない
        });
        WithTables(() =>
        {   // 投資家の層は貯蓄×(1−投資の枠)＝正なら数えない・資本の財が範囲内で CapitalEnabled の時だけ枠を引く
            var inv = new Pop { Size = 10, ClassId = PopClass.Capitalist, RemainingBudget = 0, Savings = new MoneyStock(100) };
            var r = new Region { Name = "盤", Markets = Markets(), Pops = [inv], InvestorPopIndex = 0, CapitalEnabled = true, Producers = [new Producer { GoodId = Catalog.GasId, OwnerPopIndex = 0, Output = 0, DesiredOutput = 1 }] };
            var w = new World([r], new Coefficients());
            Instruments.PreEconomy(w, r);
            Assert.Equal(0.0, Instruments.CapvanAcc(w, 0)[Col("lockOwnerBudgetGateN")]);
            Assert.Equal(1.0, Instruments.CapvanAcc(w, 0)[Col("lockN")]);
        });
    }
}
