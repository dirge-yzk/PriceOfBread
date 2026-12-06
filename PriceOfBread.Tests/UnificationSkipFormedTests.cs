using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1258) c128uf：同じ統一がもう成立した規則を統一の候補から外す（旗 <c>UnificationSkipFormed</c>）の単体の機構の試験。
/// 盤面は試験の中で置く＝独の 6 邦・統一の門（ナショナリズムの取り分）だけを 0 に置き、他の係数は既定。成立は Formations.Check と同じ 2 行（RenameNation と FormationTier）で置く。
/// 期待値は手で書いた規則の名（〈ドイツ〉〈北ドイツ連邦〉）と null。旗 0 の対照を同じ盤面で並べる（旗 0 で赤＝旗を見ない実装は T1・T4 で落ちる）。
/// 突然変異（measurements/m1258_20261120/mut/）：μ0 旗を見ない→T1・T4／μ1 自分の名と比べる→T1・T4／μ2 札を見ず段だけ→T3／μ3 AI の呼び手だけ→T1・T4／μ4 札でなく規則の名だけ→T1・T4。</summary>
public class UnificationSkipFormedTests
{
    private static readonly string[] German = ["ライン諸邦", "ヴュルテンベルク", "バイエルン", "ザクセン", "ハノーファー", "プロイセン"];

    private static (MultiNationSim sim, Power rhine, Power prussia) Board()
    {
        var sim = new MultiNationSim([.. WorldData.Nations().Where(n => German.Contains(n.Name))], 7UL, _ => new NullAgent());
        var rhine = sim.Diplomacy.Powers.First(p => p.BaseName == "ライン諸邦");
        var prussia = sim.Diplomacy.Powers.First(p => p.BaseName == "プロイセン");
        foreach (var p in sim.Diplomacy.Powers)
        {
            p.IsPlayer = p != rhine;   // 決めるのはライン諸邦だけ（AI の道）
            if (p.Nation is null) continue;   // 抽象の勢力（国を持たない）
            p.Nation!.Coef.UnificationNatioShare = new Share(0.0);   // プレイヤーの動詞は自国の係数を読む＝同じ門を開ける
        }
        return (sim, rhine, prussia);
    }

    private static Coefficients C() => new() { UnificationNatioShare = new Share(0.0) };

    /// <summary>Formations.Check の成立の 2 行と同じ置き方（名を付け、段を上げる）。</summary>
    private static void Form(Diplomacy d, Power p, string name, int tier)
    {
        Assert.True(d.RenameNation(p, name), $"盤面の前提＝{name} を名乗れる");
        p.FormationTier = tier;
    }

    [Fact]
    public void T1_他の国がドイツ帝国を名乗ると資格のある邦の候補が消える_誰も名乗らなければ残る()
    {
        var (s1, r1, p1) = Board();
        Form(s1.Diplomacy, p1, "ドイツ帝国", 2);
        int checkedPowers = 0;
        foreach (var q in s1.Diplomacy.Powers.Where(q => q != p1 && q.Nation is not null))
        {
            Assert.Null(Formations.UnificationCandidate(s1.Diplomacy, q, q.Nation!, C()));
            checkedPowers++;
        }
        Assert.True(checkedPowers >= 5, $"対照：調べた邦が少なすぎる（{checkedPowers}）");

        var (s0, r0, _) = Board();   // 対照：誰も名乗っていない盤面は候補が残る
        Assert.Equal("ドイツ", Formations.UnificationCandidate(s0.Diplomacy, r0, r0.Nation!, C())?.NewName);
    }

