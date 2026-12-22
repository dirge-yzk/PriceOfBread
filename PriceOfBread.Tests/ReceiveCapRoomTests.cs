using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1436) c154ha・(1443) c155ha2・(1455) c157hb：受け入れの上限の〈量〉は〈行き先の空き〉（農村の空き max(0, 耕地−農村)＋職の空き）×率×(食×住居)^指数。
/// 職の空きは 頭数×不足÷(人力の産出＋不足)。越境（<see cref="Territory.CrossBorderRecvCap"/>）と国内（Territory.Step）は同じ空きと同じ (食×住居)^指数 を読む。
/// (1455) で旗 ReceiveCapByRoom・JobRoomSaturating・CrossBorderCapByRoom と旧の枝を消した＝旗 0 と比べる番人（T1z・T5z・T7z）は消し、旗を比べない機構の試験にした（事前登録 measurements/m1455_20261129_prereg_hb.txt）。
/// 盤面は試験の中で置く（仏の 1 か国・出る州 S＝リールの残る値打ち 0.3・他の全ての州の機会 2.0・食の充足 1・距離の尺度 0）＝流れは S から出る分だけ。
/// 本番の <see cref="Territory.Step"/> を通し、実際に移った量（行き先の人口の差）を読む。期待の値は試験が自分で書いた式（率÷3×空き×(食×住居)^2）。
/// ⚠突然変異（measurements/m1436_20261128/mutants.txt）：M1 旗を読まない（旧の形）＝T1・T2・T3 赤／M2 空きから都市の人も引く＝T3 赤／
/// M3 max(0,·) を外す＝T3b・T4 赤／M4 土地の項を残す＝T3b 赤／M5 職の空きを外す＝T3b・T4 赤。
/// (1455) の突然変異（measurements/m1455_20261129_mut.txt）：μ1 越境の (食×住居)^指数 に土地の項を戻す＝T8 赤／μ2 職の空きの分母から不足を外す＝T3b・T5・T9 赤／μ3 国内の上限を人口で数える＝T1・T2・T3・T3b・T5・T9 赤。</summary>
public class ReceiveCapRoomTests
{
    private const double O = 2.0, Stay = 0.3, Housing = 0.8;

    private static int Mask(Region r) { int m = 0; foreach (var p in r.Pops) if (!p.IsSoldier) m |= 1 << p.ClassId; return m; }

    private static double Rural(Region r) { double s = 0; foreach (var p in r.Pops) if (!p.IsUrban) s += p.Size; return s; }

    private static double Total(Region r) { double s = 0; foreach (var p in r.Pops) s += p.Size; return s; }

