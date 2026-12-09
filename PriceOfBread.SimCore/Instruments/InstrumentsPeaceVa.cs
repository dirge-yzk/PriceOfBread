namespace PriceOfBread.SimCore;

// (1646) c194va 講和と屈服の 1 件ごとの力の比の計器（peaceva_s）。事前登録 measurements/m1646_20261205_prereg_va.txt [2]。
// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を作らない（持ち物は計器の ConditionalWeakTable）。
// 力の比は計器が自分の式で書く（ColonizeForce・SubmitLine を呼ばない）。投射は歩の表を外して引く（計器が先に表を埋めない）。
// 兵の数は World.ComputeSoldierSizeK（走査の控えを埋めない素の和）。
public static partial class Instruments
{
    internal const string PeaceVaHeaderText = "path\tyear\tmonthAbs\twinner\tloser\twinGreat\tloseGreat\twinRank\tloseRank\twinMil\tloseMil\twinLand\tloseLand\twinSoldK\tloseSoldK\tloseReady\tloseCohesion\tproj\tforce\tline\tratio\tratioS\tabsScore\tcrushing\tcgId\tcgSize\trepAmount\tcaptured\tvEntered\tvAcc\tregionsAtAcc\tvassalMade\tswapTaken\tswapRatio\tregimeImposed\tregionsLost\twinLoseKm\tportShareGain\tsubmit";

    /// <summary>1 件の行（講和は H1〜H4 で埋める・屈服は 1 回で埋める）。</summary>
    internal sealed class PvRec
    {
        public string Path = "", Winner = "", Loser = "", WinRank = "", LoseRank = "", SwapTaken = "";
        public int Year, Month, CgId, Captured = -1, RegionsAtAcc = -1, RegionsLost;
        public bool WinGreat, LoseGreat, Crushing, VEntered, VAcc, VassalMade, RegimeImposed, Submit;
        public double WinMil, LoseMil, WinLand, LoseLand, WinSoldK, LoseSoldK, LoseReady, LoseCohesion, Proj, Force, Line, Ratio, RatioS, AbsScore, Rep = double.NaN, SwapRatio = double.NaN;
        // (1740) c220tp 旧の列 treatyPortLike の席：勝者と敗者の首都の距離（旧の 6000 km の門は読み手が数える）と、敗者の州で勝者の外国の持分が講和の頭から末までに増えた量（計器が自分で走査する）
        public double WinLoseKm = double.NaN, PortShareGain = double.NaN;
        // 断面（行には書かない）：講和の前の宗主・属国・政体と、植民地の割譲の後の州の数
        public Diplomacy.CollapseGroup? Cg; public Power? SuzBefore; public System.Collections.Generic.List<Power> DepsBefore = new();
        public Polity PolityBefore; public int RegionsAfterColonies = -1;
        public System.Collections.Generic.Dictionary<Region, double>? WinShareBefore;
    }

    sealed class PvState
    {
        public readonly System.Collections.Generic.List<PvRec> Recs = new();
        public PvRec? Open;
        public int GidSeq;
        public readonly System.Collections.Generic.Dictionary<Diplomacy.CollapseGroup, int> Gids = new(System.Collections.Generic.ReferenceEqualityComparer.Instance);
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Diplomacy, PvState> PvStates = new();

    static bool PvWanted() => On && Wants("peaceva_s");

    // (1651) 通しの月（外交の歩が渡す月の索引＝_quarter×3＋m）。他の表の選び（Tg.Cede・Tg.War）に依らない自前の置き場（表を選ばない走りは何も積まない）。暦の月ではない＝列の名は monthAbs。
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Diplomacy, System.Runtime.CompilerServices.StrongBox<int>> PvMonths = new();
    internal static void PvMonth(Diplomacy d, int monthAbs)
    {
        if (!PvWanted()) return;
        PvMonths.GetValue(d, _ => new System.Runtime.CompilerServices.StrongBox<int>()).Value = monthAbs;
    }

