using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1985) c285fo 国営の建設の点数に埋まり（FillOf）を掛けない＝信号の率 s が埋まりを既に読む（二重計上を外した）機構の番人。
/// 事前登録 measurements/m1985_20261217_prereg_fo.txt §5 の F1〜F3。盤面は試験の中で置く。期待の埋まりは試験が自分の式（min(産出÷能力, 1)）で数える。
/// 突然変異（使い捨ての木）：μ1 本線の掛けを戻す→F1 赤／μ2 上流の口の掛けを戻す→F3 赤（measurements/m1985_20261217/mutation.txt）。</summary>
[Collection("Instruments")]
public class BuildFillSignalTests
{
    private static bool Buildable(Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(rg, p) > 0;

    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    private static double SeatPrice(World w, Region rg)
        => FactoryEquipment.SlotBundleCount(w.Coef) * EconomyStep.BundleCost(rg, w.Coef) * (1.0 + w.Coef.ConstructionLaborWageFrac);

    private static double HMonth(World w) => w.GovBondRatePerYear.Value / 12.0;

    /// <summary>席・能力・産出を手で置く（試験の埋まり＝産出÷能力）。</summary>
    private static void Seat(Producer p, double seats, double fill) { p.Scale = seats; p.Capacity = seats; p.Output = seats * fill; }

    /// <summary>儲け π を手で置く（s＝π÷(席×P)−h）。</summary>
    private static void Profit(Producer p, double pi) { p.LastCost = 10.0; p.LastRevenue = 10.0 + pi; }

    private static double OwnFill(Producer p) => p.Capacity > 0 ? Math.Min(p.Output / p.Capacity, 1.0) : double.NaN;

    /// <summary>イギリスの開幕・着工の律速を開き・世界の値段を外し・全ての州の値段を参照の半分（0.05 の門の下）・配給 1・置き済み・国営の意志を今の棟に揃える。</summary>
    private static World Nation()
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
            foreach (var p in r.Producers) { p.ConstructionLeft = 0; p.StateTarget = World.StateUnits(p, w.Coef, true); }
        }
        return w;
    }

    /// <summary>F1：同じ州・同じ財の 2 つの席の工場（棟が載る個体 T は埋まり 0.05・もう一方 N は埋まり 1・同じ席 4）＝州×財の集めが同じ＝s が同じ。
    /// 州の住民層の失業を 0 に置く（失業の重みを外す）＝点数は s そのもの。点数は埋まりに依らず同じで正。μ1〈本線の掛けを戻す〉で T＝N×0.05＝赤。</summary>
    [Fact]
    public void F1_信号が同じなら埋まりが違っても点数は同じ()
    {
        var w = Nation();
        int boards = 0;
        foreach (var r in w.Regions)
        {
            var ok = r.Producers.Where(p => Buildable(r, p)).ToList();
            foreach (var grp in ok.GroupBy(p => p.GoodId))
            {
                var t = World.FindFactory(r, grp.Key);
                if (t is null || !grp.Contains(t) || grp.Count() < 2) continue;
                var n = grp.First(p => !ReferenceEquals(p, t));
                Price(r, t.GoodId, 4.0);
                foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; p.LastRevenue = 0; p.LastCost = 0; }
                foreach (var pop in r.Pops) pop.UnemploymentRate = new Share(0.0);
                Seat(t, 4.0, 0.05); Seat(n, 4.0, 1.0);
                double P = SeatPrice(w, r), h = HMonth(w);
                Profit(t, 3.0 * h * 4.0 * P); Profit(n, 3.0 * h * 4.0 * P);   // 集めの s＝(Σπ−h×8P)÷8P＝2h
                Assert.True(OwnFill(t) < 0.1 && OwnFill(n) > 0.99, $"前提：埋まり T {OwnFill(t)} N {OwnFill(n)}");
                var vt = UtilityAgent.FacilityBuildScore(w, r, t); var vn = UtilityAgent.FacilityBuildScore(w, r, n);
                Assert.Equal(2.0 * h, vt.Signal, 12);
                Assert.Equal(vt.Signal, vn.Signal, 15);
                Assert.True(vt.Score > 0, "点数が正でない " + vt.Score);
                Assert.Equal(vn.Score, vt.Score, 15);
                Assert.Equal(vt.Signal, vt.Score, 15);   // 失業 0＝点数は s そのもの（埋まりを掛けない）
                boards++;
                break;
            }
            if (boards > 0) break;
        }
        Assert.Equal(1, boards);
    }

    /// <summary>F2 の盤（(2208) c340bf・試験の中で全て手で置く＝開幕の世界の値は読まない。席の値段 SeatPrice だけは本体の関数（BundleCost）で、参照の値段 Catalog.RefPrices を読む＝(2255) 0 の 245 で注を直した）：州 1 つ・衣料の工場 1 つ（席 10・1 単位に綿布 0.5 と労働 0.5・地代の割り 0.4）・買い手の層 1 つ（必要 wearNeed×人口。既定 0.3＝数百で全て売れる）。
    /// 値段：衣料 2・綿布 0.4・労働 0.5・ほか 1。月の初めの産出 10・充足 0.5（投入に詰まっている）・綿布の在庫 8（満額の計画 19 に要る 9.5 に足りない）・衣料の在庫 0（買い手の必要は数百＝作った分は全て売れる）。</summary>
    private static (World W, Region R, Producer T) HandBoard(double wearNeed = 0.3)
    {
        const int cloth = Catalog.CottonClothId, wear = Catalog.ClothingId, labor = Catalog.LaborId;
        var mk = new Market[Catalog.Goods.Length];
        for (int g = 0; g < mk.Length; g++) mk[g] = new Market { Price = 1.0 };
        mk[wear].Price = 2.0; mk[cloth].Price = 0.4; mk[labor].Price = 0.5;
        mk[cloth].Stock = 8.0; mk[labor].Stock = 1000.0;
        var t = new Producer
        {
            GoodId = wear, RecipeName = "手置き", BuysLabor = true, LaborPopIndex = 0, OwnerPopIndex = 1, RentShare = new Share(0.4),
            Productivity = 1.0, MarginalCost = 0.0, Scale = 10.0, Output = 10.0, LastInputFill = 0.5,
            Inputs = [new Input(cloth, 0.5), new Input(labor, 0.5)],
        };
        var r = new Region
        {
            Name = "盤", Markets = mk, SlotsPlaced = true, Producers = [t],
            Goods =
            [
                new Good { Id = cloth, Name = "綿布", Tier = GoodTier.Intermediate, RefPrice = 0.4 },
                new Good { Id = wear, Name = "衣料", Tier = GoodTier.Daily, BaseNeed = wearNeed, RefPrice = 2.0, Elasticity = 0.6 },
                new Good { Id = labor, Name = "労働力", Tier = GoodTier.Service, RefPrice = 0.5, NonTradeable = true },
            ],
            Pops =
            [
                new Pop { ClassId = PopClass.Worker, ClassName = "労働者", IsUrban = true, Size = 1000, Savings = new MoneyStock(1e6) },
                new Pop { ClassId = PopClass.Capitalist, ClassName = "資本家", IsUrban = true, Size = 10, Savings = new MoneyStock(1e6) },
            ],
        };
        return (new World([r], new Coefficients { ScaleEconomyGain = 0 }), r, t);   // 規模の経済を切る＝2 つの盤の能力を同じに置く（比べるのは埋まりだけ）
    }

    /// <summary>F2（月の駆動・二重でない証拠）：同じ手置きの盤 2 つ（<see cref="HandBoard"/>）の片方だけ月の初めの投入の充足を 0.2 倍に置いて EconomyStep.Run で 1 か月。
    /// 埋まり（試験の式）の低い側は s（エンジンの帳の π から）も低い＝s が埋まりを既に読む（s の式はこの線で変えない）。
    /// 主張の定義域＝余分に作った 1 単位が利を出す工場（1 単位の儲けが正・作った分が売れる）＝前提の Assert で名指す。売れ残る財では余分の 1 単位は費用だけを足し、少なく作る方が s は高い＝定義域の外
    /// （(2183) c335rf で開幕の世界から選んだ紙の工場がこれに当たった＝measurements/m2208_20261223_f2_split.txt）。</summary>
    [Fact]
    public void F2_埋まりの低い工場は月の駆動で信号の率も低い()
    {
        const double unitProfit = 2.0 - (0.5 * 0.4 + 0.5 * 0.5);   // 手の数：衣料の値段−投入の単価（綿布と労働）
        Assert.True(unitProfit > 0, "前提：1 単位の儲けが正");
        var (wa, ra, ta) = HandBoard(); var (wb, rb, tb) = HandBoard();
        tb.LastInputFill = 0.2 * tb.LastInputFill;
        EconomyStep.Run(ra, wa.Coef, 1.0, wa.Bank, wa);
        EconomyStep.Run(rb, wb.Coef, 1.0, wb.Bank, wb);
        double fa = OwnFill(ta), fb = OwnFill(tb);
        Assert.True(double.IsFinite(fa) && double.IsFinite(fb) && fb < fa, $"前提：埋まり 高 {fa} 低 {fb}（{Catalog.Goods[ta.GoodId].Name} 能力 {ta.Capacity}/{tb.Capacity} 産出 {ta.Output}/{tb.Output} 充足 {ta.LastInputFill}/{tb.LastInputFill}）");
        double qa = ta.Output * ta.LastInputFill, qb = tb.Output * tb.LastInputFill;   // 作った量（試験の式）
        // (2255) 0 の 245：作った量を手の数で固定する。高い側は綿布の在庫で詰まる＝在庫 8÷1 単位に要る綿布 0.5＝16（手で解ける）。低い側は計画（能力×前の月の充足×採算の式）が 10.6 で在庫に届く（5.3＜8）＝計画の量は本体の式の値（手では導かず測って置く）。
        Assert.Equal(8.0 / 0.5, qa, 9);
        // (2404) 0 の 307 の③：低い側の作った量を手の式で書く＝前の月の産出 10 から、目標 14 へ供給の調整の速さ 0.15 だけ寄る（10＋0.15×(14−10)）。目標 14＝能力 tb.Capacity（10 席×1 席 14＝140・月の中で本体が置く値を読むだけ）×前の月の充足 0.1（盤で 0.5 の 0.2 倍）×採算 1（衣料 2＞単位の費用 0.45）×在庫の調整 1（衣料の在庫 0）。10 は盤の Output・0.15 は SupplyAdjustSpeed の既定。作った後の充足は 1（綿布の在庫 8 が計画 5.3 に足りる）＝作った量は産出そのもの。エンジンの関数は呼ばない。
        double targetB = tb.Capacity * (0.2 * 0.5) * 1.0 * 1.0;
        Assert.Equal(10.0 + 0.15 * (targetB - 10.0), qb, 9);
        Assert.Equal(14.0, targetB, 9);
        Assert.True(ta.LastInputFill < 1.0 && qb > 0 && qb < qa, $"前提：高い側は投入に詰まる 充足 {ta.LastInputFill}・作った量 高 {qa} 低 {qb}");
        foreach (var (r, q) in new[] { (ra, qa), (rb, qb) })
        {
            var m = r.Markets[Catalog.ClothingId];
            Assert.True(m.LastShortage > 0 && m.Stock == 0 && Math.Abs(m.LastSold - q) < 1e-9 * q, $"前提：作った分が全て売れる 足りない量 {m.LastShortage} 在庫 {m.Stock} 売れた {m.LastSold} 作った {q}");
        }
        double sa = UtilityAgent.FacilityBuildScore(wa, ra, ta).Signal, sb = UtilityAgent.FacilityBuildScore(wb, rb, tb).Signal;
        Assert.True(double.IsFinite(sa) && double.IsFinite(sb), $"s が測れない {sa} {sb}");
        Assert.True(sb < sa, $"埋まりの低い工場の s が低くない（高 {fa}:{sa}・低 {fb}:{sb}）");
        // 手の式：s＝地代の割り 0.4×1 単位の儲け×作った量÷(席×席の値段)−h
        Assert.Equal(0.4 * unitProfit * qa / (ta.Scale * SeatPrice(wa, ra)) - HMonth(wa), sa, 12);
        Assert.Equal(0.4 * unitProfit * qb / (tb.Scale * SeatPrice(wb, rb)) - HMonth(wb), sb, 12);
    }

    /// <summary>(2255) 0 の 245：F2 の定義域の外の盤（売れ残る財）。買い手の必要を 2（0.002×人口 1000）に絞ると、作った量は売れ切れず衣料の在庫が残る＝余分に作った 1 単位は費用だけを足し、少なく作る側の s の方が高い（F2 の逆向き）。
    /// F2 の主張が〈作った分が全て売れる〉盤に限る事を、この逆の向きで固定する（前提の Assert で売れ残りを名指す）。</summary>
    [Fact]
    public void F2b_売れ残る盤では少なく作る側の信号の方が高い()
    {
        var (wa, ra, ta) = HandBoard(0.002); var (wb, rb, tb) = HandBoard(0.002);
        tb.LastInputFill = 0.2 * tb.LastInputFill;
        EconomyStep.Run(ra, wa.Coef, 1.0, wa.Bank, wa);
        EconomyStep.Run(rb, wb.Coef, 1.0, wb.Bank, wb);
        double qa = ta.Output * ta.LastInputFill, qb = tb.Output * tb.LastInputFill;
        Assert.True(qb > 0 && qb < qa, $"前提：作った量 高 {qa} 低 {qb}");
        foreach (var (r, q) in new[] { (ra, qa), (rb, qb) })
        {
            var m = r.Markets[Catalog.ClothingId];
            Assert.True(m.Stock > 0 && m.LastSold < q - 1e-9 && m.LastSold > 0, $"前提：売れ残る 在庫 {m.Stock} 売れた {m.LastSold} 作った {q}");
        }
        double sa = UtilityAgent.FacilityBuildScore(wa, ra, ta).Signal, sb = UtilityAgent.FacilityBuildScore(wb, rb, tb).Signal;
        Assert.True(double.IsFinite(sa) && double.IsFinite(sb), $"s が測れない {sa} {sb}");
        Assert.True(sb > sa, $"売れ残る盤で少なく作る側の s が高くない（多 {qa}:{sa}・少 {qb}:{sb}）");
        // (2404) 0 の 307 の③：手の式の値とも比べる。売れた分だけが売上（売れた量 0.002×(1000＋10)＝2.02 を値段 2 で）・費用は作った量全部（売れ残りの分も単位の費用 0.45 を払う）＝π＝売上−作った量×0.45。
        // 地代の割りの 0.4 は儲けが正の時だけ地代として抜ける（F2＝0.4×π）。売れ残る盤は π が負＝抜けない＝s＝π÷(席 10×席の値段)−h（0.4 を掛けない）。前提で π＜0 を名指す。
        double sold = 0.002 * (1000.0 + 10.0), pa = sold * 2.0 - qa * 0.45, pb = sold * 2.0 - qb * 0.45;
        Assert.True(pa < 0 && pb < 0 && pa < pb, $"前提：売れ残る盤の儲けが負 多 {pa} 少 {pb}");
        Assert.Equal(pa / (ta.Scale * SeatPrice(wa, ra)) - HMonth(wa), sa, 12);
        Assert.Equal(pb / (tb.Scale * SeatPrice(wb, rb)) - HMonth(wb), sb, 12);
    }

    /// <summary>F3：上流の口（DecideQuarter を通る）。下流 T（値段は参照の 2 倍・埋まり 1・s＝h）・投入 U の配給 0。上流 U（値段は参照の 0.9 倍＝本線の 0.05 の門の下・s＝2h）。
    /// U の埋まりを 1 と 0.05 の 2 つの盤面で回し、どちらも U に +1・T に 0（上流の口の点数 2h×(1＋(1−不足の充足))＞h＝埋まりに依らない）。
    /// μ2〈上流の口の掛けを戻す〉で埋まり 0.05 の盤面は 0.2h 以下＜h＝T に +1＝赤。</summary>
    [Fact]
    public void F3_上流の口の点数も埋まりを掛けない()
    {
        var got = new List<(int T, int U)>();
        foreach (double fillU in new[] { 1.0, 0.05 })
        {
            var w = Nation();
            Region? rg = null; Producer? T = null, U = null;
            foreach (var r in w.Regions)
            {
                foreach (var t in r.Producers.Where(p => Buildable(r, p) && ReferenceEquals(World.FindFactory(r, p.GoodId), p)))
                {
                    var chain = ProductionDiag.ExplainCost(w, r, r.Producers.First(p => p.GoodId == t.GoodId));
                    foreach (var it in chain.Items)
                    {
                        if (it.IsLabor || !(it.Qty > 1e-9) || it.GoodId == t.GoodId) continue;
                        var u = World.FindFactory(r, it.GoodId);
                        if (u is null || !Buildable(r, u) || !new RootSupply(w).Of(u)) continue;
                        rg = r; T = t; U = u; break;
                    }
                    if (rg is not null) break;
                }
                if (rg is not null) break;
            }
            Assert.True(rg is not null, "投入の上流を建てられる州が無い");
            foreach (var p in rg!.Producers)
                if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; p.LastRevenue = 0; p.LastCost = 0; }
            foreach (var pop in rg.Pops) pop.UnemploymentRate = new Share(0.0);
            Seat(T!, 4.0, 1.0); Seat(U!, 4.0, fillU);
            T!.SmoothedMargin = 0.5; U!.SmoothedMargin = 0.5;
            Price(rg, T.GoodId, 2.0); Price(rg, U.GoodId, 0.9);
            rg.Markets[U.GoodId].LastRation = new Share(0.0);
            double P = SeatPrice(w, rg), h = HMonth(w);
            Profit(T, 2.0 * h * 4.0 * P); Profit(U, 3.0 * h * 4.0 * P);
            var vt = UtilityAgent.FacilityBuildScore(w, rg, T); var vu = UtilityAgent.FacilityBuildScore(w, rg, U);
            Assert.Equal(h, vt.Score, 9);                       // 本線の T＝s＝h（失業 0）
            Assert.True(vu.Excess <= 0.05, "前提：上流は本線の門の下 " + vu.Excess);
            Assert.Equal(2.0 * h, vu.Signal, 9);
            Assert.True(Math.Abs(OwnFill(U) - fillU) < 1e-12, "前提：上流の埋まり " + OwnFill(U));
            int t0 = T.StateTarget, u0 = U.StateTarget;
            new UtilityAgent().DecideQuarter(w);
            got.Add((T.StateTarget - t0, U.StateTarget - u0));
        }
        Assert.Equal(2, got.Count);
        Assert.Equal((0, 1), got[0]);
        Assert.Equal((0, 1), got[1]);   // 上流の埋まり 0.05 でも同じ選び
    }
}
