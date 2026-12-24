using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1681) c202uw：統一の宣戦の門（Formations.UnificationWarBlock）に、緊張の道（AI が緊張を上げる前の判定）と同じ勝ち目の判定
/// （WarOutlook の WinShare＞0.5 かつ WorthFighting）を掛ける道（旗は消した・旧の道は突然変異で見る）の単体の機構の試験。
/// 盤面は試験の中で置く＝独の 6 邦・統一の門（ナショナリズムの取り分）だけを 0 に置き、攻め手（ライン諸邦）と標的の Military を試験が置く。
/// 期待値は盤面に置いた兵の大小と手で書いた理由の字（〈勝ち目なし〉）から書く＝エンジンの WarOutlook の値を期待値に写さない。
/// 統一の門だけは AI の係数（c）とプレイヤーの係数（自国の Coef）の両方に試験が明示して置く。</summary>
public class UnificationWarOutlookTests
{
    private static readonly string[] German = ["ライン諸邦", "ヴュルテンベルク", "バイエルン", "ザクセン", "ハノーファー", "プロイセン"];

    internal static (MultiNationSim sim, Power rhine, Coefficients c, List<Power> sorted) Board(double rhineMil, double targetMil)
    {
        var sim = new MultiNationSim([.. WorldData.Nations().Where(n => German.Contains(n.Name))], 7UL, _ => new NullAgent());
        var c = new Coefficients { UnificationNatioShare = new Share(0.0) };
        var rhine = sim.Diplomacy.Powers.First(p => p.BaseName == "ライン諸邦");
        foreach (var p in sim.Diplomacy.Powers) p.IsPlayer = p != rhine;   // AI の決定に入るのはライン諸邦だけ
        rhine.Nation!.Coef.UnificationNatioShare = new Share(0.0);   // プレイヤーの動詞は自国の係数を読む＝同じ門を開ける
        var rule = Formations.UnificationCandidate(sim.Diplomacy, rhine, rhine.Nation!, c);
        Assert.NotNull(rule);   // 盤面の前提＝候補が立つ
        var targets = Formations.UnificationTargets(sim.Diplomacy, rhine, rule!);
        Assert.True(targets.Count >= 2, $"盤面の前提＝標的が 2 つ以上（{targets.Count}）");
        rhine.Military = rhineMil;
        foreach (var t in targets) t.Military = targetMil;
        rhine.WarExhaustion = 0; foreach (var t in targets) t.WarExhaustion = 0;
        var sorted = targets.OrderBy(t => t.Military).ThenBy(t => t.Id).ToList();
        foreach (var t in sorted)
        {
            Assert.False(sim.Diplomacy.IsAtWar(rhine, t)); Assert.False(sim.Diplomacy.HasAlliance(rhine, t));   // 盤面の前提＝旧の 4 つの門は通る
            Assert.True(sim.Diplomacy.LandBattleHappens(rhine, t, c), $"盤面の前提＝{t.BaseName} と陸で接する（接触なしは勝ち目 0.5）");
        }
        return (sim, rhine, c, sorted);
    }

    [Fact]
    public void U1_勝ち目の無い攻め手はHopelessでAIは宣戦しない()   // ①
    {
        var (sim, rhine, c, sorted) = Board(1.0, 100.0);
        var d = sim.Diplomacy;
        foreach (var t in sorted) Assert.Equal(Formations.UnificationBlock.Hopeless, Formations.UnificationWarBlock(d, rhine, sorted, t, c));
        d.TryUnificationWars(c);
        Assert.DoesNotContain(sorted, t => d.IsAtWar(rhine, t));
    }

    [Fact]
    public void U2_勝ち目のある攻め手はNoneで最も弱い標的へ宣戦する()   // ②
    {
        var (sim, rhine, c, sorted) = Board(100.0, 1.0);
        var d = sim.Diplomacy;
        foreach (var t in sorted) Assert.Equal(Formations.UnificationBlock.None, Formations.UnificationWarBlock(d, rhine, sorted, t, c));
        d.TryUnificationWars(c);
        Assert.Equal([sorted[0]], sorted.Where(t => d.IsAtWar(rhine, t)).ToList());
    }

    [Fact]
    public void U3_プレイヤーの動詞も同じ盤面で勝ち目なしを返し宣戦できない()   // ③
    {
        var (sim, rhine, _, sorted) = Board(1.0, 100.0);
        rhine.IsPlayer = true;   // プレイヤーの国（AI の決定からは外れる）
        var w = rhine.Nation!;
        foreach (var t in sorted)
        {
            Assert.False(w.CanUnificationWar(t, out string why));
            Assert.Equal("勝ち目なし", why);
            Assert.True(w.PlanInvade(t, unify: true));   // 予定を置いても、門が閉じていれば歩で何も起きず予定は消える
            sim.Diplomacy.TryUnificationWars(rhine.Nation!.Coef);
            Assert.Null(rhine.PendingInvade);
        }
        Assert.DoesNotContain(sorted, t => sim.Diplomacy.IsAtWar(rhine, t));
        var (sim2, rhine2, _, sorted2) = Board(100.0, 1.0);   // 対照：勝ち目のある盤面では許す
        rhine2.IsPlayer = true;
        Assert.True(rhine2.Nation!.CanUnificationWar(sorted2[0], out string ok), $"勝ち目のある盤面で許さない（理由 {ok}）");
        Assert.Equal("", ok);
    }

