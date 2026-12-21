using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2179) c334p3：段 2 の器の旗（戦争の出口を持ちこたえる力で読む旗・既定 0）と旗 1 の枝は消した。戦争の出口・調停・動員の深さ・開戦の門・同盟の参戦は、
/// 厭戦（Power.WarExhaustion）と国難（内戦・食・支払い率・正統性）で読む今の規則だけが残る。旗 1 の挙動を固定していた試験は消し、
/// 旗 0 の対照だった試験を今の盤面の番人として残した（クラス名は ident・narrow の台本が名指すので変えない）。
/// 盤面は試験の中で置く。期待値は試験の中の式（強制力×人口÷基準人口を自分で組む）から作る。</summary>
[Collection("Instruments")]
public class WarExitFromCapacityTests
{
    private static MultiNationSim Make(params string[] names)
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(names, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var c = sim.Coef;
        c.WarPushSpeed = new FractionPerMonth(0); c.TrenchDefenseWeight = 0; c.SeaInvasionControlMin = 0;
        c.ConcertReparationRestraint = 0; c.ColonyCaptureBudget = 0; c.TerritoryCessionScore = 1e9;
        foreach (var n in sim.Nations) n.World.SelfPower!.WarExhaustion = 0;
        return sim;
    }

    /// <summary>国 w の強制力と挑戦を置く（式は試験の中で組む：強制力＝Coercion×人口÷基準人口）。k＝0 は強制力 0・挑戦 1、k＝1 は挑戦 0。</summary>
    private static void SetK(World w, Coefficients c, double k)
    {
        w.RadicalPower = 0;
        if (k <= 0) { w.Coercion = 0; w.ReformistPower = 1; return; }
        w.Coercion = 5.0;
        double coerce = w.Coercion * (w.TotalPopulation / System.Math.Max(1.0, c.PoliticalReferencePop));
        Assert.True(coerce > 0, "前提が崩れた：国の強制力が 0");
        w.ReformistPower = k >= 1 ? 0 : coerce * (1 - k) / k;
    }

    private static void Close(double want, double got) => Assert.True(System.Math.Abs(want - got) <= 1e-9 * System.Math.Max(1.0, System.Math.Abs(want)), $"期待 {want:G17}・実 {got:G17}");

    [Fact]
    public void 厭戦が無ければ戦勝点が正でも戦争は続く()   // 戦勝点だけでは終わらない（厭戦も崩壊も決定的でもない）
    {
        var sim = Make("フランス", "イギリス");
        var a = sim.Nations[0].World; var b = sim.Nations[1].World;
        SetK(a, sim.Coef, 1.0); SetK(b, sim.Coef, 0.39);
        var war = new War { A = a.SelfPower!, B = b.SelfPower!, Score = 0.4 };
        sim.Diplomacy.Wars.Add(war);
        sim.Diplomacy.Step(sim.Coef, month: 61);
        Assert.True(sim.Diplomacy.Wars.Contains(war), "厭戦 0・戦勝点 0.4 で終わってしまった");
    }

    private static Coefficients Gate(Coefficients c) { c.DefendProjectionMin = 0; return c; }

    [Fact]
    public void 開戦の門は厭戦が線を超えれば閉じる()
    {
        var sim = Make("フランス", "イギリス");
        var c = Gate(sim.Coef);
        var a = sim.Nations[0].World.SelfPower!; var b = sim.Nations[1].World.SelfPower!;
        sim.Diplomacy.AddTension(a, b, c.WarDeclareTension + 50, TensionReason.Initial);
        a.WarExhaustion = 0.9; a.Nation!.Legitimacy = 0.3;
        Assert.True(sim.Diplomacy.Tension(a, b) >= c.WarDeclareTension, "前提が崩れた：緊張が開戦の線に届いていない");
        Assert.False(sim.Diplomacy.WarGateOpen(a, b, c));
    }

