using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>労働時間の法は、工場で雇われる労働だけに掛かる（台帳 A143・A145）の番人。事前登録 measurements/m2340_20261227_prereg_hl.txt [5] の ③〜⑨。
/// 倍＝1−届き×(1−法の比)・届き＝国が直に治める割合×行政の足り具合（その州）。期待は手の数。新しい関数を呼ばない＝着手前の本体に置いても動く（突然変異の mold）。</summary>
public class LawHoursFactoryOnlyTests
{
    private readonly ITestOutputHelper _out;
    public LawHoursFactoryOnlyTests(ITestOutputHelper o) { _out = o; }

    private const double Eight = 0.8568484;   // 8 時間の法の比：Y(48)÷Y(63)＝47.23377÷55.125

    private static World France() => new Simulation(NationConfig.France().ToScenario(71), new NullAgent()).World;

    private static void Reach(Region r, double rule, double admin) { r.Rule = [rule, 1.0 - rule, 0.0, 0.0]; r.AdminFill = admin; }

    /// <summary>同じ開幕の写し 2 つで州の 1 か月を回す（法の比 <paramref name="ratio"/> と 1.0）。返り＝工場の労働力の財を作る行ごとの能力の比。</summary>
    private static double[] LaborRatios(double ratio, double rule, double admin)
    {
        World a = France(), b = France();
        Reach(a.Region, rule, admin); Reach(b.Region, rule, admin);
        EconomyStep.Run(a.Region, a.Coef, ratio, a.Bank, a); EconomyStep.Run(b.Region, b.Coef, 1.0, b.Bank, b);
        return Ratios(a.Region, b.Region);
    }

    private static double[] Ratios(Region a, Region b)
    {
        var v = Enumerable.Range(0, b.Producers.Count).Where(i => b.Producers[i].GoodId == Catalog.LaborId && b.Producers[i].Capacity > 0)
            .Select(i => a.Producers[i].Capacity / b.Producers[i].Capacity).ToArray();
        Assert.True(v.Length >= 1, "前提：工場の労働力を作る行がある");
        return v;
    }

    private static void Near(double want, double got, double tol, string what) => Assert.True(System.Math.Abs(got - want) <= tol, $"{what}：{got:R} は {want} のはず");

    /// <summary>③ ⚠突然変異：届きから行政の足り具合を外す→2・4 行目が赤。</summary>
    [Theory]
    [InlineData(1.0, 1.0, 0.85685)]
    [InlineData(1.0, 0.5, 0.92842)]
    [InlineData(0.5, 1.0, 0.92842)]
    [InlineData(0.5, 0.5, 0.96421)]
    [InlineData(1.0, 0.0, 1.0)]
    public void 八時間の法は届いた割合だけ工場の労働力の能力を減らす(double rule, double admin, double want)
    {
        foreach (double x in LaborRatios(Eight, rule, admin)) Near(want, x, 1e-5, $"治める割合 {rule}・行政 {admin}");
    }

    /// <summary>④ 本体を 1 か月。法だけが違う 2 つの写しで、工場の労働力の外の作り手の能力は 1 ビットも変わらない。
    /// ⚠突然変異：農業労働力にも掛ける・FactoryBoost に倍を残す・本体の呼び所が 1.0 を渡す→赤。</summary>
    [Fact]
    public void 八時間の法は畑も鉱山も工場も工房も農業労働も技師も変えない()
    {
        World Month(WorkHours law)
        {
            var sim = new Simulation(NationConfig.France().ToScenario(71), new NullAgent()); var w = sim.World;
            w.WorkHours = w.Policy.WorkHours = law;
            foreach (var r in w.Regions) Reach(r, 1.0, 1.0);
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            Assert.Equal(law, w.WorkHours);
            return w;
        }
        World a = Month(WorkHours.Eight), b = Month(WorkHours.Unlimited);
        int labor = 0, farm = 0, field = 0, mine = 0, factory = 0, artisan = 0, engineer = 0;
        for (int k = 0; k < b.Regions.Count; k++)
        {
            Region ra = a.Regions[k], rb = b.Regions[k];
            for (int i = 0; i < rb.Producers.Count; i++)
            {
                Producer pa = ra.Producers[i], pb = rb.Producers[i];
                if (!(pb.Capacity > 0)) continue;
                string name = $"{rb.Name}・{Catalog.Goods[pb.GoodId].Name}・{pb.RecipeName}";
                if (pb.GoodId == Catalog.LaborId) { labor++; Near(0.85685, pa.Capacity / pb.Capacity, 1e-5, name); continue; }
                Assert.True(System.BitConverter.DoubleToInt64Bits(pa.Capacity) == System.BitConverter.DoubleToInt64Bits(pb.Capacity), $"{name} の能力が法で動いた：{pa.Capacity:R} と {pb.Capacity:R}");
                if (pb.GoodId == Catalog.FarmLaborId) farm++;
                else if (pb.GoodId == Catalog.AdvLaborId) engineer++;
                else if (Catalog.IsMineral(pb.GoodId)) mine++;
                else if (pb.IsRgo) field++;
                else if (pb.LaborPopIndex == rb.ArtisanPopIndex) artisan++;
                else factory++;
            }
        }
        _out.WriteLine($"工場の労働力 {labor}・農業労働 {farm}・技師 {engineer}・鉱山 {mine}・畑 {field}・工房 {artisan}・ほか {factory}");
        Assert.True(labor > 0 && farm > 0 && engineer > 0 && mine > 0 && field > 0 && artisan > 0 && factory > 0, $"前提：見る種類が揃う（{labor}・{farm}・{engineer}・{mine}・{field}・{artisan}・{factory}）");
    }

