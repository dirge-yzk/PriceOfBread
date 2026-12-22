using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

public class TerritoryTests
{
    private static Scenario Frontier(ulong s) => new() { Seed = s, Kind = ScenarioKind.FrontierDevelopment };

    [Fact]
    public void 辺境へ移民が流入する()   // §A-8／§A-9（旧＝辺境は Locked で始まり開発で解錠された＝(551) で解錠の道を削除。2 州とも最初から Active）
    {
        var sim = new Simulation(Frontier(1), new NullAgent());
        var frontier = sim.World.Regions[1];
        double startPop = frontier.SumPopulation();

        sim.Run(400);

        Assert.True(frontier.SumPopulation() > startPop + 100, $"辺境に移民が入らない（{frontier.SumPopulation():F0}）");
        Assert.True(sim.World.Regions[0].SumPopulation() < 1000, "本土から流出していない");
    }

    [Fact]
    public void 地域間移民でも人口と基礎貨幣は保存される()
    {
        var sim = new Simulation(Frontier(2), new NullAgent());
        double p0 = sim.World.TotalPopulation, m0 = sim.World.BaseMoney.Value;

        var ex = Record.Exception(() => sim.Run(400));
        Assert.Null(ex);
        Assert.True(Math.Abs(sim.World.TotalPopulation - (p0 + sim.World.PopulationDelta)) < 1e-6 * p0, "人口保存の破れ");
        Assert.True(Math.Abs(sim.World.BaseMoney.Value - m0) < 1e-3 * Math.Max(1, m0), "基礎貨幣保存の破れ");
    }

    [Fact]
    public void 同一シードで辺境開発は決定論的()
    {
        var a = new Simulation(Frontier(3), new NullAgent());
        var b = new Simulation(Frontier(3), new NullAgent());
        a.Run(200);
        b.Run(200);
        Assert.Equal(a.World.Regions[1].SumPopulation(), b.World.Regions[1].SumPopulation());
        Assert.Equal(a.World.Regions[0].SumPopulation(), b.World.Regions[0].SumPopulation());
    }

    /// <summary>★(125) 州の空洞化は不具合（作者 2026-09-30「州から人が抜けきるというのは現実的ではないです。これは不具合とみなしてください。」）の番人＝不変条件：
    /// 賃金の低い州（本土・賃金のプレミアム 0.25）と高い州（辺境・4＝どちらも上下の端）を並べ、機会の差をずっと保ったまま（プレミアムは四半期の更新を回さない＝動かない・
    /// 辺境は耕地が無尽蔵＝入る側は土地が混まない）地域間の移民だけを 167 年（2004 か月）回しても、出る州の人口はピークの1/10 未満へ落ちない
    /// ＝流出は残る人の土地の持ち分（<see cref="Territory.Holding"/>）で止まる（収穫逓減の出る側）。
    /// ⚠突然変異「持ち分を掛けない（Holding≡1）」で赤（本土が空になる）・「入る側の機会にも持ち分を掛ける」で赤（辺境の耕地が全国を吸う）・
    /// 「工業の引力を戻す（機会×(1＋0.5×工業化度)）」で赤（工業の総量が機会の差を広げ、持ち分では止まらない）。</summary>
    [Fact]
    public void 移民だけでは州は空にならない_流出は残る人の土地の持ち分で止まる()
    {
        var sim = new Simulation(Frontier(1), new NullAgent());
        var w = sim.World; var c = w.Coef;
        Region core = w.Regions[0], fr = w.Regions[1];
        RegionProductivityForTest.Set(fr, core.ProductivityBonus);   // 差は賃金だけ
        core.WagePremium = 0.25; fr.WagePremium = 4.0;
        fr.Industrialization = 10.0;   // 賃金の高い州には工業も積もっている（工業化度の総量は機会に入らない＝二重計上しない）
        core.ArableLand = core.SumPopulation() * 1.8;   // 入植の時の持ち分（本土州と同じ規則＝初期農民×余裕 1.8）
        fr.ArableLand = 1e7;   // 入る側は混まない＝止めるのは出る側だけ（1e8 以上は「未設定」の印）
        double peak = core.SumPopulation(), low = peak, lastYear = peak;
        for (int m = 0; m < 2004; m++)
        {
            if (m == 2004 - 12) lastYear = core.SumPopulation();
            Territory.Step(w, c);
            double p = core.SumPopulation();
            if (p > peak) peak = p;
            if (p < low) low = p;
        }
        Assert.True(Territory.Opportunity(fr, c) - Territory.Opportunity(core, c) - c.TransportFriction > 0, "前提が崩れた：機会の差が閉じた（入る側が混んだ）");
        Assert.True(low < 0.9 * peak, $"前提が崩れた：移民が流れていない（{low:F1}／{peak:F1}）");
        Assert.True(low >= peak / 10, $"本土が移民だけでピークの1/10 未満へ落ちた（{low:F1}／{peak:F1}）");
        Assert.True(Math.Abs(core.SumPopulation() - lastYear) <= 1e-3 * peak, $"流出が止まっていない（最後の1年に {lastYear - core.SumPopulation():F3} 減った）");
    }

