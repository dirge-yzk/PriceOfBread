using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;

namespace PriceOfBread.App;

/// <summary>新規ゲームの世界の組み立てのうち、画面の型（Avalonia）に触れない純粋な部分（試験が読める）。
/// 観戦＝画面は通常と同じで、選んだ国にも効用AIを差し、外交の IsPlayer をどの国にも立てない＝自己対戦（Runner）と同じ形の世界。</summary>
public static class SimFactory
{
    /// <summary>世界の種の既定（従来の固定値）。`--seed` を渡さない起動は全てこれ。</summary>
    public const ulong DefaultSeed = 1789UL;

    /// <summary>世界の組み立て（助走の前まで）。決定論：シードは既定 1789UL（`--seed` で替えられる）・エージェントの生成順は従来と同一。
    /// 通常＝プレイヤー国だけ NullAgent ＋ IsPlayer。観戦＝全国が UtilityAgent で IsPlayer は 1 つも立てない。</summary>
    public static MultiNationSim Make(NationConfig[] cfgs, int playerIndex, bool spectate, ulong seed = DefaultSeed)
    {
        var playerCfg = cfgs[playerIndex];
        var sim = new MultiNationSim(cfgs, seed,
            cfg => !spectate && ReferenceEquals(cfg, playerCfg) ? new NullAgent() : new UtilityAgent());
        if (!spectate) sim.Diplomacy.Powers[playerIndex].IsPlayer = true;   // 外交AIも自国を介入しない
        return sim;
    }

    /// <summary>助走済みの世界のキャッシュのファイル名。鍵＝SimCore の MVID ＋ playerIndex ＋ 助走長 ＋ 観戦かどうか（観戦の世界と通常の世界は別物＝混ぜない）＋種（既定の種は名前に出さない＝従来の鍵のまま）。</summary>
    public static string WarmCacheFileName(string mvid, int playerIndex, int warmupQuarters, bool spectate, ulong seed = DefaultSeed)
        => $"warm_{mvid}_{playerIndex}_{warmupQuarters}{(spectate ? "_obs" : "")}{(seed != DefaultSeed ? "_s" + seed.ToString(System.Globalization.CultureInfo.InvariantCulture) : "")}.pob";

    /// <summary>キャッシュを読み書きしてよいか。書き換えは MVID に入らない（POB_COEF が空白でない・POB_AGE_BANDS が空でも 11 でもない）時は、読まず書かない（遊ぶ世界と選ぶ画面で共通）。</summary>
    public static bool CacheAllowed(string? coefEnv, string? ageBandsEnv)
        => string.IsNullOrWhiteSpace(coefEnv) && (string.IsNullOrEmpty(ageBandsEnv) || ageBandsEnv == "11");
    public static bool CacheAllowedNow()
        => CacheAllowed(Environment.GetEnvironmentVariable("POB_COEF"), Environment.GetEnvironmentVariable("POB_AGE_BANDS"));

    /// <summary>SimCore の MVID（SimCore のコードと埋め込みデータが変わった時だけ変わる＝キャッシュが自動失効する。commit だけでは変わらない＝SimCore の csproj で git を読まない・2026-12-18）。</summary>
    public static string SimCoreMvid() => typeof(MultiNationSim).Assembly.ManifestModule.ModuleVersionId.ToString("N");

    /// <summary>頭の印（遊ぶ世界は POBWARM2）。互いのファイルを読み違えると印の照合で外れて組み直しへ倒れる。</summary>
    public const string BriefMagic = "POBBRIEF1";

