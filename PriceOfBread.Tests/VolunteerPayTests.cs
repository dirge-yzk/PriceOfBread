using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>線 fx/soldierpay（〈AI の推奨・確認待ち〉・設計 root1228_soldierpay.md 版 2）：志願制の国は、州ごとに〈席の数×1 人分〉の基本の給与を出して今いる兵で分ける＝空席の間だけ 1 人の給与が上がる。兵の席だけ、転職の割増（1.5 倍）なしで比べる。
/// 事前登録 measurements/soldierpay_20261230_prereg.txt [4] の門 1〜10。期待は全部試験の手の式（席・倍・単価を試験が自分で組む。エンジンの EstablishmentOf・VolunteerPayMultiple・SoldierPay を期待に使わない）。</summary>
[Collection("Instruments")]
public class VolunteerPayTests(ITestOutputHelper output)
{
    const double One = 0.001;   // 1 人（人数の単位は千人）

    static void Law(World w, ConscriptionLaw law) { w.ConscriptionLaw = law; w.Policy.ConscriptionLaw = law; }

    static Pop Soldier(Region r) => r.Pops[r.SoldierPopIndex];

    static void Near(double expect, double got, double rel, string what)
        => Assert.True(System.Math.Abs(got - expect) <= rel * System.Math.Abs(expect), $"{what}：{got:R} ≠ 手の式 {expect:R}");

    /// <summary>手の国の席と兵役の母数：min(枠÷(州の 1 人分の母数の重みの平均＋装備), 割合×母数)。</summary>
    internal static (double Seats, double Men) HandSeats(World w, Coefficients c, double envelope)
    {
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective; double men = 0, pay = 0, equip = 0;
        foreach (var r in w.Regions) if (Military.RegionManpower(r, c) is > 0 and var m) { men += m; pay += m * RecruitWageLaborPriceTests.HandUnit(r, c, keep); }
        for (int b = 0; b < c.MilitaryGoods.Length; b++) if (c.MilitaryGoods[b] < Catalog.RefPrices.Length) equip += c.MilitaryUpkeepScale * c.MilitaryRates[b] * Catalog.RefPrices[c.MilitaryGoods[b]];
        double per = men > 0 ? pay / men + equip * w.CostPriceLevel : 0;
        return (System.Math.Min(per > 1e-9 ? envelope / per : 0, c.MaxSoldierFraction.Value * men), men);
    }

    internal static double HandSeat(World w, Coefficients c, Region r, double envelope) { var (s, m) = HandSeats(w, c, envelope); return m > 0 ? s * Military.RegionManpower(r, c) / m : 0; }

    /// <summary>手の倍：志願制の州の max(1, 席÷兵)（兵は 1 人以上で割る）・徴兵制は 1。</summary>
    internal static double HandMultiple(World w, Coefficients c, Region r)
        => w.ConscriptionLaw >= ConscriptionLaw.Selective ? 1.0 : System.Math.Max(1.0, HandSeat(w, c, r, Military.EnvelopeOf(w, c)) / System.Math.Max(One, Soldier(r).Size));

    /// <summary>州の兵の人数を人口を変えずに置く（差は首都と同じ州の農民と行き来する・年齢の構成は今の兵のまま）。</summary>
    static void PutSoldiers(Region r, Coefficients c, double size)
    {
        var s = Soldier(r); var f = r.Pops.First(p => !p.IsSoldier && p.ClassId == c.SoldierRecruitClassA);
        Assert.True(f.Size + s.Size - size > 0, "前提：農民が足りる"); f.Size += s.Size - size; s.Size = size;
    }

