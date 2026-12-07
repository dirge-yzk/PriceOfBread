namespace PriceOfBread.SimCore;

public sealed class FactionState
{
    public Region Region = null!;
    public int Bloc;
    public int Ideo;
    public double Size;
    public double AvgMilitancy;
    public double FightHeads;   // 戦う頭数 Σ_{p∈組} N_p M_p（π を掛けない・Factions.Step が書く・旗 FactionStrengthByMilitancy 1 の強さが読む）
    public double Cohesion;
    public double Rejections;
    public double EquipFill = 1.0;
    public Dictionary<int, double>? ArmsStock;
    public int[]? CrisisDemands;
    public double[]? CrisisDemandPos;
}

public static class Factions
{

    private const double ForgetCohesionFloor = 0.05;

    public static void Step(World w, Coefficients c)
    {
        if (!w.ParliamentEnabled) return;
        double totalPop = w.TotalPopulation;
        if (totalPop <= 1e-9) return;
        HashSet<FactionState>? spentAtHead = null; if (c.FactionMergeOnce > 0) foreach (var f0 in w.Factions) if (f0.Cohesion == 0.0) (spentAtHead ??= []).Add(f0);   // (1704) c208mr 前の四半期に吸われた側（結束 0 ちょうど＝合流か蜂起の使い切り）を控える（局所・セーブに載せない）
        var extras = new List<(double Fight, double FightSq, double RegionPop)>();
        var observed = FactionSnapshot.ComputeClusters(w, true, extras);
        var consciousnessByBloc = new double?[PolicyPreferences.BlocCount];
        // (1575) S11-052 勢力を（州・組・思想）の辞書で引く（同じ鍵が 2 つなら並びの先の物＝旧の走査と同じ）。見えた鍵の集合も同じ環で作る
        var byKey = new Dictionary<(Region, int, int), FactionState>(w.Factions.Count);
        foreach (var f in w.Factions) byKey.TryAdd((f.Region, f.Bloc, f.Ideo), f);
        var seenKeys = new HashSet<(Region, int, int)>();
        for (int ci = 0; ci < observed.Count; ci++)
        {
            var (reg, bloc, ideo, size, milSum) = observed[ci];
            double floor = FactionSnapshot.Floor(extras[ci].RegionPop);
            if (size >= floor) seenKeys.Add((reg, bloc, ideo));
            if (size < floor) continue;
            if (!byKey.TryGetValue((reg, bloc, ideo), out var st)) { st = new FactionState { Region = reg, Bloc = bloc, Ideo = ideo }; w.Factions.Add(st); byKey[(reg, bloc, ideo)] = st; }
            st.Size = size; st.AvgMilitancy = milSum / size;
            double fight = extras[ci].Fight; st.FightHeads = fight;
            st.AvgMilitancy = fight > 0 ? extras[ci].FightSq / fight : 0.0;   // 闘争度の重みの平均
            double consc = consciousnessByBloc[bloc] ??= BlocConsciousness(w, bloc);
            double growth = c.FactionCohesionGrowth * (0.5 + consc);
            st.Cohesion = PoliticalQuantities.Clamp01(PoliticalQuantities.Toward(st.Cohesion, 1.0, growth));
        }
        for (int i = w.Factions.Count - 1; i >= 0; i--)
        {
            var f = w.Factions[i];
            if (seenKeys.Contains((f.Region, f.Bloc, f.Ideo))) continue;   // (1575) S11-052 見えた鍵の集合で引く
            f.Cohesion *= 1.0 - c.FactionCohesionDecay;
            if (f.Cohesion < ForgetCohesionFloor) w.Factions.RemoveAt(i);
        }
        if (c.FactionMergeRangeKm > 0 && w.Factions.Count >= 2)
        {
            var merged = new System.Collections.Generic.HashSet<FactionState>();
            var ordered = new System.Collections.Generic.List<FactionState>(w.Factions.Count);
            foreach (var f0 in w.Factions) if (w.Regions.Contains(f0.Region)) ordered.Add(f0);
            ordered.Sort((a, b) => a.Region.Name != b.Region.Name ? string.CompareOrdinal(a.Region.Name, b.Region.Name) : a.Bloc != b.Bloc ? a.Bloc.CompareTo(b.Bloc) : a.Ideo.CompareTo(b.Ideo));
            for (int i2 = 0; i2 < ordered.Count; i2++)
                for (int j2 = i2 + 1; j2 < ordered.Count; j2++)
                {
                    var a = ordered[i2]; var b = ordered[j2];
                    if (merged.Contains(a) || merged.Contains(b)) continue;
                    if (a.Bloc != b.Bloc || a.Ideo != b.Ideo || ReferenceEquals(a.Region, b.Region)) continue;
                    var ca = Climate.CityCoord(a.Region.Name); var cb = Climate.CityCoord(b.Region.Name);
                    if ((ca.Lat == 0 && ca.Lon == 0) || (cb.Lat == 0 && cb.Lon == 0)) continue;
                    if (Geo.DistanceKm(ca.Lat, ca.Lon, cb.Lat, cb.Lon) > c.FactionMergeRangeKm) continue;
                    var big = a.Size >= b.Size ? a : b; var small = big == a ? b : a;
                    big.Cohesion = PoliticalQuantities.Clamp01(big.Cohesion + c.FactionMergeCohesionGain.Value * small.Cohesion);
                    big.Rejections = System.Math.Max(big.Rejections, small.Rejections);
                    small.Cohesion = 0;
                    merged.Add(big); merged.Add(small);
                    if (spentAtHead is null || !spentAtHead.Contains(small)) w.LogAdd(EventForm.FactionsMerged, w.Year, [EventRef.Scope(w.SelfPower)], DisplayName(small), DisplayName(big));   // (1704) c208mr 吸われ続けている側（控えにある）は書かない＝関係が新しくできた四半期だけ 1 行
                }
        }
        if (Instruments.On) { Instruments.Facfloor2Observe(w); }   // facfloor2_s
    }

    public static string DisplayName(FactionState f) =>
        $"{f.Region.Name}の{FactionSnapshot.IdeologyJa((Ideology)f.Ideo)}{FactionSnapshot.BlocJa(f.Bloc)}";

    private static double BlocConsciousness(World w, int bloc)
    {
        double sum = 0, size = 0;
        foreach (var p in w.AllPops())
        {
            int b = PolicyPreferences.BlocOf(p);
            if (b != bloc || p.IsSoldier) continue;
            sum += p.Consciousness * p.Size; size += p.Size;
        }
        return size > 1e-9 ? sum / size : 0;
    }
}
