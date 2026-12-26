using System.Collections.Generic;
using System.Globalization;
namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・エンジンの欄を足さない（置き場は ConditionalWeakTable だけ）。〔履歴 InstrumentsWar.cs#1〕
public static partial class Instruments
{
    /// <summary>入口の札の名前（添字＝札の番号）。参戦＝ally・suzerain・calltoarms（主の開戦ではない）。</summary>
    internal static readonly string[] WarCodeNames = ["unknown", "main", "subjugate", "declare", "ally", "suzerain", "civil", "ultimatum", "calltoarms", "mediation", "secession"];
    internal static bool WarIsJoin(int code) => code is 4 or 5 or 8;

    /// <summary>CanInvade の理由の文字列（World.cs の文字列そのまま）。添字＝件数の列。末尾の other は未知の文字列。</summary>
    internal static readonly string[] WarReasons = ["", "外交なし", "自国", "従属中", "標的が弱小国でない", "既に従属", "奪う領土なし", "交戦中", "同盟国", "属国が上限", "陸の余りが不足", "船が不足", "制海権が不足", "糧食が不足"];
    internal static readonly string[] WarReasonCols = ["ok", "noDip", "self", "selfDep", "weak", "dependent", "noLand", "atWar", "ally", "maxDep", "surplus", "ship", "sea", "canned", "other"];

    /// <summary>影の評価の門の番号（0＝全て通った）。World.CanInvade の門の順。</summary>
    internal static readonly string[] WarShadowGates = ["pass", "selfDep", "dependent", "noLand", "atWar", "ally", "maxDep", "surplus", "ship", "sea", "canned"];
    internal static readonly string[] WarShadowReasons = ["", "従属中", "既に従属", "奪う領土なし", "交戦中", "同盟国", "属国が上限", "陸の余りが不足", "船が不足", "制海権が不足", "糧食が不足"];

    sealed class WarEntryAcc
    {
        public long LastStamp = long.MinValue;
        public int Calls, Evals, TgtNonMinor, TgtRankMissing;
        public readonly int[] Reason = new int[WarReasonCols.Length];
        public readonly int[] Shadow = new int[WarShadowGates.Length];
        public int ShadowCalls;
        public bool CallShadowPass;
        // 呼び 1 回の最初の評価で読んだ状態の和
        public int FiniteCalls;
        public double Land, Force, NeedLand, NeedInternal, NeedSea, PowerMil, LandPower, Own, Reach, Ratio, SA, SC, RA, RC;
        public int RCalls, SCLess;
        public int TauPos, TauPosWeak;   // 評価の組の緊張が正の件数（弱小国の門で落ちた評価だけの件数も）
        public double CurLand, CurNeed, CurB;   // CurB〔履歴 InstrumentsWar.cs#2〕
        public double SumNewNeed;        // SumNewNeed〔履歴 InstrumentsWar.cs#3〕
        public int AllyInvades, AllySubmits, AllyOldOk;   // (1701) c207ca 同盟を結んでいる標的への侵略と屈服（侵略の直後の HasAlliance）・同盟を結ぶ弱小国の標的で同盟の門の他を全て通った評価（旧の規則なら通った数）
        public int NewOk, OldOk, NewOnly;   // NewOnly〔履歴 InstrumentsWar.cs#5〕
        public double SumTau2;           // Σ min(1, 緊張÷140)²（要求×(1−τ²) の τ² の和・F4 の材料）
        public int GateEvals, GateOpen;   // (2193) 力の門（陸の余り）まで来た評価の数とそのうち開いた数
        public double SumGateLeft, SumGateRight;   // (2193) 計器の側で組み直した門の左辺（余り×投射）と右辺（抵抗×(1−τ²)）の和
        public double LsPower = double.NaN, LsWeighted = double.NaN, LsFoe = double.NaN, LsDep = double.NaN;   // (2193) 陸の余りの引く項の内訳（ArmyShape.Compute が最後に求めた時の値：陸の力・敵意の重みの分・交戦中の敵・属国の住民）
    }

    sealed class WarEndBox { public int Verdict; public double RebelTreasury; }

    sealed class WarPairAcc { public double MaxT; public int Ge140, Gt100, Gate, Starts, Submits, Peace, Secession, Ge140NoThreat; }

    sealed class WarSt
    {
        public int NextQ;
        public readonly List<(int Q, int Code)> WarMeta = new();
        public readonly List<string> WarPolity = new();   // (1206) wars_s の rebelPolity・parentPolity（dip.Wars と同じ順）
        public readonly List<int> InvadeQ = new();
        public readonly List<string> InvadeGate = new(); public string? InvadeGateNow;   // (2193) invade_s の門の材料 5 列（侵略の直前）・(2302) 続く 4 列は国の無い土地の税と社会保障と船の見込みと船の負担の見込み
        public readonly List<LandWatch?> InvadeWatch = new(); public LandWatch? InvadeWatchNow;   // invade_s の右端の列＝取った国の無い土地の実の値（月の歩が後から書く）
        public int TagCode = 0, TagA = -1, TagB = -1;
        public readonly Dictionary<int, WarEntryAcc> Entry = new();
        public readonly Dictionary<long, WarPairAcc> Pair = new();
        public int PairsSampled;
        public readonly System.Runtime.CompilerServices.ConditionalWeakTable<War, WarEndBox> Ends = new();   // (1330) wars_s の末尾 2 列＝終戦の判定と反乱国の国庫（終戦の 1 本 EndWar が On のときだけ書く）
        public int[] Band = new int[6];
        public int QSubmits, QPeace, QSecession;
        public readonly int[] QStarts = new int[WarCodeNames.Length];
        public System.IO.StreamWriter? We, Wp, Wb;
        public bool HeaderDone;
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Diplomacy, WarSt> WarSts = new();
    static WarSt WarOf(Diplomacy d) => WarSts.GetValue(d, _ => new WarSt());
    internal static bool WarNoPair = Environment.GetEnvironmentVariable("POB_WAR_NOPAIR") is { Length: > 0 };

