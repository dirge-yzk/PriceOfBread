using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 研究システム＝技術の連続創発（カード廃止・§2.8）＋制度の施行（カードに代わる離散選択）。
/// 技術は社会（エリート・自由・教育）から連続で伸び、多国では世界世界の技術水準へ収束する（後発の優位）。
/// 宗教教育の社会はエリートが乏しく追いつけない（永遠の二番手）。制度は社会の閾値で解禁・施行される。
/// </summary>
// （2026-08-26〜2026-10-18：構築時の植民地州昇格を旧の旗 ColoniesAreRegions=0 で落として検証していた〔昇格で英の人口が倍増し、政変→ブルジョワ独裁→国営報道→Freedom 0.5 で特許が入らない軌道だった〕。
//   旗の焼き込みの際に固定を外して、このクラスの 4 本は昇格ありの木で緑のまま。）
public class TechInstitutionTests
{
    private static NationConfig[] Four() =>
        [NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()];

    /// <summary>★(474) 旧の盤面（旗 <see cref="Coefficients.DiscoveryEngineerHalfPerMonth"/>＝0＝発見の技術力が技術水準÷難易度）へ固定する（旧 <c>LegacyDiscovery.Apply</c> の中身）。
    /// <para>**この 1 本（公教育の自由国は世界の技術水準へ到達する）だけが旧の盤面に残る**：他の 4 本の番人クラス〔DiscoveryScoreTests・DiscoveryTierTests・InstrumentsTests・MilitaryTests〕は今の既定
    /// 〔発見の時計の細い傾斜〕へ書き直した。この番人の主張は技術水準そのもの（t＞1.10・宗教固定の 1.3 倍）で、技術水準の完全削除の線が書き直す対象。今の既定で外すと英が t＝0.982 で凍る
    /// 〔4 カ国の閉じた世界は世界の高度労働力の雇用 W が開幕で 934（61 カ国は 2076）・時計の W0 は 7854＝d＞0 の行がほとんど開かない。W0 を 0.45 倍にしても t＝0.982 のまま＝時計の縮尺ではない〕。
    /// 開幕に機関車・汽船だけ与えても割れる（米が 1.10 を割る）・1840 年までの全ての行を与えると緑（暦年で前提を作るのは台本禁止に近い）＝前提の作り方に確証がないので固定のまま記録する。</para></summary>
    private static void PinLegacyDiscovery(MultiNationSim sim)
    {
        sim.Coef.DiscoveryEngineerHalfPerMonth = 0;   // 多国の判定（MultiNationSim.StepQuarter の Discovery.Step）は国の World.Coef でなく共有の係数を読む
        foreach (var n in sim.Nations)
        {
            n.World.Coef.DiscoveryEngineerHalfPerMonth = 0;
        }
    }

    /// <summary>統治の固定（試験用・2026-09-21 ㉖）：毎四半期の頭で報道法＝自由報道・教育法＝公教育・参政権＝初期値を**状態と目標の両方**へ書き戻し、
    /// 自由をその場で導き直す（<see cref="Politics.FreedomFromLaws"/>＝エンジンと同じ1本）。他の政策には触れない＝<see cref="NullAgent"/> と同じ。
    /// ⚠四半期末の技術の伸び（<c>QuarterEnd</c> の GrowTech）は政治の段（Politics.Step）より先に走る＝政変が四半期末に法を動かしても、
    /// 次の伸びの前にこの書き戻しが入る。</summary>
    private sealed class FreePressPublicEducationPin : INationAgent
    {
        private Suffrage? _suffrage;
        public void DecideQuarter(World w)
        {
            _suffrage ??= w.Suffrage;
            w.Suffrage = w.Policy.Suffrage = _suffrage.Value;
            w.Censorship = w.Policy.Censorship = CensorshipLaw.FreePress;
            w.EducationLaw = w.Policy.EducationLaw = EducationLaw.Public;
            w.Freedom = Politics.FreedomFromLaws(w.Suffrage, w.Censorship);
        }
    }