    /// <summary>★(125) 受け入れの上限（越境移民と同じ規則）：人口の小さな州が最大機会になっても、1か月の流入は
    /// ImmigrationReceiveCapPerQuarter÷3×その州の空き（(1436)＝農村の空き max(0, 耕地−農村)＋職の空き）×(食×住居)^指数 を超えない（旧＝全ての州が同じ月に流し込み、
    /// 人口数万の州が1四半期で10倍以上に膨れ、膨れた分が土地の逓減で何十年もかけて流れ出た）。縮んだ分は出る州に残る（人口は保存）。
    /// ⚠突然変異「縮めない（比≡1）」で赤。(1436) で上限の量を〈その州の人口×受け入れの能力〉から新しい規則へ書き換えた（measurements/m1436_20261128_prereg_ha.txt の 9）。(1455) で旧の形と旗を消した。</summary>
    [Fact]
    public void 小さな州への流入は受け入れの上限を超えない_超えた分は出る州に残る()
    {
        var sim = new Simulation(Frontier(1), new NullAgent());
        var w = sim.World; var c = w.Coef;
        Region core = w.Regions[0], fr = w.Regions[1];
        // 辺境＝人口10（千人）・生産性2.5＝最大機会
        double frPop = fr.SumPopulation(), total = core.SumPopulation() + frPop;
        Assert.True(Catalog.LaborId >= fr.Markets.Length, "前提が崩れた：辺境に一般の労働の市場がある（職の空き 0 の前提）");
        double rural = 0; foreach (var p in fr.Pops) if (!p.IsUrban) rural += p.Size;
        double fh = Math.Pow(Math.Clamp(fr.FoodFill, 0.0, 1.0) * Math.Clamp(fr.HousingFill, 0.0, 1.0), c.ImmigrationAbsorbExponent);
        double cap = c.ImmigrationReceiveCapPerQuarter.Value / Calendar.MonthsPerQuarter * Math.Max(0.0, fr.ArableLand - rural) * fh;
        Assert.True(cap > 0, "前提が崩れた：受け入れの能力が0");
        Territory.Step(w, c);
        double inflow = fr.SumPopulation() - frPop;
        Assert.True(inflow > 0.5 * cap, $"前提が崩れた：流れていない（{inflow}）");
        Assert.True(inflow <= cap * (1 + 1e-9), $"流入 {inflow} が上限 {cap} を超えた");
        Assert.True(Math.Abs(core.SumPopulation() + fr.SumPopulation() - total) <= 1e-9 * total, "人口が保存されない");
    }

