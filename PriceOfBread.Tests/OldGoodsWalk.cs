using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>書き直す前の財の値段の歩みの写し（試験 T16 と時計の比べの相手・本体には無い）。冪と対数を 1 日に 8 回呼ぶ旧の順のまま。使った道は walk を使わず日数だけを返す。</summary>
internal static class OldGoodsWalk
{
    private const double Eps = 1e-9, InnerT = 0.5, PinnedTol = 1e-8, PinnedClosedMaxDev = 0.1, PinnedClosedMaxDeficit = 1e-3, StepPerTau = 0.1;

    private static double SupplyOf(double produced, double stock, double export, double cap)
        => System.Math.Max(produced, System.Math.Min(produced + stock + export, cap));

    /// <summary>(2400) c380sm 清算の先読みの試験（OverbuyAheadTests）の期待が使う 1 か月の歩み＝既定の係数・需要 1・基準 1 の盤で 30 日を 1 回。エンジン（MarketFlow.GoodsStep）を呼ばない写し（今の GoodsStep を包むだけ）。写しとエンジンが同じ値になる事は OverbuyAheadTests の対照が見る。</summary>
    internal static double Month(double p, double stock, double produced = 0, double export = 0)
    {
        var c = new Coefficients();
        return GoodsStep(c, -DetMath.Log(c.PriceFloorFactor), DetMath.Log(c.PriceCeilFactor), p, 1, produced, stock, export, 1, Calendar.DaysPerMonth, out _);
    }

    internal static double GoodsStep(Coefficients coef, double lnFloorGoods, double lnCeilGoods, double P0, double demand, double produced, double stock, double export, double rp, int h, out int runs)
    {
        runs = 0;
        double div = Calendar.DaysPerMonth, k = coef.SoftBandSharpness;
        double target = coef.TargetStockBuffer * demand;
        double gap = (target - stock) / (target + System.Math.Sqrt(target * System.Math.Max(stock, 0)) + Eps);   // (1793) c236sq 在庫の差＝1−√(在庫÷目標)（上は在庫 0 で 1・下は飽和しない＝在庫の山の大きさが値段に効き続ける）・√ の中の max(在庫,0) は丸めの −ε で NaN を出さない守り
        double demandRaw = demand + export;   // 輸出も値段に映る（需給差の需要の側に前の月の輸出を足す・在庫の目標には入れない）
        double supply = SupplyOf(produced, stock, export, demandRaw);
        bool pinned = !(supply > Eps * demandRaw) && P0 > rp;
        if (h > 1 && lnFloorGoods > Eps && lnCeilGoods > Eps)
        {
            double t0 = BandT(P0, rp, lnFloorGoods, lnCeilGoods, out _, out double u0);
            if (System.Math.Abs(t0) < InnerT)
            {
                int hs = SubStep(h, u0, coef, div, out double amp0);
                double Ps = P0, us = u0; bool inner = true;
                for (int dn = 0; dn < h; dn += hs)
                {
                    if (dn > 0 && !(System.Math.Abs(BandT(Ps, rp, lnFloorGoods, lnCeilGoods, out _, out us)) < InnerT)) { inner = false; break; }
                    double g1 = 1 + (dn == 0 && Ps >= Eps ? GoodsYAmp(Ps, rp, demandRaw, supply, gap, coef, div, amp0) : GoodsY(Ps, rp, demandRaw, supply, gap, coef, div, Ps >= Eps ? us : DetMath.Log(Ps / rp)));
                    double tp = BandT(Ps * DetMath.Pow(g1, hs), rp, lnFloorGoods, lnCeilGoods, out double lp, out _);
                    if (!(g1 > 0 && System.Math.Abs(tp) < InnerT)) { inner = false; break; }
                    Ps = rp * DetMath.Exp(lp * SoftT(tp, k, hs));
                }
                if (inner) return Ps;
            }
            else if (pinned && PinnedClosed(P0, rp, u0, demandRaw, supply, gap, coef, div, lnCeilGoods, k, h, out double pc, out _))
            {
                return pc;
            }
        }
        double P = P0;
        int run = 0;
        while (run < h)
        {
            run++;
            double p1 = P * (1 + GoodsY(P, rp, demandRaw, supply, gap, coef, div, DetMath.Log(P / rp)));
            p1 = SoftBandLn(p1, rp, lnFloorGoods, lnCeilGoods, k);
            bool still = Same(p1, P) || (pinned && System.Math.Abs(p1 - P) <= PinnedTol * P);
            P = p1;
            if (still) break;
        }
        runs = run;
        return P;
    }

    private static double GoodsY(double price, double rp, double demandRaw, double supply, double gap, Coefficients coef, double div, double lnDev)
    {
        return GoodsYAmp(price, rp, demandRaw, supply, gap, coef, div, AmpOf(lnDev, coef));
    }