    [Fact]
    public void T2_まだ誰も成立していない盤面では全ての邦の候補が手で書いた表のとおり()
    {
        var (s1, _, _) = Board();
        var expect = new Dictionary<string, string> { ["プロイセン"] = "北ドイツ連邦" };
        int nonNull = 0;
        foreach (var q1 in s1.Diplomacy.Powers.Where(q => q.Nation is not null))
        {
            var a = Formations.UnificationCandidate(s1.Diplomacy, q1, q1.Nation!, C())?.NewName;
            Assert.Equal(expect.GetValueOrDefault(q1.BaseName, "ドイツ"), a);   // 手で書いた表（プロイセンは段 1 の北ドイツ連邦が先・他は段 2 のドイツ）
            if (a is not null) nonNull++;
        }
        Assert.Equal(6, nonNull);
    }

    [Fact]
    public void T3_別の札の成立や低い段の成立は候補を消さない()
    {
        var (s1, r1, p1) = Board();
        Form(s1.Diplomacy, p1, "ローマ", 3);   // 文化の無い別の規則（札＝ローマ）・段 3
        Assert.Equal("ドイツ", Formations.UnificationCandidate(s1.Diplomacy, r1, r1.Nation!, C())?.NewName);

        var (s2, r2, p2) = Board();
        Form(s2.Diplomacy, p2, "北ドイツ連邦", 1);   // 札は北ドイツ連邦・段 1＜ドイツの段 2
        Assert.Equal("ドイツ", Formations.UnificationCandidate(s2.Diplomacy, r2, r2.Nation!, C())?.NewName);
    }

    [Fact]
    public void T4_プレイヤーの動詞とAIの宣戦も同じ判定を通る()
    {
        // プレイヤーの道：World.UnificationRule と CanUnificationWar（自国の係数を読む）
        var (s1, r1, p1) = Board();
        Form(s1.Diplomacy, p1, "ドイツ帝国", 2);
        var w1 = r1.Nation!;
        Assert.Null(w1.UnificationRule);
        Assert.False(w1.CanUnificationWar(p1, out _));
        // AI の道：TryUnificationWars で宣戦しない
        s1.Diplomacy.TryUnificationWars(C());
        int wars1 = s1.Diplomacy.Powers.Count(t => t != r1 && s1.Diplomacy.IsAtWar(r1, t));
        Assert.Equal(0, wars1);

        // 対照：誰も名乗っていない盤面では候補が立ち、AI は宣戦する
        var (s0, r0, _) = Board();
        Assert.Equal("ドイツ", r0.Nation!.UnificationRule?.NewName);
        s0.Diplomacy.TryUnificationWars(C());
        int wars0 = s0.Diplomacy.Powers.Count(t => t != r0 && s0.Diplomacy.IsAtWar(r0, t));
        Assert.True(wars0 >= 1, $"対照：誰も名乗っていない盤面で宣戦が無い（{wars0}）");
    }

    [Fact]
    public void T5_名前だけが同じで成立の段が無い国は成立した国と数えない_段の条件を消すと赤()
    {
        // (1262) c129sb：FormedElsewhere の段の条件は 1 本（q.FormationTier ≥ r.Tier）。名前が規則の名と同じでも、成立の段が 0 の国（開幕から同名・Check を通っていない）は数えない。
        var (s1, r1, p1) = Board();
        Form(s1.Diplomacy, p1, "ドイツ帝国", 2);
        p1.FormationTier = 0;   // 名前はドイツ帝国のまま・成立の記録（段）が無い
        int checkedPowers = 0;
        foreach (var q in s1.Diplomacy.Powers.Where(q => q != p1 && q.Nation is not null))
        {
            Assert.Equal("ドイツ", Formations.UnificationCandidate(s1.Diplomacy, q, q.Nation!, C())?.NewName);
            checkedPowers++;
        }
        Assert.True(checkedPowers >= 5, $"対照：調べた邦が少なすぎる（{checkedPowers}）");
        p1.FormationTier = 2;   // 段を戻すと（同じ名前で）候補が消える＝段が効いている
        Assert.Null(Formations.UnificationCandidate(s1.Diplomacy, r1, r1.Nation!, C()));
    }
}
