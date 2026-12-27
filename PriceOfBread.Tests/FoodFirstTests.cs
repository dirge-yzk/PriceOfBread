using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2313) 止まった作り手の再開の注文は、持ち主の食の代金を残した後の予算から取る。
/// 盤＝仏の開幕の首都の州（パリ）。農民の持ち物は内職の革製品 1 つだけにし（ほかは貴族へ付け替える）、先月の投入を 0・採算を正に置く＝農民の予算を使うのは、その再開の注文と食だけ。
/// 食の財は全て同じ値 0.5（上乗せ 0）＝どの籠でも 1 単位 0.5 なので、層の食の代金は 0.5×Σ主食 BaseNeed×人数×(1−自給の率×ĥ)（試験の手の式）。
/// 注文の額は Σ投入 (割合×作りたい量)×投入の量×値段（手の式）。取った比だけは作業欄 TrickleFill を読む。</summary>
[Collection("Instruments")]
public class FoodFirstTests
{
    const double Px = 0.5;
    static readonly int[] Foods = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId, Catalog.PreservedMeatId, Catalog.DriedFishId, Catalog.CannedFoodId];
    static readonly Type ScratchT = typeof(EconomyStep).GetNestedType("Scratch", BindingFlags.NonPublic)!;
    static readonly FieldInfo ScratchF = typeof(EconomyStep).GetField("_scratch", BindingFlags.NonPublic | BindingFlags.Static)!;
    static T S<T>(string name) => (T)ScratchT.GetField(name, BindingFlags.Public | BindingFlags.Instance)!.GetValue(ScratchF.GetValue(null)!)!;

    sealed class Board
    {
        public World W = null!; public Region R = null!; public Producer P = null!; public int Fi, Oi; public double[] InPx = [];
        public Pop Farmer => R.Pops[Fi];
        /// <summary>革製品の作り手の持ち主（既定は農民）。</summary>
        public Pop Owner => R.Pops[Oi];
        public void Run() => EconomyStep.Run(R, W.Coef, 1.0, W.Bank, W);
        /// <summary>注文の額（手の式・作りたい量は月の後の値＝月の中で 1 度だけ決まる）。</summary>
        public double Order() { double q = 0; for (int i = 0; i < P.Inputs.Count; i++) q += W.Coef.ReignitionDemandFrac.Value * P.DesiredOutput * P.Inputs[i].QtyPerOutput * InPx[i]; return q; }
        /// <summary>層の、自給を引く前の主食の必要（手の式）。</summary>
        public double Need(Pop p) => R.Goods.Where(g => g.Nutrition > 0 && g.Tier == GoodTier.Staple && g.BaseNeed > 0).Sum(g => g.BaseNeed) * p.Size;
        /// <summary>層の、市場で買う主食の必要（手の式）。</summary>
        public double Market(Pop p) => Need(p) * (1.0 - p.SubsistenceShare * S<double>("SsHh"));
        public double Bill(Pop p) => Market(p) * Px;
        /// <summary>注文のうち、予算から取れた比（エンジンの作業欄）。</summary>
        public double Taken() => S<double[]>("TrickleFill")[R.Producers.IndexOf(P)];
        public double Fed(Pop p) => p.FoodMet / p.FoodNeed;
    }

    /// <param name="inputStock">革製品の投入の在庫（作り手は消してある）。</param>
    /// <param name="foodStock">食の 8 財の在庫。0 なら食の作り手も消す。</param>
    /// <param name="lone">投入を持つほかの作り手を消す（作り手の数を数える試験だけ）。</param>
    /// <param name="owner">革製品の作り手と、貯蓄 <paramref name="savings"/> を持つ層。</param>
    static Board New(double savings, double inputStock, double foodStock = 1e9, double foodPx = Px, bool lone = false, string owner = "農民")
    {
        var w = new Simulation(NationConfig.France().ToScenario(41), new NullAgent()).World;
        var r = w.Region;
        w.Coef.MerchantMargin = 0; w.Coef.PanicBuyWeight = 0; r.StateMonopolyMargins = null;
        r.HarvestFactor = 0.6;   // 不作＝農民は自分の畑だけでは足りず、残りを市場で買う
        int fi = r.Pops.FindIndex(p => p.ClassName == "農民");
        var mine = r.Producers.First(p => p.OwnerPopIndex == fi && p.Inputs.Count > 1 && Catalog.Goods[p.GoodId].Name == "革製品");
        var mat = mine.Inputs.Select(i => i.GoodId).Where(g => Catalog.Goods[g].Name != "農業労働力").ToHashSet();
        r.Producers.RemoveAll(p => !ReferenceEquals(p, mine) && ((lone && p.Inputs.Count > 0) || mat.Contains(p.GoodId) || (foodStock == 0 && Foods.Contains(p.GoodId))));
        int oi = r.Pops.FindIndex(p => p.ClassName == owner); Assert.True(oi > 0, $"前提：{owner} が居る");
        foreach (var p in r.Producers) if ((p.OwnerPopIndex == fi || p.OwnerPopIndex == oi) && !ReferenceEquals(p, mine)) p.OwnerPopIndex = 0;
        mine.OwnerPopIndex = oi;
        foreach (var id in Foods) { r.Markets[id].Price = foodPx; r.Markets[id].Stock = foodStock; r.Markets[id].TargetStock = 100; }
        foreach (var id in mat) r.Markets[id].Stock = inputStock;
        mine.Output = 0; mine.LastInputFill = 0; mine.DesiredOutput = 50;
        double mc = EconomyStep.MineralSelfCost(mine, r, w.Coef, w) + EconomyStep.InputCostPerUnit(mine, r, r, w.Coef);
        r.Markets[mine.GoodId].Price = 3 * mc;
        r.Pops[oi].SetSavings(savings);
        return new Board { W = w, R = r, P = mine, Fi = fi, Oi = oi, InPx = mine.Inputs.Select(i => r.Markets[i.GoodId].Price).ToArray() };
    }

    /// <summary>同じ盤を 1 か月回して、農民の食の代金と注文の額（手の式）を先に知る。割合を上げて、注文を食の代金の <paramref name="over"/> 倍に合わせる。</summary>
    static (double Bill, double Order, double Frac) Size(double over, bool lone = false)
    {
        var b = New(1e9, 0, lone: lone); b.Run();
        double bill = b.Bill(b.Farmer), ord = b.Order();
        Assert.True(bill > 0 && ord > 0, $"前提：代金 {bill:R}・注文 {ord:R}");
        foreach (var id in Foods) if (S<int[]>("F2Pos")[id] > 0) Assert.Equal(Px, S<double[]>("F2Bp")[id]);   // 籠の財の買い値＝試験が置いた値（籠の外の財の買い値の欄は、同じスレッドで前に回った別の試験の値が残る＝見ない）
        double k = over * bill / ord;
        return (bill, ord * k, b.W.Coef.ReignitionDemandFrac.Value * k);
    }
    static Board Make(double savings, double frac, double inputStock, double foodStock = 1e9, bool lone = false) { var b = New(savings, inputStock, foodStock, lone: lone); b.W.Coef.ReignitionDemandFrac = new(frac); return b; }
    static void Near(double want, double got, double rel = 1e-9) => Assert.True(Math.Abs(want - got) <= rel * Math.Max(Math.Abs(want), 1e-300), $"期待 {want:R}・実際 {got:R}");

    [Fact]
    public void 注文が貯蓄を超えても食の代金は残り食べられる()
    {
        var (bill, ord, frac) = Size(9);
        var b = Make(3 * bill, frac, inputStock: 0); b.Run();
        Near(ord, b.Order()); Near(bill, b.Bill(b.Farmer));
        Near(2 * bill / ord, b.Taken());
        Near(1.0, b.Fed(b.Farmer));   // 元の式では貯蓄の全部を注文に取られ、市場で買う分が 0 になる
    }

    [Fact]
    public void 取る額は代金を引いた残りの比()
    {
        var (bill, ord, frac) = Size(4);
        var b = Make(bill + 0.5 * ord, frac, 0); b.Run();
        Near(0.5, b.Taken());
    }

    [Fact]
    public void 自分の畑で食べる分は代金に入れない()
    {
        var (bill, ord, frac) = Size(4);
        var b = Make(bill + 0.25 * ord, frac, 0); b.Run();
        double need = b.Need(b.Farmer), market = b.Market(b.Farmer);
        Assert.True(need - market > 0.05 * need, $"前提：農民が自分の畑で食べる分が在る（必要 {need:R}・市場 {market:R}）");
        Near((bill + 0.25 * ord - market * Px) / ord, b.Taken());
        Assert.True((need - market) * Px / ord > 0.01, "前提：自給の分を代金に入れると、取る比が 0.01 を超えて動く");
    }

    [Fact]
    public void 代金はその州のその月の値_前に回した州の値を読まない()
    {
        var (bill, ord, frac) = Size(4);
        var other = New(1e6, 0, foodPx: 7.0); other.R.Pops[other.Fi].Size *= 0.3; other.Run();   // 同じスレッドの作業欄に、値も人数も違う州の代金を残す
        var b = Make(bill + 0.5 * ord, frac, 0); b.Run();
        Near(0.5, b.Taken());
    }

    [Fact]
    public void 貯蓄が代金と注文の和より多ければ注文は満額()
    {
        var (bill, ord, frac) = Size(4);
        var b = Make(1.5 * (bill + ord), frac, 0); b.Run();
        Assert.Equal(1.0, b.Taken());
    }

    [Fact]
    public void 代金に届かない月は注文0_貯蓄が戻れば注文も作る事も戻る()
    {
        var (bill, ord, frac) = Size(4, lone: true);
        bool saved = Instruments.On; Instruments.On = true;
        try
        {
            var b = Make(0.5 * bill, frac, 0, lone: true); b.Run();
            Assert.Equal(0.0, b.Taken()); Assert.Equal(0.0, b.P.LastInputFill);
            Assert.True(b.P.DesiredOutput > 0, "前提：止まっていても作る気は在る");
            double F(Instruments.Ff k) => Instruments.F2Of(b.W)!.Ff[(int)k];
            Assert.Equal((1.0, 1.0, 0.0, 0.0), (F(Instruments.Ff.InputZeroN), F(Instruments.Ff.InputZeroNoOrdN), F(Instruments.Ff.RestartN), F(Instruments.Ff.RestartNoOrdN)));
            b.Farmer.SetSavings(10 * (bill + ord));
            foreach (var i in b.P.Inputs) if (Catalog.Goods[i.GoodId].Name != "農業労働力") b.R.Markets[i.GoodId].Stock = 1e6;
            b.Run();
            Assert.Equal(1.0, b.Taken()); Assert.True(b.P.LastInputFill > 0, "材料が届けば、投入の比が 0 から戻る");
            Assert.Equal((1.0, 1.0, 1.0, 0.0), (F(Instruments.Ff.InputZeroN), F(Instruments.Ff.InputZeroNoOrdN), F(Instruments.Ff.RestartN), F(Instruments.Ff.RestartNoOrdN)));
        }
        finally { Instruments.On = saved; }
    }

    [Fact]
    public void 払いは控えた額の内で_お金は湧かず消えない()
    {
        var (bill, ord, frac) = Size(4);
        double s = bill + 0.5 * ord;
        var b = Make(s, frac, inputStock: 1e6);
        var s0 = b.R.Pops.Select(p => p.Savings.Value).ToArray(); double m0 = b.W.TotalMoney.Value + b.W.Treasury.Value;
        b.Run();
        Assert.True(b.Farmer.PaidPerMonth.Value > 0.5 * ord, $"前提：材料が届き、注文の払いが立った（払い {b.Farmer.PaidPerMonth.Value:R}・注文の半分 {0.5 * ord:R}）");
        Assert.True(b.Farmer.PaidPerMonth.Value <= s * (1 + 1e-12), $"月の払い {b.Farmer.PaidPerMonth.Value:R} ≦ 月の初めの貯蓄 {s:R}");
        for (int i = 0; i < s0.Length; i++)
        {
            var p = b.R.Pops[i];
            Assert.Equal(s0[i] + (p.EarnedPerMonth - p.PaidPerMonth).Value, p.Savings.Value);
            Assert.True(p.Savings.Value >= -1e-9 * Math.Max(1, s0[i]), $"{p.ClassName} の貯蓄 {p.Savings.Value:R}");
        }
        Near(m0, b.W.TotalMoney.Value + b.W.Treasury.Value, 1e-12);
    }

    [Fact]
    public void 州に食が1つも無い月は代金0で注文は貯蓄の全部から取る()
    {
        var (_, _, frac) = Size(4);
        var dry = Make(1e9, frac, 0, foodStock: 0); dry.Run(); double ord = dry.Order();
        var b = Make(0.5 * ord, frac, 0, foodStock: 0); b.Run();
        Assert.True(b.Market(b.Farmer) > 0, "前提：市場で買う必要は在る");
        Near(ord, b.Order()); Near(0.5, b.Taken());
    }

    /// <summary>値の違う食の盤：一番安い野菜 0.25 は州の必要の 4 割だけ、パン 1.0 は十分に在る（ほかの食は 0・食の作り手も居ない）。残す代金の単価＝0.4×0.25＋0.6×1.0＝0.7（手の式）で、最安の 0.25 でも最も高い 1.0 でもない。
    /// 持ち主が農民でも、自分の畑を持たない職人・資本家でも、同じ式。食べた量は見ない（取った比だけ）。</summary>
    [Theory, InlineData("農民"), InlineData("職人"), InlineData("資本家")]
    public void 残す代金の単価は安い順に詰めた平均_どの持ち主も同じ式(string owner)
    {
        const double cheap = 0.25, dear = 1.0, share = 0.4, unit = share * cheap + (1 - share) * dear;
        Board Mixed(double savings, double need) => TwoFoods(owner, savings, cheap, share * need, dear, 1e9);
        var probe = Mixed(1e9, 1); probe.Run();   // 州の市場の必要・持ち主の必要・注文の額を先に知る
        double all = probe.R.Pops.Sum(probe.Market), bill = probe.Market(probe.Owner) * unit, ord = probe.Order();
        Assert.True(bill > 0 && ord > 0, $"前提：代金 {bill:R}・注文 {ord:R}");
        double k = 4 * bill / ord; ord *= k;
        double before = bill + 0.5 * ord;   // 注文の前の予算
        if (probe.Oi == probe.R.InvestorPopIndex) before /= 1.0 - probe.W.Coef.IndInvestmentFrac.Value;   // 投資家の層は、投資の枠が先に予算から除かれる
        var b = Mixed(before, all); b.W.Coef.ReignitionDemandFrac = new(b.W.Coef.ReignitionDemandFrac.Value * k);
        b.Run();
        Near(all, b.R.Pops.Sum(b.Market)); Near(ord, b.Order());
        Assert.Equal(owner == "農民", b.Owner.SubsistenceShare > 0);
        Near(0.5, b.Taken());
    }

    /// <summary>主食がパンと野菜だけの盤（ほかの食は 0・食の作り手も居ない）。</summary>
    static Board TwoFoods(string owner, double savings, double vegPx, double vegQ, double breadPx, double breadQ)
    {
        var b = New(savings, 0, foodStock: 0, owner: owner);
        void Put(int id, double px, double q) { b.R.Markets[id].Price = px; b.R.Markets[id].Stock = q / (1.0 - Catalog.Goods[id].WearRatePerMonth); }   // 月の頭に傷む分を足して置く
        foreach (var id in Foods) b.R.Markets[id].Price = 5.0;
        Put(Catalog.VegetableId, vegPx, vegQ); Put(Catalog.BreadId, breadPx, breadQ);
        return b;
    }

    /// <summary>州の主食が必要に足りないが 0 ではない月：野菜 0.25 が州の必要の 2 割・パン 1.0 が 3 割＝在るのは半分だけ。残す代金は、届く分（必要の半分）ではなく必要の全部×在る分の平均の単価 (0.2×0.25＋0.3×1.0)÷0.5＝0.7（手の式）＝食の頭が代金に届いたかを見る線と同じ。</summary>
    [Fact]
    public void 残す代金は州の主食が必要の半分でも必要の全部と在る分の平均の単価()
    {
        const double cheap = 0.25, dear = 1.0, unit = (0.2 * cheap + 0.3 * dear) / 0.5;
        Board Half(double savings, double need) => TwoFoods("農民", savings, cheap, 0.2 * need, dear, 0.3 * need);
        double all = 0; { var a = TwoFoods("農民", 1e9, cheap, 1, dear, 1e9); a.Run(); all = a.R.Pops.Sum(a.Market); }   // 州の市場の必要を先に知る
        var probe = Half(1e9, all); probe.Run();
        double bill = probe.Market(probe.Owner) * unit, ord = probe.Order();
        Assert.True(bill > 0 && ord > 0, $"前提：代金 {bill:R}・注文 {ord:R}");
        double k = 4 * bill / ord; ord *= k;
        var b = Half(bill + 0.5 * ord, all); b.W.Coef.ReignitionDemandFrac = new(b.W.Coef.ReignitionDemandFrac.Value * k);
        b.Run();
        Near(all, b.R.Pops.Sum(b.Market)); Near(ord, b.Order());
        double met = b.R.Pops.Sum(p => p.FoodMet), need = b.R.Pops.Sum(p => p.FoodNeed);
        Assert.True(met > 0 && met < 0.9 * need, $"前提：州の食は必要に足りないが 0 ではない（食べた {met:R}・必要 {need:R}）");
        Near(0.5, b.Taken());   // 届く分だけを残すなら 0.5＋0.5×代金÷注文＝0.625
    }

    // ───── 計器（f2_s の右端の列）─────

    [Fact]
    public void 計器の列の名は並びと合う()
    {
        var h = Instruments.FoodFirstHeaderText.Split('\t', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal((int)Instruments.Ff.Count, h.Length);
        for (int i = 0; i < h.Length; i++)
        {
            string n = ((Instruments.Ff)i).ToString();
            Assert.StartsWith(n.EndsWith('N') ? n[..^1] : n, h[i], StringComparison.OrdinalIgnoreCase);
        }
        Assert.EndsWith(Instruments.FoodFirstHeaderText, Instruments.F2HeaderText);
    }

    [Fact]
    public void 計器は回した月の注文と代金を手の式どおりに書く()
    {
        var (bill, ord, frac) = Size(9, lone: true);
        bool saved = Instruments.On; Instruments.On = true;
        try
        {
            var b = Make(3 * bill, frac, inputStock: 1e6, lone: true);
            foreach (var p in b.R.Pops) if (p.ClassName is "使用人" or "工場労働者") p.SetSavings(0);
            b.Run();
            double F(Instruments.Ff k) => Instruments.F2Of(b.W)!.Ff[(int)k];
            double all = b.R.Pops.Sum(b.Bill);
            Near(ord, F(Instruments.Ff.OrdWant)); Near(2 * bill, F(Instruments.Ff.OrdHeld)); Near(bill, F(Instruments.Ff.OrdFoodCut)); Near(all, F(Instruments.Ff.FoodBill));
            // 払い＝取った額のうち届いた分。材料は十分・農業労働力だけは届いた比（市場の LastRation）で払う
            double paid = 0; for (int i = 0; i < b.P.Inputs.Count; i++) { var g = b.P.Inputs[i]; paid += frac * b.P.DesiredOutput * g.QtyPerOutput * b.InPx[i] * b.Taken() * (Catalog.Goods[g.GoodId].Name == "農業労働力" ? S<double[]>("Ration")[g.GoodId] : 1); }
            Assert.True(paid > 0); Near(paid, F(Instruments.Ff.OrdPaid));
            Assert.True(F(Instruments.Ff.OrdHeldShort) <= 1e-9 * all, $"注文に取られて足りない額 {F(Instruments.Ff.OrdHeldShort):R}");
            Assert.Equal(0.0, F(Instruments.Ff.UnmetOrdHeld));
            double U(string c) => b.R.Pops.Where(p => p.ClassName == c).Sum(p => Math.Max(0, p.FoodNeed - p.FoodMet));
            Assert.True(U("使用人") > 0 && U("工場労働者") > 0, "前提：貯蓄の無い層は食べられない");
            Near(U("使用人"), F(Instruments.Ff.UnmetServant)); Near(U("工場労働者"), F(Instruments.Ff.UnmetWorker));
            Assert.True(F(Instruments.Ff.UnmetFarmer) <= 1e-9 * b.Need(b.Farmer));
            Assert.True(F(Instruments.Ff.UnmetBillMet) <= 1e-9 * all / Px, $"貯蓄の無い層の不足を、代金に届いた層の不足に数えない（{F(Instruments.Ff.UnmetBillMet):R}）");
        }
        finally { Instruments.On = saved; }
    }

    /// <summary>元の式の形（注文が予算の全部を取った後の盤）を手で置き、計器の口を順に呼ぶ。農民＝貯蓄は代金の 3 倍・注文は 9 倍、使用人＝貯蓄 0、職人＝貯蓄は十分で注文なし。
    /// <paramref name="left"/>＝食の頭で農民に残っている予算・<paramref name="before"/>＝注文の前の予算÷代金。</summary>
    static (double[] V, double Bill, double FarmerUnmet) Hand(double left, double stapleLeft, double before = 3)
    {
        var b = New(0, 0); var r = b.R; int np = r.Pops.Count, fi = b.Fi, sv = r.Pops.FindIndex(p => p.ClassName == "使用人"), ar = r.Pops.FindIndex(p => p.ClassName == "職人");
        double[] want = new double[np], fill = new double[np], m = new double[np], ask = new double[np * 2];
        foreach (var p in r.Pops) { p.RemainingBudget = 0; p.FoodNeed = 0; p.FoodMet = 0; }
        m[fi] = 200; m[sv] = 80; m[ar] = 40; double bill = 200 * Px;
        r.Pops[fi].RemainingBudget = before * bill; want[fi] = 3 * before * bill; r.Pops[ar].RemainingBudget = 1000;
        Instruments.FoodFirstOrder(b.W, r, want, m, Px);
        fill[fi] = (before * bill - left) / want[fi]; r.Pops[fi].RemainingBudget = left;
        ask[fi * 2] = 120; ask[fi * 2 + 1] = 50; ask[ar * 2] = 40;   // 農民は 200 要るのに 170 しか頼まない・職人は 40 の全部
        Instruments.FoodFirstHead(b.W, r, fill, m, ask, 2);
        (r.Pops[fi].FoodNeed, r.Pops[fi].FoodMet) = (260, 60); (r.Pops[sv].FoodNeed, r.Pops[sv].FoodMet) = (80, 0); (r.Pops[ar].FoodNeed, r.Pops[ar].FoodMet) = (40, 33);
        foreach (var g in r.Goods) if (g.Tier == GoodTier.Staple) r.Markets[g.Id].Stock = 0;
        r.Markets[Catalog.VegetableId].Stock = stapleLeft;
        Instruments.F2Tail(b.W, r, null);
        return (Instruments.F2Of(b.W)!.Ff, bill, 200);
    }

    [Fact]
    public void 計器は取られて食べ足りない層だけを数える()
    {
        bool saved = Instruments.On; Instruments.On = true;
        try
        {
            var (v, bill, u) = Hand(left: 0, stapleLeft: 5);
            double F(Instruments.Ff k) => v[(int)k];
            Near(3 * bill, F(Instruments.Ff.OrdHeld)); Assert.True(Math.Abs(F(Instruments.Ff.OrdFoodCut)) <= 1e-9 * bill);
            Near(bill, F(Instruments.Ff.OrdHeldShort)); Near(u, F(Instruments.Ff.UnmetOrdHeld));   // 使用人の 80 は入らない
            Near(7, F(Instruments.Ff.UnmetBillMet)); Near(7, F(Instruments.Ff.UnmetBillMetStock));   // 職人だけ
            Assert.Equal(0.0, F(Instruments.Ff.HeadAskShort));
            Near(200, F(Instruments.Ff.UnmetFarmer)); Near(80, F(Instruments.Ff.UnmetServant)); Assert.Equal(0.0, F(Instruments.Ff.UnmetWorker));
        }
        finally { Instruments.On = saved; }
    }

    [Fact]
    public void 計器は代金が予算よりずっと小さい層の丸めも取られた側に数えない()
    {
        bool saved = Instruments.On; Instruments.On = true;
        try
        {
            double c = 200 * Px, before = 1e9;   // 予算 1e11 の丸めの 1 目盛りは 1.5e-5＝代金 100 の 1e-7
            var (v, _, _) = Hand(left: c - Math.BitIncrement(before * c) + before * c, stapleLeft: 0, before: before);
            Assert.True(v[(int)Instruments.Ff.OrdHeldShort] > 1e-9 * c, "前提：足りない額は代金の 10 億分の 1 より大きい");
            Assert.Equal(0.0, v[(int)Instruments.Ff.UnmetOrdHeld]);
            var (u, _, _) = Hand(left: 0.99 * c, stapleLeft: 0, before: before);
            Near(200, u[(int)Instruments.Ff.UnmetOrdHeld]);   // 対照：1% 足りなければ数える
        }
        finally { Instruments.On = saved; }
    }

    [Fact]
    public void 計器は丸めで最後の桁だけ下回った層を取られた側に数えない()
    {
        bool saved = Instruments.On; Instruments.On = true;
        try
        {
            double c = 200 * Px;
            var (v, bill, u) = Hand(left: Math.BitDecrement(Math.BitDecrement(c)), stapleLeft: 0);
            double F(Instruments.Ff k) => v[(int)k];
            Assert.True(F(Instruments.Ff.OrdHeldShort) > 0 && F(Instruments.Ff.OrdHeldShort) <= 1e-9 * F(Instruments.Ff.FoodBill), $"足りない額は丸めだけ（{F(Instruments.Ff.OrdHeldShort):R}・代金 {bill:R}）");
            Assert.Equal(0.0, F(Instruments.Ff.UnmetOrdHeld));
            Near(u + 7, F(Instruments.Ff.UnmetBillMet)); Assert.Equal(0.0, F(Instruments.Ff.UnmetBillMetStock));   // 棚が空
            Near(30, F(Instruments.Ff.HeadAskShort));   // 農民の 200−170
        }
        finally { Instruments.On = saved; }
    }
}
