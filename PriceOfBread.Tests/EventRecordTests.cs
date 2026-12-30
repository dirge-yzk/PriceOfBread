using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;
namespace PriceOfBread.Tests;

/// <summary>(1635) c191ev（A055）：出来事の記録の参照〈役・種類・id〉と文の型の表の番人。事前登録 measurements/m1635_20261205_prereg_ev.txt。
/// (a) 型ごとの文が、型を入れる前の $"…"（書き手の行のリテラルを試験の局所の名へ写した物）と同じ字（今の文化と不変の文化）。期待値は型の表から作らない。
/// (b) 短い走りで Records と文の対応・参照の id の範囲・国の名が出来事の時点の写しで後の改名で変わらない。
/// (c) SimCore に $"…" の直書きの書き手が残らない（走査）。(d) 溜めと流しの順・記録を切った時に値を評価しない。(e) セーブの往復。</summary>
public class EventRecordTests
{
    private static Power P(int id, string name) => new() { Id = id, Name = name };
    private static Region Rg(int id, string name) => new() { Id = id, Name = name };

    [Fact]
    public void 型の文は型を入れる前の文と同じ()
    {
        var seen = new HashSet<EventForm>();
        int checks = 0;
        var cultures = new[] { CultureInfo.CurrentCulture, CultureInfo.InvariantCulture };   // 試験は文化を持たない形（InvariantGlobalization）で回る＝今の文化と不変の 2 つ
        var saved = CultureInfo.CurrentCulture;
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;   // 国の無い世界（SelfPower＝null）＝ActorOf は首都の州へ倒れる
        var wp = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        wp.SelfPower = P(9, "己国");
        try
        {
            foreach (var cul in cultures)
            {
                CultureInfo.CurrentCulture = cul;
                int Y = 1848;
                Power A = P(3, "甲国"), B = P(7, "乙国"), T3 = P(11, "丙国");
                Power? Pn = null;
                Region R = Rg(2, "丁州"), R2 = Rg(5, "戊州");
                double d0 = 1234.5678, d1 = -0.125, d2 = 0.98765;
                int n = 3;
                string s0 = "陸戦", s1 = "圧勝", s2 = "某派";
                void C(EventForm f, EventRef[] refs, object?[] args, string expected)
                {
                    var rec = EventRecord.Make(f, Y, refs, args);
                    Assert.Equal(expected, rec.Text);
                    Assert.Equal(EventForms.KindOf(f), rec.Kind);
                    Assert.Equal(Y, rec.Year);
                    seen.Add(f); checks++;
                }
                var a = EventRef.Actor(A); var b = EventRef.Target(B); var t3 = EventRef.Third(T3);
                string old = "旧名国", newName = "新名国";
                C(EventForm.Renamed, [EventRef.Of(EventRole.Actor, A, old), EventRef.Of(EventRole.Target, A, newName)], [], $"{Y} {old}が{newName}の成立を宣言した");
                C(EventForm.DependencyDefected, [a, b], [d2, d0, d1], $"{Y} {A.Name}が{B.Name}への従属から離反した");
                C(EventForm.AllianceBroken, [a, b], [d0], $"{Y} {A.Name}と{B.Name}の同盟が破棄（緊張{d0:F0}）");
                C(EventForm.Submitted, [a, b], [], $"{Y} {A.Name}が{B.Name}に屈服した");
                C(EventForm.WarDeclared, [a, b], [d0], $"{Y} {A.Name}と{B.Name}が開戦した");
                C(EventForm.SuzerainJoined, [a, b, t3], [], $"{Y} {A.Name}が{T3.Name}を守るため、{B.Name}との戦争に加わった");
                foreach (bool secession in new[] { true, false })
                    C(secession ? EventForm.SecessionWar : EventForm.CivilWarBegan, [a, b], [], secession ? $"{Y} {A.Name}が{B.Name}からの独立を宣言した（分離独立戦争）" : $"{Y} {B.Name}で内戦が起き、{A.Name}が立った");
                foreach (bool hopeless in new[] { true, false })
                    C(hopeless ? EventForm.CallDeclinedHopeless : EventForm.CallDeclinedCrisis, [a, b], [], $"{Y} {A.Name}が{B.Name}の参戦要請を見送り（" + (hopeless ? "勝ち目がない" : "国難") + "）");
                for (int depth = 0; depth <= 2; depth += 2)
                    C(depth > 0 ? EventForm.AllyJoinedChain : EventForm.AllyJoined, [a, b], [depth + 1], $"{Y} {A.Name}が同盟に従い、{B.Name}との戦争に加わった");
                C(EventForm.CallRefused, [a, b], [], $"{Y} {A.Name}が{B.Name}の参戦要請を拒否（同盟の信義に傷）");
                C(EventForm.UnificationWar, [a, b], [s2], $"{Y} {A.Name}が{s2}への統一を掲げ、{B.Name}に宣戦した");
                C(EventForm.AllianceFormed, [a, b], [], $"{Y} {A.Name}と{B.Name}が防衛同盟を結んだ");
                C(EventForm.InvadedAnnexed, [a, b], [n], $"{Y} {A.Name}が{B.Name}を侵略し、{n}州を植民地にした");
                C(EventForm.InvadedSubmitted, [a, b], [], $"{Y} {A.Name}が{B.Name}に屈服し、属国になった");
                C(EventForm.InvasionResisted, [a, b], [], $"{Y} {A.Name}が{B.Name}の侵略に抗して開戦");
                C(EventForm.ColonyAbsorbed, [a], [s2], $"{Y} {s2}は{A.Name}が既に州として保有＝住民は州へ");
                C(EventForm.Mediated, [a, b, t3], [], $"{Y} {T3.Name}の調停で{A.Name}と{B.Name}が矛を収めた");
                C(EventForm.MediationRefused, [a, b], [], $"{Y} {A.Name}が{B.Name}の調停を拒んだ");
                C(EventForm.Battle, [a, b], [s0, s1, Math.Abs(d1)], $"{Y} {A.Name}が{B.Name}に{s0}で{s1}（戦勝点+{Math.Abs(d1):0.000}）");
                C(EventForm.IndependenceMediated, [a, b], [], $"{Y} {A.Name}の独立が確定（列強の調停・{B.Name}からの分離）");
                C(EventForm.CivilWarPartition, [a, b], [], $"{Y} {B.Name}の内戦は膠着のまま終わり、{A.Name}が残った（分断）");
                foreach (double s in new[] { d1, d2 })
                    C(EventForm.WhitePeace, [a, b], [s], $"{Y} {A.Name}と{B.Name}が白紙で講和した");
                C(EventForm.IndependenceWon, [a, b], [], $"{Y} {A.Name}の独立が確定（{B.Name}が分離戦に敗北）");
                C(EventForm.RevolutionWon, [a, b], [], $"{Y} {B.Name}の内戦は{A.Name}の勝利に終わった（革命の成就・政体の交代）");
                C(EventForm.CivilWarCrushed, [a, b], [], $"{Y} {B.Name}が内戦を鎮め、{A.Name}を再併合した");
                foreach (var captNames in new[] { new List<string>(), new List<string> { "甲", "乙" } })
                {
                    int captured = captNames.Count;
                    C(captured > 0 ? EventForm.VictoryColonies : EventForm.Victory, [a, b], [d2, d0, captured, string.Join("・", captNames)],
                        $"{Y} {A.Name}が{B.Name}に勝利し、{(captured > 0 ? $"植民地{captured}州（{string.Join("・", captNames)}）と" : "")}賠償{d0:F0}（現金と国債）を得た");
                }
                C(EventForm.ForeignShareGained, [EventRef.Place(R), a], [d2], $"{Y} {A.Name}が{R.Name}に外国の持分+{d2:P0}を得た");   // (1740) 条約港の 2 つの型を 1 つへ
                C(EventForm.Vassalized, [a, b], [d2], $"{Y} {A.Name}が{B.Name}を属国にした");
                C(EventForm.Protectorate, [a, b], [d2], $"{Y} {A.Name}が{B.Name}を保護国にした");
                C(EventForm.RegimeImposed, [a, b], [d2], $"{Y} {A.Name}が講和で{B.Name}の政体を改めさせた");
                C(EventForm.SuzeraintyTaken, [a, b, t3], [], $"{Y} {A.Name}が{B.Name}から{T3.Name}の宗主権を引き継ぐ（圧勝の講和）");
                string loserName = B.Name;
                C(EventForm.RegionCeded, [a, EventRef.Of(EventRole.Target, B, loserName), EventRef.Place(R)], [], $"{Y} {A.Name}が{loserName}から{R.Name}を割譲させた");
                C(EventForm.GovernmentFled, [a, EventRef.Place(R), EventRef.Place2(R2), b], [], $"{Y} {A.Name}の政府は{R.Name}へ移った（首都{R2.Name}は{B.Name}の手に）");
                C(EventForm.RumpReturned, [a, b], [], $"{Y} {A.Name}は立ち行かず{B.Name}へ平和的に復帰した");
                C(EventForm.Reabsorbed, [a, b], [], $"{Y} {A.Name}は{B.Name}へ再併合された（以後は{B.Name}として続ける）");
                string regime = PlayText.PolityRegimeJa(Polity.ConstitutionalMonarchy);
                foreach (string spentName in new[] { "", $"（{s2}の蜂起を鎮圧）" })
                    C(EventForm.ReabsorbedAfterWar, [a, b], [spentName, regime], $"{Y} {B.Name}が{A.Name}を再併合し、内戦の傷跡だけが残った{spentName}");
                C(EventForm.ReunifiedUnderRegime, [a, b], ["", regime], $"{Y} {A.Name}が{B.Name}を制し、{regime}の下で再統一した");
                C(EventForm.ReunifiedByDemand, [a, b], ["", regime], $"{Y} {A.Name}の要求が通り、{B.Name}は再統一された");
                foreach (var owner in new[] { A, Pn })
                    C(owner is not null ? EventForm.CanalOpenedHeld : EventForm.CanalOpenedNeutral, [EventRef.Actor(owner)], [s2], $"{Y} {s2}が開通（{(owner is { } o ? o.Name + "が扼す" : "中立")}）");
                string capName = R.Name;
                C(EventForm.CapitalMoved, [a, EventRef.Place(R)], [], $"{Y} {A.Name}が{capName}へ都を移した");
                foreach (var sp in new[] { A, Pn })
                    C(EventForm.Epidemic, [EventRef.Place(R), EventRef.Actor(sp)], [d0], $"{Y} {sp?.Name}の{R.Name}で疫病が流行し、{d0:F0}人が亡くなった");
                C(EventForm.Famine, [a], [d2], $"{Y} {A.Name}が凶作に見舞われた（収穫{d2:P0}）");
                foreach (var ww in new[] { w, wp })
                {
                    C(EventForm.Discovered, [EventRef.ActorOf(ww)], [s2], $"{Y} {ww.SelfPower?.Name ?? ww.Region.Name}が{s2}を発見");
                    string who = ww.SelfPower?.Name ?? ww.Region.Name;
                    C(EventForm.Bonanza, [EventRef.Place(R), EventRef.ActorOf(ww)], [s0], $"{Y} {R.Name}で{s0}の大鉱脈が見つかった（{who}）");
                    C(EventForm.Plantation, [EventRef.Place(R), EventRef.ActorOf(ww)], [s0], $"{Y} {R.Name}で{s0}の植林が始まった（{who}）");
                }
                foreach (string oldName in new[] { "木造", "工房" })
                    C(EventForm.RecipeOvertook, [EventRef.Place(R), EventRef.Scope(A)], [s0, s1, oldName], $"{Y} {R.Name}：{s0}の{s1}が{oldName}を上回った（旧設備の座礁）");
                C(EventForm.ArtisansRuined, [EventRef.Place(R), EventRef.Scope(A)], [s0], $"{Y} {R.Name}：{s0}の職人が没落（工場化）");
                C(EventForm.UnregisteredLandmass, [EventRef.Place(R), EventRef.Scope(A)], [], $"{Y} {R.Name}州はlandmass.json未登録＝IsPort=falseへ倒した（沈黙回避）");
                C(EventForm.CurrencyReform, [a], [d2, d0], $"{Y} {A.Name}が通貨改革（新平価{d2:F2}・焼却{d0:F0}）");
                var coverMin = new Share(0.25);
                foreach (bool coverTrip in new[] { true, false })
                    C(coverTrip ? EventForm.GoldSuspendedCover : EventForm.GoldSuspendedFiscal, [a], [d2, coverMin], $"{Y} {A.Name}が兌換停止（金本位から強制離脱・{(coverTrip ? $"正貨準備カバー率{d2:P0}<{coverMin:P0}" : "財政不足")}）");
                C(EventForm.PrivilegeStripped, [EventRef.Scope(A)], [s0, d2], $"{Y} {s0}の剥離＝受益層の怒り+{d2:F2}");
                C(EventForm.FactionsMerged, [EventRef.Scope(A)], [s0, s1], $"{Y} {s0}が{s1}に合流した");
                foreach (var sp in new[] { A, Pn })
                    C(EventForm.NoConfidence, [EventRef.Actor(sp)], [], $"{Y} {sp?.Name}で内閣が不信任され、繰り上げ総選挙になった");
                C(EventForm.PartyFounded, [a], [s2], $"{Y} {A.Name}で{s2}が結党した");
                C(EventForm.ManifestoKept, [a], [s2], $"{Y} {A.Name}の与党が公約を果たした（{s2}）");
                C(EventForm.CrownAbolished, [a], [], $"{Y} {A.Name}の議会が王冠を廃した");
                C(EventForm.ShogunateToParliament, [a], [], $"{Y} {A.Name}の幕府が倒れ議会が開かれた");
                C(EventForm.ShogunateToDirectRule, [a], [], $"{Y} {A.Name}の幕府が倒れ親政に復した");
                C(EventForm.GovernanceChanged, [a], [regime], $"{Y} {A.Name}の統治が変わった（{regime}）");
                C(EventForm.CapitalRising, [a, EventRef.Place(R)], [], $"{Y} {A.Name}の首都{R.Name}で蜂起が起き、内戦になった");
                C(EventForm.FactionRose, [a, EventRef.Place(R)], [s2], $"{Y} {A.Name}で{s2}が蜂起し、{R.Name}に拠って内戦を始めた");
                foreach (bool won in new[] { true, false })
                    C(won ? EventForm.RevoltWon : EventForm.RevoltCrushed, [a], [s2], won ? $"{Y} {A.Name}で{s2}が蜂起し政府が屈した" : $"{Y} {A.Name}で{s2}の蜂起が鎮圧された");
                C(EventForm.DemandsRaised, [a], [s2, s0], $"{Y} {A.Name}で{s2}が要求を掲げた（{s0}）");
                C(EventForm.DemandsLegislated, [a], [s2], $"{Y} {A.Name}が{s2}の要求を法で受け入れた");
                C(EventForm.ConcededOtherAxis, [a], [s2], $"{Y} {A.Name}が{s2}へ別の軸で譲歩した（本丸の要求は通っていない）");
                C(EventForm.DemandsAccepted, [a], [s2], $"{Y} {A.Name}が{s2}の要求をのんだ");
                C(EventForm.RevoltSuppressed, [a, EventRef.Place(R)], [d0], $"{Y} {A.Name}が{R.Name}の一揆を鎮圧（死者{d0:F0}人）");
                C(EventForm.RevoltConceded, [a, EventRef.Place(R)], [], $"{Y} {A.Name}が{R.Name}の一揆に譲歩");
                C(EventForm.SecessionRose, [EventRef.Place(R), a], [], $"{Y} {R.Name}が{A.Name}からの独立を求めて立った（分離独立戦争）");
                var plain = EventRecord.Plain($"{Y} {A.Name}が議会を解散（総選挙へ）");
                Assert.Equal($"{Y} {A.Name}が議会を解散（総選挙へ）", plain.Text);
                Assert.Equal(EventKind.Other, plain.Kind);
                Assert.Empty(plain.Refs);
                seen.Add(EventForm.Plain);
            }
        }
        finally { CultureInfo.CurrentCulture = saved; }
        var missing = Enum.GetValues<EventForm>().Where(f => !seen.Contains(f)).ToList();
        Assert.True(missing.Count == 0, "突き合わせていない型：" + string.Join(",", missing));
        Assert.True(checks >= 2 * 80, $"対照の件数が足りない（{checks}）");
        Assert.Equal(Enum.GetValues<EventForm>().Length, EventForms.Table.Length);
    }

