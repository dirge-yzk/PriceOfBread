namespace PriceOfBread.SimCore;

//   formation2_s の maxX・fX は形 A′（X の人口が最大の 1 国）・maxXMain・fXMain は形 A（主の文化が X の国の中の最大）。natCulture は記録（旗 C は入れていない）。
//   tensionwhy_s（四半期の末・列強〔RankOf＝Great〕を含む組で緊張 1 以上）：緊張の終値と理由ごとの内訳（Diplomacy.TensionBreakdown＝読むだけの公開の口）。記録用＝門に使わない。
//   formation2_s（四半期の末・国×統一の規則〔UnificationV1〕）：必要州の直接と従属の数・国の全体と規則の文化の州だけの民族主義の取り分・文化の f（最大の国の X と世界の X）・攻め手の厭戦。
//   unifwar_s（統一の宣戦の可否の評価ごと＝Formations.UnificationWarBlock の口）：旧の規則（標的・交戦・同盟）と新の規則（＋攻め手の厭戦）の判定を同じ盤面で計器が自分で組み、エンジンの判定と並べる。(1681) 末の列＝エンジンが求めた勝ち目（winShare・worth）・両国の Military・勝ち目の判定を重ねた outCode。
//   formhold_s（(1905)・Formations.Check の末の盤面・四半期の末に書く）：名乗った国と、満たす規則が今の段より上の国の 1 行＝名乗りの条件を計器が自分で数え直す（旧の規則と戻りの新の規則を同じ盤面で読む）。
//   計器は Formations と Ideologies の関数を呼ばない（州の札・持ち主・POP・欄を自分で数える）。力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない。
public static partial class Instruments
{
    internal const string Formation2HeaderText = "year\tq\tnation\trule\truleTier\tformationTier\townDirect\townDep\tneed"
        + "\tnatAll\tnatCulture\tweightAll\tweightCulture\tculture\tmaxX\tworldX\tfX\texhaust\twearyNew\tmaxXMain\tfXMain";
    internal static readonly string TensionWhyHeaderText = "year\tq\tnationA\tnationB\trankA\trankB\ttension\t" + string.Join("\t", System.Enum.GetNames<TensionReason>());
    internal const string UnifWarHeaderText = "year\tq\tattacker\ttarget\tplayerFlag\texA\texT\tthreshold\ttargetIn\tatWar\tallied\toldCode\tnewCode\tengineCode\twinShare\tworth\tmilA\tmilT\toutCode";   // (1681) 末の 5 列を足した

    /// <summary>(1905) formhold_s の見出し（Formations.Check の末の盤面・国ごと 1 行）。</summary>
    internal const string FormHoldHeaderText = "year\tq\tnation\tname\tformationTier\tpolityCode\tformedFlag\theldFlag\ttopRule\ttopTier\ttakenFlag";

    sealed class UnifState
    {
        public System.IO.StreamWriter? Wf, Wu, Wt, Wh;
        public readonly System.Collections.Generic.List<string> Pending = new(), PendingHold = new();
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Diplomacy, UnifState> UnifStates = new();

    /// <summary>(1681) 計器が unifwar_s を書くか（読むだけ）＝門が計器のためだけに勝ち目を求めるのは、この表が選ばれている時だけ。</summary>
    internal static bool WantsUnifWar => Tg.Cede && Wants("unifwar_s");

    /// <summary>統一の宣戦の可否の評価 1 件（Formations.UnificationWarBlock の中・Instruments.On の時だけ）。code＝エンジンの判定（UnificationBlock の値）。</summary>
    internal static void UnifWarEval(Diplomacy d, Coefficients c, Power p, Power t, System.Collections.Generic.List<Power> targets, int code, double win, int worth)
    {
        if (!Tg.Cede) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!Wants("unifwar_s") || p.Nation is not { } pw || pw.WarmupFrozen) return;
        bool tin = false; foreach (var x in targets) if (ReferenceEquals(x, t)) { tin = true; break; }
        bool war = d.IsAtWar(p, t), ally = d.HasAlliance(p, t);
        int oldCode = !tin ? 1 : war ? 2 : ally ? 3 : 0;
        int newCode = oldCode == 0 && p.WarExhaustion > c.WarWearyThreshold ? 4 : oldCode;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var sb = new System.Text.StringBuilder();
        sb.Append(I(pw.Year)).Append("\t{Q}\t").Append(NameOf(p)).Append('\t').Append(NameOf(t)).Append('\t').Append(p.IsPlayer ? "1" : "0")
          .Append('\t').Append(FR(p.WarExhaustion)).Append('\t').Append(FR(t.WarExhaustion)).Append('\t').Append(FR(c.WarWearyThreshold))
          .Append('\t').Append(tin ? "1" : "0").Append('\t').Append(war ? "1" : "0").Append('\t').Append(ally ? "1" : "0")
          .Append('\t').Append(I(oldCode)).Append('\t').Append(I(newCode)).Append('\t').Append(I(code));
        // (1681) 勝ち目の判定の列：winShare と worth はエンジンが求めた値を受ける（計器は WarOutlook と Projection を呼ばない＝歩の表を動かさない）。
        // outCode＝新の規則（newCode）に勝ち目の判定を計器が自分で重ねた物（newCode 0 で勝ち目が無ければ 5・エンジンが求めなかった評価は -1）。旗 1 で engineCode と同じ・旗 0 で旧と新を同じ盤面で並べる。
        int outCode = newCode != 0 ? newCode : worth < 0 ? -1 : (win > 0.5 && worth == 1) ? 0 : 5;
        sb.Append('\t').Append(FR(win)).Append('\t').Append(I(worth)).Append('\t').Append(FR(p.Military)).Append('\t').Append(FR(t.Military)).Append('\t').Append(I(outCode));
        UnifStates.GetValue(d, _ => new UnifState()).Pending.Add(sb.ToString());
    }

