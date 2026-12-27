using System.Globalization;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>民間の建設の望みを工場の儲けから決める式の番人（設計 root1223_privinvest.md 版 4 §2・§5 の盤 1〜14・16〜19 と、本体の配線）。盤の番号は設計の表のまま。
/// D＝k×(儲けの項＋E)・k＝δ÷(h＋δ)。盤は h 0.002・δ 0.003＝k 0.6。期待は全て手の数。
/// 甲＝スロット 20・売上 100・費用 40・国の取り分 0.25（民間の儲け 45）／乙＝スロット 5・売上 30・費用 50（損 20）／丙＝スロット 0・1 スロットの儲け 1.12・投入の届き 1。</summary>
[Collection("Instruments")]
public class PrivateBuildFromProfitTests
{
    private const double H = 0.002, D = 0.003, Near = 1e-9;
    private static readonly int[] FactoryGoods = [.. Enumerable.Range(0, Catalog.Goods.Length).Where(g => FactoryEquipment.Eligible(new Producer { GoodId = g, BuysLabor = true, Inputs = [new Input(Catalog.LaborId, 1.0)] }))];

    /// <summary>工場 1 つと、その 1 スロットの儲け（値段 1−原価）×作る量 1。</summary>
    private sealed record F(double Slots, double State = 0, double Rev = 0, double Cost = 0, double PerSlot = 0, double Fill = 1, double Gate = 1, bool Bankrupt = false);

    private static readonly F A = new(20, 5, 100, 40), B = new(5, 0, 30, 50), C = new(0, PerSlot: 1.12);

    private static Region Board(params F[] fs)
    {
        var ps = fs.Select((f, i) => new Producer
        {
            GoodId = FactoryGoods[i], BuysLabor = true, Scale = f.Slots, BuiltScale = f.State, LastRevenue = f.Rev, LastCost = f.Cost, LastInputFill = f.Fill, Bankrupt = f.Bankrupt,
            LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Inputs = [new Input(Catalog.LaborId, 1.0)],
        }).ToList();
        return new Region { Id = 0, Name = "盤", SlotsPlaced = true, Discovered = Enumerable.Repeat(true, 4096).ToArray(), Goods = [], Pops = [], Producers = ps, Markets = [.. Catalog.Goods.Select(_ => new Market { Price = 1.0 })] };
    }

    private static FactoryEquipment.BuildMoney Want(double h, params F[] fs) => FactoryEquipment.PrivateBuildMoney(Board(fs), new RatePerMonth(h), new RatePerMonth(D), [.. fs.Select(f => f.Gate)], [.. fs.Select(_ => 1.0)], [.. fs.Select(f => 1.0 - f.PerSlot)], null);

    private static void Is(double want, double got, string what, double tol = Near) => Assert.True(Math.Abs(want - got) <= tol, $"{what}：手の数 {want}・実際 {got}");

    [Fact]
    public void 盤1_儲けから損を引き_最良の見込みを1つだけ足す()
    {
        var w = Want(H, A, B, C);
        Is(15.672, w.Money, "望み 0.6×(45−20＋1.12)"); Is(0.672, w.Est, "見込みの分"); Assert.Equal(2, w.Pick); Is(45, w.Gains, "儲け"); Is(20, w.Losses, "損"); Is(0.6, w.K, "割合");
        Is(1.12 / 26.12, w.EstShare, "見込みの工場へ行く割合");
    }

    [Fact]
    public void 盤2と3_スロットの数だけでは望みは動かず_国債の利回りが上がれば減る()
    {
        Is(15.672, Want(H, A with { Slots = 40, State = 10 }, B, C).Money, "甲のスロットだけ 2 倍（儲けは同じ＝空きが増えただけ）");
        Is(7.836, Want(0.007, A, B, C).Money, "h 0.007＝割合 0.3");
    }