    private static MultiNationSim NewRun(ulong seed)
    {
        var sim = new MultiNationSim(WorldData.Nations(), seed, _ => new UtilityAgent());
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.StartWarmup();
        return sim;
    }

    [Fact]
    public void 短い走りで記録と文が対応し参照は時点の名を写す()
    {
        int records = 0, powerRefs = 0, regionRefs = 0;
        foreach (ulong seed in new ulong[] { 1, 2, 3 })
        {
            var sim = NewRun(seed);
            var log = sim.Diplomacy.Log;
            Assert.True(log.Enabled, "前提：記録を入れた走り");
            int prev = log.Count;
            for (int q = 0; q < 8; q++)
            {
                var idsBefore = sim.Diplomacy.Powers.Select(p => p.Id).ToHashSet();
                var regionNames = sim.Nations.SelectMany(n => n.World.Regions).Select(r => r.Name).ToHashSet();
                int maxRegions = sim.Nations.Max(n => n.World.Regions.Count);
                sim.StepQuarter();
                idsBefore.UnionWith(sim.Diplomacy.Powers.Select(p => p.Id));
                regionNames.UnionWith(sim.Nations.SelectMany(n => n.World.Regions).Select(r => r.Name));
                maxRegions = Math.Max(maxRegions, sim.Nations.Max(n => n.World.Regions.Count));
                var nameNow = sim.Diplomacy.Powers.ToDictionary(p => p.Id, p => p.Name);
                Assert.Equal(log.Count, log.Records.Count);
                // (2193) ㊴ 軌道に依る前提の直し：四半期の途中で改名した国（種 1 の 1783 年＝オスマン→カリフ国）は、改名の記録より前の行が旧の名・後の行が新しい名を持つ＝四半期の末の名でなく〈その行の時点の名〉と比べる（末の名から改名の記録を後ろ向きにほどき、前から読み直す）
                for (int i = log.Count - 1; i >= prev; i--)
                    if (log.Records[i].Form == EventForm.Renamed) { var old = log.Records[i].Refs.First(e => e.Role == EventRole.Actor); if (nameNow.ContainsKey(old.Id)) nameNow[old.Id] = old.Name!; }
                for (int i = prev; i < log.Count; i++)
                {
                    var r = log.Records[i];
                    Assert.Equal(log[i], r.Text);
                    if (r.Form == EventForm.Renamed) { var neu = r.Refs.First(e => e.Role == EventRole.Target); if (nameNow.ContainsKey(neu.Id)) nameNow[neu.Id] = neu.Name!; }
                    if (r.Form == EventForm.Plain) continue;
                    Assert.Equal(EventForms.KindOf(r.Form), r.Kind);
                    records++;
                    foreach (var e in r.Refs)
                    {
                        Assert.False(e.IsNone);
                        if (e.Kind == EventRefKind.Power)
                        {
                            powerRefs++;
                            Assert.True(idsBefore.Contains(e.Id), $"国の参照の id {e.Id} が国の範囲の外：{r.Text}");
                            if (r.Form != EventForm.Renamed && nameNow.TryGetValue(e.Id, out var nm)) Assert.Equal(nm, e.Name);
                            Assert.Equal(e.Name, e.FlagKey);
                            if (e.Role != EventRole.Scope) Assert.Contains(e.Name!, r.Text);   // Scope は文に印を持たない
                        }
                        else
                        {
                            regionRefs++;
                            Assert.True(e.Id >= 0 && e.Id < maxRegions, $"州の参照の id {e.Id} が州の範囲の外：{r.Text}");
                            Assert.Contains(e.Name!, regionNames);
                            Assert.Equal("", e.FlagKey);
                        }
                    }
                }
                prev = log.Count;
            }
            // 後の改名で記録の名も文も変わらない（名は出来事の時点の写し）
            var texts = log.Records.Select(r => r.Text).ToList();
            var names = log.Records.Select(r => string.Join("|", r.Refs.Select(e => e.Name))).ToList();
            foreach (var p in sim.Diplomacy.Powers) p.Name = "改名" + p.Id;
            Assert.Equal(texts, log.Records.Select(r => r.Text).ToList());
            Assert.Equal(names, log.Records.Select(r => string.Join("|", r.Refs.Select(e => e.Name))).ToList());
            Assert.Equal(texts, log.ToList());
        }
        Assert.True(records >= 10, $"前提が崩れた：型つきの記録が {records} 行（10 未満）");
        Assert.True(powerRefs >= 10, $"前提が崩れた：国の参照が {powerRefs}（10 未満）");
    }