    /// <summary>(1905) formhold_s の行を貯める（Formations.Check の末・Instruments.On の時だけ・読むだけ）。
    /// 名乗りの条件は計器が自分で数え直す（エンジンの Qualifies・IdentityEligible・HasGained を呼ばない）＝規則のデータ（Formations.Enumerate）と、
    /// 国の州・属国の州（DependentsOf）・元の名・文化・宗教・政体・都（Id 0 の州）・文化の札の初めの持ち数（CultureRealms.Table）を読む。
    /// 行は段＞0 の国と、段を問わず満たす一番上の規則の段が今の段より上の国。formedFlag＝段＞0 かつ今の名が規則の名・heldFlag＝今の名の規則のどれかを満たす・
    /// topRule/topTier＝満たす一番上（同じ段は先の規則・無ければ空と 0）・takenFlag＝行き先（topRule か元の名）を他の国が名か元の名に持つ。
    /// 同じ盤面で旧の規則（段より上へだけ進む）と新の規則（満たさなくなれば戻る）を両方読める：formedFlag 1・heldFlag 0・takenFlag 0 の行＝新の規則なら戻る行。</summary>
    internal static void FormationHold(Diplomacy d)
    {
        if (!Tg.Cede || !Wants("formhold_s")) return;
        var st = UnifStates.GetValue(d, _ => new UnifState());
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var p in d.Powers)
        {
            if (p.Nation is not { } w || w.WarmupFrozen) continue;
            bool formed = false, held = false;
            FormationRule? top = null;
            foreach (var r in Formations.Enumerate())
            {
                bool ok = HoldMeets(d, p, w, r);
                if (p.FormationTier > 0 && r.NewName == p.Name) { formed = true; held |= ok; }
                if (ok && (top is null || r.Tier > top.Tier)) top = r;
            }
            int topTier = top?.Tier ?? 0;
            if (p.FormationTier <= 0 && topTier <= p.FormationTier) continue;
            string target = top?.NewName ?? p.BaseName;
            bool taken = false;
            foreach (var q in d.Powers) if (q != p && (q.Name == target || q.BaseName == target)) { taken = true; break; }
            st.PendingHold.Add(I(w.Year) + "\t{Q}\t" + NameOf(p) + "\t" + p.Name + "\t" + I(p.FormationTier) + "\t" + I((int)w.Polity)
                + "\t" + (formed ? "1" : "0") + "\t" + (held ? "1" : "0") + "\t" + (top?.NewName ?? "") + "\t" + I(topTier) + "\t" + (taken ? "1" : "0"));
        }
    }

    /// <summary>(1905) 計器の数え直し：国 p が規則 r を満たすか（名乗りの条件の欄を計器が自分で読む）。</summary>
    static bool HoldMeets(Diplomacy d, Power p, World w, FormationRule r)
    {
        if (r.ExcludeBaseNames is { } ex && System.Array.IndexOf(ex, p.BaseName) >= 0) return false;
        if (r.ReligionAnyOf is { } ra && System.Array.IndexOf(ra, p.Religion) < 0) return false;
        bool id = (r.BaseNames is null && r.CultureIs is null && r.ReligionIs is null)
               || (r.BaseNames is { } bn && System.Array.IndexOf(bn, p.BaseName) >= 0)
               || (r.CultureIs is { } cu && p.Culture == cu)
               || (r.ReligionIs is { } re && p.Religion == re);
        if (!id) return false;
        if (r.PolityAnyOf is { } pa && System.Array.IndexOf(pa, w.Polity) < 0) return false;
        if (r.CapitalInRange)
        {
            string? cap = null; foreach (var x in w.Regions) if (x.Id == 0) { cap = x.Name; break; }
            if (cap is null || (System.Array.IndexOf(r.RequiredAll, cap) < 0 && (r.AnyOfSet is null || System.Array.IndexOf(r.AnyOfSet, cap) < 0))) return false;
        }
        if (r.CultureOrigin is { } co)
        {
            int now = 0, init = 0;
            foreach (var realm in CultureRealms.Table)
            {
                if (realm.Culture != co) continue;
                foreach (var city in realm.Cities) if (HoldOwns(d, p, city)) now++;
                foreach (var (nation, count) in realm.InitialHeld) if (nation == p.BaseName) { init = count; break; }
                break;
            }
            if (now <= init) return false;
        }
        foreach (var name in r.RequiredAll) if (!HoldOwns(d, p, name)) return false;
        if (r.AnyOfSet is { } set)
        {
            int have = 0; foreach (var name in set) if (HoldOwns(d, p, name)) have++;
            if (have < r.AnyOfMin) return false;
        }
        return true;
    }

    static bool HoldOwns(Diplomacy d, Power p, string name)
    {
        if (p.Nation is { } w) foreach (var x in w.Regions) if (x.Name == name) return true;
        foreach (var q in d.DependentsOf(p))
            if (q.Nation is { } qw) foreach (var x in qw.Regions) if (x.Name == name) return true;
        return false;
    }

    static void UnifTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Cede) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        bool wf = Wants("formation2_s"), wu = Wants("unifwar_s"), wtw = Wants("tensionwhy_s"), wh = Wants("formhold_s");
        if ((!wf && !wu && !wtw && !wh) || sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        var d = sim.Diplomacy;
        var st = UnifStates.GetValue(d, _ => new UnifState());
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string qs = I(q);
        if (wu)
        {
            if (st.Wu is null) { st.Wu = Open("unifwar", seed); st.Wu.WriteLine(UnifWarHeaderText); }
            foreach (var row in st.Pending) st.Wu.WriteLine(row.Replace("{Q}", qs));
        }
        st.Pending.Clear();
        if (wh)   // (1905) formhold_s
        {
            if (st.Wh is null) { st.Wh = Open("formhold", seed); st.Wh.WriteLine(FormHoldHeaderText); }
            foreach (var row in st.PendingHold) st.Wh.WriteLine(row.Replace("{Q}", qs));
        }
        st.PendingHold.Clear();
        if (wtw) TensionWhyRows(st, d, seed, qs);
        if (!wf) return;
        if (st.Wf is null) { st.Wf = Open("formation2", seed); st.Wf.WriteLine(Formation2HeaderText); }
        // 文化ごとの世界の X と、主の文化が X の国のうち最大の国の X（計器が州の札と POP を自分で足す）
        var world = new System.Collections.Generic.Dictionary<string, double>();
        var largest = new System.Collections.Generic.Dictionary<string, double>();
        var largestMain = new System.Collections.Generic.Dictionary<string, double>();
        var own = new System.Collections.Generic.Dictionary<string, double>();
        foreach (var n in sim.Nations)
        {
            own.Clear();
            foreach (var r in n.World.Regions)
            {
                if (r.Culture.Length == 0) continue;
                double pop = 0; foreach (var pp in r.Pops) pop += pp.Size;
                if (!(pop > 0)) continue;
                own[r.Culture] = own.GetValueOrDefault(r.Culture) + pop;
                world[r.Culture] = world.GetValueOrDefault(r.Culture) + pop;
            }
            foreach (var kv in own) if (kv.Value > largest.GetValueOrDefault(kv.Key)) largest[kv.Key] = kv.Value;   // 形 A′
            string main = n.World.SelfPower?.Culture ?? "";
            if (main.Length > 0 && own.TryGetValue(main, out double m) && m > largestMain.GetValueOrDefault(main)) largestMain[main] = m;   // 形 A
        }
        var sb = new System.Text.StringBuilder();
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (w.SelfPower is not { } p) continue;
            var c = w.Coef;
            foreach (var rule in Formations.Rules)
            {
                if (System.Array.IndexOf(Formations.UnificationV1, rule.NewName) < 0 || rule.Tier <= p.FormationTier) continue;
                if (!Formations.IdentityEligible(p, rule)) continue;
                int direct = 0, dep = 0;
                foreach (var name in rule.RequiredAll)
                {
                    bool hasD = false; foreach (var r in w.Regions) if (r.Name == name) { hasD = true; break; }
                    if (hasD) { direct++; continue; }
                    foreach (var q2 in d.DependentsOf(p))
                    {
                        if (q2.Nation is not { } dw) continue;
                        bool hasQ = false; foreach (var r in dw.Regions) if (r.Name == name) { hasQ = true; break; }
                        if (hasQ) { dep++; break; }
                    }
                }
                string cul = rule.CultureIs ?? p.Culture;
                double wa = 0, na = 0, wc = 0, nc = 0;
                foreach (var r in w.Regions)
                {
                    bool inCul = r.Culture == cul;
                    foreach (var pp in r.Pops)
                    {
                        double voice = c.IdeologyVoiceFloor + (1.0 - c.IdeologyVoiceFloor) * InterestGroups.FranchiseVoice(pp, w.Suffrage, c);
                        double wt = pp.Size * pp.Consciousness * voice;
                        if (!(wt > 0)) continue;
                        double s4 = pp.IdeologyShares[(int)Ideology.Nationalism];
                        wa += wt; na += s4 * wt;
                        if (inCul) { wc += wt; nc += s4 * wt; }
                    }
                }
                double wx = world.GetValueOrDefault(cul), mx = largest.GetValueOrDefault(cul), mxm = largestMain.GetValueOrDefault(cul);
                sb.Clear();
                sb.Append(I(w.Year)).Append('\t').Append(qs).Append('\t').Append(NameOf(w)).Append('\t').Append(rule.NewName)
                  .Append('\t').Append(I(rule.Tier)).Append('\t').Append(I(p.FormationTier)).Append('\t').Append(I(direct)).Append('\t').Append(I(dep)).Append('\t').Append(I(rule.RequiredAll.Length))
                  .Append('\t').Append(FR(wa > 1e-9 ? na / wa : 0)).Append('\t').Append(FR(wc > 1e-9 ? nc / wc : 0)).Append('\t').Append(FR(wa)).Append('\t').Append(FR(wc))
                  .Append('\t').Append(cul).Append('\t').Append(FR(mx)).Append('\t').Append(FR(wx)).Append('\t').Append(FR(wx > 0 ? 1.0 - mx / wx : double.NaN))
                  .Append('\t').Append(FR(p.WarExhaustion)).Append('\t').Append(p.WarExhaustion > c.WarWearyThreshold ? "1" : "0")
                  .Append('\t').Append(FR(mxm)).Append('\t').Append(FR(wx > 0 ? 1.0 - mxm / wx : double.NaN));
                st.Wf.WriteLine(sb.ToString());
            }
        }
    }

    /// <summary>(1249) tensionwhy_s の行（列強を含む組・緊張 1 以上）。内訳は TensionBreakdown（理由ごとの寄与・合計は Tension に一致）。</summary>
    static void TensionWhyRows(UnifState st, Diplomacy d, ulong seed, string qs)
    {
        if (st.Wt is null) { st.Wt = Open("tensionwhy", seed); st.Wt.WriteLine(TensionWhyHeaderText); }
        int nr = System.Enum.GetValues<TensionReason>().Length;
        var vals = new double[nr];
        var sb = new System.Text.StringBuilder();
        var ps = d.Powers;
        for (int i = 0; i < ps.Count; i++)
            for (int j = i + 1; j < ps.Count; j++)
            {
                Power a = ps[i], b = ps[j];
                if (a.Nation is not { } wa || b.Nation is null) continue;
                PowerRank ra = d.RankOf(a), rb = d.RankOf(b);
                if (ra != PowerRank.Great && rb != PowerRank.Great) continue;
                double t = d.Tension(a, b);
                if (!(t >= 1.0)) continue;
                System.Array.Clear(vals);
                foreach (var (reason, v) in d.TensionBreakdown(a, b)) vals[(int)reason] = v;
                sb.Clear();
                sb.Append(wa.Year.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(qs).Append('\t').Append(NameOf(a)).Append('\t').Append(NameOf(b))
                  .Append('\t').Append(((int)ra).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(((int)rb).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(FR(t));
                foreach (var v in vals) sb.Append('\t').Append(FR(v));
                st.Wt.WriteLine(sb.ToString());
            }
    }

    static void UnifClose(MultiNationSim sim)
    {
        if (!Tg.Cede) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!UnifStates.TryGetValue(sim.Diplomacy, out var st)) return;
        st.Wf?.Dispose(); st.Wf = null; st.Wu?.Dispose(); st.Wu = null; st.Wt?.Dispose(); st.Wt = null; st.Wh?.Dispose(); st.Wh = null; st.Pending.Clear(); st.PendingHold.Clear();
    }
}
