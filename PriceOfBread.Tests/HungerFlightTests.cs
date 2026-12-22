using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1335) c140hf 旗 DomesticStayFoodFill：国内の移民の残る値打ちを越境と同じ 1 本の式（<see cref="Territory.StayValue(Region, Coefficients)"/>＝機会×残る人の土地の持ち分×食の充足）にする。
/// 事前登録 measurements/m1335_20261124_prereg_hf.txt。盤面は試験の中で置く（機会は生産性の倍で、持ち分は耕地で、食の充足は州の欄で直に置く）。
/// ⚠突然変異 μ1（StayValue から食の充足を外す）で T1・T3 赤・μ2（食の充足の 2 乗）で T3 赤・μ3（越境の側だけ食の項なしの式へ）で T3 赤・μ0（旗を読まない＝旧の規則）で T1 赤。</summary>
public class HungerFlightTests
{
    private static Scenario Frontier(ulong s) => new() { Seed = s, Kind = ScenarioKind.FrontierDevelopment };

    /// <summary>2 州の盤面（本土→辺境）。本土の機会と辺境の機会を同じ値 O にそろえ、本土の持ち分を 1 より大きく置く（旧の残る値打ち O×持ち分＞O−摩擦＝旧の規則では 1 人も出ない）。</summary>
    private static (Simulation Sim, Region S, Region D) HungryBoard(double foodFill)
    {
        var sim = new Simulation(Frontier(1), new NullAgent());
        var w = sim.World; var c = w.Coef;
        c.ImmigrationReceiveCapPerQuarter = new RatePerQuarter(1e9);   // 受け入れの上限を外す（上限で縮められて 0 になるのを除く）
        Region s = w.Regions[0], d = w.Regions[1];
        s.ArableLand = s.SumRuralPopulation() * 1.3;   // 持ち分＝1.3^0.7≈1.20
        d.ArableLand = 1e7;                            // 入る側は混まない
        s.FoodFill = foodFill; d.FoodFill = 1.0;
        const double O = 1.0;
        foreach (var r in new[] { s, d }) RegionProductivityForTest.Set(r, r.ProductivityBonus * (O / Territory.Opportunity(r, c)));
        return (sim, s, d);
    }

    [Fact]
    public void T1_飢えた州から隣へ人が出る()
    {
        var (sim1, s1, d1) = HungryBoard(0.3);
        var c = sim1.World.Coef;
        double h = Territory.Holding(s1, c);
        Assert.True(h > 1.1, $"前提が崩れた：持ち分 {h}");
        Assert.True(Math.Abs(Territory.Opportunity(s1, c) - 1.0) < 1e-9 && Math.Abs(Territory.Opportunity(d1, c) - 1.0) < 1e-9, "前提が崩れた：機会がそろわない");
        Assert.True(1.0 - 1.0 * h - c.TransportFriction < 0, "前提が崩れた：旧の残る値打ちでも差が正");
        var cs = Places.Coord(s1.Name); var cd = Places.Coord(d1.Name);
        double km = Geo.DistanceKm(cs.Lat, cs.Lon, cd.Lat, cd.Lon);
        double fric = double.IsFinite(km) ? Territory.EntryFrictionTerm(km, c) : 0.0;
        Assert.True(1.0 - 1.0 * h * 0.3 - c.TransportFriction - fric > 0.1, "前提が崩れた：食の充足 0.3 でも差が正にならない");
        Assert.True(Territory.AbsorbFoodHousing(d1, c) > 0 && Territory.ReceiveRoom(d1, c) > 0, "前提が崩れた：入る側の受け入れが 0");   // (1455) AbsorbCap を消した＝上限が読む 2 つの項
        double s0 = s1.SumPopulation(), dd0 = d1.SumPopulation();
        Territory.Step(sim1.World, c);
        double outflow = s0 - s1.SumPopulation();
        Assert.True(outflow > 1e-6, $"飢えた州（食の充足 0.3・持ち分 {h:F3}）から人が出ない（{outflow}）");
        Assert.True(outflow <= 0.2 * s0 * (1 + 1e-12), $"1 か月の流出 {outflow} が上限 0.2×人口を超えた");
        Assert.True(d1.SumPopulation() - dd0 > 1e-6, "辺境に人が着かない");
    }