    /// <summary>読み・書き・失敗した時に組み直す枠（遊ぶ世界のキャッシュと選ぶ画面の表が共用）。読めない・印が違う・読みが例外なら組み直し、
    /// 書けなくても致命的にしない。書きは一時の名で書いてから名を替える（途中で切れたファイルを残さない）。<paramref name="allowed"/> が偽なら読まず書かない。</summary>
    public static T LoadOrBuild<T>(string path, string magic, bool allowed, Func<T> build,
        Func<System.IO.Stream, T> read, Action<System.IO.Stream, T> write, Action<string> log, string label)
    {
        if (allowed)
        {
            try
            {
                if (System.IO.File.Exists(path))
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    using var fs = System.IO.File.OpenRead(path);
                    using var br = new System.IO.BinaryReader(fs, System.Text.Encoding.UTF8, leaveOpen: true);
                    if (br.ReadString() == magic)
                    {
                        var cached = read(fs);
                        log($"⏱ {label}から読み込み {sw.ElapsedMilliseconds}ms（{System.IO.Path.GetFileName(path)}）");
                        return cached;
                    }
                }
            }
            catch (Exception ex) { log($"{label}読み込み失敗（従来どおり組む）: {ex.Message}"); }
        }
        var built = build();
        if (allowed)
        {
            string tmp = path + ".tmp";
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
                using (var fs = System.IO.File.Create(tmp))
                using (var bw = new System.IO.BinaryWriter(fs, System.Text.Encoding.UTF8, leaveOpen: true))
                {
                    bw.Write(magic);
                    bw.Flush();
                    write(fs, built);
                }
                System.IO.File.Move(tmp, path, overwrite: true);
                log($"{label}を書いた（{System.IO.Path.GetFileName(path)}）");
                DeleteOldWarm(path, log);
            }
            catch (Exception ex)
            {
                log($"{label}書き込み失敗: {ex.Message}");
                try { System.IO.File.Delete(tmp); } catch (Exception) { }
            }
        }
        return built;
    }

    /// <summary>今書いたファイルと同じフォルダの、違う版の SimCore が書いた warm_<版>_….pob を消す（もう読まれない）。名が warm_ で始まらない物（セーブ・配置・記録）には触れない。消せなくても続ける。</summary>
    private static void DeleteOldWarm(string written, Action<string> log)
    {
        const string head = "warm_";
        string name = System.IO.Path.GetFileName(written);
        int cut = name.StartsWith(head, StringComparison.Ordinal) ? name.IndexOf('_', head.Length) : -1;
        if (cut < 0) return;
        string mine = name[..(cut + 1)];   // warm_<今の版>_
        int gone = 0;
        try
        {
            foreach (string f in System.IO.Directory.GetFiles(System.IO.Path.GetDirectoryName(written)!, head + "*.pob"))
            {
                if (System.IO.Path.GetFileName(f).StartsWith(mine, StringComparison.Ordinal)) continue;
                try { System.IO.File.Delete(f); gone++; } catch (Exception) { }
            }
        }
        catch (Exception ex) { log($"古い版の写しを数えられない: {ex.Message}"); }
        if (gone > 0) log($"古い版の写しを {gone} 個消した");
    }

    public static string BriefCacheFileName(string mvid, int warmupQuarters) => WarmCacheFileName(mvid, -1, warmupQuarters, false, DefaultSeed);

    /// <summary>国を選ぶ画面の 3 つの表（名→強さの札・名→国力・名→兵の千人）。世界は保存しない（兵は助走の前の値＝世界から読み直すと恒等にならない）。
    /// 鍵＝MVID・助走の長さ・種 1789UL（NationBrief.Opening の固定値）。2 回目からは <see cref="NationBrief.Opening"/> を呼ばない。
    /// ⚠助走の線 B で StartWarmupQuarters と遊ぶ世界のキャッシュを消す時に、この保存も同じ線で消す（選ぶ画面の待ちは構築＋1 か月になる）。</summary>
    public static (Dictionary<string, string> Ranks, Dictionary<string, double> Scores, Dictionary<string, double> Soldiers)
        OpeningBrief(string dir, NationConfig[] all, Coefficients coef,
            Func<(Dictionary<string, string> Ranks, Dictionary<string, double> Scores, Dictionary<string, double> Soldiers)>? build = null,
            Action<string>? log = null, bool? allowed = null)
    {
        string path = System.IO.Path.Combine(dir, BriefCacheFileName(SimCoreMvid(), coef.StartWarmupQuarters));
        return LoadOrBuild(path, BriefMagic, allowed ?? CacheAllowedNow(), build ?? (() => NationBrief.Opening(all, coef)),
            fs => ReadBrief(fs, all.Length), WriteBrief, log ?? BootLog.Write, "国を選ぶ画面の表をキャッシュ");
    }

    private static void WriteBrief(System.IO.Stream fs,
        (Dictionary<string, string> Ranks, Dictionary<string, double> Scores, Dictionary<string, double> Soldiers) t)
    {
        var names = t.Ranks.Keys.ToList();
        names.Sort(StringComparer.Ordinal);
        if (t.Scores.Count != names.Count || t.Soldiers.Count != names.Count) throw new InvalidOperationException("3 つの表の国の数が違う");
        using var bw = new System.IO.BinaryWriter(fs, System.Text.Encoding.UTF8, leaveOpen: true);
        bw.Write(names.Count);
        foreach (var n in names) { bw.Write(n); bw.Write(t.Ranks[n]); bw.Write(t.Scores[n]); bw.Write(t.Soldiers[n]); }
    }

    private static (Dictionary<string, string>, Dictionary<string, double>, Dictionary<string, double>) ReadBrief(System.IO.Stream fs, int expectedCount)
    {
        using var br = new System.IO.BinaryReader(fs, System.Text.Encoding.UTF8, leaveOpen: true);
        int n = br.ReadInt32();
        if (n != expectedCount) throw new System.IO.InvalidDataException($"国の数が違う（{n}≠{expectedCount}）");
        var ranks = new Dictionary<string, string>(); var scores = new Dictionary<string, double>(); var soldiers = new Dictionary<string, double>();
        for (int i = 0; i < n; i++) { string name = br.ReadString(); ranks[name] = br.ReadString(); scores[name] = br.ReadDouble(); soldiers[name] = br.ReadDouble(); }
        if (fs.Position != fs.Length) throw new System.IO.InvalidDataException("読み終わりがファイルの終わりでない");
        return (ranks, scores, soldiers);
    }

    /// <summary>内戦の陣営替え：操作国を <paramref name="oldIndex"/> から <paramref name="newIndex"/> へ移す（旧国は効用AI・新国は操作者・外交の IsPlayer も移す）。
    /// プレイヤーだけが置く意志（全国の工場の目標・宣戦の予定・補助）と、プレイヤーだけに立つ答え待ちは、AI になる旧国に残さない：
    /// 補助は 0（AI は軍需だけを自分の決めで入れ直す）・最後通牒は待ちだけを消す（次の月の開戦の門が AI どうしの道で決める）・参戦の要請は断る（内戦の只中の AI と同じ答え・要請元との緊張も同じ）。</summary>
    public static void HandOver(MultiNationSim sim, int oldIndex, int newIndex)
    {
        sim.Nations[oldIndex].SetAgent(new UtilityAgent());
        sim.Nations[newIndex].SetAgent(new NullAgent());
        foreach (var p in sim.Diplomacy.Powers) p.IsPlayer = false;
        sim.Nations[newIndex].World.SelfPower!.IsPlayer = true;
        var left = sim.Nations[oldIndex].World;
        left.GoodFactoryTarget = [];
        foreach (var r in left.Regions) foreach (var p in r.Producers) p.SubsidyRate = default;
        var me = left.SelfPower!;
        me.PendingInvade = null; me.PendingWar = null;
        while (me.PendingCallsToArms is [_, ..]) sim.Diplomacy.ResolveCallToArms(me, false, left.Coef);   // 要請は重なる＝無くなるまで断る
    }

    /// <summary>この世界は観戦か（どの国にも IsPlayer が立っていない）。セーブにも旗を足さない＝IsPlayer と操作者はシムごと往復する。</summary>
    public static bool IsSpectating(MultiNationSim sim) => !sim.Diplomacy.Powers.Any(p => p.IsPlayer);

    /// <summary>映している国が消えた後の付け直し先。まず消えた国の州（<paramref name="home"/>＝消える前に控えた州）を受け取った国（再併合の親）→無ければ生き残りで最大の国（名目GDP）。見つからなければ -1。</summary>
    public static int SuccessorIndex(MultiNationSim sim, Region? home)
    {
        if (home is not null)
            for (int i = 0; i < sim.Nations.Count; i++)
                if (sim.Nations[i].World.Regions.Contains(home)) return i;
        int best = -1; double bestV = double.NegativeInfinity;
        for (int i = 0; i < sim.Nations.Count; i++)
        {
            double v = sim.Nations[i].World.NominalGdpGoldPerMonth.Value;   // 国どうしの比べ＝金建て
            if (v > bestV) { bestV = v; best = i; }
        }
        return best;
    }
}

/// <summary>`--perf-quarters` と `--perf-ss` の数の引数の読み。読めなければ記録に書いて今の値のまま進む。</summary>
public static class PerfArgs
{
    public static int Quarters(string s, int current, Action<string> log)
    {
        if (int.TryParse(s, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int q)) return q;
        log($"perf-quarters: 四半期数の引数が読めない「{s}」→{current}のまま");
        return current;
    }

    public static double LandScale(string s, double current, Action<string> log)
    {
        if (double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) && v > 0 && double.IsFinite(v)) return v;
        log($"perf-ss: 倍率の引数が読めない「{s}」→{current.ToString(System.Globalization.CultureInfo.InvariantCulture)}のまま");
        return current;
    }
}

/// <summary>`--uishot` の年の引数の読み。</summary>
public static class UiShotArgs
{
    /// <summary>「1790」または「1790,1800,1810」。昇順・重複なしに整える。空・数でない・1783 未満・9999 超が 1 つでもあれば null。</summary>
    public static int[]? ParseYears(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var list = new List<int>();
        foreach (var part in s.Split(',', StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(part, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int y) || y < 1783 || y > 9999) return null;
            list.Add(y);
        }
        return list.Distinct().OrderBy(y => y).ToArray();
    }
}
