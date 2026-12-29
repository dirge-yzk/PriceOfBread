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

    /// <summary>計器が自分で組む平時の国の席（<see cref="Military.EstablishmentOf(World, Coefficients, out double)"/> を呼ばない）＝min(枠÷1 人の費用, 男の割合×母数)。</summary>
    static double ConscriptTgtSeats(World w, out double natMan, out double manLimit, out double envelope, out double perSoldier, out double econ)
    {
        var c = w.Coef;
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        natMan = 0; double payMen = 0;
        foreach (var r in w.Regions)
        {
            double m = Military.RegionManpower(r, c);
            if (!(m > 0)) continue;
            natMan += m; payMen += m * SoldierVacUnit(w, r, c, keep, 0);   // 給与の項＝州の兵 1 人の給与（計器が自分で組む・InstrumentsSoldierVac.cs）を兵役の母数の重みで
        }
        double wage = natMan > 1e-9 ? payMen / natMan : 0;
        double equip = 0;
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
        {
            int g = c.MilitaryGoods[b];
            if (g < Catalog.RefPrices.Length) equip += c.MilitaryUpkeepScale * c.MilitaryRates[b] * Catalog.RefPrices[g];
        }
        perSoldier = wage + equip * w.CostPriceLevel;
        envelope = Military.EnvelopeOf(w, c);
        econ = perSoldier > 1e-9 ? envelope / perSoldier : 0;
        manLimit = c.MaxSoldierFraction.Value * natMan;
        double seats = System.Math.Min(econ, manLimit);
        return seats > 0 ? seats : 0;
    }

    /// <summary>1 行（州が無い・助走中は null）。quarter は引数 q をそのまま書く。</summary>
    internal static string? ConscriptTgtRow(World w, int q)
    {
        if (w.Regions.Count == 0 || w.WarmupFrozen) return null;
        var c = w.Coef;
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        double seats = ConscriptTgtSeats(w, out double natMan, out double manLimit, out double envelope, out double perSoldier, out double econ);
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
