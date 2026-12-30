using PriceOfBread.SimCore;
using System;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(336) 流れG ② 系統×段階の番人（★(344) 点火・旧の旗 DiscoveryTierGate は 2026-10-18 に焼き込み）。
/// 形は AI の推奨〈引きなし・判定は各系統の次の段だけ〉に 作者 2026-10-02「すべて推奨でよい。」（(177)）。辺の表 8 本（腕 B）は AI の推奨に 作者 2026-10-15「特に違和感はないです。これでいきましょう。」（出典の頁は未確認・★(627) 承認はこの 8 本だけ＝後から足した電解の辺と (621) の共産主義 ← 社会主義は AI の推奨・確証なし）：前提の行がまだの国ではその行を判定しない（点数 0）・飛ばして先の段を解禁しない。
/// 期待値は表（<see cref="Catalog.DiscoveryAfter"/>）から作らない＝下の辺の一覧（史実の依存の順・事前登録 measurements/ln_20261015_prereg.txt [1] の表と同じ手書き）と、
/// 解禁の順序（k 回の判定で段 k までしか開かない）の関係で書く。</summary>
public class DiscoveryTierTests
{
    /// <summary>辺の一覧（子の行, 前提の行）＝★(344) 腕 B の 8 本（事前登録 [14-3]＝[1] の 20 本から 12 本を外した）。表の記入ミス（辺の取り違え・抜け）を止める手書きの写し。</summary>
    private static readonly (string Child, string Parent)[] Edges =
    [
        ("内燃機関", "蒸気機関"),
        ("装甲艦", "汽船"), ("弩級戦艦", "装甲艦"),
        ("戦車", "内燃機関"), ("軍用機", "内燃機関"), ("自動車", "内燃機関"),
        ("自転車", "加硫ゴム"),
        ("ラジオ", "電化製品"),
        ("共産主義", "社会主義"),   // ★(621) 線 inst：『共産党宣言』1848 が社会主義を批判的に継ぐ（制度と思想の行の前提の辺・1本だけ）
        ("電解", "石炭火力"),   // ★2026-10-23 (493)：塩水の電解は石炭火力の電力が先に要る（ソーダ灰の並存レシピ）
    ];

    private static int Row(string name) => System.Array.FindIndex(Catalog.Discoveries, d => d.Name == name);

    /// <summary>手書きの辺から数えた段（根＝1）＝表の <see cref="Catalog.DiscoveryTier"/> と別の出所。</summary>
    private static int TierByEdges(string name)
    {
        int t = 1;
        while (System.Array.Find(Edges, e => e.Child == name) is { Child: not null } e) { name = e.Parent; t++; }
        return t;
    }

    /// <summary>(1793) c236sq 盤面の前提（㊴・軌道に依る前提）：助走なしの盤面は world の開幕の在庫（州ごとに 180 前後の抽象の値）のまま 1 四半期目を回す。在庫の差 1−√(在庫÷目標) の木では
    /// この山が 1 四半期目で値段を帯の床の近くへ落とし（清の銅＝参照の 1%・作り手が止まる）、盤面の前提が崩れる（ゲームは助走の 1 四半期目の後に開幕の解きで在庫を目標に置く）。
    /// 試しの盤面で 1 四半期を回して需要を読み、同じ種の新しい盤面の在庫を開幕の解き（Simulation.SolveOpeningStockCredit）と同じ規則＝目標（TargetStockOf(需要)）に置く。戻り値＝置いた市場の数。</summary>
    internal static int OpeningStockAtTarget(MultiNationSim probe, MultiNationSim sim)
    {
        int n = 0;
        for (int i = 0; i < sim.Nations.Count; i++)
        {
            var wp = probe.Nations[i].World; var ws = sim.Nations[i].World;
            for (int r = 0; r < ws.Regions.Count; r++)
                for (int g = 0; g < ws.Regions[r].Markets.Length; g++)
                {
                    var ms = ws.Regions[r].Markets[g];
                    double t = MarketFlow.TargetStockOf(ws.Coef, wp.Regions[r].Markets[g].LastDemand);
                    ms.PrevStock += t - ms.Stock; ms.Stock = t; n++;
                }
        }
        return n;
    }

    private static MultiNationSim Board(ulong seed = 7, Coefficients? coef = null)
    {
        var sim = coef is null ? new MultiNationSim(WorldData.Nations(), seed, _ => new UtilityAgent())
                               : new MultiNationSim(WorldData.Nations(), seed, _ => new UtilityAgent(), coef);
        sim.StepQuarter();
        return sim;
    }