    /// <summary>プレイヤーの統一の宣戦は予定を置くだけで、AI と同じ四半期の歩で 1 本だけ出る（旧は押した瞬間に何本でも宣戦した）。</summary>
    [Fact]
    public void U7_プレイヤーの統一の宣戦は四半期の歩で後の1本だけ出る()
    {
        var (sim, rhine, c, sorted) = Board(100.0, 1.0);
        var d = sim.Diplomacy; var w = rhine.Nation!;
        foreach (var p in d.Powers) { p.IsPlayer = p == rhine; if (p != rhine) p.LandSurplus = -1; }   // 他国の侵略は閉じる
        Assert.True(w.PlanInvade(sorted[0], unify: true));
        Assert.True(w.PlanInvade(sorted[1], unify: true));   // 2 回目＝相手の置き換え
        Assert.DoesNotContain(sorted, t => d.IsAtWar(rhine, t));   // 押した時は起きない
        typeof(Diplomacy).GetMethod("DiplomacyAI", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(d, [c]);
        Assert.DoesNotContain(sorted, t => d.IsAtWar(rhine, t));   // 侵略の歩は統一の相手の予定を使わない
        Assert.NotNull(rhine.PendingInvade);
        int log0 = d.Log.Count;
        d.TryUnificationWars(c);
        Assert.Equal([sorted[1]], sorted.Where(t => d.IsAtWar(rhine, t)).ToList());
        Assert.Null(rhine.PendingInvade);
        Assert.Contains(Enumerable.Range(log0, d.Log.Count - log0), i => d.Log.Records[i].Form == EventForm.UnificationWar);
        d.TryUnificationWars(c);   // 予定が無い四半期は何も出さない
        Assert.Equal([sorted[1]], sorted.Where(t => d.IsAtWar(rhine, t)).ToList());
    }

    /// <summary>侵略として置いた予定は、統一の宣戦の門が開いていても統一の宣戦にならない（押した動詞だけが動く）。</summary>
    [Fact]
    public void U8_侵略の予定は統一の宣戦に化けない()
    {
        var (sim, rhine, c, sorted) = Board(100.0, 1.0);
        var d = sim.Diplomacy; var w = rhine.Nation!;
        rhine.IsPlayer = true;
        Assert.True(w.CanUnificationWar(sorted[0], out string why), why);   // 前提：統一の門は開いている
        Assert.True(w.PlanInvade(sorted[0]));
        d.TryUnificationWars(c);
        Assert.DoesNotContain(sorted, t => d.IsAtWar(rhine, t));
        Assert.Null(rhine.PendingInvade);
        Assert.True(w.PlanInvade(sorted[0], unify: true));   // 対照：統一の宣戦として置けば出る
        d.TryUnificationWars(c);
        Assert.True(d.IsAtWar(rhine, sorted[0]));
    }

    [Fact]
    public void U5_兵が勝っても投射の門WorthFightingが閉じればHopeless()   // μ2 の番人
    {
        var (sim, rhine, c, sorted) = Board(100.0, 1.0);
        var d = sim.Diplomacy;
        Assert.Equal(Formations.UnificationBlock.None, Formations.UnificationWarBlock(d, rhine, sorted, sorted[0], c));   // 対照：投射の門が開いていれば通る
        c.DefendProjectionMin = 1e9;   // 盤面：投射が両向きとも門の下＝WorthFighting は偽（勝ち目の比は変えない）
        Assert.True(d.WarOutlook(rhine, sorted[0], c).WinShare > 0.5, "盤面の前提＝兵の比では勝つ");
        Assert.False(d.WorthFighting(rhine, sorted[0], c), "盤面の前提＝投射の門が閉じる");
        foreach (var t in sorted) Assert.Equal(Formations.UnificationBlock.Hopeless, Formations.UnificationWarBlock(d, rhine, sorted, t, c));
        d.TryUnificationWars(c);
        Assert.DoesNotContain(sorted, t => d.IsAtWar(rhine, t));
    }

    [Fact]
    public void U6_最も弱い標的に勝ち目が無ければ飛ばして勝ち目のある次の標的へ宣戦する()   // §0-4：WinShare は Military に単調でない（陸の熟練）
    {
        var (sim, rhine, c, sorted) = Board(10.0, 5.0);
        var d = sim.Diplomacy;
        var weakest = sorted[0];
        weakest.Military = 4.0; weakest.ArmySkillMul = 100.0;   // Military は最も小さいが陸軍力は最も大きい（並びは Military の順のまま）
        var order = sorted.OrderBy(t => t.Military).ThenBy(t => t.Id).ToList();
        Assert.Same(weakest, order[0]);   // 盤面の前提＝最も弱い（Military）標的
        Assert.Equal(Formations.UnificationBlock.Hopeless, Formations.UnificationWarBlock(d, rhine, order, weakest, c));
        Assert.Equal(Formations.UnificationBlock.None, Formations.UnificationWarBlock(d, rhine, order, order[1], c));
        d.TryUnificationWars(c);
        Assert.False(d.IsAtWar(rhine, weakest), "勝ち目の無い最も弱い標的へ宣戦した");
        Assert.Equal([order[1]], order.Where(t => d.IsAtWar(rhine, t)).ToList());
    }

    [Fact]
    public void U7_門は外交の歩のProjectionの表を埋めない()   // ProjectionBypass の番人（門が他の読み手の値を変えない）
    {
        var (sim, rhine, c, sorted) = Board(100.0, 1.0);
        var d = sim.Diplomacy;
        var fld = typeof(Diplomacy).GetField("_projStep", BindingFlags.NonPublic | BindingFlags.Instance)!;
        using (new Diplomacy.ProjectionStep(d))
        {
            var table = (Dictionary<long, double>)fld.GetValue(d)!;
            Assert.Empty(table);
            foreach (var t in sorted) Assert.Equal(Formations.UnificationBlock.None, Formations.UnificationWarBlock(d, rhine, sorted, t, c));
            Assert.Empty(table);   // 門は表を埋めない
            Assert.Same(table, fld.GetValue(d));   // 門の後は歩の表へ戻る
            d.Projection(rhine, sorted[0], c);
            Assert.Single(table);   // 対照：歩の中の読みは表を埋める
        }
    }
}

/// <summary>(1681) c202uw 計器 unifwar_s の末の列（winShare・worth・milA・milT・outCode）の番人（Instruments の大域の状態を触る＝Instruments の束）。
/// 旗 0 でも計器が開いていればエンジンが勝ち目を求めて渡す＝旧と新の判定を同じ盤面で並べる。期待は盤面に置いた兵の大小から書く。</summary>
[Collection("Instruments")]
public class UnificationWarOutlookInstrumentTests
{
    private static readonly string[] German = ["ライン諸邦", "ヴュルテンベルク", "バイエルン", "ザクセン", "ハノーファー", "プロイセン"];
    private const ulong Seed = 7UL;