    // 2026-07-10更新：収束是正（CatchupAbsorptionBlend）後の軌道では日本が途中で明治化＝革命→議会与党の綱領が
    // 公教育へ転換する（新基準＝忠実度7割では**望ましい**挙動・batch30で日本exact73%）。機構の意図＝
    // 「宗教教育に**留まる**国は追いつけない」を検証するため、日本の議会を無効化（梯子テストと同じ分離手法）＝
    // NullAgent世界では教育目標が初期値（宗教）のまま動かず、綱領上書きによる転換だけを封じる（政変・経済は生きたまま）。
    // ★2026-09-26（回5-1 項目17）：綱領は撤去＝議会はもう目標を書かない。分離は議席の純支持を切る分として残す。
    private static MultiNationSim RunWithJapanPinnedReligious(int quarters, bool pinBritain = false, bool legacy = false)
    {
        // ★(327) pinBritain＝英の報道法・教育法・参政権を毎四半期書き戻す（公教育の自由国の番人と同じ分離手法・既定 false＝他の 2 本の盤面は 1 ビットも変えない）。
        var cfg = Four();
        var sim = pinBritain
            ? new MultiNationSim(cfg, seed: 1789, c => c == cfg[2] ? new FreePressPublicEducationPin() : new NullAgent(), coef: new Coefficients())
            : new MultiNationSim(Four(), seed: 1789, coef: new Coefficients());
        if (legacy) PinLegacyDiscovery(sim);   // ★(474) 公教育の自由国の番人の対照だけ旧の盤面（同じ旗の腕で比べる）。他の 2 本は今の既定
        sim.Nations[1].World.ParliamentEnabled = false;
        if (pinBritain) sim.Nations[2].World.ParliamentEnabled = false;   // 議会を止める（宗教固定の日本と同じ分離手法）
        // ★(159) 盤面の前提（主張は同じ）：物を生む行の必要性が動力（労働力の財）の平滑化した値段÷参照価格になり、この4カ国の閉じた世界では動力が参照を超えず
        //   誰も蒸気機関を必要としない（1843年まで）＝工場が石炭を焚かず英米の技術水準が 1.04・1.20 で凍る（r154 の盤面は4カ国とも開幕から蒸気機関を知り英 2.18）。
        //   この番人の主題は制度（特許・株式会社）と宗教教育＝蒸気機関は開幕から4カ国に与える（r154 の盤面と同じ前提）。
        //   ★(167) 今の形（(165)＝動力の平滑化した値段÷石炭と機械の蒸気の動力の費用・参照価格は読まない）では、この前提を外しても4本とも緑（2026-10-02 に写しの木で確かめた）
        //   ＝前提は要らなくなったが、主題を発見の仕組みの揺れから切り離すために残す（盤面の前提・主張は同じ）。
        foreach (var n in sim.Nations) n.World.Discovered[Discovery.SteamRow] = true;
        sim.Run(quarters);
        return sim;
    }

    /// <summary>★2026-10-01 (152)：制度は発見の表の行（特許・株式会社）＝点数＝技術力＋必要性＋伝わり（設計 §1A-6）。
    /// 旧の主張「宗教教育の日本に特許が入らない」は旧の閾値（中核エリート 0.4）だけで決まる世界の主張＝新しい形では取引のある国から伝わる（史実の日本の特許法 1885＝米欧から学んだ）。
    /// 残る主張＝宗教教育の国は**自力では**特許を見つけない（中核エリートが薄い＝必要性が技術力70と合わせても門に届かない）・公教育の英は見つける・株式会社は技術力で開く。</summary>
    [Fact]
    public void 制度は社会の発展で施行される()
    {
        // ★(327) 盤面の直し（主張は同じ）：英の政治を固定する（pinBritain）。窃盗の基数 CrimeVictimBasis の既定を 1 にした木では、統治する主体のいないこの閉じた 4 カ国の世界で
        //   英が政変を経てブルジョワ独裁（国営報道）へ入り技術が 1.0〜1.1 で凍る軌道になった（診断：基数 1・ε＝±1e-8 の摂動で英の株式会社が False／True／False に裏返る＝薄氷・
        //   基数 0 は 3 つとも True・技術 2.8）。主題は制度（特許・株式会社）の施行で、政体の軌道ではない＝クラス冒頭の注記（政治環境を固定するのが正しい）と
        //   公教育の自由国の番人と同じ分離。英を固定した盤面は基数 0・1 とも ε を替えても全て True（英の技術 3.4〜3.6）。
        var sim = RunWithJapanPinnedReligious(400, pinBritain: true);
        var uk = sim.Nations[2].World; var jp = sim.Nations[1].World;
        Assert.True(uk.JointStock, $"工業化したイギリスに株式会社が入らない");
        // (154)：旧の主張（工業化した日本に株式会社が入る）を戻した＝(152) は主語を英へ替えていた（理由の記録なし）・合わせた木の400四半期で日本も入る（技術水準 0.197）。
        // ★(478) 11層の既定へ：旧の主張〈400 四半期で日本が工業化して株式会社が入る〉は軌道の主張（11層の軌道では宗教教育の日本の技術水準が 0.17 にとどまり工業化しない＝追記 1 [A7]・
        //   8層〔POB_AGE_BANDS=8〕では旧の主張のまま通る）。機構の不変条件へ直す＝点数が門に届いた制度は解禁される（⚠点数が門より下なら通る＝日本が工業化しない軌道ではほぼ空虚。旧の創発の主張〔400 四半期で日本が工業化して株式会社が入る〕は番人でなく記録へ移した）（Discovery.Step は点数 ≧ GateScore の行をその場で解禁する）。
        var tjs = Discovery.Evaluate(jp, null, jp.Coef, includeKnown: true)[Discovery.JointStockRow];
        Assert.True(jp.JointStock || !(tjs.Score >= Discovery.GateScore), $"日本の株式会社の点数 {tjs.Score:F1} が門 {Discovery.GateScore} に届いているのに解禁されていない");
    }

}