    [Fact]
    public void 盤4と5と7_工場の無い州でも望みは0に固まらず_工場の種類を増やしても膨らまない()
    {
        Is(0.672, Want(H, C, new F(0, PerSlot: 0.5)).Money, "スロット 0 だけの州"); Is(0.672, Want(H, B, C).Money, "赤字の工場と丙だけ");
        var many = Enumerable.Range(0, 27).Select(i => new F(0, PerSlot: i == 11 ? 1.12 : 0.01 * i)).ToArray(); var w = Want(H, many);
        Is(0.672, w.Money, "27 財が全部スロット 0"); Assert.Equal(11, w.Pick);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(0.01, 0.99)]
    [InlineData(0.5, 0.5)]
    [InlineData(1.0, 0.0)]
    public void 盤6_建ちながら見込みから実の儲けへ滑らかに替わる(double slots, double share)
    {
        var w = Want(H, new F(slots, Rev: 1.12 * slots, PerSlot: 1.12));
        Is(0.672, w.Money, $"スロット {slots}"); Is(share, w.EstShare, "見込みの割合");
    }

    [Fact]
    public void 盤8_国の損は民間の望みから引かない() => Is(27.672, Want(H, A, B with { State = 5 }, C).Money, "乙が全部国の持分");

    [Fact]
    public void 盤9と10_倒産した工場と門の閉じた工場は数えず_数でない値は望みを壊さない()
    {
        Is(15.672, Want(H, A, B, C, new F(9, Rev: 500, Bankrupt: true), new F(9, Rev: 500, Gate: 0), new F(0, PerSlot: 9, Gate: 0)).Money, "倒産・門の外");
        Is(15.672, Want(H, A, B, C, new F(2, Rev: double.NaN), new F(0, PerSlot: double.NaN)).Money, "数でない儲けと見込み");
        Is(0, Want(H).Money, "工場が 1 つも無い"); Assert.Equal(-1, Want(H).Pick);
    }

    [Fact]
    public void 盤11から13_投入の来ない工場は選ばず_投入が来た月に開く()
    {
        var mill = new F(0, PerSlot: 5, Fill: 0);
        var w = Want(H, mill, C); Is(0.672, w.Money, "投入の来ない製粉と丙"); Assert.Equal(1, w.Pick);
        Is(0, Want(H, mill, C with { Fill = 0 }).Money, "投入が 1 つも来ない州");
        w = Want(H, mill with { Fill = 0.5 }, C with { Fill = 0 }); Is(1.5, w.Money, "製粉に半分届いた"); Assert.Equal(0, w.Pick);
    }

    [Fact]
    public void 盤14_損が儲けを超える州は儲けからは建てず_損が減れば続けて戻る()
    {
        F black = new(2, Rev: 60); F red(double loss) => new(30, Cost: loss);
        Is(0, Want(H, black, red(80)).Money, "損 80・儲け 60"); Is(0, Want(H, black, red(60)).Money, "ちょうど 0"); Is(0.006, Want(H, black, red(59.99)).Money, "0 の手前とつながる");
    }

    // ---------------- 配り（盤 16〜19）
    private static double[] Given(double share, int pick, bool pickBankrupt = false)
    {
        var r = Board(new F(1), new F(3), new F(0), new F(0)); var c = new Coefficients();
        double[] margin = [1, 0.5, 0.25, 0]; for (int i = 0; i < 4; i++) { var p = r.Producers[i]; p.SmoothedMargin = margin[i]; p.Capacity = p.Scale; p.Output = p.Scale; }   // 満席＝今の重みは 1：0.5：0.25：0
        if (pickBankrupt) r.Producers[pick].Bankrupt = true;
        double[] before = [.. r.Producers.Select(p => p.Scale)]; double built = 10 * FactoryEquipment.BundlesPerSlot(r.Producers[0], c);
        double given = FactoryEquipment.DistributeSlots(r, c, built, null, share, pick);
        Is(10, given, "配った和＝束÷1 スロットの束の数", 1e-9); return [.. r.Producers.Select((p, i) => (p.Scale - before[i]) / given)];
    }

    private static void Shares(double[] want, double[] got) { for (int i = 0; i < want.Length; i++) Is(want[i], got[i], $"工場 {i} の割合"); }

    [Fact]
    public void 盤16から19_見込みの分は名指しの工場へ_残りは今の重みで配り_名指しがつぶれていれば重みへ戻す()
    {
        Shares([4 / 7.0, 2 / 7.0, 1 / 7.0, 0], Given(0, 3)); Shares([4 / 7.0, 2 / 7.0, 1 / 7.0, 0], Given(0, -1));
        Shares([0.4, 0.2, 0.1, 0.3], Given(0.3, 3)); Shares([0, 0, 0, 1], Given(1, 3)); Shares([0.4, 0.2, 0.4, 0], Given(0.3, 2));
        Shares([4 / 7.0, 2 / 7.0, 1 / 7.0, 0], Given(0.3, 3, pickBankrupt: true));
    }

