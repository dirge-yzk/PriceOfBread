namespace PriceOfBread.SimCore;

public static class PopDecision
{
    private const double Eps = 1e-9;

    internal static (Pop? Rural, Pop? Urban) MigrationPair(Region region)
    {
        Pop? rural = null, urban = null;
        foreach (var p in region.Pops)
        {
            if (p.Closed || p.IsCriminal) continue;
            if (p.IsUrban) urban ??= p;
            else rural ??= p;
        }
        return (rural, urban);
    }

    internal static bool HousingGateOpen(Coefficients coef, double urbanPop, double totalPop)
        => (totalPop > Eps ? urbanPop / totalPop : 0.0) > coef.HousingUrbanThreshold;

    internal static MigrationValueRow MigrationValues(Region region, Coefficients coef, Pop rural, Pop urban)
    {
        double earnedU = CashPerHead(urban);
        double sub = rural.Size > Eps ? rural.SubsistenceValuePerMonth.Value / rural.Size : 0.0;
        double housing = 0.0;
        if (coef.HousingNeedPerUrban > 0 && Catalog.HousingId < region.Markets.Length)
        {
            double totalPop = region.SumPopulation();
            if (HousingGateOpen(coef, region.SumUrbanPopulation(), totalPop)) housing = coef.HousingNeedPerUrban * region.Markets[Catalog.HousingId].Price;
        }
        double vr = Meritocracy.LivingIncomePerHead(rural);   // (2114) c317hj 職探しの比べと同じ式（読み手は飢えの月の戻りの枝・InstrumentsUrx・行の欄だけ。農村→町の主な流れは現金だけ＝一本化は 2 の 95）。稼ぎの月は両側とも締めた先月（CashPerHead と同じ欄）
        double vuRaw = (earnedU > 0 ? earnedU : 0.0) - housing;
        double vu = vuRaw > 0 ? vuRaw : 0.0;
        double sum = vr + vu;
        double g = sum > Eps ? 2.0 * (vu - vr) / sum : 0.0;
        if (!(g == g)) g = 0.0;
        return new MigrationValueRow(vr, vu, sub > 0 ? sub : 0.0, housing, g);
    }

    /// <summary>移りの 2 つの枝（主な流れ・飢えの月の戻り）と計器の写しが読む 1 人あたりの現金＝清算まで済んだ先月の手取り（<see cref="Meritocracy.SettledEarned"/>）÷今の人数。
    /// この段は月の清算より前に走る＝今月の欄には、州の外へ売った作物の代金がまだ入っていない（翌月の経済の頭で先月の欄へ写って 0 に戻る＝今月の欄を読む限り一度も見えない）。</summary>
    internal static double CashPerHead(Pop p) => p.Size > Eps ? Meritocracy.SettledEarned(p) / p.Size : 0.0;

    internal readonly record struct MigrationValueRow(double VRural, double VUrban, double SubsistenceValue, double HousingCost, double Gsym);

    public static void Run(Region region, Coefficients coef, double serfFree = 1.0)
    {
        if (region.Pops.Count < 2) return;

        var (rural, urban) = MigrationPair(region);
        if (rural is null || urban is null) return;

        double total = rural.Size + urban.Size;
        if (total <= Eps) return;

        double incRural = CashPerHead(rural), incUrban = CashPerHead(urban);

        double z = Math.Clamp((incUrban - incRural) / coef.MigrationTemperature, -40, 40);
        double targetUrban = 1.0 / (1.0 + DetMath.Exp(-z));
        double curUrban = urban.Size / total;


        double flow = coef.Mobility * (targetUrban - curUrban) * total;

        if (flow > 0)
            flow *= serfFree;

        if (flow > 0 && urban.FoodFill < coef.FamineMigrationFillGate && urban.FoodFill < rural.FoodFill)
        {
            flow = 0;
            // (1283) 飢えの門が掛かった月に、移る値打ちの g が負なら都市→農村へ（移る値打ちの対称の相対差 g）
            double g = MigrationValues(region, coef, rural, urban).Gsym;
            if (g < 0) flow = coef.Mobility * g * urban.Size;
        }
        if (flow > 0) Move(rural, urban, flow);
        else if (flow < 0) Move(urban, rural, -flow);
    }

    private static void Move(Pop src, Pop dst, double amount)
    {
        if (amount <= 0 || src.Size <= Eps) return;
        Pop.Blend(src, dst, amount);
    }
}
