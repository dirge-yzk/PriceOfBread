using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(393) 軍の力の入口の作り直しの番人（旗 <c>HoldSplitBySoldierIdeology</c> は採用で焼き込んだ）。事前登録 measurements/mc_20261018_prereg.txt。
/// 形＝①軍政の支持への足し算 CoupSupport を行わない ②引力点が決まった後、保持力 κ を兵士 POP だけの思想で守る側 κ×a と挑戦の側 κ×(1−a) に分ける（a＝1−d・d＝思想ごとに〈引力点を現政体より好む分〉の正の部を質量で足し親和の範囲 3 で割った離反の割合）
/// ③MeasureMobilization は兵士の規模×意識を動員に足さない。期待値は数値と政体のリテラルで書く（本体の関数から作らない・思想座標からの手計算は事前登録 [11](3)）。
/// 突然変異（足し算を残す／離反の向きを逆にする／分けを挑戦へ足さない／守る側を縮めない／兵士でない POP も集計する／兵士を動員から外さない／母数から兵を外す／負の差を 0 にしない／比の形へ戻す／集計の差で取る／範囲で割らない）で赤になることを確かめた（実装ログ (393)）。</summary>
public class SoldierHoldSplitTests
{
    private const int Trad = 0, Nat = 4;   // 思想の添字：0 伝統・4 ナショ