    private static double AmpOf(double lnDev, Coefficients coef)
    {
        double lnRef = coef.PriceAmpLnScale;
        double ndist = System.Math.Min(1.0, System.Math.Abs(lnDev) / lnRef);
        return coef.PriceAmpCenter + (coef.PriceAmpEdge - coef.PriceAmpCenter) * (ndist == 1.0 ? 1.0 : DetMath.Pow(ndist, coef.PriceAmpPower));
    }

    private static double GoodsYAmp(double price, double rp, double demandRaw, double supply, double gap, Coefficients coef, double div, double amp)
    {
        double dev = price / rp;
        double e = coef.PriceElasticity;
        double eD = demandRaw * DetMath.Pow(dev, -e);
        double eS = supply == 0 && dev > 0 && dev <= double.MaxValue && e >= 0 && e <= 1 ? supply : supply * DetMath.Pow(dev, e);
        double flow = (eD - eS) / (eD + eS + Eps);
        return (coef.PriceAdjustSpeed * gap + coef.FlowAdjustSpeed * flow) / div * amp;
    }

    private static bool Same(double a, double b) => System.BitConverter.DoubleToInt64Bits(a) == System.BitConverter.DoubleToInt64Bits(b);

    private static double BandT(double price, double rp, double lnFloorPos, double lnCeilPos, out double L, out double u)
    {
        u = DetMath.Log(System.Math.Max(price, Eps) / rp);
        L = u >= 0 ? lnCeilPos : lnFloorPos;
        return u / L;
    }

    private static bool PinnedClosed(double P0, double rp, double u0, double demandRaw, double supply, double gap, Coefficients coef, double div, double L, double k, int h,
                                     out double P, out bool atRest)
    {
        P = P0; atRest = false;
        if (!(u0 >= coef.PriceAmpLnScale) || !(L > Eps)) return false;
        double eD = demandRaw * DetMath.Pow(P0 / rp, -coef.PriceElasticity);
        if (!(Eps < PinnedClosedMaxDeficit * (eD + Eps))) return false;
        double y = GoodsY(P0, rp, demandRaw, supply, gap, coef, div, u0);
        if (!(y > -1)) return false;
        double c = DetMath.Log(1 + y) / L;
        double t0 = u0 / L, t = t0, xk = 0, b = 0, root = 0, x = 0;
        bool conv = false;
        for (int it = 0; it < 40; it++)
        {
            x = t + c;
            if (!(x > 0)) return false;
            xk = DetMath.Pow(x, k); b = 1 + xk; root = DetMath.Pow(b, 1.0 / k);
            double dt = (x / root - t) / (1.0 / (root * b) - 1);
            t -= dt;
            if (!(System.Math.Abs(dt) > 1e-15)) { conv = !double.IsNaN(t); break; }
        }
        if (!conv || !(t * L >= coef.PriceAmpLnScale)) return false;
        double e0 = t0 - t;
        if (!(System.Math.Abs(e0) * L < PinnedClosedMaxDev)) return false;
        SecondOrderCoef(t, c, k, out double rho, out double a);
        double eh = SecondOrderEh(rho, a, e0, h);
        double p = rp * DetMath.Exp(L * (t + eh));
        if (!(p > 0) || double.IsInfinity(p)) return false;
        P = p;
        atRest = !(L * (1 - rho) * System.Math.Abs(eh) > PinnedTol);
        return true;
    }

    private static int SubStep(int h, double lnDev, Coefficients coef, double div, out double amp)
    {
        amp = AmpOf(lnDev, coef);
        double g = coef.FlowAdjustSpeed * coef.PriceElasticity / div * amp;
        int hs = h;
        while (hs > 1 && hs * g > StepPerTau) { hs--; while (hs > 1 && h % hs != 0) hs--; }
        return hs;
    }

    private static void SecondOrderCoef(double t, double c, double k, out double rho, out double a)
    {
        double x = t + c, xk = DetMath.Pow(x, k), b = 1 + xk, root = DetMath.Pow(b, 1.0 / k);
        rho = 1.0 / (root * b);
        double s2 = -(k + 1) * (xk / x) / (root * b * b);
        a = s2 / (2 * rho * (1 - rho));
    }

    private static double SecondOrderEh(double rho, double a, double e0, int h)
    {
        double z = DetMath.Pow(rho, h) * (e0 + a * e0 * e0);
        return z - a * z * z;
    }

    private static double SoftT(double t, double k, int h)
        => t / DetMath.Pow(1 + h * DetMath.Pow(System.Math.Abs(t), k), 1.0 / k);

    internal static double SoftBandLn(double price, double rp, double lnFloorPos, double lnCeilPos, double sharpness)
    {
        double u = DetMath.Log(System.Math.Max(price, Eps) / rp);
        double L = u >= 0 ? lnCeilPos : lnFloorPos;
        if (L <= Eps) return rp;
        double t = u / L;
        double k = sharpness;
        double soft = SoftT(t, k, 1);   // (1392) h=1 の SoftT（1×x は x と同じビット）
        return rp * DetMath.Exp(L * soft);
    }
}
