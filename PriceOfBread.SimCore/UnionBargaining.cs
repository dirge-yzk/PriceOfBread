namespace PriceOfBread.SimCore;

internal static class UnionBargaining
{
    private const double Eps = 1e-9;

    internal struct Ctx
    {
        public double Kappa, AvgVaPerHead;
        public bool Strike;
        public int LastLp, LastOp;
        public double LastBeta, LastBetaNoStrike, LastS, LastVw, LastVo, LastU, LastStrike;
        public double MassN, UrbanMass, FacScan;
        public bool Any;
    }

    internal readonly record struct Outcome(bool Eligible, double Transfer, double Beta, double BetaNoStrike, double S, double Vw, double Vo, double U, double Excess, bool Guarded, double Strike = 0);

    internal static double Kappa(World w, Region r, bool ins = false) => Kappa(w, r, ins, out _, out _, out _);

    internal static double Kappa(World w, Region r, bool ins, out double massN, out double urbanMass, out double facScan)
    {
        massN = urbanMass = 0; facScan = ins ? w.Factions.Count : 0;
        double num = 0;
        foreach (var f in w.Factions)
            if (ReferenceEquals(f.Region, r) && f.Bloc == 2) num += f.Size * f.Cohesion;
        if (!(num > 0) && !ins) return 0;
        double den = 0;
        foreach (var p in r.Pops)
            if (PolicyPreferences.BlocOf(p) == 2) { den += p.Size; if (ins) { massN += p.Size; if (p.IsUrban) urbanMass += p.Size; } }
        if (!(num > 0)) return 0;
        return den > Eps ? num / den : 0;
    }

    /// <summary>交渉の相手＝工場（<see cref="FactoryEquipment.Eligible"/>＝労働を買う・産地でない・役務でない）。その月に働いた人数が分かるのは、スロットを持つ工場だけ。
    /// 水道局は労働を買うが、頭数の控えが州の工場労働者の全員なので入れない（入れると州の平均が薄まり、どの工場も平均を超えて見える）。水道局が工場と同じく建てる形へ移れば、ここへ戻る。〔設計 root1228_serviceprice §18〕</summary>
    internal static bool IsEligible(Producer s, byte sleep, double va)
        => sleep != 1 && FactoryEquipment.Eligible(s) && va > 0 && s.HeadsLastMonth > Eps;

    internal static Ctx Prepare(World w, Region r, int np, byte[] sleep, double[] madeOut, double[] madeSum, double[] revenue, double[] inputCost, bool ins = false)
    {
        var c = new Ctx { LastLp = -1, LastOp = -1, Strike = w.LaborUnion == LaborUnionLaw.Tolerated };
        c.Kappa = Kappa(w, r, ins, out c.MassN, out c.UrbanMass, out c.FacScan);
        double payRate = w.FiscalFundingRatio.Value;   // EconomyStep の payRate と同じ値（ubOn のとき world は非 null）
        double sumVa = 0, sumH = 0;
        for (int pi = 0; pi < np; pi++)
        {
            if (sleep[pi] == 1) continue;
            var s = r.Producers[pi];
            if (!FactoryEquipment.Eligible(s)) continue;
            int gi = s.GoodId;
            double share = EconomyStep.SalesShare(madeOut[pi], madeSum[gi]);   // (2133) c322sd 和が 0 より大でなければ 0・(2061) c303lb 線 B：その月に作った量の比（EconomyStep の売上の分けと同じ比・旧＝計画の比 s.Output÷計画の和）
            // (1923) c270sm 2 の 67：州の平均も上乗せの後の売上で数える（各工場の Transfer に渡す付加価値と同じ売上・同じ足し算の順）。
            double rev = revenue[gi] * share;
            double mk = MarkupOf(s, payRate, rev);
            if (mk > 0) rev += mk;
            double va = rev - inputCost[pi];
            if (!IsEligible(s, sleep[pi], va)) continue;
            sumVa += va; sumH += s.HeadsLastMonth;
        }
        if (sumH > Eps) { c.AvgVaPerHead = sumVa / sumH; c.Any = true; }
        return c;
    }

    /// <summary>(1923) c270sm 補助の上乗せ＝補助の率×払える率 r×民間の取り分×上乗せ前の国内の売上（民間の持分の物＝国の取り分は EconomyStep が上乗せを除いた付加価値で数える）。
    /// EconomyStep の作り手の環と Prepare が同じ 1 本を呼ぶ＝州の平均と各工場の付加価値が同じ売上を読む（掛け算の順は環の subEff×売上と同じ）。</summary>
    internal static double MarkupOf(Producer s, double payRate, double revenue) => s.SubsidyRate.Value * payRate * (1.0 - World.StateProfitShare(s)) * revenue;

    internal static Outcome Transfer(ref Ctx c, World w, Region r, Producer s, byte sleep, double va, double rent)
    {
        if (!c.Any || !IsEligible(s, sleep, va)) return default;
        int lp = s.LaborPopIndex, op = s.OwnerPopIndex;
        if ((uint)lp >= (uint)r.Pops.Count || (uint)op >= (uint)r.Pops.Count) return default;
        if (c.LastLp != lp || c.LastOp != op)
        {
            var lpop = r.Pops[lp]; var opop = r.Pops[op];
            double vw = InterestGroups.FranchiseVoice(lpop, w.Suffrage, w.Coef);
            double vo = InterestGroups.FranchiseVoice(opop, w.Suffrage, w.Coef);
            double mil = lpop.Militancy;
            double m = c.Strike && mil > 0 ? (mil < 1.0 ? mil : 1.0) : 0.0;
            double u = lpop.UnemploymentRate.Value;
            double sVote = vw + vo > 0 ? vw / (vw + vo) : 0.0;
            c.LastU = u; c.LastVw = vw; c.LastVo = vo; c.LastStrike = m;
            c.LastS = PoliticalQuantities.ProbOr(sVote, m);
            c.LastBeta = BetaOf(c.Kappa, u, c.LastS);
            c.LastBetaNoStrike = BetaOf(c.Kappa, u, sVote);
            c.LastLp = lp; c.LastOp = op;
        }
        double heads = s.HeadsLastMonth;
        double excess = va / heads - c.AvgVaPerHead;
        if (!(excess > 0)) return new Outcome(true, 0, c.LastBeta, c.LastBetaNoStrike, c.LastS, c.LastVw, c.LastVo, c.LastU, 0, false, c.LastStrike);
        double raw = c.LastBeta * excess * heads;
        double t = raw;
        bool guarded = false;
        if (!(t <= rent)) { t = rent; guarded = true; }
        if (!(t > 0)) t = 0;
        return new Outcome(true, t, c.LastBeta, c.LastBetaNoStrike, c.LastS, c.LastVw, c.LastVo, c.LastU, excess * heads, guarded, c.LastStrike);
    }

    internal static double BetaOf(double kappa, double unemployment, double s)
    {
        double b = kappa * (1.0 - unemployment) * s;
        return b > 0 ? b : 0.0;
    }
}
