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
        // P6 ガスの 2 本目の錠の月：持ち主は予算がある層・投入なし（(1789) c235el 電化インフラを財ごと消したので、同じ形の作り手をガスで置いた＝錠の数 3 は保つ）
        var p6 = new Producer { GoodId = Catalog.GasId, OwnerPopIndex = 1, Output = 0, DesiredOutput = 1 };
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
            // (d) 錠の月＝P5（上下水道）・P6 と P7（ガス）。(1789) c235el 列 lockElec は電化インフラごと消した
            Eq("lockN", 3); Eq("lockSewer", 1); Eq("lockGas", 2); Eq("lockBankruptN", 0);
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
            Eq("hSum", h);
            Eq("sAboveH", s1 > h ? 1 : 0); Eq("sSmAboveH", s1 > h ? 1 : 0);
            Assert.True(s1 > h, "対照：この盤面は s＞h（旗 0＝全 0 の実装は落ちる）");
            // 2 か月目：売上を 3 に変えて平滑あり＝Toward の式
            p.LastRevenue = 3;
            double s2 = (3.0 - 3.0) / (2.0 * P);
            double sm2 = s1 + c.FactoryMarginSmoothing * (s2 - s1);
            Instruments.PreEconomy(w, r);
            a = Instruments.CapvanAcc(w, 0);
            Eq("sN", 2); Eq("sSmAboveH", 1 + (sm2 > h ? 1 : 0));   // 1 か月目の分と 2 か月目の分の和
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
            Assert.True(a[Col("sSwingN")] > 0 && Math.Abs(sm2 - s1) < Math.Abs(s2 - s1), "対照：平滑ありは振れが小さい（振れの列は (1787) で消した＝数だけ残す）");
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

    // === (1920) c269cv：湧いた量・錠の内訳・建設を削る掛け算の列。事前登録 measurements/m1920_20261215_prereg_cv.txt。突然変異 M1〜M6 の出力は measurements/m1920_20261215_mut_cv.txt ===

    private static Pop Own(double sav, double size = 10, int cls = PopClass.Peasant) => new Pop { Size = size, ClassId = cls, RemainingBudget = 0, Savings = new MoneyStock(sav) };

    private static Producer Lk(int good, int owner, double desired, params int[] inputs)
        => new Producer { GoodId = good, OwnerPopIndex = owner, Output = 0, DesiredOutput = desired, Inputs = inputs.Select(g => new Input(g, 0.4)).ToList() };

    [Fact]
    public void T10_湧いた量は産出と投入の充足の欠けの値打ち()
    {
        WithTables(() =>
        {
            Assert.Equal(Col("spawnVal") + 1, Col("lkN"));
            Assert.Equal(Col("cnSkipN"), Instruments.CapvanColNames.Length - 1);
            Assert.Equal(Col("lkStk2") + 16, Col("lkStk2Sw"));
            var mk = Markets(); mk[Catalog.FlourId].Price = 2.0; mk[Catalog.WheatId].Price = 1.5;
            // 配り率 0.5 の作り手：産出 4・値段 2 → 産出の値打ち 8・湧いた量 0.5×4×2＝4。投入なしの作り手（充足は既定の 1）は湧かない（産出 3×1.5＝4.5）
            var a1 = new Producer { GoodId = Catalog.FlourId, OwnerPopIndex = 0, Output = 4, LastInputFill = 0.5, Inputs = [new Input(Catalog.WheatId, 1.0)] };
            var a2 = new Producer { GoodId = Catalog.WheatId, IsRgo = true, OwnerPopIndex = 0, Output = 3 };
            var r = new Region { Name = "盤", Markets = mk, Pops = [Own(100)], InvestorPopIndex = -1, Producers = [a1, a2] };
            var w = new World([r], new Coefficients());
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            Assert.Equal(12.5, a[Col("outVal")], 9); Assert.Equal(8.0, a[Col("outValInp")], 9); Assert.Equal(4.0, a[Col("spawnVal")], 9);
        });
    }

    [Fact]
    public void T11_錠の内訳は互いに重ならず在庫ありを重ねる()
    {
        WithTables(() =>
        {
            var mk = Markets();
            mk[Catalog.CementId].LastRation = new Share(0); mk[Catalog.CementId].Stock = 5;       // 在庫あり（配り率 0 かつ在庫が正）
            mk[Catalog.WheatId].LastRation = new Share(1); mk[Catalog.WheatId].Stock = 5;         // 在庫なし（配り率 1）
            var seat0 = Lk(Catalog.FlourId, 1, 0, Catalog.CementId); seat0.BuysLabor = true; seat0.Scale = 0;
            var closed = Lk(Catalog.FlourId, 0, 3, Catalog.CementId); closed.SiteRow = 0; closed.SiteFound = false;   // 発見の門が閉じている
            var bank = Lk(Catalog.FlourId, 0, 3, Catalog.CementId); bank.Bankrupt = true;
            var run = Lk(Catalog.FlourId, 0, 3, Catalog.CementId); run.Output = 2;                // 産出あり
            var r = new Region
            {
                Name = "盤", Markets = mk, Pops = [Own(100), Own(0)], InvestorPopIndex = -1, SlotsPlaced = true,
                Producers =
                [
                    Lk(Catalog.FlourId, 0, 3, Catalog.CementId),                  // A ニ（予算は正）×在庫あり
                    Lk(Catalog.FlourId, 1, 3, Catalog.CementId),                  // B ハ（予算≦0）×在庫あり
                    Lk(Catalog.FlourId, -1, 3, Catalog.CementId),                 // C ロ（持ち主なし）×在庫あり
                    Lk(Catalog.FlourId, 1, 0, Catalog.CementId),                  // D イ（作る意思 0）×在庫あり
                    Lk(Catalog.InfrastructureId, 1, 3, Catalog.CementId),         // E ハ×在庫あり・上下水道
                    seat0,                                                         // H 席 0＝意思は判定せず・予算≦0×在庫あり
                    Lk(Catalog.FlourId, 0, 3, Catalog.WheatId),                   // I ニ・在庫なし
                    closed, bank, run,                                             // 候補に入らない 3 つ
                ],
            };
            var w = new World([r], new Coefficients());
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            void Eq(string c, double e) => Assert.True(Math.Abs(a[Col(c)] - e) < 1e-9, $"{c}：期待 {e}・実際 {a[Col(c)]}");
            Eq("lkN", 7); Eq("lkNoWill", 1); Eq("lkNoOwner", 1); Eq("lkBudget0", 2); Eq("lkBudgetPos", 2); Eq("lkS0NoOwner", 0); Eq("lkS0Budget0", 1); Eq("lkS0BudgetPos", 0);
            Assert.Equal(a[Col("lkN")], new[] { "lkNoWill", "lkNoOwner", "lkBudget0", "lkBudgetPos", "lkS0NoOwner", "lkS0Budget0", "lkS0BudgetPos" }.Sum(n => a[Col(n)]));
            Eq("lkNoWillStk", 1); Eq("lkNoOwnerStk", 1); Eq("lkBudget0Stk", 2); Eq("lkBudgetPosStk", 1); Eq("lkS0NoOwnerStk", 0); Eq("lkS0Budget0Stk", 1); Eq("lkS0BudgetPosStk", 0);
            Eq("lkNSw", 1); Eq("lkBudget0Sw", 1); Eq("lkBudget0StkSw", 1); Eq("lkNoWillSw", 0); Eq("lkBudgetPosSw", 0);
            Eq("lkStk2", 0);
        });
    }

    [Fact]
    public void T12_在庫ありの錠が2か月以上続いた月だけ数える()
    {
        WithTables(() =>
        {
            var mk = Markets(); mk[Catalog.CementId].LastRation = new Share(0); mk[Catalog.CementId].Stock = 5;
            var r = new Region { Name = "盤", Markets = mk, Pops = [Own(0)], InvestorPopIndex = -1, Producers = [Lk(Catalog.FlourId, 0, 3, Catalog.CementId)] };
            var w = new World([r], new Coefficients());
            double S2() => Instruments.CapvanAcc(w, 0)[Col("lkStk2")];
            Instruments.PreEconomy(w, r); Assert.Equal(0.0, S2());      // 1 月目は続きではない
            Instruments.PreEconomy(w, r); Assert.Equal(1.0, S2());      // 2 月目＝続き
            mk[Catalog.CementId].Stock = 0;                              // 在庫なしを挟む
            Instruments.PreEconomy(w, r); Assert.Equal(1.0, S2());
            mk[Catalog.CementId].Stock = 5;
            Instruments.PreEconomy(w, r); Assert.Equal(1.0, S2());      // 数え直し＝また 1 月目
            Instruments.PreEconomy(w, r); Assert.Equal(2.0, S2());
        });
    }

    [Fact]
    public void T13_持ち主の1人あたりの貯蓄の負の深さ()
    {
        WithTables(() =>
        {
            var r = new Region { Name = "盤", Markets = Markets(), Pops = [Own(-5, 10), Own(-20, 4, PopClass.Capitalist), Own(7)], InvestorPopIndex = -1, Producers = [Lk(Catalog.FlourId, 0, 3, Catalog.CementId), Lk(Catalog.FlourId, 2, 3, Catalog.CementId)] };
            var w = new World([r], new Coefficients());
            Instruments.PreEconomy(w, r);
            var a = Instruments.CapvanAcc(w, 0);
            Assert.Equal(1.0, a[Col("ownNegCandN")]); Assert.Equal(0.5, a[Col("ownNegCandSum")], 9);   // 持ち主 0＝−5÷10
            Assert.Equal(1.0, a[Col("capNegN")]); Assert.Equal(5.0, a[Col("capNegSum")], 9);           // 資本家の層＝−20÷4
        });
    }

    [Fact]
    public void T14_冷えと吸収の掛け算が削る建設の量は手計算と一致する()
    {
        WithTables(() =>
        {
            var r = new Region { Name = "盤", Markets = Markets(), Pops = [Own(1)], InvestorPopIndex = 0, Producers = [] };
            var w = new World([r], new Coefficients());
            // 1 月目：単価 2・望み 10・予算（冷え後）4 単位・冷えの前の予算 16 円（＝8 単位）・吸収 0.5 → 建った 4。冷えを外すと min(10, 8)＝8・両方を外すと min(20, 8)＝8（(1931) c272js 株式会社の因子を消した）
            r.SeizureChill = 0.5;
            Instruments.CapvanBudget(w, r, 16); Instruments.CapvanConsRegion(w, r, 10, 4, 2, 4); Instruments.CapvanConsTerms(w, r, 0.5);
            // 2 月目：望み 3・予算 10 単位・冷えの前 40 円（＝20 単位）・建った 3。吸収を外すと min(6, 10)＝6・両方を外すと min(6, 20)＝6
            r.SeizureChill = 0;
            Instruments.CapvanBudget(w, r, 40); Instruments.CapvanConsRegion(w, r, 3, 10, 2, 3); Instruments.CapvanConsTerms(w, r, 0.5);
            var a = Instruments.CapvanAcc(w, 0);
            void Eq(string c, double e) => Assert.True(Math.Abs(a[Col(c)] - e) < 1e-9, $"{c}：期待 {e}・実際 {a[Col(c)]}");
            Eq("cnMonths", 2); Eq("cnDesired", 26); Eq("cnBuilt", 14); Eq("cnChillN", 1); Eq("cnSkipN", 0);
            Eq("cnLostChill", 8); Eq("cnLostAbsorb", 6); Eq("cnLostAll", 14);   // 冷えと吸収を外す＝(8−4)×2＋(6−3)×2
            // 吸収が 0（解けない）月：数えるのは月と量だけ・掛け算の列は動かさず skip に入る
            Instruments.CapvanBudget(w, r, 40); Instruments.CapvanConsRegion(w, r, 3, 10, 2, 3); Instruments.CapvanConsTerms(w, r, 0.0);
            a = Instruments.CapvanAcc(w, 0);
            Eq("cnMonths", 3); Eq("cnSkipN", 1); Eq("cnLostAbsorb", 6); Eq("cnLostAll", 14);
        });
    }
}
