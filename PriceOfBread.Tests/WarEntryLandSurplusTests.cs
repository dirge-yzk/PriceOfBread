using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2193) c337we 戦争の入口の 1 本の門（陸の余りと標的の抵抗）の機構の試験。事前登録 measurements/m2193_20261222_prereg_we.txt の試験 1〜14。
/// 盤面は試験の中で置く：戦力ゲージ 1.0＝兵 100・住民を抑える兵＝人口の 0.002・海軍の割合 0・練度 1・首都は同じ点で距離の減衰 0（投射 1。同じ点でも海路は最寄りの節点までの往復を数えるので、減衰を 0 に置く）。期待は手で計算した数を直に書き、エンジンの抵抗・余り・門の関数を期待に使わない。</summary>
public class WarEntryLandSurplusTests
{
    private const string Closed = "陸の余りが不足";

    private static MultiNationSim Board(params string[] names)
    {
        var sim = new MultiNationSim(Array.ConvertAll(names, n => WorldData.ByName(n)), seed: 1789, coef: new Coefficients { SoldiersPerMilitary = 100, InternalGarrisonPerPop = 0.002, DistanceWarDecay = 0 }) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var d = sim.Diplomacy; var hub = sim.Nations[0].World;
        d.Wars.Clear();
        foreach (var n in sim.Nations)
        {
            var w = n.World; var p = w.SelfPower!;
            w.Latitude = hub.Latitude; w.Longitude = hub.Longitude;
            p._fleetDriven = false; p.NavalShare = new Share(0.0); p.ArmySkillMul = 1.0; p.NavySkillMul = 1.0; p.AirPower = 0; p.Military = 1.0; p.IsPlayer = false; p.PendingInvade = null;
            w.Coef.SoldiersPerMilitary = 100; w.Coef.InternalGarrisonPerPop = 0.002; w.Coef.DistanceWarDecay = 0;
            w.FiscalFundingRatio = new Share(1.0);
            foreach (var g in Catalog.Goods) if (g.Nutrition > 0 && !g.NonTradeable && g.Id < w.Region.Markets.Length) w.Region.Markets[g.Id].Stock = 1e6;
            foreach (int g in new[] { Catalog.SailingShipId, Catalog.SteamshipId, Catalog.QuinineId }) w.Region.Markets[g].Stock = 1e6;
            SetUnrest(w, 0);
            foreach (var q in d.Powers) if (q != p) SetTension(d, p, q, 0);
        }
        return sim;
    }

    private static Power P(MultiNationSim sim, int i) => sim.Nations[i].World.SelfPower!;

    /// <summary>不穏度＝大衆の闘争度×(1−正統性)。u＝0.25 なら 0.5×0.5、0 なら正統性 1。</summary>
    private static void SetUnrest(World w, double u)
    {
        foreach (var pop in w.AllPops()) pop.Militancy = u > 0 ? 0.5 : 0;
        w.Legitimacy = u > 0 ? 1 - u / 0.5 : 1.0;
    }

    private static void SetPopulation(World w, double thousands)
    {
        double k = thousands / w.TotalPopulation;
        foreach (var pop in w.AllPops()) pop.Size *= k;
        Assert.Equal(thousands, w.TotalPopulation, 6);
    }

    private static object Field(object o, string name) => o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(o)!;
    private static long Key(Power a, Power b) => a.Id < b.Id ? ((long)a.Id << 32) | (uint)b.Id : ((long)b.Id << 32) | (uint)a.Id;

    /// <summary>組の緊張と理由の内訳をそのまま置く。</summary>
    private static void SetTension(Diplomacy d, Power a, Power b, double total, params (TensionReason R, double V)[] why)
    {
        var w = new double[Enum.GetValues<TensionReason>().Length];
        if (why.Length == 0) w[(int)TensionReason.Initial] = total;
        foreach (var (r, v) in why) w[(int)r] = v;
        ((Dictionary<long, double>)Field(d, "_tension"))[Key(a, b)] = total;
        ((Dictionary<long, double[]>)Field(d, "_tensionWhy"))[Key(a, b)] = w;
    }

    private static void Ally(Diplomacy d, Power a, Power b) => ((HashSet<long>)Field(d, "_alliance")).Add(Key(a, b));
    private static void Call(Diplomacy d, string method, params object[] args) => typeof(Diplomacy).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(d, args);

