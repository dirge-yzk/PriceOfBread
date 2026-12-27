using System.Globalization;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>AI の近代化と外国の資本が読む〈工場の儲けの信号〉の番人（設計 D:/PoB_work/spare_1205/root1226_modernsignal.md）。
/// AI の信号＝稼ぎ÷(稼ぎ＋値打ち×(国債の利回り＋傷み))・外国の資本が比べる率＝12×[(信用×(儲け＋見込み)−損)÷値打ち−傷み]。
/// 盤：英の 1 州だけに工場を置く（ほかの工場は全て倒産＝数えない）。建造物 2・機械 3 の値段＝束の費用 2.3969×2＋0.15×3＝5.2438、工賃を足して ×1.67。国債の利回り 1 年 2.4%＝月 0.002・傷み 0.003。期待は手の数。</summary>
[Collection("Instruments")]
public class FactorySignalTests
{
    /// <summary>工場 1 つ：スロットの数・国の持分・先月の儲け（負は損。単位＝1 スロットの値段）。</summary>
    internal sealed record F(double Slots, double State, double Profit);
    private static readonly F A = new(20, 5, 0.5), B = new(5, 0, -0.1);   // 民間の取り分は甲 0.75・乙 1

    private static void Is(double want, double got, string what, double tol = 1e-12) => Assert.True(Math.Abs(want - got) <= tol, $"{what}：手の数 {want}・実際 {got}");

    /// <summary>盤を作る。返り＝国・工場の州・1 スロットの値段。</summary>
    private static (World W, Region R, double P) Board(params F[] fs)
    {
        var w = FactorySlotLinkTests.Make(1.5).World; w.WarmupFrozen = false; w.GovBondRatePerYear = new RatePerYear(0.024);
        return Put(w, fs);
    }

