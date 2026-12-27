using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1842) c250rs 席 0 の再開の注文の機構の番人（事前登録 measurements/m1842_20261213_prereg_rs.txt の G1〜G3）。盤面は試験の中で置く：
/// 仏（種 31）を 1 か月回して席を置いた州の、門が開いた席になる工場 1 つを席 0（Scale・BuiltScale・産出・作りたい量を 0）にし、持ち主の貯蓄と投入の在庫を厚くする。
/// 対照は同じ種・同じ置きの盤面で <see cref="EconomyStep.SeatZeroOrderOffForTest"/> を立てた前の規則（席 0 の工場は注文を出さない）。
/// 突然変異 μ1〜μ4 の表は measurements/m1842_20261213/mutation_rs.txt。</summary>
public class ReignitionSeatZeroTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    /// <summary>盤面：種 31 の仏を 1 か月。<paramref name="priceOverMc"/>＝止めた工場の財の値段÷その工場の単位費用（mc）。<paramref name="liftOtherSeatZero"/>＝州の他の席 0 の工場の席を 1e-3 へ上げる（G3）。
    /// <paramref name="zeroTarget"/>＝選んだ工場を席 0 にする（偽なら席は正のまま）。</summary>
    private static (World w, Region r, Producer p) Board(double priceOverMc, bool liftOtherSeatZero, bool zeroTarget = true, int skip = 0, bool scaleOne = false)
    {
        var sim = new Simulation(Fr(31), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        foreach (var r in w.Regions)
        {
            if (!r.SlotsPlaced) continue;
            var p = r.Producers.FirstOrDefault(q => FactoryEquipment.Eligible(q) && Discovery.Gate(r, q) > 0 && !q.Bankrupt && q.Scale > 0
                && q.OwnerPopIndex >= 0 && q.OwnerPopIndex < r.Pops.Count && q.Inputs.Any(i => i.GoodId != Catalog.LaborId && i.QtyPerOutput > 0));
            if (p is null) continue;
            if (skip > 0)
            {   // skip 番目の候補（州ごとに 1 つ目の候補を数える・同じ種なら同じ工場）
                var cand = r.Producers.Where(q => FactoryEquipment.Eligible(q) && Discovery.Gate(r, q) > 0 && !q.Bankrupt && q.Scale > 0
                    && q.OwnerPopIndex >= 0 && q.OwnerPopIndex < r.Pops.Count && q.Inputs.Any(i => i.GoodId != Catalog.LaborId && i.QtyPerOutput > 0)).ToList();
                if (skip >= cand.Count) { skip -= cand.Count; continue; }
                p = cand[skip]; skip = 0;
            }
            if (scaleOne) { p.Scale = 1e-6; p.BuiltScale = 1e-6; p.Output = 0; p.DesiredOutput = 0; p.ConstructionLeft = 0; }
            if (zeroTarget) { p.Scale = 0; p.BuiltScale = 0; p.Output = 0; p.DesiredOutput = 0; p.ConstructionLeft = 0; }
            if (liftOtherSeatZero)
                foreach (var q in r.Producers) if (!ReferenceEquals(q, p) && FactoryEquipment.Eligible(q) && q.Scale == 0) q.Scale = 1e-3;
            var owner = r.Pops[p.OwnerPopIndex];
            owner.SetSavings(Math.Max(owner.Savings.Value, 1e9));   // 持ち主の予算が注文を満たす（充足率 1）
            foreach (var inp in p.Inputs) r.Markets[inp.GoodId].Stock = Math.Max(r.Markets[inp.GoodId].Stock, 1e6);   // 投入の在庫＝配給率が正
            double mc = EconomyStep.MineralSelfCost(p, r, w.Coef, w) + EconomyStep.InputCostPerUnit(p, r, r, w.Coef);
            Assert.True(mc > 0, "前提が崩れた：単位費用が正でない");
            r.Markets[p.GoodId].Price = mc * priceOverMc;
            return (w, r, p);
        }
        throw new Xunit.Sdk.XunitException("前提が崩れた：席を置いた州に、門が開いた席になる工場（投入あり・持ち主あり）が無い");
    }

    private static void Step(World w, Region r, bool oldRule)
    {
        EconomyStep.SeatZeroOrderOffForTest = oldRule;
        try { EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w); }
        finally { EconomyStep.SeatZeroOrderOffForTest = false; }
    }

    /// <summary>州の全ての POP・市場・生産者の月の値（ビットで比べる）。</summary>
    private static double[] Snap(Region r)
    {
        var x = new List<double>();
        foreach (var p in r.Pops) { x.Add(p.Savings.Value); x.Add(p.PaidPerMonth.Value); x.Add(p.EarnedPerMonth.Value); x.Add(p.RemainingBudget); }
        foreach (var m in r.Markets) { x.Add(m.Price); x.Add(m.Stock); x.Add(m.LastDemand); }
        foreach (var q in r.Producers) { x.Add(q.Output); x.Add(q.DesiredOutput); x.Add(q.LastInputFill); x.Add(q.LastRevenue); x.Add(q.LastCost); }
        return x.ToArray();
    }

    private static void AssertBitEqual(double[] a, double[] b, string what)
    {
        Assert.Equal(a.Length, b.Length);
        Assert.True(a.Length > 100, $"{what}：比べた値が少なすぎる（{a.Length}）");
        for (int i = 0; i < a.Length; i++)
            Assert.True(BitConverter.DoubleToInt64Bits(a[i]) == BitConverter.DoubleToInt64Bits(b[i]), $"{what}：{i} 番目が前の規則と違う（{a[i]} 対 {b[i]}）");
    }

    /// <summary>G1：席 0・門が開いた・採算が正（値段＝mc の 100 倍＝採算の乗数 1）の工場は投入の注文を出し、持ち主が払い、投入の財の作り手の売上が同じ額だけ増える（保存）。
    /// 前の規則（対照）では持ち主の払いも投入の作り手の売上も増えない。⚠μ1（席 0 の枝を外す）で赤。</summary>
    [Fact]
    public void G1_席0で門が開き採算が正の工場は投入の注文を出し持ち主の払いは売り手の売上()
    {
        var (wa, ra, pa) = Board(100.0, false);
        var (wb, rb, pb) = Board(100.0, false);
        var s0 = ra.Pops.Select(p => p.Savings.Value).ToArray();
        Step(wa, ra, oldRule: false);
        Step(wb, rb, oldRule: true);
        double paidA = ra.Pops[pa.OwnerPopIndex].PaidPerMonth.Value, paidB = rb.Pops[pb.OwnerPopIndex].PaidPerMonth.Value;
        Assert.True(paidA - paidB > 0, $"席 0 の工場の持ち主の払いが増えない（新 {paidA}・前 {paidB}）＝注文が出ていない");
        // 売り手の売上：止めた工場の投入の財を作る生産者の売上の和（新−前）＝持ち主の払いの増え（同じ請求の行が両方へ入れる）
        var inGoods = pa.Inputs.Select(i => i.GoodId).ToHashSet();
        double revA = ra.Producers.Where(q => inGoods.Contains(q.GoodId)).Sum(q => q.LastRevenue);
        double revB = rb.Producers.Where(q => inGoods.Contains(q.GoodId)).Sum(q => q.LastRevenue);
        double dPaid = paidA - paidB, dRev = revA - revB;
        Assert.True(Math.Abs(dRev - dPaid) <= 1e-6 * Math.Max(1.0, dPaid), $"売り手の売上の増え {dRev} が持ち主の払いの増え {dPaid} と合わない");
        for (int i = 0; i < ra.Pops.Count; i++)
        {
            var p = ra.Pops[i];
            Assert.Equal(s0[i] + (p.EarnedPerMonth - p.PaidPerMonth).Value, p.Savings.Value);   // 月内に貯蓄を書くのは月末の精算だけ（保存）
        }
    }

    /// <summary>G2（盤面）：席 0 でも採算が 0（値段＝mc の半分）なら注文は 0＝州の全ての値が前の規則とビットで同じ。⚠μ4（採算を掛けない）で赤。</summary>
    [Fact]
    public void G2_採算が0なら注文は0で前の規則とビットで同じ()
    {
        var (wa, ra, _) = Board(0.5, false);
        var (wb, rb, _) = Board(0.5, false);
        Step(wa, ra, oldRule: false);
        Step(wb, rb, oldRule: true);
        AssertBitEqual(Snap(ra), Snap(rb), "採算 0");
    }

    /// <summary>G2（式）：門が閉じた（0・NaN）・倒産・席の道が無い州は −1（＝DesiredOutput を読む）。倍率か採算が NaN・無限なら注文の元は 0。⚠μ2（門の条件を外す）で赤。</summary>
    [Fact]
    public void G2_門が閉じた工場と倒産と席の道の無い州は前の規則の値を読む_非有限は0()
    {
        var (_, r, p) = Board(100.0, false);
        p.DesiredOutput = 0.0;
        Assert.Equal(-1.0, EconomyStep.SeatZeroOrderBase(p, true, 0.0, 1.0, 1.0));
        Assert.Equal(-1.0, EconomyStep.SeatZeroOrderBase(p, true, double.NaN, 1.0, 1.0));
        Assert.Equal(-1.0, EconomyStep.SeatZeroOrderBase(p, false, 1.0, 1.0, 1.0));
        Assert.Equal(0.0, EconomyStep.ReignitionBase(p, EconomyStep.SeatZeroOrderBase(p, true, 0.0, 1.0, 1.0)));
        p.Bankrupt = true;
        Assert.Equal(-1.0, EconomyStep.SeatZeroOrderBase(p, true, 1.0, 1.0, 1.0));
        p.Bankrupt = false;
        Assert.Equal(0.0, EconomyStep.SeatZeroOrderBase(p, true, 1.0, double.NaN, 1.0));
        Assert.Equal(0.0, EconomyStep.SeatZeroOrderBase(p, true, 1.0, 1.0, double.NaN));
        Assert.Equal(0.0, EconomyStep.SeatZeroOrderBase(p, true, 1.0, double.PositiveInfinity, 1.0));
        Assert.Equal(0.0, EconomyStep.SeatZeroOrderBase(p, true, 1.0, 1.0, 0.0));
        // 門が開いた席 0 の工場：手計算＝λ0（7）÷素の l×倍率×採算（素の l は投入の表から別の道で引く）
        double l = p.Inputs.First(i => i.GoodId == Catalog.LaborId).QtyPerOutput;
        Assert.Equal(7.0 / l * 2.0 * 0.5, EconomyStep.SeatZeroOrderBase(p, true, 1.0, 2.0, 0.5), 12);
        Assert.Equal(EconomyStep.SeatZeroOrderBase(p, true, 1.0, 2.0, 0.5), EconomyStep.ReignitionBase(p, EconomyStep.SeatZeroOrderBase(p, true, 1.0, 2.0, 0.5)));
        Assert.True(r.SlotsPlaced);
    }

    /// <summary>G3：席が正の工場の注文は前の規則とビットで同じ（州の他の席 0 の工場は席を 1e-3 へ上げた盤面＝席 0 の工場が 1 つも無い）。
    /// 式の側：席が正なら −1（＝DesiredOutput）。⚠μ3（席 0 の条件を外す）で赤。</summary>
    [Fact]
    public void G3_席が正の工場の注文は前の規則とビットで同じ()
    {
        var (wa, ra, pa) = Board(100.0, true, zeroTarget: false);
        var (wb, rb, _) = Board(100.0, true, zeroTarget: false);
        Assert.True(pa.Scale > 0);
        Assert.Equal(-1.0, EconomyStep.SeatZeroOrderBase(pa, true, 1.0, 1.0, 1.0));
        int eligible = ra.Producers.Count(q => FactoryEquipment.Eligible(q) && q.Scale > 0);
        Assert.True(eligible >= 4, $"前提が崩れた：席が正の工場が少ない（{eligible}）");
        Step(wa, ra, oldRule: false);
        Step(wb, rb, oldRule: true);
        AssertBitEqual(Snap(ra), Snap(rb), "席が正");
    }

    /// <summary>(1847) c251rt 盤面 n 番の候補を前後の規則で 1 か月回し、止めた工場の投入の財ごとに <c>[財, 前の LastDemand, 新の LastDemand]</c>・前後の LastInputFill・1 席の元の量（本物の口）を返す。
    /// 1 席の元の量の倍率は、同じ盤面で席を 1e-6 にした対照の能力（Capacity＝席×λ0÷l×倍率）から取る＝式を試験の中で組み直さない。</summary>
    private static (double[][] dem, double fillOld, double fillNew, double baseSeat, Producer p, int[] goods) Probe(int n)
    {
        var (wa, ra, pa) = Board(100.0, false, true, n);
        var (wb, rb, pb) = Board(100.0, false, true, n);
        var (wc, rc, pc) = Board(100.0, false, false, n, scaleOne: true);
        double l = FactoryEquipment.RawLabor(pc);
        double gate = Discovery.Gate(ra, pa);
        double mc = EconomyStep.MineralSelfCost(pa, ra, wa.Coef, wa) + EconomyStep.InputCostPerUnit(pa, ra, ra, wa.Coef);
        double pf = EconomyStep.ProfitFactor(pa, ra.Markets[pa.GoodId].Price, mc, EconomyStep.InputCostPerUnit(pa, ra, ra, wa.Coef), wa.Coef);
        var goods = pa.Inputs.Where(i => i.QtyPerOutput > 0).Select(i => i.GoodId).Distinct().ToArray();
        Step(wc, rc, oldRule: false);
        double boost = pc.Capacity * l / Simulation.SlotLaborPerHead / (1e-6 * (1.0 - wc.Coef.IndDepreciation));   // 席 1e-6 の対照の能力から取る倍率（月の頭に席は傷み（WearSlots）で 1−IndDepreciation 倍になってから能力の行へ入る）
        double bs = EconomyStep.ReignitionBase(pa, EconomyStep.SeatZeroOrderBase(pa, true, gate, boost, pf));   // 席 0 のまま（月の前）に本物の口で取る
        Step(wa, ra, oldRule: false);
        Step(wb, rb, oldRule: true);
        var dem = goods.Select(g => new[] { g, rb.Markets[g].LastDemand, ra.Markets[g].LastDemand }).ToArray();
        return (dem, pb.LastInputFill, pa.LastInputFill, bs, pa, goods);
    }

    /// <summary>G1b：席 0 の工場の注文は投入の財の市場の需要（LastDemand）に入る。投入の財ごとに 新−前 が ReignitionDemandFrac×1 席の元の量×その投入の量×充足 と相対 1e-9 で合う（期待値の元の量は本物の口 SeatZeroOrderBase・ReignitionBase）。
    /// 持ち主の予算が厚い盤面＝充足 1。⚠μ6（需要の行の元を DesiredOutput へ戻す）で赤。</summary>
    [Fact]
    public void G1b_席0の注文は投入の財の市場の需要に入る()
    {
        var (dem, _, _, bs, p, goods) = Probe(0);
        Assert.True(bs > 0, $"前提が崩れた：1 席の元の量が正でない（{bs}）");
        var coef = new Coefficients();
        int checkedN = 0;
        foreach (var d in dem)
        {
            int g = (int)d[0];
            double qty = p.Inputs.Where(i => i.GoodId == g).Sum(i => i.QtyPerOutput);
            double exp = coef.ReignitionDemandFrac.Value * bs * qty;   // 充足 1
            double got = d[2] - d[1];
            Assert.True(Math.Abs(got - exp) <= 1e-9 * Math.Max(Math.Abs(exp), 1e-12), $"財 {g}：需要の新−前 {got} が期待 {exp} と合わない");
            checkedN++;
        }
        Assert.True(checkedN >= 1, "前提が崩れた：調べた投入の財が無い");
    }

    /// <summary>G1c：止めた工場がある投入の財のただ 1 つの需要者の盤面（前の規則の LastDemand が 0・LastInputFill が 0）では、新しい規則の注文が需要を立てて配給が正になり LastInputFill が正になる。
    /// 盤面は候補を順に試して見つける（前 0・新が正・その財の新の需要が期待どおり）。⚠μ6 で赤（見つからない）。</summary>
    [Fact]
    public void G1c_ただ1つの需要者の投入の財は注文で需要が立ちLastInputFillが0から正になる()
    {
        bool found = false; int tried = 0;
        for (int n = 0; n < 40 && !found; n++)
        {
            (double[][] dem, double fo, double fn, double bs, Producer p, int[] goods) r;
            try { r = Probe(n); } catch (Xunit.Sdk.XunitException) { break; }
            tried++;
            if (!(r.fn > 0.0)) continue;   // (2007) c289dz ㉜：前の規則の LastInputFill が 0（需要 0 の月の配り率 0＝旧の錠）を盤面の条件から外した。案 B では需要 0 でも在庫が正なら充足 1＝前 0 の盤面は無い。守る性質（ただ 1 つの需要者の需要が注文の式どおり立つ）は下の Assert のまま
            var sole = r.dem.Where(d => d[1] == 0.0).ToArray();   // 前の規則で需要が 0＝他に需要者がいない財
            if (sole.Length == 0) continue;
            var coef = new Coefficients();
            foreach (var d in sole)
            {
                double qty = r.p.Inputs.Where(i => i.GoodId == (int)d[0]).Sum(i => i.QtyPerOutput);
                double exp = coef.ReignitionDemandFrac.Value * r.bs * qty;
                Assert.True(d[2] > 0 && Math.Abs(d[2] - exp) <= 1e-9 * exp, $"財 {(int)d[0]}：ただ 1 つの需要者の需要 {d[2]} が期待 {exp} と合わない");
            }
            found = true;
        }
        Assert.True(found, $"前提が崩れた：前 0・新が正の LastInputFill になるただ 1 つの需要者の盤面が見つからない（試した {tried}）");
    }
}
