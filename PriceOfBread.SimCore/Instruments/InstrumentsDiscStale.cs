namespace PriceOfBread.SimCore;

// (1654) c196dr 計器 discstale_s：発見の判定の段の頭（MultiNationSim.ForEachDiscoveryStep の頭）で、州の解禁の表（Region.Discovered）が
// 自国の配列でない州と、その印（他国の書く物を読む国の組）を数える。事前登録 measurements/m1654_20261206_prereg_dr.txt [6]。
// 世界は変えない（エンジンの欄に書かない・乱数を引かない・エンジンの関数を呼ばない＝自分で突き合わせる・(1659) エンジンの印の述語は消した＝別の実装は試験の側の DiscoveredFollowsOwnerTests.StaleReaders）。
// 表を選ばない時は積まない（置き場 DiscStaleAccs に鍵を作らない）。
// 列 call＝この計器が数える通しの呼びの番号・quarterAbs＝通しの四半期（Tick÷1 四半期の日数・暦の四半期ではない）。
public static partial class Instruments
{
    internal const string DiscStaleHeaderText = "kind\tcall\tquarterAbs\tyear\tnation\tregion\tpointsTo\tnations\tstaleNations\tstaleRegions\tdeadRegions\tnullRegions\tsharedNations";

    sealed class DiscStaleAcc { public int Calls; public readonly System.Collections.Generic.List<string> Rows = new(); }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, DiscStaleAcc> DiscStaleAccs = new();

    /// <summary>発見の判定の段の頭（全ての国の判定の前）から。Q 行を 1 本と、他国か消えた国の配列を指す州ごとに R 行を 1 本。</summary>
    internal static void DiscStaleObserve(MultiNationSim sim)
    {
        if (!On || !Wants("discstale_s")) return;
        var acc = DiscStaleAccs.GetValue(sim, _ => new DiscStaleAcc());
        int call = ++acc.Calls;
        var nations = sim.Nations;
        int n = nations.Count;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        int year = n > 0 ? nations[0].World.Year : 0;
        int qAbs = n > 0 ? Calendar.QuarterIndexOfTick(nations[0].World.Tick) : 0;
        var mark = new bool[n];
        int staleRegions = 0, deadRegions = 0, nullRegions = 0, shared = 0;
        var rRows = new System.Collections.Generic.List<string>();
        for (int i = 0; i < n; i++)
        {
            var a = nations[i].World.Discovered;
            for (int k = 0; k < n; k++)
                if (k != i && ReferenceEquals(nations[k].World.Discovered, a)) { if (!mark[i]) shared++; mark[i] = true; break; }
        }
        for (int j = 0; j < n; j++)
        {
            var w = nations[j].World;
            foreach (var r in w.Regions)
            {
                var d = r.Discovered;
                if (d is null) { nullRegions++; continue; }
                if (ReferenceEquals(d, w.Discovered)) continue;
                int owner = -1;
                for (int k = 0; k < n; k++) if (ReferenceEquals(nations[k].World.Discovered, d)) { owner = k; break; }
                if (owner >= 0) { staleRegions++; mark[j] = true; mark[owner] = true; }
                else deadRegions++;
                rRows.Add(string.Join('\t', "R", call.ToString(inv), qAbs.ToString(inv), year.ToString(inv), NameOf(w), r.Name,
                    owner >= 0 ? NameOf(nations[owner].World) : "dead", "nan", "nan", "nan", "nan", "nan", "nan"));
            }
        }
        int staleNations = 0;
        foreach (bool b in mark) if (b) staleNations++;
        acc.Rows.Add(string.Join('\t', "Q", call.ToString(inv), qAbs.ToString(inv), year.ToString(inv), "*", "*", "*", n.ToString(inv),
            staleNations.ToString(inv), staleRegions.ToString(inv), deadRegions.ToString(inv), nullRegions.ToString(inv), shared.ToString(inv)));
        acc.Rows.AddRange(rRows);
    }

    /// <summary>試合の終わり（<see cref="Close"/>）：表を書いて置き場を空にする。</summary>
    static void DiscStaleTable(Sink sk, MultiNationSim sim)
    {
        if (!DiscStaleAccs.TryGetValue(sim, out var acc)) return;
        using var wr = Open("discstale", sk.Seed);
        wr.WriteLine(DiscStaleHeaderText);
        foreach (var line in acc.Rows) wr.WriteLine(line);
        DiscStaleAccs.Remove(sim);   // 2 度目の閉じで空の表に書き直さない
    }
}