    /// <summary>フランスを 1 四半期回し、30 日目の月の決算の直前で止めた志願制の盤。食の値段は州ごとに違う。fills＝州ごとの埋まり（席に対する兵・足りなければ最後の値を使う）。</summary>
    static (Simulation Sim, World W, Coefficients C) Board(double[] fills, System.Action<World, Coefficients>? set = null, double cadre = 0)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); sim.Run(1);
        var w = sim.World; var c = w.Coef; Law(w, ConscriptionLaw.Volunteer); c.MilitaryCadrePayRatio = cadre; c.MilitaryEnvelopeShare = new Share(1e9);
        for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
        sim.StepDayOpen(); sim.StepDayDaily();
        for (int i = 0; i < w.Regions.Count; i++) RecruitWageLaborPriceTests.PlaceFood(w.Regions[i], c, 0.1 + 0.9 * i, 0.4);
        set?.Invoke(w, c);
        Fill(w, c, fills);
        return (sim, w, c);
    }

    /// <summary>埋まりを置く。兵を動かすと母数と席が少し動くので、手の式で 30 回寄せる。</summary>
    static void Fill(World w, Coefficients c, double[] fills)
    {
        for (int k = 0; k < 30; k++) for (int i = 0; i < w.Regions.Count; i++) if (w.Regions[i].SoldierPopIndex >= 0) PutSoldiers(w.Regions[i], c, fills[System.Math.Min(i, fills.Length - 1)] * HandSeat(w, c, w.Regions[i], Military.EnvelopeOf(w, c)));
    }

    /// <summary>州ごとの手の請求＝max(席, 兵)×1 人分（兵が 1 人に満たない州は 席×兵÷1 人）。</summary>
    static double HandBase(World w, Coefficients c, Region r, double envelope)
    {
        double n = Soldier(r).Size, seat = HandSeat(w, c, r, envelope), unit = RecruitWageLaborPriceTests.HandUnit(r, c, false);
        return n >= One ? System.Math.Max(seat, n) * unit : n / One * seat * unit;
    }

    [Fact]
    public void 門1_空席の在る志願の州の請求は席の数だけの給与で州ごとに合う()
    {
        var (sim, w, c) = Board([0.5, 0.2, 1.0, 0.8]); int n = w.Regions.Count; Assert.True(n >= 3, "前提：州が 3 つ以上");
        var want = new double[n]; var size = new double[n]; double sum = 0, plain = 0;
        for (int i = 0; i < n; i++) if (w.Regions[i].SoldierPopIndex >= 0) { size[i] = Soldier(w.Regions[i]).Size; want[i] = HandBase(w, c, w.Regions[i], Military.EnvelopeOf(w, c)); sum += want[i]; plain += size[i] * RecruitWageLaborPriceTests.HandUnit(w.Regions[i], c, false); }
        Assert.True(sum > 1.2 * plain, $"前提：空席の分が見える（{sum:R}／{plain:R}）");
        sim.StepDayClose(); w.FlushLog();
        Near(sum, w.LastSoldierPayPerMonth.Value, 1e-9, "国の請求");
        for (int i = 0; i < n; i++) if (size[i] > 0) Near(w.FiscalFundingRatio.Value * want[i] / size[i], Soldier(w.Regions[i]).EarnedPerMonth.Value / size[i], 1e-9, $"州 {i} の兵 1 人の受け取り");
    }

    [Fact]
    public void 門2_席より兵が多い州と徴兵制の国の請求は兵の数だけでビットまで同じ()
    {
        foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective, ConscriptionLaw.Universal })
        {
            bool keep = law >= ConscriptionLaw.Selective; var (_, w, c) = Board(keep ? [0.3] : [1.4, 0.5, 2.0]); Law(w, law);
            var pay = new double[w.Regions.Count]; Military.SoldierPay(w, c, w.MilitarySpending.Value, out _, pay); int seen = 0;
            for (int i = 0; i < pay.Length; i++)
            {
                var r = w.Regions[i]; if (r.SoldierPopIndex < 0 || !keep && i == 1) continue;
                Assert.Equal(System.BitConverter.DoubleToInt64Bits(Soldier(r).Size * Military.RecruitWage(r, c, w, keep)), System.BitConverter.DoubleToInt64Bits(pay[i])); seen++;
            }
            Assert.True(seen >= 2 && (keep || pay[1] > 1.5 * Soldier(w.Regions[1]).Size * Military.RecruitWage(w.Regions[1], c, w)), $"{law}：対照の空いた州の請求は増えている");
        }
    }

    /// <summary>募集の母数の外の、働き盛りだけの送り手（席の所得＝1 人の受け取りそのもの）。</summary>
    static Pop AllWorking(Region r, Coefficients c)
    {
        var p = r.Pops.First(p => !p.IsSoldier && p.ClassId != c.SoldierRecruitClassA && p.ClassId != c.SoldierRecruitClassB && p.Size > 1); var a = new double[2 * Pop.Layout.Bands]; a[10] = 1.0; p.Ages = a;   // 5 番目の層の男
        Assert.True(System.Math.Abs(p.AgeShare(16, 60) - 1.0) <= 1e-12, "前提：全員が働き盛り"); return p;
    }

    /// <summary>国の兵に、手の満額（倍×基本＋幹部）×paid を払った形にする。</summary>
    static void Pay(World w, Coefficients c, double paid)
    {
        foreach (var r in w.Regions)
        {
            if (r.SoldierPopIndex < 0) continue;
            var s = Soldier(r); var (a, _) = RecruitWageLaborPriceTests.HandPool(r, c); double cadre = w.MilitaryTrainingFill * c.MilitaryCadrePayRatio * RecruitWageLaborPriceTests.HandBill(r, c) / a;
            s.EarnedPerMonth = s.LastEarnedPerMonth = new MoneyPerMonth(paid * s.Size * (HandMultiple(w, c, r) * RecruitWageLaborPriceTests.HandUnit(r, c, w.ConscriptionLaw >= ConscriptionLaw.Selective) + cadre));
        }
    }

    [Fact]
    public void 門3_兵0の州は請求0で見える給与は最初の1人が受け取る額と同じ()
    {
        var (sim, w, c) = Board([0.0, 0.5, 0.7]); var cap = w.Regions[0]; Assert.Equal(0.0, Soldier(cap).Size); Pay(w, c, 1.0);
        var pay = new double[w.Regions.Count]; double all = Military.SoldierPay(w, c, w.MilitarySpending.Value, out double cash, pay);
        Assert.Equal(0.0, pay[0]); Assert.True(double.IsFinite(all) && double.IsFinite(cash) && all > 0, "請求が数");
        double seat = HandSeat(w, c, cap, Military.EnvelopeOf(w, c)); Assert.True(seat > 1.0, $"前提：席が千人より多い（{seat:R}）");
        Assert.Equal(Military.VolunteerPayMultiple(w, seat, 0.0), Military.VolunteerPayMultiple(w, seat, One)); Near(seat / One, Military.VolunteerPayMultiple(w, seat, 0.0), 1e-12, "兵 0 の倍");
        double seen = Meritocracy.SeatIncome(w, cap, Soldier(cap), AllWorking(cap, c), c);
        PutSoldiers(cap, c, One);   // 農民が 1 人減る＝席と単価が 100 万分の 1 ほど動く。だから下は 1e-4 で見る（1 人ずれの壊し方は 2 倍ずれる）
        sim.StepDayClose(); w.FlushLog(); Assert.Equal(1.0, w.FiscalFundingRatio.Value);
        Near(seen, Soldier(cap).EarnedPerMonth.Value / One, 1e-4, "最初の 1 人の受け取り");
    }

    [Fact]
    public void 門4_国に兵が1人も居なくても次の四半期に入る人が居る()
    {
        var (_, w, c) = Board([0.0]); Assert.Equal(0.0, w.SoldierSizeK()); Jobless(w, c); c.UpperFallRatePerQuarter = new(0); c.MiddleExitRatePerQuarter = new(0); c.PromotionSpeedPerQuarter = new(0);   // 上と中の層から落ちる人は暮らしを比べずに入る＝下の層の職を探す人だけを見る
        Assert.True(w.FiscalFundingRatio.Value > 0, "前提：国庫が払っている");
        foreach (var r in w.Regions) if (r.SoldierPopIndex >= 0) Soldier(r).EarnedPerMonth = Soldier(r).LastEarnedPerMonth = new MoneyPerMonth(0);
        Meritocracy.Step(w, c);
        Assert.True(w.SoldierSizeK() > 0, "兵 0 の国は二度と兵が入らない");
    }

    static void Jobless(World w, Coefficients c)
    {
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (!p.IsSoldier) p.UnemploymentRate = p.UnemploymentEma = new Share(p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB ? 0.3 : 0.0);
    }

    [Fact]
    public void 門5_席の値打ちは空席で増えた分にも世帯の働き手の割合を掛ける()
    {
        const double Paid = 0.8;
        foreach (double fill in new[] { 0.0, 0.4 })
        {
            var (_, w, c) = Board([fill, 0.25, 0.9], cadre: 0.7); w.MilitaryTrainingFill = 0.5; Pay(w, c, Paid);
            var cap = w.Regions[0]; var src = cap.Pops.First(p => !p.IsSoldier && p.ClassId == c.SoldierRecruitClassA); double share = src.AgeShare(16, 60), unit = RecruitWageLaborPriceTests.HandUnit(cap, c, false), k = HandMultiple(w, c, cap);
            var (a, _) = RecruitWageLaborPriceTests.HandPool(cap, c); double cash = RecruitWageLaborPriceTests.HandBill(cap, c) / a, cadre = 0.35 * cash;
            Assert.True(k > 2 && share < 0.9 && cash > 0, $"前提：倍 {k:R}・割合 {share:R}");
            Near(Paid * (k * unit + cadre - (cash + (k - 1) * unit + cadre) * (1 - share)), Meritocracy.SeatIncome(w, cap, Soldier(cap), src, c), 1e-9, $"埋まり {fill}");
        }
    }

    static readonly System.Reflection.MethodInfo RouteViaPoolM = typeof(Meritocracy).GetMethod("RouteViaPool", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

    /// <summary>農民（暮らし 1）から、兵の席（seat）と工場労働者（worker）へ。戻り値＝兵と工場労働者の増え÷送った人数。</summary>
    static (double Soldier, double Worker) Route(double seat, double worker)
    {
        var (_, w, c) = Board([0.5]); var r = w.Regions[0]; Pay(w, c, 1.0); Pop? farm = null, work = null;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            var p = r.Pops[i]; p.UnemploymentRate = new Share(0); p.SubsistenceValuePerMonth = new MoneyPerMonth(0);
            if (p.IsSoldier || Meritocracy.ClassOf(r, i) != 0) continue;
            p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(0);
            if (p.ClassId == c.SoldierRecruitClassA) farm ??= p; else if (p.ClassId == c.SoldierRecruitClassB && i != r.ServantPopIndex) work ??= p;
        }
        farm!.LastEarnedPerMonth = new MoneyPerMonth(farm.Size); work!.LastEarnedPerMonth = new MoneyPerMonth(worker * work.Size); var s = Soldier(r);
        s.LastEarnedPerMonth = new MoneyPerMonth(s.LastEarnedPerMonth.Value * seat / Meritocracy.SeatIncome(w, r, s, farm, c)); Near(seat, Meritocracy.SeatIncome(w, r, s, farm, c), 1e-12, "前提：席の値打ち");
        double flow = 1e-4 * farm.Size, s0 = s.Size, w0 = work.Size; object[] args = [r, w, farm, 0, flow, 1.0, 1.0, c, 10 * flow, false]; RouteViaPoolM.Invoke(null, args);
        return ((s.Size - s0) / flow, (work.Size - w0) / flow);
    }

    [Fact]
    public void 門6_兵の席だけは自分の暮らしを超えれば入りほかの職は五割増しを超えた時だけ入る()
    {
        var a = Route(1.2, 1.2); Assert.True(a.Soldier > 0.9 && System.Math.Abs(a.Worker) <= 1e-9, $"1.2 倍：兵 {a.Soldier:R}・工場労働者 {a.Worker:R}");
        var b = Route(0.95, 1.2); Assert.True(System.Math.Abs(b.Soldier) <= 1e-9 && System.Math.Abs(b.Worker) <= 1e-9, $"自分より悪い兵の席へ {b.Soldier:R}");
        var d = Route(0.95, 1.6); Assert.True(System.Math.Abs(d.Soldier) <= 1e-9 && d.Worker > 0.5, $"対照：1.6 倍の工場へ {d.Worker:R}");
    }

    /// <summary>40 四半期：職を探す人は四半期に席の 5% ほど・兵は四半期に 1% 死ぬ・ほかの物は毎四半期同じ。相手の暮らしは、埋まり .6 の時の席の値打ち。</summary>
    static double Long(double start)
    {
        var (_, w, c) = Board([0.6]); c.UpperFallRatePerQuarter = new(0); c.MiddleExitRatePerQuarter = new(0); c.PromotionSpeedPerQuarter = new(0); Pay(w, c, 1.0);
        var r = w.Regions[0]; var pops = r.Pops; var s = Soldier(r); var f = pops.First(p => !p.IsSoldier && p.ClassId == c.SoldierRecruitClassA); double own = Meritocracy.SeatIncome(w, r, s, f, c), seat0 = HandSeat(w, c, r, Military.EnvelopeOf(w, c));
        var size = pops.Select(p => p.Size).ToArray(); double men = f.Size + s.Size, n = start * seat0;
        for (int q = 0; q < 40; q++)
        {
            for (int i = 0; i < pops.Count; i++)
            {
                var p = pops[i]; if (p.IsSoldier) continue; p.Size = size[i]; p.UnemploymentRate = p.UnemploymentEma = new Share(0); p.SubsistenceValuePerMonth = new MoneyPerMonth(0);
                if (Meritocracy.ClassOf(r, i) == 0) p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(own * p.Size);
            }
            s.Size = n; f.Size = men - n; f.EarnedPerMonth = f.LastEarnedPerMonth = new MoneyPerMonth(own * f.Size); f.UnemploymentEma = new Share(0.05 * seat0 / (c.JobSearchRatePerQuarter.Value * f.Size));
            Pay(w, c, 1.0); var claim = new double[w.Regions.Count]; Military.SoldierPay(w, c, w.MilitarySpending.Value, out _, claim); s.EarnedPerMonth = s.LastEarnedPerMonth = new MoneyPerMonth(claim[0]);   // 首都の兵が受け取るのは本体が請求した額（幹部の給与 0 の盤）
            s.UnemploymentRate = new Share(0); Meritocracy.Step(w, c); n = s.Size * 0.99;
        }
        return n / seat0;
    }

    [Fact]
    public void 門7_埋まりは満席から始めても一割から始めても同じ所へ寄る()
    {
        double hi = Long(1.0), lo = Long(0.1); output.WriteLine($"満席から {hi:R}・一割から {lo:R}");
        Assert.True(System.Math.Abs(hi - lo) <= 0.15 && hi >= 0.3 && lo >= 0.3, $"満席から {hi:R}・一割から {lo:R}");
    }

    [Fact]
    public void 門8_艦の予算と軍事費の予測は同じ和を読み予測は比べる段の枠で席を数える()
    {
        var (_, w, c) = Board([0.5, 0.3], (w, c) => { w.SetMilitarySpending(new Share(0.3), new Share(0.5)); c.MilitaryEnvelopeShare = new Share(0.7); c.MaxSoldierFraction = new Share(1e9); });
        double env = Military.EnvelopeOf(w, c), now = 0; foreach (var r in w.Regions) if (r.SoldierPopIndex >= 0) now += HandBase(w, c, r, env);
        Assert.True(env > now && now > 0, $"前提：枠 {env:R}・給与 {now:R}"); Near(now, Military.SoldierPayFull(w, c), 1e-9, "今の段の和");
        Near((env - now) * w.NavalSpendShare.Value / Catalog.WearRatePerMonthOf(c.WarshipGoodId), EconomyStep.FleetAffordableCost(w, c), 1e-9, "艦に使える額");
        w.SetMilitarySpending(new Share(0.3), new Share(0.0)); double up = 0.6, envUp = Military.EnvelopeAt(w, c, up), pay = 0; foreach (var r in w.Regions) if (r.SoldierPopIndex >= 0) pay += HandBase(w, c, r, envUp);
        double land = EconomyStep.MilitaryProcurementNeed(w.Regions.First(r => r.Id == 0), c); Assert.True(pay > 1.5 * now && envUp > pay, $"前提：段を上げると席と給与が増える（{now:R}→{pay:R}・枠 {envUp:R}）");
        Near(pay + System.Math.Min(envUp - pay, land), Military.MonthlyClaimForecast(w, c, up), 1e-9, "上げた段の予測");
    }

    [Fact]
    public void 門8_海の割合が在る国の予測は艦に使える額も比べる段の枠で読む()
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("イギリス")], seed: 1789UL, coef: new Coefficients()) { DiplomacyFrozen = true }; sim.StepQuarter();
        var w = sim.Nations[0].World; var c = w.Coef; for (int i = 0; i < w.Regions.Count; i++) RecruitWageLaborPriceTests.PlaceFood(w.Regions[i], c, 0.1 + 0.9 * i, 0.4); var cap = w.Regions.First(r => r.Id == 0); const double Sea = 0.5, Up = 0.6; int ship = System.Array.IndexOf(c.FleetGoodIds, c.WarshipGoodId);
        Law(w, ConscriptionLaw.Volunteer); w.SetMilitarySpending(new Share(0.3), new Share(Sea)); c.MilitaryCadrePayRatio = 0; c.MilitaryEnvelopeShare = new Share(0.7); c.MaxSoldierFraction = new Share(1e9); Fill(w, c, [0.5, 0.3]);
        cap.NationHasPort = true; w.SelfPower!.NeedSea = 1e9; w.SelfPower.NavySkillMul = 1.0; double hull = cap.GoodOf(c.WarshipGoodId)!.RefPrice;   // 海の必要は払える額よりずっと大きい＝目標の艦隊は予算で決まる
        foreach (var r in w.Regions) { r.FleetUnits = null; foreach (int g in c.FleetGoodIds) r.Markets[g].Price = hull; }
        double env = Military.EnvelopeOf(w, c), envUp = Military.EnvelopeAt(w, c, Up), now = 0, pay = 0; foreach (var r in w.Regions) if (r.SoldierPopIndex >= 0) { now += HandBase(w, c, r, env); pay += HandBase(w, c, r, envUp); }
        double roomUp = envUp - pay, spoil = Catalog.WearRatePerMonthOf(c.WarshipGoodId), afford = roomUp * Sea / spoil; Assert.True(pay > 1.5 * now && roomUp > 0 && hull > 0, $"前提：段を上げると給与が増える（{now:R}→{pay:R}・枠 {env:R}→{envUp:R}）");
        Assert.True(System.Math.Abs(env - now - roomUp) > 0.1 * roomUp && System.Math.Abs(env - pay - roomUp) > 0.1 * roomUp, "前提：今の段の枠で読めば残りが違う");
        Near((env - now) * Sea / spoil, EconomyStep.FleetAffordableCost(w, c), 1e-9, "今の段の艦に使える額"); Near(afford, EconomyStep.FleetAffordableCost(w, c, pay, Up), 1e-9, "上げた段の艦に使える額（給与を渡す）"); Near(afford, EconomyStep.FleetAffordableCost(w, c, null, Up), 1e-9, "上げた段の艦に使える額（給与を組む）");
        double wantSea = 0.5 * roomUp * Sea; (cap.FleetUnits = new double[c.FleetGoodIds.Length])[ship] = (afford - wantSea) / hull;   // 在庫を引いた残りの発注が、海の予算の半分になる盤
        double land = EconomyStep.MilitaryProcurementNeed(cap, c); Near(pay + System.Math.Min(roomUp * (1 - Sea), land) + wantSea, Military.MonthlyClaimForecast(w, c, Up), 1e-9, "海の在る国の上げた段の予測");
    }

    /// <summary>月を締め、州ごとに 国庫の払い（軍の区分・装備なし）＝予算＝兵の受け取り を確かめる。戻り値＝請求の和と枠。</summary>
    static (double Claim, double Envelope, World W) Close((Simulation Sim, World W, Coefficients C) b)
    {
        double env = Military.EnvelopeOf(b.W, b.C); b.Sim.StepDayClose(); b.W.FlushLog(); int seen = 0;
        foreach (var r in b.W.Regions)
        {
            if (r.SoldierPopIndex < 0 || !(Soldier(r).Size > 0)) continue;
            double got = Soldier(r).EarnedPerMonth.Value; Near(got, r.StateSpent[(int)TreasuryCat.Army], 1e-12, "国庫の払い"); Near(got, r.SoldierPayBudget, 1e-12, "予算"); if (got > 0) seen++;
        }
        Assert.True(seen >= 2, "前提：払われた州が 2 つ以上"); return (b.W.LastSoldierPayPerMonth.Value, env, b.W);
    }

    static void EnvelopeSeats(World w, Coefficients c) { c.MilitaryUpkeepScale = 0; c.MilitaryEnvelopeShare = new Share(0.7); c.MaxSoldierFraction = new Share(1e9); }

    [Fact]
    public void 門9_国庫の減りは兵の受け取りと同じで席を超えない州だけなら枠を超えない()
    {
        var x = Close(Board([0.5, 0.2, 1.0], EnvelopeSeats)); Assert.True(x.Claim > 0 && x.Claim <= x.Envelope * (1 + 1e-9), $"請求 {x.Claim:R}・枠 {x.Envelope:R}");
        Near(x.Envelope, x.Claim, 1e-6, "空席の分も払うと、請求は席を決めた枠の全部になる（装備の費用 0 の盤）");
    }

    [Fact]
    public void 門10_満席を超えた州と空いた州が在る枠の国でも国庫の減りは受け取りと同じ()
    {
        var x = Close(Board([1.8, 0.1, 1.0], EnvelopeSeats)); Assert.True(x.Claim <= x.Envelope * (1 + 1e-9), "請求が枠を超えた");
        output.WriteLine("未払いと数えた割合（州ごと・合否なし）：" + string.Join("・", x.W.Regions.Where(r => r.SoldierPopIndex >= 0).Select(r => $"{Soldier(r).UnemploymentRate.Value:F3}")));
    }

    [Fact]
    public void 計器の倍とずれと入りの出し手は手の数えと一致する()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_vp_" + System.Guid.NewGuid().ToString("N")); const ulong Seed = 1789UL;
        Instruments.Configure(dir, "*"); Instruments.SelectTables("soldiervac_s");
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: Seed, coef: new Coefficients()) { DiplomacyFrozen = true }; string uk; double gain = 0;
        try
        {
            Instruments.Phase(sim, Seed, "open"); sim.StepQuarter(); Instruments.Quarter(sim, Seed, 0); var w = sim.Nations[0].World; var c = w.Coef; uk = Instruments.NameOf(w); Law(w, ConscriptionLaw.Volunteer); c.MilitaryEnvelopeShare = new Share(1e9); Fill(w, c, [0.5]); Jobless(w, c); Pay(w, c, 10.0);
            foreach (var r in w.Regions) if (r.SoldierPopIndex >= 0) Soldier(r).UnemploymentRate = Soldier(r).UnemploymentEma = new Share(0);
            var pay = new double[w.Regions.Count]; Military.SoldierPay(w, c, w.MilitarySpending.Value, out _, pay); Instruments.SoldierVacPay(w, pay, 1.0);
            var before = w.Regions.ToDictionary(r => r, r => r.SoldierPopIndex >= 0 ? Soldier(r).Size : 0); Meritocracy.Step(w, c); foreach (var (r, b) in before) if (r.SoldierPopIndex >= 0) gain += Soldier(r).Size - b;
            Instruments.Quarter(sim, Seed, 1);
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        try
        {
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"soldiervac_s{Seed}.tsv")); var head = lines[0].Split('\t'); double[]? row = null;
            double At(string[] x, string n) => double.Parse(x[System.Array.IndexOf(head, n)], System.Globalization.CultureInfo.InvariantCulture);
            foreach (var l in lines.Skip(1)) { var x = l.Split('\t'); Assert.Equal(head.Length, x.Length); if (At(x, "q") == 1 && x[System.Array.IndexOf(head, "nation")] == uk) row = [At(x, "payMultipleRatio"), At(x, "payRuleGapMaxRatio"), At(x, "enterFarmerK"), At(x, "enterWorkerK"), At(x, "enterServantK"), At(x, "enterMiddleK"), At(x, "enterOtherK"), At(x, "eqMaxAbsLogK"), At(x, "payRegionMonthsCount")]; }
            Assert.NotNull(row); Near(2.0, row![0], 1e-6, "倍＝埋まり .5 の逆数"); Assert.True(row[1] <= 1e-9 && row[8] >= 1, $"手の式とのずれ {row[1]:R}");
            Assert.True(gain > 0 && row[2] > 0 && row[3] > 0, $"前提：農民と工場労働者から入る（{gain:R}）"); Near(gain, row[2] + row[3] + row[4] + row[5] + row[6], 1e-9, "出し手の和");
            Assert.True(row[7] <= 1e-9, $"計器の受け取りの満額が実際の受け取りと違う（{row[7]:R}）");
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }
}
