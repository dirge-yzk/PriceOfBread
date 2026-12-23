namespace PriceOfBread.SimCore;

// 下見の腕 arms5 の計器 pbuild_s（読むだけ・四半期×国・全ての国）。民間の建設の望みの中身を州ごとに数え、国へ足す。
// お金の列は 3 か月×州の和（自国の通貨）＝3 で割ると月の額。…Months の列は州×月の数。助走の月は数えない。
public static partial class Instruments
{
    internal const string PbuildHeaderText = "year\tquarter\tnation\tregionMonths\tgains\tlosses\townWant\testWant\twant\tbudget\tplanned\tplannedEst\tpaid\trawEst\trawEstFillZero\tbudgetBoundMonths\tnoWantMonths\tnoWantRunningMonths\tnoWantGainMonths\tnetLossMonths\tnetLossGainMonths\tphi0Months\tphi10Months\tphi50Months\tphi90Months\tphi100Months\tpopK\tpopKPhi50\tgainsWhereNetLoss\toccMonths\tcutByOcc\tplannedCheck\tnoWantBudgetMonths\tnoWantBudget\tpopKNoWant\tpopKNoWantBudget";
    const int PbuildCols = 33;
    sealed class PbuildAcc { public readonly double[] V = new double[PbuildCols]; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, PbuildAcc> PbuildAccs = new();

    internal static void PbuildPlan(World w, Region r, in FactoryEquipment.BuildMoney b, double budget, double planned)
    {
        if (w.WarmupFrozen || !Wants("pbuild_s")) return;
        var v = PbuildAccs.GetValue(w, _ => new PbuildAcc()).V;
        double phi = b.Phi, net = FactoryEquipment.ArmCountLosses ? b.Gains - b.Losses : b.Gains, pop = 0;
        foreach (var p in r.Pops) pop += p.Size;
        v[0]++; v[1] += b.Gains; v[2] += b.Losses; v[3] += b.Want - b.Est; v[4] += b.Est; v[5] += b.Want; v[6] += budget; v[7] += planned; v[8] += planned * phi;
        v[10] += b.RawEst; if (!(b.RawPickFill > 0)) v[11] += b.RawEst;
        if (budget < b.Want) v[12]++;
        if (!(b.Want > 0))
        {   // 望みが 0 の州×月。うち前の月に儲けか損のある工場がある・うち儲かった工場がある（＝損に消された。中 2 の〈別の止まり方〉）
            v[13]++; if (b.Gains > 0 || b.Losses > 0) v[14]++; if (b.Gains > 0) v[15]++;
            v[31] += pop; if (budget > 0) { v[29]++; v[30] += budget; v[32] += pop; }   // お金はあるのに望みが 0（投入が 1 つも届かない州の錠を見る）
        }
        if (b.Losses > b.Gains) { v[16]++; if (b.Gains > 0) v[17]++; v[25] += b.Gains; }
        if (b.Want > 0) v[phi <= 0 ? 18 : phi < .1 ? 19 : phi < .5 ? 20 : phi < .9 ? 21 : 22]++;
        v[23] += pop; if (phi >= .5) v[24] += pop;
        if (b.Occ < 1) { v[26]++; v[27] += b.K * (net > 0 ? net : 0) * (1 - b.Occ); }
        v[28] += System.Math.Min(b.Want, budget);
    }

    internal static void PbuildPaid(World w, Region r, double cost)
    {
        if (w.WarmupFrozen || !Wants("pbuild_s")) return;
        PbuildAccs.GetValue(w, _ => new PbuildAcc()).V[9] += cost;
    }

    static void PbuildFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Wants("pbuild_s") || !PbuildAccs.TryGetValue(w, out var a) || !(a.V[0] > 0)) return;
        string I(int x) => x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        sk.Pbuild ??= Open("pbuild", seed);
        if (!sk.PbuildHeader) { sk.Pbuild.WriteLine(PbuildHeaderText); sk.PbuildHeader = true; }
        var row = new string[PbuildCols];
        for (int k = 0; k < PbuildCols; k++) row[k] = F(a.V[k]);
        sk.Pbuild.WriteLine(I(w.Year) + "\t" + I(q) + "\t" + NameOf(w) + "\t" + string.Join('\t', row));
        System.Array.Clear(a.V);
    }
}
