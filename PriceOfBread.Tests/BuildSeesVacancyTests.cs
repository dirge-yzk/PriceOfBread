using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1614) c186vb 旗 <c>BuildSeesVacancy</c>（建設が工場の空きを見る）の機構の番人。盤面は試験の中で置く。
/// 事前登録 measurements/m1614_20261204_prereg_vb.txt の V1〜V4。突然変異 μ1〜μ6 は measurements/m1614_20261204/mutation.txt。
/// 埋まりの期待は試験が自分の式（席×min(産出÷能力, 1) の和÷席の和）で数える＝本体の Occupancy・FillOf を期待の出所にしない。
/// (1985) c285fo V3・V5・V6 は旧の規則（AI の点数に埋まりを掛ける）の写しの型＝㉜ の改めで新の規則（点数は信号の率 s・埋まりを掛けない）の番人へ作り直した
/// （事前登録 measurements/m1985_20261217_prereg_fo.txt §6・突然変異 measurements/m1985_20261217/mutation.txt）。V4（席の配り）は変えない。</summary>
[Collection("Instruments")]
public class BuildSeesVacancyTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    private static World Fresh(ulong seed) => new Simulation(Fr(seed), new NullAgent()).World;

    /// <summary>門の開いた適格な個体が 4 つ揃う州で、適格な個体を全て席 0・利幅 0・投入の充足 1 に揃え、置き済みにする。</summary>
    private static (Region r, List<Producer> ps) Four(World w)
    {
        foreach (var r in w.Regions)
        {
            var cand = r.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt).Take(4).ToList();
            if (cand.Count == 4)
            {
                foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.SmoothedMargin = 0; p.LastInputFill = 1.0; p.Capacity = 0; p.Output = 0; }
                r.SlotsPlaced = true;
                return (r, cand);
            }
        }
        throw new Xunit.Sdk.XunitException("門が開いた適格な個体が 4 つ揃う州が無い");
    }

    /// <summary>席 seats・稼働 fill（産出÷能力）を手で置く。</summary>
    private static void Seat(Producer p, double seats, double fill) { p.Scale = seats; p.Capacity = seats; p.Output = seats * fill; }



    /// <summary>V3（(1985) 作り直し）：AI の +1 棟と全国目標の州の選びが読む点数（FacilityBuildScore）は、工場の埋まり（産出÷能力）を掛けない＝儲けの信号が同じなら点数も同じ。
    /// 盤面：同じ州の 2 つの工場の値段を参照の 2 倍・1.5 倍に置き（eff 正）、点数の高い方を 1 割未満の埋まりへ、低い方を埋まり 1 へ。点数と選びの順は変わらない。μ1〈本線の掛けを戻す〉で高い方が縮み順が入れ替わる＝赤。</summary>
    [Fact]
    public void V3_AIの点数は埋まりを掛けず選びの順が変わらない()
    {
        var w = Fresh(43);
        var (r, ps) = Four(w);
        var cand = new List<Producer>();
        foreach (var p in ps)
        {
            if (Catalog.Goods[p.GoodId].Tier == GoodTier.Service) continue;
            r.Markets[p.GoodId].Price = Catalog.RefPrices[p.GoodId] * Math.Max(r.PriceLevel, 1e-9) * (cand.Count == 0 ? 2.0 : 1.5);
            Seat(p, 4.0, 1.0);
            StateBuildSignalTests.ProfitAsPriceAll(w, r);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す
            double s0 = UtilityAgent.FacilityBuildScore(w, r, p).Score;   // 埋まり 1 の点数
            if (double.IsFinite(s0) && s0 > 0) cand.Add(p);
            if (cand.Count == 2) break;
        }
        Assert.True(cand.Count == 2, "点数が正の工場が 2 つ揃わない");
        double a0 = UtilityAgent.FacilityBuildScore(w, r, cand[0]).Score, b0 = UtilityAgent.FacilityBuildScore(w, r, cand[1]).Score;
        var (hi, lo, shi, slo) = a0 >= b0 ? (cand[0], cand[1], a0, b0) : (cand[1], cand[0], b0, a0);
        double fillHi = Math.Min(0.09, 0.5 * slo / shi);
        Seat(hi, 4.0, fillHi);
        Assert.True(shi * fillHi < slo, $"前提：旧の規則（×埋まり）なら入れ替わる盤面 {shi}×{fillHi} < {slo}");
        double s1hi = UtilityAgent.FacilityBuildScore(w, r, hi).Score, s1lo = UtilityAgent.FacilityBuildScore(w, r, lo).Score;
        Assert.Equal(shi, s1hi, 12);   // 埋まり 1 割未満でも点数は同じ（儲けの帳は手で置いたまま＝s が同じ）
        Assert.Equal(slo, s1lo, 12);
        Assert.True(s1hi > s1lo, $"選びの順が入れ替わった {s1hi}<={s1lo}");
    }

    /// <summary>V4 ①：新しい席（建った束÷B）は工場の埋まりに比例して多く配られる。利幅と投入の充足が同じ 2 工場（埋まり 1 と 0.25）＝0.8 と 0.2。旗の既定が 0 なら 0.5 ずつ＝赤。</summary>
    [Fact]
    public void V4_新しい席は埋まった工場へ多く配られる()
    {
        var w = Fresh(47);
        var (r, ps) = Four(w);
        Seat(ps[0], 1.0, 1.0); Seat(ps[1], 1.0, 0.25);
        ps[0].SmoothedMargin = 1.0; ps[1].SmoothedMargin = 1.0;
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.26, null);
        Assert.True(given > 1e-9, "席が配られていない " + given);
        Assert.Equal(1.0 + given * 0.8, ps[0].Scale, 12);
        Assert.Equal(1.0 + given * 0.2, ps[1].Scale, 12);
        Assert.Equal(0.0, ps[2].Scale); Assert.Equal(0.0, ps[3].Scale);   // 利幅 0 の工場は重み 0（今の規則）
    }

    // ---- V1′・V2′（(2066) c304bv・旗を使わない形で戻した配線の番人）：旗 BuildSeesVacancy は (1951) で焼き込まれ、V1・V2 の〈旗 0 の同じ盤面との比〉の腕が消えた。
    // 対照の腕は r.SlotsPlaced＝false（SeesVacancy が偽＝望みに埋まりを掛けない道）。同じ盤面の席・頭数・産出をそのまま持つ。読みは計器 fslot_s の desiredUnitsMean（本体が ConsTerms に渡した値）。

    /// <summary>試験の自前の埋まり＝Σ席×min(産出÷能力, 1)÷Σ席（適格・門が開いた・倒産していない・席が正＝席の配りの候補と同じ集合）。本体の Occupancy を期待の出所にしない。席の和が 0 なら 1。</summary>
    private static double OwnOccupancy(Region r)
    {
        double h = 0, s = 0;
        foreach (var p in r.Producers)
        {
            if (!FactoryEquipment.Eligible(p) || !(p.Scale > 0) || p.Bankrupt || !(Discovery.Gate(r, p) > 0)) continue;
            double u = p.Capacity > 0 ? Math.Min(1.0, p.Output / p.Capacity) : 0.0;
            h += p.Scale * u; s += p.Scale;
        }
        return s > 0 ? h / s : 1.0;
    }

    private static string TmpDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_vac_" + Guid.NewGuid().ToString("N"));

    private static double DesiredOf(World w, Region r)
    {
        var c = Instruments.FslotCells(w, r);
        return double.Parse(c[Array.IndexOf(Instruments.FslotHeaderText.Split('\t'), "desiredUnitsMean") - 5], System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>同じ盤面（B を 1e12 にして建設の席の増えを 0 に近づける）を 2 つ作り、置き済みの州の民間の望みを 1 か月分数える。k＝0 は SlotsPlaced を偽にした対照（埋まりを掛けない）・k＝1 はそのまま。
    /// noSeats なら全ての適格な工場の席を 0 にしてから回す（席の和が 0＝空きの席が無い）。返す o は k＝1 の月の後の盤面から試験が数えた埋まり。</summary>
    private static (double[] des, double o) DesiredBothArms(bool noSeats)
    {
        string dir = TmpDir();
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("fslot_s");
            double[] des = new double[2]; double o = double.NaN;
            for (int k = 0; k < 2; k++)
            {
                var sim = FactorySlotLinkTests.Make(1e12); var w = sim.World;
                var r = FactorySlotLinkTests.Board(w);
                FactoryEquipment.PlaceSlots(r, w.Coef);
                Assert.True(r.SlotsPlaced, "席が置かれていない");
                if (noSeats) foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.Capacity = 0; p.Output = 0; }
                double oBefore = OwnOccupancy(r);   // 席を 0 にした盤面は月の中の席の増え（B が大きく 0 に近い）の前の値を使う
                if (k == 0) { r.SlotsPlaced = false; foreach (var p in r.Producers) p.HeadsLastMonth = 0; }   // 対照：SeesVacancy＝偽（望みに埋まりを掛けない）・頭数 0＝月の頭の PlaceSlots（置き済みでなければ置く）が置き直さない（頭数は望みの式に入らない）
                EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
                des[k] = DesiredOf(w, r);
                if (k == 1) o = noSeats ? oBefore : OwnOccupancy(r);
            }
            return (des, o);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    /// <summary>V1′ ：EconomyStep.Run を 1 か月回し、空きのある州の民間の望み（計器 fslot_s の desiredUnitsMean＝本体が ConsTerms に渡した値）が、埋まりを掛けない対照の同じ盤面の望み×試験が自分で数えた埋まり o に相対 1e-9 で合う。
    /// 前提：対照の望みが正・0＜o＜0.9（空きのある盤面）。配線（EconomyStep の掛け算）を外す突然変異 μ1 では比が 1・埋まりの定義を壊す μ2 では o が合わず＝赤。</summary>
    [Fact]
    public void V1p_民間の望みは州の埋まりの倍に縮む()
    {
        var (des, o) = DesiredBothArms(false);
        Assert.True(des[0] > 0, "対照の望みが正でない盤面 " + des[0]);
        Assert.True(o > 0 && o < 0.9, "空きのある盤面でない o=" + o);
        Assert.True(Math.Abs(des[1] - o * des[0]) <= 1e-9 * des[0], $"望み {des[1]} ≠ 対照の望み {des[0]} × 埋まり {o}");
    }

    /// <summary>V2′ ：空きの席が無い州（席の和が 0＝Occupancy は 1）では、望みは埋まりの掛け算の前（対照）と同じ値＝縮まない。V1′ の盤面の席を全て 0 にした形。
    /// 前提：対照の望みが正・試験の数えた o＝1。席の無い州で埋まりを 0 に倒す突然変異（μ4）や SeesVacancy を常に偽にする μ3 は V1′ が受け持つ（この試験は〈掛けない側〉の番人）。</summary>
    [Fact]
    public void V2p_空きの席が無い州では望みは対照と同じ値()
    {
        var (des, o) = DesiredBothArms(true);
        Assert.True(des[0] > 0, "対照の望みが正でない盤面 " + des[0]);
        Assert.Equal(1.0, o);
        Assert.True(Math.Abs(des[1] - des[0]) <= 1e-9 * des[0], $"望み {des[1]} ≠ 対照の望み {des[0]}");
    }

    // ---- V5・V6（腕の前の反証役の指摘 1・3 を直した形の番人）：AI の着工（UtilityAgent.DecideQuarter→TryBuildFacility）を本体で 1 回回す ----

    private static bool Buildable(World w, Region rg, Producer p)
        => p.RecipeName != Simulation.HouseholdRecipeName && FactoryEquipment.Eligible(p) && !p.Bankrupt && p.ConstructionLeft <= 0
           && p.GoodId >= 0 && p.GoodId < Catalog.RefPrices.Length && p.GoodId < rg.Markets.Length
           && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && Discovery.Gate(rg, p) > 0;

    /// <summary>イギリスの国を開幕で作り（k＝0 は旗 0・k＝1 は旗の既定）、着工の律速（バッファ・国庫・支払い率）を十分に開き、世界の値段を外し、全ての州の値段を参照の半分（eff＜0）・配給を 1 に置く＝点数が正の財は試験が値段を上げた物だけ。</summary>
    private static World Nation(int k)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[2].World;
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1e7); w.LastInterestPerMonth = new MoneyPerMonth(0); w.LastMilitaryClaimPerMonth = new MoneyPerMonth(0);
        w.SetTreasuryRaw(1e12); w.FiscalFundingRatio = new Share(1.0);
        w.WorldGoodsPrices = null;
        foreach (var r in w.Regions)
            for (int g = 0; g < r.Markets.Length && g < Catalog.RefPrices.Length; g++)
            { r.Markets[g].Price = 0.5 * Catalog.RefPrices[g] * Math.Max(r.PriceLevel, 1e-9); r.Markets[g].LastRation = new Share(1.0); }
        foreach (var r in w.Regions)   // 置き済みにし、国営の意志を今の棟の数にそろえる（走っている意志の州は AI が飛ばす）＝棟が載る個体（FindFactory）はこの後で選ぶ
        {
            r.SlotsPlaced = true;
            foreach (var p in r.Producers) p.StateTarget = World.StateUnits(p, w.Coef, true);
        }
        return w;
    }

    private static void Price(Region rg, int g, double k) => rg.Markets[g].Price = k * Catalog.RefPrices[g] * Math.Max(rg.PriceLevel, 1e-9);

    /// <summary>V5（(1985) 作り直し）：同じ財に 2 つの製法があり、棟が載る個体（World.FindFactory）T は空いていて（埋まり 0.05）、もう一方 N は席 0。
    /// 競う財 h（埋まり 1・eff 0.5）を同じ州に置く。点数は埋まりを掛けない＝財 g（eff 3）が勝ち、棟は建てる先の個体 T に載る（N には載らない＝(1614) の絞りは残る）。
    /// μ1〈本線の掛けを戻す〉で g の点数が 3×0.05 倍へ縮み h に +1＝赤。</summary>
    [Fact]
    public void V5_AIの財の点数は埋まりを掛けず棟は載る個体へ()
    {
        var built = new (int T, int H, int N)[2];
        int boards = 0;
        for (int k = 1; k < 2; k++)
        {
            var w = Nation(k);
            Region? rg = null; Producer? T = null, N = null, H = null;
            foreach (var r in w.Regions)
            {
                var ok = r.Producers.Where(p => Buildable(w, r, p)).ToList();
                foreach (var grp in ok.GroupBy(p => p.GoodId))
                {
                    var t = World.FindFactory(r, grp.Key);
                    if (t is null || !grp.Contains(t) || grp.Count() < 2) continue;
                    var h = ok.FirstOrDefault(p => p.GoodId != grp.Key && ReferenceEquals(World.FindFactory(r, p.GoodId), p));
                    if (h is null) continue;
                    rg = r; T = t; N = grp.First(p => !ReferenceEquals(p, t)); H = h; break;
                }
                if (rg is not null) break;
            }
            Assert.True(rg is not null, "同じ財に 2 つの製法を持つ州が無い");
            Price(rg!, T!.GoodId, 4.0); Price(rg!, H!.GoodId, 1.5);
            foreach (var p in rg!.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
            Seat(T, 4.0, 0.05); Seat(N!, 0.0, 0.0); Seat(H, 4.0, 1.0);
            T.SmoothedMargin = 0.5; N!.SmoothedMargin = 0.5; H.SmoothedMargin = 0.5;
            StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す（T と N は同じ財＝同じ集め）
            Assert.Same(T, World.FindFactory(rg, T.GoodId)); Assert.Same(H, World.FindFactory(rg, H.GoodId));
            double sT = UtilityAgent.FacilityBuildScore(w, rg, T).Score, sN = UtilityAgent.FacilityBuildScore(w, rg, N).Score, sH = UtilityAgent.FacilityBuildScore(w, rg, H).Score;
            Assert.True(double.IsFinite(sT) && double.IsFinite(sN) && double.IsFinite(sH), $"点数が測れない T {sT} N {sN} H {sH}");
            Assert.True(sH < sT && sH < sN, $"前提：点数 H {sH} < T {sT}・N {sN}");
            Assert.True(sT * 0.05 < sH, $"前提：旧の規則（×埋まり 0.05）なら h が勝つ盤面 {sT}×0.05 < {sH}");
            int t0 = T.StateTarget, h0 = H.StateTarget, n0 = N.StateTarget;
            new UtilityAgent().DecideQuarter(w);
            built[k] = (T.StateTarget - t0, H.StateTarget - h0, N.StateTarget - n0); boards++;
        }
        Assert.Equal(1, boards);
        Assert.True(built[1].T == 1 && built[1].H == 0 && built[1].N == 0, $"空いた個体 T に +1・N と h は 0（T {built[1].T}・H {built[1].H}・N {built[1].N}）");
    }

    /// <summary>V5b（(2026) 0 の 138）：棟は FindFactory の個体に載る＝同じ財のもう一方の個体 N の点数は選びに載らない（(1614) の絞り・SelfPlay の FindFactory への絞り）。
    /// 盤面：T（FindFactory の個体）は儲けが負で外れ、N は儲けが正・席 0 で、財 g の点数は h より高い。h は儲けが正。絞りがあれば N は載らず着工は h の +1 だけ。
    /// 絞りを消す突然変異では N の財 g が選ばれ棟が T に載る＝T +1 で赤。期待値は盤面の置き方（T 負・N と h 正）から組み、エンジンの点数の式は前提の確かめにだけ使う。</summary>
    [Fact]
    public void V5b_棟はFindFactoryの個体に載りもう一方の個体は選びに載らない()
    {
        var w = Nation(1);
        Region? rg = null; Producer? T = null, N = null, H = null;
        foreach (var r in w.Regions)
        {
            var ok = r.Producers.Where(p => Buildable(w, r, p)).ToList();
            foreach (var grp in ok.GroupBy(p => p.GoodId))
            {
                var t = World.FindFactory(r, grp.Key);
                if (t is null || !grp.Contains(t) || grp.Count() < 2) continue;
                var h = ok.FirstOrDefault(p => p.GoodId != grp.Key && ReferenceEquals(World.FindFactory(r, p.GoodId), p));
                if (h is null) continue;
                rg = r; T = t; N = grp.First(p => !ReferenceEquals(p, t)); H = h; break;
            }
            if (rg is not null) break;
        }
        Assert.True(rg is not null, "同じ財に 2 つの製法を持つ州が無い");
        Price(rg!, T!.GoodId, 4.0); Price(rg!, H!.GoodId, 1.5);
        foreach (var p in rg!.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
        Seat(T, 4.0, 0.05); Seat(N!, 0.0, 0.0); Seat(H, 4.0, 1.0);
        T.SmoothedMargin = -0.5; N!.SmoothedMargin = 0.5; H.SmoothedMargin = 0.5;   // T は儲けが負で外れる・N と h は正
        StateBuildSignalTests.ProfitAsPriceAll(w, rg);
        Assert.Same(T, World.FindFactory(rg, T.GoodId)); Assert.Same(H, World.FindFactory(rg, H.GoodId));
        Assert.True(!ReferenceEquals(N, T) && N.GoodId == T.GoodId, "前提：N は T と同じ財のもう一方の個体");
        double sN = UtilityAgent.FacilityBuildScore(w, rg, N).Score, sH = UtilityAgent.FacilityBuildScore(w, rg, H).Score;
        Assert.True(double.IsFinite(sN) && double.IsFinite(sH) && sN > sH && sH > 0, $"前提：N の点数 {sN} が h {sH} より高く h は正（絞りが無ければ N の財が勝つ盤面）");
        int t0 = T.StateTarget, h0 = H.StateTarget, n0 = N.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        int dT = T.StateTarget - t0, dH = H.StateTarget - h0, dN = N.StateTarget - n0;
        Assert.True(dH == 1 && dT == 0 && dN == 0, $"着工は h の +1 だけ・T と N の財には載らない（T {dT}・H {dH}・N {dN}）");
    }

    /// <summary>V5c（(2029) 0 の 150）：置いていない州（SeesVacancy が偽）では (1614) の絞りは掛からない＝FindFactory の個体でない作り手 N の点数も財を選べる。
    /// V5b と同じ盤面（T 負・N と h 正・席は N が 0）を、選んだ州だけ SlotsPlaced＝偽にして置く。N の財 g の点数は h より高く、絞りが無いので g が勝ち、棟は FindFactory の個体 T に載る＝T +1・h と N は 0。
    /// 絞りの `vac &&` を外す突然変異（μ2）では N が選びから落ち h が +1＝赤。期待値は盤面の置き方（T 負・N と h 正）から組み、エンジンの点数の式は前提の確かめにだけ使う。</summary>
    [Fact]
    public void V5c_置いていない州ではFindFactoryでない個体の点数も財を選べる()
    {
        var w = Nation(1);
        Region? rg = null; Producer? T = null, N = null, H = null;
        foreach (var r in w.Regions)
        {
            var ok = r.Producers.Where(p => Buildable(w, r, p)).ToList();
            foreach (var grp in ok.GroupBy(p => p.GoodId))
            {
                var t = World.FindFactory(r, grp.Key);
                if (t is null || !grp.Contains(t) || grp.Count() < 2) continue;
                var h = ok.FirstOrDefault(p => p.GoodId != grp.Key && ReferenceEquals(World.FindFactory(r, p.GoodId), p));
                if (h is null) continue;
                rg = r; T = t; N = grp.First(p => !ReferenceEquals(p, t)); H = h; break;
            }
            if (rg is not null) break;
        }
        Assert.True(rg is not null, "同じ財に 2 つの製法を持つ州が無い");
        rg!.SlotsPlaced = false;   // この州だけ置いていない＝絞りが掛からない
        foreach (var p in rg.Producers) p.StateTarget = World.StateUnits(p, w.Coef, false);
        Assert.False(FactoryEquipment.SeesVacancy(w.Coef, rg), "前提：置いていない州は SeesVacancy が偽");
        Price(rg, T!.GoodId, 16.0); Price(rg, H!.GoodId, 8.0);
        foreach (var p in rg.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; }
        Seat(T, 4.0, 0.05); Seat(N!, 1.0, 1.0); Seat(H, 4.0, 1.0);   // 置いていない州の点数は州の労働の取り分を通る限界の率＝席 0 の N は点数が桁外れに負になる（探り：D:/PoB_work/c294vc_work/probe_out.txt）
        T.SmoothedMargin = -0.5; N!.SmoothedMargin = 0.5; H.SmoothedMargin = 0.5;   // T は儲けが負で外れる・N と h は正
        StateBuildSignalTests.ProfitAsPriceAll(w, rg);
        Assert.Same(T, World.FindFactory(rg, T.GoodId)); Assert.Same(H, World.FindFactory(rg, H.GoodId));
        Assert.True(!ReferenceEquals(N, T) && N.GoodId == T.GoodId, "前提：N は T と同じ財のもう一方の個体");
        double sN = UtilityAgent.FacilityBuildScore(w, rg, N).Score, sH = UtilityAgent.FacilityBuildScore(w, rg, H).Score;
        Assert.True(double.IsFinite(sN) && double.IsFinite(sH) && sN > 0 && sN > sH, $"前提：N の点数 {sN} は正で h {sH} より高い（置いていない州では N と h が両方正になる盤面は組めない＝h は選びの外）");
        int t0 = T.StateTarget, h0 = H.StateTarget, n0 = N.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        int dT = T.StateTarget - t0, dH = H.StateTarget - h0, dN = N.StateTarget - n0;
        Assert.True(dT == 1 && dH == 0 && dN == 0, $"着工は N の財の +1＝棟は FindFactory の個体 T に載る・h と N は 0（絞りを外すと N が落ち何も建たない＝T 0）（T {dT}・H {dH}・N {dN}）");
    }

    /// <summary>V6（(1985) 作り直し）：上流の口（投入の不足で上流を建てる道）は建てる先（upstream）の埋まりを掛けない。
    /// 盤面：財 g の個体 T は埋まり 1・値段は参照の 2 倍・儲けで s＝h（失業 0）。投入 u の配給を 0・上流の個体 U は埋まり 0.05・値段は参照の 0.9 倍（本線の 0.05 の門の下）・儲けで s＝2h。
    /// 上流の口（2h×(1＋(1−不足の充足))≧2h）が本線（h）に勝ち U に +1・T は 0。μ2〈上流の口の掛けを戻す〉で 0.2h 以下＜h＝T に +1＝赤。</summary>
    [Fact]
    public void V6_上流の口は建てる先の埋まりで縮まない()
    {
        var built = new (int T, int U)[2];
        int boards = 0;
        for (int k = 1; k < 2; k++)
        {
            var w = Nation(k);
            Region? rg = null; Producer? T = null, U = null;
            foreach (var r in w.Regions)
            {
                foreach (var t in r.Producers.Where(p => Buildable(w, r, p) && ReferenceEquals(World.FindFactory(r, p.GoodId), p)))
                {
                    var first = r.Producers.First(p => p.GoodId == t.GoodId);
                    var chain = ProductionDiag.ExplainCost(w, r, first);
                    foreach (var it in chain.Items)
                    {
                        if (it.IsLabor || !(it.Qty > 1e-9) || it.GoodId == t.GoodId) continue;
                        var u = World.FindFactory(r, it.GoodId);
                        if (u is null || !Buildable(w, r, u) || !new RootSupply(w).Of(u)) continue;
                        rg = r; T = t; U = u; break;
                    }
                    if (rg is not null) break;
                }
                if (rg is not null) break;
            }
            Assert.True(rg is not null, "投入の上流を建てられる州が無い");
            Price(rg!, T!.GoodId, 4.0);
            rg!.Markets[U!.GoodId].LastRation = new Share(0.0);
            foreach (var p in rg.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.Capacity = 0; p.Output = 0; p.LastRevenue = 0; p.LastCost = 0; }
            foreach (var pop in rg.Pops) pop.UnemploymentRate = new Share(0.0);
            Seat(T, 4.0, 1.0); Seat(U, 4.0, 0.05);
            T.SmoothedMargin = 0.5; U.SmoothedMargin = 0.5;
            Price(rg, T.GoodId, 2.0); Price(rg, U.GoodId, 0.9);
            Assert.Same(T, World.FindFactory(rg, T.GoodId)); Assert.Same(U, World.FindFactory(rg, U.GoodId));
            double hM = w.GovBondRatePerYear.Value / 12.0;
            double P = FactoryEquipment.SlotBundleCount(w.Coef) * EconomyStep.BundleCost(rg, w.Coef) * (1.0 + w.Coef.ConstructionLaborWageFrac);
            T.LastCost = 10.0; T.LastRevenue = 10.0 + 2.0 * hM * 4.0 * P;   // s_T＝2h−h＝h
            U.LastCost = 10.0; U.LastRevenue = 10.0 + 3.0 * hM * 4.0 * P;   // s_U＝3h−h＝2h
            double sT = UtilityAgent.FacilityBuildScore(w, rg, T).Score;
            Assert.True(double.IsFinite(sT) && sT > 0, "本線の点数が正でない " + sT);
            Assert.True(sT < 2.0 * hM && sT > 2.0 * hM * 2.0 * 0.05, $"前提：本線 {sT} は上流の口の新の点数 2h 以上より小さく旧の規則の 0.2h 以下より大きい");
            int t0 = T.StateTarget, u0 = U.StateTarget;
            new UtilityAgent().DecideQuarter(w);
            built[k] = (T.StateTarget - t0, U.StateTarget - u0); boards++;
        }
        Assert.Equal(1, boards);
        Assert.True(built[1].T == 0 && built[1].U == 1, $"上流の口の U に +1・本線 T は 0（T {built[1].T}・U {built[1].U}）");
    }
}