    /// <summary>余りを shut に置くと閉じ（理由は陸の余り）、open に置くと開く。</summary>
    private static void Edge(MultiNationSim sim, Power target, double shut, double open)
    {
        var w = sim.Nations[0].World; var me = w.SelfPower!;
        me.LandSurplus = shut;
        Assert.False(w.CanInvade(target, out string why), $"余り {shut} で開いた");
        Assert.Equal(Closed, why);
        me.LandSurplus = open;
        Assert.True(w.CanInvade(target, out why), $"余り {open} で閉じた（{why}）");
    }

    private static (MultiNationSim Sim, Power Me, Power Target) Pair(double military, double population)
    {
        var sim = Board("イギリス", "スウェーデン");
        var t = P(sim, 1);
        Assert.Equal(PowerRank.Minor, sim.Diplomacy.RankOf(t));
        t.Military = military; SetPopulation(t.Nation!, population);
        Assert.Equal(1.0, sim.Diplomacy.Projection(P(sim, 0), t, sim.Coef), 12);   // 前提：首都が同じ点＝投射 1
        return (sim, P(sim, 0), t);
    }

    [Fact]
    public void T01_余りが負なら緊張が線を越えていても閉じ正なら開く()
    {
        var (sim, me, t) = Pair(0.5, 2000);
        SetTension(sim.Diplomacy, me, t, 170);
        Edge(sim, t, -0.01, 0.001);
        me.LandSurplus = 0;
        Assert.False(sim.Nations[0].World.CanInvade(t, out _));
    }

    [Fact]
    public void T02_抵抗は軍と住民を抑える兵の和()
    {
        var (sim, me, t) = Pair(0.01, 2000);       // 0.01＋0.002×2000÷100＝0.05
        Edge(sim, t, 0.04, 0.06);
        SetPopulation(t.Nation!, 4000);             // 0.01＋0.08＝0.09
        me.LandSurplus = 0.06;
        Assert.False(sim.Nations[0].World.CanInvade(t, out string why));
        Assert.Equal(Closed, why);
        Edge(sim, t, 0.089, 0.091);
    }

    [Fact]
    public void T03_屈服線と講和の属国化は門と同じ抵抗の3倍を読み投射の床は無い()
    {
        var (sim, me, t) = Pair(0.01, 2000); var d = sim.Diplomacy; var c = sim.Coef;
        Assert.Equal(0.15, d.SubmitLine(t, c), 9);
        me.Military = 0.149; Assert.False(d.VassalAcceptByForce(me, t, c));
        me.Military = 0.151; Assert.True(d.VassalAcceptByForce(me, t, c));
        SetPopulation(t.Nation!, 4000);
        Assert.Equal(0.27, d.SubmitLine(t, c), 9);
        Assert.False(d.VassalAcceptByForce(me, t, c));
        Edge(sim, t, 0.089, 0.091);                // 同じ標的の門は 1 倍
        c.DistanceWarDecay = 1;
        // 届かない標的：投射が 0.05 より小さければ実効戦力もそのまま小さい（床で持ち上げない）
        t.Nation!.Latitude = -40; t.Nation.Longitude = 170; me.NavalShare = new Share(0.0); t.NavalShare = new Share(0.5);
        me.Military = 10;
        Assert.True(d.Projection(me, t, c) < 0.05, $"前提：遠い標的の投射 {d.Projection(me, t, c)}");
        Assert.True(d.ColonizeForce(me, t, c) < 10 * 0.05);
    }

    [Fact]
    public void T04_国の無い標的は植民地の住民の和を読む()
    {
        var sim = Board("イギリス", "スウェーデン"); var d = sim.Diplomacy; var w = sim.Nations[0].World;
        var t = d.Powers.First(p => p.Nation is null && p.ColonyList.Count > 0 && !p.RequiresQuinine && d.RankOf(p) == PowerRank.Minor && d.Suzerain(p) is null);
        t.Military = 0.1;
        foreach (var col in t.ColonyList) { col.PopSize = 250.0 / t.ColonyList.Count; col.Latitude = w.Latitude; col.Longitude = w.Longitude; }
        Edge(sim, t, 0.104, 0.106);                // 0.1＋0.002×250÷100＝0.105
    }

    [Fact]
    public void T05_緊張が線の半分なら要求は4分の3になる()
    {
        var (sim, me, t) = Pair(0.04, 2000);       // 抵抗 0.08
        Edge(sim, t, 0.079, 0.081);                // 緊張 0＝割引なし
        SetTension(sim.Diplomacy, me, t, 70);
        Edge(sim, t, 0.059, 0.061);                // 0.08×(1−0.25)＝0.06
    }

