using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1037) 線 c98lw：旗 <see cref="Coefficients.LaborWeightsByPower"/>（労働力の重み＝手作業は女 0.6・子 0.35、機械の操作は差なし）の器の番人。
/// 事前登録 measurements/m1037_20261111_prereg_lw.txt の [4] T1〜T6。期待は紙の値（試験が自分で書いた式と数）で置く＝エンジンの補助の関数で期待を作らない。</summary>
public class LaborWeightTests
{
    private static Simulation Sim(ScenarioKind kind, bool oldWeights = false, double femaleNeed = -1)
    {
        var c = new Coefficients();
        if (oldWeights) { c.FemaleHandLaborWeight = 1.0; c.ChildHandLaborWeight = 0.5; }   // (1521) 対照の世界＝手の重みを旧の式の値（女 1・子 0.5＝ChildWorkFactor）に置く。動力の割合 m が 0 の間は旧の式と同じ値
        if (femaleNeed >= 0) c.FemaleNeedWeight = femaleNeed;
        return new Simulation(new Scenario { Seed = 1, Kind = kind, Coef = c }, new NullAgent());
    }

    private static void Days(Simulation s, int n) { for (int d = 0; d < n; d++) s.StepDay(); }

    // 試験が自分で書く紙の式（形 A・OldLaborFactor 0.75・ChildWorkFactor 0.5）。h＝Habit の係数（フランスは 1）。
    private static double Paper(Pop p, double part, double wf, double wc, double h = 1.0)
        => (p.AgeShare(15, 65, 0) + 0.75 * p.AgeShare(65, double.PositiveInfinity, 0)) * h
           + (p.AgeShare(15, 65, 1) * part + 0.75 * p.AgeShare(65, double.PositiveInfinity, 1) * part) * wf * h
           + p.AgeShare(10, 15) * wc * p.ChildLaborRate.Value;

    private static int PopOf(Region r, int good) { foreach (var s in r.Producers) if (s.GoodId == good) return s.LaborPopIndex; return -1; }

    [Theory]
    [InlineData(ScenarioKind.France)]
    [InlineData(ScenarioKind.FullChain)]
    public void T1_開幕の月は旗0と旗1で全ての生産者の能力が一致する(ScenarioKind kind)
    {
        var a = Sim(kind, oldWeights: true); var b = Sim(kind);   // (1521) 旗は焼き込んだ＝対照は手の重みを旧の式の値に置いた世界（開幕の月の能力は重みの値に依らない＝InitialWork で割る）
        Days(a, 30); Days(b, 30);
        for (int ri = 0; ri < a.World.Regions.Count; ri++)
        {
            var ra = a.World.Regions[ri]; var rb = b.World.Regions[ri];
            int checkedLabor = 0;
            foreach (var p in rb.Pops) if (p.InitialWork >= 0) checkedLabor++;
            Assert.True(checkedLabor > 0, "1 か月目の労働の塊が回っていない（InitialWork が捕えられていない）");
            for (int i = 0; i < ra.Producers.Count; i++)
                Assert.Equal(ra.Producers[i].Capacity, rb.Producers[i].Capacity);
        }
    }

    [Fact]
    public void T2_T3_重みの式は手で女06子035_m05で08と0675_m1で1()
    {
        var sim = Sim(ScenarioKind.France);
        var r = sim.World.Regions[0]; var c = sim.World.Coef;
        var p = r.Pops[PopOf(r, Catalog.LaborId)];
        p.ChildLaborRate = new Share(0.8);
        double h = Habit.LaborFactor(c, r);
        Assert.Equal(1.0, h);   // フランスはアヘンの習慣が無い＝紙の式の h＝1
        foreach (var (m, wf, wc) in new[] { (0.0, 0.6, 0.35), (0.5, 0.8, 0.675), (1.0, 1.0, 1.0) })
        {
            double got = EconomyStep.WeightedWork(p, r, c, 0.4, m);
            Assert.Equal(Paper(p, 0.4, wf, wc), got, 12);
        }
        // 女の項だけ・子の項だけを取り出して、それぞれの重みが動くことを別に見る（M5・M6 の番人）
        double kids = p.AgeShare(10, 15) * 0.8;
        double d1 = EconomyStep.WeightedWork(p, r, c, 0.0, 1.0) - EconomyStep.WeightedWork(p, r, c, 0.0, 0.0);   // 参加 0＝女の項なし＝子の項の差だけ
        Assert.Equal(kids * (1.0 - 0.35), d1, 12);
        p.ChildLaborRate = new Share(0.0);
        double fem = (p.AgeShare(15, 65, 1) + 0.75 * p.AgeShare(65, double.PositiveInfinity, 1)) * 0.5;
        double d2 = EconomyStep.WeightedWork(p, r, c, 0.5, 1.0) - EconomyStep.WeightedWork(p, r, c, 0.5, 0.0);   // 児童労働 0＝子の項なし＝女の項の差だけ
        Assert.Equal(fem * (1.0 - 0.6), d2, 12);
    }