    /// <summary>⑤ ⚠突然変異：届きを国の平均に→赤。</summary>
    [Fact]
    public void 届きの違う2つの州では倍が違う()
    {
        World a = France(), b = France();
        Assert.True(a.Regions.Count >= 3, "前提：州が 3 つ以上");
        foreach (var w in new[] { a, b })
        {
            Reach(w.Regions[0], 0.9, 1.0); Reach(w.Regions[1], 0.3, 1.0);
            for (int k = 0; k < 2; k++) EconomyStep.Run(w.Regions[k], w.Coef, ReferenceEquals(w, a) ? Eight : 1.0, w.Bank, w);
        }
        foreach (double x in Ratios(a.Regions[0], b.Regions[0])) Near(0.87116, x, 1e-5, "届き 0.9 の州");
        foreach (double x in Ratios(a.Regions[1], b.Regions[1])) Near(0.95705, x, 1e-5, "届き 0.3 の州");
    }

    /// <summary>⑥ 縛らない法（1.0）では、届きが 0 でも 1 でも、数でなくても、工場の労働力の能力は同じ。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(double.NaN)]
    public void 縛らない法では届きに依らない(double admin)
    {
        World a = France(), b = France();
        Reach(a.Region, 1.0, 1.0); Reach(b.Region, 1.0, admin);
        EconomyStep.Run(a.Region, a.Coef, 1.0, a.Bank, a); EconomyStep.Run(b.Region, b.Coef, 1.0, b.Bank, b);
        foreach (double x in Ratios(a.Region, b.Region)) Assert.Equal(1.0, x);
    }

    /// <summary>⑦ 1 州の盤：働き手 10000 人の州と、労働力だけを買う工場 1 つ。注文は同じで法の比だけが違う写し 2 つを 1 か月動かし、工場の労働力の値段を手の式の値と比べる（供給が減る→値段が上がる、の 1 歩だけ。能力の側は ③〜⑥）。
    /// 前の月の産出は 0＝その月の供給 S＝0.15×10000×法の比・注文 D＝0.15×工場の能力。値段は参照の 0.5 倍から始め、1 日の動き a＝0.48×(D−S)÷(D＋S)÷30 で 30 日：
    /// 品薄（a が 0 以上）は 0.5×(1＋a)^30・余り（a が負）は 0.5×(1＋0.25a)^30（留保賃金が 1 日に 0.25 だけ下がる）。下の数は本体の外で日ごとに回した値（事前登録 measurements/m2372_20261228_prereg_mt.txt [3]）。
    /// 注文 0 の行は対照＝買い手が無ければ、供給の量が違っても値段は同じ。
    /// ⚠突然変異：倍を能力に掛けない・倍の向きを逆に・値段が供給を読まない→4 行とも赤（(2380) 3 通りを 1 つずつ入れて回して数えた＝注文のある 3 行は値段で赤・注文 0 の行は M1・M2 が供給の前提・M3 が値段で赤）。</summary>
    [Theory]
    [InlineData(2100.0, 0.5611043960866495, 0.5415858641041953)]   // 両方の州が品薄
    [InlineData(1350.0, 0.505928579573233, 0.49685172623770557)]   // 法のある州だけ品薄＝片方は上がり片方は下がる
    [InlineData(900.0, 0.4895292125373505, 0.4852154836315429)]    // 両方が余る＝上がらない（下がり方が小さい）
    [InlineData(0.0, 0.44335351607649187, 0.44335351607649187)]
    public void 八時間の法は減った供給の分だけ工場の労働力の値段を上げる(double demand, double wantEight, double wantNone)
    {
        double eight = MonthWage(Eight, demand), none = MonthWage(1.0, demand);
        _out.WriteLine($"注文 {demand}：8 時間 {eight:R}・縛らない {none:R}・比 {eight / none:R}");
        Near(wantEight, eight, 1e-9, "8 時間の値段"); Near(wantNone, none, 1e-9, "縛らない値段");
        if (demand > 2000) Assert.InRange(eight / none, 1.02, 1.30);
    }