    [Fact]
    public void T06_脅威から出た緊張は要求を下げず開戦の門と同じ量を読む()
    {
        var (sim, me, t) = Pair(0.04, 2000); var d = sim.Diplomacy; var c = sim.Coef;
        SetTension(d, me, t, 70, (TensionReason.Threat, 70));
        Edge(sim, t, 0.079, 0.081);                // 全部が脅威＝割引なし
        SetTension(d, me, t, 199, (TensionReason.Threat, 281), (TensionReason.Ideology, -82));
        Edge(sim, t, 0.079, 0.081);                // 脅威を除くと −82＝仲が良い＝割引なし（二乗して下げない）
        Assert.False(d.WarGateOpen(me, t, c));
        SetTension(d, me, t, 199, (TensionReason.Threat, 60), (TensionReason.Proximity, 139));
        Assert.False(d.WarGateOpen(me, t, c));     // 139 ＜ 140
        SetTension(d, me, t, 199, (TensionReason.Threat, 59), (TensionReason.Proximity, 140));
        Assert.True(d.WarGateOpen(me, t, c));
    }

    [Fact]
    public void T07_交戦中の敵は戦いの式の押しを1回だけ引く()
    {
        var sim = Board("イギリス", "フランス", "スウェーデン"); var d = sim.Diplomacy; var c = sim.Coef;
        var me = P(sim, 0); var foe = P(sim, 1);
        me.Military = 5; foe.Military = 2; P(sim, 2).Military = 0;
        SetTension(d, me, foe, 80);
        ArmyShape.Compute(d, c);
        double peace = me.LandSurplus;
        Assert.True(peace > 3.0 + 1e-6 && peace < 5.0 - 1e-6, $"前提：交戦していなければ敵意の重みの分だけ引く（{peace}）");
        d.Wars.Add(new War { A = me, B = foe, Months = 1 });
        ArmyShape.Compute(d, c);
        Assert.Equal(3.0, me.LandSurplus, 9);      // 5 − 2
        d.Wars.Add(new War { A = foe, B = me, Months = 1 });
        ArmyShape.Compute(d, c);
        Assert.Equal(4.0, me.LandSurplus, 9);      // 同じ組の戦争が 2 本：敵の戦線 2 で割った 1 を 1 回だけ
        d.Wars.Clear();
        ArmyShape.Compute(d, c);
        Assert.Equal(peace, me.LandSurplus);       // 講和の後は戻る（貯めない）
    }

    [Fact]
    public void T08_陸戦の起きない敵は引かず国の無い敵は地の利つきで引く()
    {
        var sim = Board("イギリス", "フランス"); var d = sim.Diplomacy; var c = sim.Coef;
        var me = P(sim, 0); var foe = P(sim, 1);
        foe.Nation!.Latitude = 48.86; foe.Nation.Longitude = 2.35;   // パリ＝海の向こう
        Assert.True(d.IsSeaCrossing(foe, me));
        me.Military = 5; foe.Military = 2;          // 両者とも艦が無い＝どちらも渡れない
        d.Wars.Add(new War { A = me, B = foe, Months = 1 });
        ArmyShape.Compute(d, c);
        Assert.Equal(5.0, me.LandSurplus, 9);
        d.Wars.Clear(); foe.Military = 0;
        var tribe = d.Powers.First(p => p.Nation is null && p.ColonyList.Count > 0);
        tribe.Military = 0.4; tribe.NavalShare = new Share(0.1); tribe.ArmySkillMul = 1.0; tribe.AirPower = 0;
        d.Wars.Add(new War { A = me, B = tribe, Months = 1 });
        ArmyShape.Compute(d, c);
        Assert.Equal(4.55, me.LandSurplus, 9);     // 0.4×0.9×1.25＝0.45
    }