    /// <summary>行き先 A・B（居る階級が同じ 2 州）の人口を popA・popB に揃え、耕地を 農村＋room（room ≧0）か 農村×(1＋room)（−1＜room＜0＝農村が耕地より多い＝農村の空き 0）に置く。
    /// S の動かない人（兵士・閉じた POP・犯罪者）は 0＝計画の量（Movable）と実際に動く量を揃える。</summary>
    private static (World W, Region S, Region A, Region B) Board(double popA, double popB, double roomA, double roomB)
    {
        var sim = new MultiNationSim(new[] { WorldData.ByName("フランス") }, seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var c = w.Coef;
        c.MigrationDistanceScale = 0;
        Region S = w.Regions.First(r => r.Name == "リール");
        foreach (var p in S.Pops) if (p.IsSoldier || p.Closed || p.ClassId == PopClass.Criminal) p.Size = 0;
        int sCom = 0; foreach (var p in S.Pops) if (p.Size > 0) sCom |= 1 << p.ClassId;
        Region? A = null, B = null;
        var cand = w.Regions.Where(r => !ReferenceEquals(r, S) && r.SumPopulation() >= 1.0 && Rural(r) > 0 && (Mask(r) & sCom) != 0).ToList();
        for (int i = 0; i < cand.Count && A is null; i++)
            for (int j = i + 1; j < cand.Count; j++)
                if (Mask(cand[i]) == Mask(cand[j])) { A = cand[i]; B = cand[j]; break; }
        Assert.True(A is not null && B is not null, "前提が崩れた：居る階級の同じ 2 州が無い");
        foreach (var (r, pop, room) in new[] { (A!, popA, roomA), (B!, popB, roomB) })
        {
            double k = pop / Total(r);
            foreach (var p in r.Pops) p.Size *= k;
            r.ArableLand = room >= 0 ? Rural(r) + room : Rural(r) * (1.0 + room);
            Assert.True(r.ArableLand > 0 && r.ArableLand < 1e8, $"前提が崩れた：{r.Name} の耕地 {r.ArableLand}");
            r.HousingFill = Housing;
            if (Catalog.LaborId < r.Markets.Length) r.Markets[Catalog.LaborId].LastShortage = 0;
        }
        foreach (var r in w.Regions)
        {
            r.FoodFill = 1.0;
            double o = Territory.Opportunity(r, c);
            Assert.True(o > 0 && double.IsFinite(o), $"前提が崩れた：{r.Name} の機会 {o}");
            RegionProductivityForTest.Set(r, r.ProductivityBonus * ((ReferenceEquals(r, S) ? Stay / Territory.Holding(r, c) : O) / o));
        }
        Assert.True(Math.Abs(Territory.Opportunity(A!, c) - O) < 1e-9 && Math.Abs(Territory.Opportunity(B!, c) - O) < 1e-9, "前提が崩れた：A・B の機会");
        return (w, S, A!, B!);
    }

    private static double CapByRoom(Coefficients c, double room) => c.ImmigrationReceiveCapPerQuarter.Value / 3.0 * room * Math.Pow(Housing, 2.0);

    private static (double A, double B) Gains(World w, Region a, Region b)
    {
        double a0 = Total(a), b0 = Total(b);
        Territory.Step(w, w.Coef);
        return (Total(a) - a0, Total(b) - b0);
    }

    [Fact]
    public void T1_同じ空きなら人口が100倍でも受け取りは同じ()
    {
        var (w, _, a, b) = Board(10.0, 1000.0, 1.0, 1.0);
        var (ga, gb) = Gains(w, a, b);
        Assert.True(ga > 0 && gb > 0, $"前提が崩れた：受け取りが無い A={ga} B={gb}");
        Assert.True(Math.Abs(gb / ga - 1.0) < 1e-6, $"受け取りの比 B÷A={gb / ga}（空きが同じ＝1 のはず・旧の形は人口の比 100）");
    }

    [Fact]
    public void T2_農村の空きも職の空きも0なら受け取りは0()
    {
        var (w, _, a, b) = Board(500.0, 500.0, 0.0, -0.5);
        double ruralB = Rural(b);
        Assert.True(b.ArableLand < ruralB, "前提が崩れた：B の耕地が農村より大きい");
        var (ga, gb) = Gains(w, a, b);
        Assert.True(ga == 0.0 && gb == 0.0, $"空き 0 の行き先へ受け取り A={ga} B={gb}");
    }

    [Fact]
    public void T3_受け取りは率と空きの上限に等しい()
    {
        var (w, _, a, b) = Board(500.0, 2000.0, 2.0, 3.0);
        double capA = CapByRoom(w.Coef, 2.0), capB = CapByRoom(w.Coef, 3.0);
        var (ga, gb) = Gains(w, a, b);
        Assert.True(Math.Abs(ga / capA - 1.0) < 1e-6 && Math.Abs(gb / capB - 1.0) < 1e-6, $"受け取り A={ga}（上限 {capA}）B={gb}（上限 {capB}）＝上限が律速の盤面で上限と同じはず");
    }

    /// <summary>職の空きだけの行き先（農村＞耕地＝LandFactor＜1）：一般の労働の足りない量 5 単位を、人力の売り手の頭数×不足÷(人力の産出＋不足) で頭数へ換えた空き（(1443)）。</summary>
    private static (World W, Region A, Region B, double JobA) JobBoard(double shortage)
    {
        var (w, a, b, heads, output) = JobBoard2(shortage, 100.0, 800.0);
        return (w, a, b, heads * shortage / (output + shortage));   // (1443) の換算（試験の側の式）
    }

    /// <summary>(1766) c227mw 職の空きの新しい規則（㉜ の改め・旧＝人力の売り手だけの頭数と産出）：頭数は POP ごとに 1 回・産出は同じ州の全ての労働力の作り手（倒産を除く）。
    /// setOutput を渡せば全ての労働力の作り手の産出をその値に置く。人力の売り手の数 N と人力でない作り手の数 NOther も返す（盤面が新しい規則を通る対照）。</summary>
    private static (double Heads, double Output, int N, int NOther) LaborBoard(Region a, double? setOutput)
    {
        double heads = 0, output = 0; int n = 0, nOther = 0;
        var seen = new HashSet<int>();
        foreach (var s in a.Producers)
        {
            if (s.GoodId != Catalog.LaborId || s.Bankrupt || s.LaborPopIndex < 0 || s.LaborPopIndex >= a.Pops.Count) continue;
            if (setOutput is double o) s.Output = o;
            if (seen.Add(s.LaborPopIndex)) heads += a.Pops[s.LaborPopIndex].Size;
            output += s.MadeOutput;   // (2102) c314lb 手の式の読み手を作った量へ（事前登録 8.）
            if (s.Inputs.Count == 0 && s.RecipeName.Length == 0) n++; else nOther++;
        }
        return (heads, output, n, nOther);
    }

    /// <summary>(1443) JobBoard の広げた形：人力の売り手 1 つあたりの産出 perOutput と行き先 A・B の人口 pop を置く。頭数と人力の産出の和を返す（期待の式は試験の側で組む）。</summary>
    private static (World W, Region A, Region B, double Heads, double Output) JobBoard2(double shortage, double perOutput, double pop)
    {
        var (w, _, a, b) = Board(pop, pop, -0.5, -0.5);
        var (heads, output, n, nOther) = LaborBoard(a, perOutput);
        Assert.True(n >= 1 && heads > 0, $"前提が崩れた：A に人力の労働の売り手が無い（{n}）");
        Assert.True(nOther >= 1, $"対照が崩れた：A に人力でない労働力の作り手が無い（{nOther}）＝盤面が新しい規則の産出の和を通らない");
        Assert.True(Territory.LandFactor(a, Rural(a), w.Coef) < 1.0, "前提が崩れた：A の土地の項が 1");
        a.Markets[Catalog.LaborId].LastShortage = shortage;
        return (w, a, b, heads, output);
    }

    [Fact]
    public void T3b_職の空きだけの行き先は職の空きの上限に等しい()
    {
        var (w, a, b, jobA) = JobBoard(5.0);
        var (ga, gb) = Gains(w, a, b);
        double capA = CapByRoom(w.Coef, jobA);
        Assert.True(Math.Abs(ga / capA - 1.0) < 1e-6, $"受け取り A={ga}（職の空き {jobA}・上限 {capA}）");
        Assert.True(gb == 0.0, $"空き 0 の B へ受け取り {gb}");
    }

    [Fact]
    public void T4_都市の行き先は職の空きで受け取る()
    {
        var (w, a, _, _) = JobBoard(5.0);
        double a0 = Total(a);
        Territory.Step(w, w.Coef);
        Assert.True(Total(a) - a0 > 0, "職の空きのある行き先の受け取りが 0");
    }

    // ===== (1443) c155ha2：職の空き＝頭数×不足÷(産出＋不足) と、越境の上限の量＝行き先の空き。
    // 事前登録 measurements/m1443_20261128_prereg_ha2.txt。⚠突然変異（measurements/m1443_20261128/mutants.txt）：
    // M1 分母の＋不足を外す＝T5 赤／M2 越境の空きを人口へ戻す＝T7 赤。

    [Fact]
    public void T5_人力の産出が0の近くでも職の空きは頭数を超えない()
    {
        var (w, a, b, heads, output) = JobBoard2(5.0, 1e-9, 20.0);
        double jr = Territory.JobRoom(a, w.Coef);
        Assert.True(jr > 0 && jr <= heads * (1 + 1e-9), $"職の空き {jr}（頭数 {heads}・人力の産出 {output}）＝頭数を超えた");
        var (ga, gb) = Gains(w, a, b);
        double capA = CapByRoom(w.Coef, heads * 5.0 / (output + 5.0));
        Assert.True(Math.Abs(ga / capA - 1.0) < 1e-6, $"受け取り A={ga}（上限 {capA}・頭数 {heads}）＝上限が律速の盤面で上限と同じはず");
        Assert.True(gb == 0.0, $"空き 0 の B へ受け取り {gb}");
    }

    [Fact]
    public void T6_人力の産出が不足より十分大きければ旧の換算と1パーセント以内()
    {
        var (w, a, _, heads, output) = JobBoard2(5.0, 1e4, 800.0);
        double ratio = Territory.JobRoom(a, w.Coef) / (heads * 5.0 / output);
        Assert.True(ratio >= 0.99 && ratio <= 1.0, $"新÷旧の換算 {ratio}（人力の産出 {output}・不足 5）");
    }

    private static double Mass(Region r) { double m = 0; foreach (var p in r.Pops) if (!p.IsSoldier && (p.ClassId == PopClass.Peasant || p.ClassId == PopClass.Worker)) m += p.Size; return m; }

    /// <summary>越境：英仏米普露西を 1 四半期回した盤面・率 1e-4・距離の尺度 0。米の居る階級の同じ 2 州 A・B の人口を popA・popB に、農村の空きを 1.0 ずつ・職の空き 0・住居 0.8・食 1 に置き、機会を世界の最大の 3 倍＋1 に上げる。</summary>
    /// <summary>(1446) 合流の足し（ha2 の反証役 v・v2 の中〈M4 が緑＝越境で土地を二重に読まないことを守る試験が無い〉）：CrossBoard の A を職の空きだけの行き先にした盤面
    /// （耕地＝農村×0.5＝LandFactor＜1・農村の空き 0・人力の売り手 1 つあたりの産出 1・一般の労働の不足 5）。JobA は試験の側で組んだ職の空き（頭数×不足÷(人力の産出＋不足)）。</summary>
    private static (MultiNationSim Sim, Region A, Region B, double JobA) CrossJobBoard()
    {
        var (sim, a, b) = CrossBoard(10.0, 10.0, jobOnlyA: true);
        var (heads, output, n, _) = LaborBoard(a, null);   // (1766) c227mw 新しい規則で数える
        Assert.True(n >= 1 && heads > 0, $"前提が崩れた：A に人力の労働の売り手が無い（{n}）");
        Assert.True(a.ArableLand < a.SumRuralPopulation(), "前提が崩れた：A に農村の空きがある");
        Assert.True(Territory.LandFactor(a, a.SumRuralPopulation(), sim.Coef) < 0.95, "前提が崩れた：A の土地の項が 1 に近い");
        return (sim, a, b, heads * 5.0 / (output + 5.0));
    }

    private static (MultiNationSim Sim, Region A, Region B) CrossBoard(double popA, double popB, bool jobOnlyA = false)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("アメリカ"),
                                      WorldData.ByName("プロイセン"), WorldData.ByName("ロシア"), WorldData.ByName("スペイン")], seed: 1789,
                                     coef: new Coefficients { ImmigrationReceiveCapPerQuarter = new RatePerQuarter(1e-4) }) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        sim.StepQuarter();
        var c = sim.Coef;
        c.MigrationDistanceScale = 0;
        var us = sim.Nations.First(n => n.World.SelfPower?.BaseName == "アメリカ").World;
        var cand = us.Regions.Where(r => r.SumPopulation() >= 1.0 && Rural(r) > 0 && Mass(r) > 0).ToList();
        Region? A = null, B = null;
        for (int i = 0; i < cand.Count && A is null; i++)
            for (int j = i + 1; j < cand.Count; j++)
                if (Mask(cand[i]) == Mask(cand[j])) { A = cand[i]; B = cand[j]; break; }
        Assert.True(A is not null && B is not null, "前提が崩れた：米に居る階級の同じ 2 州が無い");
        foreach (var (r, pop) in new[] { (A!, popA), (B!, popB) })
        {
            double k = pop / Total(r);
            foreach (var p in r.Pops) p.Size *= k;
            r.ArableLand = Rural(r) + 1.0;
            r.HousingFill = Housing;
            r.FoodFill = 1.0;
            if (Catalog.LaborId < r.Markets.Length) r.Markets[Catalog.LaborId].LastShortage = 0;
            if (jobOnlyA && ReferenceEquals(r, A))
            {
                r.ArableLand = Rural(r) * 0.5;
                LaborBoard(r, 1.0);   // (1766) c227mw 全ての労働力の作り手の産出を 1 に置く（旧＝人力の売り手だけ）
                r.Markets[Catalog.LaborId].LastShortage = 5.0;
            }
        }
        double oMax = 0;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) { double o = Territory.Opportunity(r, c); if (double.IsFinite(o)) oMax = Math.Max(oMax, o); }
        double target = 3 * oMax + 1;
        foreach (var r in new[] { A!, B! }) RegionProductivityForTest.Set(r, r.ProductivityBonus * (target / Territory.Opportunity(r, c)));
        Assert.Equal(ImmigrationLaw.Open, us.ImmigrationRestriction);
        return (sim, A!, B!);
    }

    private static (double A, double B) CrossGains(MultiNationSim sim, Region a, Region b)
    {
        double a0 = Mass(a), b0 = Mass(b);
        sim.MigrateBetweenNations();
        return (Mass(a) - a0, Mass(b) - b0);
    }

    [Fact]
    public void T7_越境の上限は同じ空きなら行き先の人口に依らない()
    {
        var (sim, a, b) = CrossBoard(10.0, 1000.0);
        double cap = sim.Coef.ImmigrationReceiveCapPerQuarter.Value * 1.0 * Math.Pow(Housing, 2.0);
        var (ga, gb) = CrossGains(sim, a, b);
        Assert.True(ga > 0 && gb > 0, $"前提が崩れた：受け取りが無い A={ga} B={gb}");
        Assert.True(Math.Abs(gb / ga - 1.0) < 1e-6, $"越境の受け取りの比 B÷A={gb / ga}（空きが同じ＝1 のはず・旧の形は人口の比 100）");
        // 上限に届く（1e-9 千人未満の流れは MigrateBetweenNations が落とす＝上限のわずかに下）・上限を超えない
        Assert.True(ga <= cap * (1 + 1e-9) && gb <= cap * (1 + 1e-9) && ga > 0.99 * cap && gb > 0.99 * cap, $"越境の受け取り A={ga} B={gb}（上限 {cap}＝率×空き×住居²）");
    }

    /// <summary>(1446) 合流の足し：職の空きだけの行き先（LandFactor＜1）でも、越境の上限は 率×職の空き×住居²（土地の項を掛けない＝思想⑨・土地は空きの側で読み済み）。
    /// ⚠突然変異 M4（越境の (食×住居)^指数 に土地の項を戻す＝土地を二重に読む）でこの試験が赤（measurements/m1446_20261129/mut_t8.txt・(1455) の μ1）。</summary>
    [Fact]
    public void T8_職の空きだけの行き先でも越境の上限に土地の項を掛けない()
    {
        var (sim, a, _, jobA) = CrossJobBoard();
        double cap = sim.Coef.ImmigrationReceiveCapPerQuarter.Value * jobA * Math.Pow(Housing, 2.0);
        Assert.True(cap > 0, $"前提が崩れた：上限 {cap}");
        var (ga, _) = CrossGains(sim, a, a);
        Assert.True(ga > 0, $"前提が崩れた：受け取りが無い A={ga}");
        Assert.True(ga <= cap * (1 + 1e-9) && ga > 0.99 * cap, $"越境の受け取り A={ga}（上限 {cap}＝率×職の空き {jobA}×住居²・土地の項を掛けると下がる）");
    }

    /// <summary>(1455) 越境と国内が同じ空きを読む盤面：CrossBoard の米の州 A（農村の空き 1.0・住居 0.8・食 1）に職の空き（人力の売り手 1 つあたりの産出 1・一般の労働の不足 5）も置く。
    /// Room は試験の側で組んだ空き（農村の空き 1.0＋頭数×不足÷(人力の産出＋不足)）。国内の Step が読む米の係数にも率と距離の尺度 0 を置く。</summary>
    private static (MultiNationSim Sim, World Us, Region A, double Room) BothBoard()
    {
        var (sim, a, _) = CrossBoard(10.0, 1000.0);
        var us = sim.Nations.First(n => n.World.SelfPower?.BaseName == "アメリカ").World;
        us.Coef.ImmigrationReceiveCapPerQuarter = sim.Coef.ImmigrationReceiveCapPerQuarter;
        us.Coef.MigrationDistanceScale = 0;
        var (heads, output, n, _) = LaborBoard(a, 1.0);   // (1766) c227mw 新しい規則で置いて数える
        Assert.True(n >= 1 && heads > 0, $"前提が崩れた：A に人力の労働の売り手が無い（{n}）");
        a.Markets[Catalog.LaborId].LastShortage = 5.0;
        double job = heads * 5.0 / (output + 5.0);
        Assert.True(job > 0.1, $"前提が崩れた：職の空き {job} が農村の空き 1.0 に比べて小さすぎる");
        return (sim, us, a, 1.0 + job);
    }

    [Fact]
    public void T9_同じ州で越境の1四半期の受け取りは国内の1か月の3倍()
    {
        var (simD, usD, aD, room) = BothBoard();
        double rate = simD.Coef.ImmigrationReceiveCapPerQuarter.Value, fh = Math.Pow(Housing, 2.0);
        double capDom = rate / 3.0 * room * fh, capCross = rate * room * fh;
        double d0 = Total(aD);
        Territory.Step(usD, usD.Coef);
        double gDom = Total(aD) - d0;
        var (simX, _, aX, roomX) = BothBoard();
        Assert.True(Math.Abs(roomX / room - 1.0) < 1e-12, $"前提が崩れた：2 枚の盤面の空きが違う {room}・{roomX}");
        var (gCross, _) = CrossGains(simX, aX, aX);
        Assert.True(gDom > 0 && gCross > 0, $"前提が崩れた：受け取りが無い 国内={gDom} 越境={gCross}");
        Assert.True(Math.Abs(gDom / capDom - 1.0) < 1e-6, $"国内の 1 か月の受け取り {gDom}（上限 {capDom}＝率÷3×空き {room}×住居²）");
        // 越境は 1e-9 千人未満の流れを落とす＝上限のわずかに下（T7 と同じ幅）
        Assert.True(gCross <= capCross * (1 + 1e-9) && gCross > 0.99 * capCross, $"越境の 1 四半期の受け取り {gCross}（上限 {capCross}＝率×空き {room}×住居²）");
        Assert.True(gCross / gDom > 2.97 && gCross / gDom < 3.0 * (1 + 1e-6), $"越境÷国内＝{gCross / gDom}（同じ空きと同じ (食×住居)^指数 を読む＝3 のはず）");
    }
}