    static long WarKey(Power a, Power b) => a.Id < b.Id ? ((long)a.Id << 32) | (uint)b.Id : ((long)b.Id << 32) | (uint)a.Id;
    static string WI(int v) => v.ToString(CultureInfo.InvariantCulture);

    // ---------------------------------------------------------------- 札・q ----------------------------------------------------------------
    /// <summary>入口の札を立てる（呼び手の行の頭・AddBelligerent／StartWar の直前）。組の鍵つき＝別の組の戦争には効かない。</summary>
    internal static void WarTag(Diplomacy d, Power a, Power b, int code) { if (!Tg.War) return; var st = WarOf(d); st.TagCode = code; st.TagA = a.Id; st.TagB = b.Id; }
    /// <summary>既に同じ組の札が立っていなければ立てる（DeclareWar の既定の札＝統一）。</summary>
    internal static void WarTagDefault(Diplomacy d, Power a, Power b, int code)
    {
        if (!Tg.War) return;
        var st = WarOf(d);
        if (st.TagCode != 0 && ((st.TagA == a.Id && st.TagB == b.Id) || (st.TagA == b.Id && st.TagB == a.Id))) return;
        st.TagCode = code; st.TagA = a.Id; st.TagB = b.Id;
    }
    /// <summary>戦争が立った所（WarStarted）：札と、次の Quarter(q) の q を記録する。</summary>
    internal static void WarNoteStart(Diplomacy d, War war)
    {
        if (!Tg.War) return;
        var st = WarOf(d);
        int code = 0;
        if (st.TagCode != 0 && ((st.TagA == war.A.Id && st.TagB == war.B.Id) || (st.TagA == war.B.Id && st.TagB == war.A.Id))) code = st.TagCode;
        st.TagCode = 0;
        if (code == 0 && war.CivilWarParent is not null) code = war.CivilWarSecession ? 10 : 6;
        st.WarMeta.Add((st.NextQ, code));
        st.WarPolity.Add(war.CivilWarParent is null ? "-"+"	"+"-" : war.CivilWarPolity.ToString() + "	" + (war.CivilWarParent.Nation?.Polity.ToString() ?? "-"));   // (1206) 反乱側の政体（蜂起の時に決めた物）と親の政体（蜂起の時）
        st.QStarts[code]++;
        var acc = PairAccOf(st, war.A, war.B);
        acc.Starts++;
    }
    internal static void WarNoteInvade(Diplomacy d, Power invader, Power target, bool submitted)
    {
        if (!Tg.War) return;
        var st = WarOf(d);
        st.InvadeQ.Add(st.NextQ); st.InvadeGate.Add(st.InvadeGateNow ?? InvadeGateBlank); st.InvadeGateNow = null;
        bool land = submitted && target.Nation is null && st.InvadeWatchNow is not null && invader.Nation is not null; st.InvadeWatch.Add(land ? st.InvadeWatchNow : null);
        if (land) { st.InvadeWatchNow!.Start = Calendar.MonthIndexOfTick(invader.Nation!.Tick); LandWatches.GetOrCreateValue(invader.Nation).Add(st.InvadeWatchNow); }   // 屈服＝土地はその場で州になった
        st.InvadeWatchNow = null;
        if (!d.HasAlliance(invader, target)) return;   // (1701) c207ca 侵略の直後（Subjugate は国の標的を消さない＝同盟の鍵は残る）に、その組が同盟を結んでいたか
        if (!st.Entry.TryGetValue(invader.Id, out var acc)) st.Entry[invader.Id] = acc = new WarEntryAcc();
        acc.AllyInvades++; if (submitted) acc.AllySubmits++;
    }
    /// <summary>(1330) 終戦の 1 本（EndWar）が EndedWars へ追記した直後（Instruments.On のときだけ）：判定（WarVerdict の整数＝0 白紙・1 A 勝ち・2 B 勝ち）と、内戦なら反乱国（B）の国庫を、終わりの月の値で写す。外国戦は nan。</summary>
    internal static void WarNoteEnd(Diplomacy d, War war)
    {
        if (!Tg.War) return;
        if (d.EndedWars.Count == 0) return;
        var rebel = war.CivilWarParent is null ? null : war.A == war.CivilWarParent ? war.B : war.A;   // ResolvePeace の cwRebel と同じ読み（反乱国は A にも B にも立つ）
        double tr = rebel?.Nation is { } rn ? rn.Treasury.Value : double.NaN;
        WarOf(d).Ends.AddOrUpdate(war, new WarEndBox { Verdict = (int)d.EndedWars[^1].Verdict, RebelTreasury = tr });
    }
    /// <summary>wars_s の末尾 2 列（verdictCode・rebelTreasuryEnd）。終わっていない戦争は -1 と nan。</summary>
    static string WarEndCols(Diplomacy d, War war) => WarOf(d).Ends.TryGetValue(war, out var b) ? WI(b.Verdict) + "	" + F(b.RebelTreasury) : "-1	nan";
    internal static string WarPolityCols(Diplomacy d, int i) { var st = WarOf(d); return i < st.WarPolity.Count ? st.WarPolity[i] : "-"+"	"+"-"; }
    static string WarMetaCols(Diplomacy d, int i)
    {
        var st = WarOf(d);
        return i < st.WarMeta.Count ? WI(st.WarMeta[i].Q) + "\t" + WarCodeNames[st.WarMeta[i].Code] : "-1\tnone";
    }
    internal static readonly string InvadeGateHeader = "\tlandSurplus\tprojection\tresistance\ttension\ttensionNoThreat" + "\tlandTaxPerMonth\tlandBenefitPerMonth\tlandShipPerMonth\tlandShipBurdenIndex" + "\tlandShipBurdenAddedIndex\tlandCount\tlandShipBurdenAddedLandCount" + LandYearHeader(5) + LandYearHeader(20);
    static string LandYearHeader(int y) => $"\tland{y}yHeldCount\tland{y}yTaxPerMonth\tland{y}yMonopolyPerMonth\tland{y}yAdminPerMonth\tland{y}yShipPerMonth\tland{y}yPublicPerMonth\tland{y}yBuildPerMonth\tland{y}yStateFactoryPerMonth\tland{y}yBenefitPerMonth\tland{y}yArmyPerMonth";
    const string LandBlank = "\tnan\tnan\tnan\tnan", InvadeGateBlank = "\tnan\tnan\tnan\tnan\tnan" + LandBlank;
    static string InvadeGateCols(Diplomacy d, int i) { var st = WarOf(d); return (i < st.InvadeGate.Count ? st.InvadeGate[i] : InvadeGateBlank) + LandActualCols(i < st.InvadeWatch.Count ? st.InvadeWatch[i] : null); }