    private static MultiNationSim CrossBoard()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("アメリカ"),
                                      WorldData.ByName("プロイセン"), WorldData.ByName("ロシア"), WorldData.ByName("スペイン")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        sim.StepQuarter();
        return sim;
    }

    /// <summary>越境の送出州 src（英の最初の農民の居る州）の残る値打ちを、食の充足 1 では最良の行き先の機会−閾値の 1/0.6 倍（出ない）・0.3 では 1/2 倍（出る）に置く。
    /// 他の州は食の充足 1＝その州の残る値打ち≧その州の機会＞src の機会＝src へは誰も入らない（src の農民の減り＝流出だけ）。</summary>
    private static (double Before, double After, double Stay, double Formula) CrossRun(double foodFill)
    {
        var sim = CrossBoard();
        var c = sim.Coef;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) r.FoodFill = 1.0;
        var sw = sim.Nations[0].World;
        var src = sw.Regions.First(r => r.PopOf(PopClass.Peasant) is not null);
        src.ArableLand = Math.Max(1.0, src.SumRuralPopulation());   // 耕地÷農村＝1（土地の因子 1・持ち分 1）
        double oMin = double.PositiveInfinity, best = 0;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
        {
            if (ReferenceEquals(r, src)) continue;
            double o = Territory.Opportunity(r, c);
            if (!double.IsFinite(o)) continue;
            oMin = Math.Min(oMin, o);
            if (!ReferenceEquals(n.World, sw)) best = Math.Max(best, o);
        }
        RegionProductivityForTest.Set(src, src.ProductivityBonus * (0.5 * oMin / Territory.Opportunity(src, c)));
        double o1 = Territory.Opportunity(src, c);
        Assert.True(Math.Abs(o1 - 0.5 * oMin) < 1e-9 * oMin, "前提が崩れた：src の機会");
        double g = best - c.CrossBorderOppGapThreshold;
        Assert.True(g > 0, "前提が崩れた：最良の行き先の機会が閾値以下");
        double hWant = g / (0.6 * o1);
        Assert.True(hWant > 1.0, "前提が崩れた：要る持ち分が 1 以下");
        src.ArableLand = Math.Max(1.0, src.SumRuralPopulation()) * Math.Pow(hWant, 1.0 / c.LandDiminishExponent);
        Assert.True(src.ArableLand < 1e8, "前提が崩れた：耕地が未設定の印に届いた");
        Assert.True(Math.Abs(Territory.Opportunity(src, c) - o1) < 1e-12 * o1, "前提が崩れた：耕地を広げて機会が動いた");
        Assert.True(Math.Abs(Territory.Holding(src, c) - hWant) < 1e-9 * hWant, "前提が崩れた：持ち分");
        src.FoodFill = foodFill;
        double formula = Territory.Opportunity(src, c) * Territory.Holding(src, c) * src.FoodFill;
        double stay = Territory.StayValue(src, c);
        var sp = src.PopOf(PopClass.Peasant)!;
        double before = sp.Size;
        sim.MigrateBetweenNations();
        return (before, sp.Size, stay, formula);
    }

    [Fact]
    public void T3_越境の送出はStayValueと同じ値()
    {
        var full = CrossRun(1.0);
        Assert.Equal(full.Before, full.After);   // 食の充足 1：残る値打ち＝(最良−閾値)/0.6＞最良−閾値＝1 人も出ない
        var hungry0 = CrossRun(0.3);
        Assert.True(BitConverter.DoubleToInt64Bits(hungry0.Stay) == BitConverter.DoubleToInt64Bits(hungry0.Formula),
            $"StayValue {hungry0.Stay:R} が機会×持ち分×食の充足 {hungry0.Formula:R} と違う");
        Assert.True(hungry0.After < hungry0.Before - 1e-9, $"食の充足 0.3 の州から越境の流出が無い（{hungry0.Before}→{hungry0.After}）＝越境の送出が食の項を読んでいない");
    }

    [Fact]
    public void T4_移す前後で総人口が同じ()
    {
        var (sim, s, d) = HungryBoard(0.3);
        var w = sim.World;
        double total0 = s.SumPopulation() + d.SumPopulation();
        for (int m = 0; m < 12; m++) Territory.Step(w, w.Coef);
        double total1 = s.SumPopulation() + d.SumPopulation();
        Assert.True(Math.Abs(total1 - total0) <= 1e-9 * total0, $"総人口が保存されない（{total0:R}→{total1:R}）");
        Assert.True(d.SumPopulation() > 10.0 + 1e-6, "前提が崩れた：12 か月で辺境へ人が移っていない");
    }

    // ---- (2198) c338md：動く人は不満度・闘争度・犯罪に依らない（台帳 A138）。事前登録 measurements/m2198_20261222_prereg_md.txt の門 T4・T5 ----

    /// <summary>州に不満度 0.24（参照点＝充足の比＋0.3）・全ての層の闘争度 0.9・犯罪率 0.01 を置く。</summary>
    private static void Unrest(Region r)
    {
        foreach (var p in r.Pops) { p.LivingRef = p.NeedFill + 0.3; p.Militancy = 0.9; }
        r.CrimeRate = 0.01;
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    /// <summary>MD4（門 T4）：飢えた州と辺境の盤で、出る州だけ・入る州だけに不満などを置いても、国の中の移住の後の全ての層の人数がビットで同じ。前提＝流出が正。
    /// ⚠突然変異〈不満度を戻す〉〈犯罪だけ戻す〉〈闘争度を引く〉〈国の中の出る州だけ・入る州だけに掛ける〉で赤。</summary>
    [Fact]
    public void MD4_国の中で動く人は不満度と闘争度と犯罪に依らない()
    {
        double[] Run(int unrestAt, out double outflow)
        {
            var (sim, s, d) = HungryBoard(0.3);
            foreach (var r in new[] { s, d }) { r.CrimeRate = 0; foreach (var p in r.Pops) { p.LivingRef = p.NeedFill; p.Militancy = 0; } }
            RegionProductivityForTest.Set(s, 1.0); RegionProductivityForTest.Set(d, 1.0);   // 値打ちをエンジンの関数でそろえた後の盤の差を残さない
            if (unrestAt == 1) Unrest(s);
            if (unrestAt == 2) Unrest(d);
            double s0 = s.SumPopulation();
            Territory.Step(sim.World, sim.World.Coef);
            outflow = s0 - s.SumPopulation();
            return s.Pops.Concat(d.Pops).Select(p => p.Size).ToArray();
        }
        var calm = Run(0, out double o0);
        Assert.True(o0 > 1e-6, $"前提が崩れた：流出が無い（{o0}）");
        for (int at = 1; at <= 2; at++)
        {
            var got = Run(at, out double o1);
            Assert.Equal(calm.Length, got.Length);
            for (int i = 0; i < calm.Length; i++)
                Assert.True(Bits(calm[i]) == Bits(got[i]), $"{(at == 1 ? "出る州" : "入る州")}に不満などを置くと動く人が変わる（層 {i}：{calm[i]:R} → {got[i]:R}・流出 {o0:R} → {o1:R}）");
        }
    }

    /// <summary>MD5（門 T5）：6 か国の盤で全ての州の値打ちを 1（行き先の 1 州だけ 1.2・出る 1 州だけ 0.3）に置く。出る州だけ・その行き先だけに不満などを置いても、
    /// 国をまたぐ計画（元・先・階級・流量）が全てビットで同じ。前提＝行の数が正・出る人の率（移住率×差）が 1 期の上限より小さい。
    /// ⚠突然変異〈不満度を戻す〉〈国をまたぐ側だけに掛ける〉で赤。</summary>
    [Fact]
    public void MD5_国をまたぐ計画は不満度と闘争度と犯罪に依らない()
    {
        List<(string Src, string Dst, int Cls, double Flow)> Run(int unrestAt)
        {
            var sim = CrossBoard(); var c = sim.Coef;
            c.ImmigrationReceiveCapPerQuarter = new RatePerQuarter(1e9);   // 受け入れの上限を外す
            var src = sim.Nations[0].World.Regions.First(r => r.PopOf(PopClass.Peasant) is not null);
            var dst = sim.Nations[1].World.Regions.First(r => r.PopOf(PopClass.Peasant) is not null);
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
            {
                foreach (var p in r.Pops) { p.LivingRef = p.NeedFill; p.Militancy = 0; }
                r.CrimeRate = 0; r.FoodFill = 1.0; r.HousingFill = 1.0; r.WagePremium = 1.0;
                r.ArableLand = Math.Max(1.0, r.SumRuralPopulation()) * (ReferenceEquals(r, src) ? 1.0 : 2.0);   // 土地の因子 1・出る州の持ち分 1・行き先には耕地の空きを置く（空き 0 だと受け入れの上限が 0）
                RegionProductivityForTest.Set(r, ReferenceEquals(r, src) ? 0.3 : ReferenceEquals(r, dst) ? 1.2 : 1.0);
            }
            Assert.True(c.EmigrationRate * (1.2 - 0.3 - c.CrossBorderOppGapThreshold) < c.EmigrationMaxPerQuarter.Value, "前提が崩れた：出る人の率が 1 期の上限に当たる");
            if (unrestAt == 1) Unrest(src);
            if (unrestAt == 2) Unrest(dst);
            var plan = sim.PlanCrossBorder();
            Assert.All(plan, e => Assert.Same(src, e.SrcR));   // 出るのは 1 州だけ
            Assert.Contains(plan, e => ReferenceEquals(e.DstR, dst));
            return plan.Select(e => (e.SrcR.Name, e.DstR.Name, e.Cls, e.Flow)).ToList();
        }
        var calm = Run(0);
        Assert.True(calm.Count > 1 && calm.All(e => e.Flow > 0), $"前提が崩れた：計画の行 {calm.Count}");
        for (int at = 1; at <= 2; at++)
        {
            var got = Run(at);
            Assert.True(calm.Count == got.Count, $"{(at == 1 ? "出る州" : "行き先")}に不満などを置くと計画の行の数が変わる（{calm.Count} → {got.Count}）");
            for (int i = 0; i < calm.Count; i++)
                Assert.True(calm[i].Src == got[i].Src && calm[i].Dst == got[i].Dst && calm[i].Cls == got[i].Cls && Bits(calm[i].Flow) == Bits(got[i].Flow),
                    $"{(at == 1 ? "出る州" : "行き先")}に不満などを置くと計画が変わる（{calm[i]} → {got[i]}）");
        }
    }
}
