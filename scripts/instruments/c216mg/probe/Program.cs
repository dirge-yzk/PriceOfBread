// (1727) c216mg §0 の道の数え（使い捨て・エンジンを変えない・外から 1 四半期ずつ回して w.Factions と年表を読むだけ）
// 呼び方：probe <種,...> [四半期=668]   出力：標準出力に種ごとの表
using PriceOfBread.SimCore;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var seeds = args[0].Split(',').Select(ulong.Parse).ToArray();
int quarters = args.Length > 1 ? int.Parse(args[1]) : Coefficients.GameQuarters;
var outs = new string[seeds.Length];
Parallel.For(0, seeds.Length, k => outs[k] = RunOne(seeds[k], quarters));
foreach (var o in outs) Console.Write(o);

static string RunOne(ulong seed, int quarters)
{
    var sim = new MultiNationSim(WorldData.Nations(), seed, _ => new UtilityAgent());
    foreach (var n in sim.Nations) n.TelemetryEnabled = false;
    sim.StartWarmup();
    var log = sim.Diplomacy.Log;
    int logPos = log.Records.Count;
    // 前の四半期の終わりの写し：国ごとに 名前→(勢力, 結束)
    var prev = new Dictionary<World, Dictionary<string, (FactionState F, double Coh)>>();
    var prev2 = new Dictionary<World, Dictionary<string, (FactionState F, double Coh)>>();
    var pairCount = new Dictionary<(string S, string B), int>();
    var smallSeen = new HashSet<string>();
    var cause = new Dictionary<FactionState, string>();   // 結束 0 の理由（merge／revolt）
    var path = new Dictionary<string, int>();
    var pathRepeat = new Dictionary<string, int>();
    long lines = 0, zeroQ = 0, zeroNoLine = 0, suppRevolt = 0, cohOne = 0, coh08 = 0, facQ = 0; double maxCoh = 0;
    var linesByDecade = new SortedDictionary<int, int>();
    var prevSize = new Dictionary<FactionState, double>();
    var lastQ = new Dictionary<(string, string), int>(); var gapC = new SortedDictionary<string, int>(); var gapA = new SortedDictionary<string, int>();
    string Bk(int g) => g <= 1 ? "1" : g == 2 ? "2" : g <= 4 ? "3-4" : g <= 8 ? "5-8" : g <= 20 ? "9-20" : ">20";
    var zeroRun = new Dictionary<FactionState, int>(); int maxZeroRun = 0;
    void Inc(Dictionary<string, int> d, string k) => d[k] = d.GetValueOrDefault(k) + 1;
    for (int q = 0; q < quarters; q++)
    {
        sim.StepQuarter();
        var cur = new Dictionary<World, Dictionary<string, (FactionState F, double Coh)>>();
        var sizeNow = new Dictionary<FactionState, double>();
        foreach (var n in sim.Nations)
        {
            var w = n.World; var d = new Dictionary<string, (FactionState, double)>();
            foreach (var f in w.Factions) { if (!w.Regions.Contains(f.Region)) continue; d.TryAdd(Factions.DisplayName(f), (f, f.Cohesion)); sizeNow[f] = f.Size; }
            cur[w] = d;
        }
        var linedSmall = new HashSet<FactionState>();
        var recs = log.Records;
        for (int i = logPos; i < recs.Count; i++)
        {
            var r = recs[i];
            if (r.Form != EventForm.FactionsMerged) continue;
            string s = r.Args[0]!.ToString()!, b = r.Args[1]!.ToString()!;
            lines++; int dec = r.Year / 10 * 10; linesByDecade[dec] = linesByDecade.GetValueOrDefault(dec) + 1;
            World? w = null; foreach (var kv in cur) if (kv.Value.ContainsKey(s)) { w = kv.Key; break; }
            bool repeat = pairCount.ContainsKey((s, b));
            pairCount[(s, b)] = pairCount.GetValueOrDefault((s, b)) + 1;
            string p;
            if (w is null) p = "x_見つからない";
            else
            {
                var fc = cur[w][s].F; linedSmall.Add(fc); cause[fc] = "merge";
                if (!prev.TryGetValue(w, out var pw)) p = "w_新しい国";
                else if (!pw.TryGetValue(s, out var ps))
                {
                    bool other = false; foreach (var kv in prev) if (kv.Key != w && kv.Value.ContainsKey(s)) other = true;
                    p = other ? "d_国を移った" : (smallSeen.Contains(s) ? "a_消えて作り直し" : "0_初めて（新しい勢力）");
                }
                else if (!ReferenceEquals(ps.F, fc)) p = "z_別の物";
                else if (ps.Coh == 0.0) p = "y_頭で0なのに行";
                else if (pairCount.ContainsKey((b, s))) { var bf = cur[w].TryGetValue(b, out var bb) ? bb.F : null; bool sStale = prevSize.TryGetValue(fc, out var ps0) && ps0 == fc.Size; bool bStale = bf is not null && prevSize.TryGetValue(bf, out var pb0) && pb0 == bf.Size; p = "c_大小の反転" + (sStale ? "_小が古い大きさ" : "") + (bStale ? "_大が古い大きさ" : "") + (bf is not null && fc.Size > 0 && bf.Size / fc.Size < 1.05 ? "_差5%未満" : ""); }
                else if (smallSeen.Contains(s)) p = "b_持ち直し（前の四半期に吸われていない）";
                else p = "0_初めて（続く勢力）";
            }
            if (p.StartsWith("c_") && lastQ.TryGetValue((b, s), out var lq)) { var k2 = Bk(q - lq); gapC[k2] = gapC.GetValueOrDefault(k2) + 1; }
            if (p.StartsWith("a_") && lastQ.TryGetValue((s, b), out var la)) { var k3 = Bk(q - la); gapA[k3] = gapA.GetValueOrDefault(k3) + 1; }
            lastQ[(s, b)] = q;
            Inc(path, p); if (repeat) Inc(pathRepeat, p);
            smallSeen.Add(s);
        }
        logPos = recs.Count;
        foreach (var kv in cur)
        {
            prev.TryGetValue(kv.Key, out var pw);
            foreach (var (name, (f, coh)) in kv.Value)
            {
                facQ++;
                if (coh > maxCoh) maxCoh = coh;
                if (coh == 1.0) cohOne++;
                if (coh >= 0.8) coh08++;
                if (coh == 0.0)
                {
                    zeroQ++;
                    int run = zeroRun.GetValueOrDefault(f) + 1; zeroRun[f] = run; if (run > maxZeroRun) maxZeroRun = run;
                    if (!linedSmall.Contains(f))
                    {
                        zeroNoLine++;
                        bool wasZero = pw is not null && pw.TryGetValue(name, out var pv) && ReferenceEquals(pv.F, f) && pv.Coh == 0.0;
                        if (!wasZero) cause[f] = "revolt";   // 行なしで 0 になった＝蜂起の使い切り（推）
                        else if (cause.GetValueOrDefault(f) == "revolt") suppRevolt++;   // 蜂起で 0 の後に吸われ、行が止まった（推）
                    }
                }
                else zeroRun.Remove(f);
            }
        }
        prev2 = prev; prev = cur; prevSize = sizeNow;
    }
    var sb = new System.Text.StringBuilder();
    sb.AppendLine($"== 種 {seed}（{quarters} 四半期・旗 FactionMergeOnce={new Coefficients().FactionMergeOnce}・FactionMergeAbsorb={new Coefficients().FactionMergeAbsorb}）");
    sb.AppendLine($"合流の行 {lines}・組の数 {pairCount.Count}・同じ組の最大 {(pairCount.Count > 0 ? pairCount.Values.Max() : 0)}・2 回以上の組 {pairCount.Values.Count(v => v >= 2)}（割合 {(pairCount.Count > 0 ? (double)pairCount.Values.Count(v => v >= 2) / pairCount.Count : 0):F3}）・くり返しの行 {pairCount.Values.Sum(v => v - 1)}");
    foreach (var kv in pairCount.OrderByDescending(kv => kv.Value).Take(3)) sb.AppendLine($"  上位の組 {kv.Key.S} → {kv.Key.B} {kv.Value}");
    sb.AppendLine("道ごとの行（全部／そのうち同じ組の 2 回目以降）：");
    foreach (var kv in path.OrderBy(kv => kv.Key)) sb.AppendLine($"  {kv.Key}\t{kv.Value}\t{pathRepeat.GetValueOrDefault(kv.Key)}");
    sb.AppendLine($"継ぎ足し（四半期の終わりに結束 0 の勢力×四半期＝吸われた側の移し・蜂起を含む）{zeroQ}・行なしの 0 {zeroNoLine}・蜂起の 0 の後に吸われて行が止まった（推）{suppRevolt}・同じ勢力が続けて 0 の最長 {maxZeroRun} 四半期");
    sb.AppendLine($"勢力×四半期 {facQ}・結束 1.0 ちょうど（Clamp01 に当たった）{cohOne}・結束 0.8 以上 {coh08}・最大の結束 {maxCoh:R}");
    sb.AppendLine("反転の間隔（逆向きの前の行から）：" + string.Join(" ", gapC.Select(kv => $"{kv.Key}:{kv.Value}")));
    sb.AppendLine("作り直しの間隔（同じ組の前の行から）：" + string.Join(" ", gapA.Select(kv => $"{kv.Key}:{kv.Value}")));
    sb.AppendLine("10 年ごとの行：" + string.Join(" ", linesByDecade.Select(kv => $"{kv.Key}:{kv.Value}")));
    return sb.ToString();
}