    /// <summary>勝者（届ける側）と相手（受ける側）の力の比の列を計器の式で埋める。</summary>
    static void PvFill(PvRec r, Diplomacy d, Coefficients c, Power winner, Power loser)
    {
        r.Winner = NameOf(winner); r.Loser = NameOf(loser);
        r.WinRank = d.RankOf(winner).ToString(); r.LoseRank = d.RankOf(loser).ToString();
        r.WinGreat = d.IsGreatPower(winner); r.LoseGreat = d.IsGreatPower(loser);
        r.WinMil = winner.Military; r.LoseMil = loser.Military; r.WinLand = winner.LandPower; r.LoseLand = loser.LandPower;
        r.WinSoldK = winner.Nation is { } ww ? ww.ComputeSoldierSizeK() : double.NaN;
        r.LoseSoldK = loser.Nation is { } lw ? lw.ComputeSoldierSizeK() : double.NaN;
        r.LoseReady = loser.Nation is { } lr ? lr.MilitaryReadiness : double.NaN;
        r.LoseCohesion = loser.Nation is { } lc ? ArmyShape.Cohesion(lc, c) : double.NaN;
        double proj;
        using (new Diplomacy.ProjectionBypass(d)) proj = d.Projection(winner, loser, c);
        r.Proj = proj;
        double reach = System.Math.Max(0.05, proj);
        r.Force = winner.LandPower * reach;
        r.Line = c.ColonizeSubmitRatio * System.Math.Max(c.ColonizeSubmitFloorMilitary, loser.Military);
        r.Ratio = r.Line > 0 ? r.Force / r.Line : double.NaN;
        double spm = c.SoldiersPerMilitary;
        double forceS = r.WinSoldK / spm * (1 - winner.NavalShare.Value) * winner.ArmySkillMul * reach;
        double lineS = c.ColonizeSubmitRatio * System.Math.Max(c.ColonizeSubmitFloorMilitary, r.LoseSoldK / spm);
        r.RatioS = lineS > 0 ? forceS / lineS : double.NaN;
        int y = 0;
        foreach (var p in d.Powers) if (p.Nation is { } pw) { y = pw.Year; break; }
        r.Year = y;
        r.Month = PvMonths.TryGetValue(d, out var pvm) ? pvm.Value : 0;
    }

    /// <summary>H1：ResolvePeace の国どうしの講和の頭（内戦と白紙の後）。</summary>
    internal static void PvPeaceBegin(Diplomacy d, Coefficients c, War war, Power winner, Power loser, Diplomacy.CollapseGroup? cg, double absScore)
    {
        if (!PvWanted()) return;
        var st = PvStates.GetValue(d, _ => new PvState());
        var r = new PvRec { Path = "peace", AbsScore = absScore, Cg = cg };
        PvFill(r, d, c, winner, loser);
        if (cg is not null) { if (!st.Gids.TryGetValue(cg, out int gid)) st.Gids[cg] = gid = ++st.GidSeq; r.CgId = gid; }
        r.SuzBefore = d.Suzerain(loser);
        foreach (var dep in d.DependentsOf(loser)) r.DepsBefore.Add(dep);
        if (loser.Nation is { } lw)
        {
            r.PolityBefore = lw.Polity;
            r.WinShareBefore = new(System.Collections.Generic.ReferenceEqualityComparer.Instance);
            foreach (var reg in lw.Regions) r.WinShareBefore[reg] = PvWinnerShare(reg, winner);
        }
        st.Recs.Add(r); st.Open = r;
    }

    /// <summary>H2：賠償の額と植民地の奪取の数（植民地格の州の割譲の後＝本国の割譲の前の州の数も控える）。</summary>
    internal static void PvRep(Diplomacy d, Power loser, double rep, int captured)
    {
        if (!PvWanted() || !PvStates.TryGetValue(d, out var st) || st.Open is not { } r) return;
        r.Rep = rep; r.Captured = captured;
        r.RegionsAfterColonies = loser.Nation is { } lw ? lw.Regions.Count : -1;
    }

    /// <summary>H3：属国化の席に入った（エンジンの vAcc とその時の州の数）。</summary>
    internal static void PvAcc(Diplomacy d, Power loser, bool vAcc)
    {
        if (!PvWanted() || !PvStates.TryGetValue(d, out var st) || st.Open is not { } r) return;
        r.VEntered = true; r.VAcc = vAcc;
        r.RegionsAtAcc = loser.Nation is { } lw ? lw.Regions.Count : -1;
    }