    /// <summary>★(748) 入口の形：距離は差の符号を動かす＝遠い行き先は差が負になり1人も行かない。
    /// 仏の1か国の盤面（世界の技術 0＝時代の係数 1）で、出る州 S（リール）の残る値打ちを「他の州の機会 O−摩擦−δ」にそろえる（生の差＝δ＝0.006・他の州の機会は O にそろえる）。
    /// 距離の項＝摩擦 0.15×km÷10000：パリ（約 200 km）0.003＜δ＝流れる・マルセイユ（約 830 km）0.0125＞δ＝1人も行かない（約 400 km が境）。人は保存。
    /// ⚠突然変異「乗算の減衰へ戻す」（生の差が正の全ての州へ流れる）・「符号の反転」（距離の項を足す）・「引かない」（減衰も引きもしない）で赤（マルセイユへ流れる）。</summary>
    [Fact]
    public void 入口の形_遠い行き先は差が負になり1人も行かない()
    {
        var sim = Board("フランス");
        var w = sim.Nations[0].World; var c = w.Coef;
        c.ImmigrationReceiveCapPerQuarter = new RatePerQuarter(1e9);   // 受け入れの上限を外す（上限で縮められて0になるのを除く）
        const double O = 2.0, delta = 0.006;
        Region S = w.Regions.First(r => r.Name == "リール"), a = w.Regions.First(r => r.Name == "パリ"), b = w.Regions.First(r => r.Name == "マルセイユ");
        Assert.True(c.MigrationDistanceScale == 10000.0 && c.TransportFriction == 0.15, "前提が崩れた：尺・摩擦（時代の係数の因子は項 6 で外した）");
        foreach (var r in w.Regions)
        {
            double o = Territory.Opportunity(r, c);
            Assert.True(o > 0, $"前提が崩れた：{r.Name} の機会が0");
            RegionProductivityForTest.Set(r, r.ProductivityBonus * ((ReferenceEquals(r, S) ? (O - c.TransportFriction - delta) / Territory.Holding(r, c) : O) / o));   // S の残る値打ち＝O−摩擦−δ・他の州の機会＝O
        }
        Assert.True(Math.Abs(Territory.Opportunity(a, c) - O) < 1e-9 && Math.Abs(Territory.Opportunity(S, c) * Territory.Holding(S, c) - (O - c.TransportFriction - delta)) < 1e-9, "前提が崩れた：機会が揃わない");
        var cs = Places.Coord(S.Name); var pa = Places.Coord(a.Name); var pb = Places.Coord(b.Name);
        double kmA = Geo.DistanceKm(cs.Lat, cs.Lon, pa.Lat, pa.Lon), kmB = Geo.DistanceKm(cs.Lat, cs.Lon, pb.Lat, pb.Lon);
        Assert.True(kmA < 300 && kmB > 600, $"前提が崩れた：パリ {kmA} km・マルセイユ {kmB} km");
        var pop0 = w.Regions.ToDictionary(r => r, r => r.SumPopulation());
        double total0 = pop0.Values.Sum();

        Territory.Step(w, c);

        Assert.True(a.SumPopulation() - pop0[a] > 1e-9, "パリへ流れない（差が正のはず）");
        Assert.True(S.SumPopulation() < pop0[S], "出る州から出ていない");
        foreach (var r in w.Regions)
        {
            if (ReferenceEquals(r, S)) continue;
            var pr = Places.Coord(r.Name);
            double km = Geo.DistanceKm(cs.Lat, cs.Lon, pr.Lat, pr.Lon);
            if (km > 450) Assert.True(r.SumPopulation() - pop0[r] <= 1e-12, $"{r.Name}（{km:F0} km）へ流れた＝距離の項が差を負にしていない");
        }
        Assert.True(b.SumPopulation() - pop0[b] <= 1e-12, "マルセイユへ流れた");
        Assert.True(Math.Abs(w.Regions.Sum(r => r.SumPopulation()) - total0) <= 1e-9 * total0, "人口が保存されない");
    }

    // ===== 州の移し替えの1本（2026-09-28 処理の一元化 段2 B）の番人 =====

    private static MultiNationSim Board(params string[] names)
        => new(names.Select(WorldData.ByName).ToArray(), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };

    [Fact]
    public void 再併合の返還州は親の中で一意のIdを受ける()
    {
        // 旧＝返還州の Id を「親の州の数」で振った＝建国で末尾でない州が抜けて Id が歯抜けのとき、返還州に既存の州と同じ Id が付いた。
        var sim = Board("フランス", "イギリス");
        var pw = sim.Nations[0].World;
        Assert.True(pw.Regions.Count >= 3, "前提が崩れた：親の州が3つ未満（末尾でない州が抜けられない）");
        var leaving = pw.Regions[1];
        pw.PendingRebelRegions = [leaving]; pw.PendingRebelPolity = Polity.Republic;
        int n0 = sim.Nations.Count;
        sim.StepQuarter();
        Assert.True(sim.Nations.Count > n0, "前提が崩れた：反乱国家が建っていない");
        var rw = sim.Nations[^1].World;
        int maxId = pw.Regions.Max(r => r.Id);
        Assert.Equal(pw.Regions.Count, maxId);   // 前提＝歯抜け（旧の「州の数」がちょうど既存の最大 Id に当たる）

        sim.Diplomacy.PendingReintegrations.Add((pw.SelfPower!, rw.SelfPower!, false, pw.Polity));
        sim.ReabsorbNations();

        Assert.Contains(leaving, pw.Regions);
        Assert.Equal(pw.Regions.Count, pw.Regions.Select(r => r.Id).Distinct().Count());
        Assert.Equal(maxId + 1, leaving.Id);
        Assert.Equal(0, pw.Regions[0].Id);
    }