    /// <summary>取った国の無い土地の見張り：月の歩で最初に付いた船の負担と、5 年後・20 年後の 1 年の実の税・専売・行政・船と、国がその州で払った残りの額（取った国の World ごと＝国どうしの並列の月の歩が同じ表を触らない）。</summary>
    sealed class LandWatch
    {
        public readonly HashSet<string> Names = new(StringComparer.Ordinal); public double Added = double.NaN; public int AddedLands; public bool FirstDone; public long Start;
        public readonly int[] Months = new int[LandYears.Length]; public readonly double[,] Sum = new double[LandYears.Length, LandActualN];   // 列＝持っている土地の数・税・専売・行政・船（見込みと同じ式を今の船腹と物価で読む＝払った額ではない）・ほかの払いの全部（教育・医療費・民営の補助など）・国営工場の工事の材料・国営工場の損（利潤は負）・社会保障と年金・その州に居る兵の給与（国の定員を州へ配った分）
    }
    const int LandActualN = 10;
    static readonly int[] LandYears = [5, 20];
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, List<LandWatch>> LandWatches = new();
    static int LandWindow(World w, LandWatch x) { long m = Calendar.MonthIndexOfTick(w.Tick) - x.Start; for (int k = 0; k < LandYears.Length; k++) if (m >= LandYears[k] * 12 && m < LandYears[k] * 12 + 12) return k; return -1; }

    /// <summary>植民地の月の歩（Colonial.Step）が州ごとに付けた船の負担（<paramref name="burden"/>＝蒸気の割り引きの前・<paramref name="relief"/>＝割り引き）と、同じ月の州の専売の取り・行政の払い。最初の月の負担は割り引きの前で見込みと比べる＝月ごとの汽船の解禁の揺れを混ぜない。</summary>
    internal static void LandBurden(World w, Region r, double burden, double relief)
    {
        if (!Tg.War || !LandWatches.TryGetValue(w, out var list)) return;
        foreach (var x in list)
        {
            if (!x.Names.Contains(r.Name)) continue;
            if (!x.FirstDone) { x.Added = double.IsNaN(x.Added) ? burden : x.Added + burden; x.AddedLands++; }
            int k = LandWindow(w, x); if (k < 0) continue;
            x.Sum[k, 0]++; x.Sum[k, 2] -= r.StateSpent[(int)TreasuryCat.StateMonopoly]; x.Sum[k, 3] += r.StateSpent[(int)TreasuryCat.Admin]; x.Sum[k, 4] += burden * relief * LandShipBill(w, w.Coef);
            for (int i = 0; i < r.StateSpent.Length; i++)
                switch ((TreasuryCat)i) { case TreasuryCat.StateMonopoly or TreasuryCat.Admin: break; case TreasuryCat.Army: x.Sum[k, 9] += r.StateSpent[i]; break; case TreasuryCat.FactoryBuild: x.Sum[k, 6] += r.StateSpent[i]; break; case TreasuryCat.StateFactory: x.Sum[k, 7] += r.StateSpent[i]; break; default: x.Sum[k, 5] += r.StateSpent[i]; break; }
        }
    }
    /// <summary>月の歩の終わり＝最初の月の負担を閉じる（次の月からは足さない）。</summary>
    internal static void LandBurdenEnd(World w) { if (Tg.War && LandWatches.TryGetValue(w, out var list)) foreach (var x in list) x.FirstDone = true; }
    /// <summary>徴税（Fiscal.Step）が層から取る額。毎月 1 回呼ばれる＝窓の月を数える口を兼ねる。</summary>
    internal static void LandTax(World w, List<Pop> payers, List<double> claims)
    {
        if (!On || !Tg.War || !LandWatches.TryGetValue(w, out var list)) return;
        foreach (var x in list)
        {
            int k = LandWindow(w, x); if (k < 0) continue;
            x.Months[k]++; var mine = new HashSet<Pop>();
            foreach (var r in w.Regions) if (x.Names.Contains(r.Name)) foreach (var p in r.Pops) mine.Add(p);
            for (int i = 0; i < payers.Count; i++) if (mine.Contains(payers[i])) x.Sum[k, 1] += claims[i];
        }
    }
    /// <summary>国庫が層へ配った社会保障・年金（<paramref name="paid"/>＝実際に動いた額）のうち、見張りの土地の住民の分。重み null＝頭数。</summary>
    internal static void LandBenefit(World w, List<Pop> to, List<double>? weights, double paid)
    {
        if (!On || !Tg.War || !LandWatches.TryGetValue(w, out var list) || !(paid > 0)) return;
        double total = 0; for (int i = 0; i < to.Count; i++) total += weights?[i] ?? to[i].Size;
        foreach (var x in list)
        {
            int k = LandWindow(w, x); if (k < 0) continue;
            var mine = new HashSet<Pop>(); foreach (var r in w.Regions) if (x.Names.Contains(r.Name)) foreach (var p in r.Pops) mine.Add(p);
            for (int i = 0; i < to.Count; i++) if (mine.Contains(to[i])) x.Sum[k, 8] += paid * (weights?[i] ?? to[i].Size) / total;
        }
    }
    static string LandActualCols(LandWatch? x)
    {
        string s = "\t" + F(x?.Added ?? double.NaN) + "\t" + (x is null ? "nan" : WI(x.Names.Count)) + "\t" + (x is null ? "nan" : WI(x.AddedLands));
        for (int k = 0; k < LandYears.Length; k++) for (int j = 0; j < LandActualN; j++) s += "\t" + F(x is not null && x.Months[k] == 12 ? x.Sum[k, j] / 12 : double.NaN);
        return s;
    }
    /// <summary>船の負担 1 あたりの月の船の代金（計器の側の組み直し）。</summary>
    static double LandShipBill(World w, Coefficients c)
    {
        double steam = Colonial.SteamRelief(w, c).Steam;
        return w.ShipCapacity / (1 + w.ColonialShipBurden) * c.TransportDecay / c.TransportCapPerUnit * w.CostPriceLevel * ((1 - steam) * Catalog.RefPrices[Catalog.SailingShipId] + steam * Catalog.RefPrices[Catalog.SteamshipId] / c.ShipTier2CapMult);
    }