    private static string RepoRoot([CallerFilePath] string self = "")
        => Path.GetDirectoryName(Path.GetDirectoryName(self))!;

    [Fact]
    public void SimCoreの書き手は型の口だけを通る()
    {
        // 走査：注釈（// 以降）を除いた行で、語として Log.Add( ・Log.On?.Add( ・LogAdd( の呼びを拾い、文の終わり（;）までに EventForm. が無ければ赤。
        // 許すのは器の流しの口 1 つ（World.FlushLog の d.Log.Add(r)＝Log.Add(r) で当たる）だけ＝名簿の行はちょうど 1 回当たること（名簿が嘘にならない）。
        var allowed = new Dictionary<string, int> { ["World.cs|Log.Add(r)"] = 0 };
        var call = new Regex(@"(?<![A-Za-z0-9_])(Log\.(On\?\.)?Add\(|LogAdd\()");
        int calls = 0;
        var bad = new List<string>();
        string dir = Path.Combine(RepoRoot(), "PriceOfBread.SimCore");
        var files = Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)).ToList();
        Assert.True(files.Count > 50, "前提：SimCore の .cs を見つけた");
        foreach (var f in files)
        {
            string name = Path.GetFileName(f);
            var lines = File.ReadAllLines(f).Select(l => { int k = l.IndexOf("//", StringComparison.Ordinal); return k < 0 ? l : l[..k]; }).ToArray();
            string code = string.Join("\n", lines);
            if (code.Contains("Log.Add($\"", StringComparison.Ordinal) || code.Contains("LogAdd($\"", StringComparison.Ordinal)) bad.Add($"{name}：$\"…\" の直書き");
            foreach (Match m in call.Matches(code))
            {
                int end = code.IndexOf(';', m.Index);
                string stmt = code[m.Index..(end < 0 ? code.Length : end)];
                int lineNo = code[..m.Index].Count(ch => ch == '\n') + 1;
                if (code.LastIndexOf("void ", m.Index, StringComparison.Ordinal) is int v && v >= 0 && !code[v..m.Index].Contains('\n') && !code[v..m.Index].Contains('(')) continue;   // 口の定義（void LogAdd(…)）
                calls++;
                if (stmt.Contains("EventForm.", StringComparison.Ordinal)) continue;
                string key = $"{name}|{stmt.Trim()}";
                if (allowed.ContainsKey(key)) { allowed[key]++; continue; }
                bad.Add($"{name}:{lineNo}：{stmt.Trim()}");
            }
        }
        Assert.True(bad.Count == 0, "型の口を通らない書き手：\n" + string.Join("\n", bad));
        foreach (var (k, hit) in allowed) Assert.True(hit == 1, $"許す名簿の行 {k} が {hit} 回当たった（1 回であるべき）");
        Assert.True(calls >= 67, $"対照：見た書き手の呼びが {calls}（67 未満）");   // (1984) c285m2 特権の剥離の書き手を消した＝68→67
    }

    private static int _evals;
    private static double Probe() { _evals++; return 1.5; }

    [Fact]
    public void 溜めは国の順に流れ記録を切ると値を評価しない()
    {
        var sim = NewRun(5);
        var log = sim.Diplomacy.Log;
        var w0 = sim.Nations[0].World; var w1 = sim.Nations[1].World;
        foreach (var n in sim.Nations) n.World.PendingLog.Clear();
        int start = log.Count;
        w1.LogAdd(EventForm.Famine, 1801, [EventRef.Actor(w1.SelfPower)], 0.5);
        w0.LogAdd(EventForm.Famine, 1800, [EventRef.Actor(w0.SelfPower)], 0.25);
        w0.LogAdd(EventForm.NoConfidence, 1800, [EventRef.Actor(w0.SelfPower)]);
        w1.LogAdd(EventForm.NoConfidence, 1801, [EventRef.Actor(w1.SelfPower)]);
        Assert.Equal(2, w0.PendingLog.Count);
        Assert.Equal(w0.PendingLog.Records[1].Text, w0.PendingLog[1]);
        w0.FlushLog(); w1.FlushLog();   // 国の順（番号順）に流す＝MultiNationSim の締めと同じ順
        Assert.Equal(0, w0.PendingLog.Count);
        var got = Enumerable.Range(start, log.Count - start).Select(i => (log.Records[i].Year, log.Records[i].Form, log[i] == log.Records[i].Text)).ToList();
        Assert.Equal(new[] { (1800, EventForm.Famine, true), (1800, EventForm.NoConfidence, true), (1801, EventForm.Famine, true), (1801, EventForm.NoConfidence, true) }, got);
        Assert.Equal(w0.SelfPower!.Id, log.Records[start].Refs.Single().Id);
        Assert.Equal(w1.SelfPower!.Id, log.Records[start + 2].Refs.Single().Id);
        // 記録を切った試合：On は null＝参照も値の引数も評価しない。Add(型…) も積まない。
        var off = new EventLog { Enabled = false };
        _evals = 0;
        off.On?.Add(EventForm.Famine, 1800, [EventRef.Actor(null)], Probe());
        Assert.Equal(0, _evals);
        off.Add(EventForm.Famine, 1800, [], Probe());
        Assert.Equal(1, _evals);
        Assert.Equal(0, off.Count);
        off.Enabled = true;
        off.On?.Add(EventForm.Famine, 1800, [EventRef.Actor(null)], Probe());
        Assert.Equal(2, _evals);
        Assert.Equal(1, off.Count);
        Assert.Empty(off.Records[0].Refs);   // 国の無い参照（{SelfPower?.Name} の null）は並びに入れない
    }

    [Fact]
    public void 記録はセーブの往復で同じ()
    {
        var sim = NewRun(1);
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        var d = sim.Diplomacy;
        var w = sim.Nations[0].World;
        w.FlushLog();   // (1716) c212ts 盤面の置き：四半期の締めの後に軌道で溜まった記録を先に流す＝溜めに残るのは試験が足す 1 件だけ（軌道に依る前提の直し・㊴）
        d.Log.Add(EventForm.Battle, 1790, [EventRef.Actor(d.Powers[0]), EventRef.Target(d.Powers[1])], "陸戦", "圧勝", 0.125);
        d.Log.Add(EventForm.RegionCeded, 1790, [EventRef.Actor(d.Powers[0]), EventRef.Of(EventRole.Target, d.Powers[1], "旧名"), EventRef.Place(w.Regions[0])]);
        d.Log.Add(EventForm.GoldSuspendedCover, 1790, [EventRef.Actor(d.Powers[0])], 0.1, new Share(0.25));
        d.Log.Add(EventForm.InvadedAnnexed, 1790, [EventRef.Actor(d.Powers[0]), EventRef.Target(d.Powers[1])], 4);
        d.Log.Add("1790 素の行");
        w.LogAdd(EventForm.Epidemic, 1790, [EventRef.Place(w.Regions[0]), EventRef.Actor(w.SelfPower)], 12.0);
        using var ms = new MemoryStream();
        SaveGame.Save(sim, ms);
        ms.Position = 0;
        var back = SaveGame.Load(ms);
        static string Dump(EventLog l) => string.Join("\n", l.Records.Select(r =>
            $"{r.Form}|{r.Kind}|{r.Year}|{string.Join(",", r.Refs.Select(e => $"{e.Role}:{e.Kind}:{e.Id}:{e.Name}"))}|{string.Join(",", r.Args.Select(a => a is null ? "null" : $"{a.GetType().Name}={a}"))}|{r.Text}"));
        Assert.True(d.Log.Count >= 6);
        Assert.Equal(Dump(d.Log), Dump(back.Diplomacy.Log));
        Assert.Equal(Dump(w.PendingLog), Dump(back.Nations[0].World.PendingLog));
        Assert.Equal(1, back.Nations[0].World.PendingLog.Count);
        Assert.True(back.Diplomacy.Log.Count >= 6, $"対照：往復した外交の記録が少ない（{back.Diplomacy.Log.Count}）");   // (1716) ㊴ の対照
    }

    // (1639) c192ev：0 の㊵（M2c＝書き手の行で Actor と Target を入れ替えても緑のまま）を塞ぐ。事前登録 measurements/m1635_20261205_prereg_ev.txt の追記 1。
    // (i) 盤面：助走の済んだ世界から国をリテラルの id で選び、書き手の公開の口を呼び、新しい記録の参照の役と id と名と文を押さえる。
    private static EventRecord NewOne(EventLog log, int start, EventForm f)
    {
        var got = Enumerable.Range(start, log.Count - start).Select(i => log.Records[i]).Where(r => r.Form == f).ToList();
        Assert.True(got.Count >= 1, $"前提：{f} の記録が出た");
        return got[0];
    }

    private static EventRef RoleOf(EventRecord r, EventRole role) => r.Refs.Single(e => e.Role == role);

    [Fact]
    public void 盤面_開戦の記録は仕掛けた国がActorで相手がTarget()
    {
        var sim = NewRun(1);
        var d = sim.Diplomacy;
        var a = d.Powers.Single(p => p.Id == 0);
        var b = d.Powers.Single(p => p.Id == 1);
        string an = a.Name, bn = b.Name;
        Assert.NotEqual(an, bn);
        int start = d.Log.Count;
        Assert.True(d.DeclareWar(a, b, sim.Coef), "前提：id 0 が id 1 へ宣戦できる盤面");
        var r = NewOne(d.Log, start, EventForm.WarDeclared);
        Assert.Equal(0, RoleOf(r, EventRole.Actor).Id);
        Assert.Equal(1, RoleOf(r, EventRole.Target).Id);
        Assert.Equal(an, RoleOf(r, EventRole.Actor).Name);
        Assert.Equal(bn, RoleOf(r, EventRole.Target).Name);
        Assert.Equal(2, r.Refs.Length);
        Assert.Contains($"{an}と{bn}が開戦", r.Text);
        // 向きを逆にした宣戦（別の組）でも役は呼んだ向きのまま
        var c2 = d.Powers.Single(p => p.Id == 2);
        string cn = c2.Name;
        start = d.Log.Count;
        Assert.True(d.DeclareWar(c2, a, sim.Coef), "前提：id 2 が id 0 へ宣戦できる盤面");
        r = NewOne(d.Log, start, EventForm.WarDeclared);
        Assert.Equal(2, RoleOf(r, EventRole.Actor).Id);
        Assert.Equal(0, RoleOf(r, EventRole.Target).Id);
        Assert.Contains($"{cn}と{an}が開戦", r.Text);
    }

    [Fact]
    public void 盤面_参戦要請を断ると断った国がActorで要請した国がTarget_受けると敵がTarget()
    {
        var sim = NewRun(1);
        var d = sim.Diplomacy;
        Assert.True(sim.Coef.AllyRefusalTension > 0, "前提：断ると記録が出る係数");
        var player = d.Powers.Single(p => p.Id == 3);
        var caller = d.Powers.Single(p => p.Id == 4);
        var enemy = d.Powers.Single(p => p.Id == 5);
        Assert.False(d.AtWarAny(player), "前提：受ける側はまだ戦っていない");
        player.PendingCallsToArms = [(caller, enemy, 0)];
        int start = d.Log.Count;
        d.ResolveCallToArms(player, false, sim.Coef);
        var r = NewOne(d.Log, start, EventForm.CallRefused);
        Assert.Equal(3, RoleOf(r, EventRole.Actor).Id);
        Assert.Equal(4, RoleOf(r, EventRole.Target).Id);
        Assert.Equal(2, r.Refs.Length);
        Assert.StartsWith($"{r.Year} {player.Name}が{caller.Name}の参戦要請を拒否", r.Text);
        player.PendingCallsToArms = [(caller, enemy, 0)];
        start = d.Log.Count;
        d.ResolveCallToArms(player, true, sim.Coef);
        r = NewOne(d.Log, start, EventForm.AllyJoined);
        Assert.Equal(3, RoleOf(r, EventRole.Actor).Id);
        Assert.Equal(5, RoleOf(r, EventRole.Target).Id);
        Assert.StartsWith($"{r.Year} {player.Name}が同盟に従い、{enemy.Name}との戦争に加わった", r.Text);
    }

    [Fact]
    public void 盤面_改名の記録はActorが旧名でTargetが新名で同じ国()
    {
        var sim = NewRun(1);
        var d = sim.Diplomacy;
        var p = d.Powers.Single(q => q.Id == 6);
        string old = p.Name;
        int start = d.Log.Count;
        Assert.True(d.RenameNation(p, "試験の新国"), "前提：名乗れる名");
        var r = NewOne(d.Log, start, EventForm.Renamed);
        Assert.Equal(6, RoleOf(r, EventRole.Actor).Id);
        Assert.Equal(6, RoleOf(r, EventRole.Target).Id);
        Assert.Equal(old, RoleOf(r, EventRole.Actor).Name);
        Assert.Equal("試験の新国", RoleOf(r, EventRole.Target).Name);
        Assert.Equal($"{r.Year} {old}が試験の新国の成立を宣言した", r.Text);
    }

    // (ii) 表：SimCore の書き手の文（型の口を通る 68 文）の〈型の名・参照の並び〉を写した表。鍵は型の名（三項の文は型の名を順に | で並べる）・行番号は使わない。
    // 押さえ方：盤面＝上の盤面の試験でも押さえる／表＝この表だけで押さえる（書き手が戦争の解決・内戦・名乗り・政治の段の奥にあり公開の口から 1 本で呼べない）。
    // 役の意味は EventRecord.cs の型の文の {Actor}/{Target}/{Third}/{Place} の位置と照らして写した。役を入れ替えた文・並びを入れ替えた文はこの表に当たらず赤。
    private static readonly (string Forms, string Refs, string How)[] WriterRoles =
    [
        ("CrownAbolished", "Actor(w.SelfPower)", "表"),
        ("ShogunateToParliament", "Actor(w.SelfPower)", "表"),
        ("ShogunateToDirectRule", "Actor(w.SelfPower)", "表"),
        ("GovernanceChanged", "Actor(w.SelfPower)", "表"),
        ("Renamed", "Of(EventRole.Actor,p,old),Of(EventRole.Target,p,newName)", "盤面"),
        ("DependencyDefected", "Actor(d),Target(s)", "表"),
        ("AllianceBroken", "Actor(a),Target(b)", "表"),
        ("Submitted", "Actor(weak),Target(strong)", "表"),
        ("WarDeclared", "Actor(a),Target(b)", "盤面"),
        ("SuzerainJoined", "Actor(suz),Target(enemy),Third(dependent)", "表"),
        ("CivilWarBegan|SecessionWar", "Actor(rebel),Target(parent)", "表"),
        ("CallDeclinedCrisis|CallDeclinedHopeless", "Actor(ally),Target(belligerent)", "表"),
        ("AllyJoined|AllyJoinedChain", "Actor(ally),Target(enemy)", "表"),
        ("AllyJoined", "Actor(player),Target(call.Enemy)", "盤面"),
        ("CallRefused", "Actor(player),Target(call.Caller)", "盤面"),
        ("UnificationWar", "Actor(p),Target(t)", "表"),
        ("AllianceFormed", "Actor(p),Target(q)", "表"),
        ("InvadedAnnexed", "Actor(great),Target(target)", "表"),
        ("InvadedSubmitted", "Actor(target),Target(great)", "表"),
        ("InvasionResisted", "Actor(target),Target(great)", "表"),
        ("ColonyAbsorbed", "Actor(receiver)", "表"),
        ("Mediated", "Actor(war.A),Target(war.B),Third(greatPower)", "表"),
        ("MediationRefused", "Actor(refuser),Target(greatPower)", "表"),
        ("Battle", "Actor(winner),Target(loser)", "表"),
        ("IndependenceMediated", "Actor(cwRebel),Target(cwParent!)", "表"),
        ("CivilWarPartition", "Actor(cwRebel),Of(EventRole.Target,cwParent,cwParent!.Name)", "表"),
        ("WhitePeace", "Actor(war.A),Target(war.B)", "表"),
        ("IndependenceWon", "Actor(cwRebel),Target(cwParent!)", "表"),
        ("CivilWarCrushed|RevolutionWon", "Actor(cwRebel),Target(cwParent!)", "表"),
        ("Victory|VictoryColonies", "Actor(winner),Target(loser)", "表"),
        ("ForeignShareGained", "Place(port),Actor(winner)", "表"),
        ("Vassalized", "Actor(winner),Target(loser)", "表"),
        ("Protectorate", "Actor(winner),Target(loser)", "表"),
        ("RegimeImposed", "Actor(winner),Target(loser)", "表"),
        ("SuzeraintyTaken", "Actor(winner),Target(loser),Third(take)", "表"),
        ("RegionCeded", "Actor(winner),Of(EventRole.Target,loser.SelfPower,loserName),Place(cede)", "表"),
        ("Discovered", "ActorOf(w)", "表"),
        ("Bonanza", "Place(r),ActorOf(w)", "表"),
        ("Plantation", "Place(r),ActorOf(w)", "表"),
        ("FactionsMerged", "Scope(w.SelfPower)", "表"),
        ("CurrencyReform", "Actor(w.SelfPower)", "表"),
        ("GoldSuspendedCover|GoldSuspendedFiscal", "Actor(w.SelfPower)", "表"),
        ("CapitalMoved", "Actor(power),Place(newCap)", "表"),
        ("GovernmentFled", "Actor(parentPw),Place(pw.Regions[0]),Place2(capital),Target(rebelPw)", "表"),
        ("RumpReturned", "Actor(rp2),Target(par2)", "表"),
        ("Reabsorbed", "Actor(rebelP),Target(parentP)", "表"),
        ("ReabsorbedAfterWar|ReunifiedByDemand|ReunifiedUnderRegime", "Actor(rebelP),Target(parentP)", "表"),
        ("CanalOpenedHeld|CanalOpenedNeutral", "Actor(cp.Owner)", "表"),
        ("NoConfidence", "Actor(w.SelfPower)", "表"),
        ("PartyFounded", "Actor(w.SelfPower)", "表"),
        ("ManifestoKept", "Actor(w.SelfPower)", "表"),
        ("CapitalRising", "Actor(w.SelfPower),Place(w.Regions[0])", "表"),
        ("FactionRose", "Actor(w.SelfPower),Place(best.Region)", "表"),
        ("RevoltCrushed|RevoltWon", "Actor(w.SelfPower)", "表"),
        ("DemandsRaised", "Actor(w.SelfPower)", "表"),
        ("DemandsLegislated", "Actor(w.SelfPower)", "表"),
        ("ConcededOtherAxis", "Actor(w.SelfPower)", "表"),
        ("DemandsAccepted", "Actor(w.SelfPower)", "表"),
        ("RevoltSuppressed", "Actor(w.SelfPower),Place(worst)", "表"),
        ("RevoltConceded", "Actor(w.SelfPower),Place(worst)", "表"),
        ("SecessionRose", "Place(r3),Actor(w.SelfPower)", "表"),
        ("UnregisteredLandmass", "Place(region),Scope(w.SelfPower)", "表"),
        ("RecipeOvertook", "Place(r),Scope(World.SelfPower)", "表"),
        ("ArtisansRuined", "Place(r),Scope(World.SelfPower)", "表"),
        ("Famine", "Actor(World.SelfPower)", "表"),
        ("Epidemic", "Place(wr),Actor(SelfPower)", "表"),
    ];

    private static string RefsOf(string stmt)
    {
        var parts = new List<string>();
        foreach (Match m in Regex.Matches(stmt, @"EventRef\.(\w+)\("))
        {
            int i = m.Index + m.Length, depth = 1, j = i;
            while (depth > 0) { char ch = stmt[j]; if (ch == '(') depth++; else if (ch == ')') depth--; j++; }
            parts.Add($"{m.Groups[1].Value}({Regex.Replace(stmt[i..(j - 1)], @"\s+", "")})");
        }
        return string.Join(",", parts);
    }

    [Fact]
    public void 書き手の役の並びは型ごとの表と同じ()
    {
        var call = new Regex(@"(?<![A-Za-z0-9_])(Log\.(On\?\.)?Add\(|LogAdd\()");
        var hit = new int[WriterRoles.Length];
        var bad = new List<string>();
        int stmts = 0, multi = 0;
        string dir = Path.Combine(RepoRoot(), "PriceOfBread.SimCore");
        var files = Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)).ToList();
        Assert.True(files.Count > 50, "前提：SimCore の .cs を見つけた");
        foreach (var f in files)
        {
            var lines = File.ReadAllLines(f).Select(l => { int k = l.IndexOf("//", StringComparison.Ordinal); return k < 0 ? l : l[..k]; }).ToArray();
            string code = string.Join("\n", lines);
            foreach (Match m in call.Matches(code))
            {
                int end = code.IndexOf(';', m.Index);
                string stmt = code[m.Index..(end < 0 ? code.Length : end)];
                if (!stmt.Contains("EventForm.", StringComparison.Ordinal)) continue;
                stmts++;
                string forms = string.Join("|", Regex.Matches(stmt, @"EventForm\.(\w+)").Select(x => x.Groups[1].Value).Distinct().OrderBy(x => x, StringComparer.Ordinal));
                string refs = RefsOf(stmt);
                if (refs.Count(ch => ch == '(') >= 2) multi++;
                int k = -1;
                for (int i = 0; i < WriterRoles.Length && k < 0; i++) if (hit[i] == 0 && WriterRoles[i].Forms == forms && WriterRoles[i].Refs == refs) k = i;
                if (k < 0) { bad.Add($"{Path.GetFileName(f)}：{forms}｜{refs}"); continue; }
                hit[k]++;
            }
        }
        Assert.True(bad.Count == 0, "表に無い書き手の役の並び（役か並びの入れ替え・表の写しの漏れ）：\n" + string.Join("\n", bad));
        var unhit = WriterRoles.Where((e, i) => hit[i] != 1).Select(e => $"{e.Forms}｜{e.Refs}").ToList();
        Assert.True(unhit.Count == 0, "書き手に当たらない表の行：\n" + string.Join("\n", unhit));
        Assert.Equal(WriterRoles.Length, stmts);
        Assert.True(multi >= 47, $"対照：役を 2 つ以上持つ書き手の文が {multi}（47 未満）");   // (1740) c220tp 条約港の 2 つの書き手（2 役ずつ）を 1 つへ＝48→47（静的な件数・事前登録 §12 (f)）
        // 押さえ方の名乗り：型の名の全て（Plain を除く）が表のどこかの行に出る・盤面と名乗った行は 4 つ
        var named = WriterRoles.SelectMany(e => e.Forms.Split('|')).ToHashSet();
        // (1984) 線 c285m2：特権の剥離の書き手（Privileges.StepMonth の闘争度の足し）を消した。型 PrivilegeStripped は EventRecord.cs に触れない線なので残る（特権の項を入れる線か型を消す線が戻すか消す）＝名乗りの検査から外す型はこの 1 つだけ
        var unwritten = new[] { EventForm.PrivilegeStripped };
        Assert.All(unwritten, x => Assert.DoesNotContain(x.ToString(), named));
        var missing = Enum.GetValues<EventForm>().Where(x => x != EventForm.Plain && !unwritten.Contains(x) && !named.Contains(x.ToString())).ToList();
        Assert.True(missing.Count == 0, "表に名乗りの無い型：" + string.Join(",", missing));
        Assert.Equal(4, WriterRoles.Count(e => e.How == "盤面"));
        Assert.All(WriterRoles, e => Assert.Contains(e.How, new[] { "盤面", "表" }));
    }
}