    [Fact]
    public void 国を除いた四半期も交易の接触は正しい国に付く()
    {
        // 四半期のペア貿易額 PairFlowQ は国の番号で引く。旧＝再併合で国を除いても行と列を残した＝後ろの国が1つ前の国の貿易で接触度を受け取った。
        var sim = Board("フランス", "イギリス", "スペイン");
        var fr = sim.Nations[0].World; var es = sim.Nations[2].World;
        fr.PendingRebelRegions = [fr.Regions[1]]; fr.PendingRebelPolity = Polity.Republic;
        es.PendingRebelRegions = [es.Regions[1]]; es.PendingRebelPolity = Polity.Republic;
        sim.StepQuarter();
        Assert.Equal(5, sim.Nations.Count);   // 前提：反乱国が2つ（仏の反乱国＝添字3・西の反乱国＝添字4）
        sim.StepQuarter();                    // 反乱国にも名目GDPを立てる（接触度の分母）
        var r1 = sim.Nations[3].World; var r2 = sim.Nations[4].World;
        Assert.True(r2.NominalGdpPerMonth.Value > 0, "前提が崩れた：西の反乱国の名目GDPが0");
        // 西の反乱国（添字4）と英（添字1）だけが交易した四半期
        int n = sim.Nations.Count;
        var pf = new double[n][];
        for (int i = 0; i < n; i++) pf[i] = new double[n];
        pf[4][1] = pf[1][4] = 1000;
        sim.Market.PairFlowQ = pf;

        sim.Diplomacy.PendingReintegrations.Add((fr.SelfPower!, r1.SelfPower!, false, fr.Polity));
        sim.ReabsorbNations();   // 仏の反乱国（添字3）を除く＝西の反乱国は添字3へ詰まる

        Assert.Same(r2, sim.Nations[3].World);
        var q = sim.Market.PairFlowQ!;
        Assert.Equal(sim.Nations.Count, q.Length);
        Assert.Equal(1000.0, q[3][1]); Assert.Equal(1000.0, q[1][3]);
        // 四半期末の伝播の段（StepDiffusion）が交易の接触度を西の反乱国に付ける（除いた国の隣の国ではなく）
        typeof(MultiNationSim).GetMethod("StepDiffusion", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);
    }

    [Fact]
    public void 首都を失った国は遷都し距離の基準の座標も新しい首都へ移る()
    {
        // 旧＝割譲の首都の補修と国家形成の遷都（Formations）が別々の手順を持ち、どちらも World.Latitude/Longitude を構築時のまま残した。
        var sim = Board("フランス", "イギリス");
        var fr = sim.Nations[0].World; var br = sim.Nations[1].World;
        var oldCap = fr.Regions[0];
        double lat0 = fr.Latitude, lon0 = fr.Longitude;

        Territory.TransferRegion(fr, br, oldCap, Territory.Rehoming.Ceded);   // 講和で首都を取られた

        var cap = fr.Regions[0];
        Assert.NotSame(oldCap, cap);
        Assert.Equal(0, cap.Id);
        Assert.Single(fr.Regions, r => r.Id == 0);
        var cc = Places.Coord(cap.Name);
        Assert.False(cc.Lat == 0 && cc.Lon == 0, "前提が崩れた：新しい首都の座標が未登録");
        Assert.Equal((cc.Lat, cc.Lon), (fr.Latitude, fr.Longitude));
        Assert.NotEqual((lat0, lon0), (fr.Latitude, fr.Longitude));

        // 国家形成の遷都も同じ1本＝Id の入れ替え・座標（(1251) 旧首都の ColonialResources の欄は消した）
        var next = fr.Regions[^1]; int nextId = next.Id;
        fr.SetCapital(next);
        Assert.Same(next, fr.Regions[0]);
        Assert.Equal(0, next.Id);
        Assert.Equal(nextId, cap.Id);
        var nc = Places.Coord(next.Name);
        Assert.Equal((nc.Lat, nc.Lon), (fr.Latitude, fr.Longitude));
    }

    // ---- (2198) c338md：移住の値打ちは不満度・闘争度・犯罪を読まない（台帳 A138・名簿 121）。事前登録 measurements/m2198_20261222_prereg_md.txt。期待は手の数 ----