    internal static (World W, Region R, double P) Put(World w, params F[] fs)
    {
        var r = w.Regions.First(x => x.CapitalEnabled && x.InvestorPopIndex >= 0 && x.Producers.Count(p => FactoryEquipment.Eligible(p) && Discovery.Gate(x, p) > 0) >= 4);
        foreach (var x in w.Regions) foreach (var p in x.Producers) if (FactoryEquipment.Eligible(p)) { p.Bankrupt = true; p.LastRevenue = p.LastCost = 0; }
        r.SlotsPlaced = true; r.Markets[Catalog.BuildingId].Price = 2; r.Markets[Catalog.MachineryId].Price = 3;
        double price = FactoryEquipment.SlotBundleCount(w.Coef) * 5.2438 * 1.67;
        var open = r.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0).ToList();
        for (int i = 0; i < fs.Length; i++)
        {
            var p = open[i]; p.Bankrupt = false; p.Scale = fs[i].Slots; p.BuiltScale = fs[i].State; p.LastInputFill = 1; p.Output = 0;
            p.LastRevenue = 1000 * price + fs[i].Profit * price; p.LastCost = 1000 * price;
        }
        return (w, r, price);
    }

    [Fact]
    public void 手の数_AIの信号は工場の全部を数え_外国の資本の率は民間の取り分だけを数える()
    {
        var (w, _, p) = Board(A, B);
        var all = w.FactoryReturns(false); var pri = w.FactoryReturns(true);
        Is(0.5, all.Gains / p, "儲け（全部）", 1e-9); Is(0.1, all.Losses / p, "損（全部）", 1e-9); Is(25, all.Worth / p, "値打ち（全部）", 1e-9); Is(0, all.Est, "見込みは立たない");
        Is(0.375, pri.Gains / p, "儲け（民間）", 1e-9); Is(0.1, pri.Losses / p, "損（民間）", 1e-9); Is(20, pri.Worth / p, "値打ち（民間）", 1e-9);
        Is(0.4 / 0.525, w.FactoryPull(), "0.4÷(0.4＋25×0.005)", 1e-9);
        Is(0.084, pri.RatePerYear(0.8), "12×((0.8×0.375−0.1)÷20−0.003)", 1e-9);
        Is(0.129, pri.RatePerYear(1.0), "信用が満額", 1e-9);
    }

    /// <summary>1/2 が境：稼ぎが持つ費用（値打ち×0.005）とちょうど同じなら 1/2＝望みがちょうど傷みを埋める（工場が全部民間でお金が足りる時は、増えも減りもしない）。民間の建設の望み D÷(D＋δ×値打ち) と同じ値。</summary>
    [Theory]
    [InlineData(0.05, 0.5, false)]
    [InlineData(0.06, 0.06 / 0.11, true)]
    [InlineData(0.04, 0.04 / 0.09, false)]
    [InlineData(0.0, 0.0, false)]
    public void AIの信号は稼ぎが持つ費用と釣り合う所で半分(double profit, double want, bool grows)
    {
        var (w, r, p) = Board(new F(10, 0, profit)); var f = w.FactoryReturns(false);
        Is(want, f.Pull, "信号", 1e-9);
        if (profit != 0.05) Assert.Equal(grows, f.Grows);
        var gate = r.Producers.Select(x => Discovery.Gate(r, x)).ToArray(); var one = new double[r.Producers.Count];
        double d = FactoryEquipment.PrivateBuildMoney(r, new RatePerMonth(0.002), new RatePerMonth(0.003), gate, one, one, null).Money;
        Is(want, d / (d + 0.003 * f.Worth), "民間の建設の望み÷(望み＋傷みの建て直し)", 1e-9);
        Is(12 * (profit / 10 - 0.003), f.RatePerYear(1), "1 年の手取りの率", 1e-9);
    }

    /// <summary>損の国：AI の信号は 0（建てる側の望みと同じ数え方）。外国の資本の率は負＝切らない。信用が低いほど率が良く見える逆転が無い。</summary>
    [Fact]
    public void 損ばかりの国は_AIの信号が0で_外国の資本の率は負のまま_信用が落ちても良くならない()
    {
        var (w, _, _) = Board(B); var f = w.FactoryReturns(true);
        Assert.Equal(0.0, w.FactoryPull()); Assert.False(w.FactoryReturns(false).Grows);
        Is(12 * (-0.1 / 5 - 0.003), f.RatePerYear(1), "損の率", 1e-9); Is(f.RatePerYear(1), f.RatePerYear(0.5), "損は信用で割り引かない", 1e-12);
        var g = Board(A, B).W.FactoryReturns(true);
        Assert.True(g.RatePerYear(0.5) < g.RatePerYear(0.8) && g.RatePerYear(0.8) < g.RatePerYear(1.0), "信用が高いほど率が高い");
    }

    /// <summary>州ごとに引く：損の州は、ほかの州の儲けを消さない（AI の信号・民間の建設の望みと同じ）。外国の資本の率は国の全部の平均＝損も入る。</summary>
    [Fact]
    public void 損の州は稼ぎに入らず_値打ちには入る()
    {
        var (w, r, p) = Board(A, B); var other = w.Regions.FirstOrDefault(x => x != r && x.CapitalEnabled && x.InvestorPopIndex >= 0);
        var f = new World.FactoryReturn(0.5, 0.6, 0.5, 0, 25, 0.002, 0.003);   // 儲け 0.5 の州と損 0.6 の州
        Is(0.5 / 0.625, f.Pull, "0.5÷(0.5＋0.125)"); Is(12 * (-0.1 / 25 - 0.003), f.RatePerYear(1), "国の全部の率");
        if (other is null) return;
        var o = other.Producers.First(x => FactoryEquipment.Eligible(x) && Discovery.Gate(other, x) > 0); o.Bankrupt = false; o.Scale = 2; o.BuiltScale = 0; o.LastRevenue = 0; o.LastCost = 3 * p; other.SlotsPlaced = true;
        var g = w.FactoryReturns(false); Is(0.4, g.NetGain / p, "儲けの項は損の州で減らない", 1e-9); Is(3.1, g.Losses / p, "損の和", 1e-9); Assert.True(g.Worth > 25 * p, "損の州の値打ちも持つ費用に入る");
    }

    [Fact]
    public void 工場も見込みも無い国は_信号も率も0()
    {
        var (w, _, _) = Board(); var f = w.FactoryReturns(false);
        Assert.Equal(0.0, f.Worth); Assert.Equal(0.0, f.Pull); Assert.Equal(0.0, f.RatePerYear(1)); Assert.False(f.Grows);
        Assert.Equal(0.0, new World.FactoryReturn(double.NaN, 0, double.NaN, 0, double.NaN, 0.002, 0.003).Pull);
        Assert.Equal(0.0, new World.FactoryReturn(1, 0, 1, 0, double.NaN, 0.002, 0.003).RatePerYear(1));
    }

    /// <summary>建ちかけ（スロット 0.4）なら、見込みも、その値打ちも、足りない 0.6 の分だけ（在る 0.4 と合わせて 1 スロットの値打ち）。
    /// 工場の無い国でも 0 に固まらない：儲かる見込みの 1 工場（スロット 0）が在れば、その見込みと 1 スロットの値打ちで信号が立つ。投入が届かなければ 0。</summary>
    [Theory]
    [InlineData(1.0, 0.0)]
    [InlineData(0.5, 0.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(1.0, 0.4)]
    public void 工場の無い国は最良の見込み1つで信号が立つ(double fill, double slots)
    {
        var (w, r, p) = Board(new F(slots, 0, 0)); w.Coef.LaborFatiguePenalty = 0; w.Coef.LaborFatigueExp = 1; w.WorkHoursValue = 14; Assert.Equal(1.0, r.ProductivityBonus);   // 前提：州の生産性の倍は 1（手の数に入れない）
        var f = r.Producers.Single(x => FactoryEquipment.Eligible(x) && !x.Bankrupt); f.LastRevenue = f.LastCost = 0; f.EffFill = 0; f.LastInputFill = fill;
        foreach (var i in f.Inputs) if (i.GoodId != Catalog.BuildingId && i.GoodId != Catalog.MachineryId) r.Markets[i.GoodId].Price = 1;
        double mc = f.MarginalCost * w.CostPriceLevel + f.Inputs.Sum(i => r.Markets[i.GoodId].Price * i.QtyPerOutput), labor = f.Inputs.Single(i => i.GoodId == Catalog.LaborId).QtyPerOutput;
        if (f.GoodId != Catalog.BuildingId && f.GoodId != Catalog.MachineryId) r.Markets[f.GoodId].Price = mc * 1.2;   // 採算 0.4（原価×(1＋0.5) で満額）
        double e = (r.Markets[f.GoodId].Price - mc) * (7.0 / labor) * 0.4 * fill * (1 - slots); Assert.True(mc > 0);
        var g = w.FactoryReturns(true);
        Is(1, fill > 0 ? g.Est / e : 1 + g.Est, "見込み÷手の数", 1e-9); Is(fill > 0 ? 1 : 0, g.Worth / p, "値打ち＝見込みの 1 スロット", 1e-9);
        Is(fill > 0 ? e / (e + p * 0.005) : 0, g.Pull, "信号", 1e-9); Is(fill > 0 ? 12 * (0.7 * e / p - 0.003) : 0, g.RatePerYear(0.7), "外国の率（見込みも信用で割り引く）", 1e-9);
    }

    /// <summary>スロットを置く前の州は、頭数から数えたスロットで値打ちを数える（この州の Scale は取り分で、スロットの数ではない）。</summary>
    [Fact]
    public void スロットを置く前の州は頭数から数えたスロットの値打ちで信号を出す()
    {
        var (w, r, p) = Board(new F(0.3, 0, 0.05)); r.SlotsPlaced = false;
        var f = r.Producers.Single(x => FactoryEquipment.Eligible(x) && !x.Bankrupt); f.HeadsLastMonth = 2; f.Productivity = 7.0 / f.Inputs.Single(i => i.GoodId == Catalog.LaborId).QtyPerOutput;
        var g = w.FactoryReturns(true); Is(2, g.Worth / p, "値打ち＝2 スロット", 1e-9); Is(0.05 / 0.06, g.Pull, "0.05÷(0.05＋2×0.005)", 1e-9); Is(12 * (0.05 / 2 - 0.003), g.RatePerYear(1), "外国の率", 1e-9);
    }

    /// <summary>民間が建てられない州（投資家が居ない・資本の門が閉じている）の工場は、どれだけ儲かっても信号に入らない。</summary>
    [Fact]
    public void 投資家の居ない州の工場は信号に入らない()
    {
        var (w, r, p) = Board(A, B); double pull = w.FactoryPull(), rate = w.FactoryReturns(true).RatePerYear(0.8); int keep = r.InvestorPopIndex;
        var o = w.Regions.First(x => x != r && x.CapitalEnabled && x.InvestorPopIndex >= 0); var rich = o.Producers.First(x => FactoryEquipment.Eligible(x) && Discovery.Gate(o, x) > 0);
        rich.Bankrupt = false; rich.Scale = 2; rich.BuiltScale = 0; rich.LastRevenue = 9 * p; rich.LastCost = 0; o.SlotsPlaced = true;
        Assert.True(w.FactoryReturns(true).RatePerYear(0.8) > rate + 0.1, "前提：投資家の居る州なら効く"); int inv = o.InvestorPopIndex;
        o.InvestorPopIndex = -1; Is(pull, w.FactoryPull(), "投資家が居ない：AI の信号"); Is(rate, w.FactoryReturns(true).RatePerYear(0.8), "投資家が居ない：外国の率");
        o.InvestorPopIndex = inv; o.CapitalEnabled = false; Is(pull, w.FactoryPull(), "資本の門が閉じている：AI の信号"); Is(rate, w.FactoryReturns(true).RatePerYear(0.8), "資本の門が閉じている：外国の率"); Assert.Equal(keep, r.InvestorPopIndex);
    }

    /// <summary>信号は工業化度・識字・国の銀行の熱・建設材の在庫を直には読まない（工業化度は廃止した値、識字は作った量を通って儲けに出る＝直に読むと二重）。国債の利回りは AI の信号だけを下げる。</summary>
    [Fact]
    public void 信号は工業化度と識字と在庫を直には読まず_国債の利回りはAIの信号だけを下げる()
    {
        var (w0, _, _) = Board(A, B); double pull = w0.FactoryPull(), rate = w0.FactoryReturns(true).RatePerYear(0.8);
        (string, Action<World>)[] sets =
        [
            ("工業化度", w => { foreach (var r in w.Regions) { r.Industrialization = 6; r.OldVintageCapital = 2; } }), ("識字", w => { foreach (var q in w.AllPops()) q.Literacy = 0; }),
            ("在庫", w => { foreach (var r in w.Regions) foreach (var m in r.Markets) m.Stock = 0; }), ("法", w => { w.Censorship = CensorshipLaw.FreePress; w.EducationLaw = EducationLaw.Compulsory; }),
        ];
        foreach (var (n, f) in sets) { var (w, _, _) = Board(A, B); f(w); Is(pull, w.FactoryPull(), n + "だけを替えた AI の信号"); Is(rate, w.FactoryReturns(true).RatePerYear(0.8), n + "だけを替えた外国の率"); }
        var (h, _, _) = Board(A, B); h.GovBondRatePerYear = new RatePerYear(0.084);
        Is(0.4 / 0.65, h.FactoryPull(), "利回り 8.4%＝0.4÷(0.4＋25×0.01)", 1e-9); Is(rate, h.FactoryReturns(true).RatePerYear(0.8), "外国の資本はその国の国債でなく、国どうしを比べる");
    }

    [Fact]
    public void 工場が全部国の物なら_外国の資本の置く所は無く_AIは国の工場を見る()
    {
        var (w, _, _) = Board(A with { State = 20 }, B with { State = 5 });
        Assert.Equal(0.0, w.FactoryReturns(true).RatePerYear(1)); Is(0.4 / 0.525, w.FactoryPull(), "AI の信号", 1e-9);
    }

    // ---- 読み手の配線 ----

    [Fact]
    public void AIの近代化の率と方針の点は信号を読み_安売りの関税は工場が増える側だけ()
    {
        double Tariff(double profit)
        {
            var w = Lone(new F(10, 0, profit)); w.SetTreasuryRaw(1e12); w.LastExportValue = 100; w.LastImportValue = 10;
            UtilityAgent.Apply(w, UtilityAgent.Stance.Industrialize); Is(w.FactoryPull() * 0.15, w.EngineerInviteFrac, "方針が工業の時の率＝信号×0.15"); return w.Policy.TariffTarget;
        }
        Assert.True(Tariff(0.06) < 0, "工場が増える側＝安売り"); Assert.True(Tariff(0.04) >= 0, "傷みを埋めきれない側＝しない");
        var a = Lone(A, B); a.SetTreasuryRaw(1e12); double fs = UtilityAgent.FiscalStressOf(a); Assert.Equal(0, fs);
        UtilityAgent.Apply(a, UtilityAgent.Stance.Modernize); Is(0.4 / 0.525 * 0.08, a.EngineerInviteFrac, "方針が近代化の時の率", 1e-9);
        Is(a.EngineerInviteFrac, UtilityAgent.AutoEngineerInviteFrac(a, fs), "決めない国の既定の率も同じ信号");
        UtilityAgent.ChooseStance(a, out var bd); Is(1.2 * 0.4 / 0.525, bd.UInd, "工業の点＝1.2×信号", 1e-9);
        double unrest = UtilityAgent.UnrestOf(a); Is(0.5 * 0.4 / 0.525 + 0.3 * unrest, bd.UMod, "近代化の点", 1e-9);
    }

    /// <summary>外交の盤の在る国（AI の決めは外交の盤が在る国だけが通る）。国債の利回りは盤と同じ 2.4%。</summary>
    private static World Lone(params F[] fs) { var w = Twins().A; w.GovBondRatePerYear = new RatePerYear(0.024); return Put(w, fs).W; }

    private static (MultiNationSim Sim, World A, World B) Twins()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Britain()], 1789, _ => new NullAgent()) { DiplomacyFrozen = true };
        var a = sim.Nations[0].World; var b = sim.Nations[1].World;
        foreach (var w in new[] { a, b }) { Put(w, A, B); w.ForeignIntPaidThisQuarter = 0; w.ForeignCapitalIn = default; w.CapitalAbroad = default; w.Explain = new ExplainLedger(); }
        return (sim, a, b);
    }

    /// <summary>双子の 2 国：工場の儲けだけが違えば、儲かる国へ外国の資本が入り、儲からない国から出る。識字と法だけの違いでは流れない（識字は作った量を通って儲けに出る）。</summary>
    [Fact]
    public void 双子の国は儲けの違いで外資が流れ_識字と法だけの違いでは流れない()
    {
        foreach (bool byProfit in new[] { true, false })
        {
            var (sim, a, b) = Twins();
            if (byProfit) { foreach (var r in b.Regions) foreach (var p in r.Producers) if (p.LastRevenue > p.LastCost) p.LastRevenue = p.LastCost; }
            else { foreach (var p in b.AllPops()) p.Literacy = 0; b.Censorship = CensorshipLaw.StatePressOnly; a.Censorship = CensorshipLaw.FreePress; b.EducationLaw = EducationLaw.None; a.EducationLaw = EducationLaw.Public; }
            double cash = CapitalMarket.InvestorSavings(a) + CapitalMarket.InvestorSavings(b);
            CapitalMarket.Step(sim.Nations, a.Coef);
            Is(cash, CapitalMarket.InvestorSavings(a) + CapitalMarket.InvestorSavings(b), "お金は移るだけ（同じ通貨の双子）", 1e-6 * cash);
            Assert.Equal(0.0, b.ForeignCapitalIn.Value); Assert.Equal(0.0, a.CapitalAbroad.Value);
            if (byProfit) Assert.True(a.ForeignCapitalIn.Value > 0 && b.CapitalAbroad.Value > 0, "儲かる国へ外資が流れない");
            else { Assert.Equal(0.0, a.ForeignCapitalIn.Value); Assert.Equal(0.0, b.CapitalAbroad.Value); }
        }
    }

    /// <summary>国際金融の段が使う率は、民間の取り分の儲けを信用の割合（0.5＋0.5×信用）で割り引いた 1 年の手取りの率。</summary>
    [Fact]
    public void 国際金融の段は民間の工場の手取りの率を使う()
    {
        var (sim, a, _) = Twins(); double p = a.FactoryReturns(true).Worth / 20; a.InterestRate = 0.4;
        a.GovBondRatePerYear = new RatePerYear(a.Coef.BondBaseRatePerYear.Value + 0.04);   // (2348) 信用を 1 未満（0.94）に置く（旧は開幕の兌換 0 の半減が置いていた・盤面の前提の直し＝Assert は同じ）
        CapitalMarket.Step(sim.Nations, a.Coef); double credit = 0.5 + 0.5 * a.CreditRating; Assert.True(a.CreditRating > 0 && a.CreditRating < 1, $"前提：信用 {a.CreditRating}");
        Assert.True(p > 0); Is(12 * ((credit * 0.375 - 0.1) / 20 - 0.003), a.Explain!.Get("CapitalReturn")[0].Delta, "工場の手取りの率", 1e-9);
        Is(0.4 * a.CreditRating, a.Explain!.Get("CapitalReturn")[1].Delta, "政策金利の分＝政策金利×信用（信用の低い国の高い金利は、その分だけ割り引く）", 1e-12);
    }

    /// <summary>信号を何度読んでも世界は 1 バイトも動かない（読むだけ・新しい状態が無い）。数えた回数は計算量の台帳へ載る。</summary>
    [Fact]
    public void 信号を読んでも世界は動かない()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789); sim.StepQuarter();
        byte[] Bytes() { using var ms = new System.IO.MemoryStream(); SaveGame.Save(sim, ms); return ms.ToArray(); }
        var b0 = Bytes(); long n0 = sim.Nations[0].World.Cost[CostLedger.RecipeEquipmentScans]; double s = 0;
        foreach (var n in sim.Nations) for (int i = 0; i < 3; i++) { s += n.World.FactoryPull(); n.World.FactoryReturns(true); }
        Assert.True(s > 0); Assert.Equal(b0, Bytes()); Assert.True(sim.Nations[0].World.Cost[CostLedger.RecipeEquipmentScans] > n0, "計算量の台帳に載らない");
    }

    /// <summary>通しの走り：計器 hdroom_s の行は、エンジンが使った値と同じ関係（外国の率の式・率＋政策金利・AI の信号の式）を満たし、国どうしで違う。</summary>
    [Fact]
    public void 計器の行は手の式と一致し国の差が出る()
    {
        const int Quarters = 3; string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_signal_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], 1789, _ => new NullAgent(), new Coefficients()) { DiplomacyFrozen = true };
            try { for (int q = 0; q < Quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } } finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "hdroom_s1789.tsv")); Assert.Equal(Instruments.HdroomHeaderText, lines[0]);
            var h = lines[0].Split('\t'); int rows = 0; var pulls = new HashSet<string>();
            foreach (var l in lines.Skip(1))
            {
                var c = l.Split('\t'); Assert.Equal(h.Length, c.Length); double D(string k) => double.Parse(c[Array.IndexOf(h, k)], CultureInfo.InvariantCulture); static double Tol(double x) => 1e-9 * Math.Max(1, Math.Abs(x));
                double rate = D("value") > 0 ? 12 * ((D("credit") * (D("gains") + D("est")) - D("losses")) / D("value") - D("wearMonth")) : 0, e = D("allNet") + D("allEst"), pull = e > 0 ? e / (e + D("allValue") * (D("holdMonth") + D("wearMonth"))) : 0;
                Is(rate, D("facRate"), "外国の率 " + l, Tol(rate)); Is(D("facRate") + D("policyTerm"), D("ret"), "合計 " + l, Tol(rate)); Is(pull, D("pull"), "AI の信号 " + l, 1e-9);
                Is(1.2 * D("pull") * (c[Array.IndexOf(h, "doctrine")] == nameof(Doctrine.Industrialist) ? 1.6 : 1.0), D("uInd"), "工業の点＝1.2×信号×教義の倍 " + l, 1e-9);
                Assert.True(D("allValue") >= D("value") - Tol(D("value")) && D("pull") >= 0 && D("pull") < 1, l); rows++; pulls.Add(c[Array.IndexOf(h, "pull")]);
            }
            Assert.True(rows >= 3 * Quarters, $"行が {rows}"); Assert.True(pulls.Count > 3, "信号がどの国も同じ＝空振り");
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
