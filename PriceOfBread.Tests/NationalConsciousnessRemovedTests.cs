using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1193) c119nd 国民意識の物理の削除と信任帝政の床の分岐の削除（2 段目・1 段目は (1186) c118nc）。
/// 作者 2026-11-16「国民意識は…移民キャパシティとして設計されていますが、不要でも移民問題が経済的な利害から出るのであれば、廃止しても良いです」。
/// 盤面は試験の中で置く。事前登録 measurements/m1193_20261118_prereg_nd.txt。
/// 突然変異：床を国民意識の条件なしで戻す → T1 赤／分離の圧・戦時の徴兵の割合・暴力の政体の変化の後の政治意識を動かす → T2 赤（measurements/m1193_20261118/mut_*.txt）。</summary>
public class NationalConsciousnessRemovedTests
{
    // T1 の盤面：仏を 20 四半期走らせ、立憲君主・王冠あり・天命 0.8・正統性 0.05 にして Politics.Step を 1 回。
    private static World 床の盤面(double recent)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(11), new NullAgent());
        sim.Run(20);
        var w = sim.World;
        w.Coef.RegionalRevoltThreshold = 0;   // 一揆の鎮圧が正統性を削る経路を切る（床の検査を汚さない）
        w.Polity = Polity.ConstitutionalMonarchy;
        w.Crown = CrownForm.Absolutist;
        w.DynasticMandate = 0.8;
        w.Legitimacy = 0.05;
        w.DefeatShock = 0;
        w.RecentRegimeChanges = recent;
        w.Explain = new ExplainLedger();
        Politics.Step(w, w.Coef);
        return w;
    }

    [Fact]
    public void T1_信任帝政の床は消えた_秩序の床は効く()
    {
        var w = 床の盤面(1.0);   // 政変の記憶 1＝秩序の床 1−1/1＝0
        // 政体の名は CrownParliament.Step（床の後）で軸から付け直される＝床が読む時点の政体は盤面で置いた立憲君主。
        // 旧の床＝RedefinedMandateFloor 0.6 × 天命 0.8＝0.48（立憲君主×王冠×国民意識 0.5 以上×天命 0.6 以上のとき）。
        Assert.True(w.Legitimacy < 0.4, $"正統性 {w.Legitimacy:F4} が旧の信任帝政の床（約 0.48）へ引き上げられた");
        Assert.DoesNotContain(w.Explain!.Get("Legitimacy"), t => t.Reason.StartsWith("信任帝政"));
        var hi = 床の盤面(4.0);   // 対照：秩序の床 1−1/4＝0.75
        Assert.True(hi.Legitimacy >= 0.75 - 1e-12, $"秩序の床 0.75 に届いていない（{hi.Legitimacy:F4}）");
        Assert.Contains(hi.Explain!.Get("Legitimacy"), t => t.Reason.StartsWith("政変続きへの失望"));
    }

    // T2：重み 0 の読み手を消した後も、分離の圧・戦時の徴兵・暴力の政体の変化の後の値が、旧の木 93fc4a967（重み 0）と同じ。
    // 期待値の出所＝旧の木でこの盤面を実行した値（R 書式で写した）。
    private static double[] SecessionDominance()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var w = sim.World; var c = w.Coef;
        w.Tariff = 1.0; w.Legitimacy = 0.02;
        var targets = w.Regions.Where(x => x.Id != 0 && Politics.RegionCrowd(x) > 1).ToList();
        foreach (var q in w.Regions) foreach (var p in q.Pops) p.Militancy = 0;
        foreach (var r in targets)
        {
            r.Dominance = 0.5;
            foreach (var p in r.Pops) { p.Militancy = 1.0; p.CoreEthnicShare = new Share(0.0); }
        }
        Politics.CheckSecession(w, c, 0.0);
        return targets.Select(r => r.Dominance).ToArray();
    }

    // (1658) c197rc 盤面の直し（作者 2026-11-19 の改め・事前登録 measurements/m1658_20261206_prereg_rc.txt [19]）：旗 ConscriptTargetByEnvelope 1 で戦時の目標は器で押さえられ、
    //   開幕の直後（器 0）は徴兵が立たない。1 四半期を進めて器を立て、1 人の費用を下げて器が割合の項を押さえない盤面にした。
    //   期待値の出所＝この盤面で旗 ConscriptTargetByEnvelope 0（旧の規則の道＝旧の木 93fc4a967 と同じ徴兵の式）で実行した値（R 書式で写した）＝旗 1 の値がそれと同じこと。
    private static (double Before, double After) WartimeSoldiers()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789);
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        w.ConscriptionLaw = ConscriptionLaw.Selective;
        w.Mobilized = true;
        w.Coef.MilitaryEnvelopeShare = new Share(w.Coef.MilitaryEnvelopeShare.Value * 1e4);   // 器の割合を 1e4 倍＝1 人の費用を 1e-4 倍にした時と同じ席の数（装備の単価は触らない・(1933)）
        double before = w.ComputeSoldierSizeK();
        Military.Step(w, w.Coef, atWar: true);
        return (before, w.ComputeSoldierSizeK());
    }

    private static double[] AfterViolentChange()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(41), new NullAgent());
        var w = sim.World;
        w.Legitimacy = 0.4;
        foreach (var p in w.AllPops()) { p.Militancy = 0.2; p.Consciousness = 0.3; }
        Politics.ExecuteRegimeChange(w, w.Coef, Polity.Republic);
        double mil = 0, con = 0;
        foreach (var p in w.AllPops()) { mil += p.Militancy * p.Size; con += p.Consciousness * p.Size; }
        return [w.Legitimacy, mil, con, (double)(int)w.Polity];
    }

    private static string R(double[] xs) => string.Join(",", xs.Select(x => x.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void T2_分離の圧は旧の重み0の値と同じ()
    {
        var d = SecessionDominance();
        Assert.True(d.Length >= 2, $"前提が崩れた：大衆のいる非首都の州が {d.Length}");
        Assert.True(d.Count(x => x != 0.5) >= 1, "対照が崩れた：どの州の支配度も動かない＝盤面が分離の圧を感じない");
        Assert.True(R(d) == T2SecExpected, $"値 {R(d)}");
    }

    [Fact]
    public void T2_戦時の徴兵は旧の重み0の値と同じ()
    {
        var (before, s) = WartimeSoldiers();
        Assert.True(s > 0, $"前提が崩れた：兵の数 {s}");
        Assert.True(s > before * 1.0001, $"対照が崩れた：戦時の徴兵が立たない（{before}→{s}）＝盤面が徴兵の深さを読まない");
        Assert.True(R([s]) == T2SoldiersExpected, $"値 {R([s])}");
    }

    [Fact]
    public void T2_暴力の政体の変化の後は旧の重み0の値と同じ()
    {
        var v = AfterViolentChange();
        Assert.Equal((double)(int)Polity.Republic, v[3]);
        Assert.True(R(v) == T2RevExpected, $"値 {R(v)}");
    }

    // 期待値＝木 93fc4a967（基線 m1191・重み 0）でこの盤面を実行した値（2026-11-18・measurements/m1193_20261118/t2_gold.txt）。
    private const string T2SecExpected = "0.43653960212565335,0.4366673260827292,0.43681439167134006,0.4358806031177654";
    private const string T2SoldiersExpected = "212.0127717714787";   // (2008) c289mu 移民の機会から失業の率を外した軌道へ取り直し 212.01528151458427→212.0127717714787（★(764)・木 78c22366b のフルスイートの実測・軌道の値を写しただけの番人・事前登録 m2008 9. の予言に無かった＝結果の後の取り直しと名乗る・追記 15.）。前の注：(2001) c288sk ビールと蒸留酒を〈酒〉に畳んだ軌道へ取り直し 212.0651316344524→212.01528151458427（★(764)・木 6aca0ae82 のフルスイートの実測・盤面の経済が変わった分）。前の注：(1984) c285m2 闘争度の目標を喪失と飢えの 2 項にした軌道へ取り直し（★(764)・木 d7d1b5cf9 のフルスイートの実の値 212.0644150020103→212.0651316344524・相対 3e−6・軌道の値を写しただけの番人・事前登録 [7] の赤の候補に無かった＝結果の後の取り直しと名乗る・事前登録 m1984 追記 [12]）。前の注：(1944) c275ff 食の線 F の 2 回目の木（main c5bc8dde0〔pf の値段の因子の下の留めの削除〕＋c273ff の merge）の軌道へ取り直し（★(764)・木 2b31b304b のフルスイートの実の値 212.06441499990416→212.0644150020103・相対 1e−12 の桁）・(1935) c273ff 食の混ざりの軌道へ取り直し（★(764)・木 f3c6719f1 のフルスイートの実の値 211.65211988241066→212.06441499990416）・(1917) c269mt 肉の値段のデータ（加工肉と干物の基本の値段をパンの 2〜3 倍へ）の軌道へ取り直し（★(764)・木 d394c49b7 のフルスイートの実の値 212.02582194659934→211.65211988241066・軌道の値を写しただけの番人・事前登録の赤の候補に無かった＝結果の後の取り直しと名乗る・事前登録 m1917 追記 5）。前の注：(1881) c260tt 商船と鉄道の目標を潜在量の和へ替えた軌道へ取り直し（★(764)・木 df020d43f のフルスイートの実の値 212.01816380115508→212.02582194659934・軌道の値を写しただけの番人・結果の後の取り直しと名乗る）。前の注：(1873) c258dg 削除の束 γ の軌道へ取り直し（★(764)・木 422b47d0b のフルスイートの実の値・事前登録の追記 [12]）。旧の注： (1849) c252al 削除の束 α の軌道へ取り直し（★(764)・木 fa96012e7 のフルスイートの実の値・事前登録の追記 3）。旧の注：(1838) c249hl 主食の好む食の割合 λ を月の流れで決めた軌道へ取り直し（★(764)・木 c412fb135 のフルスイートの実測 212.4354221203701→212.01368848765938）。旧の注：(1826) c246rw 兵の給与の単価を人力の労働の売れた量×州の値段へ換えた軌道へ取り直し（★(764)・木 d47f9d999 のフルスイートの値・215.6221556910004→・事前登録 m1826 [8] の予言した赤）。旧の注：(1806) c240cr 昇格を持ち金の比で連続にした軌道へ取り直し（★(764)・木 83292904b のフルスイートの値・215.62215770388474→・事前登録 m1806 [16]）。旧の注：(1803) c239sw 保守の払いと大恐慌の廃棄を消し戦災を工場の席へ移した軌道へ取り直し（★(764)・木 1b52cbab1 のフルスイートの値・215.62021909887454→・事前登録 m1803 追記 3）。旧の注：(1793) c236sq 在庫の差を 1−√(在庫÷目標) にした軌道へ取り直し（★(764)・木 66f233282 のフルスイートの値・旧 "215.60379282765066"・事前登録 m1793 追記 4）。旧の注：(1789) c235el 送電網と電化インフラを消し火力の燃料を縮めた軌道へ取り直し（★(764)・木 3d5d81c10 のフルスイートの値・旧 "215.62112036181685"・事前登録の赤の候補に無かった＝結果の後の取り直しと名乗る・m1789 追記 §12）。旧の注：(1780) c232fx 食の 2 段の 2 回目の縛る値を両側の不動点にした軌道へ取り直し（★(764)・木 9d0d4188c のフルスイートの値・旧 "215.62112036181682"・事前登録の赤の候補に無かった＝結果の後の取り直しと名乗る・m1780 追記 3）。旧の注：(1769) c228fq 2 回目の縛りを払う単価の不動点にした軌道へ取り直し（★(764)・木 8df606a02 のフルスイートの値・旧 "215.62112036181813"）。旧の注：(1766) c227mw 最低賃金の床を人の単位にし職の空きを全ての労働力の作り手で数えた軌道へ取り直し（★(764)・事前登録 m1766 追記 2・旧 "215.62112036181736"）。旧の注：(1758) c225pw 労働力の頭数の配りの軌道へ取り直し（★(764)・事前登録 m1758 追記 3・旧 "215.80626959667387"）。旧の注：(1752) c224xp 外圧を消した軌道へ取り直し（旧 "215.80626960367135"）   // (1750) c223se 蒸気と電化の倍を消して仏 1 四半期の軌道が動いた＝写しの取り直し（★(764)・事前登録 m1750 追記 4 (d)・前の値 215.80623211278228）。旧の注：(1746) c222sa 犯罪の母体と協力度の式で仏 1 四半期の軌道が動いた＝写しの取り直し（★(764)・事前登録 m1746 追記 2・前の値 215.8062321128424）。 (1734) c218so 旗 StapleTwoTierSpread 1 で仏 1 四半期の軌道が動いた＝値の番人の写し（★(764)・事前登録 m1734 §0-7 と追記 3 の予言の内・前の値 215.28594740702744）。旧の注：(1723) c214fb 旗 StapleTwoTierStock 1 の直し（飢饉の月の留め・2 回目の欲しい量の上限）で仏 1 四半期の軌道が動いた＝値の番人の写し（★(764)・事前登録 m1723 §0-4 の予言 0〜1 本の内・前の値 215.28621779039958）。旧の注：(1718) c213fb 旗 StapleTwoTierStock 1 で 2 回目の主食の記しが変わり仏 1 四半期の軌道が動いた＝値の番人の写し（★(764)・事前登録 m1718 §0-4 の予言の内・旧 217.3821520963412）。旧の注：(1714) c211f2 旗 StapleTwoTier 1 で主食の買いが 2 段になり仏 1 四半期の軌道が動いた＝値の番人の写し（★(764)・旧 208.56357325145606）。旧の注：(1712) c210os 旗 OpeningStockCreditSolved 1 で首都の軍需の構築の置きが 1 か月分になり仏英 1 四半期の軌道が動いた＝値の番人の写し（★(764)・旧 208.56360584780404）。旧の注：(1668) c199rp 州の物価の乗数を消して仏英 1 四半期の軌道が動いた＝値の番人の写し（★(764)・旧 208.557449925863）
    private const string T2RevExpected = "0.4,6099.290000000001,9148.935000000001,4";
}