    [Fact]
    public void T4_役割は売る労働の財で切る_フランスと簡易世界()
    {
        var fr = Sim(ScenarioKind.France).World.Regions[0];
        var role = new byte[fr.Pops.Count];
        EconomyStep.LaborRoles(fr, role);
        for (int i = 0; i < fr.Pops.Count; i++)
        {
            int cls = fr.Pops[i].ClassId;
            if (cls == PopClass.Worker) Assert.Equal(1, role[i] & 3);
            if (cls == PopClass.Peasant) Assert.Equal(2, (int)role[i]);
            if (cls == PopClass.Engineer) Assert.Equal(4, (int)role[i]);
        }
        var fc = Sim(ScenarioKind.FullChain).World.Regions[0];
        var role2 = new byte[fc.Pops.Count];
        EconomyStep.LaborRoles(fc, role2);
        Assert.Equal(1 | 4, (int)role2[1]);   // 工員＝労働力と高度労働力の両方（労働力の側の式で 1 つの work）
        Assert.Equal(2, (int)role2[0]);       // 一次労働者＝農業労働力だけ
    }

    [Fact]
    public void T5_動力の割合は労働力の産出のうち蒸気機関と電動のレシピの割合_分母0とNaNは0()
    {
        // (1750) c223se 旧 T5（工場の電化率と蒸気率で重みを付けた労働の需要÷労働の総需要）を新しい規則へ書き換えた：
        // m＝州の労働力（LaborId）の産出のうち並存レシピ（蒸気機関・電動）の産出の割合。性質（0〜1・分母 0 と NaN は 0）は残す。
        var sim = Sim(ScenarioKind.France);
        var r = sim.World.Regions[0];
        Producer? human = null, steam = null, elec = null, ox = null, mill = null;
        foreach (var s in r.Producers)
        {
            if (s.GoodId != Catalog.LaborId) continue;
            s.Output = 0;
            if (s.RecipeName == "蒸気機関") steam = s; else if (s.RecipeName == "電動") elec = s; else if (s.RecipeName.Length == 0) human = s; else if (s.RecipeName == "畜力") ox = s; else if (s.RecipeName == "水車") mill = s;
        }
        Assert.True(human is not null && steam is not null && elec is not null && ox is not null && mill is not null, "盤面の前提：人力・蒸気機関・電動・畜力・水車のレシピがある");
        human!.Output = 6; steam!.Output = 3; elec!.Output = 1; ox!.Output = 2; mill!.Output = 1;
        Assert.Equal(4.0 / 13.0, EconomyStep.PowerShare(r), 12);   // (3＋1)÷(6＋3＋1＋2＋1)＝畜力と水車は分母にだけ入る
        steam.Output = double.NaN;   // 産出が NaN の生産者は数えない＝1÷(6＋1＋2＋1)
        Assert.Equal(1.0 / 10.0, EconomyStep.PowerShare(r), 12);
        human.Output = 0; steam.Output = 0; elec.Output = 0; ox.Output = 0; mill.Output = 0;
        Assert.Equal(0.0, EconomyStep.PowerShare(r));
        elec.Output = -5;   // 負の産出も数えない
        Assert.Equal(0.0, EconomyStep.PowerShare(r));
    }

    [Fact]
    public void T7_労働力の市場が無い小さな世界でも旗1が回り_動力の割合は0()
    {
        var sim = Sim(ScenarioKind.RegionalFamine);
        var r = sim.World.Regions[0];
        Assert.True(Catalog.LaborId >= r.Markets.Length, "前提：この世界には労働力の市場が無い");
        Assert.Equal(0.0, EconomyStep.PowerShare(r));
        var ex = Record.Exception(() => sim.Run(4));
        Assert.Null(ex);
    }