    private static World Nation(MultiNationSim sim, string name)
        => sim.Nations.Find(n => n.World.SelfPower?.BaseName == name)?.World ?? throw new Xunit.Sdk.XunitException($"{name} が居ない");

    [Fact]
    public void 既定は点火で表の辺は手書きの一覧と一致し木で輪が無い()
    {
        var fromTable = Catalog.Discoveries.Where(d => d.After.Length > 0).Select(d => (d.Name, d.After)).OrderBy(x => x.Name, System.StringComparer.Ordinal).ToArray();
        var byHand = Edges.OrderBy(x => x.Child, System.StringComparer.Ordinal).ToArray();
        Assert.Equal(byHand.Select(x => (x.Child, x.Parent)).ToArray(), fromTable);
        for (int r = 0; r < Catalog.Discoveries.Length; r++)
        {
            string n = Catalog.Discoveries[r].Name;
            Assert.Equal(TierByEdges(n), Catalog.DiscoveryTier(r));
            Assert.Equal(Catalog.DiscoveryAfter[r] < 0, Catalog.Discoveries[r].After.Length == 0);
            if (Catalog.DiscoveryAfter[r] >= 0) Assert.Equal(Catalog.Discoveries[Catalog.DiscoveryAfter[r]].Name, Catalog.Discoveries[r].After);
        }
        Assert.Equal(2, Catalog.DiscoveryTier(Row("ラジオ")));   // 電化製品→ラジオ
        Assert.Equal(3, Catalog.DiscoveryTier(Row("弩級戦艦")));   // 汽船→装甲艦→弩級戦艦
        Assert.Equal(3, Catalog.DiscoveryTier(Row("戦車")));       // 蒸気機関→内燃機関→戦車
        Assert.Equal(Row("蒸気機関"), Catalog.DiscoveryLine(Row("軍用機")));
        Assert.Equal(1, Catalog.DiscoveryTier(Row("機関車")));     // 機関車・汽船は根（(338) [15]＝伝わりの道を直してから辺を戻す）
        // 開幕の既知の発見（world.json）は前提を飛ばさない（既知の行の前提も既知）
        foreach (var n in WorldData.Nations())
            foreach (var name in n.KnownDiscoveries)
            {
                int r = Row(name);
                Assert.True(r >= 0, $"{n.Name}：{name} が表に無い");
                int a = Catalog.DiscoveryAfter[r];
                if (a >= 0) Assert.True(n.KnownDiscoveries.Contains(Catalog.Discoveries[a].Name), $"{n.Name}：開幕の既知 {name} の前提 {Catalog.Discoveries[a].Name} が既知でない");
            }
    }

    /// <summary>前提がまだの行は、接触が最大・技術が十分でも点数 0 で解禁しない。前提の行がある国は前提の無い行と同じ点数。
    /// ★(344) 機関車の辺を外した（腕 B）ので、内燃機関 ← 蒸気機関で試す。</summary>
    [Fact]
    public void 前提がまだの行は判定せず前提が開いた次の判定で開く()
    {
        var sim = Board();
        var w = Nation(sim, "清");
        int steam = Row("蒸気機関"), child = Row("内燃機関");
        w.Discovered[steam] = false; w.Discovered[child] = false;
        var contact = new double[Catalog.Discoveries.Length]; System.Array.Fill(contact, 1e6);   // 伝わりは最大（技術力70＋伝わり70≧100）
        var view = DiscoveryPremise.OpenClock(new Discovery.WorldView(contact));   // ★(474) 技術力は最大＝時計 S＝1（W が極めて大きい）・自国の項 C＝1（Am を極小に）。旧は w.TechLevel＝20
        var on = Discovery.Evaluate(w, view, w.Coef);
        Assert.Equal(0.0, on[child].Score);
        Assert.True(on[steam].Score >= Discovery.GateScore, "前提の無い行（蒸気機関）が判定されない");
        // Step：蒸気機関だけが開き内燃機関は同じ判定では開かない（連鎖で同時に開かない）／蒸気機関が開いた次の判定で内燃機関が開く
        var w1 = Nation(Board(), "清"); w1.Discovered[steam] = false; w1.Discovered[child] = false;
        Discovery.Step(w1, view, w1.Coef);
        Assert.True(w1.Discovered[steam] && !w1.Discovered[child], "蒸気機関だけが開き内燃機関は同じ判定では開かない（連鎖で同時に開かない）");
        Discovery.Step(w1, view, w1.Coef);
        Assert.True(w1.Discovered[child], "蒸気機関が開いた次の判定で内燃機関が開く");
    }