    /// <summary>(2302) 国の無い土地の損得の見込みを計器の側で組む（エンジンの LandRatesOf・LandGainOf・ShipBurdenOf を呼ばない。SteamRelief からは状態の汽船の割合だけを読み、割り引きは自分で組む・設計 root1226_emptyland.md 版 3 の式）。国のある標的は nan。</summary>
    static string InvadeLandCols(Coefficients c, Power self, Power t, LandWatch wait)
    {
        if (t.Nation is not null || self.Nation is not { Diplomacy: { } d } w) return LandBlank;
        double farmK = 0, farmTax = 0, oldK = 0, massK = 0, oldAllK = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops) { oldAllK += p.Size * p.AgeShare(60, double.PositiveInfinity); if (!p.Closed && !p.IsModernElite) massK += p.Size; }
        double perHead = massK > 0 ? Fiscal.WelfareClaim(w, c, w.SocialSecurity) / massK : 0, perOld = oldAllK > 0 ? Fiscal.PensionClaim(w, c, w.SocialSecurityLaw) / oldAllK : 0;   // 今の請求÷今の受け手＝1 人あたり
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
                if (p.ClassId == PopClass.Peasant && p.Size > 0)
                {
                    farmK += p.Size; oldK += p.Size * p.AgeShare(60, double.PositiveInfinity);
                    farmTax += Fiscal.AssessPop(w, c, p, c.TaxConsentWeight > 0 ? InterestGroups.SuffrageInclusion(w, r, p) : null, w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax).Total;
                }
        double steam = Colonial.SteamRelief(w, c).Steam, mult = c.ShipTier2CapMult * Discovery.GoodGate(w.Region, c.ShipTier2GoodId), relief = mult > 1 ? 1 - steam * (1 - 1 / mult) : 1, taxM = 0, dole = 0, burden = 0;
        foreach (var col in t.ColonyList)
        {
            wait.Names.Add(col.Name);
            var (lat, lon) = Places.Coord(col.Name); bool known = lat != 0 || lon != 0;
            taxM += farmK > 0 ? col.PopSize * farmTax / farmK * (Places.RuleOf(col.Name) is { } rule ? CedeDelivery(rule[0], rule[1], 0, c) : CedeDelivery(0, 1, 0, c)) : 0;
            dole += col.PopSize * (perHead + (farmK > 0 ? perOld * oldK / farmK * (Places.RuleOf(col.Name) is { } own ? own[0] : 0) : 0));
            burden += known ? col.PopSize / d.ColonyUnitPop * c.ColonyShipOccupyPerDist * Geo.SeaDistanceKm(w.Latitude, w.Longitude, lat, lon, d.ChokeOpenFor(Diplomacy.SuezId, self), d.ChokeOpenFor(Diplomacy.PanamaId, self)) / 10_000.0 : 0;
        }
        return "\t" + F(taxM) + "\t" + F(dole) + "\t" + F(burden * relief * LandShipBill(w, c)) + "\t" + F(burden);
    }
    /// <summary>(2193) World.Invade の頭（門を通った後・屈服か開戦の前）：余り・投射・抵抗・緊張・脅威を除いた緊張と、(2302) 国の無い土地の損得の見込みを計器の側で組んで持つ。</summary>
    internal static void InvadeGateBefore(Diplomacy d, Coefficients c, Power self, Power t)
    {
        if (!Tg.War) return;
        using var projBypass = new Diplomacy.ProjectionBypass(d);
        WarOf(d).InvadeGateNow = "\t" + F(self.LandSurplus) + "\t" + F(d.Projection(self, t, c)) + "\t" + F(ResistanceOf(t, c)) + "\t" + F(d.Tension(self, t)) + "\t" + F(NoThreatTension(d, self, t)) + InvadeLandCols(c, self, t, WarOf(d).InvadeWatchNow = new LandWatch());
    }
    /// <summary>(2193) ArmyShape.Compute が国ごとに余りを書いた直後：引いた項の内訳。</summary>
    internal static void WarLandSplit(Diplomacy d, Power p, double weighted, double foe, double dep)
    {
        if (!Tg.War) return;
        var st = WarOf(d);
        if (!st.Entry.TryGetValue(p.Id, out var acc)) st.Entry[p.Id] = acc = new WarEntryAcc();
        acc.LsPower = p.LandPower; acc.LsWeighted = weighted; acc.LsFoe = foe; acc.LsDep = dep;
    }
    static string WarInvadeQ(Diplomacy d, int i) { var st = WarOf(d); return WI(i < st.InvadeQ.Count ? st.InvadeQ[i] : -1); }

