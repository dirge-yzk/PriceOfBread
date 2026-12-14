using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// (1145) c112hy 高い帯の冷め方の枝の恒等の計器 dipcool_s（試合×四半期・1 行）。力学の値を 1 つも書かない・乱数を引かない・世界を書かない。
// 外交の月の DriftTension の頭で、緊張の表・従属の表・遺恨の表・国の敗戦の衝撃を計器が自分で読み（DefeatedShock・CannotDeclareWar・CoolSlot は呼ばない）、
// 同じ盤面で〈旧の規則＝ハイエナの枝あり（率は旧の既定 2.0）〉と〈新の規則＝ハイエナの枝なし〉の 2 つの冷めた後の値を自分で組む。
// 緊張の走査の直後（遺恨の風化の前）に、エンジンが実際に書いた値を同じ鍵で読み、どちらの規則に合ったかを数える。
public static partial class Instruments
{
    internal const string DipcoolHeaderText = "quarter\tyear\tmonths\tlowRows\thighRows\tfrozenRows\toldHyenaRows\tfreshRows\toldHyenaFreshRows\t"
        + "obsHyenaRows\tobsHyenaFreshRows\tobsBothRows\tobsOtherRows\tgrudgeRows\tpeaceRows\t"
        + "maxAbsDiffNewGrudge\tmaxAbsDiffNewHigh\tmaxAbsDiffOldHigh\tmaxAbsDiffFrozen\tmaxAbsDiffLow\t"
        + "sumObsCoolGrudge\tsumOldCoolGrudge\tsumNewCoolGrudge\tsumObsCoolFresh\tsumOldCoolFresh\tsumNewCoolFresh\tsumObsCoolFrozen\tsumFrozenRuleCool"
        + "\tmedRefuseSides\tmedAllyOld\tmedNoAlly\tmedAllyFirst"   // (1708) c209ma 調停の拒否の 4 列（MedRefuseTally）
        + "\tembPeacePairs\tembExitRows\tembReleasedRows\tembReleasedAgeMonthsSum\tembPeaceAgeMedMonths"   // (1889) c262eb 平時の禁輸の 5 列（DipcoolEmbargoBefore／After）
        + "\tembExitRowsOld\tembReraiseRows\tembReraiseGapMonthsSum\tembAltRampRows\tembAltRampAgeSum";   // (1893) c263eb 旧の線の資格・往復・ならしだけの形の候補の 5 列

    /// <summary>旧の規則の率（p06 の DefeatShockTensionRelief の旧の既定・月×衝撃）。係数が 0 の木でも旧の規則を同じ盤面で数えるため、計器が自分で持つ。</summary>
    internal const double DipcoolOldRelief = 2.0;
    /// <summary>旧の規則の保護が効く衝撃の下限（係数 DefeatShockProtectMin の削除前の既定 0.3・(1154) で係数ごと消した＝計器が自分の定数で持つ・列の値は変えない）。</summary>
    internal const double DipcoolProtectMin = 0.3;
    /// <summary>規則に合ったと数える差の許し（緊張の単位）。</summary>
    internal const double DipcoolMatchTol = 1e-9;

    /// <summary>1 つの組の頭の断面と、2 つの規則の冷めた後の値（純関数で組む）。</summary>
    internal readonly record struct DipcoolRow(long Key, double T, double Grudge, double Shock, bool Frozen, int OldBranch, double OldAfter, double NewAfter);

    internal sealed class DipcoolPre { public readonly List<DipcoolRow> Rows = new(); }

    sealed class DipcoolAcc
    {
        public int Months, Low, High, Frozen, OldHy, Fresh, OldHyFresh, ObsHy, ObsHyFresh, ObsBoth, ObsOther, Grudge, Peace;
        public double MaxNewGrudge, MaxNewHigh, MaxOldHigh, MaxFrozen, MaxLow;
        public double ObsG, OldG, NewG, ObsF, OldF, NewF, ObsFrozen, RuleFrozen;
        public int MedRef, MedAllyOld, MedNoAlly, MedAllyFirst;   // (1708) c209ma
        public int EmbPeace, EmbExit, EmbReleased; public double EmbAge, EmbPeaceAgeMed;   // (1889) c262eb
        public int EmbExitOld, EmbReraise, EmbAltRamp; public double EmbReraiseGap, EmbAltRampAge;   // (1893) c263eb
    }
    sealed class DipcoolSink { public DipcoolAcc Acc = new(); public System.IO.StreamWriter? W; public readonly HashSet<(War, Power, Power)> MedSeen = new();
        public int EmbClock; public readonly Dictionary<long, int> EmbStart = new();
        public readonly Dictionary<long, int> EmbRelAt = new(); public readonly HashSet<long> EmbAltSeen = new(); }   // (1893) c263eb この出口で外れた月（往復）と、ならしだけの形の資格に入った続き（計器だけ・世界に書かない・セーブに載らない）   // (1889) c262eb 計器の月の数と、平時の禁輸の組を最初に見た月（計器だけ・世界に書かない・セーブに載らない）   // MedSeen：(1708) c209ma 同盟中の拒否の初回の組（計器だけ・Contains だけ）
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Diplomacy, DipcoolSink> DipcoolSinks = new();

