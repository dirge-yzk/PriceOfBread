using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>兵士の層も平常の死と飢えの死の口に入る（設計 D:/PoB_work/spare_1205/root1225_soldierdeath.md 版 2・台帳 A177・形と数と門は〈AI の推奨・確認待ち〉）。
/// 盤面＝フランス（種 13）の開幕。食は試験が全員に満たして置く。期待は試験の手の数で、エンジンの死の式を呼ばない。</summary>
public class SoldierDeathTests
{
    static Simulation Board()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(13), new NullAgent());
        Feed(sim.World);
        return sim;
    }

    static void Feed(World w) { foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; } }

    static Pop Soldier(Region r) => r.Pops[r.SoldierPopIndex];

    static Pop Farmer(World w, Region r)
    {
        foreach (var p in r.Pops) if (!p.IsSoldier && p.ClassId == w.Coef.SoldierRecruitClassA && p.Size > 1) return p;
        throw new System.InvalidOperationException("農民が居ない");
    }

    static IEnumerable<Pop> Soldiers(World w) { foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.IsSoldier && p.Size > 1e-9) yield return p; }

    static double SoldierSize(World w) { double s = 0; foreach (var p in Soldiers(w)) s += p.Size; return s; }

    /// <summary>標準の年齢の構成の男女を合わせて全部男にした構成（子供から老人まで居る）。</summary>
    static double[] AllMale()
    {
        var a = Pop.StdAges();
        for (int b = 0; b < a.Length; b += 2) { a[b] += a[b + 1]; a[b + 1] = 0; }
        return a;
    }

    /// <summary>州の兵でない層を全部男にする＝州に夫婦が居ない＝子が生まれず、農民の減りが死だけになる（(2327) から、子は父の階級にも入るので、農民だけを男にしても足りない）。</summary>
    static void NoCouples(Region r) { foreach (var p in r.Pops) if (!p.IsSoldier) p.Ages = AllMale(); }

    /// <summary>男だけ・最上層と 1 つ下の層に半分ずつ。</summary>
    static double[] OldMen() { var a = new double[2 * Pop.Layout.Bands]; a[^2] = 0.5; a[^4] = 0.5; return a; }

    /// <summary>人口の段を 1 か月。平常の死が正（回復期でない）を前提として確かめ、死の台帳の増え（平常＋飢え）と出生を返す。</summary>
    static (double Deaths, double Births) Month(Simulation sim)
    {
        var w = sim.World; double d0 = w.DiagDeaths, b0 = w.DiagBirths;
        sim.DemographicStep();
        double d = w.DiagDeaths - d0;
        Assert.True(d > 0, $"前提：回復期（平常の死 0）の月になった（人口 {w.TotalPopulation:R}・扶養力 {w.DiagCapacity:R}）");
        return (d, w.DiagBirths - b0);
    }

    [Fact]
    public void 兵の死の率は同じ年齢の農民と同じ()
    {
        var sim = Board(); var w = sim.World; var s = Soldier(w.Region); var f = Farmer(w, w.Region);
        s.Ages = AllMale(); NoCouples(w.Region);
        double s0 = s.Size, f0 = f.Size;
        Assert.True(s0 > 1, "前提：首都に兵が居る");
        Month(sim);
        double ds = (s0 - s.Size) / s0, df = (f0 - f.Size) / f0;
        Assert.True(df > 1e-4, $"前提：農民の 1 人あたりの減り {df:R}");
        Assert.True(System.Math.Abs(ds - df) <= 1e-12, $"兵の 1 人あたりの死 {ds:R} が同じ年齢の農民 {df:R} と違う");
    }

    [Fact]
    public void 国の死の総数は兵の年齢に依らず民の死は兵が老いるほど減る()
    {
        (double Total, double Civil, double Mil) Arm(double[] ages)
        {
            var sim = Board(); var w = sim.World;
            foreach (var p in Soldiers(w)) p.Ages = (double[])ages.Clone();
            double mil0 = SoldierSize(w), civ0 = w.TotalPopulation - mil0;
            var (d, b) = Month(sim);
            double mil = SoldierSize(w), civ = w.TotalPopulation - mil;
            return (d, b - (civ - civ0), mil0 - mil);   // 兵は産まない＝出生は全部民
        }
        var young = Arm(Pop.SoldierAges()); var old = Arm(OldMen());
        Assert.True(System.Math.Abs(old.Total / young.Total - 1) <= 1e-9, $"国の死の総数が兵の年齢で変わった（若 {young.Total:R}・老 {old.Total:R}）");
        Assert.True(old.Mil > 3 * young.Mil && young.Mil > 0, $"老いた兵が多く死なない（若 {young.Mil:R}・老 {old.Mil:R}）");
        Assert.True(old.Civil < young.Civil, $"兵が老いても民の死が減らない（若 {young.Civil:R}・老 {old.Civil:R}）");
        Assert.True(System.Math.Abs((young.Civil - old.Civil) - (old.Mil - young.Mil)) <= 1e-9 * young.Total, "民の死の減りが兵の死の増えと違う");
    }

    [Fact]
    public void 飢えた兵は同じ飢えの農民と同じだけ死ぬ()
    {
        var sim = Board(); var w = sim.World; var c = w.Coef;
        var s = Soldier(w.Region); var f = Farmer(w, w.Region); Pop? fed = null;
        foreach (var p in Soldiers(w)) if (!ReferenceEquals(p, s)) { fed = p; break; }
        Assert.True(fed is not null, "前提：ほかの州にも兵が居る");
        s.Ages = AllMale(); NoCouples(w.Region); fed!.Ages = AllMale();
        s.FoodMet = 0.4 * s.FoodNeed; f.FoodMet = 0.4 * f.FoodNeed;
        double s0 = s.Size, f0 = f.Size, e0 = fed.Size, pop0 = w.TotalPopulation, delta0 = w.PopulationDelta;
        Month(sim);
        double ds = (s0 - s.Size) / s0, df = (f0 - f.Size) / f0, de = (e0 - fed.Size) / e0;
        double expect = Calendar.PerYearToPerMonth(c.FamineExcessMortality) * System.Math.Pow((c.FamineDeathFillFloor - 0.4) / c.FamineDeathFillFloor, c.FamineExcessMortalityExponent);
        Assert.True(expect > 1e-6, $"前提：充足 0.4 の飢えの上乗せ {expect:R}");
        Assert.True(System.Math.Abs(ds - df) <= 1e-12, $"飢えた兵の 1 人あたりの死 {ds:R} が同じ飢えの農民 {df:R} と違う");
        Assert.True(System.Math.Abs(ds - de - expect) <= 1e-9, $"飢えの上乗せ {ds - de:R} が手の式 {expect:R} と違う");
        Assert.True(System.Math.Abs((w.TotalPopulation - pop0) - (w.PopulationDelta - delta0)) <= 1e-9 * pop0, "人口の台帳が閉じない");
    }

    /// <summary>2026-12-25（台帳 A179・挙動の変更の宣言）：兵の層の減りの期待を〈相続税だけ〉から〈死者の分の全部〉へ。残りは募集元へ渡る（SoldierEstateTests）。</summary>
    [Fact]
    public void 相続税は死んだ兵の貯蓄にも同じ式で掛かる()
    {
        const double Per = 50.0;
        var sim = Board(); var w = sim.World; w.Inheritance = InheritanceLaw.Mid;   // 段の率 0.06
        foreach (var r in w.Regions)
        {
            r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0;   // 国庫へ届く割合 1
            foreach (var p in r.Pops) p.SetSavings(p.IsSoldier ? Per * p.Size : 0.0);
        }
        var s = Soldier(w.Region); double s0 = s.Size, sav0 = s.Savings.Value, tre0 = w.Treasury.Value, mil0 = SoldierSize(w), all0 = w.TotalPopulation;
        Month(sim);
        double dead = s0 - s.Size, paid = sav0 - s.Savings.Value;
        Assert.True(dead > 0, "兵が死なない");
        Assert.True(System.Math.Abs(paid - Per * dead) <= 1e-9 * sav0, $"兵の層の貯蓄の減り {paid:R} が 1 人の貯蓄×死者 {Per * dead:R} と違う");
        double all = 0.06 * Per * (mil0 - SoldierSize(w));
        Assert.True(System.Math.Abs((w.Treasury.Value - tre0) - all) <= 1e-9 * System.Math.Max(1.0, Per * mil0), $"国庫の増え {w.Treasury.Value - tre0:R} が兵の請求の和 {all:R} と違う");
        Assert.True(all0 > mil0, "対照：兵のほかの層が居る");
    }

    [Fact]
    public void 毎月補充しながら六十年たっても老人の軍にならない()
    {
        var sim = Board(); var w = sim.World; var c = w.Coef;
        var target = new Dictionary<Pop, (Region R, double Size)>();
        foreach (var r in w.Regions) if (r.SoldierPopIndex >= 0 && Soldier(r) is { Size: > 1e-9 } s) target[s] = (r, s.Size);
        Assert.True(target.Count > 0, "前提：兵が居る");
        for (int m = 0; m < 720; m++)
        {
            Feed(w);
            sim.DemographicStep();
            foreach (var r in w.Regions)
            {
                if (r.SoldierPopIndex < 0 || !target.TryGetValue(Soldier(r), out var t)) continue;
                double gap = t.Size - Soldier(r).Size;
                if (gap > 0) Military.MoveCohort(Farmer(w, r), Soldier(r), gap, c);   // 死んだ分だけ 20〜40 歳の男が入る
            }
        }
        double old = 0, all = 0, want = 0;
        foreach (var (s, t) in target) { old += s.Size * s.AgeShare(60, double.PositiveInfinity); all += s.Size; want += t.Size; }
        Assert.True(System.Math.Abs(all / want - 1) <= 1e-6, $"前提：補充で兵の数が保たれる（{all:R}／{want:R}）");
        Assert.True(old / all < 0.25, $"兵の 60 歳以上が {old / all:P1}");
        Assert.True(old > 0, "対照：老いた兵も少しは居る");
    }

    [Fact]
    public void 兵は産まず人口の台帳が閉じる()
    {
        // ふつうの月と、人口を減らして回復期（平常の死 0）にした月の 2 つ
        foreach (bool recover in new[] { false, true })
        {
            var sim = Board(); var w = sim.World;
            if (recover) { foreach (var r in w.Regions) foreach (var p in r.Pops) p.Size *= 0.05; Feed(w); }
            var before = new Dictionary<Pop, double>(); foreach (var p in Soldiers(w)) before[p] = p.Size;
            double pop0 = w.TotalPopulation, delta0 = w.PopulationDelta, d0 = w.DiagDeaths, b0 = w.DiagBirths;
            sim.DemographicStep();
            Assert.True(w.DiagBirths > b0 && (w.DiagDeaths - d0 > 1e-9 * (w.DiagBirths - b0)) != recover, $"前提：回復期 {recover}（出生 {w.DiagBirths - b0:R}・死 {w.DiagDeaths - d0:R}）");
            foreach (var (s, n) in before)
            {
                if (recover) Assert.Equal(n, s.Size); else Assert.True(s.Size <= n, $"兵が増えた（{n:R}→{s.Size:R}）");
                Assert.Equal(0.0, s.AgeShare(0, 15));
                for (int b = 0; b < Pop.Layout.Bands; b++) Assert.Equal(0.0, s.Ages[2 * b + 1]);
            }
            Assert.True(System.Math.Abs((w.TotalPopulation - pop0) - (w.PopulationDelta - delta0)) <= 1e-9 * pop0, "人口の台帳が閉じない");
        }
    }

    // ---- 志願の席の所得（働き手 1 人あたりで数えた分にだけ、送り手の働き盛りの割合を掛ける）----

    /// <summary>1 四半期の後のフランスの首都。募集の 2 階級の食は全部自分の畑の分で、1 人あたりの値 own（兵の食の費用も同じ own）。</summary>
    static (World W, Region R, Coefficients C, Pop S, Pop F) SeatBoard(double own)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); sim.Run(1);
        var w = sim.World; var c = w.Coef;
        c.MaxSoldierFraction = new Share(1e-12);   // 席をほぼ 0＝空席の分の給与が立たない盤（空席の在る盤は VolunteerPayTests）
        foreach (var r in w.Regions) PlaceOwn(r, c, own);
        return (w, w.Region, c, Soldier(w.Region), Farmer(w, w.Region));
    }

    static void PlaceOwn(Region r, Coefficients c, double own)
    {
        foreach (var p in r.Pops) if (InPool(p, c)) p.SubsistenceValuePerMonth = new MoneyPerMonth(own * p.Size);
        RecruitWageLaborPriceTests.PlaceFood(r, c, own, own > 0 ? 1.0 : 0.0);
    }

    static bool InPool(Pop p, Coefficients c) => !p.IsSoldier && (p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB);

    static void Law(World w, ConscriptionLaw law) { w.ConscriptionLaw = law; w.Policy.ConscriptionLaw = law; }

    /// <summary>手の数：代金の分（働き盛り 1 人）・頭数あたりの代金・食の分（1 人の口）。</summary>
    static (double Cash, double CashPerHead, double Own) Hand(Region r, Coefficients c)
    {
        double bill = RecruitWageLaborPriceTests.HandBill(r, c), food = 0; var (a, h) = RecruitWageLaborPriceTests.HandPool(r, c);
        foreach (var p in r.Pops) if (InPool(p, c)) food += p.SubsistenceValuePerMonth.Value;
        return (bill / a, bill / h, food / h);
    }

    static void Rel(double expect, double got, double rel, string what)
        => Assert.True(System.Math.Abs(got - expect) <= rel * System.Math.Abs(expect), $"{what}：{got:R} ≠ 手の値 {expect:R}");

    /// <summary>首都の兵の人数を size に置き、国の全ての兵に満額（基本の給与＋充足×割合×代金の分）を払った形にする。</summary>
    static void PayFull(World w, Coefficients c, Pop capital, double size, bool keep, double cadre)
    {
        capital.Size = size; int paid = 0;
        foreach (var r in w.Regions)
        {
            if (r.SoldierPopIndex < 0) continue;
            var s = Soldier(r); if (!(s.Size > 1e-9)) { s.EarnedPerMonth = s.LastEarnedPerMonth = new MoneyPerMonth(0); continue; }
            var h = Hand(r, c);
            s.EarnedPerMonth = s.LastEarnedPerMonth = new MoneyPerMonth(s.Size * ((keep ? h.CashPerHead : h.Cash) + h.Own + cadre * h.Cash)); paid++;
        }
        Assert.True(paid > 0, "前提：給与を受け取る兵が居る");
    }

    [Fact]
    public void 席の所得は募集元の1人あたりの暮らしに等しい()
    {
        foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective })
            foreach (double size in new[] { 0.0, 20.0 })
            {
                var (w, r, c, s, f) = SeatBoard(3.0);
                foreach (var p in r.Pops) if (InPool(p, c)) p.Ages = (double[])f.Ages.Clone();   // 送り手の働き盛りの割合＝募集元の割合
                Law(w, law); c.MilitaryCadrePayRatio = 0;
                PayFull(w, c, s, size, law >= ConscriptionLaw.Selective, 0);
                var h = Hand(r, c);
                Assert.True(h.CashPerHead > 0 && h.Own > 0 && f.AgeShare(16, 60) < 0.9, "前提：代金の分・食の分が正で、送り手に家族が居る");
                Rel(h.CashPerHead + h.Own, Meritocracy.SeatIncome(w, r, s, f, c), 1e-12, $"{law}・兵 {size}");
            }
    }

    [Fact]
    public void 送り手の家族が増えて減る席の所得は代金の分だけ()
    {
        foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective })
            foreach (double size in new[] { 0.0, 20.0 })
            {
                const double Cadre = 0.35;   // 充足 0.5×割合 0.7
                var (w, r, c, s, _) = SeatBoard(3.0); bool keep = law >= ConscriptionLaw.Selective;
                Pop? src = null; foreach (var p in r.Pops) if (!p.IsSoldier && !InPool(p, c) && p.Size > 1) { src = p; break; }
                Assert.True(src is not null, "前提：募集の母数の外の送り手（家族を足しても州の単価が動かない）");
                Law(w, law); c.MilitaryCadrePayRatio = 0.7; w.MilitaryTrainingFill = 0.5;
                PayFull(w, c, s, size, keep, Cadre);
                double share0 = src!.AgeShare(16, 60), inc0 = Meritocracy.SeatIncome(w, r, s, src, c);
                for (int k = 0; k < src.Ages.Length; k++) src.Ages[k] *= 0.5;
                src.Ages[0] += 0.25; src.Ages[1] += 0.25; src.Size *= 2;   // 子供を足して頭数を 2 倍
                double share1 = src.AgeShare(16, 60), inc1 = Meritocracy.SeatIncome(w, r, s, src, c);
                Assert.True(share1 < 0.6 * share0, "前提：働き盛りの割合が下がる");
                double work = ((keep ? 0 : 1) + Cadre) * Hand(r, c).Cash;   // 働き手 1 人あたりで数えた分
                Rel(work * (share0 - share1), inc0 - inc1, 1e-10, $"{law}・兵 {size}：席の所得の減り");
            }
    }

    [Fact]
    public void 自給の値が0なら志願の席の所得は受け取りに割合を掛けた値()
    {
        foreach (double size in new[] { 0.0, 20.0 })
        {
            var (w, r, c, s, f) = SeatBoard(0.0);
            Law(w, ConscriptionLaw.Volunteer); c.MilitaryCadrePayRatio = 0.7; w.MilitaryTrainingFill = 0.5;
            PayFull(w, c, s, size, false, 0.35);
            Rel(1.35 * Hand(r, c).Cash * f.AgeShare(16, 60), Meritocracy.SeatIncome(w, r, s, f, c), 1e-12, $"兵 {size}");
        }
    }

    [Fact]
    public void 兵が送り手の時の民の職は食の分を頭数あたりで読む()
    {
        var (_, _, _, s, f) = SeatBoard(3.0);
        s.Ages = AllMale();   // 働き盛りの外の兵も居る＝割合が 1 でない
        f.EarnedPerMonth = f.LastEarnedPerMonth = new MoneyPerMonth(5.0 * f.Size);
        double share = s.AgeShare(16, 60);
        Assert.True(share < 0.9, "前提：兵の働き盛りの割合が 1 より小さい");
        Rel(5.0 / f.AgeShare(16, 60) * share + 3.0, Meritocracy.JobIncome(f, s), 1e-12, "兵から見た農民の職");
    }

    static System.Reflection.FieldInfo Held => typeof(Meritocracy).GetField("_seatRegion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

    [Fact]
    public void 社会移動の中で控えた兵の席は次の州へ持ち越さない()
    {
        var (w, _, c, _, _) = SeatBoard(3.0); Law(w, ConscriptionLaw.Volunteer);
        var rs = new List<Region>(); foreach (var r in w.Regions) if (r.SoldierPopIndex >= 0 && Soldier(r).Size > 1e-6 && RecruitWageLaborPriceTests.HandBill(r, c) > 0) rs.Add(r);
        Assert.True(rs.Count >= 2, "前提：兵の居る州が 2 つ以上");
        PlaceOwn(rs[1], c, 60.0);   // 2 つ目の州は食の分が大きい＝働き手の分の比が違う
        PayFull(w, c, Soldier(rs[0]), Soldier(rs[0]).Size, false, w.MilitaryTrainingFill * c.MilitaryCadrePayRatio);
        double Read(int i) => Meritocracy.SeatIncome(w, rs[i], Soldier(rs[i]), Farmer(w, rs[i]), c);
        var plain = new[] { Read(0), Read(1) };
        try
        {
            Meritocracy.HoldSeat(w, rs[0], Soldier(rs[0]), c, 0.0, 1.0);
            Assert.Equal(plain[0], Read(0)); Assert.Equal(plain[1], Read(1));   // 控えたのは 1 つ目の州だけ＝2 つ目は自分の値
        }
        finally { Held.SetValue(null, null); }
    }

    [Fact]
    public void 控えた兵の席の所得は入った志願兵の人数で薄まらない()
    {
        foreach (double size in new[] { 0.0, 20.0 })
        {
            var (w, r, c, s, f) = SeatBoard(3.0); Law(w, ConscriptionLaw.Volunteer);
            PayFull(w, c, s, size, false, w.MilitaryTrainingFill * c.MilitaryCadrePayRatio);
            double before = Meritocracy.SeatIncome(w, r, s, f, c);
            try
            {
                Meritocracy.HoldSeat(w, r, s, c, 0.0, 1.0);   // 国の兵は満額を受け取っている＝比 1
                Rel(before, Meritocracy.SeatIncome(w, r, s, f, c), 1e-12, $"兵 {size}：控えた直後");
                s.Size = 1.5 * size + 10.0;   // 稼ぎの欄は動かない（Pop.Blend と同じ）
                Rel(before, Meritocracy.SeatIncome(w, r, s, f, c), 1e-12, $"兵 {size}：兵が増えた後");
            }
            finally { Held.SetValue(null, null); }
            Assert.True(Meritocracy.SeatIncome(w, r, s, f, c) < 0.7 * before, "対照：控えないと人数で薄まる盤面");
        }
    }

    /// <summary>社会移動を 1 回。農民（先の送り手・稼ぎ 0）と労働者（後の送り手・兵の席の 0.7 倍÷昇格の倍率を稼ぐ）の失業を置き、兵の増えと、労働者から出るはずの人数を返す。</summary>
    static (double Gain, double WorkerFlow) TwoSenders(bool workersToo, double startShare)
    {
        var (w, r, c, s, f) = SeatBoard(0.0); Law(w, ConscriptionLaw.Volunteer); c.MaxSoldierFraction = new Coefficients().MaxSoldierFraction;
        c.UpperFallRatePerQuarter = new(0); c.MiddleExitRatePerQuarter = new(0); c.PromotionSpeedPerQuarter = new(0);   // 兵の席へ来るのは失業者だけにする
        Pop? g = null; int gi = -1;
        for (int i = 0; i < r.Pops.Count; i++) if (r.Pops[i] is { IsSoldier: false, Size: > 1 } p && p.ClassId == c.SoldierRecruitClassB && Meritocracy.ClassOf(r, i) == 0) { g = p; gi = i; break; }
        Assert.True(g is not null && gi > r.Pops.IndexOf(f), "前提：労働者が農民より後の送り手");
        foreach (var rr in w.Regions) if (rr.SoldierPopIndex >= 0) Soldier(rr).UnemploymentRate = new Share(0);
        for (int i = 0; i < r.Pops.Count; i++)
        {
            var p = r.Pops[i]; p.UnemploymentRate = new Share(0); p.UnemploymentEma = new Share(0);
            if (!p.IsSoldier && Meritocracy.ClassOf(r, i) == 0) p.EarnedPerMonth = p.LastEarnedPerMonth = new MoneyPerMonth(0);
        }
        s.Size = 1e-6; double man0 = Military.RegionManpower(r, c), vac = Military.EstablishmentOf(w, c, out double man) * man0 / man;
        Assert.True(vac > 0.01, $"前提：首都の兵の席 {vac:R}");
        double size = startShare * vac;
        const double Pay = 50.0;   // 兵 1 人の先月の手取り（職の選びの温度よりずっと大きい＝ほかの職へは流れない）
        PayFull(w, c, s, size, false, w.MilitaryTrainingFill * c.MilitaryCadrePayRatio);
        s.EarnedPerMonth = s.LastEarnedPerMonth = new MoneyPerMonth(Pay * size);
        if (!(size > 0)) foreach (var rr in w.Regions) if (rr.SoldierPopIndex >= 0) Soldier(rr).EarnedPerMonth = new MoneyPerMonth(30.0 * Soldier(rr).EarnedPerMonth.Value);   // 兵 0 の州は国の受け取りの比（30）で読む
        double seat = Meritocracy.SeatIncome(w, r, s, g!, c);
        g!.EarnedPerMonth = g.LastEarnedPerMonth = new MoneyPerMonth(0.7 * seat / c.PromotionPremium * g.Size);
        if (r.ServantPopIndex >= 0) { var sv = r.Pops[r.ServantPopIndex]; sv.EarnedPerMonth = sv.LastEarnedPerMonth = new MoneyPerMonth(g.EarnedPerMonth.Value / g.Size * sv.Size); }   // 線 fx/servantjob 使用人は失業でなく暮らしの差で出る＝労働者と同じ暮らしに置いて送り手にしない
        double flow = 0.3 * vac;
        double uf = flow / (c.JobSearchRatePerQuarter.Value * f.Size), ug = flow / (c.JobSearchRatePerQuarter.Value * g.Size);
        Assert.True(uf < 1 && ug < 1, $"前提：失業の比 {uf:R}・{ug:R}");
        f.UnemploymentEma = new Share(uf); if (workersToo) g.UnemploymentEma = new Share(ug);
        double s0 = s.Size;
        Meritocracy.Step(w, c);
        Assert.Null(Held.GetValue(null));   // 席の空いた州を控えた後も、終わりで外れている
        return (s.Size - s0, flow);
    }

    [Fact]
    public void 先の送り手が兵になっても後の送り手は同じ席を見る()
    {
        foreach (double start in new[] { 0.05, 0.0 })   // 兵が席の 5% の州と、兵 0 の州
        {
            var one = TwoSenders(false, start); var two = TwoSenders(true, start);
            Assert.True(one.Gain > 0.2 * one.WorkerFlow, $"前提：先の送り手だけで兵が大きく増える（{one.Gain:R}）");
            Rel(two.WorkerFlow, two.Gain - one.Gain, 1e-6, $"席の {start:P0} から始めた時に後の送り手から入った兵");
        }
    }
}