    /// <summary>試験用：記録された (q, 札の番号) の並び（dip.Wars と同じ順）。</summary>
    internal static IReadOnlyList<(int Q, int Code)> WarMetaOf(Diplomacy d) => WarOf(d).WarMeta;

    static WarPairAcc PairAccOf(WarSt st, Power a, Power b)
    {
        long k = WarKey(a, b);
        if (!st.Pair.TryGetValue(k, out var acc)) st.Pair[k] = acc = new WarPairAcc();
        return acc;
    }
    /// <summary>組の出来事（1＝AI の屈服・2＝講和の置き直し・3＝分離の置き直し）。</summary>
    internal static void WarPairEvent(Diplomacy d, Power a, Power b, int kind)
    {
        if (!Tg.War) return;
        var st = WarOf(d); var acc = PairAccOf(st, a, b);
        if (kind == 1) { acc.Submits++; st.QSubmits++; }
        else if (kind == 2) { acc.Peace++; st.QPeace++; }
        else { acc.Secession++; st.QSecession++; }
    }

    // ---------------------------------------------------------------- 月の標本 ----------------------------------------------------------------
    /// <summary>外交の月の歩の頭（または四半期の末）：全ての組の緊張を読む。四半期の最初の月（month%3==0）の頭は前の四半期の末なので読まない。</summary>
    internal static void WarPairSample(Diplomacy d, Coefficients c, int month, bool endOfQuarter)
    {
        using var projBypass = new Diplomacy.ProjectionBypass(d);   // (1575) 計器は外交の歩の Projection の表を通さない（計器の開閉で表の埋まる時点を変えない）
        if (!Tg.War) return;
        if (!endOfQuarter && month % Calendar.MonthsPerQuarter == 0) return;
        var st = WarOf(d);
        if (WarNoPair && !endOfQuarter) return;
        double decl = c.WarDeclareTension;
        var ps = d.Powers;
        int n = ps.Count;
        if (endOfQuarter) { st.PairsSampled = 0; System.Array.Clear(st.Band); }
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                var a = ps[i]; var b = ps[j];
                double t = d.Tension(a, b);
                if (endOfQuarter)
                {
                    st.PairsSampled++;
                    st.Band[t <= 0 ? 0 : t <= 20 ? 1 : t <= 70 ? 2 : t <= 100 ? 3 : t < 140 ? 4 : 5]++;
                }
                if (!(t >= 100)) continue;
                var acc = PairAccOf(st, a, b);
                if (t > acc.MaxT) acc.MaxT = t;
                acc.Gt100++;
                if (t >= decl)
                {
                    acc.Ge140++; double threat = 0; foreach (var (why, v) in d.TensionBreakdown(a, b)) if (why == TensionReason.Threat) threat = v; if (t - threat >= decl) acc.Ge140NoThreat++;   // (1697) 計器が公開の内訳から Threat の分を引いて数える（旗に依らず同じ盤面で旧と新の比べ）
                    if (d.WarGateOpen(a, b, c)) acc.Gate++;
                }
            }
    }

    // ---------------------------------------------------------------- 余剰の候補（純関数）----------------------------------------------------------------
    /// <summary>余剰戦力の候補：S_A＝landPotential−(needLand+needInternal)・S_C′＝landPotential×(1−min(1,ratio))−(needLand+needInternal)。ratio＝reach÷自陣営の陸の力（WarScale）。
    /// ratio が NaN／負は 0（届かない）、+∞は 1（全て縛られる）。</summary>
    internal static double WarRatioClamp(double ratio) => !(ratio > 0) ? 0 : ratio >= 1 ? 1 : ratio;

    /// <summary>
    /// τ＝0 で今の要求、τ＝1（緊張＝declare 以上）で 0。〔履歴 InstrumentsWar.cs#6〕
    /// </summary>
    internal static double WarNewNeed(double need, double tension, double declare)
    {
        double tau = !(tension > 0) ? 0 : tension >= declare ? 1 : tension / declare;
        return need * (1 - tau * tau);
    }

    /// <summary>
    /// 〔履歴 InstrumentsWar.cs#7〕
    /// </summary>
    internal static void WarOkPair(double land, double b, double oldNeed, double newNeed, out bool nOk, out bool oOk)
    {
        nOk = land * (1 - b) - newNeed >= 0; oOk = land * (1 - b) - oldNeed >= 0;
    }

    internal static void WarSurplus(double land, double needLand, double needInternal, double ratio, out double sA, out double sC)
    {
        double need = needLand + needInternal;
        sA = land - need;
        double b = WarRatioClamp(ratio);
        sC = land * (1 - b) - need;
    }

    /// <summary>自陣営の陸の力の和（WarScale の分母）を計器が再構成する：p と、p の直接の敵のうち国を持つ相手のどれかと交戦している国（p とは交戦していない）。</summary>
    internal static double WarOwnLand(Diplomacy d, Power p)
    {
        List<Power>? foes = null;
        foreach (var war in d.Wars)
        {
            Power? f = war.A == p ? war.B : war.B == p ? war.A : null;
            if (f is null) continue;
            foes ??= new List<Power>();
            if (!foes.Contains(f)) foes.Add(f);
        }
        if (foes is null) return 0;
        var side = new List<Power> { p };
        foreach (var war in d.Wars)
        {
            Power? f0 = foes.Contains(war.A) ? war.A : foes.Contains(war.B) ? war.B : null;
            if (f0 is null || f0.Nation is null) continue;
            Power m = f0 == war.A ? war.B : war.A;
            if (m == p || side.Contains(m) || d.IsAtWar(m, p)) continue;
            side.Add(m);
        }
        double own = 0;
        foreach (var m in side) { double l = m.LandPower; if (l > 0) own += l; }
        return own;
    }

    // ---------------------------------------------------------------- 影の評価 ----------------------------------------------------------------
    /// <summary>World.CanInvade の弱小国の門より後の門を同じ順で純関数として評価する（弱小国の門は飛ばす）。最初に落ちた門の番号（0＝全て通った）。
    /// (1701) skipAlly＝同盟の門を飛ばす（allyOldOk＝旧の規則なら通った数を同じ定義で数える）。</summary>
    internal static int WarShadowGate(World gw, Diplomacy d, Coefficients c, Power self, Power t, bool skipAlly = false)
    {
        if (d.Suzerain(self) is not null) return 1;
        if (d.Suzerain(t) is not null) return 2;
        if (t.Nation is null && t.ColonyList.Count == 0) return 3;
        if (d.IsAtWar(self, t)) return 4;
        if (!skipAlly && d.HasAlliance(self, t)) return 5;
        if (t.Nation is not null && d.DependentCount(self) >= c.MaxDependents) return 6;   // (2302) 標的に国がある時だけ（World.CanInvade と同じ条件）
        { GateSides(d, c, self, t, out double l, out double r); if (!(self.LandSurplus > 0) || !(l >= r)) return 7; }   // (2193) 陸の余りの門（計器の側で組み直す）
        if (d.IsSeaCrossing(self, t))
        {
            if (gw.InvShipStock() < gw.InvadeShipReq(t)) return 8;
            if (d.SeaControl(self, t) < c.InvadeSeaControlMin) return 9;
        }
        { var rr = gw.InvadeRations(t); if (!(rr.Holdable >= rr.Req)) return 10; }   // (1772) c229ra 糧食の読み口（CanInvade と同じ 1 本）＝列の鍵 canned は読み手の台本のために残す（意味は糧食）
        return 0;
    }

    /// <summary>(2193) 標的の抵抗を計器の側で組む（軍＋InternalGarrisonPerPop×人口÷SoldiersPerMilitary・エンジンの Resistance を呼ばない）。</summary>
    internal static double ResistanceOf(Power t, Coefficients c)
    {
        double people = 0;
        if (t.Nation is { } w) people = w.ComputeTotalPopulation(); else foreach (var col in t.ColonyList) people += col.PopSize;
        return t.Military + c.InternalGarrisonPerPop * people / c.SoldiersPerMilitary;
    }
    /// <summary>(2193) 脅威を除いた緊張を公開の内訳から組む（エンジンの TensionWithoutThreat を呼ばない）。</summary>
    internal static double NoThreatTension(Diplomacy d, Power a, Power b)
    {
        double t = d.Tension(a, b);
        foreach (var (why, v) in d.TensionBreakdown(a, b)) if (why == TensionReason.Threat) t -= v;
        return t;
    }
    /// <summary>(2193) 陸の余りの門の左辺と右辺を計器の側で組む（Diplomacy.LandSurplusGate を呼ばない）。余り＞0 の条件は呼び手が見る。</summary>
    internal static void GateSides(Diplomacy d, Coefficients c, Power self, Power t, out double left, out double right)
    {
        using var projBypass = new Diplomacy.ProjectionBypass(d);   // 計器は外交の歩の Projection の表を通さない
        double hostile = NoThreatTension(d, self, t);
        double tau = hostile <= 0 ? 0 : hostile / c.WarDeclareTension;
        left = self.LandSurplus * d.Projection(self, t, c);
        right = ResistanceOf(t, c) * (1 - tau * tau);
    }

    static int WarReasonIndex(string reason)
    {
        for (int i = 0; i < WarReasons.Length; i++) if (WarReasons[i] == reason) return i;
        return WarReasons.Length;   // other
    }

    /// <summary>TryAiSubjugate の CanInvade の評価 1 件（Diplomacy.TryAiSubjugate の CanInvade の呼びと同じ行から）。reason＝CanInvade の戻りの理由（通れば空）。</summary>
    internal static void WarEval(Diplomacy d, Coefficients c, Power great, Power target, string reason)
    {
        using var projBypass = new Diplomacy.ProjectionBypass(d);   // (1575) 計器は外交の歩の Projection の表を通さない（計器の開閉で表の埋まる時点を変えない）
        if (!Tg.War) return;
        if (great.Nation is not { } gw) return;
        var st = WarOf(d);
        if (!st.Entry.TryGetValue(great.Id, out var acc)) st.Entry[great.Id] = acc = new WarEntryAcc();
        var cp = CpOf(d);
        long stamp = cp.Month;
        if (acc.LastStamp != stamp)
        {
            if (acc.CallShadowPass) acc.ShadowCalls++;
            acc.CallShadowPass = false;
            acc.LastStamp = stamp;
            acc.Calls++;
            WarCallSnapshot(acc, d, c, gw, great);
        }
        acc.Evals++;
        int ri = WarReasonIndex(reason);
        acc.Reason[ri]++;
        if (ri == 0 || ri >= 10 && ri <= 13)   // (2193) 力の門まで来た評価（通った・陸の余り・船・制海権・糧食）
        {
            GateSides(d, c, great, target, out double gl, out double gr);
            acc.GateEvals++; if (ri != 10) acc.GateOpen++;
            acc.SumGateLeft += gl; acc.SumGateRight += gr;
        }
        if (target != great && d.RankOf(target) == PowerRank.Minor && d.HasAlliance(great, target) && WarShadowGate(gw, d, c, great, target, skipAlly: true) == 0) acc.AllyOldOk++;   // (1701) 旗に依らない同じ定義
        if (!d._rank.ContainsKey(target.Id)) acc.TgtRankMissing++;
        double tens = d.Tension(great, target);
        if (acc.FiniteCalls > 0)
        {
            double newNeed = WarNewNeed(acc.CurNeed, tens, c.WarDeclareTension);
            WarOkPair(acc.CurLand, acc.CurB, acc.CurNeed, newNeed, out bool nOk, out bool oOk);
            acc.SumNewNeed += newNeed; if (nOk) acc.NewOk++; if (oOk) acc.OldOk++; if (nOk && !oOk) acc.NewOnly++;
        }
        if (tens > 0) { acc.TauPos++; if (reason == "標的が弱小国でない") acc.TauPosWeak++; double tau = System.Math.Min(1.0, tens / c.WarDeclareTension); acc.SumTau2 += tau * tau; }
        if (d.RankOf(target) != PowerRank.Minor) acc.TgtNonMinor++;
        if (reason == "標的が弱小国でない")
        {
            // (2193) 意欲の門を消したので crossWeakWill の列も消した。InvadeWillCost〔履歴 InstrumentsWar.cs#8〕
            int gate = WarShadowGate(gw, d, c, great, target);
            acc.Shadow[gate]++;
            if (gate == 0) acc.CallShadowPass = true;   // (2193) AI だけの投射 0.2 の線を消した＝sh_projFail・sh_projPass の列も消した
        }
    }

    static void WarCallSnapshot(WarEntryAcc acc, Diplomacy d, Coefficients c, World gw, Power great)
    {
        using var projBypass = new Diplomacy.ProjectionBypass(d);   // (1575) 計器は外交の歩の Projection の表を通さない
        double land = ArmyShape.LandPotential(great), force = ArmyShape.ForcePotential(great);
        double ratio = d.WarScale(great, c, out _);
        double own = WarOwnLand(d, great);
        double reach = own > 0 && !double.IsInfinity(ratio) ? ratio * own : double.NaN;
        WarSurplus(land, great.NeedLand, great.NeedInternal, ratio, out double sA, out double sC);
        acc.FiniteCalls++; acc.CurLand = land; acc.CurNeed = great.NeedLand + great.NeedInternal; acc.CurB = WarRatioClamp(ratio);
        acc.Land += land; acc.Force += force; acc.NeedLand += great.NeedLand; acc.NeedInternal += great.NeedInternal; acc.NeedSea += great.NeedSea;
        acc.PowerMil += great.Military; acc.LandPower += great.LandPower; acc.Own += own;
        if (!double.IsNaN(reach)) acc.Reach += reach;
        acc.Ratio += double.IsInfinity(ratio) ? 1 : ratio;
        acc.SA += sA; acc.SC += sC;
        if (land > 1e-12) { acc.RA += sA / land; acc.RC += sC / land; acc.RCalls++; }
        if (sC < sA - 1e-12) acc.SCLess++;
    }

    // ---------------------------------------------------------------- 四半期の末 ----------------------------------------------------------------
    internal const string WarEntryHeader = "quarter\tyear\tnation\trank\tcalls\tevals\ttgtNonMinor\ttgtRankMissing\t"
        + "r_ok\tr_noDip\tr_self\tr_selfDep\tr_weak\tr_dependent\tr_noLand\tr_atWar\tr_ally\tr_maxDep\tr_surplus\tr_ship\tr_sea\tr_canned\tr_other\t"
        + "sh_pass\tsh_selfDep\tsh_dependent\tsh_noLand\tsh_atWar\tsh_ally\tsh_maxDep\tsh_surplus\tsh_ship\tsh_sea\tsh_canned\tsh_calls\t"
        + "landSurplus\tlsLandPower\tlsNeedInternal\tlsNeedLand\tlsFoePush\tlsDepGarrison\tfronts\tgateEvals\tgateOpen\tsumGateLeft\tsumGateRight\t"
        + "sumLand\tsumForce\tsumNeedLand\tsumNeedInternal\tsumNeedSea\tsumPowerMil\tsumLandPower\tsumOwn\tsumReach\tsumRatio\tsumSA\tsumSC\tsumRA\tsumRC\trCalls\tscLessCalls\ttauPos\ttauPosWeak\tsumTau2\tsumNewNeed\tnewOk\toldOk\tnewOnly\tallyInvades\tallySubmits\tallyOldOk";

    internal const string WarPairHeader = "quarter\tnationA\tnationB\ttensionEnd\ttensionMax\tmonthsGe140\tmonthsGt100\twarClock\tgateOpenMonths\tstarts\tsubmits\tpeaceResets\tsecessionResets\tgrudge\thostility\tmonthsGe140NoThreat";
    internal const string WarBandHeader = "quarter\tpairs\tpairsWritten\tpairsSkipped\tb0\tb0_20\tb20_70\tb70_100\tb100_140\tb140\tsubmits\tpeaceResets\tsecessionResets\tstart_unknown\tstart_main\tstart_subjugate\tstart_declare\tstart_ally\tstart_suzerain\tstart_civil\tstart_ultimatum\tstart_calltoarms\tstart_mediation\tstart_secession";

    /// <summary>四半期の末（Instruments.Quarter）：最後の月の標本を取り、3 本の表に q を付けて書く。出来事はこの Quarter(q) の q に属し、NextQ を q+1 にする。</summary>
    static void WarQuarter(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.War) return;
        var d = sim.Diplomacy;
        var st = WarOf(d);
        var c = sim.Nations.Count > 0 ? sim.Nations[0].World.Coef : null;
        if (c is null) { st.NextQ = q + 1; return; }
        WarPairSample(d, c, 0, endOfQuarter: true);
        string qs = WI(q);
        if (!st.HeaderDone)
        {
            st.We = Open("warentry", seed); st.We.WriteLine(WarEntryHeader);
            st.Wp = Open("warpair", seed); st.Wp.WriteLine(WarPairHeader);
            st.Wb = Open("warband", seed); st.Wb.WriteLine(WarBandHeader);
            st.HeaderDone = true;
        }
        // warentry_s：全ての国
        foreach (var n in sim.Nations)
        {
            var w = n.World; var sp = w.SelfPower;
            int pid = sp?.Id ?? -1;
            st.Entry.TryGetValue(pid, out var acc);
            acc ??= new WarEntryAcc();
            if (acc.CallShadowPass) { acc.ShadowCalls++; acc.CallShadowPass = false; }
            double ls = sp?.LandSurplus ?? double.NaN, lp = acc.LsPower, ni = sp?.NeedInternal ?? double.NaN;
            int fr = 0;
            if (sp is not null) foreach (var war in d.Wars) if (war.A == sp || war.B == sp) fr++;
            var sb = new System.Text.StringBuilder();
            void Add(string s) { sb.Append('\t').Append(s); }
            sb.Append(qs); Add(WI(w.Year)); Add(NameOf(w)); Add(sp is null ? "none" : d.RankOf(sp).ToString());
            Add(WI(acc.Calls)); Add(WI(acc.Evals)); Add(WI(acc.TgtNonMinor)); Add(WI(acc.TgtRankMissing));
            foreach (var v in acc.Reason) Add(WI(v));
            foreach (var v in acc.Shadow) Add(WI(v));
            Add(WI(acc.ShadowCalls));
            Add(F(ls)); Add(F(lp)); Add(F(ni)); Add(F(acc.LsWeighted)); Add(F(acc.LsFoe)); Add(F(acc.LsDep)); Add(WI(fr)); Add(WI(acc.GateEvals)); Add(WI(acc.GateOpen)); Add(F(acc.SumGateLeft)); Add(F(acc.SumGateRight));
            Add(F(acc.Land)); Add(F(acc.Force)); Add(F(acc.NeedLand)); Add(F(acc.NeedInternal)); Add(F(acc.NeedSea)); Add(F(acc.PowerMil)); Add(F(acc.LandPower)); Add(F(acc.Own)); Add(F(acc.Reach)); Add(F(acc.Ratio));
            Add(F(acc.SA)); Add(F(acc.SC)); Add(F(acc.RA)); Add(F(acc.RC)); Add(WI(acc.RCalls)); Add(WI(acc.SCLess)); Add(WI(acc.TauPos)); Add(WI(acc.TauPosWeak)); Add(F(acc.SumTau2)); Add(F(acc.SumNewNeed)); Add(WI(acc.NewOk)); Add(WI(acc.OldOk)); Add(WI(acc.NewOnly)); Add(WI(acc.AllyInvades)); Add(WI(acc.AllySubmits)); Add(WI(acc.AllyOldOk));
            st.We!.WriteLine(sb.ToString());
            // 次の四半期へ
            st.Entry[pid] = new WarEntryAcc { LastStamp = acc.LastStamp, LsPower = acc.LsPower, LsWeighted = acc.LsWeighted, LsFoe = acc.LsFoe, LsDep = acc.LsDep };
        }
        // warpair_s：月の最大が 100 以上か出来事のあった組だけ
        int written = 0;
        var byId = new Dictionary<int, Power>();
        foreach (var p in d.Powers) byId[p.Id] = p;
        if (!WarNoPair)
            foreach (var (pairKey, acc) in st.Pair)
            {
                if (!(acc.MaxT >= 100) && acc.Starts + acc.Submits + acc.Peace + acc.Secession == 0) continue;
                int hi = (int)(pairKey >> 32), lo = (int)(uint)pairKey;
                if (!byId.TryGetValue(lo, out var a) || !byId.TryGetValue(hi, out var b)) continue;   // 削除された力はもう読めない
                double h = ArmyShape.Hostility(d, a, b, c);
                st.Wp!.WriteLine(string.Join('\t', qs, NameOf(a), NameOf(b), F(d.Tension(a, b)), F(acc.MaxT), WI(acc.Ge140), WI(acc.Gt100), WI(d._warClock.GetValueOrDefault(pairKey)), WI(acc.Gate),
                    WI(acc.Starts), WI(acc.Submits), WI(acc.Peace), WI(acc.Secession), F(d._grudge.GetValueOrDefault(pairKey)), F(h), WI(acc.Ge140NoThreat)));
                written++;
            }
        var bd = st.Band;
        st.Wb!.WriteLine(string.Join('\t', qs, WI(st.PairsSampled), WI(written), WI(st.PairsSampled - written), WI(bd[0]), WI(bd[1]), WI(bd[2]), WI(bd[3]), WI(bd[4]), WI(bd[5]),
            WI(st.QSubmits), WI(st.QPeace), WI(st.QSecession),
            WI(st.QStarts[0]), WI(st.QStarts[1]), WI(st.QStarts[2]), WI(st.QStarts[3]), WI(st.QStarts[4]), WI(st.QStarts[5]), WI(st.QStarts[6]), WI(st.QStarts[7]), WI(st.QStarts[8]), WI(st.QStarts[9]), WI(st.QStarts[10])));
        st.Pair.Clear(); st.QSubmits = st.QPeace = st.QSecession = 0; System.Array.Clear(st.QStarts);
        st.NextQ = q + 1;
    }

    static void WarClose(MultiNationSim sim)
    {
        if (!WarSts.TryGetValue(sim.Diplomacy, out var st)) return;
        st.We?.Dispose(); st.We = null; st.Wp?.Dispose(); st.Wp = null; st.Wb?.Dispose(); st.Wb = null;
    }
}
