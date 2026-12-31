using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// ★(431) 線 dq（不満度の二量分離・00-DISC の続き）の番人。機構と不変条件だけ（創発の主張＝狙いの数字は成績表と計器が見る）。事前登録 measurements/dq_20261019_prereg.txt [6]。
/// 2026-10-19 に点火（旗 DiscontentSplit は焼き込んで削除）。新しい既定の主張：
/// ①不満度 Discontent は [0,1] に切る（負の生活の失望は 0・正は 0.8×落差）。(1670) で DiscontentRaw（クランプしない本体）は旗ごと消えた。
/// ②Step の内訳：生活の項は闘争度の目標に入らない（Pop.MilLiving の欄は (551) で削除）・MilVoice＝法の項の手計算（0.25×min(意識,識字)×(1−発言権)×4 軸の距離÷2）・闘争度は生活の失望の符号と大きさに依らない。
/// ③好景気の負の失望が飢餓の怒りを打ち消さない。④思想の更新の入力が max(不満度, 闘争度)（不満度の大きい POP は闘争度をその値に置いた世界と同じシェア・更新の前の理想点で測る・不満度が上がれば闘争度が同じでもシェアが動く）。
/// ⑤計算量の台帳：思想の更新の分が載る。
/// 期待値はテストの側の手計算のリテラル（WantWeight＝0.8・落差 0.25 など）で、本体と同じ式から作らない。
/// </summary>
[Collection("Instruments")]
public class DiscontentSplitTests
{
    /// <summary>仏 1789 の盤面（8 四半期）。全 POP の意識 0（法の項が 0＝生活の項だけが不満度を立てる）・満足度 0.5・参照点＝0.5＋drop・闘争度を既知にする。</summary>
    private static World Board(double drop, double militancy = 0.1)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent());
        sim.Run(8);   // (1602) 盤面の前提（㊴・助走なし）：ゲームは旧の割り当ての助走の終わりの頭数で席を置く＝盤面を作る四半期を旧の割り当て（旗 0）で回し、旗を戻す（旗 1 では助走なしの置きで最初の月の頭数が席に凍り、GDP と食が細る＝この試験の前提が崩れる）
        var w = sim.World; var c = w.Coef;
        Assert.Equal(0.8, c.WantWeight);   // 手計算のリテラルの前提
        c.ConsciousnessSpeed = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops) { p.Militancy = militancy; p.Consciousness = 0; p.SetFill(0.5); p.LivingRef = 0.5 + drop; p.CoreEthnicShare = new Share(1); }   // ★(512) 民族の項を明示的に 0 に置く（仏にコルシカの州〔別の文化の札〕が加わり、中核度が 1 でない POP が民族の項を持つ）
        return w;
    }

    private static IEnumerable<Pop> ActivePops(World w)
    {
        foreach (var r in w.Regions)
        {
            foreach (var p in r.Pops) if (p.Size > 1e-9) yield return p;
        }
    }

    [Fact]
    public void 不満度は負の生活の失望を0へ切り正の失望は0_8倍で返す()
    {
        foreach (var (drop, expect) in new[] { (-0.25, 0.0), (0.25, 0.2) })   // 参照点＜満足度（成長期）は 0・参照点＞満足度は手計算 0.8×0.25
        {
            var w = Board(drop);
            var c = w.Coef;
            var coord = PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c);
            int n = 0;
            foreach (var p in ActivePops(w))
            {
                n++;
                Assert.Equal(expect, Politics.Discontent(w, c, p), 12);
            }
            Assert.True(n > 50, $"比べた POP が少ない {n}");
        }
    }

    [Fact]
    public void Stepの内訳は生活の項が0で喪失の項が手計算の外国の支配と徴兵の項に等しい()
    {
        // (1984) 線 c285m2：旧の番人〈MilVoice＝手計算の法の隔たり〉は法の隔たりの項を消したので、新しい規則の手計算へ書き換えた（㉜ の改め・事前登録 m1984）。
        //   中核 1（民族の項 0）・州の外国の分 Rule[2]＝0.2 を置き、喪失＝0.5×0.2＋（大衆かつ戦時なら 4×州の兵÷(兵＋庶民)）をテストの側で数える。落差 ±0.25 で同じ＝生活の項は入らない。
        foreach (double drop in new[] { 0.25, -0.25 })
        {
            var w = Board(drop);
            foreach (var r in w.Regions) if (r.Rule.Length == 4) r.Rule[2] = 0.2;
            Assert.Equal(0.5, w.Coef.ForeignRuleLossWeight);   // 手計算のリテラルの前提
            Assert.Equal(4.0, w.Coef.ConscriptLossWeight);
            bool war = w.Diplomacy is { } dg && w.SelfPower is { } sp && dg.Wars.Any(x => x.A == sp || x.B == sp);
            var expect = new List<double>();
            foreach (var r in w.Regions)
            {
                double sol = 0, com = 0;
                foreach (var p in r.Pops) { if (p.IsSoldier) sol += p.Size; else if (!p.Closed) com += p.Size; }
                double share = war && sol + com > 0 ? sol / (sol + com) : 0;
                foreach (var p in r.Pops) if (p.Size > 1e-9) expect.Add(0.5 * (r.Rule.Length == 4 ? 0.2 : 0) + (!p.Closed && !p.IsSoldier && !p.IsModernElite ? 4.0 * share : 0));
            }
            var terms = MilTerms.Of(w);
            Politics.Step(w, w.Coef);
            var pops = ActivePops(w).ToList();
            Assert.Equal(expect.Count, pops.Count);
            int foreign = 0;
            for (int i = 0; i < pops.Count; i++)
            {
                Assert.Equal(expect[i], terms[pops[i]].Loss, 12);   // 喪失の項の手計算（生活の項は入らない＝落差 ±0.25 で同じ）
                if (terms[pops[i]].Loss >= 0.1 - 1e-12) foreign++;
            }
            Assert.True(pops.Count > 50, $"比べた POP が少ない {pops.Count}");
            Assert.True(foreign > 50, $"外国の支配の項が立った POP が少ない {foreign}＝この番人は喪失の項を見ていない");
        }
    }

    private static double Distance2(Pop p, double[] coord)
    {
        var ideal = Ideologies.IdealPoint(p.IdeologyShares);
        double s2 = 0; for (int k = 0; k < 4; k++) s2 += (ideal[k] - coord[k]) * (ideal[k] - coord[k]);
        return s2;
    }

    [Fact]
    public void 闘争度は生活の失望の符号と大きさに依らない()
    {
        // 闘争度の追従を 1 にして（Militancy＝目標）、落差 +0.25・0・−0.25 の同じ盤面を比べる。意識 0 の盤面なので法・民族・厭戦・飢餓の項は 0 ＝目標は 0 のまま。
        // 生活の項（0.8×落差＝±0.2）が目標に入っていれば闘争度は 0.2／0（切り）に分かれる。
        foreach (double drop in new[] { 0.25, 0.0, -0.25 })
        {
            var w = Board(drop, militancy: 0.0);
            w.Coef.MilitancySpeed = FractionPerQuarter.FromQuarter(1.0);
            Politics.Step(w, w.Coef);
            var ps = ActivePops(w).ToList();
            Assert.True(ps.Count > 50);
            Assert.All(ps, p => { Assert.Equal(0.0, p.Militancy, 12); });
        }
    }

    [Fact]
    public void 負の生活の失望が飢餓の怒りを打ち消さない()
    {
        // 成長期（落差 −0.25）に飢餓の駆動を立てる（平常 FoodRef＝1・FamineDriveGain×(平常−充足−起点)＝0.5 になる手計算の置き方）。
        // 生活の項が目標に入っていれば 0.5−0.2＝0.3・入っていなければ 0.5（政治・民族・厭戦は 0 の盤面）。
        var w = Board(drop: -0.25, militancy: 0.0);
        double gain = w.Coef.FamineDriveGain, onset = w.Coef.FamineDropOnset;
        Assert.True(gain > 0, "前提：飢餓の駆動が点火している");
        double fill = 1.0 - onset - 0.5 / gain;   // 駆動 0.5 になる充足（平常 1.0 から）
        foreach (var p in ActivePops(w)) { p.FoodNeed = 1.0; p.FoodMet = fill; p.FoodRef = 1.0; }
        w.Coef.MilitancySpeed = FractionPerQuarter.FromQuarter(1.0);
        var terms = MilTerms.Of(w);
        Politics.Step(w, w.Coef);
        var ps = ActivePops(w).ToList();
        Assert.True(ps.Count > 50);
        Assert.All(ps, p => { Assert.Equal(0.5, terms[p].Famine, 9); Assert.Equal(0.5, p.Militancy, 9); });
    }

    [Fact]
    public void 思想の更新の入力は不満度と闘争度の大きい方()
    {
        // 落差 0.5・意識 0 → 不満度＝0.8×0.5＝0.4（手計算）。闘争度 0.1（不満度が大きい）の盤面のシェアが、闘争度を 0.4 に置いた盤面のシェアとビット一致し
        // （入力が闘争度だけなら 0.1 と 0.4 で別になる）、闘争度が 0.9 の盤面は不満度に引かれず 0.9 のまま（同じ盤面とビット一致）。
        foreach (var (milA, milB) in new[] { (0.1, 0.4), (0.9, 0.9) })
        {
            var wA = Board(drop: 0.5, militancy: milA);
            var wB = Board(drop: 0.5, militancy: milB);
            Ideologies.UpdateShares(wA);
            Ideologies.UpdateShares(wB);
            var a = wA.AllPops().ToList(); var b = wB.AllPops().ToList();
            Assert.Equal(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
                Assert.True(a[i].IdeologyShares.SequenceEqual(b[i].IdeologyShares), $"POP {i} のシェアが違う（闘争度 {milA}→{milB}）");
        }
        // 闘争度が 0.1 と 0.3（どちらも不満度 0.4 より小さい）の盤面は、入力が同じ 0.4 になるのでシェアが一致する。
        var w1 = Board(drop: 0.5, militancy: 0.1); var w3 = Board(drop: 0.5, militancy: 0.3);
        Ideologies.UpdateShares(w1); Ideologies.UpdateShares(w3);
        var p1 = w1.AllPops().ToList(); var p3 = w3.AllPops().ToList();
        for (int i = 0; i < p1.Count; i++) Assert.True(p1[i].IdeologyShares.SequenceEqual(p3[i].IdeologyShares), $"POP {i}：不満度 0.4 が両方の入力のはず");
        // 計算量の台帳：思想の更新で不満度を問うた POP の数が載る（盤面を作る Run が載せた分からの差分で見る）。
        long b0 = w1.Cost[CostLedger.ParticipationPops];
        Ideologies.UpdateShares(w1);
        Assert.Equal(b0 + w1.AllPops().Count(), w1.Cost[CostLedger.ParticipationPops]);
    }

    [Fact]
    public void 思想の入力の不満度は更新の前のシェアの理想点で測る_参加の述語と同じ呼びの値()
    {
        // 意識・識字を 0.9 にして法の項（理想点に依る）を立てる。世界 X で更新の前に参加の述語と同じ呼び（DiscontentOf）で POP ごとの不満度 d を取り、
        // 同じ盤面 R の闘争度を max(d, 闘争度) に置く。更新後のシェアがビット一致なら、思想の入力は更新の前の理想点で測っている
        // （BaseWeights が r＝IdeologyShares を 0 クリアして上書きした後で読むと理想点が途中の値になり、一致しない）。
        // (1398) c149sd：不満度は法の項（理想点）を読まない＝全ての POP の d が生活の項 0.4 だけ（理想点に依らない）で、
        //   闘争度を変えた R とシェアがビット一致（思想は D だけを読む）。(1670) 旗 0（理想点の時点の対照）は旗ごと消えた。
        {
            World Make()
            {
                var w = Board(drop: 0.5, militancy: 0.1);
                foreach (var r in w.Regions) foreach (var p in r.Pops) { p.Consciousness = 0.9; p.Literacy = 0.9; }
                return w;
            }
            var wX = Make();
            var wR = Make();
            var px = wX.AllPops().ToList(); var pr = wR.AllPops().ToList();
            Assert.Equal(px.Count, pr.Count);
            int lawVoiced = 0, livingOnly = 0;
            for (int i = 0; i < px.Count; i++)
            {
                double d = FactionSnapshot.DiscontentOf(wX, px[i]);
                if (d > 0.4 + 1e-9) lawVoiced++;   // 生活の項 0.8×0.5＝0.4 を超える＝法の項が立っている
                if (Math.Abs(d - 0.8 * 0.5) <= 1e-12) livingOnly++;
                pr[i].Militancy = Math.Max(d, px[i].Militancy);
            }
            Assert.Equal(px.Count, livingOnly);   // 法の項なし（全ての POP が生活の項だけ）
            Assert.Equal(0, lawVoiced);
            Ideologies.UpdateShares(wX); Ideologies.UpdateShares(wR);
            for (int i = 0; i < px.Count; i++)
                Assert.True(px[i].IdeologyShares.SequenceEqual(pr[i].IdeologyShares), $"POP {i} のシェアが違う");
        }
    }

    [Fact]
    public void 不満度が上がると闘争度が同じでも思想のシェアが動く()
    {
        // 闘争度は同じ 0.1。落差 0.5（不満度 0.4）と落差 0（不満度 0）でシェアが違う＝入力が闘争度だけではない（入力が闘争度だけなら一致して緑になってしまう自明さを避ける）。
        var wHi = Board(drop: 0.5, militancy: 0.1);
        var wLo = Board(drop: 0.0, militancy: 0.1);
        Ideologies.UpdateShares(wHi); Ideologies.UpdateShares(wLo);
        var a = wHi.AllPops().ToList(); var b = wLo.AllPops().ToList();
        int diff = 0;
        for (int i = 0; i < a.Count; i++) if (!a[i].IdeologyShares.SequenceEqual(b[i].IdeologyShares)) diff++;
        Assert.True(diff > 50, $"シェアが変わった POP が少ない {diff}");
    }
}