    /// <summary>H4：割譲の段の末＝条項の結果を断面の差で読む。</summary>
    internal static void PvEnd(Diplomacy d, Coefficients c, Power winner, Power loser, bool crushing)
    {
        if (!PvWanted() || !PvStates.TryGetValue(d, out var st) || st.Open is not { } r) return;
        r.Crushing = crushing;
        r.VassalMade = d.Suzerain(loser) == winner && r.SuzBefore != winner;
        foreach (var dep in r.DepsBefore)
            if (d.Suzerain(dep) == winner)
            {
                r.SwapTaken = NameOf(dep);
                var tmp = new PvRec(); PvFill(tmp, d, c, winner, dep); r.SwapRatio = tmp.Ratio;
                break;
            }
        if (loser.Nation is { } lw)
        {
            r.RegimeImposed = lw.Polity != r.PolityBefore;
            if (r.RegionsAfterColonies >= 0) r.RegionsLost = r.RegionsAfterColonies - lw.Regions.Count;
            if (winner.Nation is { } wf) r.WinLoseKm = Geo.DistanceKm(wf.Latitude, wf.Longitude, lw.Latitude, lw.Longitude);
            double gain = 0;
            foreach (var reg in lw.Regions) gain += PvWinnerShare(reg, winner) - (r.WinShareBefore is { } wb && wb.TryGetValue(reg, out double b0) ? b0 : 0.0);
            r.PortShareGain = gain;
        }
    }

    /// <summary>(1740) 州の持分のうち勝者の名（BaseName か Name）の和（計器が配列を自分で走査する）。</summary>
    static double PvWinnerShare(Region reg, Power winner)
    {
        string key = winner.BaseName.Length > 0 ? winner.BaseName : winner.Name;
        double v = 0;
        for (int k = 0; k < reg.ForeignShares.Length && k < reg.ForeignRulers.Length; k++) if (reg.ForeignRulers[k] == key) v += reg.ForeignShares[k];
        return v;
    }

    /// <summary>H5：屈服の道（Subjugate）の 1 行。</summary>
    internal static void PvSubjugate(Diplomacy d, Coefficients c, Power great, Power target, bool submit)
    {
        if (!PvWanted()) return;
        var st = PvStates.GetValue(d, _ => new PvState());
        var r = new PvRec { Path = "subjugate", Submit = submit, VassalMade = submit && target.Nation is not null };
        PvFill(r, d, c, great, target);
        st.Recs.Add(r);
    }

    /// <summary>行の文字列の一覧（表に書く行そのもの・試験が読む）。cgSize＝同じ崩壊の群の講和の行の数。</summary>
    internal static System.Collections.Generic.List<string> PvRowsPending(Diplomacy d)
    {
        var rows = new System.Collections.Generic.List<string>();
        if (!PvStates.TryGetValue(d, out var st)) return rows;
        var size = new System.Collections.Generic.Dictionary<int, int>();
        foreach (var r in st.Recs) if (r.CgId > 0) size[r.CgId] = size.GetValueOrDefault(r.CgId) + 1;
        var ic = System.Globalization.CultureInfo.InvariantCulture;
        string I(int v) => v.ToString(ic);
        string F(double v) => v.ToString("G17", ic);
        string B(bool v) => v ? "1" : "0";
        foreach (var r in st.Recs)
            rows.Add(string.Join('\t', r.Path, I(r.Year), I(r.Month), r.Winner, r.Loser, B(r.WinGreat), B(r.LoseGreat), r.WinRank, r.LoseRank,
                F(r.WinMil), F(r.LoseMil), F(r.WinLand), F(r.LoseLand), F(r.WinSoldK), F(r.LoseSoldK), F(r.LoseReady), F(r.LoseCohesion),
                F(r.Proj), F(r.Force), F(r.Line), F(r.Ratio), F(r.RatioS), F(r.AbsScore), B(r.Crushing), I(r.CgId), I(r.CgId > 0 ? size[r.CgId] : 0),
                F(r.Rep), I(r.Captured), B(r.VEntered), B(r.VAcc), I(r.RegionsAtAcc), B(r.VassalMade), r.SwapTaken, F(r.SwapRatio),
                B(r.RegimeImposed), I(r.RegionsLost), F(r.WinLoseKm), F(r.PortShareGain), B(r.Submit)));
        return rows;
    }

    static void PeaceVaTable(Sink sk, Diplomacy d)
    {
        if (!PvStates.TryGetValue(d, out _)) return;
        using var wr = Open("peaceva", sk.Seed);
        wr.WriteLine(PeaceVaHeaderText);
        foreach (var line in PvRowsPending(d)) wr.WriteLine(line);
    }
}
