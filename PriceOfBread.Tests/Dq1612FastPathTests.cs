using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1612) 線 c185dq：Diplomacy.cs の高速化の残り 3 項（S06-090・S06-091・S05-071）の番人。結果は 1 ビットも変えない形。
/// 旧の形（2 回の走査・都度の Bracket・都度の AtWar）はエンジンに残さない＝期待は試験が盤面から旧の式で組む。</summary>
public class Dq1612FastPathTests
{
    private static MultiNationSim TwoNations()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789);
        sim.Coef.WarDeclareTension = 1e9;
        sim.Coef.InterventionMotiveRatio = 1e9;   // 調停も止める（断られた調停は開戦になる＝宣戦の線の外の口）
        sim.Run(20);
        return sim;
    }

    /// <summary>S06-090：戦死の母数（兵士の頭数）は旧の走査と同じ順の和でビットが同じ・兵士の減りは戦死の数に一致・貴族（将校）の層も減る。</summary>
    [Fact]
    public void 戦死の走査を1回にしても兵士の和と戦死の数が旧の式と同じ()
    {
        var sim = TwoNations();
        var c = sim.Coef; var w = sim.Nations[0].World; var p = w.SelfPower!;
        // 旧の形（2 回の走査）の期待を試験の中で組む
        double soldierOld = 0, nobOld = 0;
        foreach (var pop in w.AllPops()) { if (pop.IsSoldier) soldierOld += pop.Size; else if (pop.Closed) nobOld += pop.Size; }
        var soldiersOld = w.AllPops().Where(x => x.IsSoldier).ToList();
        var officersOld = w.AllPops().Where(x => !x.IsSoldier && x.Closed).ToList();
        Assert.True(soldierOld > 0 && nobOld > 0 && soldiersOld.Count > 1 && officersOld.Count > 0, "前提が崩れた：兵士か貴族の層が無い");
        double probedSoldier = double.NaN, probedForce = double.NaN;
        sim.Diplomacy.CasualtyProbe = (force, sp) => { probedForce = force; probedSoldier = sp; };
        double nobBefore = officersOld.Sum(x => x.Size), sBefore = soldiersOld.Sum(x => x.Size);
        p.WarExhaustion = 0;
        double ret = sim.Diplomacy.WarCasualties(p, c, p.Military);
        Assert.Equal(BitConverter.DoubleToInt64Bits(soldierOld), BitConverter.DoubleToInt64Bits(probedSoldier));
        double cas = Math.Min(probedForce, soldierOld * c.WarCasualtyCapPerMonth.Value);
        double sDrop = sBefore - soldiersOld.Sum(x => x.Size);
        Assert.True(cas > 0 && Math.Abs(sDrop - cas) <= 1e-9 * cas, $"兵士の減り {sDrop:G17} が戦死 {cas:G17} と違う");
        double nobDrop = nobBefore - officersOld.Sum(x => x.Size);
        Assert.True(nobDrop > 0 && Math.Abs(ret - (cas + nobDrop)) <= 1e-9 * ret, $"戻り値 {ret:G17} が 兵士+将校 {cas + nobDrop:G17} でない");
        // 兵士と貴族の層は排他（走査を 1 本にした分け方が旧と同じ）
        Assert.DoesNotContain(officersOld, x => x.IsSoldier);
    }

    private static bool AtWarOld(Diplomacy d, Power a, Power b) { foreach (var w in d.Wars) if ((w.A == a && w.B == b) || (w.A == b && w.B == a)) return true; return false; }

    /// <summary>S06-091・S05-071：DiplomacyAI の前提＝①束（ランク）は輪の間で動かない ②交戦中の組の集合は全ての組で旧の AtWar と同じ真偽。</summary>
    [Fact]
    public void 外交のAIの束は輪の間で動かず交戦の組の集合は旧の探索と同じ()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain(), NationConfig.Japan(), NationConfig.America()], seed: 1789);
        sim.Run(8);
        var d = sim.Diplomacy; var c = sim.Coef;
        var ai = typeof(Diplomacy).GetMethod("DiplomacyAI", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var keySet = typeof(Diplomacy).GetMethod("WarKeySet", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var key = typeof(Diplomacy).GetMethod("Key", BindingFlags.NonPublic | BindingFlags.Static)!;
        int checkedPairs = 0, withWar = 0;
        for (int q = 0; q < 6; q++)
        {
            sim.StepQuarter();
            var real = d.Powers.Where(x => x.Nation is not null).ToList();
            if (q == 2 && real.Count >= 2 && !AtWarOld(d, real[0], real[1])) d.Wars.Add(new War { A = real[0], B = real[1], Score = 0 });
            var before = d._rank.OrderBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)).ToList();
            ai.Invoke(d, [c]);
            var after = d._rank.OrderBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)).ToList();
            Assert.Equal(before, after);   // 束の入力＝RankOf は DiplomacyAI の間で動かない
            var set = (HashSet<long>)keySet.Invoke(d, null)!;
            foreach (var a in d.Powers) foreach (var b in d.Powers)
            {
                if (a == b) continue;
                bool fast = set.Contains((long)key.Invoke(null, [a, b])!);
                Assert.Equal(AtWarOld(d, a, b), fast);
                checkedPairs++; if (fast) withWar++;
            }
        }
        Assert.True(checkedPairs > 100 && withWar > 0, $"対照の件数が足りない（組 {checkedPairs}・交戦 {withWar}）");
    }

    // ---- (1615) 線 c186dt：DiplomacyAI の機構の主張（前提の確かめだけだった上の 2 本の穴を埋める）----

    private static void SetTension(Diplomacy d, Power a, Power b, double v) => d.AddTension(a, b, v - d.Tension(a, b), TensionReason.Initial);

    /// <summary>S05-071：国ごとの輪の最後の TryAiSubjugate が開戦したら、同じ四半期の後の国の輪は新しい交戦の組を見る（作り直し）。
    /// 盤面：仏が米（弱小）を侵略し拒否されて開戦・米の同盟国の日が仏へ参戦する（日と仏は同じ束＝宥和の動詞が通る）。日は仏に勝てない（hopeless）・緊張は友好の上限より高い。
    /// 期待は機構の主張（交戦中の組へは宥和を押さない）で書く＝エンジンの局所の集合を読まない。交戦を見落とすと後の輪の日が仏への宥和（EaseTension）を押す。</summary>
    [Fact]
    public void 開戦した直後の国の輪は新しい交戦の組を見て宥和を押さない()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain(), NationConfig.Japan(), NationConfig.America()], seed: 1804);   // 種の選び直しの履歴は measurements/m1845_20261213_seedprobe_dq1612.txt と m1867_20261214_seedprobe_dq.txt（1803〜1830 の全てで緑・開戦の前の挑発 +25 は :120 で宥和と見なさない）
        sim.Run(8);
        var d = sim.Diplomacy; var c = sim.Coef;
        var (fr, gb, jp, am) = (d.Powers[0], d.Powers[1], d.Powers[2], d.Powers[3]);
        Assert.True(d.RankOf(am) == PowerRank.Minor && d.RankOf(fr) == d.RankOf(jp) && d.RankOf(fr) != PowerRank.Minor, "前提が崩れた：米が弱小・仏と日が同じ束");
        d.Wars.Clear();
        var alliance = (HashSet<long>)typeof(Diplomacy).GetField("_alliance", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(d)!;
        alliance.Clear();
        var key = typeof(Diplomacy).GetMethod("Key", BindingFlags.NonPublic | BindingFlags.Static)!;
        alliance.Add((long)key.Invoke(null, [jp, am])!); alliance.Add((long)key.Invoke(null, [jp, gb])!);   // 日は米と英の同盟国（英が日の側の力を足す＝日は参戦を見送らない）
        gb.IsPlayer = true;   // 侵略は仏と日だけが試みる（AI の標的選択は !IsPlayer）
        gb.Military = 0.3; jp.Military = 0.001; fr.Military = jp.Military + gb.Military;   // 仏の軍も盤で置く：日は〈仏の側の軍＞日の側の軍×AppeaseMilitaryRatio〉なら参戦を断る。Run(8) の軌道の値（仏が戦争をしたかで 0.33〜0.78）に任せると、その線 2.5×0.301＝0.7525 をまたぐ
        // (1826) c246rw ㊴ 軌道に依る前提の直し：仏の軍事ゲージが〈弱小の標的の兵力の門 InvadeMilitaryFactor×標的〉を米のほかにも越えると、仏は米より魅力の高い抽象の標的（植民地を持つ）を選ぶ。
        //   盤面の仏のゲージを、米以外の侵略できる弱小の標的の門の手前に置く（既に手前なら動かさない＝旧の軌道の種では盤面は同じ）。機構の主張（交戦中の組へ宥和を押さない）は変えない。
        var others = d.Powers.Where(q => q != fr && q != am && d.RankOf(q) == PowerRank.Minor && (q.Nation is not null || q.ColonyList.Count > 0)).ToList();
        Assert.True(others.Count >= 1, "対照が崩れた：米のほかに弱小の標的が無い＝門の手前に置く直しが空振り");
        double minOther = others.Min(q => q.Military);
        Assert.True(am.Military < 0.99 * minOther, $"前提が崩れた：米より弱い弱小の標的がある（米 {am.Military}・ほかの最小 {minOther}）");
        // (2193) 兵力の比 1.2 と意欲の門は陸の余りの門（余り×投射 ≧ 抵抗×(1−τ²)）へ置き換えた＝仏の陸の余りを〈米には開き、ほかの弱小の標的には閉じる〉間に置く（日は閉じる）。
        double Need(Power q)
        {
            double hostile = d.Tension(fr, q); foreach (var (why, v) in d.TensionBreakdown(fr, q)) if (why == TensionReason.Threat) hostile -= v;
            double tau = Math.Max(0, hostile) / c.WarDeclareTension, people = q.Nation?.TotalPopulation ?? q.ColonyList.Sum(x => x.PopSize);
            return (q.Military + c.InternalGarrisonPerPop * people / c.SoldiersPerMilitary) * (1 - tau * tau) / d.Projection(fr, q, c);
        }
        double needAm = Need(am), needOther = others.Min(Need);
        Assert.True(needAm > 0 && needAm < needOther, $"前提が崩れた：米の要る陸の余り {needAm} がほかの最小 {needOther} より小さくない");
        fr.LandSurplus = System.Math.Sqrt(needAm * needOther); jp.LandSurplus = -1.0;
        fr.Nation!.Coef.ColonizeSubmitRatio = 1e9;   // 仏は挑める・米は屈服線が高く拒否＝開戦
        // (2193) ㊴ 軌道に依る前提の直し：仏の船と糧食の在庫は Run(8) の軌道（意欲の待ちが消えて先に遠征した）で尽きる＝盤面で置く（門の他の条件を開く）。
        fr.Nation.FiscalFundingRatio = new Share(1.0);
        foreach (int g in new[] { Catalog.SailingShipId, Catalog.SteamshipId, Catalog.CannedFoodId, Catalog.QuinineId }) fr.Nation.Region.Markets[g].Stock = 1e6;
        Assert.True(fr.Nation.CanInvade(am, out string whyAm), $"前提が崩れた：仏が米を侵略できない（{whyAm}）");
        SetTension(d, jp, fr, 100);
        Assert.True(fr.Military > jp.Military * c.AppeaseMilitaryRatio && d.Tension(jp, fr) > c.FriendlyTensionMax, "前提が崩れた：日は仏に勝てず緊張は友好の上限より高い");
        Assert.True(d.SideMilitary(fr, jp, c) <= d.SideMilitary(jp, fr, c) * c.AppeaseMilitaryRatio && d.Tension(jp, fr) >= d.AllyJoinThreshold(fr, c), "前提が崩れた：日は同盟国の英の軍を足せば参戦を断らない");
        var ai = typeof(Diplomacy).GetMethod("DiplomacyAI", BindingFlags.NonPublic | BindingFlags.Instance)!;
        // (2199) ㊴ 軌道に依る前提の直し：Run(8) の間に押した宥和と挑発のならしの残りを空にする（_alliance と同じく盤面で置く）。仏→日の宥和の残り −4.17 は開戦の前の物で、下の主張（交戦中の組へ押さない）に当たらない。
        //   日→仏の挑発の残りがあると日は宥和を押せず（ならしが空の時だけ押す）、この試験は交戦を見落としても緑になる＝空にすると主張が効く。
        ((Dictionary<long, double>)typeof(Diplomacy).GetField("_tensionRamp", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(d)!).Clear();
        ai.Invoke(d, [c]);
        Assert.True(d.IsAtWar(fr, am) && d.IsAtWar(jp, fr), "仏×米の開戦と日の参戦が DiplomacyAI の中で起きていない（盤面が機構に届いていない）");
        int atWarPairs = 0;
        foreach (var p in d.Powers.Where(x => x.Nation is not null)) foreach (var q in d.Powers.Where(x => x.Nation is not null && x != p))
            if (d.IsAtWar(p, q)) { atWarPairs++; Assert.True(d.TensionRampRemaining(p, q) >= 0.0, $"交戦中の組へ宥和（負の積み）を押した：{p.Id}→{q.Id} 残り {d.TensionRampRemaining(p, q)}"); }  // 宥和は負（EaseTension）・挑発は正（RaiseTension）＝開戦の前の挑発の残りは許す }
        Assert.True(atWarPairs >= 4, $"対照の件数が足りない（交戦の向き付きの組 {atWarPairs}）");
    }

    private static (Diplomacy D, Coefficients C, Power Fr, Power Gb, Power Jp, Power Am) BracketBoard()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain(), NationConfig.Japan(), NationConfig.America()], seed: 1789);
        sim.Run(8);
        var d = sim.Diplomacy; var c = sim.Coef;
        var (fr, gb, jp, am) = (d.Powers[0], d.Powers[1], d.Powers[2], d.Powers[3]);
        foreach (var p in new[] { fr, gb, jp, am }) p.IsPlayer = true;   // 同盟の経路はプレイヤーも自動＝標的選択（侵略）と挑発を除く
        d.Wars.Clear();
        ((HashSet<long>)typeof(Diplomacy).GetField("_alliance", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(d)!).Clear();   // 開戦前の同盟を消す＝この輪で結ぶ物だけを見る
        d._rank[fr.Id] = d._rank[gb.Id] = d._rank[jp.Id] = PowerRank.Great; d._rank[am.Id] = PowerRank.Minor;
        foreach (var (a, b) in new[] { (fr, gb), (fr, jp), (fr, am), (gb, jp), (gb, am), (jp, am) }) SetTension(d, a, b, 0);
        return (d, c, fr, gb, jp, am);
    }

    private static void RunAi(Diplomacy d, Coefficients c) => typeof(Diplomacy).GetMethod("DiplomacyAI", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(d, [c]);

    private static object? HegemonOf(Diplomacy d, Coefficients c) => typeof(Diplomacy).GetMethod("Hegemon", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(d, [c]);

    /// <summary>S06-091：束（ランク）の添字。覇権国でない国との同盟は同じ束の相手とだけ（束の違う相手とは結ばない）。
    /// 盤面：束を試験が置き（仏英日＝列強・米＝弱小）、覇権国は英。英のライバルは同じ束の仏（緊張 100）・日と米には英は友好（緊張 5）・日と米の双方が仏と対立（緊張 100）。
    /// 期待は機構の主張（同じ束の日とは結び、束の違う米とは結ばない）。添字を取り違えると米とも結ぶ。</summary>
    [Fact]
    public void 同盟は同じ束の相手とだけ結び束の違う相手とは結ばない()
    {
        var (d, c, fr, gb, jp, am) = BracketBoard();
        SetTension(d, gb, fr, 100); SetTension(d, jp, fr, 100); SetTension(d, am, fr, 100);
        SetTension(d, gb, jp, 5); SetTension(d, gb, am, 5);
        Assert.Same(gb, HegemonOf(d, c));   // 前提：覇権国は英＝英自身は合従の例外に当たらず、ライバル（同じ束）で相手を選ぶ
        RunAi(d, c);
        Assert.True(d.HasAlliance(gb, jp), "同じ束（列強）で共通の敵（仏）を持つ英と日が結ばない");
        Assert.False(d.HasAlliance(gb, am) || d.HasAlliance(fr, am) || d.HasAlliance(jp, am), "束の違う弱小の米と結んでいる");
    }

    /// <summary>S06-091：ライバルは同じ束の中で選ぶ。英への緊張が最も高いのは束の違う米（100）だが、英のライバルは同じ束の仏（60）＝共通の敵は仏。
    /// 期待は機構の主張（仏と対立する日と英が結ぶ）。ライバルを全員から選ぶと共通の敵が米になり結ばれない。</summary>
    [Fact]
    public void ライバルは同じ束の中から選び束の違う相手の高い緊張に引かれない()
    {
        var (d, c, fr, gb, jp, am) = BracketBoard();
        SetTension(d, gb, am, 100); SetTension(d, gb, fr, 60); SetTension(d, jp, fr, 100); SetTension(d, gb, jp, 5);
        Assert.Same(gb, HegemonOf(d, c));
        RunAi(d, c);
        Assert.True(d.HasAlliance(gb, jp), "英のライバルが同じ束の仏でなく、仏と対立する日と結ばない");
    }
}