    /// <summary>仏の首都州を手で置く：生産性 1・稼ぎの割増 1.5・住居の充足 0.6・耕地＝農村の人数×<paramref name="landPerRural"/>・食の充足 0.75・不満度 0・闘争度 0・犯罪 0。</summary>
    private static (Region R, Coefficients C) WorthBoard(double landPerRural)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
        var r = sim.World.Region; var c = sim.World.Coef;
        Assert.True(r.SumPopulation() >= 1.0 && r.SumRuralPopulation() >= 1.0, "前提が崩れた：人の居ない州");
        RegionProductivityForTest.Set(r, 1.0); r.WagePremium = 1.5; r.HousingFill = 0.6; r.FoodFill = 0.75; r.CrimeRate = 0;
        r.ArableLand = r.SumRuralPopulation() * landPerRural;
        foreach (var p in r.Pops) { p.Militancy = 0; p.LivingRef = p.NeedFill; }
        return (r, c);
    }

    private static void Near(double want, double got, string what)
        => Assert.True(System.Math.Abs(got - want) <= 1e-12 * want, $"{what}：{got:R} が手の数 {want:R} と違う");

    /// <summary>T1：値打ち＝生産性 1×稼ぎ (1＋0.2×0.5)×土地 1×住居 (1−0.5×0.4)＝0.88。残る値打ち＝0.88×持ち分 2^0.7×食の充足 0.75・行き先の値打ち＝0.88×0.75。
    /// ⚠突然変異〈食の充足を外す〉〈住居の摩擦を外す〉で赤。</summary>
    [Fact]
    public void MD1_州の値打ちは生産性と稼ぎと土地と住居の積で残る値打ちは持ち分と食の充足を掛ける()
    {
        var (r, c) = WorthBoard(2.0);
        Near(1.1 * 0.8, Territory.Opportunity(r, c), "値打ち");
        Near(0.88 * System.Math.Pow(2.0, 0.7) * 0.75, Territory.StayValue(r, c), "残る値打ち");
        Near(0.66, Territory.MoveValue(r, Territory.Opportunity(r, c)), "行き先の値打ち");
    }

    /// <summary>T2：不満度 0.24・闘争度 0.9・犯罪率 0.01 を 1 つずつと全部で置いても、値打ちはビットで同じ（旧の式なら全部で 0.88×(1−0.24−6×0.01)＝0.616）。
    /// 末尾は、分離の圧などが読む州の闘争度の平均（<see cref="Politics.AvgRegionMilitancy"/>）の母集合＝平民の民間人だけ（兵と貴族を含まない）。
    /// ⚠突然変異〈不満度を戻す〉〈犯罪だけ戻す〉〈闘争度を引く〉で赤。</summary>
    [Fact]
    public void MD2_州の値打ちは不満度と闘争度と犯罪を読まない()
    {
        var (r0, c0) = WorthBoard(2.0);
        long calm = System.BitConverter.DoubleToInt64Bits(Territory.Opportunity(r0, c0));
        for (int mask = 1; mask <= 7; mask++)
        {
            if (mask is 3 or 5 or 6) continue;   // 1 つずつと全部
            var (r, c) = WorthBoard(2.0);
            if ((mask & 1) != 0) foreach (var p in r.Pops) p.LivingRef = p.NeedFill + 0.3;
            if ((mask & 2) != 0) foreach (var p in r.Pops) p.Militancy = 0.9;
            if ((mask & 4) != 0) r.CrimeRate = 0.01;
            if ((mask & 1) != 0) foreach (var p in r.Pops) Assert.Equal(0.24, Politics.Discontent(null!, c, p), 9);   // 前提：不満度が本当に立っている（WantWeight 0.8×0.3）
            double got = Territory.Opportunity(r, c);
            Assert.True(System.BitConverter.DoubleToInt64Bits(got) == calm, $"値打ち {got:R} が、置かない盤と違う（置いた物の組 {mask}：1 不満度・2 闘争度・4 犯罪）");
        }
        foreach (var p in r0.Pops) p.Militancy = p.IsCommoner ? 1.0 : 0.0;
        Assert.Equal(1.0, Politics.AvgRegionMilitancy(r0), 12);
    }

    /// <summary>T3：耕地が農村の人数の半分なら、土地の因子 0.5^0.7 が値打ちを下げ、持ち分は 1（土地の不足は今までどおり人を押す）。</summary>
    [Fact]
    public void MD3_耕地が足りない州の値打ちは土地の因子で下がる()
    {
        var (r, c) = WorthBoard(0.5);
        Near(0.88 * System.Math.Pow(0.5, 0.7), Territory.Opportunity(r, c), "値打ち");
        Assert.Equal(1.0, Territory.Holding(r, c));
    }
}