    [Fact]
    public void T09_直の属国の住民を抑える兵と3割の敵意を引き属国の余りは足さない()
    {
        var sim = Board("イギリス", "スウェーデン"); var d = sim.Diplomacy;
        var me = P(sim, 0); var dep = P(sim, 1);
        var c = sim.Coef; c.AttentionHostilityFloor = 0.5; c.AllyAttentionDiscount = 0.7;
        Assert.Equal(0.0, ArmyShape.Borders([me, dep], c)[1]);   // 前提：陸の境が無い＝重みは投射 1 だけ
        SetPopulation(dep.Nation!, 2000); SetUnrest(dep.Nation!, 0.25);
        me.Military = 5; dep.Military = 0;
        ArmyShape.Compute(d, c);
        Assert.Equal(5.0, me.LandSurplus, 9);
        d.SetDependency(me, dep); SetTension(d, me, dep, 0);
        ArmyShape.Compute(d, c);
        Assert.Equal(4.96, me.LandSurplus, 9);     // 住民 0.002×2000÷100＝0.04
        dep.Military = 2;
        ArmyShape.Compute(d, c);
        Assert.Equal(4.21, me.LandSurplus, 9);     // 敵意 0.5×0.3＝0.15、重み 0.15÷(0.25＋0.15)＝0.375、×2＝0.75
        dep.Military = 4;                           // 属国の軍が増えても宗主の余りは増えない
        ArmyShape.Compute(d, c);
        Assert.Equal(3.46, me.LandSurplus, 9);
    }

    [Fact]
    public void T10_国内の治安の分を引く()
    {
        var sim = Board("イギリス", "スウェーデン"); var c = sim.Coef; c.UnityMilitaryQuality = 0;
        var me = P(sim, 0); P(sim, 1).Military = 0;
        me.Military = 5; SetPopulation(me.Nation!, 2000); SetUnrest(me.Nation!, 0.25);
        ArmyShape.Compute(sim.Diplomacy, c);
        Assert.Equal(4.99, me.LandSurplus, 9);     // 0.002×2000×0.25÷100＝0.01
    }

