namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を足さない。〔履歴 InstrumentsSf.cs#1〕
public static partial class Instruments
{
    internal const string SfHeaderText = "quarter\tyear\tnation\tpensionLevel\telder60K\tsoldierElder60K\t"
        + "voteWeightAll\tvoteWeightScoped\tvoteWeightUsed\tcolonialVoteWeight\tbudgetNegCumPopMonthK\tbudgetNegCumAmount\t"
        + "voteWeightScopedColonialOnly\tcolonialSuffrageLaw\tmigrantNativeSuffrageLaw\t"
        + "seatCons\tseatLib\tseatSoc\tgoverningParty\twelfareClaimPerMonth\tpensionClaimPerMonth";   // (2277) 末尾の 2 列＝月初の給付の請求（救貧・労災・失業の段の分と、年金の段へ上げて増えた分）

    /// <summary>国の sf_s の行の値（列の順＝<see cref="SfHeaderText"/> の pensionLevel 以後）。番人（テスト）が世界から直に呼べるよう値の組で返す。</summary>
    internal static double[] SfRow(World w)
    {
        double level = w.SocialSecurityLaw == SocialSecurityLaw.Pension ? 1.0 : 0.0;
        double elder = 0, soldierElder = 0, all = 0, scoped = 0, colonial = 0, scopedCol = 0;
        foreach (var (rg, p) in w.AllPopsWithRegion())
        {
            double os = p.Size * p.AgeShare(60, double.PositiveInfinity);
            if (p.IsSoldier) soldierElder += os; else elder += os;
            double v = p.Size * InterestGroups.FranchiseVoice(p, w.Suffrage, w.Coef);
            all += v; scoped += v * InterestGroups.SuffrageInclusion(w, rg, p);
            if (rg.Tier == RegionTier.Colonial) { colonial += v; scopedCol += v * InterestGroups.SuffrageInclusion(w, rg, p); } else scopedCol += v;
        }
        // (1823) c245tb：売買方針の 8 列（cheapGoodCount・dearGoodCount・cheapExportValue・cheapProducedRefValue・cheapSubsidyPaidCum・biasSwitchCum・stressFoldCum・cheapWithNegTariffCount）を消した（台帳 A076）
        return [level, elder, soldierElder,
                all, scoped, w.DiagSfVoteWeightUsed, colonial, w.DiagSfBudgetNegCumPopMonthK, w.DiagSfBudgetNegCumAmount,
                scopedCol, (double)(int)w.ColonialSuffrage, (double)(int)w.MigrantNativeSuffrage,
                w.PartySeats[0], w.PartySeats[1], w.PartySeats[2], (double)w.GoverningParty,
                w.LastWelfareCostPerMonth.Value, w.LastPensionCostPerMonth.Value];
    }

    static void SfFold(Sink sk, ulong seed, World w, int q, bool picked, bool yearEnd)
    {
        if (!Tg.Sf) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!(picked || yearEnd) || !(w.TotalPopulation > 0)) return;
        var v = SfRow(w);
        sk.Sf ??= Open("sf", seed);
        if (!sk.SfHeader) { sk.Sf.WriteLine(SfHeaderText); sk.SfHeader = true; }
        var cells = new string[3 + v.Length];
        cells[0] = q.ToString(System.Globalization.CultureInfo.InvariantCulture); cells[1] = w.Year.ToString(System.Globalization.CultureInfo.InvariantCulture); cells[2] = NameOf(w);
        for (int i = 0; i < v.Length; i++) cells[3 + i] = F(v[i]);
        sk.Sf.WriteLine(string.Join('\t', cells));
    }
}