    /// <summary>仏 1789 の盤面。全 POP を一つの思想に、兵士 POP だけ別の思想に揃える（IdeologyShares は Politics.Step が毎四半期書き直す＝Step を通さず Transition を直接叩く）。</summary>
    private static World Board(int civilIdeology, int soldierIdeology, double slope = 4.0)
    {
        var w = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()).World;
        w.Coef.IdeologyAffinitySlope = slope;
        w.Coef.BourgeoisCoupWeight = 0;
        foreach (var p in w.AllPops())
        {
            p.Consciousness = 0.5; p.Militancy = 0.3;
            System.Array.Clear(p.IdeologyShares);
            p.IdeologyShares[p.IsSoldier ? soldierIdeology : civilIdeology] = 1.0;
        }
        return w;
    }

    private static double A(World w, Polity cur, Polity att)
        => Politics.SoldierHoldShare(w, w.Coef, Ideologies.BasePolityCoord(cur), att, out _, out _, out _);

    [Fact]
    public void 兵の保持率aは1マイナス離反の割合で思想ごとに引力点を好む分の正の部を範囲3で割る()
    {
        // 傾き 2.0・兵士は全員ナショ・現政体 立憲君主制・引力点 軍事独裁：親和＝2−2.0×距離（座標から手計算：立憲まで √0.605＝0.44437・軍政まで √0.185＝1.13977）
        //   d＝(1.13977−0.44437)/(2−(−1))＝0.23180 → a＝0.76820
        var w = Board(Nat, Nat, slope: 2.0);
        Assert.Equal(0.76820, A(w, Polity.ConstitutionalMonarchy, Polity.MilitaryDictatorship), 5);
        // 傾き 4.0：ナショ兵の現政体（絶対君主制）への親和は 2−4×0.971＜−1 で床 −1・軍政へは 2−4×0.430＝0.27953 → d＝1.27953/3＝0.42651 → a＝0.57349
        w = Board(Nat, Nat);
        Assert.Equal(0.57349, A(w, Polity.Absolutist, Polity.MilitaryDictatorship), 5);
    }

    [Fact]
    public void 兵が現政体を好むか無関心ならaは1で旧の保持力のまま()
    {
        var w = Board(Nat, Nat);
        // 向きを逆にする：現政体が軍政・引力点が絶対君主制 → 兵は現政体を好む（差が負）→ d＝0 → a＝1
        Assert.Equal(1.0, A(w, Polity.MilitaryDictatorship, Polity.Absolutist));
        // 無関心：現政体と引力点が同じ座標なら親和の差は 0 → a＝1（比の形なら ½ になって門の高さが 0 になる所）
        Assert.Equal(1.0, A(w, Polity.Absolutist, Polity.Absolutist));
        // 傾き 2.0・兵士が全員伝統（絶対君主制に最も近い）：引力点が軍政でも兵は現政体を好む → a＝1
        w = Board(Nat, Trad, slope: 2.0);
        Assert.Equal(1.0, A(w, Polity.Absolutist, Polity.MilitaryDictatorship));
    }

    [Fact]
    public void 兵士の思想が読めないときは離反0でa1()
    {
        var w = Board(Nat, Nat);
        foreach (var p in w.AllPops()) if (p.IsSoldier) p.Consciousness = 0;   // 重み＝人数×意識 が 0＝集計は全て 0
        double a = Politics.SoldierHoldShare(w, w.Coef, Ideologies.BasePolityCoord(Polity.Absolutist), Polity.MilitaryDictatorship, out _, out _, out double wsum);
        Assert.Equal(0.0, wsum);
        Assert.Equal(1.0, a);
        // 兵士 POP がまったく無い盤面
        foreach (var p in w.AllPops()) if (p.IsSoldier) p.Size = 0;
        Assert.Equal(1.0, A(w, Polity.Absolutist, Polity.MilitaryDictatorship));
    }

    [Fact]
    public void 割れた軍は集計で相殺されず離反した分だけ守る側が縮む()
    {
        // 傾き 2.0・兵士は伝統とナショが半々・現政体 絶対君主制・引力点 軍政：伝統は現政体を好む（差が負＝0）・ナショは引力点を好む（1.13977−0.05835）
        //   d＝0.5×1.08142/3＝0.18024 → a＝0.81976（集計の支持は現政体 0.9174 ＞ 軍政 0.7544 なので、集計の差で取る形なら離反は 0 になる）
        var w = Board(Nat, Trad, slope: 2.0);
        foreach (var p in w.AllPops()) if (p.IsSoldier) { p.IdeologyShares[Trad] = 0.5; p.IdeologyShares[Nat] = 0.5; }
        Assert.Equal(0.81976, A(w, Polity.Absolutist, Polity.MilitaryDictatorship), 5);
    }

    [Fact]
    public void aは兵士POPだけを読み兵士でないPOPの思想では動かない()
    {
        var w1 = Board(Trad, Nat, slope: 2.0);
        var w2 = Board(Nat, Nat, slope: 2.0);   // 民間人の思想だけが違う
        Assert.Equal(A(w1, Polity.ConstitutionalMonarchy, Polity.MilitaryDictatorship), A(w2, Polity.ConstitutionalMonarchy, Polity.MilitaryDictatorship));
        Assert.Equal(0.76820, A(w1, Polity.ConstitutionalMonarchy, Polity.MilitaryDictatorship), 5);
    }

    /// <summary>国民の集計＝ナショ（引力点＝軍政）の盤面で、動員 100・保持力 1000 を直接渡して門 2 を叩く。</summary>
    private static Polity AfterTransition(int soldierIdeology, double challengeRadical = 100, double coerce = 1000)
    {
        var w = Board(Nat, soldierIdeology);
        Assert.Equal(Polity.Absolutist, w.Polity);
        Politics.Transition(w, w.Coef, 0.0, challengeRadical, coerce, eroding: false);
        return w.Polity;
    }

    [Fact]
    public void 兵が引力点側へ回ると門2の高さが下がる()
    {
        // 傾き 4.0・兵は全員ナショ（引力点＝軍政側）：a＝0.57349 → 守る側 κ×a＝573.49・挑戦 動員＋κ×(1−a)＝動員＋426.51 → 門 2 は 動員 ＞ κ×(2a−1)＝146.98 のとき開く（κ＝1000）
        Assert.Equal(Polity.Absolutist, AfterTransition(Nat, challengeRadical: 100));            // 100 ＜ 146.98 は止まる
        Assert.Equal(Polity.MilitaryDictatorship, AfterTransition(Nat, challengeRadical: 200));   // 200 ＞ 146.98。分けない門（κ＝1000）なら 200 ＜ 1000 で止まる
    }

    /// <summary>今の政体の支持が負（傾き 4.0・国民は全員ナショ＝絶対君主制への親和は床 −1）で、引力点の軍政は 0.27953＝差 1.27953。実績 0 では差が慣性 1.4 に届かない。
    /// 今の政体の実績が良い（＋1）と支持は −0.7（差 0.98）で倒れず、悪い（−1）と −1.3（差 1.58）で倒れる。</summary>
    [Fact]
    public void 支持が負の政体でも実績が良いほど支持が上がる()
    {
        Polity Run(double record)
        {
            var w = Board(Nat, Nat);
            Assert.Equal(0.3, w.Coef.RegimeTrackRecordWeight);
            Array.Clear(w.RegimeTrackRecord);
            w.RegimeTrackRecord[CrownParliament.RegimeFamily(Polity.Absolutist)] = record;
            w.Legitimacy = 1.0; w.Coef.PolityInertia = 1.4;
            Politics.Transition(w, w.Coef, 0.0, 5000.0, 1000.0, eroding: false);   // 動員は保持力の 5 倍＝力の門は開いている
            return w.Polity;
        }
        Assert.Equal(Polity.Absolutist, Run(0));
        Assert.Equal(Polity.Absolutist, Run(1));
        Assert.Equal(Polity.MilitaryDictatorship, Run(-1));
    }

    [Fact]
    public void 兵が今の政体を支えるなら旧の門2と同じ判定で国は倒れない()
    {
        // 兵は全員伝統（絶対君主制側）：a＝1 → 守る側 κ×1・挑戦 100＋0 ＜ 1000 → 変化なし
        Assert.Equal(Polity.Absolutist, AfterTransition(Trad));
        // 動員が保持力を超えれば旧と同じく倒れる（分けは a＝1 で恒等）
        Assert.Equal(Polity.MilitaryDictatorship, AfterTransition(Trad, challengeRadical: 1500));
    }

    [Fact]
    public void 割れた軍の門2は離反の割合だけ下がる()
    {
        // 傾き 2.0・兵士の思想は伝統とナショが半々・現政体 絶対君主制・引力点 軍政：a＝0.81976（上の番人）→ 門 2 は 動員 ＞ κ×(2a−1)＝639.5 のとき開く（保持力 κ＝1000）
        Polity Run(double mobilization)
        {
            var w = Board(Nat, Trad, slope: 2.0);
            foreach (var p in w.AllPops()) if (p.IsSoldier) { p.IdeologyShares[Trad] = 0.5; p.IdeologyShares[Nat] = 0.5; }
            Politics.Transition(w, w.Coef, 0.0, mobilization, 1000.0, eroding: false);
            return w.Polity;
        }
        Assert.Equal(Polity.MilitaryDictatorship, Run(800));   // 800 ＞ 639.5（分けた門）。分けない門（κ＝1000）なら 800 ＜ 1000 で止まる
        Assert.Equal(Polity.Absolutist, Run(500));             // 500 ＜ 639.5 は止まる
    }

    [Fact]
    public void 軍政の支持へ足し算が無く兵力を極大にしても引力点は国民の集計だけで決まる()
    {
        // 国民は全員伝統（絶対君主制の支持 2−0.7×0.112≒1.92・軍政 2−0.7×0.815≒1.43＝差 0.49）。兵力は極大・保持力は微小。
        // 旧の足し算（上限 0.6 ＞ 差 0.49）なら引力点が軍政へ反転した盤面。いまは国民の集計の通りに絶対君主制のまま。
        var w = Board(Trad, Trad, slope: 0.7);
        foreach (var p in w.AllPops()) if (p.IsSoldier) { p.Size = 50; p.Militancy = 1.0; }
        w.Coef.PolityInertia = 0.01;
        Politics.Transition(w, w.Coef, 0.0, 1.0, coerce: 1e-3, eroding: false);   // 動員 1 ＞ 保持力 1e-3
        Assert.Equal(Polity.Absolutist, w.Polity);
    }

    [Fact]
    public void 動員の測定は兵士の規模と意識を足さず平均意識の母数には入れる()
    {
        World Measured(double soldierSize, out double conscSum, out double sizeSum)
        {
            var w = Board(Trad, Trad);
            w.RecentRegimeChanges = 0;
            w.Coef.RiotMilitancyThreshold = 0.9;   // 窮乏の項は出さない
            foreach (var p in w.AllPops()) if (p.IsSoldier) { p.Size = soldierSize; p.Consciousness = 0.5; p.Militancy = 0.4; }
            (_, conscSum, sizeSum) = Politics.MeasureMobilization(w, w.Coef);
            return w;
        }
        var w1 = Measured(2.0, out double c1, out double s1);
        var w2 = Measured(200.0, out double c2, out double s2);
        int n = w1.AllPops().Count(p => p.IsSoldier);
        Assert.True(n >= 1);
        Assert.Equal(w1.ReformistPower, w2.ReformistPower, 9);   // 兵士の規模を 100 倍にしても動員は動かない
        Assert.Equal(w1.RadicalPower, w2.RadicalPower, 9);
        Assert.Equal(n * 198.0, s2 - s1, 9);                     // 母数（人口の和）には入る
        Assert.Equal(n * 198.0 * 0.5, c2 - c1, 9);               // 規模×意識の和にも入る
    }
}