    // ---------------- 本体の配線
    private static double[] Col(World w, params string[] names) => [.. names.Select(n => Instruments.PbuildRaw(w)![Array.IndexOf(Instruments.PbuildHeaderText.Split('\t'), n) - 3])];

    /// <summary>1 か月：工場の先月の売上と費用を手で置いた州を回し、計器 pbuild_s の 1 か月分を返す。全ての工場は 1 スロット以上・費用は売上の後に足す赤字の工場 1 つの分だけ＝見込みは立たない。</summary>
    private static (Region R, World W, double[] V) Month(Action<World, Region>? set = null, double savings = 1e9, double rev = 7, double loss = 4)
    {
        var sim = FactorySlotLinkTests.Make(1.5); var w = sim.World; w.WarmupFrozen = false; var r = FactorySlotLinkTests.Board(w);
        FactoryEquipment.PlaceSlots(r, w.Coef); Assert.True(r.SlotsPlaced);
        var fac = r.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt).ToList(); Assert.True(fac.Count >= 4);
        foreach (var p in r.Producers) { p.LastRevenue = p.LastCost = 0; if (FactoryEquipment.Eligible(p)) p.BuiltScale = 0; }
        foreach (var p in fac) p.Scale = 2; fac[0].LastRevenue = rev; fac[0].BuiltScale = 0.5; fac[1].LastCost = loss;   // 民間の取り分 0.75×(1−傷みで比は同じ)
        r.Pops[r.InvestorPopIndex].SetSavings(savings); set?.Invoke(w, r);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        return (r, w, Col(w, "want", "estWant", "budget", "planned", "paid", "gains", "losses"));
    }

    private static T Gauged<T>(Func<T> f)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pbfp_" + Guid.NewGuid().ToString("N"));
        try { Instruments.Configure(dir, "*"); Instruments.SelectTables("pbuild_s"); return f(); }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    [Fact]
    public void 本体の望みは先月の儲けと国債の利回りの手の数() => Gauged(() =>
    {
        double yearly = 0;
        var (_, _, v) = Month((w, _) => { w.GovBondRatePerYear = new RatePerYear(0.084); yearly = w.Coef.IndDepreciation; });
        Assert.Equal(0.003, yearly);
        Is(0.3 * (0.75 * 7 - 4), v[0], "0.003÷(0.007＋0.003)×(5.25−4)"); Is(0, v[1], "見込みは立たない"); Is(5.25, v[5], "儲け"); Is(4, v[6], "損"); Is(v[0], v[3], "予算が足りるので計画＝望み");
        Assert.True(v[4] > 0 && v[4] <= v[3] * (1 + 1e-9), $"払い {v[4]}・計画 {v[3]}");
        return 0;
    });

    /// <summary>空き（スロット 2 倍・作った量 0）・工業化度・識字は、先月の儲けが同じなら望みを動かさない＝二重に数えない。</summary>
    [Fact]
    public void 本体の望みは空きと工業化度と識字を直には読まない() => Gauged(() =>
    {
        double want = Month().V[0]; Assert.True(want > 0);
        (string, Action<World, Region>)[] sets =
        [
            ("空き", (_, r) => { foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p) && p.Scale > 0) { p.Scale *= 2; p.BuiltScale *= 2; p.HeadsLastMonth = 0; } }),
            ("工業化度", (_, r) => r.Industrialization = 5), ("識字", (w, _) => { foreach (var p in w.AllPops()) p.Literacy = 0; }),
        ];
        foreach (var (n, f) in sets) Is(want, Month(f).V[0], n + "だけを替えた州の望み", 1e-12);
        return 0;
    });

    [Fact]
    public void 本体は貯金の割合までしか建てず_貯金0なら払いも0() => Gauged(() =>
    {
        var (r, w, v) = Month(savings: 1); Is(0.05, v[2], "予算＝貯金 1×0.05"); Is(0.05, v[3], "計画は予算で切れる"); Assert.True(v[0] > 0.05 && v[4] <= 0.05 * (1 + 1e-9), $"望み {v[0]}・払い {v[4]}");
        Is(0, Month(savings: 0).V[4], "貯金 0");
        return 0;
    });

    /// <summary>スロットが 1 つも無い州：投入の届いた儲かる工場が 1 つ在れば、その工場にだけスロットが立つ（全ての工場がスロット 0 の州が 0 に固まらない）。投入が来なければ何も建たない。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(0.0)]
    public void 本体の工場の無い州は_投入の届く最良の1つから始まる(double fill) => Gauged(() =>
    {
        var (r, _, v) = Month((w, r) =>
        {
            foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.LastRevenue = p.LastCost = 0; p.SmoothedMargin = 0; p.LastInputFill = fill; r.Markets[p.GoodId].Price = 50; }
        });
        var got = r.Producers.Where(p => FactoryEquipment.Eligible(p) && p.Scale > 0).ToList();
        if (fill > 0) { Assert.True(v[0] > 0 && v[0] == v[1], $"望み {v[0]}・見込み {v[1]}"); Assert.Single(got); }
        else { Is(0, v[0], "投入の来ない州の望み"); Assert.Empty(got); }
        return 0;
    });

    /// <summary>見込みの 1 工場だけが残る州の 1 か月：全ての工場をスロット 0・投入の届き 0 にし、工場 1 つだけに届き <paramref name="fill"/> と、採算がちょうど <paramref name="pf"/> になる値段（原価×(1＋0.5×採算)）を置く。
    /// 返り＝計器の望みと見込み・手の数〈0.003÷(0.007＋0.003)×(値段−原価)×7÷1 個の労働×採算×届き×水の効き〉。
    /// <paramref name="hydro"/>＝水力発電の工場で見る：州の水はスロット 2 つ分・水車がもう 2 つ分を引く＝水の効き 1/2。
    /// <paramref name="law"/>＝労働時間の法（見込みには掛からない）・<paramref name="civilWar"/>＝内戦中（能力 0.8 倍）。
    /// <paramref name="unplacedSlots"/>≧0＝スロットを置く前の州：頭数の立った工場が 1 つも無いので月の頭では置かれず、その工場の頭数（この月の能力の段が書く）が unplacedSlots 個分になる生産性を置く。取り分（Scale）は 0.3＝スロットの数ではない。</summary>
    private static (double[] V, double Hand) EstMonth(double pf, double fill, bool hydro = false, double unplacedSlots = -1, WorkHours law = WorkHours.Unlimited, bool civilWar = false)
    {
        static bool Hy(Producer p) => p.GoodId == Catalog.ElectricityId && p.RecipeName == "水力発電";
        static bool Mill(Producer p) => p.GoodId == Catalog.LaborId && p.RecipeName == "水車";
        bool before = unplacedSlots >= 0; var sim = FactorySlotLinkTests.Make(1.5); var w = sim.World; w.WarmupFrozen = false; w.GovBondRatePerYear = new RatePerYear(0.084);
        var r = w.Regions.First(x => x.CapitalEnabled && x.InvestorPopIndex >= 0 && x.Producers.Any(Hy) && x.Producers.Any(Mill));
        var fac = r.Producers.Where(FactoryEquipment.Eligible).ToList(); foreach (var p in fac) p.HeadsLastMonth = before ? 0 : 10;
        if (!before) FactoryEquipment.PlaceSlots(r, w.Coef); Assert.Equal(!before, r.SlotsPlaced);
        foreach (var p in fac) { p.Scale = p.BuiltScale = p.Output = p.SmoothedMargin = p.LastInputFill = p.EffFill = p.LastRevenue = p.LastCost = 0; }
        var f = hydro ? r.Producers.First(Hy) : fac.First(p => Discovery.Gate(r, p) > 0 && !p.Bankrupt && p.Inputs.Count > 1 && p.Inputs.Any(i => i.GoodId == Catalog.LaborId));
        if (hydro)
        {
            r.Discovered = w.Discovered; w.Discovered[f.DiscoveryRow] = true; r.HydroPotential = 1.5; foreach (var m in r.Producers.Where(Mill)) m.Output = 0;
            var mill = r.Producers.First(Mill); mill.Output = 140; mill.LastInputFill = 1; Assert.Equal(0.5, r.HydroEta(), 12);
        }
        Assert.True(FactoryEquipment.Eligible(f) && Discovery.Gate(r, f) == 1.0 && !f.Bankrupt, "見込みの工場の前提"); f.LastInputFill = fill; Assert.Equal(1.0, r.ProductivityBonus);   // 前提：州の生産性の倍は 1（手の数に入れない）
        double labor = f.Inputs.Single(i => i.GoodId == Catalog.LaborId).QtyPerOutput;
        if (before) { f.Scale = 0.3; f.Productivity = unplacedSlots * 7.0 / (labor * r.Pops[f.LaborPopIndex].Size); }
        double mc = f.MarginalCost * w.CostPriceLevel + f.Inputs.Sum(i => r.Markets[i.GoodId].Price * i.QtyPerOutput), price = mc * (1 + 0.5 * pf); Assert.True(mc > 0); r.Markets[f.GoodId].Price = price;
        r.Pops[r.InvestorPopIndex].SetSavings(1e9);
        w.WorkHours = w.Policy.WorkHours = law; w.WorkHoursValue = law.Hours(); r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1; r.CivilWarActive = civilWar; Assert.Equal(0.2, w.Coef.CivilWarEconomyDisruption);
        double outside = before ? double.NaN : FactoryEquipment.Earnings(r, w, true, null, null, null, null).Est;
        EconomyStep.Run(r, w.Coef, LaborSupply.LawHoursOutput(law), w.Bank, w); Assert.Equal(!before, r.SlotsPlaced);   // 本体（Simulation）と同じ渡し方
        if (!before) Is(1, 0.3 * outside / Col(w, "estWant")[0], "AI と外国の資本が Run の外で立てる見込み÷建てる側の見込み");   // 置く前の州の頭数は Run の中で書く＝比べない
        return (Col(w, "want", "estWant"), 0.3 * (price - mc) * (7.0 / labor) * pf * fill * (hydro ? 0.5 : 1.0) * (civilWar ? 0.8 : 1.0));
    }

    /// <summary>本体の見込みは〈値段−原価〉×1 スロットの能力×採算×前の月の投入の届き。採算が 1 に届かない値段（0.4・0.7）で、採算を落とした配線を見分ける。</summary>
    [Theory]
    [InlineData(0.4, 0.5)]
    [InlineData(0.7, 1.0)]
    public void 本体の見込みは採算と投入の届きを掛けた手の数(double pf, double fill) => Gauged(() =>
    {
        var (v, hand) = EstMonth(pf, fill); Assert.True(hand > 0); Is(1, v[1] / hand, "見込み÷手の数"); Is(v[0], v[1], "儲けが無いので望み＝見込み"); return 0;
    });

    /// <summary>内戦の混乱は、建てる側の見込みと、AI と外国の資本が Run の外で立てる見込みの両方に同じだけ掛かる（2 つの一致は EstMonth の中で見る）。労働時間の法はどちらにも掛からない（代価は労働の値段で出る）。</summary>
    [Theory]
    [InlineData(WorkHours.Eight, false)]
    [InlineData(WorkHours.Unlimited, true)]
    [InlineData(WorkHours.Eight, true)]
    public void 本体の見込みと外の口の見込みは内戦の混乱を同じだけ掛け労働時間の法を掛けない(WorkHours law, bool civilWar) => Gauged(() =>
    {
        var (v, hand) = EstMonth(0.7, 0.5, law: law, civilWar: civilWar); Assert.True(hand > 0); Is(1, v[1] / hand, "見込み÷手の数"); return 0;
    });

    /// <summary>水力発電の見込みは、州の水を水車と分け合った後の効きで立つ（水の無い分のスロットを建てない）。</summary>
    [Fact]
    public void 本体の水力発電の見込みは州の水の効きを掛けた手の数() => Gauged(() =>
    {
        var (v, hand) = EstMonth(0.4, 0.5, hydro: true); Assert.True(hand > 0); Is(1, v[1] / hand, "見込み÷手の数"); return 0;
    });

    /// <summary>スロットを置く前の州は、頭数から数えたスロットで空きを見る（この州の Scale は取り分で、スロットの数ではない）：頭数が 1/4 スロット分なら見込みは 3/4 スロット分・2 スロット分なら見込みは立たない。</summary>
    [Theory]
    [InlineData(0.25, 0.75)]
    [InlineData(2.0, 0.0)]
    public void 本体のスロットを置く前の州は_頭数から数えたスロットで空きを見る(double slots, double left) => Gauged(() =>
    {
        var (v, hand) = EstMonth(0.4, 0.5, unplacedSlots: slots); Assert.True(hand > 0); Is(left, v[1] / hand, "見込み÷1 スロット分の手の数"); return 0;
    });
}
