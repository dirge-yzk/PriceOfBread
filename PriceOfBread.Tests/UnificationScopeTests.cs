using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1545) c173un：統一戦争の 3 名の特例（旗 <see cref="Coefficients.UnificationV1Only"/>）を消した後、3 名の外の名乗りの規則も統一の候補になる単体の機構の試験。
/// 盤面は試験の中で置く＝瑞と丁の 2 国・統一の門（ナショナリズムの取り分）だけを 0 に置き、他の係数は既定。
/// 期待値は手で書いた規則の名〈スカンジナビア〉（Formations.Rules の BaseNames に瑞と丁がある段 2 の規則）と標的〈デンマーク〉。旗 1（3 名だけ）の対照を同じ盤面で並べる。
/// 突然変異（measurements/m1545_20261202/mutation.txt）：μ1 3 名の絞りを旗に依らず戻す→T1・T2／μ3 旗を見ず全ての規則を通す→T1・T2（旗 1 の対照）／μ4 民族主義の門を外す→T1。</summary>
public class UnificationScopeTests
{
    internal static readonly string[] Nordic = ["スウェーデン", "デンマーク"];

    internal static (MultiNationSim sim, Power swe, Power den) Board(double v1)
    {
        var sim = new MultiNationSim([.. WorldData.Nations().Where(n => Nordic.Contains(n.Name))], 7UL, _ => new NullAgent());
        var swe = sim.Diplomacy.Powers.First(p => p.BaseName == "スウェーデン");
        var den = sim.Diplomacy.Powers.First(p => p.BaseName == "デンマーク");
        foreach (var p in sim.Diplomacy.Powers)
        {
            p.IsPlayer = p != swe;   // 決めるのはスウェーデンだけ（AI の道）
            if (p.Nation is null) continue;   // 抽象の勢力（国を持たない）
            p.Nation.Coef.UnificationNatioShare = new Share(0.0);   // プレイヤーの動詞と計器は自国の係数を読む＝同じ門を開ける
            p.Nation.Coef.UnificationV1Only = v1;
        }
        return (sim, swe, den);
    }

    private static Coefficients C(double v1, double share = 0.0) => new() { UnificationNatioShare = new Share(share), UnificationV1Only = v1 };

    [Fact]
    public void T1_旗0では3名の外の規則が候補になり旗1では候補が無い()
    {
        var (s0, w0, d0) = Board(0);
        Assert.Equal(2, s0.Diplomacy.Powers.Count(p => p.Nation is not null));   // 盤面の前提＝瑞と丁の 2 国
        var r0 = Formations.UnificationCandidate(s0.Diplomacy, w0, w0.Nation!, C(0));
        Assert.Equal("スカンジナビア", r0?.NewName);
        Assert.Equal(new[] { d0 }, Formations.UnificationTargets(s0.Diplomacy, w0, r0!));   // 標的は必要州（コペンハーゲン・クリスチャニア）の保有国
        Assert.Null(Formations.UnificationCandidate(s0.Diplomacy, w0, w0.Nation!, C(0, share: 1.0)));   // 民族主義の門は旗 0 でも効く（取り分 1 には届かない）

        var (s1, w1, _) = Board(1);
        Assert.Null(Formations.UnificationCandidate(s1.Diplomacy, w1, w1.Nation!, C(1)));   // 旗 1＝3 名だけ＝瑞には候補が無い
    }

    [Fact]
    public void T2_AIの宣戦とプレイヤーの動詞も同じ口を通る()
    {
        var (s0, w0, d0) = Board(0);
        Assert.Equal("スカンジナビア", w0.Nation!.UnificationRule?.NewName);   // プレイヤーの道（自国の係数）
        Assert.True(w0.Nation!.CanUnificationWar(d0, out string why0), $"旗 0 で統一の宣戦ができない（{why0}）");
        Assert.False(s0.Diplomacy.IsAtWar(w0, d0));   // 盤面の前提
        s0.Diplomacy.TryUnificationWars(C(0));
        Assert.True(s0.Diplomacy.IsAtWar(w0, d0), "旗 0 で AI が統一の宣戦をしない");

        var (s1, w1, d1) = Board(1);
        Assert.Null(w1.Nation!.UnificationRule);
        Assert.False(w1.Nation!.CanUnificationWar(d1, out string why1));
        Assert.Equal("統一の機運なし", why1);
        s1.Diplomacy.TryUnificationWars(C(1));
        Assert.False(s1.Diplomacy.IsAtWar(w1, d1), "旗 1 で 3 名の外の規則の宣戦をした");
    }
}

/// <summary>(1545) c173un 計器 formation2_s の規則の範囲が UnificationCandidate と同じ口（Formations.InUnificationScope）を読む番人（Instruments の大域の状態を触る＝Instruments の束）。
/// 突然変異 μ2（計器の口だけ旧の 3 名の絞りにする）→T3。期待は手で書いた規則の名と国の名。</summary>
[Collection("Instruments")]
public class UnificationScopeInstrumentTests
{
    private const ulong Seed = 7UL;

    private static string[][] Rows(double v1)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_unsc_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("formation2_s");
        var (sim, _, _) = UnificationScopeTests.Board(v1);
        try { Instruments.Quarter(sim, Seed, 0); }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var f = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"formation2_s{Seed}.tsv"));
        Assert.Equal(Instruments.Formation2HeaderText.Split('\t'), f[0].Split('\t'));
        return [.. f.Skip(1).Select(l => l.Split('\t'))];
    }

    [Fact]
    public void T3_計器formation2_sは旗0で3名の外の規則の行を書き旗1では書かない()
    {
        var h = Instruments.Formation2HeaderText.Split('\t');
        int fn = Array.IndexOf(h, "nation"), fr = Array.IndexOf(h, "rule"), fneed = Array.IndexOf(h, "need");
        var r0 = Rows(0);
        Assert.Contains(r0, x => x[fn] == "スウェーデン" && x[fr] == "スカンジナビア" && x[fneed] == "3");   // 必要州 3（ストックホルム・コペンハーゲン・クリスチャニア）
        var r1 = Rows(1);
        Assert.DoesNotContain(r1, x => x[fr] == "スカンジナビア");
    }
}