    /// <summary>枝の番号：0＝低い帯・1＝凍結（従属）・2＝ハイエナ・3＝遺恨（遺恨＞0）・4＝平時（遺恨 0）。</summary>
    internal static (int Branch, double After) DipcoolRule(double t, double grudge, double shock, bool frozen, bool hyena, double band, double decay, double frozenRate, double protectMin)
    {
        if (t < band) return (0, System.Math.Max(0, t - decay));
        if (frozen) return (1, System.Math.Max(0, t - frozenRate));
        if (hyena && shock >= protectMin) return (2, System.Math.Max(0, t - DipcoolOldRelief * shock));
        double g = !(grudge > 0) ? 0 : grudge > 1 ? 1 : grudge;
        double rate = decay * (1.0 - g);
        return (g > 0 ? 3 : 4, rate > 0 ? System.Math.Max(0, t - rate) : t);
    }

    /// <summary>DriftTension の頭：全ての鍵の断面と 2 つの規則の値。衝撃は国の DefeatShock を Id の最初の力から読む。</summary>
    internal static DipcoolPre? DipcoolBefore(Diplomacy d, Coefficients c, Dictionary<long, double> tension, HashSet<long> dependency)
    {
        foreach (var p in d.Powers) if (p.Nation is { WarmupFrozen: true }) return null;   // 助走の月は数えない
        var shock = new Dictionary<int, double>();
        foreach (var p in d.Powers) shock.TryAdd(p.Id, p.Nation?.DefeatShock ?? 0);
        var pre = new DipcoolPre();
        foreach (var kv in tension)
        {
            long k = kv.Key; double t = kv.Value;
            int hi = (int)(k >> 32), lo = (int)(uint)k;
            bool frozen = shock.ContainsKey(hi) && shock.ContainsKey(lo)
                && (dependency.Contains(((long)hi << 32) | (uint)lo) || dependency.Contains(((long)lo << 32) | (uint)hi));
            double sh = System.Math.Max(shock.GetValueOrDefault(hi), shock.GetValueOrDefault(lo));
            double g = d._grudge.GetValueOrDefault(k);
            var o = DipcoolRule(t, g, sh, frozen, true, c.HighTensionBand, c.TensionDecay, c.FrozenTensionDecayRate, DipcoolProtectMin);
            var n = DipcoolRule(t, g, sh, frozen, false, c.HighTensionBand, c.TensionDecay, c.FrozenTensionDecayRate, DipcoolProtectMin);
            pre.Rows.Add(new DipcoolRow(k, t, g, sh, frozen, o.Branch, o.After, n.After));
        }
        return pre;
    }

    /// <summary>緊張の走査の直後：エンジンが書いた値を読み、四半期の数へ積む。</summary>
    internal static void DipcoolAfter(Diplomacy d, Coefficients c, Dictionary<long, double> tension, DipcoolPre pre)
    {
        if (!Tg.Dipcool) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var a = DipcoolSinks.GetValue(d, _ => new DipcoolSink()).Acc;
        a.Months++;
        foreach (var r in pre.Rows)
        {
            double after = tension.GetValueOrDefault(r.Key);
            double dOld = System.Math.Abs(after - r.OldAfter), dNew = System.Math.Abs(after - r.NewAfter);
            if (r.OldBranch == 0) { a.Low++; if (dNew > a.MaxLow) a.MaxLow = dNew; continue; }
            a.High++;
            if (r.OldBranch == 1)
            {
                a.Frozen++; if (dNew > a.MaxFrozen) a.MaxFrozen = dNew;
                a.ObsFrozen += r.T - after; a.RuleFrozen += r.T - r.NewAfter;
                continue;
            }
            if (dNew > a.MaxNewHigh) a.MaxNewHigh = dNew;
            if (dOld > a.MaxOldHigh) a.MaxOldHigh = dOld;
            bool mo = dOld <= DipcoolMatchTol, mn = dNew <= DipcoolMatchTol;
            bool fresh = r.Grudge >= 0.9;
            if (fresh) a.Fresh++;
            if (r.OldBranch == 2)
            {
                a.OldHy++; if (fresh) a.OldHyFresh++;
                if (mo && !mn) { a.ObsHy++; if (fresh) a.ObsHyFresh++; }
            }
            if (mo && mn) a.ObsBoth++;
            else if (!mo && !mn) a.ObsOther++;
            if (r.Grudge > 0)
            {
                a.Grudge++;
                if (dNew > a.MaxNewGrudge) a.MaxNewGrudge = dNew;
                a.ObsG += r.T - after; a.OldG += r.T - r.OldAfter; a.NewG += r.T - r.NewAfter;
                if (fresh) { a.ObsF += r.T - after; a.OldF += r.T - r.OldAfter; a.NewF += r.T - r.NewAfter; }
            }
            else a.Peace++;
        }
    }

