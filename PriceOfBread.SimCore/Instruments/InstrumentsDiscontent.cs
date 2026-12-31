namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を足さない。〔履歴 InstrumentsDiscontent.cs#1〕
public static partial class Instruments
{
    internal const string DcontHeaderText = "quarter\tyear\tnation\tmassPopK\tsatMeanShare\tdiscontentMeanShare\tmilitancyMeanShare\tmilLossMeanShare\tmilFamineMeanShare\t"
        + "chronicShortageMeanShare\tlivingDropMeanIndex\thighSatHighMilShare\tpartNewK\tdGtMShare\tclusterCountNew\tclusterAvgMilNewIndex\t"
        + "factionsCount\tfactionsMaxCohesionIndex\tfactionRevoltsCum\t"
        + "partMilK\tclusterCountMil\tmilSumMilK\tmilSumNewK\tfacCohGateCount\tfacStrongCount\tstrengthRatioMaxIndex\tpartDenK	crimeVesselOldK	crimeVesselNewK	crimeVesselAllK	regRec1	coopPublic\tforeignRuleMassShare\tconscriptMassShare\tconscriptNewMassShare";   // (1984) 末尾 2 列＝計器が自分で数える喪失の材料（州の Rule[2] と戦時の州の兵÷(兵＋庶民) を大衆の人口で重み・エンジンの関数を呼ばない）・(2002) 末尾の 3 列目＝新の規則の州の兵の割合（法が選抜以上で内戦でない戦争の時だけ・計器が自分で読む）

    /// <summary>事前登録 R5 のリテラル（満足度がこれ以上かつ闘争度がこれを超える POP を〈水準が高いのに闘争度が高い〉と数える）。</summary>
    internal const double DcontHighSat = 0.6, DcontHighMil = 0.5;

    static void DcontFold(Sink sk, ulong seed, World w, int q, bool picked, bool yearEnd)
    {
        if (!Tg.Discontent) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!(picked || yearEnd) || !(w.TotalPopulation > 0)) return;
        var c = w.Coef;
        double mass = 0, sat = 0, dis = 0, mil = 0, mLoss = 0, mFamine = 0, frM = 0, csM = 0, csNewM = 0, chronic = 0, drop = 0, hiHi = 0;
        double partNew = 0, partMil = 0, dGtM = 0, partDen = 0;
        var newCl = new Dictionary<(int, int, int), (double Size, double MilSum)>();
        var milCl = new Dictionary<(int, int, int), (double Size, double MilSum)>();
        double crimeOld = 0, crimeNew = 0, crimeAll = 0;   // (1746) 犯罪の母体を旧（全ての POP の規模×闘争度×(1−充足の比)）・新（大衆の規模×闘争度）・前半の形（全ての POP の規模×闘争度）の 3 通りで同じ盤面に数える（計器が自分で足す）
        bool insWar = w.Diplomacy is { } insDip && w.SelfPower is { } insSp && insDip.Wars.Any(x => x.A == insSp || x.B == insSp);   // (1984) 計器が自分で読む戦時
        bool insDraftWar = w.ConscriptionLaw != ConscriptionLaw.Volunteer && w.Diplomacy is { } dDip && w.SelfPower is { } dSp && dDip.Wars.Any(x => x.CivilWarParent == null && (x.A == dSp || x.B == dSp));   // (2002) 新の規則の戦時を計器が自分で読む（志願でない法×内戦の印の無い戦争）
        bool milWar = Politics.ConscriptWarNow(w);   // (2427) 内訳の 2 列は今の盤面で Politics.Step と同じ関数を呼ぶ（末尾の 3 列は計器が自分で数える）
        foreach (var r in w.Regions)
        {
            var (rIncl, rForeign, rConscript) = Politics.MilitancyRegionArgs(w, r, milWar);
            double rFr = r.Rule.Length == 4 ? r.Rule[2] : 0, rSol = 0, rCom = 0;
            foreach (var p in r.Pops) { if (p.IsSoldier) rSol += p.Size; else if (!p.Closed) rCom += p.Size; }
            double rCs = insWar && rSol + rCom > 1e-9 ? rSol / (rSol + rCom) : 0;
            double rCsNew = insDraftWar && rSol + rCom > 1e-9 ? rSol / (rSol + rCom) : 0;   // (2002) 同じ盤面の新の読み
            foreach (var p in r.Pops)
            {
                if (p.Size <= 1e-9) continue;
                crimeOld += p.Size * p.Militancy * (1.0 - p.NeedFill); crimeAll += p.Size * p.Militancy;
                if (p.IsCommoner && !p.IsModernElite) crimeNew += p.Size * p.Militancy;
                double d = Politics.Discontent(w, c, p);
                if (Politics.IsMassPop(p))
                {
                    double s = p.Size;
                    mass += s; sat += s * p.NeedFill; dis += s * d; mil += s * p.Militancy;
                    var (loss, famine) = Politics.MilitancyTargetTerms(w, c, p, rIncl, rForeign, rConscript);
                    mLoss += s * loss; mFamine += s * famine; frM += s * rFr; csM += s * rCs; csNewM += s * rCsNew;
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
        sk.Dcont.WriteLine(string.Join('\t', I(q), I(w.Year), NameOf(w), F(mass), F(sat / m), F(dis / m), F(mil / m), F(mLoss / m), F(mFamine / m),
            F(chronic / m), F(drop / m), F(hiHi / m), F(partNew), F(partDen > 0 ? dGtM / partDen : double.NaN), I(nNew), F(avgNew),
            I(w.Factions.Count), F(fMaxCoh), I(w.FactionRevolts),
            F(partMil), I(nMil), F(msMil), F(msNew), I(fGate), I(fStrong), F(ratioMax), F(partDen), F(crimeOld), F(crimeNew), F(crimeAll), F(w.RegimeTrackRecord[1]), F(w.CoopPublicRegime), F(frM / m), F(csM / m), F(csNewM / m)));   // (1746) crimeVessel の 3 列のあとの 2 列＝議会制の系統の実績・協力度（状態を読むだけ）・(1984) 末尾 2 列＝外国の支配と戦時の兵の割合（計器が自分で数える）・(2002) 末尾の 3 列目＝新の規則の州の兵の割合
    }
}