    /// <summary>接触・技術を最大にして判定を k 回通すと、段 k までの行だけが開く（段の順に1段ずつ）＝段を飛ばした解禁が無い。期待の段は手書きの辺から数える。</summary>
    [Fact]
    public void 判定をk回通すと段k以下の行だけが開き段を飛ばさない()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 7, _ => new UtilityAgent());   // (1793) c236sq 盤面の前提（㊴）：開幕の在庫を目標に置いてから 1 四半期（OpeningStockAtTarget）
        int placed = OpeningStockAtTarget(Board(), sim);
        Assert.True(placed >= 1000, $"対照：在庫を置いた市場 {placed}");
        sim.StepQuarter();
        var w = Nation(sim, "清");
        for (int r = 0; r < w.Discovered.Length; r++) w.Discovered[r] = false;
        const int Sail = Catalog.SailingShipId; var sail = w.Region.Markets[Sail]; sail.LastDemand = Math.Max(1, sail.LastDemand); sail.LastProduced = Math.Max(1, sail.LastProduced); w.DiscoveryPrice![Sail] = 10 * Catalog.RefPrices[Sail];   // (fx/freightcost) 盤面の前提（軌道に依る前提）：代わられる帆船に需要と作りが在り、値段が高い。船が足りている月は商船の注文が 0 で、汽船の点が出ない＝段の話ではない
        var contact = new double[Catalog.Discoveries.Length]; System.Array.Fill(contact, 1e6);
        var view = DiscoveryPremise.OpenClock(new Discovery.WorldView(contact));   // ★(474) 技術力は最大＝時計 S＝1・自国の項 C＝1（旧は w.TechLevel＝50）
        var coef = w.Coef;
        var judged = new System.Collections.Generic.List<int>();
        for (int r = 0; r < Catalog.Discoveries.Length; r++)
            if (!Discovery.IsSpread(Catalog.Discoveries[r].Field)) judged.Add(r);   // 制度と思想は伝わりが到達＝この盤面では開かない
        for (int k = 1; k <= 5; k++)
        {
            var pre = Discovery.Evaluate(w, view, coef);   // ★(344) 判定の時点の点数（解禁済みの行は 0）
            Discovery.Step(w, view, coef);
            foreach (int r in judged)
            {
                string n = Catalog.Discoveries[r].Name;
                if (w.Discovered[r])
                {
                    Assert.True(TierByEdges(n) <= k, $"{n}：段 {TierByEdges(n)} が {k} 回目の判定で開いた");
                    var p = System.Array.Find(Edges, e => e.Child == n);
                    if (p.Child is not null) Assert.True(w.Discovered[Row(p.Parent)], $"{n}：前提 {p.Parent} が未解禁のまま解禁した（段を飛ばした）");
                }
            }
            // 清はこの盤面で代表の生産者を持つ行なら、段 k 以下は全て開く（接触と技術が最大＝点数 140 以上）
            // ★(344) 判定の後の点数でなく判定の時点の点数で読む＝辺を外した根の行（電動機など）は同じ判定で開いた投入（石炭火力）の後に点数が上がる（段とは別の依存）
            foreach (int r in judged)
            {
                if (TierByEdges(Catalog.Discoveries[r].Name) > k) continue;
                var sc = pre[r];
                if (sc.Score >= Discovery.GateScore) Assert.True(w.Discovered[r], $"{Catalog.Discoveries[r].Name}：段 {TierByEdges(Catalog.Discoveries[r].Name)} は {k} 回目までに開くはず");
            }
        }
        var last = Discovery.Evaluate(w, view, coef); string At(string n) => $"{n}＝{(w.Discovered[Row(n)] ? "開" : $"点 {last[Row(n)].Score:F1}")}";
        Assert.True(w.Discovered[Row("ラジオ")] && w.Discovered[Row("弩級戦艦")], $"5 回の判定で段 2 のラジオと最も深い段 3 の弩級戦艦まで開くはず（{At("電化製品")}・{At("ラジオ")}・{At("汽船")}・{At("装甲艦")}・{At("弩級戦艦")}）");
    }
}
