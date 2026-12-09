namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を足さない。〔履歴 InstrumentsDiscontent.cs#1〕
public static partial class Instruments
{
    internal const string DcontHeaderText = "quarter\tyear\tnation\tmassPopK\tsatMeanShare\tdiscontentMeanShare\tmilitancyMeanShare\tmilVoiceMeanShare\tmilWarMeanShare\tmilNationMeanShare\tmilFamineMeanShare\t"
        + "chronicShortageMeanShare\tlivingDropMeanIndex\thighSatHighMilShare\tpartNewK\tdGtMShare\tclusterCountNew\tclusterAvgMilNewIndex\t"
        + "factionsCount\tfactionsMaxCohesionIndex\tfactionRevoltsCum\t"
        + "partMilK\tclusterCountMil\tmilSumMilK\tmilSumNewK\tfacCohGateCount\tfacStrongCount\tstrengthRatioMaxIndex\tpartDenK	strikeRegions	strikeIntensitySum	crimeVesselOldK	crimeVesselNewK	crimeVesselAllK	regRec1	coopPublic";

    /// <summary>事前登録 R5 のリテラル（満足度がこれ以上かつ闘争度がこれを超える POP を〈水準が高いのに闘争度が高い〉と数える）。</summary>
    internal const double DcontHighSat = 0.6, DcontHighMil = 0.5;