    private static double MonthWage(double ratio, double demand)
    {
        const int L = Catalog.LaborId, Y = Catalog.ClothingId;
        static Good G(int id) { var d = Catalog.Goods[id]; return new Good { Id = id, Name = d.Name, Tier = d.Tier, BaseNeed = 0, RefPrice = 1.0, Elasticity = d.Elasticity, WearRatePerMonth = d.WearRatePerMonth, NonTradeable = d.NonTradeable }; }
        var mk = Enumerable.Range(0, Catalog.Goods.Length).Select(_ => new Market { Price = 1.0, TargetStock = 1 }).ToArray();
        mk[L].Price = mk[L].ReservationWage = 0.5; mk[Y].Price = 10.0;
        var r = new Region
        {
            Id = 0, Name = "盤", Goods = [G(L), G(Y)], Markets = mk, ChildLaborLegal = 0,
            Pops = [new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 10000, Savings = new MoneyStock(1e6) }, new Pop { ClassId = 3, ClassName = "資本家", IsUrban = true, Size = 100, Savings = new MoneyStock(1e6) }],
            Producers = [new Producer { GoodId = L, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0 },
                         new Producer { GoodId = Y, Productivity = demand / 0.15 / 100, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, Inputs = [new Input(L, 1.0)] }],
        };
        Reach(r, 1.0, 1.0);
        var w = new World([r], new Coefficients());
        EconomyStep.Run(r, w.Coef, ratio, null, w);
        Near(1500 * ratio, mk[L].LastProduced, 1e-6, "前提：供給"); Near(demand, mk[L].LastDemand, 1e-6, "前提：注文");
        Assert.Equal(0.5, mk[L].Price);   // 前提：月の経済は値段を書かない＝動かすのは下の 1 行だけ
        MarketFlow.StepDay(r, w.Coef, Calendar.DaysPerMonth);
        return mk[L].Price;
    }

    /// <summary>⑧ 床は月の暮らしを保つ賃金＝籠×頭数÷能力。能力だけが減るので床が 1÷倍 だけ上がる。</summary>
    [Fact]
    public void 最低賃金の床は能力が減った分だけ上がる()
    {
        double Floor(double ratio)
        {
            var w = France(); var r = w.Region; Reach(r, 1.0, 1.0);
            EconomyStep.Run(r, w.Coef, ratio, w.Bank, w);
            double basket = MinimumWageFloor.BasketPerPerson(r, MinimumWageLaw.Living), floor = MinimumWageFloor.PerUnit(r, Catalog.LaborId, MinimumWageLaw.Living);
            Assert.True(basket > 0 && floor > 0, "前提：籠と床が立つ");
            return floor / basket;
        }
        Near(1.16707, Floor(Eight) / Floor(1.0), 1e-5, "床÷籠 の比");
    }

    /// <summary>⑨ 建てる見込みと職人の開業の見込みは法の段で変わらない（代価は労働の値段と供給で出る）。⚠突然変異：OneSeatNow に法の倍を足す→赤。</summary>
    [Fact]
    public void 建設と開業の見込みは法の段で変わらない()
    {
        var w = France(); var c = w.Coef;
        foreach (var x in w.Regions) EconomyStep.Run(x, c, 1.0, w.Bank, w);
        var r = w.Regions.First(x => x.ArtisanPopIndex >= 0 && x.Producers.Any(p => FactoryEquipment.Eligible(p) && Discovery.Gate(x, p) > 0));
        foreach (var p in r.Producers.Where(p => p.LaborPopIndex == r.ArtisanPopIndex || FactoryEquipment.Eligible(p)))
        {
            p.LastInputFill = 1;
            r.Markets[p.GoodId].Price = System.Math.Max(r.Markets[p.GoodId].Price, 10 * (EconomyStep.MineralSelfCost(p, r, c, w) + EconomyStep.InputCostPerUnit(p, r, r, c)));
        }
        double[] Look(WorkHours law)
        {
            w.WorkHours = w.Policy.WorkHours = law; w.WorkHoursValue = law.Hours();
            return [EconomyStep.VacantArtisanEarned(r, w), .. r.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0).Select(p => EconomyStep.OneSeatNow(p, w, r, Discovery.Gate(r, p), out _))];
        }
        double[] a = Look(WorkHours.Unlimited), b = Look(WorkHours.Eight);
        Assert.True(a[0] > 0 && a.Skip(1).Count(v => v > 0) >= 3, $"前提：見込みが立つ（開業 {a[0]}・工場 {a.Skip(1).Count(v => v > 0)}）");
        Assert.Equal(a, b);
    }
}
