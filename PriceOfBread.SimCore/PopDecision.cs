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

    /// <summary>農村と町の対の 1 か月の流れ（正は農村→町の人数）。来月の町の人数の目標は、行きたい人数と、町の今月の税を引く前の稼ぎで養える人数の足りない側〈AI の推奨・確認待ち〉。
    /// 行きたい人数＝(農＋町)÷(1＋exp(−1 人の現金の差÷(TownPullGapOverFood×1 人の月の食の代金)))。養える人数＝町の税を引く前の稼ぎの和÷(食の代金×農村の食の充足)＝村の人が今食べているのと同じだけ食べられる人数（凶作の月は村の充足が下がった分だけ町が多く受けられる）。
    /// 貯えは読まない＝持ち金で 1 か月食べられた町は、稼ぎの無い人を呼ばない。町が 0 人か、村の充足が 0 で町に税を引く前の稼ぎが在る月は、行きたい人数だけで決まる。食の代金が 0 以下の州と、村の充足も町の税を引く前の稼ぎも 0 の月は動かない。</summary>
    internal static TownFlow MonthlyFlow(Pop rural, Pop urban, Coefficients coef, MoneyPerMonth foodPerHead, double serfFree)
    {
        double total = rural.Size + urban.Size, food = foodPerHead.Value;
        if (!(total > Eps) || !(food > 0)) return default;
        double incRural = rural.Size > Eps ? (rural.EarnedPerMonth / rural.Size).Value : 0.0;
        double incUrban = urban.Size > Eps ? (urban.EarnedPerMonth / urban.Size).Value : 0.0;
        double z = Math.Clamp((incUrban - incRural) / (coef.TownPullGapOverFood * food), -40, 40);
        double wanted = total / (1.0 + DetMath.Exp(-z)), fed = wanted;
        if (urban.Size > Eps)
        {
            double earned = urban.EarnedPerMonth.AtLeastZero, fill = rural.FoodFill;
            if (fill > 0) fed = earned / (food * fill);
            else if (!(earned > 0)) return new TownFlow(wanted, 0, z, 0, false, false);
        }
        bool fedBound = fed < wanted;
        double flow = coef.Mobility * ((fedBound ? fed : wanted) - urban.Size);
        bool serf = flow > 0 && serfFree < 1.0;
        if (flow > 0) flow *= serfFree;
        return new TownFlow(wanted, fed, z, flow, fedBound, serf);
    }

    /// <summary><see cref="MonthlyFlow"/> の答え：行きたい人数・養える人数（千人）・現金の差の z・流れ・養える人数で決まったか・農奴の法が入りを絞ったか。</summary>
    internal readonly record struct TownFlow(double Wanted, double Fed, double Z, double Flow, bool FedBound, bool SerfGated);

    /// <summary>州の中の農村と町の移り。<paramref name="foodPerHead"/>＝この州の 1 人の 1 か月の食の代金（呼び手が今月の決算の後の棚から求める＝<see cref="EconomyStep.FoodCostPerHead"/>）。</summary>
    public static void Run(Region region, Coefficients coef, MoneyPerMonth foodPerHead, double serfFree = 1.0)
    {
        var (rural, urban) = MigrationPair(region);
        if (rural is null || urban is null) return;
        double flow = MonthlyFlow(rural, urban, coef, foodPerHead, serfFree).Flow;
        if (flow > 0) Move(rural, urban, flow);
        else if (flow < 0) Move(urban, rural, -flow);
    }

    private static void Move(Pop src, Pop dst, double amount)
    {
        if (amount <= 0 || src.Size <= Eps) return;
        Pop.Blend(src, dst, amount);
    }
}
