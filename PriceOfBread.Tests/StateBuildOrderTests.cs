using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1957) c279fb 線 3 の 2 回目〈工事中の錠と端数の向き〉の機構の番人（事前登録 measurements/m1957_20261216_prereg_fb.txt の TM1・TM2・TR1・TR2）。
/// TM1・TM2 は世界の月の順（月末の StepStateTargets が傷みの補修を着工→全国の目標か四半期の初日の DecideQuarter）で届く盤面＝(1956) 教訓 ①。
/// TR1・TR2 は合わせ直し（置き・接収）の翌月に国営の建設も売りも起きないこと。盤面は試験の中で置き、期待は試験が自分の式で数える。突然変異は measurements/m1957_20261216/mutation.txt。</summary>
public class StateBuildOrderTests
{
    /// <summary>TM1：財 g の全ての候補の州の作り手を 1 棟（u）の国営の工場にし、全国の目標を上げて Simulation を四半期ずつ回す。月 0.003 の傷みで補修が毎月の終わりに着工し、
    /// 候補はほぼ常に工事中になる。工事中の作り手も全国の目標の +1 棟の候補に残るなら、補修の完成の後に満額の工事が起き、60 四半期の内に補修が終わって +1 棟の満額の工事が着工する（完成は工事の進み＝世界の速さに依るので見ない）。
    /// 〈工事中なら外す〉（World.StepFactoryTargets）を戻すと届かず赤（(1953) c278fb の形も赤）。</summary>
    [Fact]
    public void TM1_月の順で全国の目標の1棟が補修の工事中に上がり補修の後に満額で着工する()
    {
        var sim = FactorySlotLinkTests.Make(); var w = sim.World;
        sim.Run(1);
        var c = w.Coef;
        List<(Region r, Producer p)>? cands = null; int good = -1;
        for (int g = 0; g < Catalog.Goods.Length && cands is null; g++)
        {
            if (Catalog.Goods[g].Tier == GoodTier.Service) continue;
            var cs = new List<(Region r, Producer p)>();
            bool ok = true;
            foreach (var r in w.Regions)
            {
                var p = World.FindFactory(r, g);
                if (p is null || p.Bankrupt || !(Discovery.Gate(r, p) > 0)) continue;
                if (!r.SlotsPlaced || !FactoryEquipment.Eligible(p) || World.ConstructionAfford(r, c) < 0.15 || !(p.Scale > 0)) { ok = false; break; }
                cs.Add((r, p));
            }
            if (ok && cs.Count > 0) { cands = cs; good = g; }
        }
        Assert.True(cands is not null, "候補の州が全て置き済みで着工できる財が無い");
        foreach (var (r, p) in cands!)
        {
            double u = FactoryEquipment.UnitSeats(p, c, true);
            p.BuiltScale = u; p.Scale = Math.Max(p.Scale, u) + 1.0; p.StateTarget = 1; p.ConstructionLeft = 0;
            Assert.Equal(1, w.StateUnitsOf(p, r));
        }
        w.SetFactoryTarget(good, w.FactoryTargetMax);
        int quarters = 60;   // 補修の残り（最大 1 工期）＋満額の工事（1 工期）・工事の進みは採算率×支払い率で名目の工期より遅い（実装の木の鉄で 28 四半期では届かない）
        int repairSeen = 0, raisedQ = -1;
        for (int q = 1; q <= quarters; q++)
        {
            sim.Run(1);
            foreach (var (r, p) in cands) if (p.ConstructionLeft > 0 && p.StateTarget == 1) repairSeen++;
            if (raisedQ < 0 && cands.Any(x => x.p.StateTarget >= 2 && x.p.ConstructionLeft > 0)) raisedQ = q;   // 工事中の作り手の目標が上がった四半期
            Assert.True(raisedQ > 0 || q < 2, $"2 四半期の内に工事中の作り手の目標が上がらない（補修の工事中を見た回 {repairSeen}）");
            foreach (var (r, p) in cands)
            {
                var fs = Catalog.FactorySpec(p.GoodId);
                double full = (1.0 - c.FactoryMaterialFrac.Value) * fs.Cost / (Math.Max(1, fs.Quarters) * (double)Calendar.DaysPerQuarter);   // 満額の日ごとの工賃（試験の式）
                bool fullBuild = p.StateTarget >= 2 && p.ConstructionLeft > 0 && p.ConstructionPayPerDay > 0.9 * full;   // +1 棟の満額の工事（補修は ρ＝傷みの分＝満額の 1 割未満）
                if (fullBuild || w.StateUnitsOf(p, r) >= 2) { Assert.True(raisedQ > 0, "目標が工事中に上がっていない"); return; }
            }
        }
        var diag = string.Join(" ", w.Regions.Select(r => World.FindFactory(r, good) is { } f ? $"[{w.Regions.IndexOf(r)} t{f.StateTarget} u{w.StateUnitsOf(f, r)} cl{f.ConstructionLeft:F0} bk{(f.Bankrupt ? 1 : 0)} gt{Discovery.Gate(r, f):F2}]" : ""));
        var (st9, pv9) = w.NationFactoryUnits(good);
        throw new Xunit.Sdk.XunitException($"{quarters} 四半期で全国の目標の +1 棟が届かない（財 {Catalog.Goods[good].Name}・候補 {cands.Count}・補修の工事中を見た回 {repairSeen}・全国 {w.FactoryTargetOf(good)} 国営 {st9} 民間 {pv9}）{diag}");
    }

