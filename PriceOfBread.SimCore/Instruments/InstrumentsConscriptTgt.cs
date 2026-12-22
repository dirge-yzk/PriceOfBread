namespace PriceOfBread.SimCore;

// (1658) c197rc 計器 conscripttgt_s：戦時の徴募の目標を、同じ盤面で旧の規則（max(席, 割合×法の倍率×母数)）と新の規則（max(席, min(器, 割合×法の倍率×母数))）の両方で数える（読むだけ）。
// 事前登録 measurements/m1658_20261206_prereg_rc.txt [6]。行＝国×四半期（助走中は書かない）。割合は頂（総動員なら ConscriptionFraction と MobilizationConscriptFrac の大きい方）＝深さを読まない上界。
// エンジンの EstablishmentOf と WarSeat を呼ばない：1 人の費用・席・器・旧と新の目標を自分で組む（器は Military.EnvelopeOf、州の母数は Military.RegionManpower を読む）。
// 力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない。
public static partial class Instruments
{
    sealed class ConscriptTgtSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, ConscriptTgtSink> ConscriptTgtSinks = new();

    internal const string ConscriptTgtHeaderText = "quarter\tyear\tnation\tatWarFlag\tmobilizedFlag\tlawCode\tlawFactorRatio\tnatManpowerK\tmanLimitK\tenvelopePerMonth\tperSoldierCostPerMonth"
        + "\teconLimitK\tseatsK\twarFracMaxShare\toldWarTargetK\tnewWarTargetK\tsoldierK\ttargetByEnvelopeFlag";

    static void ConscriptTgtFold(MultiNationSim sim, ulong seed, World w, int q)
    {
        if (!Wants("conscripttgt_s")) return;
        string? row = ConscriptTgtRow(w, q);
        if (row is null) return;
        var sk = ConscriptTgtSinks.GetValue(sim, _ => new ConscriptTgtSink());
        sk.W ??= Open("conscripttgt", seed);
        if (!sk.Header) { sk.W.WriteLine(ConscriptTgtHeaderText); sk.Header = true; }
        sk.W.WriteLine(row);
    }

    static void ConscriptTgtClose(MultiNationSim sim)
    {
        if (ConscriptTgtSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }

    /// <summary>1 行（州が無い・助走中は null）。quarter は引数 q をそのまま書く。</summary>
    internal static string? ConscriptTgtRow(World w, int q)
    {
        if (w.Regions.Count == 0 || w.WarmupFrozen) return null;
        var c = w.Coef;
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        double natMan = 0, earn = 0, size = 0, food = 0, heads = 0;
        foreach (var r in w.Regions)
        {
            double m = Military.RegionManpower(r, c);
            if (!(m > 0)) continue;
            natMan += m;
            foreach (var p in r.Pops)
            {
                if (p.IsSoldier || !(p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB)) continue;
                size += keep ? p.Size : p.Size * p.AgeShare(16, 60);
                heads += p.Size; if (p.SubsistenceValuePerMonth.Value > 0) food += p.SubsistenceValuePerMonth.Value;   // (2199) 買わずに食べた分の値
            }
            SoldierVacLaborBill(r, c, out double bill, out _, out _);   // (1826) c246rw 給与の項＝人力の労働の売れた量×州の値段（計器が自分で組む・InstrumentsSoldierVac.cs）
            earn += bill;
        }
        double wage = (size > 1e-9 ? earn / size : 0) + (heads > 1e-9 ? food / heads : 0);
        double equip = 0;
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
        {
            int g = c.MilitaryGoods[b];
            if (g < Catalog.RefPrices.Length) equip += c.MilitaryUpkeepScale * c.MilitaryRates[b] * Catalog.RefPrices[g];
        }
        double perSoldier = wage + equip * w.CostPriceLevel;
        double envelope = Military.EnvelopeOf(w, c);
        double econ = perSoldier > 1e-9 ? envelope / perSoldier : 0;
        double manLimit = c.MaxSoldierFraction.Value * natMan;
        double seats = System.Math.Min(econ, manLimit);
        if (!(seats > 0)) seats = 0;
        bool atWar = w.AtWarNow;
        double lawF = keep ? 1.0 : 0.0;   // (1676) c201cd 出どころの変更：法の倍率は消えた＝徴兵の法あり（選抜・皆兵）は 1・志願は 0（列 lawFactorRatio の名は残す）
        double frac = atWar && keep ? (w.Mobilized ? System.Math.Max(c.ConscriptionFraction.Value, c.MobilizationConscriptFrac.Value) : c.ConscriptionFraction.Value) : 0.0;
        double warMan = frac * lawF * natMan;
        double oldT = frac > 0 ? System.Math.Max(seats, warMan) : seats;
        double newT = frac > 0 ? System.Math.Max(seats, System.Math.Min(econ, warMan)) : seats;
        string I(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return string.Join('\t', new string[] { I(q), F(w.Year), NameOf(w), atWar ? "1" : "0", w.Mobilized ? "1" : "0", I((long)w.ConscriptionLaw), F(lawF), F(natMan), F(manLimit),
            F(envelope), F(perSoldier), F(econ), F(seats), F(frac), F(oldT), F(newT), F(w.SoldierSizeK()), "1" });
    }
}