    [Fact]
    public void 開戦の門は相手が内戦中なら閉じない()   // 性質の番人（国難の国を攻められないようにする突然変異で赤）
    {
        var sim = Make("フランス", "イギリス", "スペイン");
        var c = Gate(sim.Coef);
        var a = sim.Nations[0].World.SelfPower!; var b = sim.Nations[1].World.SelfPower!; var rebel = sim.Nations[2].World.SelfPower!;
        sim.Diplomacy.Wars.Add(new War { A = b, B = rebel, CivilWarParent = rebel });
        Assert.True(b.Nation!.InCivilWar, "前提が崩れた：b が内戦中でない");
        sim.Diplomacy.AddTension(a, b, c.WarDeclareTension + 50, TensionReason.Initial);
        Assert.True(sim.Diplomacy.WarGateOpen(a, b, c));
    }

    private static void Ally(Diplomacy d, Power a, Power b)
    {
        var set = (System.Collections.Generic.HashSet<long>)typeof(Diplomacy).GetField("_alliance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(d)!;
        set.Add((long)typeof(Diplomacy).GetMethod("Key", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.Invoke(null, [a, b])!);
    }

    /// <summary>同盟国が参戦するか：攻め手 fr が es に宣戦・es の同盟国 ru。ru の正統性・内戦を置く。戻り値＝(ru が fr と交戦したか, es と ru の緊張の増え)。</summary>
    private static (bool joined, double refusal) AllyJoin(double legitimacy, bool civil)
    {
        var sim = Make("フランス", "イギリス", "スペイン", "ロシア");
        sim.StepQuarter();
        var c = sim.Coef;
        c.DefendProjectionMin = 0; c.AllyJoinTension = 1;
        var dip = sim.Diplomacy;
        var att = sim.Nations[0].World.SelfPower!; var trg = sim.Nations[2].World.SelfPower!; var ally = sim.Nations[3].World.SelfPower!; var other = sim.Nations[1].World.SelfPower!;
        Ally(dip, trg, ally);
        dip.SeedTension(ally, att, 100);
        ally.Military = 1e9; att.Military = 1;
        ally.WarExhaustion = 0; ally.Nation!.Legitimacy = legitimacy; ally.Nation.FoodFill = 1.0;
        if (civil) dip.Wars.Add(new War { A = ally, B = other, CivilWarParent = other });
        double t0 = dip.Tension(trg, ally);
        Assert.True(dip.DeclareWar(att, trg, c), "前提が崩れた：宣戦できない");
        return (dip.IsAtWar(ally, att), dip.Tension(trg, ally) - t0);
    }

    [Fact]
    public void 同盟の参戦は正統性が低ければ断る()   // 国難（正統性）
    {
        var (joined, refusal) = AllyJoin(0.3, false);
        Assert.False(joined);
        Assert.True(refusal > 0, "断りの緊張が積まない");
    }

    private static string OfferReason(double exhaustion, bool civil)
    {
        var sim = Make("フランス", "イギリス", "スペイン", "プロイセン");
        var c = sim.Coef;
        var g = sim.Nations[0].World.SelfPower!; var a = sim.Nations[1].World.SelfPower!; var b = sim.Nations[2].World.SelfPower!; var rebel = sim.Nations[3].World.SelfPower!;
        sim.Diplomacy.Wars.Add(new War { A = a, B = b });
        if (civil) sim.Diplomacy.Wars.Add(new War { A = g, B = rebel, CivilWarParent = rebel });
        Assert.Equal(civil, g.Nation!.InCivilWar);
        g.WarExhaustion = exhaustion;
        var war = sim.Diplomacy.Wars[0];
        sim.Diplomacy.CanOfferPeace(g, war, c, out string reason);
        return reason;
    }

    [Fact]
    public void 調停の門は厭戦なら厭戦で閉じる()
    {
        Assert.Equal("厭戦", OfferReason(0.9, false));
    }

    private static Formations.UnificationBlock UnifBlock(double exhaustion)
    {
        var sim = Make("フランス", "イギリス", "プロイセン");
        var c = sim.Coef;
        var p = sim.Nations[0].World.SelfPower!; var t = sim.Nations[1].World.SelfPower!;
        p.WarExhaustion = exhaustion;
        p.Military = 10 * System.Math.Max(1, t.Military);   // (1681) ★(826) ② 盤面に兵を置く＝攻め手が標的に勝ち目を持つ（旗 UnificationWarOutlook の門を通る）
        return Formations.UnificationWarBlock(sim.Diplomacy, p, [t], t, c);
    }

    [Fact]
    public void 統一戦争の門は厭戦ならWearyで閉じる()
    {
        Assert.Equal(Formations.UnificationBlock.Weary, UnifBlock(0.9));
    }

    /// <summary>調停の応諾（AcceptsPeace）：厭戦÷線が線を超えれば力に依らず両側が応じる。調停者の軍を 0 にして味方の比 lean を 0 に置く。</summary>
    private static (bool forced, int refused) Mediate(double exhaustion, double kA, double kB)
    {
        var sim = Make("フランス", "イギリス", "スペイン");
        var c = sim.Coef; c.InterventionSubmitBar = 0.5; c.WarPeaceExhaustion = 0.9;
        var g = sim.Nations[0].World.SelfPower!; var a = sim.Nations[1].World; var bw = sim.Nations[2].World;
        SetK(a, c, kA); SetK(bw, c, kB);
        g.Military = 0; a.SelfPower!.Military = 1000; bw.SelfPower!.Military = 1000;
        a.SelfPower!.WarExhaustion = exhaustion; bw.SelfPower!.WarExhaustion = exhaustion;
        var war = new War { A = a.SelfPower!, B = bw.SelfPower!, Score = 0 };
        sim.Diplomacy.Wars.Add(war);
        int r0 = sim.Diplomacy.PeaceOffersRefused;
        typeof(Diplomacy).GetMethod("ExecuteMediation", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(sim.Diplomacy, [g, war, c]);
        return (war.ForcedPeace, sim.Diplomacy.PeaceOffersRefused - r0);
    }

    [Fact]
    public void 調停の応諾は厭戦が線を超えれば両側が応じる()
    {
        var (f0, r0) = Mediate(0.95, 1.0, 0.0);
        Assert.True(f0, "厭戦 0.95 の両側が応じない"); Assert.Equal(0, r0);
    }

    /// <summary>戦時の徴兵の深さ。(1676) c201cd で深さの 3 項（厭戦・戦線・敵の比）を Military.Step から消した＝厭戦を読まない。
    /// 旧の番人（厭戦で深さが上がる）を新の規則の試験へ書き換えた（作者 2026-11-19 の改め・事前登録 measurements/m1676_20261207_prereg_cd.txt [12]）。</summary>
    private static double ConscriptGain(double exhaustion)
    {
        var sim = Make("フランス", "イギリス");
        sim.StepQuarter();   // (1658) c197rc 器を立てる（開幕の直後は歳入が無い＝器 0＝旗 ConscriptTargetByEnvelope 1 で徴兵の深さが見えない盤面）
        var w = sim.Nations[0].World; var c = sim.Coef;
        w.ConscriptionLaw = ConscriptionLaw.Universal;
        c.MilitaryEnvelopeShare = new Share(c.MilitaryEnvelopeShare.Value * 1e4);   // (1658) 器の割合を 1e4 倍＝1 人の費用を 1e-4 倍にした時と同じ席の数
        Military.EstablishmentOf(w, c, out double nat, null, out double econ);
        Assert.True(econ > c.ConscriptionFraction.Value * nat * 1.01, $"前提が崩れた：器 {econ:G6} が割合の項を押さえる＝深さが見えない盤面");   // (1676) 法の倍率を消した
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.IsSoldier) p.Size = 1.0;
        sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower!, Score = 0 });
        w.SelfPower!.WarExhaustion = exhaustion;
        double before = w.SoldierSizeK();
        Military.Step(w, c, atWar: true);
        return w.SoldierSizeK() - before;
    }