    /// <summary>TM2：席の道の国営の工場 A（1 棟）を傷み 1 か月ぶん傷め、月末の StepStateTargets が補修（ρ＝0.003）を着工した後の四半期の初日に DecideQuarter を呼ぶ。
    /// A は工事中でも +1 棟に選ばれて目標が 2 に上がり、今の補修の工事は変わらない（工事を重ねない）。補修の完成の後の StepStateTargets が満額（ρ＝1）の工事を起こし、完成で 2 棟。
    /// 〈工事中なら外す〉（SelfPlay の候補の輪）を戻すと A が選ばれず赤。</summary>
    [Fact]
    public void TM2_月末の補修の後の四半期の初日にAIの1棟が工事中の工場を選ぶ()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[2].World;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1e7); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        w.SetTreasuryRaw(1e12); w.FiscalFundingRatio = new Share(1.0);
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
            for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++)
            { r.Markets[g].Price = 0.5 * Catalog.RefPrices[g] * Math.Max(r.PriceLevel, 1e-9); r.Markets[g].LastRation = new Share(1.0); }
        foreach (var r in w.Regions)
        {
            r.SlotsPlaced = true;
            foreach (var p in r.Producers) { p.ConstructionLeft = 0; p.BuiltScale = 0; p.StateTarget = 0; }
        }
        Region? rg = null; Producer? a = null, b = null;
        foreach (var r in w.Regions)
        {
            if (World.ConstructionAfford(r, w.Coef) < 0.15) continue;
            var ok = r.Producers.Where(p => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt
                && Discovery.Gate(r, p) > 0 && ReferenceEquals(World.FindFactory(r, p.GoodId), p)).ToList();
            if (ok.Count < 2) continue;
            rg = r; a = ok[0]; b = ok.First(p => p.GoodId != a.GoodId);
            break;
        }
        Assert.True(rg is not null && a is not null && b is not null, "着工できる財を 2 つ持つ州が無い");
        int ri = w.Regions.IndexOf(rg!);
        foreach (var p in rg!.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
        double u = FactoryEquipment.UnitSeats(a!, w.Coef, true);
        a.Scale = u; a.Capacity = u; a.Output = u; a.BuiltScale = u; a.StateTarget = 1;   // 国営だけの 1 棟
        b!.Scale = 4.0; b.Capacity = 4.0; b.Output = 4.0;
        a.SmoothedMargin = 0.5; b.SmoothedMargin = 0.5;
        rg.Markets[a.GoodId].Price = 4.0 * Catalog.RefPrices[a.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
        rg.Markets[b.GoodId].Price = 1.2 * Catalog.RefPrices[b.GoodId] * Math.Max(rg.PriceLevel, 1e-9);
        StateBuildSignalTests.ProfitAsPrice(w, rg, a); StateBuildSignalTests.ProfitAsPrice(w, rg, b);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す

        FactoryEquipment.WearSlots(rg, w.Coef.IndDepreciation, null);   // 月の傷み（EconomyStep の月の終わりと同じ口）
        Assert.True(Math.Abs(a.BuiltScale / u - (1 - w.Coef.IndDepreciation)) < 1e-12, "傷みの後の国営の席（棟）" + a.BuiltScale / u);
        w.StepStateSales(); w.StepStateTargets();   // Simulation の月の決済の順（払い下げ StepStateSales は州の環の前・着工 StepStateTargets は月の終わり〔どちらも Simulation の月の決済の関数（MonthSettle の周り）の中の呼び〕）を続けて呼ぶ
        Assert.True(a.ConstructionLeft > 0, "傷みの補修が着工しない＝盤面が世界の月の順を通っていない");
        double repairPay = a.ConstructionPayPerDay;
        var fs = Catalog.FactorySpec(a.GoodId);
        double fullPay = (1.0 - w.Coef.FactoryMaterialFrac.Value) * fs.Cost / (Math.Max(1, fs.Quarters) * (double)Calendar.DaysPerQuarter);
        Assert.True(Math.Abs(repairPay / fullPay - w.Coef.IndDepreciation) < 1e-9, "補修の工賃の比 " + repairPay / fullPay);

        double sA = UtilityAgent.FacilityBuildScore(w, rg, a).Score, sB = UtilityAgent.FacilityBuildScore(w, rg, b).Score;
        Assert.True(double.IsFinite(sA) && double.IsFinite(sB) && sB > 0 && (1 - w.Coef.IndDepreciation) * sA > sB, $"前提：A×(1−待ち) {sA} > B {sB} > 0");
        new UtilityAgent().DecideQuarter(w);   // 四半期の初日
        Assert.Equal(2, a.StateTarget);           // 工事中の A が +1 棟に選ばれ、目標だけ上がる
        Assert.Equal(0, b.StateTarget);
        Assert.Equal(repairPay, a.ConstructionPayPerDay);   // 今の補修の工事は変わらない（工事を重ねない）

        a.ConstructionLeft = 1e-12;   // 盤面：補修の残りを 1 日で終わる量に置く（進み方の式は読まない）
        w.StepConstruction(1);
        Assert.True(a.ConstructionLeft <= 0, "補修が完成していない");
        Assert.True(Math.Abs(a.BuiltScale / u - 1.0) < 1e-9, "補修の後の席（棟）" + a.BuiltScale / u);
        Assert.Equal(2, a.StateTarget);
        w.SetTreasuryRaw(1e12);
        w.StepStateSales(); w.StepStateTargets();   // 次の月の決済（払い下げ→着工）：上げた目標の満額の工事
        Assert.True(a.ConstructionLeft > 0, "補修の完成の後に +1 棟の工事が着工しない");
        Assert.True(Math.Abs(a.ConstructionPayPerDay / fullPay - 1.0) < 1e-9, "+1 棟の工事の比 " + a.ConstructionPayPerDay / fullPay);
        a.ConstructionLeft = 1e-12;
        w.StepConstruction(1);
        Assert.Equal(2, w.StateUnitsOf(a, rg));
        Assert.Equal(ri, w.Regions.IndexOf(rg));
    }

    /// <summary>TM3：同じ財の工事中（傷みの補修）の国営の 1 棟の工場を 2 つの州に置き、四半期の初日の AI の月の枠を〈上げた 1 棟の見込み 1.5 個ぶん〉にする。
    /// 工事中の作り手の上げも上げた 1 棟の見込みを枠に足すなら、同じ四半期に上がるのは 1 つだけ。対照：枠を大きくすると 2 つとも上がる（どちらも候補である確かめ）。
    /// 上げた分を枠に足さない形（腕の前の反証役の中 2 の前）に戻すと 2 つとも上がって赤。</summary>
    [Fact]
    public void TM3_工事中の作り手の上げも月の枠を通る()
    {
        var (w0, _, a0, _, b0, _) = InBuildBoard(capInEst: 1e6);
        Assert.Equal(2, a0.StateTarget); Assert.Equal(2, b0.StateTarget);   // 対照：枠が大きければ 2 つとも上がる
        var (w, _, a, _, b, others) = InBuildBoard(capInEst: 1.5);
        Assert.Equal(0, others);   // 盤面：ほかの州の上げが枠を食っていない
        Assert.Equal(1, (a.StateTarget == 2 ? 1 : 0) + (b.StateTarget == 2 ? 1 : 0));   // 枠は 1 棟ぶん＝上がるのは 1 つ
        Assert.True(a.ConstructionLeft > 0 && b.ConstructionLeft > 0, "補修の工事は続く");
    }

    /// <summary>TM3 の盤面：TM2 と同じ 4 国の英国で、同じ財 g の作り手を 2 つの州で 1 棟の国営の工場にし、1 か月傷めて月末に補修を着工させてから、
    /// 月の枠（0.10×財政の緩衝）を〈上げた 1 棟の見込みの大きい方×capInEst〉に置いて DecideQuarter を 1 回呼ぶ。ほかの州の席の道の作り手は Scale 0（候補にしない）。</summary>
    private static (World w, Region ra, Producer a, Region rb, Producer b, int others) InBuildBoard(double capInEst)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[2].World;
        w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0); w.LastAdminClaimPerMonth = new MoneyPerMonth(1e7);
        w.SetTreasuryRaw(1e12); w.FiscalFundingRatio = new Share(1.0);
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
        {
            r.SlotsPlaced = true;
            for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++)
            { r.Markets[g].Price = 0.5 * Catalog.RefPrices[g] * Math.Max(r.PriceLevel, 1e-9); r.Markets[g].LastRation = new Share(1.0); }
            foreach (var p in r.Producers) { p.ConstructionLeft = 0; p.BuiltScale = 0; p.StateTarget = 0; }
        }
        Producer? Pick(Region r, int g)
        {
            var p = World.FindFactory(r, g);
            return p is not null && p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && Discovery.Gate(r, p) > 0 ? p : null;
        }
        Region? ra = null, rb = null; Producer? a = null, b = null;
        for (int g = 0; g < Catalog.Goods.Length && rb is null; g++)
        {
            if (Catalog.Goods[g].Tier == GoodTier.Service) continue;
            ra = null; a = null;
            foreach (var r in w.Regions)
            {
                var p = Pick(r, g);
                if (p is null) continue;
                if (ra is null) { ra = r; a = p; } else { rb = r; b = p; break; }
            }
        }
        Assert.True(rb is not null && a is not null && b is not null, "前提：同じ財の工場を置ける州が 2 つ");
        foreach (var r in w.Regions) foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
        foreach (var (r, p) in new[] { (ra!, a!), (rb!, b!) })
        {
            double u = FactoryEquipment.UnitSeats(p, w.Coef, true);
            p.Scale = u; p.Capacity = u; p.Output = u; p.BuiltScale = u; p.StateTarget = 1; p.SmoothedMargin = 0.5;
            r.Markets[p.GoodId].Price = 4.0 * Catalog.RefPrices[p.GoodId] * Math.Max(r.PriceLevel, 1e-9);
            StateBuildSignalTests.ProfitAsPrice(w, r, p);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す
            FactoryEquipment.WearSlots(r, w.Coef.IndDepreciation, null);   // 月の傷み
        }
        w.StepStateSales(); w.StepStateTargets();   // 月の決済（払い下げの後に着工）：補修を着工
        Assert.True(a!.ConstructionLeft > 0 && b!.ConstructionLeft > 0, "前提：2 つとも補修の工事中");
        double ea = UtilityAgent.NewFacilityOutlayPerMonth(w, ra!, a, 2), eb = UtilityAgent.NewFacilityOutlayPerMonth(w, rb!, b, 2);
        Assert.True(ea > 0 && eb > 0 && Math.Min(ea, eb) > 0.6 * Math.Max(ea, eb), $"前提：上げた 1 棟の見込みが近い {ea} {eb}");
        double cap = capInEst * Math.Max(ea, eb);
        w.LastAdminClaimPerMonth = new MoneyPerMonth(cap / (0.10 * w.Coef.FiscalStressBufferMonths));   // 月の枠＝0.10×緩衝（SelfPlay.FacilityBuildOutlayShare）
        Assert.True(Math.Abs(0.10 * UtilityAgent.FiscalBufferOf(w) - cap) < 1e-6 * cap, "前提：月の枠");
        new UtilityAgent().DecideQuarter(w);   // 四半期の初日
        int others = 0;
        foreach (var r in w.Regions) foreach (var p in r.Producers) if (!ReferenceEquals(p, a) && !ReferenceEquals(p, b) && p.StateTarget > 0) others++;
        return (w, ra!, a, rb!, b, others);
    }

    /// <summary>TR1：置く前の州の国営の作り手（持分は置く前の棟の整数倍＝どの丸めでも静まる・頭数を大きくして置いた後に 1 棟以上の端数）を切り捨ての棟の目標で置き、PlaceSlots で席へ置き直した翌月に、国営の建設も売りも起きない。
    /// 対照：目標を 1 上げると同じ盤面で着工する（建てられる盤面であることの確かめ）。合わせ直しを切り上げ（覆う棟）に戻すと端数を建てて赤。</summary>
    [Fact]
    public void TR1_置きの合わせ直しの翌月に建ても売りもしない()
    {
        var sim = FactorySlotLinkTests.Make(); var w = sim.World;
        var c = w.Coef;
        var r = FactorySlotLinkTests.Board(w, heads: 5000);
        Assert.All(r.Producers, x => Assert.True(x.ConstructionLeft <= 0 && x.StateTarget == 0, "前提：州に工事と国営の目標が無い"));   // 頭数を大きく＝置いた後の国営の持分が 1 棟以上（1 棟に満たない持分は目標 0＝売りの角・名指した記録）
        Assert.False(r.SlotsPlaced, "前提：置く前の州");
        int ri = w.Regions.IndexOf(r);
        var open = r.Producers.Where(p => FactoryEquipment.Eligible(p) && p.Scale > 0 && !p.Bankrupt && Discovery.Gate(r, p) > 0 && ReferenceEquals(World.FindFactory(r, p.GoodId), p)).ToList();
        Assert.True(open.Count >= 1, "前提：置く前の工場");
        foreach (var p in open)
        {
            double u0 = FactoryEquipment.UnitSeats(p, c, false);   // 置く前の 1 棟（倍率の単位）
            p.Scale = 2 * u0; p.BuiltScale = u0;   // 置く前は 2 棟の工場の 1 棟（棟の整数倍＝切り捨ても切り上げも同じ棟＝前の形でも静まる）・置いた後の席（頭数の席×1/2）は端数になる
            p.StateTarget = (int)Math.Floor(p.BuiltScale / u0 + 1e-9);   // 試験の式（切り捨ての棟）
        }
        FactoryEquipment.PlaceSlots(r, c);
        Assert.True(r.SlotsPlaced);
        open = open.Where(p => p.BuiltScale >= FactoryEquipment.UnitSeats(p, c, true)).ToList();
        Assert.True(open.Count >= 1, "前提：置いた後に 1 棟以上の国営の持分（対照の件数）" + open.Count);
        w.SetTreasuryRaw(1e12);
        int frac = 0;
        var built0 = open.Select(p => p.BuiltScale).ToArray();
        foreach (var p in open)
        {
            double u = FactoryEquipment.UnitSeats(p, c, true), x = p.BuiltScale / u;
            if (Math.Abs(x - Math.Round(x)) > 1e-6) frac++;
        }
        Assert.True(frac >= 1, "前提：置いた後の国営の持分に端数がある（対照の件数）" + frac);
        w.StepStateSales(); w.StepStateTargets();
        for (int i = 0; i < open.Count; i++) Assert.Equal(built0[i], open[i].BuiltScale);   // 売りも起きない
        foreach (var x in r.Producers)   // 建設は FindFactory の個体に載る＝州の全ての作り手を見る
            Assert.True(x.ConstructionLeft <= 0, $"置きの合わせ直しの翌月に国営の建設が起きた（{Catalog.Goods[x.GoodId].Name}）");
        var q = open.First(p => p.BuiltScale > 0);
        q.StateTarget += 1;   // 対照：目標を上げれば同じ盤面で着工する
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(q.ConstructionLeft > 0, "対照：目標を上げても着工しない＝建てられない盤面");
        Assert.Equal(ri, w.Regions.IndexOf(r));
    }

    /// <summary>TR2：接収で国営の持分が 1 棟以上の端数になった翌月に、国営の建設も売りも起きない（接収の速さを 0 にしてから月の駆動を回す）。
    /// (1961) 1 棟に満たない持分の接収は目標 0（切り捨て）＝接収の月も翌月も建てず、国有化法の間は CanSellFactory が売りを拒む（払い下げの輪を作らない）。下限 1 を戻すと接収の月に端数を建てて赤・国有化法の拒みを外すと売り戻して赤。合わせ直しを切り上げに戻すと端数を建てて赤。</summary>
    [Fact]
    public void TR2_接収の合わせ直しの翌月に建ても売りもしない()
    {
        var (w, r, ri, p, u) = SeizeBoard(2.6);
        double built0 = p.BuiltScale;
        Assert.True(built0 / u > 2.0 && built0 / u < 3.0, "前提：接収の後の持分は 2〜3 棟の端数 " + built0 / u);
        Assert.Equal(2, p.StateTarget);
        w.Coef.NationalizationSeizureRate = 0;   // 接収を止めて月の駆動だけを回す
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft <= 0, "接収の翌月に国営の建設が起きた");
        Assert.Equal(built0, p.BuiltScale);
        p.StateTarget = 4;   // 対照：目標を上げれば着工する
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.ConstructionLeft > 0, "対照：目標を上げても着工しない");

        // (1961) c280sz 1 棟に満たない接収（0.4 棟）：目標は切り捨ての 0＝接収の月も翌月も誰も決めていない国営の建設を起こさない。
        //   国有化法の間は売りの他の条件（黒字・資本家の貯蓄・闘争度 0）を置いても CanSellFactory が〈国有化法の対象〉で拒む＝売り戻さない。
        //   対照：国有化法を外すと同じ盤面で端数を売り切る（(1602) の向き＝売れる盤面であることの確かめ）。
        var (w2, r2, ri2, p2, u2) = SeizeBoard(0.4);
        Assert.True(p2.BuiltScale > 0 && p2.BuiltScale < u2, "前提：1 棟に満たない接収 " + p2.BuiltScale / u2);
        Assert.True(p2.ConstructionLeft <= 0, "1 棟に満たない接収の月に国営の建設が起きた");
        Assert.Equal(0, p2.StateTarget);   // 切り捨ての棟（下限なし）
        double b2 = p2.BuiltScale;
        p2.LastRevenue = 100; p2.LastCost = 10; p2.SmoothedMargin = 0.1;   // 売りの他の条件を満たす盤面
        var inv2 = r2.Pops[r2.InvestorPopIndex]; inv2.SetSavings(1e12); inv2.Militancy = 0;
        var why = w2.CanSellFactory(ri2, p2.GoodId);
        Assert.False(why.Ok, "国有化法の対象の端数が売れる");
        Assert.Equal("国有化法の対象", why.Reason);
        w2.Coef.NationalizationSeizureRate = 0;
        w2.StepStateSales(); w2.StepStateTargets();
        Assert.True(p2.ConstructionLeft <= 0, "1 棟に満たない接収の翌月に国営の建設が起きた");
        Assert.True(p2.BuiltScale >= b2, "1 棟に満たない接収の持分を売り戻した");
        Assert.Equal(0, p2.StateTarget);
        r2.NationalizedMask = 0;   // 対照：国有化法が外れた
        w2.StepStateSales(); w2.StepStateTargets();
        Assert.Equal(0.0, p2.BuiltScale);   // 端数を目標 0 の売りで売り切る
    }

    /// <summary>TR3：月の傷みで u をわずかに下回った 1 棟の国営の工場（0.997u）を領土の移りで渡しても、目標は 1 棟のまま＝翌月に払い下げない（腕の前の反証役の中 1）。
    /// 対照：目標が持分を 1 棟以上超える工場（目標 3・持分 0.997u）は、移りで未達の意志が落ちて 1 棟になる。移りの合わせ直しを切り捨てに戻すと目標 0＝持分の全部を売る形で赤。</summary>
    [Fact]
    public void TR3_傷んだ1棟の工場は領土の移りで払い下げない()
    {
        var sim = FactorySlotLinkTests.Make(); var w = sim.World;
        sim.Run(1);
        var c = w.Coef;
        Region? r = null; Producer? a = null, b = null;
        foreach (var rg in w.Regions.Where(x => x.SlotsPlaced && x.Id != 0))
        {
            var ps = rg.Producers.Where(p => FactoryEquipment.Eligible(p) && p.Scale > 0 && !p.Bankrupt && Discovery.Gate(rg, p) > 0 && ReferenceEquals(World.FindFactory(rg, p.GoodId), p)).ToList();
            if (ps.Count >= 2) { r = rg; a = ps[0]; b = ps[1]; break; }
        }
        Assert.True(r is not null, "前提：置き済みの州に工場が 2 つ");
        double ua = FactoryEquipment.UnitSeats(a!, c, true), ub = FactoryEquipment.UnitSeats(b!, c, true);
        a!.Scale = Math.Max(a.Scale, ua); a.BuiltScale = ua; a.StateTarget = 1;   // 1 棟の国営の工場
        b!.Scale = Math.Max(b.Scale, ub); b.BuiltScale = ub; b.StateTarget = 3;   // 対照：目標が持分を 2 棟超える
        FactoryEquipment.WearSlots(r!, c.IndDepreciation, null);   // 月の傷み（EconomyStep の月の終わりと同じ口）
        Assert.True(a.BuiltScale < ua && a.BuiltScale > 0.99 * ua, "前提：傷んだ 1 棟 " + a.BuiltScale / ua);
        Territory.TransferRegion(w, null, r!, Territory.Rehoming.Seceded);
        Assert.Equal(1, a.StateTarget);   // 傷んだ 1 棟は 1 棟のまま（切り捨てなら 0）
        double ga = World.StateGap(a.StateTarget, a.BuiltScale, FactoryEquipment.UnitSeats(a, c, r!.SlotsPlaced));
        Assert.True(!(ga < 0 && -ga >= Math.Min(ua, a.BuiltScale)), "移りの後に売りの規則に入る 不足=" + ga / ua);   // 売りの規則（1 棟以上の持ち過ぎか持分の全部）の外
        Assert.Equal(1, b.StateTarget);   // 対照：未達の意志は移りで落ちる（目標は移る前を超えず持分の切り上げの棟まで）
    }

    /// <summary>接収の盤面：置き済みの州の席の道の工場を全て民間の席 Scale（= share×u の何倍か）にし、抵抗 0・接収の速さ 1・国有化の割合 1 で月の駆動を 1 回だけ回す。</summary>
    private static (World w, Region r, int ri, Producer p, double u) SeizeBoard(double unitsTaken)
    {
        var sim = FactorySlotLinkTests.Make(); var w = sim.World;
        sim.Run(1);
        foreach (var r in w.Regions.Where(x => x.SlotsPlaced))
        {
            if (World.ConstructionAfford(r, w.Coef) < 0.15) continue;
            foreach (var p in r.Producers.Where(p => FactoryEquipment.Eligible(p) && p.Scale > 0 && !p.Bankrupt && p.ConstructionLeft <= 0 && Discovery.Gate(r, p) > 0 && Nationalization.IsNationalized(p.GoodId, -1) && r.Producers.Count(q => q.GoodId == p.GoodId) == 1).ToList())   // 同じ財の作り手が 1 つ（他の作り手の接収の建て足しが同じ個体に載らない）
            {
                if (!ReferenceEquals(World.FindFactory(r, p.GoodId), p)) continue;
                double u = FactoryEquipment.UnitSeats(p, w.Coef, true);
                w.SetTreasuryRaw(1e12);
                w.Coef.NationalizationSeizureRate = 1.0;
                w.Coef.NationalizationStateShare = new Share(1.0);
                w.Coef.SeizureResistanceWeight = 0;
                p.BuiltScale = 0; p.StateTarget = 0; p.Scale = unitsTaken * u;   // 全てを 1 回で接収する（take＝min(差, 速さ×Scale)＝Scale）
                foreach (var q in r.Producers) if (!ReferenceEquals(q, p)) { q.StateTarget = Math.Max(q.StateTarget, (int)Math.Floor(q.BuiltScale / FactoryEquipment.UnitSeats(q, w.Coef, true) + 1e-9)); }
                r.NationalizedMask = -1;   // 全ての部門の印（この財の部門を含む）
                Assert.True(Nationalization.IsNationalized(p.GoodId, r.NationalizedMask), "前提：国有化の印");
                w.StepStateSales(); w.StepStateTargets();
                Assert.True(Math.Abs(p.BuiltScale - unitsTaken * u) < 1e-9 * u, "接収の量 " + p.BuiltScale / u);
                return (w, r, w.Regions.IndexOf(r), p, u);
            }
        }
        throw new Xunit.Sdk.XunitException("接収できる工場が無い");
    }
}