    [Fact]
    public void T11_調停は陸の余りを読まない()
    {
        var sim = new MultiNationSim(Array.ConvertAll(new[] { "フランス", "スペイン", "イギリス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var d = sim.Diplomacy; var c = sim.Coef;
        var g = P(sim, 0); var a = P(sim, 1); var b = P(sim, 2);
        g.Military = 100; a.Military = 1000; b.Military = 500;
        foreach (var p in d.Powers) p.LandSurplus = -1.0;
        var war = new War { A = a, B = b, Score = 0, Months = 24 };
        d.Wars.Add(war);
        int offers0 = d.PeaceOffersMade;
        Call(d, "PeaceInterventionAI", c);
        Assert.Equal(offers0 + 1, d.PeaceOffersMade);
    }

    /// <summary>プレイヤーが国の無い標的と実在の弱小国の両方を攻められる盤。</summary>
    private static (MultiNationSim Sim, World W, Power Me, Power Swe, Power Tribe) PlayerBoard()
    {
        var sim = Board("イギリス", "スウェーデン"); var d = sim.Diplomacy; var w = sim.Nations[0].World; var me = w.SelfPower!;
        me.IsPlayer = true; me.Military = 1e6; me.LandSurplus = 1e6; P(sim, 1).LandSurplus = -1;
        var tribe = d.Powers.First(p => p.Nation is null && p.ColonyList.Count > 0 && !p.RequiresQuinine && d.RankOf(p) == PowerRank.Minor && d.Suzerain(p) is null);
        foreach (var col in tribe.ColonyList) { col.Latitude = w.Latitude; col.Longitude = w.Longitude; }
        Assert.True(w.CanInvade(P(sim, 1), out string w1), w1); Assert.True(w.CanInvade(tribe, out string w2), w2);
        return (sim, w, me, P(sim, 1), tribe);
    }

    [Fact]
    public void T12a_プレイヤーの侵略は四半期の歩で後の1件だけ起きる()
    {
        var (sim, w, me, swe, tribe) = PlayerBoard(); var d = sim.Diplomacy;
        Assert.True(w.PlanInvade(swe));
        Assert.True(w.PlanInvade(tribe));          // 押し直し＝替える
        Assert.True(d.Suzerain(swe) is null && !d.IsAtWar(me, swe) && tribe.ColonyList.Count > 0, "押した時に侵略が起きた");
        Call(d, "DiplomacyAI", sim.Coef);
        Assert.Empty(tribe.ColonyList);            // 後の標的だけ併合
        Assert.True(d.Suzerain(swe) is null && !d.IsAtWar(me, swe), "前の標的も侵略した");
        Assert.Null(me.PendingInvade);
        Call(d, "DiplomacyAI", sim.Coef);           // 次の歩では起きない（使い切り）
        Assert.True(d.Suzerain(swe) is null && !d.IsAtWar(me, swe));
    }

    [Fact]
    public void T12b_同じ標的をもう一度押すと取り消し_門が閉じれば歩で何も起きず予定は消える()
    {
        var (sim, w, me, swe, _) = PlayerBoard(); var d = sim.Diplomacy;
        Assert.True(w.PlanInvade(swe)); Assert.False(w.PlanInvade(swe));
        Call(d, "DiplomacyAI", sim.Coef);
        Assert.True(d.Suzerain(swe) is null && !d.IsAtWar(me, swe));
        Assert.True(w.PlanInvade(swe));
        me.LandSurplus = -1;
        Call(d, "DiplomacyAI", sim.Coef);
        Assert.True(d.Suzerain(swe) is null && !d.IsAtWar(me, swe)); Assert.Null(me.PendingInvade);
    }

    /// <summary>統一の宣戦として置いた予定は、統一の門が閉じて侵略の門だけが開いていても侵略にならない（旧は歩の時の門で動詞が替わった）。</summary>
    [Fact]
    public void T12d_統一の予定は門が閉じても侵略に化けない()
    {
        var (sim, w, me, _, tribe) = PlayerBoard(); var d = sim.Diplomacy;
        int colonies = tribe.ColonyList.Count;
        Assert.False(w.CanUnificationWar(tribe, out _)); Assert.True(w.CanInvade(tribe, out string open), open);   // 前提：開いているのは侵略の門だけ
        Assert.True(w.PlanInvade(tribe, unify: true));
        Call(d, "DiplomacyAI", sim.Coef); d.TryUnificationWars(sim.Coef);
        Assert.Equal(colonies, tribe.ColonyList.Count); Assert.False(d.IsAtWar(me, tribe)); Assert.Null(me.PendingInvade);
        Assert.True(w.PlanInvade(tribe)); Assert.True(w.PlanInvade(tribe, unify: true));   // 動詞が違えば取り消しでなく置き換え
        Assert.True(w.PlanInvade(tribe));
        Call(d, "DiplomacyAI", sim.Coef);           // 対照：侵略として置けば同じ盤で起きる
        Assert.Empty(tribe.ColonyList);
    }

    [Fact]
    public void T12c_画面と命令の原稿は侵略を直に呼ばず予定を置く()
    {
        string root = GoodIdGuardTests.RepoRoot(); int plans = 0;
        foreach (string dir in new[] { "PriceOfBread.App", "PriceOfBread.Runner" })
            foreach (string f in Directory.EnumerateFiles(Path.Combine(root, dir), "*.cs", SearchOption.AllDirectories))
            {
                if (f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) || f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)) continue;
                string s = File.ReadAllText(f);
                Assert.False(Regex.IsMatch(s, @"\.Invade\("), $"{f} が World.Invade を直に呼ぶ");
                plans += Regex.Matches(s, @"\.PlanInvade\(").Count;
            }
        Assert.True(plans >= 2, $"予定を置く口が画面と命令の両方に無い（{plans}）");
    }

    [Fact]
    public void T13a_遠いほど閉じる()
    {
        var sim = Board("フランス", "スウェーデン"); var d = sim.Diplomacy; var w = sim.Nations[0].World; var me = w.SelfPower!; var t = P(sim, 1);
        sim.Coef.DistanceWarDecay = 1; w.Coef.DistanceWarDecay = 1;
        w.Latitude = 48.86; w.Longitude = 2.35; t.Nation!.Latitude = 48.86; t.Nation.Longitude = 2.35;
        t.Military = 0.04; SetPopulation(t.Nation, 2000);           // 抵抗 0.08
        me.LandSurplus = 0.1;
        Assert.True(w.CanInvade(t, out string why), why);
        t.Nation.Latitude = 39.9; t.Nation.Longitude = 116.4;        // 同じ陸の遠く
        Assert.False(d.IsSeaCrossing(me, t));
        Assert.True(d.Projection(me, t, sim.Coef) < 0.75, $"前提：遠い標的の投射 {d.Projection(me, t, sim.Coef)}");
        Assert.False(w.CanInvade(t, out why)); Assert.Equal(Closed, why);
    }

    [Fact]
    public void T13b_同盟国は攻めず_NaNは閉じ_プレイヤーとAIは同じ答え()
    {
        var (sim, me, t) = Pair(0.04, 2000); var w = sim.Nations[0].World;
        foreach (double ls in new[] { double.NaN, 0.079, 0.081 })
        {
            me.LandSurplus = ls;
            me.IsPlayer = false; bool ai = w.CanInvade(t, out string ra);
            me.IsPlayer = true; bool pl = w.CanInvade(t, out string rp);
            Assert.Equal(ls > 0.08, ai); Assert.Equal(ai, pl); Assert.Equal(ra, rp);
        }
        t.Military = double.NaN;                    // 右辺が NaN でも閉じる
        me.LandSurplus = 1e6;
        Assert.False(w.CanInvade(t, out string why)); Assert.Equal(Closed, why);
        t.Military = 0.04;
        Ally(sim.Diplomacy, me, t);
        Assert.False(w.CanInvade(t, out why)); Assert.Equal("同盟国", why);
    }

    [Fact]
    public void T13c_AIも投射の小さい標的を同じ門だけで選ぶ()
    {
        var sim = Board("フランス", "スウェーデン"); var d = sim.Diplomacy; var c = sim.Coef; var w = sim.Nations[0].World; var me = w.SelfPower!; var t = P(sim, 1);
        c.DistanceWarDecay = 20; w.Coef.DistanceWarDecay = 20;
        w.Latitude = 48.86; w.Longitude = 2.35; t.Nation!.Latitude = 39.9; t.Nation.Longitude = 116.4;
        double proj = d.Projection(me, t, c);
        Assert.True(proj > 0 && proj < 0.2, $"前提：投射 {proj}");
        foreach (var p in d.Powers) if (p != me && p != t) p.Military = 1e15;   // 他の標的は抵抗で閉じる
        t.Military = 0.04; me.Military = 1e6; me.LandSurplus = 1e6;
        Assert.True(w.CanInvade(t, out string why), why);
        Call(d, "TryAiSubjugate", me, c);
        Assert.True(d.Suzerain(t) == me || d.IsAtWar(me, t), "AI が投射の小さい標的を飛ばした");
    }

    [Fact]
    public void T14_予定はセーブの往復で残り国が消えると片づく()
    {
        var (sim, w, me, swe, tribe) = PlayerBoard();
        var aim = tribe.ColonyList[0];
        Assert.True(w.PlanInvade(tribe, aim));
        using var ms = new MemoryStream();
        SaveGame.Save(sim, ms); ms.Position = 0;
        var sim2 = SaveGame.Load(ms);
        var me2 = sim2.Nations[0].World.SelfPower!;
        Assert.True(me2.PendingInvade.HasValue, "予定がセーブに載っていない");
        var (target2, aim2, _) = me2.PendingInvade!.Value;
        Assert.Contains(sim2.Diplomacy.Powers, p => ReferenceEquals(p, target2));
        Assert.Equal(tribe.Name, target2.Name);
        Assert.Contains(target2.ColonyList, col => ReferenceEquals(col, aim2));
        Assert.Equal(aim.Name, aim2!.Name);
        sim.Diplomacy.RemovePower(swe, sim.Coef);
        Assert.True(me.PendingInvade.HasValue);    // 別の国が消えても残る
        sim.Diplomacy.RemovePower(tribe, sim.Coef);
        Assert.Null(me.PendingInvade);
    }

    /// <summary>宗主の居る国は、プレイヤーでも AI でも侵略できない（旧はプレイヤーだけ、宗主でない相手なら攻められた）。理由は〈従属中〉。</summary>
    [Fact]
    public void T14_従属国はプレイヤーでも侵略できず理由が出る()
    {
        var (sim, w, me, swe, tribe) = PlayerBoard(); var d = sim.Diplomacy;
        int colonies = tribe.ColonyList.Count;
        d.SetDependency(swe, me);
        Assert.Same(swe, d.Suzerain(me));
        foreach (bool player in new[] { true, false })
        {
            me.IsPlayer = player;
            Assert.False(w.CanInvade(tribe, out string why)); Assert.Equal("従属中", why);
            Assert.False(w.CanInvade(swe, out why)); Assert.Equal("従属中", why);   // 宗主を攻める場合も同じ理由
            if (player) Assert.True(w.PlanInvade(tribe));
            Call(d, "DiplomacyAI", sim.Coef);
            Assert.Null(me.PendingInvade);
            Assert.Equal(colonies, tribe.ColonyList.Count);
            Assert.False(d.IsAtWar(me, tribe) || d.IsAtWar(me, swe));
        }
        d.RemoveDependency(swe, me);   // 対照：独立すれば同じ盤で攻められる
        Assert.True(w.CanInvade(tribe, out string open), open);
    }
}