    [Fact]
    public void 戦時の徴兵の深さは厭戦を読まない()   // ⑬′
    {
        double g0 = ConscriptGain(0.95), g0z = ConscriptGain(0.0);
        Assert.True(g0z > 0, $"前提が崩れた：徴兵が立たない（{g0z}）");
        Close(g0z, g0);   // 厭戦の高さは兵の増えを変えない
    }

    /// <summary>首都の蜂起で生まれた国が親の厭戦を継ぐ（MultiNationSim.SpawnNation）。</summary>
    private static double SpawnedExhaustion()
    {
        var sim = Make("イギリス", "フランス");
        var parent = sim.Nations[0]; var pw = parent.World;
        Assert.True(pw.Regions.Count >= 3, "前提が崩れた：親の州が 3 つ未満");
        pw.SelfPower!.WarExhaustion = 0.8;
        var regs = new System.Collections.Generic.List<Region> { pw.Regions[0] };
        int n0 = sim.Nations.Count;
        typeof(MultiNationSim).GetMethod("SpawnNation", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(sim, [parent, regs, null]);
        Assert.Equal(n0 + 1, sim.Nations.Count);
        return sim.Nations[^1].World.SelfPower!.WarExhaustion;
    }

    [Fact]
    public void 首都の蜂起で生まれた国は親の厭戦を継ぐ()
    {
        double w0 = SpawnedExhaustion();
        Assert.True(w0 > 0.5, $"前提が崩れた：厭戦を継がない（{w0}）");   // 継ぐ側が立つ盤面であること（首都の州を割る）
    }

    /// <summary>宗主が属国の防衛に参戦するか。厭戦が線を超えれば見殺し。</summary>
    private static bool SuzerainJoins(double exhaustion, bool civil)
    {
        var sim = Make("フランス", "イギリス", "スペイン", "プロイセン");
        sim.StepQuarter();
        var c = sim.Coef; c.DefendProjectionMin = 0;
        var dip = sim.Diplomacy;
        var dep = sim.Nations[0].World.SelfPower!; var suz = sim.Nations[1].World.SelfPower!; var enemy = sim.Nations[2].World.SelfPower!; var rebel = sim.Nations[3].World.SelfPower!;
        dip.SetDependency(suz, dep);
        Assert.Equal(suz, dip.Suzerain(dep));
        suz.WarExhaustion = exhaustion; dep.WarExhaustion = 0;
        if (civil) dip.Wars.Add(new War { A = suz, B = rebel, CivilWarParent = rebel });
        Assert.Equal(civil, suz.Nation!.InCivilWar);
        Assert.True(dip.DeclareWar(dep, enemy, c), "前提が崩れた：宣戦できない");
        return dip.IsAtWar(suz, enemy);
    }

    [Fact]
    public void 宗主の防衛参戦は厭戦なら見殺しにする()
    {
        Assert.False(SuzerainJoins(0.95, false), "厭戦の宗主が参戦した");
        Assert.True(SuzerainJoins(0.0, false), "前提が崩れた（厭戦のない宗主が参戦しない）");
    }

    /// <summary>(1414) 項 1 の検算の試験：旧の崩壊の書き換えの後の戦勝点（±1.5×取り分）で oldDecisiveFlag を数える（μ1＝書き換える前の戦勝点 s で数えると赤）。
    /// 盤面：A が厭戦の崩壊線・戦勝点 0.3（|s|＜1）・敗者へ向く押しは勝ち側が圧倒＝書き換え後は −1.5。期待は試験の中の式（|−1.5|≥1）から作る。</summary>
    [Fact]
    public void 計器wexitの旧の決定的は崩壊の書き換えの後の戦勝点で数える()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_wex_" + System.Guid.NewGuid().ToString("N"));
        Instruments.SelectTables("wexit_s");
        Instruments.Configure(dir, "*");
        const ulong Seed = 1789UL;
        var sim = Make("フランス", "イギリス");
        var a = sim.Nations[0].World; var b = sim.Nations[1].World;
        SetK(a, sim.Coef, 0.5); SetK(b, sim.Coef, 0.5);
        var war = new War { A = a.SelfPower!, B = b.SelfPower!, Score = 0.3, PushA = 0, PushB = 1e12 };
        sim.Diplomacy.Wars.Add(war);
        a.SelfPower!.WarExhaustion = 1.0; b.SelfPower!.WarExhaustion = 0;
        try { Instruments.Phase(sim, Seed, "open"); sim.Diplomacy.Step(sim.Coef, month: 61); }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); Instruments.SelectTables(null); }
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"wexit_s{Seed}.tsv"));
        try { System.IO.Directory.Delete(dir, true); } catch { }
        var h = lines[0].Split('\t'); var row = lines.Skip(1).Select(l => l.Split('\t')).First(r => r[System.Array.IndexOf(h, "oldCollapseAFlag")] == "1");
        string Col(string name) => row[System.Array.IndexOf(h, name)];
        double s = double.Parse(Col("scoreIndex"), System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(System.Math.Abs(s) < 1.0, $"前提が崩れた：書き換える前の戦勝点が決定的の線に届いている（{s}）");
        Assert.Equal("1", Col("oldDecisiveFlag"));   // 書き換えの後は −1.5＝決定的（|−1.5|≥1）
        Assert.Equal("1", Col("oldCollapseAFlag")); Assert.Equal("0", Col("oldCollapseBFlag"));
        Assert.Equal(a.SelfPower!.Id.ToString(), Col("powerIdA")); Assert.Equal(b.SelfPower!.Id.ToString(), Col("powerIdB"));
        Assert.Equal(h.Length, row.Length);
    }

    /// <summary>(1421) 反証役 v の中 4 の直し・μ12（同点の決め手を累計の押しへ戻すと赤）：両側が厭戦 1.0 の同点では、旧の規則は月の押し（その月の A の押し＜B の押し）で敗者を決める。
    /// 盤面：1 か月目で累計を (1e12,0) に置き（計器が前の月の累計を覚える）、2 か月目の前に累計を (1e12,2e11) にする＝その月の押しは A が 0・B が 2e11（A＜B で A が敗者）。
    /// A が敗者＝取り分 2e11÷(2e11＋1e12)＝1/6 → 0.25 ほど（決定的 0）、B が敗者＝取り分が満額で 1.5（決定的 1）。期待は試験の中の式から作る。</summary>
    [Fact]
    public void 計器wexitの同点は月の押しで敗者を決める()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_wex_" + System.Guid.NewGuid().ToString("N"));
        Instruments.SelectTables("wexit_s");
        Instruments.Configure(dir, "*");
        const ulong Seed = 1789UL;
        var sim = Make("フランス", "イギリス");
        var a = sim.Nations[0].World; var b = sim.Nations[1].World;
        SetK(a, sim.Coef, 0.5); SetK(b, sim.Coef, 0.5);
        var war = new War { A = a.SelfPower!, B = b.SelfPower!, Score = 0.3, PushA = 1e12, PushB = 0 };
        sim.Diplomacy.Wars.Add(war);
        a.SelfPower!.WarExhaustion = 0; b.SelfPower!.WarExhaustion = 0;
        try
        {
            Instruments.Phase(sim, Seed, "open"); sim.Diplomacy.Step(sim.Coef, month: 61);
            war.PushB = 2e11; a.SelfPower!.WarExhaustion = 1.0; b.SelfPower!.WarExhaustion = 1.0;
            sim.Diplomacy.Step(sim.Coef, month: 62);
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); Instruments.SelectTables(null); }
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"wexit_s{Seed}.tsv"));
        try { System.IO.Directory.Delete(dir, true); } catch { }
        var h = lines[0].Split('\t'); var row = lines.Skip(1).Select(l => l.Split('\t')).Last();
        string Col(string name) => row[System.Array.IndexOf(h, name)];
        Assert.Equal("1", Col("oldCollapseAFlag")); Assert.Equal("1", Col("oldCollapseBFlag"));
        Assert.True(war.PushA > war.PushB, "前提が崩れた：累計は A が上のはず");
        double expectedReachIfALoses = war.PushB / (war.PushB + war.PushA + 1e-12);   // (1524) c170rc：届き＝勝ち手の累計の押しの割合（旧＝2 倍と上限 1）
        double expectedAbs = Diplomacy.CollapseScore * expectedReachIfALoses;
        Assert.True(expectedAbs < 1.0, $"前提が崩れた：A が敗者の時の |戦勝点| が決定的に届く（{expectedAbs}）");
        Assert.Equal("0", Col("oldDecisiveFlag"));   // 月の押しで A が敗者＝|戦勝点| が 1 に届かない（累計で決めると B が敗者で 1.5＝1 になり赤）
    }
}