    private static List<string[]> Rows(out string[] h)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_unifo_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("unifwar_s");
        var sim = new MultiNationSim([.. WorldData.Nations().Where(n => German.Contains(n.Name))], Seed, _ => new NullAgent());
        try
        {
            var c = new Coefficients { UnificationNatioShare = new Share(0.0) };
            var rhine = sim.Diplomacy.Powers.First(p => p.BaseName == "ライン諸邦");
            foreach (var p in sim.Diplomacy.Powers) p.IsPlayer = p != rhine;
            var rule = Formations.UnificationCandidate(sim.Diplomacy, rhine, rhine.Nation!, c);
            Assert.NotNull(rule);
            var targets = Formations.UnificationTargets(sim.Diplomacy, rhine, rule!);
            rhine.Military = 1.0; foreach (var t in targets) t.Military = 100.0;   // 勝ち目なし
            rhine.WarExhaustion = 0;
            sim.Diplomacy.TryUnificationWars(c);
            Instruments.Quarter(sim, Seed, 0);
        }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var u = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"unifwar_s{Seed}.tsv"));
        h = u[0].Split('\t');
        Assert.Equal(Instruments.UnifWarHeaderText.Split('\t'), h);
        int ia = Array.IndexOf(h, "attacker");
        return u.Skip(1).Select(l => l.Split('\t')).Where(x => x[ia] == "ライン諸邦").ToList();
    }

    [Fact]
    public void UI_勝ち目の列と重ねた判定を旧と新で並べる()
    {
        var rows = Rows(out var h);
        int ie = Array.IndexOf(h, "engineCode"), inew = Array.IndexOf(h, "newCode"), io = Array.IndexOf(h, "outCode"),
            iw = Array.IndexOf(h, "winShare"), iv = Array.IndexOf(h, "worth"), ima = Array.IndexOf(h, "milA"), imt = Array.IndexOf(h, "milT");
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        int checkedRows = 0;
        foreach (var x in rows)
        {
            Assert.Equal(h.Length, x.Length);
            Assert.Equal(1.0, double.Parse(x[ima], inv)); Assert.Equal(100.0, double.Parse(x[imt], inv));   // 計器が自分で読んだ兵
            if (x[inew] != "0") continue;
            checkedRows++;
            Assert.True(double.Parse(x[iw], inv) < 0.5, $"兵 1 対 100 で勝ち目 {x[iw]}");
            Assert.Equal("1", x[iv]);   // 隣り合う邦＝投射の門は開く
            Assert.Equal("5", x[io]);   // 新の規則に勝ち目を重ねると塞ぐ
            Assert.Equal("5", x[ie]);   // エンジンは outCode（勝ち目を重ねた判定）
        }
        Assert.True(checkedRows >= 1, $"対照：旧の門を通る評価の行 ≧1（{checkedRows}）");
    }
}