    [Fact]
    public void T6_2か月目に動力を入れると工員だけが紙のbで伸び_農民は手のまま_技師は旧のまま()
    {
        var a = Sim(ScenarioKind.France, oldWeights: true, femaleNeed: 0); var b = Sim(ScenarioKind.France, femaleNeed: 0);   // (1521) a＝手の重みが旧の式の値で、動力を入れない世界（m＝0＝旧の旗 0 の世界の式と同じ値）
        Days(a, 30); Days(b, 30);
        // 動力を b の世界にだけ入れる（(1750) c223se 蒸気機関のレシピの前の月の産出を、労働力の他のレシピの産出の和に置く・(1521) a は動力なしのまま＝m 0）。
        // 試験が自分で m を数える（前の月の労働力の産出のうち蒸気機関・電動の割合）
        int best = -1; double bestM = -1;
        for (int ri = 0; ri < b.World.Regions.Count; ri++)
        {
            var rb = b.World.Regions[ri];
            Producer? steam = null; double other = 0;
            foreach (var s in rb.Producers)
            {
                if (s.GoodId != Catalog.LaborId) continue;
                if (s.RecipeName == "蒸気機関") steam = s; else if (s.RecipeName != "電動" && s.Output > 0) other += s.Output;
            }
            if (steam is null || !(other > 0)) continue;
            steam.Output = other;
            double num = 0, den = 0;
            foreach (var s in rb.Producers)
            {
                if (s.GoodId != Catalog.LaborId || !(s.Output > 0)) continue;
                den += s.Output;
                if (s.RecipeName == "蒸気機関" || s.RecipeName == "電動") num += s.Output;
            }
            double m = den > 0 ? num / den : 0;
            if (m > bestM) { bestM = m; best = ri; }
        }
        Assert.True(bestM > 0.3, $"動力を入れた州の m が小さすぎて試験が見分けられない（{bestM}）");
        Days(a, 30); Days(b, 30);
        var ra = a.World.Regions[best]; var rbb = b.World.Regions[best];
        double Cap(Region r, int good) { foreach (var s in r.Producers) if (s.GoodId == good && s.Capacity > 0) return s.Capacity; return double.NaN; }
        Assert.Equal(0.0, EconomyStep.PowerShare(ra));   // (1521) 対照の前提：a の州は動力の割合 0＝手の重み（女 1・子 0.5）がそのまま効く
        double part = rbb.FemaleParticipation;
        // 工員：b＝[新(m)÷新の基準]÷[旧÷旧の基準]（基準はそれぞれの世界の Pop.InitialWork）
        int wi = PopOf(rbb, Catalog.LaborId); var pw = rbb.Pops[wi]; var pwa = ra.Pops[wi];
        double expW = (Paper(pw, part, 0.6 + 0.4 * bestM, 0.35 + 0.65 * bestM) / pw.InitialWork) / (Paper(pwa, part, 1.0, 0.5) / pwa.InitialWork);
        double gotW = Cap(rbb, Catalog.LaborId) / Cap(ra, Catalog.LaborId);
        Assert.True(expW > 1.05, $"紙の b が 1 に近すぎる（{expW}）");
        Assert.InRange(gotW / expW, 0.98, 1.02);
        // 農民：手の重み（m を読まない）
        int fi = PopOf(rbb, Catalog.FarmLaborId); var pf = rbb.Pops[fi]; var pfa = ra.Pops[fi];
        double expF = (Paper(pf, part, 0.6, 0.35) / pf.InitialWork) / (Paper(pfa, part, 1.0, 0.5) / pfa.InitialWork);
        double expFm = (Paper(pf, part, 0.6 + 0.4 * bestM, 0.35 + 0.65 * bestM) / pf.InitialWork) / (Paper(pfa, part, 1.0, 0.5) / pfa.InitialWork);
        double gotF = Cap(rbb, Catalog.FarmLaborId) / Cap(ra, Catalog.FarmLaborId);
        Assert.True(System.Math.Abs(expFm / expF - 1.0) > 0.02, "農民に m を掛けた形と見分けられない");
        Assert.InRange(gotF / expF, 0.99, 1.01);
        // 技師：役割 0＝重みを読まない式のまま＝能力は対照の世界と同じ
        double gotE = Cap(rbb, Catalog.AdvLaborId) / Cap(ra, Catalog.AdvLaborId);
        Assert.Equal(1.0, gotE, 12);
    }
}
