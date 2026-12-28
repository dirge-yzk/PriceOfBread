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

    // 試験が自分で書く紙の式（形 A・OldLaborFactor 0.75・ChildWorkFactor 0.5）。(1849) 阿片の労働の削り h は消した（台帳 A079）。
    private static double Paper(Pop p, double part, double wf, double wc)
        => (p.AgeShare(15, 65, 0) + 0.75 * p.AgeShare(65, double.PositiveInfinity, 0))
           + (p.AgeShare(15, 65, 1) * part + 0.75 * p.AgeShare(65, double.PositiveInfinity, 1) * part) * wf
           + p.AgeShare(10, 15) * wc * p.ChildLaborRate.Value;

    private static int PopOf(Region r, int good) { foreach (var s in r.Producers) if (s.GoodId == good) return s.LaborPopIndex; return -1; }

    [Theory]
    [InlineData(ScenarioKind.France)]
    [InlineData(ScenarioKind.FullChain)]
    public void T1_開幕の月から能力は紙の働き手を標準の人口の基準で割った値(ScenarioKind kind)
    {
        // (2210) c340lb 旧 T1（層ごとの最初の月の値で割る＝開幕の月の能力は重みの値に依らない）を新しい規則へ書き換えた：割る数は世界の定数（手作業 HandBase・技師 EngineerBase）。
        var w = Sim(kind).World; var c = w.Coef;
        int hand = 0, engineer = 0;
        foreach (var r in w.Regions)
        {
            double num = 0, den = 0;   // 動力の割合 m は試験が前の月の産出から数える
            foreach (var s in r.Producers) if (s.GoodId == Catalog.LaborId && s.Output * s.LastInputFill > 0) { den += s.Output * s.LastInputFill; if (s.RecipeName is "蒸気機関" or "電動") num += s.Output * s.LastInputFill; }
            double m = den > 0 ? num / den : 0;
            var role = new byte[r.Pops.Count];
            EconomyStep.LaborRoles(r, role);   // 役割の切り方は T4 が見る
            EconomyStep.Run(r, c, 1.0, w.Bank, w);
            foreach (var s in r.Producers)
            {
                if (!(Catalog.IsLaborGood(s.GoodId)) || !(s.Capacity > 0)) continue;
                var p = r.Pops[s.LaborPopIndex]; int k = role[s.LaborPopIndex];
                double mm = (k & 1) != 0 ? m : 0;
                double want = (k & 3) != 0 ? Paper(p, 0.4, 0.6 + 0.4 * mm, 0.35 + 0.65 * mm) / HandBase : Paper(p, 0.4, 1.0, 0.5) / EngineerBase;
                double got = s.Capacity / s.HeadsLastMonth / s.Productivity;
                Assert.True(System.Math.Abs(got / want - 1.0) < 1e-6, $"{r.Name} {p.ClassName} {s.RecipeName}：{got} は {want} のはず");
                if ((k & 3) != 0) hand++; else engineer++;
            }
        }
        Assert.True(hand > 0 && (engineer > 0) == (kind == ScenarioKind.France), $"読んだ作り手の数：手作業 {hand}・技師 {engineer}");
        // (2255) 0 の 245：労働でない作り手（労働力を売らない工場・農場・鉱山）の能力は労働の重みに依らない。手の重みを旧（女 1・子 0.5）に置いた同じ盤と、同じ月の能力を作り手ごとに比べる（重みが掛かるのは労働財の作り手だけ）。
        var wOld = Sim(kind, oldWeights: true).World;
        int other = 0;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri]; var rOld = wOld.Regions[ri];
            EconomyStep.Run(rOld, wOld.Coef, 1.0, wOld.Bank, wOld);
            Assert.Equal(r.Producers.Count, rOld.Producers.Count);
            for (int k = 0; k < r.Producers.Count; k++)
            {
                var s = r.Producers[k]; var so = rOld.Producers[k];
                if (Catalog.IsLaborGood(s.GoodId) || !(s.Capacity > 0)) continue;
                other++;
                Assert.True(s.Capacity == so.Capacity, $"{r.Name} {s.RecipeName}：労働でない作り手の能力が重みで動いた {s.Capacity} と {so.Capacity}");
            }
        }
        Assert.True(other > 100, $"読んだ労働でない作り手が少ない {other}");
    }

    // 標準の人口・動力 0・子の労働 0 の働き手（手の数・11 層）。技師は大人の女 2%。Even＝手の重みに差が無い時の手作業の基準（T6 の対照の世界）。
    private const double HandBase = 0.3908573, EngineerBase = 0.59105482, EvenBase = 0.4412905;

    [Fact]
    public void T2_T3_重みの式は手で女06子035_m05で08と0675_m1で1()
    {
        var sim = Sim(ScenarioKind.France);
        var r = sim.World.Regions[0]; var c = sim.World.Coef;
        var p = r.Pops[PopOf(r, Catalog.LaborId)];
        p.ChildLaborRate = new Share(0.8);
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
        double part = LaborSupply.FemaleParticipation(rbb, b.World.Coef, 1.0);   // 充足率 1＝困窮の項 0＝構造の値
        // 工員：b＝[新(m)÷新の基準]÷[旧÷旧の基準]（基準はそれぞれの世界の重みで数えた標準の人口の働き手＝手の数）
        int wi = PopOf(rbb, Catalog.LaborId); var pw = rbb.Pops[wi]; var pwa = ra.Pops[wi];
        double expW = (Paper(pw, part, 0.6 + 0.4 * bestM, 0.35 + 0.65 * bestM) / HandBase) / (Paper(pwa, part, 1.0, 0.5) / EvenBase);
        double gotW = Cap(rbb, Catalog.LaborId) / Cap(ra, Catalog.LaborId);
        Assert.True(expW > 1.05, $"紙の b が 1 に近すぎる（{expW}）");
        Assert.InRange(gotW / expW, 0.98, 1.02);
        // 農民：手の重み（m を読まない）
        int fi = PopOf(rbb, Catalog.FarmLaborId); var pf = rbb.Pops[fi]; var pfa = ra.Pops[fi];
        double expF = (Paper(pf, part, 0.6, 0.35) / HandBase) / (Paper(pfa, part, 1.0, 0.5) / EvenBase);
        double expFm = (Paper(pf, part, 0.6 + 0.4 * bestM, 0.35 + 0.65 * bestM) / HandBase) / (Paper(pfa, part, 1.0, 0.5) / EvenBase);
        double gotF = Cap(rbb, Catalog.FarmLaborId) / Cap(ra, Catalog.FarmLaborId);
        Assert.True(System.Math.Abs(expFm / expF - 1.0) > 0.02, "農民に m を掛けた形と見分けられない");
        Assert.InRange(gotF / expF, 0.99, 1.01);
        // 技師：重みと動力を読まない式のまま＝能力は対照の世界と同じ。(2210) c340lb 2 つの世界は最初の月から手作業の能力が違う（割る数が世界の重みで決まる）ので、
        // 技師の人数（1.7e-10）と年齢の構成（4e-11）が割れる＝丁度の一致は世界を分けない LaborBaseTests.B2 の技師の行（1e-12）が受け持ち、ここは 1e-6 で見る。
        double gotE = Cap(rbb, Catalog.AdvLaborId) / Cap(ra, Catalog.AdvLaborId);
        Assert.InRange(gotE, 1.0 - 1e-6, 1.0 + 1e-6);
    }
}