    static void DcontFold(Sink sk, ulong seed, World w, int q, bool picked, bool yearEnd)
    {
        if (!Tg.Discontent) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!(picked || yearEnd) || !(w.TotalPopulation > 0)) return;
        var c = w.Coef;
        double[] coord = PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c);
        double[] gap = c.DiscontentLawGap > 0 ? PolicyPreferences.LawGap(w) : [];
        double mass = 0, sat = 0, dis = 0, mil = 0, mVoice = 0, mWar = 0, mNation = 0, mFamine = 0, chronic = 0, drop = 0, hiHi = 0;
        double partNew = 0, partMil = 0, dGtM = 0, partDen = 0;
        var newCl = new Dictionary<(int, int, int), (double Size, double MilSum)>();
        var milCl = new Dictionary<(int, int, int), (double Size, double MilSum)>();
        double crimeOld = 0, crimeNew = 0, crimeAll = 0;   // (1746) 犯罪の母体を旧（全ての POP の規模×闘争度×(1−充足の比)）・新（大衆の規模×闘争度）・前半の形（全ての POP の規模×闘争度）の 3 通りで同じ盤面に数える（計器が自分で足す）
        int strikeRegions = 0; double strikeIntensitySum = 0;   // 追記3：World.TechProductivity の罷業の導出と同じ式（読むだけ・地域の人口加重の闘争度が門を超えた地域の数と超過分の和）
        foreach (var r in w.Regions)
        {
            if (c.StrikeProductionHit > 0 && w.LaborUnion != LaborUnionLaw.Illegal)
            {
                double rmil = 0, rsz = 0; foreach (var mp in r.Pops) { rmil += mp.Size * mp.Militancy; rsz += mp.Size; }
                double si = Math.Max(0, (rsz > 1e-9 ? rmil / rsz : 0.0) - c.StrikeMilitancyThreshold);
                if (si > 0) { strikeRegions++; strikeIntensitySum += si; }
            }
            foreach (var p in r.Pops)
            {
                if (p.Size <= 1e-9) continue;
                crimeOld += p.Size * p.Militancy * (1.0 - p.NeedFill); crimeAll += p.Size * p.Militancy;
                if (p.IsCommoner && !p.IsModernElite) crimeNew += p.Size * p.Militancy;
                double bgap = gap.Length > 0 ? gap[PolicyPreferences.BlocOf(p)] : 0;
                double d = Politics.Discontent(w, c, p, coord, bgap);
                if (Politics.IsMassPop(p))
                {
                    double s = p.Size;
                    mass += s; sat += s * p.NeedFill; dis += s * d; mil += s * p.Militancy;
                    mVoice += s * p.MilVoice; mWar += s * p.MilWar; mNation += s * p.MilNation; mFamine += s * p.MilFamine;
                    chronic += s * (1.0 - p.NeedFill);
                    drop += s * (p.LivingRef < 0 ? 0.0 : p.LivingRef - p.NeedFill);
                    if (p.NeedFill >= DcontHighSat && p.Militancy > DcontHighMil) hiHi += s;
                }
                // 参加の側（FactionSnapshot.Participation と同じ式を新と闘争度だけの 2 通りで）
                double pNew = Math.Max(d, p.Militancy);
                double pMil = p.Militancy;   // 追記2：重みが闘争度だけ（不満度を読まない連続化）
                partDen += p.Size;
                if (d > p.Militancy) dGtM += p.Size;
                if (pNew > 0) partNew += p.Size * pNew;
                if (pMil > 0) partMil += p.Size * pMil;
                var (bloc, ideo) = FactionSnapshot.BlocIdeo(p);
                var key = (r.Id, bloc, ideo);
                if (pNew > 0) { newCl.TryGetValue(key, out var cur); newCl[key] = (cur.Size + p.Size * pNew, cur.MilSum + p.Militancy * p.Size * pNew); }
                if (pMil > 0) { milCl.TryGetValue(key, out var cur); milCl[key] = (cur.Size + p.Size * pMil, cur.MilSum + p.Militancy * p.Size * pMil); }
            }
        }
        var regionPop = new Dictionary<int, double>();   // (1435) 足切りは FactionSnapshot.Floor（Factions.Step と同じ 1 本・旗 FactionFloorByRegion 1 で州の人口）
        foreach (var r in w.Regions) regionPop[r.Id] = r.SumPopulation();
        (int Count, double AvgMil, double MilSum) Summ(Dictionary<(int, int, int), (double Size, double MilSum)> cl)
        {
            int n = 0; double sz = 0, ms = 0;
            foreach (var (k, v) in cl) if (v.Size >= FactionSnapshot.Floor(regionPop[k.Item1])) { n++; sz += v.Size; ms += v.MilSum; }
            return (n, sz > 0 ? ms / sz : 0.0, ms);
        }
        var (nNew, avgNew, msNew) = Summ(newCl);
        var (nMil, _, msMil) = Summ(milCl);
        int fGate = 0, fStrong = 0; double fMaxCoh = 0, ratioMax = 0;
        double coerce = PoliticalQuantities.EffectiveCoerce(w, c);
        foreach (var f in w.Factions)
        {
            if (f.Cohesion > fMaxCoh) fMaxCoh = f.Cohesion;
            if (f.Cohesion < c.FactionCohesionFightThreshold) continue;
            fGate++;
            if (!w.Regions.Contains(f.Region)) continue;   // CheckFactionRevolt と同じ除外（幽霊の封じ）
            double hold = Politics.LocalizedHold(w, c, f.Region, coerce) + Politics.LoyalistMilitia(w, c, f);
            double ratio = Politics.FactionStrength(w, c, f) / Math.Max(1e-9, hold);
            if (ratio > 1) fStrong++;
            if (ratio > ratioMax) ratioMax = ratio;
        }
        double m = mass > 0 ? mass : double.NaN;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        sk.Dcont ??= Open("dcont", seed);
        if (!sk.DcontHeader) { sk.Dcont.WriteLine(DcontHeaderText); sk.DcontHeader = true; }
        sk.Dcont.WriteLine(string.Join('\t', I(q), I(w.Year), NameOf(w), F(mass), F(sat / m), F(dis / m), F(mil / m), F(mVoice / m), F(mWar / m), F(mNation / m), F(mFamine / m),
            F(chronic / m), F(drop / m), F(hiHi / m), F(partNew), F(partDen > 0 ? dGtM / partDen : double.NaN), I(nNew), F(avgNew),
            I(w.Factions.Count), F(fMaxCoh), I(w.FactionRevolts),
            F(partMil), I(nMil), F(msMil), F(msNew), I(fGate), I(fStrong), F(ratioMax), F(partDen), I(strikeRegions), F(strikeIntensitySum), F(crimeOld), F(crimeNew), F(crimeAll), F(w.RegimeTrackRecord[1]), F(w.CoopPublicRegime)));   // (1746) 末尾 3 列＝前半の形の母体・議会制の系統の実績・協力度（状態を読むだけ）
    }
}
