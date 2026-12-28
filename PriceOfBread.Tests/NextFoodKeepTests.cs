using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>〔線 fx/nextfood〕食の外の物（日用・役務・贅沢・家事奉仕）は、翌月の食の代金を手元に残した余りで買う。全ての層に同じ式。
/// 盤＝仏の開幕の首都の州（パリ）。食の 8 財を全て同じ値 0.5（上乗せ 0）に置く＝層の食の代金 F は 0.5×Σ主食 BaseNeed×人数×(1−自給の率×ĥ)（試験の手の式）。
/// 食の外の財は棚に十分に在り、見る層は先月の稼ぎが大きい（贅沢を欲しい額が手元よりずっと大きい）＝食の外の払いは手元の余りだけで決まる。</summary>
[Collection("Instruments")]
public class NextFoodKeepTests
{
    const double Px = 0.5;
    static readonly int[] Foods = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId, Catalog.PreservedMeatId, Catalog.DriedFishId, Catalog.CannedFoodId];
    static readonly Type ScratchT = typeof(EconomyStep).GetNestedType("Scratch", BindingFlags.NonPublic)!;
    static readonly FieldInfo ScratchF = typeof(EconomyStep).GetField("_scratch", BindingFlags.NonPublic | BindingFlags.Static)!;
    static T S<T>(string name) => (T)ScratchT.GetField(name, BindingFlags.Public | BindingFlags.Instance)!.GetValue(ScratchF.GetValue(null)!)!;

    sealed class Board
    {
        public World W = null!; public Region R = null!; public int I;
        public Pop P => R.Pops[I];
        public void Run() => EconomyStep.Run(R, W.Coef, 1.0, W.Bank, W);
        /// <summary>層の、市場で買う主食の必要（手の式・人数は月の中で動かない）。</summary>
        public double Market(Pop p) => R.Goods.Where(g => g.Nutrition > 0 && g.Tier == GoodTier.Staple && g.BaseNeed > 0).Sum(g => g.BaseNeed) * p.Size * (1.0 - p.SubsistenceShare * S<double>("SsHh"));
        /// <summary>層が食に払った額（財ごとの買った量×値段）。同じ階級の層は州に 1 つ。</summary>
        public double FoodPaid(Pop p) => Foods.Sum(id => (R.Markets[id].PopBought?[p.ClassId] ?? 0) * Price[id]);
        public double OtherPaid(Pop p) => p.PaidPerMonth.Value - FoodPaid(p);
        public double[] Price = [];
    }

    /// <summary>見る層 <paramref name="who"/> の貯蓄は <paramref name="savings"/>。<paramref name="others"/> を渡せば、ほかの層の貯蓄をその額×人数に置く。</summary>
    static Board New(string who, double savings, double foodStock = 1e9, double harvest = 0.6, double? others = null, bool farms = false)
    {
        var w = new Simulation(NationConfig.France().ToScenario(41), new NullAgent()).World;
        var r = w.Region;
        w.Coef.MerchantMargin = 0; w.Coef.PanicBuyWeight = 0; r.StateMonopolyMargins = null; r.SocialSecurity = 0; r.InsuranceCoverage = 0;
        r.HarvestFactor = harvest; r.WeatherBandFactor = 1.0; r.SoldierPayBudget = 0;
        r.Producers.RemoveAll(p => p.OwnerPopIndex >= 0 && p.Inputs.Count > 0 && !Catalog.IsLaborGood(p.GoodId) && p.GoodId != Catalog.HealthcareId && !(farms && p.IsRgo));   // 投入を買う作り手を消す＝持ち主の予算から再開の注文が出ない
        if (farms) foreach (var p in r.Producers) { if (p.IsRgo) p.OwnerPopIndex = 0; } else r.Producers.RemoveAll(p => Foods.Contains(p.GoodId));   // farms＝畑を残す（持ち主は貴族＝農家の予算から注文が出ない）
        foreach (var g in r.Goods) if (g.Id != Catalog.LaborId && g.Id != Catalog.FarmLaborId) r.Markets[g.Id].Stock = 1e9;
        foreach (var id in Foods) { r.Markets[id].Price = Px; r.Markets[id].Stock = foodStock; r.Markets[id].TargetStock = 100; }
        int i = r.Pops.FindIndex(p => p.ClassName == who); Assert.True(i >= 0 && r.Pops[i].Size > 0, $"前提：{who} が居る");
        if (others is { } o) foreach (var p in r.Pops) p.SetSavings(o * p.Size);
        r.Pops[i].SetSavings(savings); r.Pops[i].EarnedPerMonth = new MoneyPerMonth(1e6);   // 月の頭に〈先月の稼ぎ〉へ写る＝贅沢を欲しい額は手元よりずっと大きい
        return new Board { W = w, R = r, I = i, Price = r.Markets.Select(m => m.Price).ToArray() };
    }
    /// <summary>層の翌月の食の代金（手の式）を、同じ盤を 1 か月回して先に知る。</summary>
    static double Bill(string who, double harvest = 0.6) { var b = New(who, 1e6, harvest: harvest); b.Run(); return b.Market(b.P) * Px; }
    static void Near(double want, double got, double scale, double rel = 1e-9) => Assert.True(Math.Abs(want - got) <= rel * scale, $"期待 {want:R}・実際 {got:R}（物差し {scale:R}）");

    [Theory]
    [InlineData("工場労働者", 0.8, 0.8, 0.0)]
    [InlineData("工場労働者", 1.5, 1.0, 0.0)]
    [InlineData("工場労働者", 2.0, 1.0, 0.0)]
    [InlineData("工場労働者", 2.5, 1.0, 0.5)]
    [InlineData("職人", 1.5, 1.0, 0.0)]
    [InlineData("職人", 2.5, 1.0, 0.5)]
    [InlineData("教師", 2.5, 1.0, 0.5)]
    [InlineData("貴族", 2.5, 1.0, 0.5)]
    [InlineData("農民", 2.5, 1.0, 0.5)]
    public void 今月の食を買い_翌月の食の代金を残し_余りだけで食の外を買う(string who, double hand, double food, double other)
    {
        double f = Bill(who); Assert.True(f > 0);
        var b = New(who, hand * f); b.Run();
        Near(food * f, b.FoodPaid(b.P), f); Near(other * f, b.OtherPaid(b.P), f);
        Near((hand - food - other) * f, (b.P.Savings.Value - b.P.EarnedPerMonth.Value), f + b.P.EarnedPerMonth.Value);   // 残りは貯蓄に在る
    }

    [Fact]
    public void 資本家は投資の枠を除いた手元で同じ式()
    {
        double f = Bill("資本家"); var probe = New("資本家", 1); double free = 1.0 - probe.W.Coef.IndInvestmentFrac.Value;
        var b = New("資本家", 2.5 * f / free); b.Run();
        Near(f, b.FoodPaid(b.P), f); Near(0.5 * f, b.OtherPaid(b.P), f);
    }

    /// <summary>食の前に受け取る給与は食の代金に当たる＝その分は残さない。給与 1.2F・貯蓄 0 なら 0.2F を食の外に使える。給与 0.6F・貯蓄 1.6F なら残すのは 0.4F だけ＝0.8F を使える。</summary>
    [Theory, InlineData(0.0, 1.2, 0.2), InlineData(1.6, 0.6, 0.8), InlineData(2.5, 0.0, 0.5)]
    public void 兵は食の前に受け取る給与の分を残さない(double save, double pay, double other)
    {
        double f = Bill("兵士");
        var b = New("兵士", save * f); Assert.Equal(b.I, b.R.SoldierPopIndex); b.R.SoldierPayBudget = pay * f; b.Run();
        Near(f, b.FoodPaid(b.P), f); Near(other * f, b.OtherPaid(b.P), f);
    }

    [Fact]
    public void 自分の畑で足りる農家は何も残さない()
    {
        var b = New("農民", 100, harvest: 3.0, farms: true);
        b.Run();
        Assert.True(b.P.SubsistenceShare >= 1.0 && S<double>("SsHh") >= 1.0, $"前提：自給の率 1・収穫は足りる（{b.P.SubsistenceShare:R}・{S<double>("SsHh"):R}）");
        Near(0, b.Market(b.P), b.P.Size); Assert.True(b.P.FoodMet > 0.999 * b.P.FoodNeed);
        Near(0, S<double[]>("FoodKeep")[b.I], 100);
        Near(100, b.OtherPaid(b.P), 100);
    }

    /// <summary>安い食が切れた月：野菜 0.25 は州の必要の 4 割だけ・パン 1.0 は十分＝代金の単価 0.4×0.25＋0.6×1.0＝0.7。ほかの層は野菜しか買えない額しか持たない＝野菜の棚が 1 回目に切れる。
    /// 見る層は代金の 1.5 倍を持ち、1 回目の籠は代金ちょうどまで。野菜が届かなかった分は、翌月へ残すはずのお金も使ってパンで埋めて食べ切る。</summary>
    [Fact]
    public void 安い食が切れた月は残すはずのお金も使って食べ切る()
    {
        const string who = "工場労働者"; const double cheap = 0.25, dear = 1.0, unit = 0.4 * cheap + 0.6 * dear;
        double all, mine; { var a = New(who, 1e6); a.Run(); all = a.R.Pops.Sum(a.Market); mine = a.Market(a.P); }
        double f = mine * unit;
        var b = TwoFoods(who, 1.5 * f, cheap, 0.4 * all, dear, 1e9, others: 0.2);
        b.Run();
        Near(all, b.R.Pops.Sum(b.Market), all); Near(f, b.Market(b.P) * S<double>("F2CheapUnit"), f, 1e-6);   // 代金の単価は 0.7
        double veg = b.R.Markets[Catalog.VegetableId].PopBought![b.P.ClassId];
        Assert.True(b.FoodPaid(b.P) > 1.05 * f, $"前提：1 回目の籠（代金 {f:R} まで）では足りず、残すはずのお金に手を付けた（払い {b.FoodPaid(b.P):R}・野菜 {veg:R}）");
        Assert.True(b.P.FoodMet >= b.P.FoodNeed * (1 - 1e-9), $"食べ切る（{b.P.FoodMet / b.P.FoodNeed:R}）");
        Near(0, b.OtherPaid(b.P), f);
    }

    static Board TwoFoods(string who, double savings, double vegPx, double vegQ, double breadPx, double breadQ, double? others = null)
    {
        var b = New(who, savings, foodStock: 0, others: others);
        void Put(int id, double px, double q) { b.R.Markets[id].Price = b.Price[id] = px; b.R.Markets[id].Stock = q / (1.0 - Catalog.Goods[id].WearRatePerMonth); }   // 月の頭に傷む分を足して置く
        foreach (var id in Foods) b.R.Markets[id].Price = b.Price[id] = 5.0;
        Put(Catalog.VegetableId, vegPx, vegQ); Put(Catalog.BreadId, breadPx, breadQ);
        return b;
    }

    /// <summary>高い食は、翌月の代金を残した残りで買う：野菜 0.25・パン 1.0 とも十分＝代金の単価 0.25。手元 1.5F の層は食に F しか払わず（野菜だけ）、3F の層は 2F まで使える。どちらも食べ切る。
    /// 許しの 1% は、食の頭が籠の費用を手元に合わせる解き方（ニュートン法 4 回）の残りと、その分を 2 回目に買い足す値の差。</summary>
    [Theory, InlineData(0.6, 0.6), InlineData(1.0, 1.0), InlineData(1.5, 1.0), InlineData(3.0, 2.0)]
    public void 高い食は翌月の代金を残した残りで買う(double hand, double most)
    {
        const string who = "工場労働者"; const double cheap = 0.25;
        double f; { var a = New(who, 1e6); a.Run(); f = a.Market(a.P) * cheap; }
        var b = TwoFoods(who, hand * f, cheap, 1e9, 1.0, 1e9); b.Run();
        Near(most * f, b.FoodPaid(b.P), most * f, 0.01);
        Near(Math.Min(1, hand), b.P.FoodMet / b.P.FoodNeed, 1, 0.01);
    }

    /// <summary>手元が代金の 1 倍と 2 倍の前後で、食の払いも食の外の払いも跳ばない。</summary>
    [Theory, InlineData(1.0), InlineData(2.0), InlineData(3.0)]
    public void 手元の境目で払いは連続(double at)
    {
        const string who = "工場労働者"; const double cheap = 0.25, eps = 1e-6;
        double f; { var a = New(who, 1e6); a.Run(); f = a.Market(a.P) * cheap; }
        (double Food, double Other) Pay(double hand) { var b = TwoFoods(who, hand * f, cheap, 1e9, 1.0, 1e9); b.Run(); return (b.FoodPaid(b.P), b.OtherPaid(b.P)); }
        var lo = Pay(at - eps); var hi = Pay(at + eps);
        Assert.True(Math.Abs(hi.Food - lo.Food) <= 4 * eps * f, $"食 {lo.Food / f:R} → {hi.Food / f:R}");
        Assert.True(Math.Abs(hi.Other - lo.Other) <= 4 * eps * f, $"食の外 {lo.Other / f:R} → {hi.Other / f:R}");
    }

    /// <summary>荷の借りの在る商人：清算の頭で翌月の食の代金だけを残して返す→その代金で食べる→稼ぎが入った次の清算がまた 1 か月分だけを残し、その月も食だけを買う。2 か月とも月の経済を通す。借りが在っても残すのは 1 か月分（2 か月分でない）。</summary>
    [Fact]
    public void 借りの在る商人でも残すのは1か月分()
    {
        const string who = "商人"; double f = Bill(who);
        var b = New(who, 2.5 * f); b.P.Debt = new MoneyStock(1000 * f); b.Run();
        Near(f, b.FoodPaid(b.P), f); Near(0.5 * f, b.OtherPaid(b.P), f);
        var c = New(who, 3 * f); c.P.Debt = new MoneyStock(1000 * f);
        for (int month = 0; month < 2; month++)
        {
            if (month > 0) { c.P.SetSavings(4 * f); foreach (var id in Foods) c.R.Markets[id].Price = Px; }   // 稼ぎが入った後の手元（代金の 4 倍）・食の値は同じ
            c.Price = c.R.Markets.Select(m => m.Price).ToArray();
            Bank.Lend(c.W, c.P, -c.P.BillBack(EconomyStep.NextFoodOf(c.R, c.W).Of(c.R, c.I)));
            Near(f, c.P.Savings.Value, f, 1e-6);   // 清算が残した手元＝手の式の代金の 1 か月分
            c.P.EarnedPerMonth = new MoneyPerMonth(1e6); c.P.PaidPerMonth = default; c.Run();
            Near(1, c.P.FoodMet / c.P.FoodNeed, 1, 1e-6); Near(0, c.OtherPaid(c.P), f, 1e-6);   // 食だけを買う
        }
    }

    /// <summary>〔(2350) c369nf〕相手が 0 の盤から戻る：手元 0・毎月の稼ぎが代金の 1.5 倍の層。1 か月目は何も買えず、2 か月目から食べ、余りの 0.5 倍を 2 か月ためて、残す分（1 か月分）がそろった 4 か月目から食の外を 0.5 倍ずつ買う。
    /// 残す分を置かない式は 2 か月目から食の外を買う（貯えができない）。2 か月分を残す式は 4 か月目にもまだ買えない。</summary>
    [Fact]
    public void 手元0から戻る_先に食べ_1か月分がたまってから食の外を買う()
    {
        const string who = "工場労働者"; double f = Bill(who), left = 0;
        double[] food = [0, 1, 1, 1, 1], other = [0, 0, 0, 0.5, 0.5], rest = [0, 0.5, 1, 1, 1];
        var b = New(who, 0);
        for (int m = 0; m < food.Length; m++)
        {
            b.P.SetSavings(m == 0 ? 0 : left + 1.5 * f); b.P.EarnedPerMonth = new MoneyPerMonth(1e6);   // 先月の稼ぎが入った手元・贅沢を欲しい額は手元よりずっと大きい
            foreach (var id in Foods) b.R.Markets[id].Price = Px;
            b.Price = b.R.Markets.Select(x => x.Price).ToArray();
            b.Run();
            left = b.P.Savings.Value - b.P.EarnedPerMonth.Value;
            Near(food[m] * f, b.FoodPaid(b.P), f); Near(other[m] * f, b.OtherPaid(b.P), f); Near(rest[m] * f, left, f + b.P.EarnedPerMonth.Value);
        }
    }

    /// <summary>食より先に清算される日用の財（作り手の投入になる石鹸）にも効く：石鹸を投入に持つパンの作り手を 1 つ足す＝石鹸の清算が食より先に来て、取り置きの道を通る。</summary>
    [Theory, InlineData(1.5, false), InlineData(4.0, true)]
    public void 先に清算される石鹸も翌月の代金を残した余りで買う(double hand, bool buys)
    {
        const string who = "工場労働者"; double f = Bill(who);
        var b = New(who, hand * f); int soap = b.W.Coef.SoapGoodId;
        b.R.Markets[soap].Price = b.Price[soap] = 0.001;   // 食の外で一番安い＝家計の順で食のすぐ後（取り置くのは食の代金だけ）
        var src = b.R.Producers.First(p => p.GoodId == Catalog.HealthcareId);
        var bread = new Producer { GoodId = Catalog.BreadId, OwnerPopIndex = src.OwnerPopIndex, LaborPopIndex = src.LaborPopIndex, Inputs = [new Input { GoodId = soap, QtyPerOutput = 0.1 }] };
        b.R.Producers.Add(bread);
        b.Run();
        var order = S<Good[]>("ClearOrder").Select(g => g?.Id ?? -1).ToList();
        Assert.True(order.IndexOf(soap) < order.IndexOf(Catalog.BreadId), "前提：石鹸は食より先に清算される");
        double got = b.R.Markets[soap].PopBought?[b.P.ClassId] ?? 0;
        if (buys) Assert.True(got > 0, "対照：余りが在れば買う"); else Assert.Equal(0.0, got);
        Near(f, b.FoodPaid(b.P), f);
    }

    /// <summary>食が届かない月に、浮いた食の代金が同じ月に食の外へ流れない（番人〈備蓄_主食が在庫切れの月はその予算が日用品へ流れない〉と同じ主張）：
    /// 手元 3F の層の食の外の買いは、食が足りる月も・半分だけ届く月も・棚が空の月も F（買えなかった代金と翌月の代金の両方が残る）。</summary>
    [Theory, InlineData(0.5), InlineData(0.0)]
    public void 食が届かない月も食の外の買いは食が足りる月と同じ(double arrive)
    {
        const string who = "工場労働者"; double all, f; { var a = New(who, 1e6, others: 100); a.Run(); all = a.R.Pops.Sum(a.Market); f = a.Market(a.P) * Px; }
        var b = New(who, 3 * f, foodStock: 0, others: 100); b.R.Markets[Catalog.BreadId].Stock = arrive * all / (1.0 - Catalog.Goods[Catalog.BreadId].WearRatePerMonth);
        foreach (var id in Foods) if (id != Catalog.BreadId) b.R.Markets[id].Price = b.Price[id] = 0.5;
        b.Run();
        double food = b.FoodPaid(b.P);
        Assert.True(arrive == 0 ? food == 0 : food > 0.2 * f && food < 0.8 * f, $"前提：食は一部しか届かない（{food / f:R}）");
        Near(f, b.OtherPaid(b.P), f, 1e-6);
    }

    [Fact]
    public void お金は湧かず消えない()
    {
        double f = Bill("工場労働者");
        var b = New("工場労働者", 2.5 * f); var s0 = b.R.Pops.Select(p => p.Savings.Value).ToArray(); double m0 = b.W.TotalMoney.Value + b.W.Treasury.Value;
        b.Run();
        for (int i = 0; i < s0.Length; i++)
        {
            var p = b.R.Pops[i];
            Assert.Equal(s0[i] + (p.EarnedPerMonth - p.PaidPerMonth).Value, p.Savings.Value);
            Assert.True(p.Savings.Value >= -1e-9 * Math.Max(1, s0[i]), $"{p.ClassName} の貯蓄 {p.Savings.Value:R}");
        }
        Near(m0, b.W.TotalMoney.Value + b.W.Treasury.Value, m0, 1e-12);
    }

    /// <summary>計器 f2_s の〈籠の費用が手元を超える人口〉（OverBud）も、翌月の代金を残した手元で数える：野菜 0.25・パン 1.0 とも十分＝代金の単価 0.25。
    /// 手元 1.5F の層の籠の費用は F を超え（パンを混ぜる）、残した後の手元 F に届かない＝数える。手元が大きい層は数えない。棚が空の月も、籠の最も安い値で数えた代金を残す＝同じ答え。</summary>
    [Fact]
    public void 計器は翌月の代金を残した手元で籠を数える()
    {
        const string who = "工場労働者"; const double cheap = 0.25; bool saved = Instruments.On;
        double f; { var a = New(who, 1e6); a.Run(); f = a.Market(a.P) * cheap; }
        Instruments.On = true;
        try
        {
            double Over(double hand, double shelf = 1e9) { var b = TwoFoods(who, hand * f, cheap, shelf, 1.0, shelf, others: 1e6); foreach (var p in b.R.Pops) if (p != b.P) p.EarnedPerMonth = new MoneyPerMonth(1e9); b.Run(); return Instruments.F2Of(b.W)!.OverBud / b.P.Size; }
            Near(1, Over(1.5), 1); Near(0, Over(50), 1);
            Near(1, Over(2.5), 1); Near(1, Over(2.5, 0), 1); Near(0, Over(50, 0), 1);   // 手元 2.5F：残した後の 1.5F なら超え、残さなければ超えない
        }
        finally { Instruments.On = saved; }
    }
}