    static void DipcoolTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Dipcool) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var sk = DipcoolSinks.GetValue(sim.Diplomacy, _ => new DipcoolSink());
        var a = sk.Acc; sk.Acc = new DipcoolAcc();
        if (!Wants("dipcool_s") || sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        if (sk.W is null) { sk.W = Open("dipcool", seed); sk.W.WriteLine(DipcoolHeaderText); }
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        string I(int v) => v.ToString(inv);
        sk.W.WriteLine(string.Join('\t', I(q), I(sim.Nations[0].World.Year), I(a.Months), I(a.Low), I(a.High), I(a.Frozen), I(a.OldHy), I(a.Fresh), I(a.OldHyFresh),
            I(a.ObsHy), I(a.ObsHyFresh), I(a.ObsBoth), I(a.ObsOther), I(a.Grudge), I(a.Peace),
            F(a.MaxNewGrudge), F(a.MaxNewHigh), F(a.MaxOldHigh), F(a.MaxFrozen), F(a.MaxLow),
            F(a.ObsG), F(a.OldG), F(a.NewG), F(a.ObsF), F(a.OldF), F(a.NewF), F(a.ObsFrozen), F(a.RuleFrozen),
            I(a.MedRef), I(a.MedAllyOld), I(a.MedNoAlly), I(a.MedAllyFirst),
            I(a.EmbPeace), I(a.EmbExit), I(a.EmbReleased), F(a.EmbAge), F(a.EmbPeaceAgeMed),
            I(a.EmbExitOld), I(a.EmbReraise), F(a.EmbReraiseGap), I(a.EmbAltRamp), F(a.EmbAltRampAge)));
    }

    /// <summary>(1708) c209ma 調停を拒んだ側ごとの数（Diplomacy.ExecuteMediation の拒否の枝・宣戦の門の直前に呼ぶ）。旧と新の規則を同じ盤面で数える：
    /// medAllyOld＝調停した列強と交戦中でなく同盟中＝旧の規則（旗 0）なら宣戦の門を通り、新の規則（旗 1）では通らない数。medNoAlly＝交戦中でなく同盟も無い＝どちらの規則でも門を通る数。
    /// medAllyFirst＝medAllyOld のうち戦争×調停した列強×拒んだ側の組の初回だけ＝旧の規則ならその時点で宣戦した数（旗 1 では同じ組の拒否が繰り返されるので延べの medAllyOld と分ける・事前登録 [14]）。
    /// 旗を読まない（定義は旗 0 と 1 で同じ）。交戦の有無は計器が戦争の一覧を自分で走って読み（AtWar を呼ばない）、同盟は状態（HasAlliance）を読むだけ。乱数を引かない・世界を書かない。</summary>
    internal static void MedRefuseTally(Diplomacy d, War war, Power g, Power refuser)
    {
        if (!Tg.Dipcool) return;
        var sk = DipcoolSinks.GetValue(d, _ => new DipcoolSink()); var a = sk.Acc;
        a.MedRef++;
        foreach (var w in d.Wars) if ((w.A == g && w.B == refuser) || (w.A == refuser && w.B == g)) return;
        if (d.HasAlliance(g, refuser)) { a.MedAllyOld++; if (sk.MedSeen.Add((war, g, refuser))) a.MedAllyFirst++; } else a.MedNoAlly++;
    }

    /// <summary>(1889) c262eb 外す段の直前の盤面：交戦でない禁輸の組（PeaceKeys）と、計器が自分で組む外れの資格の組（ExitKeys）。</summary>
    internal sealed class DipcoolEmbPre { public readonly List<long> PeaceKeys = new(); public readonly HashSet<long> ExitKeys = new(); }

    /// <summary>(1889) c262eb 平時の禁輸の出口の恒等の計器（DriftTension の末・外す段の直前）。交戦は計器が戦争の一覧を自分で走って読み（AtWar・WarKeySet を呼ばない）、
    /// 外れの資格〈交戦でない・緊張＜RivalTensionThreshold（(1893) で友好の線から移した・旧の線 FriendlyTensionMax の資格は embExitRowsOld に同じ盤面で数える）・両向きの TensionRampRemaining が正でない（挑発のならしが流れ切った・緩和の負のならしは止めない）〉を自分で組む。旧の規則（外さない）の木でも同じ盤面で数える。乱数を引かない・世界を書かない。</summary>
    internal static DipcoolEmbPre? DipcoolEmbargoBefore(Diplomacy d, Coefficients c, Dictionary<long, double> tension, HashSet<long> embargo)
    {
        if (!Tg.Dipcool) return null;
        var sk = DipcoolSinks.GetValue(d, _ => new DipcoolSink()); var a = sk.Acc;
        sk.EmbClock++;
        var war = new HashSet<long>();
        foreach (var w in d.Wars) { int x = w.A.Id, y = w.B.Id; war.Add(x < y ? ((long)x << 32) | (uint)y : ((long)y << 32) | (uint)x); }
        var byId = new Dictionary<int, Power>();
        foreach (var p in d.Powers) byId.TryAdd(p.Id, p);
        var pre = new DipcoolEmbPre();
        foreach (long k in embargo)
        {
            if (war.Contains(k)) { sk.EmbRelAt.Remove(k); continue; }   // (1893) 交戦の禁輸に入った組は往復に数えない
            pre.PeaceKeys.Add(k);
            if (sk.EmbStart.TryAdd(k, sk.EmbClock) && sk.EmbRelAt.Remove(k, out int r0)) { a.EmbReraise++; a.EmbReraiseGap += sk.EmbClock - r0; }   // (1893) 往復：この出口で外れた組に再び平時の禁輸が立った
            Power? pa = byId.GetValueOrDefault((int)(k >> 32)), pb = byId.GetValueOrDefault((int)(uint)k);
            bool rampUp = pa is not null && pb is not null && (d.TensionRampRemaining(pa, pb) > 0 || d.TensionRampRemaining(pb, pa) > 0);
            double tk = tension.GetValueOrDefault(k);
            if (tk < c.RivalTensionThreshold && !rampUp) pre.ExitKeys.Add(k);   // (1893) 新の線＝ライバルの線
            if (tk < c.FriendlyTensionMax && !rampUp) a.EmbExitOld++;          // (1893) 同じ盤面の旧の線＝友好の線（(1889) の形）
            if (!rampUp && sk.EmbAltSeen.Add(k)) { a.EmbAltRamp++; a.EmbAltRampAge += sk.EmbClock - sk.EmbStart[k]; }   // (1893) 形の候補〈ならしだけ・線なし〉の資格に、この続きで初めて入った
        }
        var peace = new HashSet<long>(pre.PeaceKeys);
        foreach (long k in new List<long>(sk.EmbStart.Keys)) if (!peace.Contains(k)) { sk.EmbStart.Remove(k); sk.EmbAltSeen.Remove(k); }   // 交戦に入った組・他の口で外れた組は最初から数え直す
        a.EmbPeace = pre.PeaceKeys.Count; a.EmbExit += pre.ExitKeys.Count;
        // 外す段の前に平時の禁輸として残る組の長さ（月）の中央＝外れずに残る錠の長さの記録（四半期の最後の月の値）
        var ages = new List<int>(pre.PeaceKeys.Count);
        foreach (long k in pre.PeaceKeys) ages.Add(sk.EmbClock - sk.EmbStart[k]);
        ages.Sort();
        a.EmbPeaceAgeMed = ages.Count == 0 ? 0 : ages.Count % 2 == 1 ? ages[ages.Count / 2] : 0.5 * (ages[ages.Count / 2 - 1] + ages[ages.Count / 2]);
        return pre;
    }

    /// <summary>(1889) c262eb 外す段の直後：段の前に平時の禁輸だった組のうち禁輸でなくなった組（エンジンが実際に外した量）と、その組の長さ（月）。</summary>
    internal static void DipcoolEmbargoAfter(Diplomacy d, HashSet<long> embargo, DipcoolEmbPre pre)
    {
        var sk = DipcoolSinks.GetValue(d, _ => new DipcoolSink()); var a = sk.Acc;
        foreach (long k in pre.PeaceKeys)
        {
            if (embargo.Contains(k)) continue;
            a.EmbReleased++;
            if (sk.EmbStart.Remove(k, out int s0)) a.EmbAge += sk.EmbClock - s0;
            sk.EmbAltSeen.Remove(k); sk.EmbRelAt[k] = sk.EmbClock;   // (1893) 往復の見張り：この出口で外れた月
        }
    }

    static void DipcoolClose(MultiNationSim sim)
    {
        if (!Tg.Dipcool) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (DipcoolSinks.TryGetValue(sim.Diplomacy, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
