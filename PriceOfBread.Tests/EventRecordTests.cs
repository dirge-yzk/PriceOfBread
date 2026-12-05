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
                C(EventForm.DependencyDefected, [a, b], [d2, d0, d1], $"{Y} {A.Name}が{B.Name}への従属から離反（闘争度{d2:F2}・軍{d0:F1}＞抑え{d1:F1}）");
                C(EventForm.AllianceBroken, [a, b], [d0], $"{Y} {A.Name}と{B.Name}の同盟が破棄（緊張{d0:F0}）");
                C(EventForm.Submitted, [a, b], [], $"{Y} {A.Name}が{B.Name}に屈服（緊張緩和）");
                C(EventForm.WarDeclared, [a, b], [d0], $"{Y} {A.Name}×{B.Name} 開戦（緊張{d0:F0}）");
                C(EventForm.SuzerainJoined, [a, b, t3], [], $"{Y} {A.Name}が宗主として参戦→{B.Name}（{T3.Name}を防衛）");
                foreach (bool secession in new[] { true, false })
                    C(secession ? EventForm.SecessionWar : EventForm.CivilWarBegan, [a, b], [], secession ? $"{Y} {A.Name}が{B.Name}からの独立を宣言＝分離独立戦争" : $"{Y} {B.Name}で内戦＝{A.Name}が地図の上に立った");
                foreach (bool hopeless in new[] { true, false })
                    C(hopeless ? EventForm.CallDeclinedHopeless : EventForm.CallDeclinedCrisis, [a, b], [], $"{Y} {A.Name}が{B.Name}の参戦要請を見送り（" + (hopeless ? "勝ち目がない" : "国難") + "）");
                for (int depth = 0; depth <= 2; depth += 2)
                    C(depth > 0 ? EventForm.AllyJoinedChain : EventForm.AllyJoined, [a, b], [depth + 1], $"{Y} {A.Name}が同盟により参戦→{B.Name}" + (depth > 0 ? $"（連鎖{depth + 1}段目）" : ""));
                C(EventForm.CallRefused, [a, b], [], $"{Y} {A.Name}が{B.Name}の参戦要請を拒否（同盟の信義に傷）");
                C(EventForm.UnificationWar, [a, b], [s2], $"{Y} {A.Name}が統一の機運={s2}へ・必要州を求め{B.Name}に宣戦");
                C(EventForm.AllianceFormed, [a, b], [], $"{Y} {A.Name}と{B.Name}が防衛同盟を締結");
                C(EventForm.InvadedAnnexed, [a, b], [n], $"{Y} {A.Name}が{B.Name}を侵略（併合・植民地+{n}）");
                C(EventForm.InvadedSubmitted, [a, b], [], $"{Y} {A.Name}が{B.Name}に屈服し属国化（侵略）");
                C(EventForm.InvasionResisted, [a, b], [], $"{Y} {A.Name}が{B.Name}の侵略に抗して開戦");
                C(EventForm.ColonyAbsorbed, [a], [s2], $"{Y} {s2}は{A.Name}が既に州として保有＝住民は州へ");
                C(EventForm.Mediated, [a, b, t3], [], $"{Y} {T3.Name}の調停で{A.Name}と{B.Name}が矛を収めた");
                C(EventForm.MediationRefused, [a, b], [], $"{Y} {A.Name}が{B.Name}の調停を拒んだ");
                C(EventForm.Battle, [a, b], [s0, s1, Math.Abs(d1)], $"{Y} {A.Name}が{B.Name}に{s0}で{s1}（戦勝点+{Math.Abs(d1):0.000}）");
                C(EventForm.IndependenceMediated, [a, b], [], $"{Y} {A.Name}の独立が確定（列強の調停・{B.Name}からの分離）");
                C(EventForm.CivilWarPartition, [a, b], [], $"{Y} {B.Name}の内戦は膠着のまま終わった＝分断（{A.Name}が存続）");
                foreach (double s in new[] { d1, d2 })
                    C(EventForm.WhitePeace, [a, b], [s], $"{Y} {A.Name}×{B.Name} 白紙講和（戦勝点{s:+0.00;-0.00}）");
                C(EventForm.IndependenceWon, [a, b], [], $"{Y} {A.Name}の独立が確定（{B.Name}が分離戦に敗北）");
                C(EventForm.RevolutionWon, [a, b], [], $"{Y} {B.Name}の内戦は{A.Name}の勝利＝革命の成就（政体change・再統合）");
                C(EventForm.CivilWarCrushed, [a, b], [], $"{Y} {B.Name}が内戦を鎮定＝{A.Name}を再併合");
                foreach (var captNames in new[] { new List<string>(), new List<string> { "甲", "乙" } })
                {
                    int captured = captNames.Count;
                    C(captured > 0 ? EventForm.VictoryColonies : EventForm.Victory, [a, b], [d2, d0, captured, string.Join("/", captNames)],
                        $"{Y} {A.Name}が{B.Name}に勝利（戦勝点{d2:0.00}）:{(captured > 0 ? $"植民地+{captured}[{string.Join("/", captNames)}]・" : "")}賠償{d0:F0}");
                }
                C(EventForm.TreatyPortOpened, [a, b], [d0, d2], $"{Y} {A.Name}が{B.Name}に条約港を開かせた（賠償{d0:F0}・戦勝点{d2:0.00}）");
                C(EventForm.TreatyPortShare, [EventRef.Place(R), a], [d2], $"{Y} {R.Name}に{A.Name}の持分+{d2:P0}（外国区分）");
                C(EventForm.Vassalized, [a, b], [d2], $"{Y} {A.Name}が{B.Name}を属国化（統治コスト高・戦勝点{d2:0.00}）");
                C(EventForm.Protectorate, [a, b], [d2], $"{Y} {A.Name}が{B.Name}を従属化（単州の同族国=併合不能のため保護国・戦勝点{d2:0.00}）");
                C(EventForm.RegimeImposed, [a, b], [d2], $"{Y} {A.Name}が{B.Name}の政体を矯正（矯正講和・戦勝点{d2:0.00}）");
                C(EventForm.SuzeraintyTaken, [a, b, t3], [], $"{Y} {A.Name}が{B.Name}から{T3.Name}の宗主権を引き継ぐ（圧勝の講和）");
                string loserName = B.Name;
                C(EventForm.RegionCeded, [a, EventRef.Of(EventRole.Target, B, loserName), EventRef.Place(R)], [], $"{Y} {A.Name}が{loserName}から{R.Name}を州移転（領土再編）");
                C(EventForm.GovernmentFled, [a, EventRef.Place(R), EventRef.Place2(R2), b], [], $"{Y} {A.Name}の政府は{R.Name}へ移った（首都{R2.Name}は{B.Name}の手に）");
                C(EventForm.RumpReturned, [a, b], [], $"{Y} {A.Name}は立ち行かず{B.Name}へ平和的に復帰した");
                C(EventForm.Reabsorbed, [a, b], [], $"{Y} {A.Name}は{B.Name}へ再併合された＝操作国は{B.Name}");
                string regime = PlayText.PolityRegimeJa(Polity.ConstitutionalMonarchy);
                foreach (string spentName in new[] { "", $"（{s2}の蜂起を鎮圧）" })
                    C(EventForm.ReabsorbedAfterWar, [a, b], [spentName, regime], $"{Y} {B.Name}が{A.Name}を再併合＝内戦の傷跡だけが残った{spentName}");
                C(EventForm.ReunifiedUnderRegime, [a, b], ["", regime], $"{Y} {A.Name}が{B.Name}を制した＝{regime}の下で再統一");
                C(EventForm.ReunifiedByDemand, [a, b], ["", regime], $"{Y} {A.Name}の要求が通り{B.Name}へ再統一");
                foreach (var owner in new[] { A, Pn })
                    C(owner is not null ? EventForm.CanalOpenedHeld : EventForm.CanalOpenedNeutral, [EventRef.Actor(owner)], [s2], $"{Y} {s2}が開通（{(owner is { } o ? o.Name + "が扼す" : "中立")}）");
                string capName = R.Name;
                C(EventForm.CapitalMoved, [a, EventRef.Place(R)], [], $"{Y} {A.Name}が{capName}へ遷都");
                foreach (var sp in new[] { A, Pn })
                    C(EventForm.Epidemic, [EventRef.Place(R), EventRef.Actor(sp)], [d0], $"{Y} {R.Name}で疫病が流行（死者{d0:F0}・{sp?.Name}）");
                C(EventForm.Famine, [a], [d2], $"{Y} {A.Name}が凶作に見舞われた（収穫{d2:P0}）");
                foreach (var ww in new[] { w, wp })
                {
                    C(EventForm.Discovered, [EventRef.ActorOf(ww)], [s2], $"{Y} {ww.SelfPower?.Name ?? ww.Region.Name}が{s2}を発見");
                    string who = ww.SelfPower?.Name ?? ww.Region.Name;
                    C(EventForm.Bonanza, [EventRef.Place(R), EventRef.ActorOf(ww)], [s0], $"{Y} {R.Name}で{s0}の大鉱脈が見つかった（{who}）");
                    C(EventForm.Plantation, [EventRef.Place(R), EventRef.ActorOf(ww)], [s0], $"{Y} {R.Name}で{s0}の植林が始まった（{who}）");
                }
                foreach (string? oldName in new[] { null, "職人" })
                    C(EventForm.RecipeOvertook, [EventRef.Place(R), EventRef.Scope(A)], [s0, s1, oldName ?? "旧製法"], $"{Y} {R.Name}：{s0}の{s1}が{oldName ?? "旧製法"}を上回った（旧設備の座礁）");
                C(EventForm.ArtisansRuined, [EventRef.Place(R), EventRef.Scope(A)], [s0], $"{Y} {R.Name}：{s0}の職人が没落（工場化）");
                C(EventForm.UnregisteredLandmass, [EventRef.Place(R), EventRef.Scope(A)], [], $"{Y} {R.Name}州はlandmass.json未登録＝IsPort=falseへ倒した（沈黙回避）");
                C(EventForm.CurrencyReform, [a], [d2, d0], $"{Y} {A.Name}が通貨改革（新平価{d2:F2}・焼却{d0:F0}）");
                var coverMin = new Share(0.25);
                foreach (bool coverTrip in new[] { true, false })
                    C(coverTrip ? EventForm.GoldSuspendedCover : EventForm.GoldSuspendedFiscal, [a], [d2, coverMin], $"{Y} {A.Name}が兌換停止（金本位から強制離脱・{(coverTrip ? $"正貨準備カバー率{d2:P0}<{coverMin:P0}" : "財政不足")}）");
                C(EventForm.PrivilegeStripped, [EventRef.Scope(A)], [s0, d2], $"{Y} {s0}の剥離＝受益層の怒り+{d2:F2}");
                C(EventForm.FactionsMerged, [EventRef.Scope(A)], [s0, s1], $"{Y} {s0}が{s1}に合流した");
                foreach (var sp in new[] { A, Pn })
                    C(EventForm.NoConfidence, [EventRef.Actor(sp)], [], $"{Y} {sp?.Name}で内閣不信任＝繰り上げ総選挙");
                C(EventForm.PartyFounded, [a], [s2], $"{Y} {A.Name}で{s2}が結党した");
                C(EventForm.ManifestoKept, [a], [s2], $"{Y} {A.Name}の与党が公約を果たした（{s2}）");
                C(EventForm.CrownAbolished, [a], [], $"{Y} {A.Name}の議会が王冠を廃した");
                C(EventForm.ShogunateToParliament, [a], [], $"{Y} {A.Name}の幕府が倒れ議会が開かれた");
                C(EventForm.ShogunateToDirectRule, [a], [], $"{Y} {A.Name}の幕府が倒れ親政に復した");
                C(EventForm.GovernanceChanged, [a], [regime], $"{Y} {A.Name}の統治が変わった（{regime}）");
                C(EventForm.CapitalRising, [a, EventRef.Place(R)], [], $"{Y} {A.Name}の首都{R.Name}で蜂起＝政府は首都を出て戦う（内戦）");
                C(EventForm.FactionRose, [a, EventRef.Place(R)], [s2], $"{Y} {A.Name}で{s2}が蜂起し{R.Name}に拠って立った（内戦）");
                foreach (bool won in new[] { true, false })
                    C(won ? EventForm.RevoltWon : EventForm.RevoltCrushed, [a], [s2], won ? $"{Y} {A.Name}で{s2}が蜂起し政府が屈した" : $"{Y} {A.Name}で{s2}の蜂起が鎮圧された");
                C(EventForm.DemandsRaised, [a], [s2, s0], $"{Y} {A.Name}で{s2}が要求を掲げた（{s0}）");
                C(EventForm.DemandsLegislated, [a], [s2], $"{Y} {A.Name}が{s2}の要求を法で受け入れた");
                C(EventForm.ConcededOtherAxis, [a], [s2], $"{Y} {A.Name}が{s2}へ別の軸で譲歩した（本丸の要求は通っていない）");
                C(EventForm.DemandsAccepted, [a], [s2], $"{Y} {A.Name}が{s2}の要求をのんだ");
                C(EventForm.RevoltSuppressed, [a, EventRef.Place(R)], [d0], $"{Y} {A.Name}が{R.Name}の一揆を鎮圧（死者{d0:F0}）");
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
                for (int i = prev; i < log.Count; i++)
                {
                    var r = log.Records[i];
                    Assert.Equal(log[i], r.Text);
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
        Assert.True(calls >= 68, $"対照：見た書き手の呼びが {calls}（68 未満）");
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
    }
}
