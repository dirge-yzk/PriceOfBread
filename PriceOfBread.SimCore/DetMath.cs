namespace PriceOfBread.SimCore;

/// <summary>
/// OS の数学ライブラリに依らない数学の関数（lx 2026-12-04）：System.Math の Pow・Log・Exp・Sin・Cos・Atan2・Acos・Log10 は
/// OS の libm を呼ぶので、Windows と Linux で末尾のビットがずれうる。ここでは musl 1.2.4 の C の実装を C# へそのまま移した。
/// 使うのは四則・Math.Sqrt・Math.Abs・Math.Floor・BitConverter のビット操作だけ（超越関数・FusedMultiplyAdd・MathF は使わない）。
/// 移した元（musl 1.2.4・src/math。__FP_FAST_FMA なし・WANT_ROUNDING 1・WANT_SNAN 0・TOINT_INTRINSICS 0 の経路）：
///   Pow ＝ pow.c ＋ pow_data.c ＋ exp_data.c（Arm Optimized Routines 2018・MIT）
///   Exp ＝ exp.c ＋ exp_data.c・Log ＝ log.c ＋ log_data.c（同上）
///   Log10 ＝ log10.c・Sin/Cos ＝ sin.c・cos.c・__sin.c・__cos.c・__rem_pio2.c・__rem_pio2_large.c・scalbn.c
///   Atan2 ＝ atan2.c・atan.c・Acos ＝ acos.c（いずれも FreeBSD 経由の fdlibm 5.3・Sun Microsystems）
/// 表と定数は元の 16 進の浮動小数から機械的にビット列へ直した（手で写していない）。
/// 浮動小数の例外フラグ（FORCE_EVAL・fp_barrier）は C# に無いので省いた（結果の値は変わらない）。
/// </summary>
public static class DetMath
{
    static ulong Bits(double x) => BitConverter.DoubleToUInt64Bits(x);
    static double B(ulong u) => BitConverter.UInt64BitsToDouble(u);
    static double[] BA(ulong[] a) { var r = new double[a.Length]; for (int i = 0; i < a.Length; i++) r[i] = B(a[i]); return r; }

    const ulong InfBits = 0x7FF0000000000000UL;
    const ulong OneBits = 0x3FF0000000000000UL;
    static readonly double P2_1009 = B(0x7F00000000000000UL);   // 0x1p1009
    static readonly double P2_m1022 = B(0x0010000000000000UL);  // 0x1p-1022
    static readonly double P2_769 = B(0x7000000000000000UL);    // 0x1p769
    static readonly double P2_m767 = B(0x1000000000000000UL);   // 0x1p-767
    static readonly double P2_m120 = B(0x3870000000000000UL);   // 0x1p-120f
    const double P2_52 = 4503599627370496.0;                     // 0x1p52
    const double P2_54 = 18014398509481984.0;                    // 0x1p54
    const double P2_27 = 134217728.0;                            // 0x1p27
    const double P2_24 = 16777216.0;                             // 0x1p24
    const double P2_m24 = 5.9604644775390625e-08;                // 0x1p-24

    // ---- __math_*（musl src/math/__math_*.c）
    static double XFlow(uint sign, double y) => (sign != 0 ? -y : y) * y;
    static double OFlow(uint sign) => XFlow(sign, P2_769);
    static double UFlow(uint sign) => XFlow(sign, P2_m767);
    static double Invalid(double x) => (x - x) / (x - x);
    static double DivZero(uint sign) => (sign != 0 ? -1.0 : 1.0) / 0.0;

    // ================================================================ exp（exp.c）
    const int ExpTableBits = 7, ExpN = 1 << ExpTableBits;
    static uint Top12(double x) => (uint)(Bits(x) >> 52);

    static double ExpSpecialCase(double tmp, ulong sbits, ulong ki)
    {
        double scale, y;
        if ((ki & 0x80000000UL) == 0)
        {
            sbits -= 1009UL << 52;
            scale = B(sbits);
            y = P2_1009 * (scale + scale * tmp);
            return y;
        }
        sbits += 1022UL << 52;
        scale = B(sbits);
        y = scale + scale * tmp;
        if (y < 1.0)
        {
            double hi, lo;
            lo = scale - y + scale * tmp;
            hi = 1.0 + y;
            lo = 1.0 - hi + y + lo;
            y = (hi + lo) - 1.0;
            if (y == 0.0) y = 0.0;   // -0 を避ける（WANT_ROUNDING）
        }
        y = P2_m1022 * y;
        return y;
    }

    public static double Exp(double x)
    {
        uint abstop;
        ulong ki, idx, top, sbits;
        double kd, z, r, r2, scale, tail, tmp;

        abstop = Top12(x) & 0x7ff;
        if (abstop - 0x3C9u >= 0x408u - 0x3C9u)   // top12(0x1p-54)=0x3C9・top12(512.0)=0x408
        {
            if (abstop - 0x3C9u >= 0x80000000u)
                return 1.0 + x;
            if (abstop >= 0x409u)                    // top12(1024.0)
            {
                if (Bits(x) == 0xFFF0000000000000UL) return 0.0;
                if (abstop >= 0x7FFu) return 1.0 + x;
                if ((Bits(x) >> 63) != 0) return UFlow(0);
                else return OFlow(0);
            }
            abstop = 0;
        }
        z = Exp_invln2N * x;
        kd = z + Exp_shift;
        ki = Bits(kd);
        kd -= Exp_shift;
        r = x + kd * Exp_negln2hiN + kd * Exp_negln2loN;
        idx = 2 * (ki % ExpN);
        top = ki << (52 - ExpTableBits);
        tail = B(ExpTab[idx]);
        sbits = ExpTab[idx + 1] + top;
        r2 = r * r;
        tmp = tail + r + r2 * (ExpC2 + r * ExpC3) + r2 * r2 * (ExpC4 + r * ExpC5);
        if (abstop == 0) return ExpSpecialCase(tmp, sbits, ki);
        scale = B(sbits);
        return scale + scale * tmp;
    }

    // ================================================================ pow（pow.c）
    const int PowLogTableBits = 7, PowN = 1 << PowLogTableBits;
    const ulong PowOff = 0x3FE6955500000000UL;
    const uint SignBias = 0x800u << ExpTableBits;

    static double PowLogInline(ulong ix, out double tail)
    {
        double z, r, y, invc, logc, logctail, kd, hi, t1, t2, lo, lo1, lo2, p;
        ulong iz, tmp;
        int k, i;

        tmp = ix - PowOff;
        i = (int)((tmp >> (52 - PowLogTableBits)) % PowN);
        k = (int)((long)tmp >> 52);
        iz = ix - (tmp & (0xFFFUL << 52));
        z = B(iz);
        kd = k;

        invc = PowTab[3 * i];
        logc = PowTab[3 * i + 1];
        logctail = PowTab[3 * i + 2];

        double zhi = B((iz + (1UL << 31)) & (~0UL << 32));
        double zlo = z - zhi;
        double rhi = zhi * invc - 1.0;
        double rlo = zlo * invc;
        r = rhi + rlo;

        t1 = kd * PowLn2hi + logc;
        t2 = t1 + r;
        lo1 = kd * PowLn2lo + logctail;
        lo2 = t1 - t2 + r;

        double ar, ar2, ar3, lo3, lo4;
        ar = PowA[0] * r;
        ar2 = r * ar;
        ar3 = r * ar2;
        double arhi = PowA[0] * rhi;
        double arhi2 = rhi * arhi;
        hi = t2 + arhi2;
        lo3 = rlo * (ar + arhi);
        lo4 = t2 - hi + arhi2;
        p = (ar3 * (PowA[1] + r * PowA[2] +
                    ar2 * (PowA[3] + r * PowA[4] + ar2 * (PowA[5] + r * PowA[6]))));
        lo = lo1 + lo2 + lo3 + lo4 + p;
        y = hi + lo;
        tail = hi - y + lo;
        return y;
    }

    static double PowSpecialCase(double tmp, ulong sbits, ulong ki)
    {
        double scale, y;
        if ((ki & 0x80000000UL) == 0)
        {
            sbits -= 1009UL << 52;
            scale = B(sbits);
            y = P2_1009 * (scale + scale * tmp);
            return y;
        }
        sbits += 1022UL << 52;
        scale = B(sbits);
        y = scale + scale * tmp;
        if (Math.Abs(y) < 1.0)
        {
            double hi, lo, one = 1.0;
            if (y < 0.0) one = -1.0;
            lo = scale - y + scale * tmp;
            hi = one + y;
            lo = one - hi + y + lo;
            y = (hi + lo) - one;
            if (y == 0.0) y = B(sbits & 0x8000000000000000UL);
        }
        y = P2_m1022 * y;
        return y;
    }

    static double PowExpInline(double x, double xtail, uint signBias)
    {
        uint abstop;
        ulong ki, idx, top, sbits;
        double kd, z, r, r2, scale, tail, tmp;

        abstop = Top12(x) & 0x7ff;
        if (abstop - 0x3C9u >= 0x408u - 0x3C9u)
        {
            if (abstop - 0x3C9u >= 0x80000000u)
            {
                double one = 1.0 + x;
                return signBias != 0 ? -one : one;
            }
            if (abstop >= 0x409u)
            {
                if ((Bits(x) >> 63) != 0) return UFlow(signBias);
                else return OFlow(signBias);
            }
            abstop = 0;
        }
        z = Exp_invln2N * x;
        kd = z + Exp_shift;
        ki = Bits(kd);
        kd -= Exp_shift;
        r = x + kd * Exp_negln2hiN + kd * Exp_negln2loN;
        r += xtail;
        idx = 2 * (ki % ExpN);
        top = (ki + signBias) << (52 - ExpTableBits);
        tail = B(ExpTab[idx]);
        sbits = ExpTab[idx + 1] + top;
        r2 = r * r;
        tmp = tail + r + r2 * (ExpC2 + r * ExpC3) + r2 * r2 * (ExpC4 + r * ExpC5);
        if (abstop == 0) return PowSpecialCase(tmp, sbits, ki);
        scale = B(sbits);
        return scale + scale * tmp;
    }

    static int CheckInt(ulong iy)
    {
        int e = (int)(iy >> 52 & 0x7ff);
        if (e < 0x3ff) return 0;
        if (e > 0x3ff + 52) return 2;
        if ((iy & ((1UL << (0x3ff + 52 - e)) - 1)) != 0) return 0;
        if ((iy & (1UL << (0x3ff + 52 - e))) != 0) return 1;
        return 2;
    }

    static bool ZeroInfNan(ulong i) => 2 * i - 1 >= 2 * InfBits - 1;

    public static double Pow(double x, double y)
    {
        uint signBias = 0;
        ulong ix, iy;
        uint topx, topy;

        ix = Bits(x);
        iy = Bits(y);
        topx = Top12(x);
        topy = Top12(y);
        if (topx - 0x001u >= 0x7FFu - 0x001u || (topy & 0x7FFu) - 0x3BEu >= 0x43Eu - 0x3BEu)
        {
            if (ZeroInfNan(iy))
            {
                if (2 * iy == 0) return 1.0;
                if (ix == OneBits) return 1.0;
                if (2 * ix > 2 * InfBits || 2 * iy > 2 * InfBits) return x + y;
                if (2 * ix == 2 * OneBits) return 1.0;
                if ((2 * ix < 2 * OneBits) == ((iy >> 63) == 0)) return 0.0;
                return y * y;
            }
            if (ZeroInfNan(ix))
            {
                double x2 = x * x;
                if ((ix >> 63) != 0 && CheckInt(iy) == 1) x2 = -x2;
                return (iy >> 63) != 0 ? 1 / x2 : x2;
            }
            if ((ix >> 63) != 0)
            {
                int yint = CheckInt(iy);
                if (yint == 0) return Invalid(x);
                if (yint == 1) signBias = SignBias;
                ix &= 0x7FFFFFFFFFFFFFFFUL;
                topx &= 0x7FF;
            }
            if ((topy & 0x7FFu) - 0x3BEu >= 0x43Eu - 0x3BEu)
            {
                if (ix == OneBits) return 1.0;
                if ((topy & 0x7FFu) < 0x3BEu)
                    return ix > OneBits ? 1.0 + y : 1.0 - y;
                return (ix > OneBits) == (topy < 0x800u) ? OFlow(0) : UFlow(0);
            }
            if (topx == 0)
            {
                ix = Bits(x * P2_52);
                ix &= 0x7FFFFFFFFFFFFFFFUL;
                ix -= 52UL << 52;
            }
        }

        double hi = PowLogInline(ix, out double lo);
        double ehi, elo;
        double yhi = B(iy & (~0UL << 27));
        double ylo = y - yhi;
        double lhi = B(Bits(hi) & (~0UL << 27));
        double llo = hi - lhi + lo;
        ehi = yhi * lhi;
        elo = ylo * lhi + y * llo;
        return PowExpInline(ehi, elo, signBias);
    }

    // ================================================================ log（log.c）
    const int LogTableBits = 7, LogN = 1 << LogTableBits;
    const ulong LogOff = 0x3FE6000000000000UL;
    const ulong LogLo = 0x3FEE000000000000UL;   // asuint64(1.0 - 0x1p-4)
    const ulong LogHi = 0x3FF1090000000000UL;   // asuint64(1.0 + 0x1.09p-4)

    public static double Log(double x)
    {
        double w, z, r, r2, r3, y, invc, logc, kd, hi, lo;
        ulong ix, iz, tmp;
        uint top;
        int k, i;

        ix = Bits(x);
        top = (uint)(ix >> 48);
        if (ix - LogLo < LogHi - LogLo)
        {
            if (ix == OneBits) return 0;
            r = x - 1.0;
            r2 = r * r;
            r3 = r * r2;
            y = r3 *
                (LogB1[1] + r * LogB1[2] + r2 * LogB1[3] +
                 r3 * (LogB1[4] + r * LogB1[5] + r2 * LogB1[6] +
                       r3 * (LogB1[7] + r * LogB1[8] + r2 * LogB1[9] + r3 * LogB1[10])));
            w = r * P2_27;
            double rhi = r + w - w;
            double rlo = r - rhi;
            w = rhi * rhi * LogB1[0];
            hi = r + w;
            lo = r - hi + w;
            lo += LogB1[0] * rlo * (rhi + r);
            y += lo;
            y += hi;
            return y;
        }
        if (top - 0x0010u >= 0x7FF0u - 0x0010u)
        {
            if (ix * 2 == 0) return DivZero(1);
            if (ix == InfBits) return x;
            if ((top & 0x8000u) != 0 || (top & 0x7FF0u) == 0x7FF0u) return Invalid(x);
            ix = Bits(x * P2_52);
            ix -= 52UL << 52;
        }

        tmp = ix - LogOff;
        i = (int)((tmp >> (52 - LogTableBits)) % LogN);
        k = (int)((long)tmp >> 52);
        iz = ix - (tmp & (0xFFFUL << 52));
        invc = LogTab[2 * i];
        logc = LogTab[2 * i + 1];
        z = B(iz);

        r = (z - LogTab2[2 * i] - LogTab2[2 * i + 1]) * invc;
        kd = k;

        w = kd * LogLn2hi + logc;
        hi = w + r;
        lo = w - hi + r + kd * LogLn2lo;

        r2 = r * r;
        y = lo + r2 * LogA[0] +
            r * r2 * (LogA[1] + r * LogA[2] + r2 * (LogA[3] + r * LogA[4])) + hi;
        return y;
    }

    // ================================================================ log10（log10.c）
    static readonly double
        Ivln10hi = B(0x3FDBCB7B15200000UL),   // 4.34294481878168880939e-01
        Ivln10lo = B(0x3DBB9438CA9AADD5UL),   // 2.50829467116452752298e-11
        Log10_2hi = B(0x3FD34413509F6000UL),  // 3.01029995663611771306e-01
        Log10_2lo = B(0x3D59FEF311F12B36UL),  // 3.69423907715893078616e-13
        Lg1 = B(0x3FE5555555555593UL),        // 6.666666666666735130e-01
        Lg2 = B(0x3FD999999997FA04UL),        // 3.999999999940941908e-01
        Lg3 = B(0x3FD2492494229359UL),        // 2.857142874366239149e-01
        Lg4 = B(0x3FCC71C51D8E78AFUL),        // 2.222219843214978396e-01
        Lg5 = B(0x3FC7466496CB03DEUL),        // 1.818357216161805012e-01
        Lg6 = B(0x3FC39A09D078C69FUL),        // 1.531383769920937332e-01
        Lg7 = B(0x3FC2F112DF3E5244UL);        // 1.479819860511658591e-01

    public static double Log10(double x)
    {
        ulong ui = Bits(x);
        double hfsq, f, s, z, R, w, t1, t2, dk, y, hi, lo, valHi, valLo;
        uint hx;
        int k;

        hx = (uint)(ui >> 32);
        k = 0;
        if (hx < 0x00100000u || (hx >> 31) != 0)
        {
            if ((ui << 1) == 0) return -1 / (x * x);
            if ((hx >> 31) != 0) return (x - x) / 0.0;
            k -= 54;
            x *= P2_54;
            ui = Bits(x);
            hx = (uint)(ui >> 32);
        }
        else if (hx >= 0x7FF00000u) return x;
        else if (hx == 0x3FF00000u && (ui << 32) == 0) return 0;

        hx += 0x3FF00000u - 0x3FE6A09Eu;
        k += (int)(hx >> 20) - 0x3FF;
        hx = (hx & 0x000FFFFFu) + 0x3FE6A09Eu;
        ui = (ulong)hx << 32 | (ui & 0xFFFFFFFFUL);
        x = B(ui);

        f = x - 1.0;
        hfsq = 0.5 * f * f;
        s = f / (2.0 + f);
        z = s * s;
        w = z * z;
        t1 = w * (Lg2 + w * (Lg4 + w * Lg6));
        t2 = z * (Lg1 + w * (Lg3 + w * (Lg5 + w * Lg7)));
        R = t2 + t1;

        hi = f - hfsq;
        hi = B(Bits(hi) & 0xFFFFFFFF00000000UL);
        lo = f - hi - hfsq + s * (hfsq + R);

        valHi = hi * Ivln10hi;
        dk = k;
        y = dk * Log10_2hi;
        valLo = dk * Log10_2lo + (lo + hi) * Ivln10lo + lo * Ivln10hi;

        w = y + valHi;
        valLo += (y - w) + valHi;
        valHi = w;

        return valLo + valHi;
    }

    // ================================================================ sin・cos（sin.c・cos.c・__sin.c・__cos.c）
    static readonly double
        S1 = B(0xBFC5555555555549UL), S2 = B(0x3F8111111110F8A6UL), S3 = B(0xBF2A01A019C161D5UL),
        S4 = B(0x3EC71DE357B1FE7DUL), S5 = B(0xBE5AE5E68A2B9CEBUL), S6 = B(0x3DE5D93A5ACFD57CUL);
    static readonly double
        C1 = B(0x3FA555555555554CUL), C2 = B(0xBF56C16C16C15177UL), C3 = B(0x3EFA01A019CB1590UL),
        C4 = B(0xBE927E4F809C52ADUL), C5 = B(0x3E21EE9EBDB4B1C4UL), C6 = B(0xBDA8FAE9BE8838D4UL);

    static double KSin(double x, double y, int iy)
    {
        double z, r, v, w;
        z = x * x;
        w = z * z;
        r = S2 + z * (S3 + z * S4) + z * w * (S5 + z * S6);
        v = z * x;
        if (iy == 0)
            return x + v * (S1 + z * r);
        else
            return x - ((z * (0.5 * y - v * r) - y) - v * S1);
    }

    static double KCos(double x, double y)
    {
        double hz, z, r, w;
        z = x * x;
        w = z * z;
        r = z * (C1 + z * (C2 + z * C3)) + w * w * (C4 + z * (C5 + z * C6));
        hz = 0.5 * z;
        w = 1.0 - hz;
        return w + (((1.0 - w) - hz) + (z * r - x * y));
    }

    public static double Sin(double x)
    {
        uint ix = (uint)(Bits(x) >> 32) & 0x7FFFFFFFu;
        if (ix <= 0x3FE921FBu)
        {
            if (ix < 0x3E500000u) return x;
            return KSin(x, 0.0, 0);
        }
        if (ix >= 0x7FF00000u) return x - x;
        int n = RemPio2(x, out double y0, out double y1);
        switch (n & 3)
        {
            case 0: return KSin(y0, y1, 1);
            case 1: return KCos(y0, y1);
            case 2: return -KSin(y0, y1, 1);
            default: return -KCos(y0, y1);
        }
    }

    public static double Cos(double x)
    {
        uint ix = (uint)(Bits(x) >> 32) & 0x7FFFFFFFu;
        if (ix <= 0x3FE921FBu)
        {
            if (ix < 0x3E46A09Eu) return 1.0;
            return KCos(x, 0);
        }
        if (ix >= 0x7FF00000u) return x - x;
        int n = RemPio2(x, out double y0, out double y1);
        switch (n & 3)
        {
            case 0: return KCos(y0, y1);
            case 1: return -KSin(y0, y1, 1);
            case 2: return -KCos(y0, y1);
            default: return KSin(y0, y1, 1);
        }
    }

    // ---- __rem_pio2.c
    const double ToInt = 6755399441055744.0;   // 1.5/DBL_EPSILON
    static readonly double
        Pio4 = B(0x3FE921FB54442D18UL),
        Invpio2 = B(0x3FE45F306DC9C883UL),
        Pio2_1 = B(0x3FF921FB54400000UL),
        Pio2_1t = B(0x3DD0B4611A626331UL),
        Pio2_2 = B(0x3DD0B4611A600000UL),
        Pio2_2t = B(0x3BA3198A2E037073UL),
        Pio2_3 = B(0x3BA3198A2E000000UL),
        Pio2_3t = B(0x397B839A252049C1UL);

    static int RemPio2(double x, out double y0, out double y1)
    {
        ulong ui = Bits(x);
        double z, w, t, r, fn;
        uint ix;
        int sign, n, ex, ey, i;

        sign = (int)(ui >> 63);
        ix = (uint)(ui >> 32) & 0x7FFFFFFFu;
        if (ix <= 0x400F6A7Au)
        {
            if ((ix & 0xFFFFFu) == 0x921FBu) goto medium;
            if (ix <= 0x4002D97Cu)
            {
                if (sign == 0)
                {
                    z = x - Pio2_1;
                    y0 = z - Pio2_1t;
                    y1 = (z - y0) - Pio2_1t;
                    return 1;
                }
                else
                {
                    z = x + Pio2_1;
                    y0 = z + Pio2_1t;
                    y1 = (z - y0) + Pio2_1t;
                    return -1;
                }
            }
            else
            {
                if (sign == 0)
                {
                    z = x - 2 * Pio2_1;
                    y0 = z - 2 * Pio2_1t;
                    y1 = (z - y0) - 2 * Pio2_1t;
                    return 2;
                }
                else
                {
                    z = x + 2 * Pio2_1;
                    y0 = z + 2 * Pio2_1t;
                    y1 = (z - y0) + 2 * Pio2_1t;
                    return -2;
                }
            }
        }
        if (ix <= 0x401C463Bu)
        {
            if (ix <= 0x4015FDBCu)
            {
                if (ix == 0x4012D97Cu) goto medium;
                if (sign == 0)
                {
                    z = x - 3 * Pio2_1;
                    y0 = z - 3 * Pio2_1t;
                    y1 = (z - y0) - 3 * Pio2_1t;
                    return 3;
                }
                else
                {
                    z = x + 3 * Pio2_1;
                    y0 = z + 3 * Pio2_1t;
                    y1 = (z - y0) + 3 * Pio2_1t;
                    return -3;
                }
            }
            else
            {
                if (ix == 0x401921FBu) goto medium;
                if (sign == 0)
                {
                    z = x - 4 * Pio2_1;
                    y0 = z - 4 * Pio2_1t;
                    y1 = (z - y0) - 4 * Pio2_1t;
                    return 4;
                }
                else
                {
                    z = x + 4 * Pio2_1;
                    y0 = z + 4 * Pio2_1t;
                    y1 = (z - y0) + 4 * Pio2_1t;
                    return -4;
                }
            }
        }
        if (ix < 0x413921FBu) goto medium;

        // 大きい引数
        if (ix >= 0x7FF00000u)
        {
            y0 = y1 = x - x;
            return 0;
        }
        ui = Bits(x);
        ui &= ~0UL >> 12;
        ui |= (ulong)(0x3FF + 23) << 52;
        z = B(ui);
        var tx = new double[3];
        for (i = 0; i < 2; i++)
        {
            tx[i] = (double)(int)z;
            z = (z - tx[i]) * P2_24;
        }
        tx[i] = z;
        while (tx[i] == 0.0) i--;
        var ty = new double[2];
        n = RemPio2Large(tx, ty, (int)(ix >> 20) - (0x3FF + 23), i + 1);
        if (sign != 0)
        {
            y0 = -ty[0];
            y1 = -ty[1];
            return -n;
        }
        y0 = ty[0];
        y1 = ty[1];
        return n;

    medium:
        fn = x * Invpio2 + ToInt - ToInt;
        n = (int)fn;
        r = x - fn * Pio2_1;
        w = fn * Pio2_1t;
        if (r - w < -Pio4)
        {
            n--;
            fn--;
            r = x - fn * Pio2_1;
            w = fn * Pio2_1t;
        }
        else if (r - w > Pio4)
        {
            n++;
            fn++;
            r = x - fn * Pio2_1;
            w = fn * Pio2_1t;
        }
        y0 = r - w;
        ey = (int)(Bits(y0) >> 52 & 0x7FF);
        ex = (int)(ix >> 20);
        if (ex - ey > 16)
        {
            t = r;
            w = fn * Pio2_2;
            r = t - w;
            w = fn * Pio2_2t - ((t - r) - w);
            y0 = r - w;
            ey = (int)(Bits(y0) >> 52 & 0x7FF);
            if (ex - ey > 49)
            {
                t = r;
                w = fn * Pio2_3;
                r = t - w;
                w = fn * Pio2_3t - ((t - r) - w);
                y0 = r - w;
            }
        }
        y1 = (r - y0) - w;
        return n;
    }

    // ---- scalbn.c
    static double Scalbn(double x, int n)
    {
        double y = x;
        if (n > 1023)
        {
            y *= B(0x7FE0000000000000UL);   // 0x1p1023
            n -= 1023;
            if (n > 1023)
            {
                y *= B(0x7FE0000000000000UL);
                n -= 1023;
                if (n > 1023) n = 1023;
            }
        }
        else if (n < -1022)
        {
            y *= B(0x0360000000000000UL);   // 0x1p-1022 * 0x1p53
            n += 1022 - 53;
            if (n < -1022)
            {
                y *= B(0x0360000000000000UL);
                n += 1022 - 53;
                if (n < -1022) n = -1022;
            }
        }
        return y * B((ulong)(0x3FF + n) << 52);
    }

    // ---- __rem_pio2_large.c（prec＝1＝double の場合だけ・init_jk[1]＝4・ipio2 は double で使う先頭 66 個）
    static readonly double[] PIo2 = BA([
        0x3FF921FB40000000UL, 0x3E74442D00000000UL, 0x3CF8469880000000UL, 0x3B78CC5160000000UL,
        0x39F01B8380000000UL, 0x387A252040000000UL, 0x36E3822280000000UL, 0x3569F31D00000000UL,
    ]);

    static int RemPio2Large(double[] x, double[] y, int e0, int nx)
    {
        int jz, jx, jv, jp, jk, carry, n, i, j, k, m, q0, ih;
        var iq = new int[20];
        double z, fw;
        var f = new double[20]; var fq = new double[20]; var q = new double[20];

        jk = 4;
        jp = jk;

        jx = nx - 1;
        jv = (e0 - 3) / 24; if (jv < 0) jv = 0;
        q0 = e0 - 24 * (jv + 1);

        j = jv - jx; m = jx + jk;
        for (i = 0; i <= m; i++, j++)
            f[i] = j < 0 ? 0.0 : (double)Ipio2[j];

        for (i = 0; i <= jk; i++)
        {
            for (j = 0, fw = 0.0; j <= jx; j++)
                fw += x[j] * f[jx + i - j];
            q[i] = fw;
        }

        jz = jk;
    recompute:
        for (i = 0, j = jz, z = q[jz]; j > 0; i++, j--)
        {
            fw = (double)(int)(P2_m24 * z);
            iq[i] = (int)(z - P2_24 * fw);
            z = q[j - 1] + fw;
        }

        z = Scalbn(z, q0);
        z -= 8.0 * Math.Floor(z * 0.125);
        n = (int)z;
        z -= (double)n;
        ih = 0;
        if (q0 > 0)
        {
            i = iq[jz - 1] >> (24 - q0); n += i;
            iq[jz - 1] -= i << (24 - q0);
            ih = iq[jz - 1] >> (23 - q0);
        }
        else if (q0 == 0) ih = iq[jz - 1] >> 23;
        else if (z >= 0.5) ih = 2;

        if (ih > 0)
        {
            n += 1; carry = 0;
            for (i = 0; i < jz; i++)
            {
                j = iq[i];
                if (carry == 0)
                {
                    if (j != 0)
                    {
                        carry = 1;
                        iq[i] = 0x1000000 - j;
                    }
                }
                else
                    iq[i] = 0xFFFFFF - j;
            }
            if (q0 > 0)
            {
                switch (q0)
                {
                    case 1: iq[jz - 1] &= 0x7FFFFF; break;
                    case 2: iq[jz - 1] &= 0x3FFFFF; break;
                }
            }
            if (ih == 2)
            {
                z = 1.0 - z;
                if (carry != 0)
                    z -= Scalbn(1.0, q0);
            }
        }

        if (z == 0.0)
        {
            j = 0;
            for (i = jz - 1; i >= jk; i--) j |= iq[i];
            if (j == 0)
            {
                for (k = 1; iq[jk - k] == 0; k++) { }

                for (i = jz + 1; i <= jz + k; i++)
                {
                    f[jx + i] = (double)Ipio2[jv + i];
                    for (j = 0, fw = 0.0; j <= jx; j++)
                        fw += x[j] * f[jx + i - j];
                    q[i] = fw;
                }
                jz += k;
                goto recompute;
            }
        }

        if (z == 0.0)
        {
            jz -= 1;
            q0 -= 24;
            while (iq[jz] == 0)
            {
                jz--;
                q0 -= 24;
            }
        }
        else
        {
            z = Scalbn(z, -q0);
            if (z >= P2_24)
            {
                fw = (double)(int)(P2_m24 * z);
                iq[jz] = (int)(z - P2_24 * fw);
                jz += 1;
                q0 += 24;
                iq[jz] = (int)fw;
            }
            else
                iq[jz] = (int)z;
        }

        fw = Scalbn(1.0, q0);
        for (i = jz; i >= 0; i--)
        {
            q[i] = fw * (double)iq[i];
            fw *= P2_m24;
        }

        for (i = jz; i >= 0; i--)
        {
            for (fw = 0.0, k = 0; k <= jp && k <= jz - i; k++)
                fw += PIo2[k] * q[i + k];
            fq[jz - i] = fw;
        }

        // prec 1
        fw = 0.0;
        for (i = jz; i >= 0; i--)
            fw += fq[i];
        y[0] = ih == 0 ? fw : -fw;
        fw = fq[0] - fw;
        for (i = 1; i <= jz; i++)
            fw += fq[i];
        y[1] = ih == 0 ? fw : -fw;
        return n & 7;
    }

    // ================================================================ atan・atan2（atan.c・atan2.c）
    static readonly double[] AtanHi = BA([0x3FDDAC670561BB4FUL, 0x3FE921FB54442D18UL, 0x3FEF730BD281F69BUL, 0x3FF921FB54442D18UL]);
    static readonly double[] AtanLo = BA([0x3C7A2B7F222F65E2UL, 0x3C81A62633145C07UL, 0x3C7007887AF0CBBDUL, 0x3C91A62633145C07UL]);
    static readonly double[] AT = BA([
        0x3FD555555555550DUL, 0xBFC999999998EBC4UL, 0x3FC24924920083FFUL, 0xBFBC71C6FE231671UL,
        0x3FB745CDC54C206EUL, 0xBFB3B0F2AF749A6DUL, 0x3FB10D66A0D03D51UL, 0xBFADDE2D52DEFD9AUL,
        0x3FA97B4B24760DEBUL, 0xBFA2B4442C6A6C2FUL, 0x3F90AD3AE322DA11UL,
    ]);

    static bool IsNaN(double x) => (Bits(x) & 0x7FFFFFFFFFFFFFFFUL) > InfBits;

    static double Atan(double x)
    {
        double w, s1, s2, z;
        uint ix, sign;
        int id;

        ix = (uint)(Bits(x) >> 32);
        sign = ix >> 31;
        ix &= 0x7FFFFFFFu;
        if (ix >= 0x44100000u)
        {
            if (IsNaN(x)) return x;
            z = AtanHi[3] + P2_m120;
            return sign != 0 ? -z : z;
        }
        if (ix < 0x3FDC0000u)
        {
            if (ix < 0x3E400000u) return x;
            id = -1;
        }
        else
        {
            x = Math.Abs(x);
            if (ix < 0x3FF30000u)
            {
                if (ix < 0x3FE60000u)
                {
                    id = 0;
                    x = (2.0 * x - 1.0) / (2.0 + x);
                }
                else
                {
                    id = 1;
                    x = (x - 1.0) / (x + 1.0);
                }
            }
            else
            {
                if (ix < 0x40038000u)
                {
                    id = 2;
                    x = (x - 1.5) / (1.0 + 1.5 * x);
                }
                else
                {
                    id = 3;
                    x = -1.0 / x;
                }
            }
        }
        z = x * x;
        w = z * z;
        s1 = z * (AT[0] + w * (AT[2] + w * (AT[4] + w * (AT[6] + w * (AT[8] + w * AT[10])))));
        s2 = w * (AT[1] + w * (AT[3] + w * (AT[5] + w * (AT[7] + w * AT[9]))));
        if (id < 0)
            return x - x * (s1 + s2);
        z = AtanHi[id] - (x * (s1 + s2) - AtanLo[id] - x);
        return sign != 0 ? -z : z;
    }

    static readonly double Pi = B(0x400921FB54442D18UL), PiLo = B(0x3CA1A62633145C07UL);

    public static double Atan2(double y, double x)
    {
        double z;
        uint m, lx, ly, ix, iy;

        if (IsNaN(x) || IsNaN(y)) return x + y;
        ix = (uint)(Bits(x) >> 32); lx = (uint)Bits(x);
        iy = (uint)(Bits(y) >> 32); ly = (uint)Bits(y);
        if (((ix - 0x3FF00000u) | lx) == 0) return Atan(y);
        m = ((iy >> 31) & 1) | ((ix >> 30) & 2);
        ix = ix & 0x7FFFFFFFu;
        iy = iy & 0x7FFFFFFFu;

        if ((iy | ly) == 0)
        {
            switch (m)
            {
                case 0:
                case 1: return y;
                case 2: return Pi;
                case 3: return -Pi;
            }
        }
        if ((ix | lx) == 0) return (m & 1) != 0 ? -Pi / 2 : Pi / 2;
        if (ix == 0x7FF00000u)
        {
            if (iy == 0x7FF00000u)
            {
                switch (m)
                {
                    case 0: return Pi / 4;
                    case 1: return -Pi / 4;
                    case 2: return 3 * Pi / 4;
                    case 3: return -3 * Pi / 4;
                }
            }
            else
            {
                switch (m)
                {
                    case 0: return 0.0;
                    case 1: return -0.0;
                    case 2: return Pi;
                    case 3: return -Pi;
                }
            }
        }
        if (ix + (64u << 20) < iy || iy == 0x7FF00000u) return (m & 1) != 0 ? -Pi / 2 : Pi / 2;

        if ((m & 2) != 0 && iy + (64u << 20) < ix)
            z = 0;
        else
            z = Atan(Math.Abs(y / x));
        switch (m)
        {
            case 0: return z;
            case 1: return -z;
            case 2: return Pi - (z - PiLo);
            default: return (z - PiLo) - Pi;
        }
    }

    // ================================================================ acos（acos.c）
    static readonly double
        Pio2Hi = B(0x3FF921FB54442D18UL), Pio2Lo = B(0x3C91A62633145C07UL),
        PS0 = B(0x3FC5555555555555UL), PS1 = B(0xBFD4D61203EB6F7DUL), PS2 = B(0x3FC9C1550E884455UL),
        PS3 = B(0xBFA48228B5688F3BUL), PS4 = B(0x3F49EFE07501B288UL), PS5 = B(0x3F023DE10DFDF709UL),
        QS1 = B(0xC0033A271C8A2D4BUL), QS2 = B(0x40002AE59C598AC8UL), QS3 = B(0xBFE6066C1B8D0159UL),
        QS4 = B(0x3FB3B8C5B12E9282UL);

    static double AcosR(double z)
    {
        double p, q;
        p = z * (PS0 + z * (PS1 + z * (PS2 + z * (PS3 + z * (PS4 + z * PS5)))));
        q = 1.0 + z * (QS1 + z * (QS2 + z * (QS3 + z * QS4)));
        return p / q;
    }

    public static double Acos(double x)
    {
        double z, w, s, c, df;
        uint hx, ix;

        hx = (uint)(Bits(x) >> 32);
        ix = hx & 0x7FFFFFFFu;
        if (ix >= 0x3FF00000u)
        {
            uint lx = (uint)Bits(x);
            if (((ix - 0x3FF00000u) | lx) == 0)
            {
                if ((hx >> 31) != 0) return 2 * Pio2Hi + P2_m120;
                return 0;
            }
            return 0 / (x - x);
        }
        if (ix < 0x3FE00000u)
        {
            if (ix <= 0x3C600000u) return Pio2Hi + P2_m120;
            return Pio2Hi - (x - (Pio2Lo - x * AcosR(x * x)));
        }
        if ((hx >> 31) != 0)
        {
            z = (1.0 + x) * 0.5;
            s = Math.Sqrt(z);
            w = AcosR(z) * s - Pio2Lo;
            return 2 * (Pio2Hi - (s + w));
        }
        z = (1.0 - x) * 0.5;
        s = Math.Sqrt(z);
        df = B(Bits(s) & 0xFFFFFFFF00000000UL);
        c = (z - df * df) / (s + df);
        w = AcosR(z) * s + c;
        return 2 * (df + w);
    }

    // ================================================================ 表（musl 1.2.4 の *_data.c から機械的に生成）
    // musl 1.2.4 src/math/pow_data.c（__pow_log_data）
    static readonly double PowLn2hi = B(0x3FE62E42FEFA3800UL), PowLn2lo = B(0x3D2EF35793C76730UL);
    static readonly ulong[] PowPolyBits = [
        0xBFE0000000000000UL, 0xBFE5555555555560UL, 0x3FE0000000000006UL, 0x3FE999999959554EUL,
        0xBFE555555529A47AUL, 0xBFF2495B9B4845E9UL, 0x3FF0002B8B263FC3UL,
    ];
    static readonly ulong[] PowTabBits = [
        0x3FF6A00000000000UL, 0xBFD62C82F2B9C800UL, 0x3CFAB42428375680UL,
        0x3FF6800000000000UL, 0xBFD5D1BDBF580800UL, 0xBD1CA508D8E0F720UL,
        0x3FF6600000000000UL, 0xBFD5767717455800UL, 0xBD2362A4D5B6506DUL,
        0x3FF6400000000000UL, 0xBFD51AAD872DF800UL, 0xBCE684E49EB067D5UL,
        0x3FF6200000000000UL, 0xBFD4BE5F95777800UL, 0xBD041B6993293EE0UL,
        0x3FF6000000000000UL, 0xBFD4618BC21C6000UL, 0x3D13D82F484C84CCUL,
        0x3FF5E00000000000UL, 0xBFD404308686A800UL, 0x3CDC42F3ED820B3AUL,
        0x3FF5C00000000000UL, 0xBFD3A64C55694800UL, 0x3D20B1C686519460UL,
        0x3FF5A00000000000UL, 0xBFD347DD9A988000UL, 0x3D25594DD4C58092UL,
        0x3FF5800000000000UL, 0xBFD2E8E2BAE12000UL, 0x3D267B1E99B72BD8UL,
        0x3FF5600000000000UL, 0xBFD2895A13DE8800UL, 0x3D15CA14B6CFB03FUL,
        0x3FF5600000000000UL, 0xBFD2895A13DE8800UL, 0x3D15CA14B6CFB03FUL,
        0x3FF5400000000000UL, 0xBFD22941FBCF7800UL, 0xBD165A242853DA76UL,
        0x3FF5200000000000UL, 0xBFD1C898C1699800UL, 0xBD1FAFBC68E75404UL,
        0x3FF5000000000000UL, 0xBFD1675CABABA800UL, 0x3D1F1FC63382A8F0UL,
        0x3FF4E00000000000UL, 0xBFD1058BF9AE4800UL, 0xBD26A8C4FD055A66UL,
        0x3FF4C00000000000UL, 0xBFD0A324E2739000UL, 0xBD0C6BEE7EF4030EUL,
        0x3FF4A00000000000UL, 0xBFD0402594B4D000UL, 0xBCF036B89EF42D7FUL,
        0x3FF4A00000000000UL, 0xBFD0402594B4D000UL, 0xBCF036B89EF42D7FUL,
        0x3FF4800000000000UL, 0xBFCFB9186D5E4000UL, 0x3D0D572AAB993C87UL,
        0x3FF4600000000000UL, 0xBFCEF0ADCBDC6000UL, 0x3D2B26B79C86AF24UL,
        0x3FF4400000000000UL, 0xBFCE27076E2AF000UL, 0xBD172F4F543FFF10UL,
        0x3FF4200000000000UL, 0xBFCD5C216B4FC000UL, 0x3D21BA91BBCA681BUL,
        0x3FF4000000000000UL, 0xBFCC8FF7C79AA000UL, 0x3D27794F689F8434UL,
        0x3FF4000000000000UL, 0xBFCC8FF7C79AA000UL, 0x3D27794F689F8434UL,
        0x3FF3E00000000000UL, 0xBFCBC286742D9000UL, 0x3D194EB0318BB78FUL,
        0x3FF3C00000000000UL, 0xBFCAF3C94E80C000UL, 0x3CBA4E633FCD9066UL,
        0x3FF3A00000000000UL, 0xBFCA23BC1FE2B000UL, 0xBD258C64DC46C1EAUL,
        0x3FF3A00000000000UL, 0xBFCA23BC1FE2B000UL, 0xBD258C64DC46C1EAUL,
        0x3FF3800000000000UL, 0xBFC9525A9CF45000UL, 0xBD2AD1D904C1D4E3UL,
        0x3FF3600000000000UL, 0xBFC87FA06520D000UL, 0x3D2BBDBF7FDBFA09UL,
        0x3FF3400000000000UL, 0xBFC7AB890210E000UL, 0x3D2BDB9072534A58UL,
        0x3FF3400000000000UL, 0xBFC7AB890210E000UL, 0x3D2BDB9072534A58UL,
        0x3FF3200000000000UL, 0xBFC6D60FE719D000UL, 0xBD10E46AA3B2E266UL,
        0x3FF3000000000000UL, 0xBFC5FF3070A79000UL, 0xBD1E9E439F105039UL,
        0x3FF3000000000000UL, 0xBFC5FF3070A79000UL, 0xBD1E9E439F105039UL,
        0x3FF2E00000000000UL, 0xBFC526E5E3A1B000UL, 0xBD20DE8B90075B8FUL,
        0x3FF2C00000000000UL, 0xBFC44D2B6CCB8000UL, 0x3D170CC16135783CUL,
        0x3FF2C00000000000UL, 0xBFC44D2B6CCB8000UL, 0x3D170CC16135783CUL,
        0x3FF2A00000000000UL, 0xBFC371FC201E9000UL, 0x3CF178864D27543AUL,
        0x3FF2800000000000UL, 0xBFC29552F81FF000UL, 0xBD248D301771C408UL,
        0x3FF2600000000000UL, 0xBFC1B72AD52F6000UL, 0xBD2E80A41811A396UL,
        0x3FF2600000000000UL, 0xBFC1B72AD52F6000UL, 0xBD2E80A41811A396UL,
        0x3FF2400000000000UL, 0xBFC0D77E7CD09000UL, 0x3D0A699688E85BF4UL,
        0x3FF2400000000000UL, 0xBFC0D77E7CD09000UL, 0x3D0A699688E85BF4UL,
        0x3FF2200000000000UL, 0xBFBFEC9131DBE000UL, 0xBD2575545CA333F2UL,
        0x3FF2000000000000UL, 0xBFBE27076E2B0000UL, 0x3D2A342C2AF0003CUL,
        0x3FF2000000000000UL, 0xBFBE27076E2B0000UL, 0x3D2A342C2AF0003CUL,
        0x3FF1E00000000000UL, 0xBFBC5E548F5BC000UL, 0xBD1D0C57585FBE06UL,
        0x3FF1C00000000000UL, 0xBFBA926D3A4AE000UL, 0x3D253935E85BAAC8UL,
        0x3FF1C00000000000UL, 0xBFBA926D3A4AE000UL, 0x3D253935E85BAAC8UL,
        0x3FF1A00000000000UL, 0xBFB8C345D631A000UL, 0x3D137C294D2F5668UL,
        0x3FF1A00000000000UL, 0xBFB8C345D631A000UL, 0x3D137C294D2F5668UL,
        0x3FF1800000000000UL, 0xBFB6F0D28AE56000UL, 0xBD269737C93373DAUL,
        0x3FF1600000000000UL, 0xBFB51B073F062000UL, 0x3D1F025B61C65E57UL,
        0x3FF1600000000000UL, 0xBFB51B073F062000UL, 0x3D1F025B61C65E57UL,
        0x3FF1400000000000UL, 0xBFB341D7961BE000UL, 0x3D2C5EDACCF913DFUL,
        0x3FF1400000000000UL, 0xBFB341D7961BE000UL, 0x3D2C5EDACCF913DFUL,
        0x3FF1200000000000UL, 0xBFB16536EEA38000UL, 0x3D147C5E768FA309UL,
        0x3FF1000000000000UL, 0xBFAF0A30C0118000UL, 0x3D2D599E83368E91UL,
        0x3FF1000000000000UL, 0xBFAF0A30C0118000UL, 0x3D2D599E83368E91UL,
        0x3FF0E00000000000UL, 0xBFAB42DD71198000UL, 0x3D1C827AE5D6704CUL,
        0x3FF0E00000000000UL, 0xBFAB42DD71198000UL, 0x3D1C827AE5D6704CUL,
        0x3FF0C00000000000UL, 0xBFA77458F632C000UL, 0xBD2CFC4634F2A1EEUL,
        0x3FF0C00000000000UL, 0xBFA77458F632C000UL, 0xBD2CFC4634F2A1EEUL,
        0x3FF0A00000000000UL, 0xBFA39E87B9FEC000UL, 0x3CF502B7F526FEAAUL,
        0x3FF0A00000000000UL, 0xBFA39E87B9FEC000UL, 0x3CF502B7F526FEAAUL,
        0x3FF0800000000000UL, 0xBF9F829B0E780000UL, 0xBD2980267C7E09E4UL,
        0x3FF0800000000000UL, 0xBF9F829B0E780000UL, 0xBD2980267C7E09E4UL,
        0x3FF0600000000000UL, 0xBF97B91B07D58000UL, 0xBD288D5493FAA639UL,
        0x3FF0400000000000UL, 0xBF8FC0A8B0FC0000UL, 0xBCDF1E7CF6D3A69CUL,
        0x3FF0400000000000UL, 0xBF8FC0A8B0FC0000UL, 0xBCDF1E7CF6D3A69CUL,
        0x3FF0200000000000UL, 0xBF7FE02A6B100000UL, 0xBD19E23F0DDA40E4UL,
        0x3FF0200000000000UL, 0xBF7FE02A6B100000UL, 0xBD19E23F0DDA40E4UL,
        0x3FF0000000000000UL, 0x0000000000000000UL, 0x0000000000000000UL,
        0x3FF0000000000000UL, 0x0000000000000000UL, 0x0000000000000000UL,
        0x3FEFC00000000000UL, 0x3F80101575890000UL, 0xBD10C76B999D2BE8UL,
        0x3FEF800000000000UL, 0x3F90205658938000UL, 0xBD23DC5B06E2F7D2UL,
        0x3FEF400000000000UL, 0x3F98492528C90000UL, 0xBD2AA0BA325A0C34UL,
        0x3FEF000000000000UL, 0x3FA0415D89E74000UL, 0x3D0111C05CF1D753UL,
        0x3FEEC00000000000UL, 0x3FA466AED42E0000UL, 0xBD2C167375BDFD28UL,
        0x3FEE800000000000UL, 0x3FA894AA149FC000UL, 0xBD197995D05A267DUL,
        0x3FEE400000000000UL, 0x3FACCB73CDDDC000UL, 0xBD1A68F247D82807UL,
        0x3FEE200000000000UL, 0x3FAEEA31C006C000UL, 0xBD0E113E4FC93B7BUL,
        0x3FEDE00000000000UL, 0x3FB1973BD1466000UL, 0xBD25325D560D9E9BUL,
        0x3FEDA00000000000UL, 0x3FB3BDF5A7D1E000UL, 0x3D2CC85EA5DB4ED7UL,
        0x3FED600000000000UL, 0x3FB5E95A4D97A000UL, 0xBD2C69063C5D1D1EUL,
        0x3FED400000000000UL, 0x3FB700D30AEAC000UL, 0x3CEC1E8DA99DED32UL,
        0x3FED000000000000UL, 0x3FB9335E5D594000UL, 0x3D23115C3ABD47DAUL,
        0x3FECC00000000000UL, 0x3FBB6AC88DAD6000UL, 0xBD1390802BF768E5UL,
        0x3FECA00000000000UL, 0x3FBC885801BC4000UL, 0x3D2646D1C65AACD3UL,
        0x3FEC600000000000UL, 0x3FBEC739830A2000UL, 0xBD2DC068AFE645E0UL,
        0x3FEC400000000000UL, 0x3FBFE89139DBE000UL, 0xBD2534D64FA10AFDUL,
        0x3FEC000000000000UL, 0x3FC1178E8227E000UL, 0x3D21EF78CE2D07F2UL,
        0x3FEBE00000000000UL, 0x3FC1AA2B7E23F000UL, 0x3D2CA78E44389934UL,
        0x3FEBA00000000000UL, 0x3FC2D1610C868000UL, 0x3D039D6CCB81B4A1UL,
        0x3FEB800000000000UL, 0x3FC365FCB0159000UL, 0x3CC62FA8234B7289UL,
        0x3FEB400000000000UL, 0x3FC4913D8333B000UL, 0x3D25837954FDB678UL,
        0x3FEB200000000000UL, 0x3FC527E5E4A1B000UL, 0x3D2633E8E5697DC7UL,
        0x3FEAE00000000000UL, 0x3FC6574EBE8C1000UL, 0x3D19CF8B2C3C2E78UL,
        0x3FEAC00000000000UL, 0x3FC6F0128B757000UL, 0xBD25118DE59C21E1UL,
        0x3FEAA00000000000UL, 0x3FC7898D85445000UL, 0xBD1C661070914305UL,
        0x3FEA600000000000UL, 0x3FC8BEAFEB390000UL, 0xBD073D54AAE92CD1UL,
        0x3FEA400000000000UL, 0x3FC95A5ADCF70000UL, 0x3D07F22858A0FF6FUL,
        0x3FEA000000000000UL, 0x3FCA93ED3C8AE000UL, 0xBD28724350562169UL,
        0x3FE9E00000000000UL, 0x3FCB31D8575BD000UL, 0xBD0C358D4EACE1AAUL,
        0x3FE9C00000000000UL, 0x3FCBD087383BE000UL, 0xBD2D4BC4595412B6UL,
        0x3FE9A00000000000UL, 0x3FCC6FFBC6F01000UL, 0xBCF1EC72C5962BD2UL,
        0x3FE9600000000000UL, 0x3FCDB13DB0D49000UL, 0xBD2AFF2AF715B035UL,
        0x3FE9400000000000UL, 0x3FCE530EFFE71000UL, 0x3CC212276041F430UL,
        0x3FE9200000000000UL, 0x3FCEF5ADE4DD0000UL, 0xBCCA211565BB8E11UL,
        0x3FE9000000000000UL, 0x3FCF991C6CB3B000UL, 0x3D1BCBECCA0CDF30UL,
        0x3FE8C00000000000UL, 0x3FD07138604D5800UL, 0x3CF89CDB16ED4E91UL,
        0x3FE8A00000000000UL, 0x3FD0C42D67616000UL, 0x3D27188B163CEAE9UL,
        0x3FE8800000000000UL, 0x3FD1178E8227E800UL, 0xBD2C210E63A5F01CUL,
        0x3FE8600000000000UL, 0x3FD16B5CCBACF800UL, 0x3D2B9ACDF7A51681UL,
        0x3FE8400000000000UL, 0x3FD1BF99635A6800UL, 0x3D2CA6ED5147BDB7UL,
        0x3FE8200000000000UL, 0x3FD214456D0EB800UL, 0x3D0A87DEBA46BAEAUL,
        0x3FE7E00000000000UL, 0x3FD2BEF07CDC9000UL, 0x3D2A9CFA4A5004F4UL,
        0x3FE7C00000000000UL, 0x3FD314F1E1D36000UL, 0xBD28E27AD3213CB8UL,
        0x3FE7A00000000000UL, 0x3FD36B6776BE1000UL, 0x3D116ECDB0F177C8UL,
        0x3FE7800000000000UL, 0x3FD3C25277333000UL, 0x3D183B54B606BD5CUL,
        0x3FE7600000000000UL, 0x3FD419B423D5E800UL, 0x3D08E436EC90E09DUL,
        0x3FE7400000000000UL, 0x3FD4718DC271C800UL, 0xBD2F27CE0967D675UL,
        0x3FE7200000000000UL, 0x3FD4C9E09E173000UL, 0xBD2E20891B0AD8A4UL,
        0x3FE7000000000000UL, 0x3FD522AE0738A000UL, 0x3D2EBE708164C759UL,
        0x3FE6E00000000000UL, 0x3FD57BF753C8D000UL, 0x3D1FADEDEE5D40EFUL,
        0x3FE6C00000000000UL, 0x3FD5D5BDDF596000UL, 0xBD0A0B2A08A465DCUL,
    ];
    // musl 1.2.4 src/math/exp_data.c（__exp_data）
    static readonly double Exp_invln2N = B(0x40671547652B82FEUL);
    static readonly double Exp_negln2hiN = B(0xBF762E42FEFA0000UL);
    static readonly double Exp_negln2loN = B(0xBD0CF79ABC9E3B3AUL);
    static readonly double Exp_shift = B(0x4338000000000000UL);
    static readonly ulong[] ExpPolyBits = [
        0x3FDFFFFFFFFFFDBDUL, 0x3FC555555555543CUL, 0x3FA55555CF172B91UL, 0x3F81111167A4D017UL,
    ];
    static readonly ulong[] ExpTab = [
        0x0000000000000000UL, 0x3FF0000000000000UL, 0x3C9B3B4F1A88BF6EUL, 0x3FEFF63DA9FB3335UL,
        0xBC7160139CD8DC5DUL, 0x3FEFEC9A3E778061UL, 0xBC905E7A108766D1UL, 0x3FEFE315E86E7F85UL,
        0x3C8CD2523567F613UL, 0x3FEFD9B0D3158574UL, 0xBC8BCE8023F98EFAUL, 0x3FEFD06B29DDF6DEUL,
        0x3C60F74E61E6C861UL, 0x3FEFC74518759BC8UL, 0x3C90A3E45B33D399UL, 0x3FEFBE3ECAC6F383UL,
        0x3C979AA65D837B6DUL, 0x3FEFB5586CF9890FUL, 0x3C8EB51A92FDEFFCUL, 0x3FEFAC922B7247F7UL,
        0x3C3EBE3D702F9CD1UL, 0x3FEFA3EC32D3D1A2UL, 0xBC6A033489906E0BUL, 0x3FEF9B66AFFED31BUL,
        0xBC9556522A2FBD0EUL, 0x3FEF9301D0125B51UL, 0xBC5080EF8C4EEA55UL, 0x3FEF8ABDC06C31CCUL,
        0xBC91C923B9D5F416UL, 0x3FEF829AAEA92DE0UL, 0x3C80D3E3E95C55AFUL, 0x3FEF7A98C8A58E51UL,
        0xBC801B15EAA59348UL, 0x3FEF72B83C7D517BUL, 0xBC8F1FF055DE323DUL, 0x3FEF6AF9388C8DEAUL,
        0x3C8B898C3F1353BFUL, 0x3FEF635BEB6FCB75UL, 0xBC96D99C7611EB26UL, 0x3FEF5BE084045CD4UL,
        0x3C9AECF73E3A2F60UL, 0x3FEF54873168B9AAUL, 0xBC8FE782CB86389DUL, 0x3FEF4D5022FCD91DUL,
        0x3C8A6F4144A6C38DUL, 0x3FEF463B88628CD6UL, 0x3C807A05B0E4047DUL, 0x3FEF3F49917DDC96UL,
        0x3C968EFDE3A8A894UL, 0x3FEF387A6E756238UL, 0x3C875E18F274487DUL, 0x3FEF31CE4FB2A63FUL,
        0x3C80472B981FE7F2UL, 0x3FEF2B4565E27CDDUL, 0xBC96B87B3F71085EUL, 0x3FEF24DFE1F56381UL,
        0x3C82F7E16D09AB31UL, 0x3FEF1E9DF51FDEE1UL, 0xBC3D219B1A6FBFFAUL, 0x3FEF187FD0DAD990UL,
        0x3C8B3782720C0AB4UL, 0x3FEF1285A6E4030BUL, 0x3C6E149289CECB8FUL, 0x3FEF0CAFA93E2F56UL,
        0x3C834D754DB0ABB6UL, 0x3FEF06FE0A31B715UL, 0x3C864201E2AC744CUL, 0x3FEF0170FC4CD831UL,
        0x3C8FDD395DD3F84AUL, 0x3FEEFC08B26416FFUL, 0xBC86A3803B8E5B04UL, 0x3FEEF6C55F929FF1UL,
        0xBC924AEDCC4B5068UL, 0x3FEEF1A7373AA9CBUL, 0xBC9907F81B512D8EUL, 0x3FEEECAE6D05D866UL,
        0xBC71D1E83E9436D2UL, 0x3FEEE7DB34E59FF7UL, 0xBC991919B3CE1B15UL, 0x3FEEE32DC313A8E5UL,
        0x3C859F48A72A4C6DUL, 0x3FEEDEA64C123422UL, 0xBC9312607A28698AUL, 0x3FEEDA4504AC801CUL,
        0xBC58A78F4817895BUL, 0x3FEED60A21F72E2AUL, 0xBC7C2C9B67499A1BUL, 0x3FEED1F5D950A897UL,
        0x3C4363ED60C2AC11UL, 0x3FEECE086061892DUL, 0x3C9666093B0664EFUL, 0x3FEECA41ED1D0057UL,
        0x3C6ECCE1DAA10379UL, 0x3FEEC6A2B5C13CD0UL, 0x3C93FF8E3F0F1230UL, 0x3FEEC32AF0D7D3DEUL,
        0x3C7690CEBB7AAFB0UL, 0x3FEEBFDAD5362A27UL, 0x3C931DBDEB54E077UL, 0x3FEEBCB299FDDD0DUL,
        0xBC8F94340071A38EUL, 0x3FEEB9B2769D2CA7UL, 0xBC87DECCDC93A349UL, 0x3FEEB6DAA2CF6642UL,
        0xBC78DEC6BD0F385FUL, 0x3FEEB42B569D4F82UL, 0xBC861246EC7B5CF6UL, 0x3FEEB1A4CA5D920FUL,
        0x3C93350518FDD78EUL, 0x3FEEAF4736B527DAUL, 0x3C7B98B72F8A9B05UL, 0x3FEEAD12D497C7FDUL,
        0x3C9063E1E21C5409UL, 0x3FEEAB07DD485429UL, 0x3C34C7855019C6EAUL, 0x3FEEA9268A5946B7UL,
        0x3C9432E62B64C035UL, 0x3FEEA76F15AD2148UL, 0xBC8CE44A6199769FUL, 0x3FEEA5E1B976DC09UL,
        0xBC8C33C53BEF4DA8UL, 0x3FEEA47EB03A5585UL, 0xBC845378892BE9AEUL, 0x3FEEA34634CCC320UL,
        0xBC93CEDD78565858UL, 0x3FEEA23882552225UL, 0x3C5710AA807E1964UL, 0x3FEEA155D44CA973UL,
        0xBC93B3EFBF5E2228UL, 0x3FEEA09E667F3BCDUL, 0xBC6A12AD8734B982UL, 0x3FEEA012750BDABFUL,
        0xBC6367EFB86DA9EEUL, 0x3FEE9FB23C651A2FUL, 0xBC80DC3D54E08851UL, 0x3FEE9F7DF9519484UL,
        0xBC781F647E5A3ECFUL, 0x3FEE9F75E8EC5F74UL, 0xBC86EE4AC08B7DB0UL, 0x3FEE9F9A48A58174UL,
        0xBC8619321E55E68AUL, 0x3FEE9FEB564267C9UL, 0x3C909CCB5E09D4D3UL, 0x3FEEA0694FDE5D3FUL,
        0xBC7B32DCB94DA51DUL, 0x3FEEA11473EB0187UL, 0x3C94ECFD5467C06BUL, 0x3FEEA1ED0130C132UL,
        0x3C65EBE1ABD66C55UL, 0x3FEEA2F336CF4E62UL, 0xBC88A1C52FB3CF42UL, 0x3FEEA427543E1A12UL,
        0xBC9369B6F13B3734UL, 0x3FEEA589994CCE13UL, 0xBC805E843A19FF1EUL, 0x3FEEA71A4623C7ADUL,
        0xBC94D450D872576EUL, 0x3FEEA8D99B4492EDUL, 0x3C90AD675B0E8A00UL, 0x3FEEAAC7D98A6699UL,
        0x3C8DB72FC1F0EAB4UL, 0x3FEEACE5422AA0DBUL, 0xBC65B6609CC5E7FFUL, 0x3FEEAF3216B5448CUL,
        0x3C7BF68359F35F44UL, 0x3FEEB1AE99157736UL, 0xBC93091FA71E3D83UL, 0x3FEEB45B0B91FFC6UL,
        0xBC5DA9B88B6C1E29UL, 0x3FEEB737B0CDC5E5UL, 0xBC6C23F97C90B959UL, 0x3FEEBA44CBC8520FUL,
        0xBC92434322F4F9AAUL, 0x3FEEBD829FDE4E50UL, 0xBC85CA6CD7668E4BUL, 0x3FEEC0F170CA07BAUL,
        0x3C71AFFC2B91CE27UL, 0x3FEEC49182A3F090UL, 0x3C6DD235E10A73BBUL, 0x3FEEC86319E32323UL,
        0xBC87C50422622263UL, 0x3FEECC667B5DE565UL, 0x3C8B1C86E3E231D5UL, 0x3FEED09BEC4A2D33UL,
        0xBC91BBD1D3BCBB15UL, 0x3FEED503B23E255DUL, 0x3C90CC319CEE31D2UL, 0x3FEED99E1330B358UL,
        0x3C8469846E735AB3UL, 0x3FEEDE6B5579FDBFUL, 0xBC82DFCD978E9DB4UL, 0x3FEEE36BBFD3F37AUL,
        0x3C8C1A7792CB3387UL, 0x3FEEE89F995AD3ADUL, 0xBC907B8F4AD1D9FAUL, 0x3FEEEE07298DB666UL,
        0xBC55C3D956DCAEBAUL, 0x3FEEF3A2B84F15FBUL, 0xBC90A40E3DA6F640UL, 0x3FEEF9728DE5593AUL,
        0xBC68D6F438AD9334UL, 0x3FEEFF76F2FB5E47UL, 0xBC91EEE26B588A35UL, 0x3FEF05B030A1064AUL,
        0x3C74FFD70A5FDDCDUL, 0x3FEF0C1E904BC1D2UL, 0xBC91BDFBFA9298ACUL, 0x3FEF12C25BD71E09UL,
        0x3C736EAE30AF0CB3UL, 0x3FEF199BDD85529CUL, 0x3C8EE3325C9FFD94UL, 0x3FEF20AB5FFFD07AUL,
        0x3C84E08FD10959ACUL, 0x3FEF27F12E57D14BUL, 0x3C63CDAF384E1A67UL, 0x3FEF2F6D9406E7B5UL,
        0x3C676B2C6C921968UL, 0x3FEF3720DCEF9069UL, 0xBC808A1883CCB5D2UL, 0x3FEF3F0B555DC3FAUL,
        0xBC8FAD5D3FFFFA6FUL, 0x3FEF472D4A07897CUL, 0xBC900DAE3875A949UL, 0x3FEF4F87080D89F2UL,
        0x3C74A385A63D07A7UL, 0x3FEF5818DCFBA487UL, 0xBC82919E2040220FUL, 0x3FEF60E316C98398UL,
        0x3C8E5A50D5C192ACUL, 0x3FEF69E603DB3285UL, 0x3C843A59AC016B4BUL, 0x3FEF7321F301B460UL,
        0xBC82D52107B43E1FUL, 0x3FEF7C97337B9B5FUL, 0xBC892AB93B470DC9UL, 0x3FEF864614F5A129UL,
        0x3C74B604603A88D3UL, 0x3FEF902EE78B3FF6UL, 0x3C83C5EC519D7271UL, 0x3FEF9A51FBC74C83UL,
        0xBC8FF7128FD391F0UL, 0x3FEFA4AFA2A490DAUL, 0xBC8DAE98E223747DUL, 0x3FEFAF482D8E67F1UL,
        0x3C8EC3BC41AA2008UL, 0x3FEFBA1BEE615A27UL, 0x3C842B94C3A9EB32UL, 0x3FEFC52B376BBA97UL,
        0x3C8A64A931D185EEUL, 0x3FEFD0765B6E4540UL, 0xBC8E37BAE43BE3EDUL, 0x3FEFDBFDAD9CBE14UL,
        0x3C77893B4D91CD9DUL, 0x3FEFE7C1819E90D8UL, 0x3C5305C14160CC89UL, 0x3FEFF3C22B8F71F1UL,
    ];
    // musl 1.2.4 src/math/log_data.c（__log_data・__FP_FAST_FMA なしの tab2 つき）
    static readonly double LogLn2hi = B(0x3FE62E42FEFA3800UL), LogLn2lo = B(0x3D2EF35793C76730UL);
    static readonly ulong[] LogPolyBits = [
        0xBFE0000000000001UL, 0x3FD555555551305BUL, 0xBFCFFFFFFFEB4590UL, 0x3FC999B324F10111UL,
        0xBFC55575E506C89FUL,
    ];
    static readonly ulong[] LogPoly1Bits = [
        0xBFE0000000000000UL, 0x3FD5555555555577UL, 0xBFCFFFFFFFFFFDCBUL, 0x3FC999999995DD0CUL,
        0xBFC55555556745A7UL, 0x3FC24924A344DE30UL, 0xBFBFFFFFA4423D65UL, 0x3FBC7184282AD6CAUL,
        0xBFB999EB43B068FFUL, 0x3FB78182F7AFD085UL, 0xBFB5521375D145CDUL,
    ];
    static readonly ulong[] LogTabBits = [
        0x3FF734F0C3E0DE9FUL, 0xBFD7CC7F79E69000UL,
        0x3FF713786A2CE91FUL, 0xBFD76FEEC20D0000UL,
        0x3FF6F26008FAB5A0UL, 0xBFD713E31351E000UL,
        0x3FF6D1A61F138C7DUL, 0xBFD6B85B38287800UL,
        0x3FF6B1490BC5B4D1UL, 0xBFD65D5590807800UL,
        0x3FF69147332F0CBAUL, 0xBFD602D076180000UL,
        0x3FF6719F18224223UL, 0xBFD5A8CA86909000UL,
        0x3FF6524F99A51ED9UL, 0xBFD54F4356035000UL,
        0x3FF63356AA8F24C4UL, 0xBFD4F637C36B4000UL,
        0x3FF614B36B9DDC14UL, 0xBFD49DA7FDA85000UL,
        0x3FF5F66452C65C4CUL, 0xBFD445923989A800UL,
        0x3FF5D867B5912C4FUL, 0xBFD3EDF439B0B800UL,
        0x3FF5BABCCB5B90DEUL, 0xBFD396CE448F7000UL,
        0x3FF59D61F2D91A78UL, 0xBFD3401E17BDA000UL,
        0x3FF5805612465687UL, 0xBFD2E9E2EF468000UL,
        0x3FF56397CEE76BD3UL, 0xBFD2941B3830E000UL,
        0x3FF54725E2A77F93UL, 0xBFD23EC58CDA8800UL,
        0x3FF52AFF42064583UL, 0xBFD1E9E129279000UL,
        0x3FF50F22DBB2BDDFUL, 0xBFD1956D2B48F800UL,
        0x3FF4F38F4734DED7UL, 0xBFD141679AB9F800UL,
        0x3FF4D843CFDE2840UL, 0xBFD0EDD094EF9800UL,
        0x3FF4BD3EC078A3C8UL, 0xBFD09AA518DB1000UL,
        0x3FF4A27FC3E0258AUL, 0xBFD047E65263B800UL,
        0x3FF4880524D48434UL, 0xBFCFEB224586F000UL,
        0x3FF46DCE1B192D0BUL, 0xBFCF474A7517B000UL,
        0x3FF453D9D3391854UL, 0xBFCEA4443D103000UL,
        0x3FF43A2744B4845AUL, 0xBFCE020D44E9B000UL,
        0x3FF420B54115F8FBUL, 0xBFCD60A22977F000UL,
        0x3FF40782DA3EF4B1UL, 0xBFCCC00104959000UL,
        0x3FF3EE8F5D57FE8FUL, 0xBFCC202956891000UL,
        0x3FF3D5D9A00B4CE9UL, 0xBFCB81178D811000UL,
        0x3FF3BD60C010C12BUL, 0xBFCAE2C9CCD3D000UL,
        0x3FF3A5242B75DAB8UL, 0xBFCA45402E129000UL,
        0x3FF38D22CD9FD002UL, 0xBFC9A877681DF000UL,
        0x3FF3755BC5847A1CUL, 0xBFC90C6D69483000UL,
        0x3FF35DCE49AD36E2UL, 0xBFC87120A645C000UL,
        0x3FF34679984DD440UL, 0xBFC7D68FB4143000UL,
        0x3FF32F5CCEFFCB24UL, 0xBFC73CB83C627000UL,
        0x3FF3187775A10D49UL, 0xBFC6A39A9B376000UL,
        0x3FF301C8373E3990UL, 0xBFC60B3154B7A000UL,
        0x3FF2EB4EBB95F841UL, 0xBFC5737D76243000UL,
        0x3FF2D50A0219A9D1UL, 0xBFC4DC7B8FC23000UL,
        0x3FF2BEF9A8B7FD2AUL, 0xBFC4462C51D20000UL,
        0x3FF2A91C7A0C1BABUL, 0xBFC3B08ABC830000UL,
        0x3FF293726014B530UL, 0xBFC31B996B490000UL,
        0x3FF27DFA5757A1F5UL, 0xBFC2875490A44000UL,
        0x3FF268B39B1D3BBFUL, 0xBFC1F3B9F879A000UL,
        0x3FF2539D838FF5BDUL, 0xBFC160C8252CA000UL,
        0x3FF23EB7AAC9083BUL, 0xBFC0CE7F57F72000UL,
        0x3FF22A012BA940B6UL, 0xBFC03CDC49FEA000UL,
        0x3FF2157996CC4132UL, 0xBFBF57BDBC4B8000UL,
        0x3FF201201DD2FC9BUL, 0xBFBE370896404000UL,
        0x3FF1ECF4494D480BUL, 0xBFBD17983EF94000UL,
        0x3FF1D8F5528F6569UL, 0xBFBBF9674ED8A000UL,
        0x3FF1C52311577E7CUL, 0xBFBADC79202F6000UL,
        0x3FF1B17C74CB26E9UL, 0xBFB9C0C3E7288000UL,
        0x3FF19E010C2C1AB6UL, 0xBFB8A646B372C000UL,
        0x3FF18AB07BB670BDUL, 0xBFB78D01B3AC0000UL,
        0x3FF1778A25EFBCB6UL, 0xBFB674F145380000UL,
        0x3FF1648D354C31DAUL, 0xBFB55E0E6D878000UL,
        0x3FF151B990275FDDUL, 0xBFB4485CDEA1E000UL,
        0x3FF13F0EA432D24CUL, 0xBFB333D94D6AA000UL,
        0x3FF12C8B7210F9DAUL, 0xBFB22079F8C56000UL,
        0x3FF11A3028ECB531UL, 0xBFB10E4698622000UL,
        0x3FF107FBDA8434AFUL, 0xBFAFFA6C6AD20000UL,
        0x3FF0F5EE0F4E6BB3UL, 0xBFADDA8D4A774000UL,
        0x3FF0E4065D2A9FCEUL, 0xBFABBCECE4850000UL,
        0x3FF0D244632CA521UL, 0xBFA9A1894012C000UL,
        0x3FF0C0A77CE2981AUL, 0xBFA788583302C000UL,
        0x3FF0AF2F83C636D1UL, 0xBFA5715E67D68000UL,
        0x3FF09DDB98A01339UL, 0xBFA35C8A49658000UL,
        0x3FF08CABAF52E7DFUL, 0xBFA149E364154000UL,
        0x3FF07B9F2F4E28FBUL, 0xBF9E72C082EB8000UL,
        0x3FF06AB58C358F19UL, 0xBF9A55F152528000UL,
        0x3FF059EEA5ECF92CUL, 0xBF963D62CF818000UL,
        0x3FF04949CDD12C90UL, 0xBF9228FB8CAA0000UL,
        0x3FF038C6C6F0ADA9UL, 0xBF8C317B20F90000UL,
        0x3FF02865137932A9UL, 0xBF8419355DAA0000UL,
        0x3FF0182427EA7348UL, 0xBF781203C2EC0000UL,
        0x3FF008040614B195UL, 0xBF60040979240000UL,
        0x3FEFE01FF726FA1AUL, 0x3F6FEFF384900000UL,
        0x3FEFA11CC261EA74UL, 0x3F87DC41353D0000UL,
        0x3FEF6310B081992EUL, 0x3F93CEA3C4C28000UL,
        0x3FEF25F63CEEADCDUL, 0x3F9B9FC114890000UL,
        0x3FEEE9C8039113E7UL, 0x3FA1B0D8CE110000UL,
        0x3FEEAE8078CBB1ABUL, 0x3FA58A5BD001C000UL,
        0x3FEE741AA29D0C9BUL, 0x3FA95C8340D88000UL,
        0x3FEE3A91830A99B5UL, 0x3FAD276AEF578000UL,
        0x3FEE01E009609A56UL, 0x3FB07598E598C000UL,
        0x3FEDCA01E577BB98UL, 0x3FB253F5E30D2000UL,
        0x3FED92F20B7C9103UL, 0x3FB42EDD8B380000UL,
        0x3FED5CAC66FB5CCEUL, 0x3FB606598757C000UL,
        0x3FED272CAA5EDE9DUL, 0x3FB7DA76356A0000UL,
        0x3FECF26E3E6B2CCDUL, 0x3FB9AB434E1C6000UL,
        0x3FECBE6DA2A77902UL, 0x3FBB78C7BB0D6000UL,
        0x3FEC8B266D37086DUL, 0x3FBD431332E72000UL,
        0x3FEC5894BD5D5804UL, 0x3FBF0A3171DE6000UL,
        0x3FEC26B533BB9F8CUL, 0x3FC067152B914000UL,
        0x3FEBF583EEECE73FUL, 0x3FC147858292B000UL,
        0x3FEBC4FD75DB96C1UL, 0x3FC2266ECDCA3000UL,
        0x3FEB951E0C864A28UL, 0x3FC303D7A6C55000UL,
        0x3FEB65E2C5EF3E2CUL, 0x3FC3DFC33C331000UL,
        0x3FEB374867C9888BUL, 0x3FC4BA366B7A8000UL,
        0x3FEB094B211D304AUL, 0x3FC5933928D1F000UL,
        0x3FEADBE885F2EF7EUL, 0x3FC66ACD2418F000UL,
        0x3FEAAF1D31603DA2UL, 0x3FC740F8EC669000UL,
        0x3FEA82E63FD358A7UL, 0x3FC815C0F51AF000UL,
        0x3FEA5740EF09738BUL, 0x3FC8E92954F68000UL,
        0x3FEA2C2A90AB4B27UL, 0x3FC9BB3602F84000UL,
        0x3FEA01A01393F2D1UL, 0x3FCA8BED1C2C0000UL,
        0x3FE9D79F24DB3C1BUL, 0x3FCB5B515C01D000UL,
        0x3FE9AE2505C7B190UL, 0x3FCC2967CCBCC000UL,
        0x3FE9852EF297CE2FUL, 0x3FCCF635D5486000UL,
        0x3FE95CBAEEA44B75UL, 0x3FCDC1BD3446C000UL,
        0x3FE934C69DE74838UL, 0x3FCE8C01B8CFE000UL,
        0x3FE90D4F2F6752E6UL, 0x3FCF5509C0179000UL,
        0x3FE8E6528EFFD79DUL, 0x3FD00E6C121FB800UL,
        0x3FE8BFCE9FCC007CUL, 0x3FD071B80E93D000UL,
        0x3FE899C0DABEC30EUL, 0x3FD0D46B9E867000UL,
        0x3FE87427AA2317FBUL, 0x3FD13687334BD000UL,
        0x3FE84F00ACB39A08UL, 0x3FD1980D67234800UL,
        0x3FE82A49E8653E55UL, 0x3FD1F8FFE0CC8000UL,
        0x3FE8060195F40260UL, 0x3FD2595FD7636800UL,
        0x3FE7E22563E0A329UL, 0x3FD2B9300914A800UL,
        0x3FE7BEB377DCB5ADUL, 0x3FD3187210436000UL,
        0x3FE79BAA679725C2UL, 0x3FD377266DEC1800UL,
        0x3FE77907F2170657UL, 0x3FD3D54FFBAF3000UL,
        0x3FE756CADBD6130CUL, 0x3FD432EEE32FE000UL,
    ];
    static readonly ulong[] LogTab2Bits = [
        0x3FE61000014FB66BUL, 0x3C7E026C91425B3CUL,
        0x3FE63000034DB495UL, 0x3C8DBFEA48005D41UL,
        0x3FE650000D94D478UL, 0x3C8E7FA786D6A5B7UL,
        0x3FE67000074E6FADUL, 0x3C61FCEA6B54254CUL,
        0x3FE68FFFFEDF0FAEUL, 0xBC7C7E274C590EFDUL,
        0x3FE6B0000763C5BCUL, 0xBC8AC16848DCDA01UL,
        0x3FE6D0001E5CC1F6UL, 0x3C833F1C9D499311UL,
        0x3FE6EFFFEB05F63EUL, 0xBC7E80041AE22D53UL,
        0x3FE710000E869780UL, 0x3C7BFF6671097952UL,
        0x3FE72FFFFC67E912UL, 0x3C8C00E226BD8724UL,
        0x3FE74FFFDF81116AUL, 0xBC6E02916EF101D2UL,
        0x3FE770000F679C90UL, 0xBC67FC71CD549C74UL,
        0x3FE78FFFFA7EC835UL, 0x3C81BEC19EF50483UL,
        0x3FE7AFFFFE20C2E6UL, 0xBC707E1729CC6465UL,
        0x3FE7CFFFED3FC900UL, 0xBC808072087B8B1CUL,
        0x3FE7EFFFE9261A76UL, 0x3C8DC0286D9DF9AEUL,
        0x3FE81000049CA3E8UL, 0x3C897FD251E54C33UL,
        0x3FE8300017932C8FUL, 0xBC8AFEE9B630F381UL,
        0x3FE850000633739CUL, 0x3C89BFBF6B6535BCUL,
        0x3FE87000204289C6UL, 0xBC8BBF65F3117B75UL,
        0x3FE88FFFEBF57904UL, 0xBC89006EA23DCB57UL,
        0x3FE8B00022BC04DFUL, 0xBC7D00DF38E04B0AUL,
        0x3FE8CFFFE50C1B8AUL, 0xBC88007146FF9F05UL,
        0x3FE8EFFFFC918E43UL, 0x3C83817BD07A7038UL,
        0x3FE910001EFA5FC7UL, 0x3C893E9176DFB403UL,
        0x3FE9300013467BB9UL, 0x3C7F804E4B980276UL,
        0x3FE94FFFE6EE076FUL, 0xBC8F7EF0D9FF622EUL,
        0x3FE96FFFDE3C12D1UL, 0xBC7082AA962638BAUL,
        0x3FE98FFFF4458A0DUL, 0xBC87801B9164A8EFUL,
        0x3FE9AFFFDD982E3EUL, 0xBC8740E08A5A9337UL,
        0x3FE9CFFFED49FB66UL, 0x3C3FCE08C19BE000UL,
        0x3FE9F00020F19C51UL, 0xBC8A3FAA27885B0AUL,
        0x3FEA10001145B006UL, 0x3C74FF489958DA56UL,
        0x3FEA300007BBF6FAUL, 0x3C8CBEAB8A2B6D18UL,
        0x3FEA500010971D79UL, 0x3C88FECADD787930UL,
        0x3FEA70001DF52E48UL, 0xBC8F41763DD8ABDBUL,
        0x3FEA90001C593352UL, 0xBC8EBF0284C27612UL,
        0x3FEAB0002A4F3E4BUL, 0xBC69FD043CFF3F5FUL,
        0x3FEACFFFD7AE1ED1UL, 0xBC823EE7129070B4UL,
        0x3FEAEFFFEE510478UL, 0x3C6A063EE00EDEA3UL,
        0x3FEB0FFFDB650D5BUL, 0x3C5A06C8381F0AB9UL,
        0x3FEB2FFFFEAACA57UL, 0xBC79011E74233C1DUL,
        0x3FEB4FFFD995BADCUL, 0xBC79FF1068862A9FUL,
        0x3FEB7000249E659CUL, 0x3C8AFF45D0864F3EUL,
        0x3FEB8FFFF9871640UL, 0x3C7CFE7796C2C3F9UL,
        0x3FEBAFFFD204CB4FUL, 0xBC63FF27EEF22BC4UL,
        0x3FEBCFFFD2415C45UL, 0xBC6CFFB7EE3BEA21UL,
        0x3FEBEFFFF86309DFUL, 0xBC814103972E0B5CUL,
        0x3FEC0FFFE1B57653UL, 0x3C8BC16494B76A19UL,
        0x3FEC2FFFF1FA57E3UL, 0xBC64FEEF8D30C6EDUL,
        0x3FEC4FFFDCBFE424UL, 0xBC843F68BCEC4775UL,
        0x3FEC6FFFED54B9F7UL, 0x3C847EA3F053E0ECUL,
        0x3FEC8FFFEB998FD5UL, 0x3C7383068DF992F1UL,
        0x3FECB0002125219AUL, 0xBC68FD8E64180E04UL,
        0x3FECCFFFDD94469CUL, 0x3C8E7EBE1CC7EA72UL,
        0x3FECEFFFEAFDC476UL, 0x3C8EBE39AD9F88FEUL,
        0x3FED1000169AF82BUL, 0x3C757D91A8B95A71UL,
        0x3FED30000D0FF71DUL, 0x3C89C1906970C7DAUL,
        0x3FED4FFFEA790FC4UL, 0xBC580E37C558FE0CUL,
        0x3FED70002EDC87E5UL, 0xBC7F80D64DC10F44UL,
        0x3FED900021DC82AAUL, 0xBC747C8F94FD5C5CUL,
        0x3FEDAFFFD86B0283UL, 0x3C8C7F1DC521617EUL,
        0x3FEDD000296C4739UL, 0x3C88019EB2FFB153UL,
        0x3FEDEFFFE54490F5UL, 0x3C6E00D2C652CC89UL,
        0x3FEE0FFFCDABF694UL, 0xBC7F8340202D69D2UL,
        0x3FEE2FFFDB52C8DDUL, 0x3C7B00C1CA1B0864UL,
        0x3FEE4FFFF24216EFUL, 0x3C72FFA8B094AB51UL,
        0x3FEE6FFFE88A5E11UL, 0xBC57F673B1EFBE59UL,
        0x3FEE9000119EFF0DUL, 0xBC84808D5E0BC801UL,
        0x3FEEAFFFDFA51744UL, 0x3C780006D54320B5UL,
        0x3FEED0001A127FA1UL, 0xBC5002F860565C92UL,
        0x3FEEF00007BABCC4UL, 0xBC8540445D35E611UL,
        0x3FEF0FFFF57A8D02UL, 0xBC4FFB3139EF9105UL,
        0x3FEF30001EE58AC7UL, 0x3C8A81ACF2731155UL,
        0x3FEF4FFFF5823494UL, 0x3C8A3F41D4D7C743UL,
        0x3FEF6FFFFCA94C6BUL, 0xBC6202F41C987875UL,
        0x3FEF8FFFE1F9C441UL, 0x3C777DD1F477E74BUL,
        0x3FEFAFFFD2E0E37EUL, 0xBC6F01199A7CA331UL,
        0x3FEFD0001C77E49EUL, 0x3C7181EE4BCEACB1UL,
        0x3FEFEFFFF7E0C331UL, 0xBC6E05370170875AUL,
        0x3FF00FFFF465606EUL, 0xBC8A7EAD491C0ADAUL,
        0x3FF02FFFF3867A58UL, 0xBC977F69C3FCB2E0UL,
        0x3FF04FFFFDFC0D17UL, 0x3C97BFFE34CB945BUL,
        0x3FF0700003CD4D82UL, 0x3C820083C0E456CBUL,
        0x3FF08FFFF9F2CBE8UL, 0xBC6DFFDFBE37751AUL,
        0x3FF0B000010CDA65UL, 0xBC913F7FAEE626EBUL,
        0x3FF0D00001A4D338UL, 0x3C807DFA79489FF7UL,
        0x3FF0EFFFFADAFDFDUL, 0xBC77040570D66BC0UL,
        0x3FF110000BBAFD96UL, 0x3C8E80D4846D0B62UL,
        0x3FF12FFFFAE5F45DUL, 0x3C9DBFFA64FD36EFUL,
        0x3FF150000DD59AD9UL, 0x3C9A0077701250AEUL,
        0x3FF170000F21559AUL, 0x3C8DFDF9E2E3DEEEUL,
        0x3FF18FFFFC275426UL, 0x3C910030DC3B7273UL,
        0x3FF1B000123D3C59UL, 0x3C997F7980030188UL,
        0x3FF1CFFFF8299EB7UL, 0xBC65F932AB9F8C67UL,
        0x3FF1EFFFF48AD400UL, 0x3C937FBF9DA75BEBUL,
        0x3FF210000C8B86A4UL, 0x3C9F806B91FD5B22UL,
        0x3FF2300003854303UL, 0x3C93FFC2EB9FBF33UL,
        0x3FF24FFFFFBCF684UL, 0x3C7601E77E2E2E72UL,
        0x3FF26FFFF52921D9UL, 0x3C7FFCBB767F0C61UL,
        0x3FF2900014933A3CUL, 0xBC7202CA3C02412BUL,
        0x3FF2B00014556313UL, 0xBC92808233F21F02UL,
        0x3FF2CFFFEBFE523BUL, 0xBC88FF7E384FDCF2UL,
        0x3FF2F0000BB8AD96UL, 0xBC85FF51503041C5UL,
        0x3FF30FFFFB7AE2AFUL, 0xBC810071885E289DUL,
        0x3FF32FFFFEAC5F7FUL, 0xBC91FF5D3FB7B715UL,
        0x3FF350000CA66756UL, 0x3C957F82228B82BDUL,
        0x3FF3700011FBF721UL, 0x3C8000BAC40DD5CCUL,
        0x3FF38FFFF9592FB9UL, 0xBC943F9D2DB2A751UL,
        0x3FF3B00004DDD242UL, 0x3C857F6B707638E1UL,
        0x3FF3CFFFF5B2C957UL, 0x3C7A023A10BF1231UL,
        0x3FF3EFFFEAB0B418UL, 0x3C987F6D66B152B0UL,
        0x3FF410001532AFF4UL, 0x3C67F8375F198524UL,
        0x3FF4300017478B29UL, 0x3C8301E672DC5143UL,
        0x3FF44FFFE795B463UL, 0x3C89FF69B8B2895AUL,
        0x3FF46FFFE80475E0UL, 0xBC95C0B19BC2F254UL,
        0x3FF48FFFEF6FC1E7UL, 0x3C9B4009F23A2A72UL,
        0x3FF4AFFFE5BEA704UL, 0xBC94FFB7BF0D7D45UL,
        0x3FF4D000171027DEUL, 0xBC99C06471DC6A3DUL,
        0x3FF4F0000FF03EE2UL, 0x3C977F890B85531CUL,
        0x3FF5100012DC4BD1UL, 0x3C6004657166A436UL,
        0x3FF530001605277AUL, 0xBC96BFCECE233209UL,
        0x3FF54FFFECDB704CUL, 0xBC8902720505A1D7UL,
        0x3FF56FFFEF5F54A9UL, 0x3C9BBFE60EC96412UL,
        0x3FF5900017E61012UL, 0x3C887EC581AFEF90UL,
        0x3FF5B00003C93E92UL, 0xBC9F41080ABF0CC0UL,
        0x3FF5D0001D4919BCUL, 0xBC98812AFB254729UL,
        0x3FF5EFFFE7B87A89UL, 0xBC947EB780ED6904UL,
    ];
    // musl 1.2.4 src/math/__rem_pio2_large.c の ipio2（2/π を 24 ビットずつ・double で使う先頭 66 個）
    static readonly int[] Ipio2 = [
        0xA2F983, 0x6E4E44, 0x1529FC, 0x2757D1, 0xF534DD, 0xC0DB62,
        0x95993C, 0x439041, 0xFE5163, 0xABDEBB, 0xC561B7, 0x246E3A,
        0x424DD2, 0xE00649, 0x2EEA09, 0xD1921C, 0xFE1DEB, 0x1CB129,
        0xA73EE8, 0x8235F5, 0x2EBB44, 0x84E99C, 0x7026B4, 0x5F7E41,
        0x3991D6, 0x398353, 0x39F49C, 0x845F8B, 0xBDF928, 0x3B1FF8,
        0x97FFDE, 0x05980F, 0xEF2F11, 0x8B5A0A, 0x6D1F6D, 0x367ECF,
        0x27CB09, 0xB74F46, 0x3F669E, 0x5FEA2D, 0x7527BA, 0xC7EBE5,
        0xF17B3D, 0x0739F7, 0x8A5292, 0xEA6BFB, 0x5FB11F, 0x8D5D08,
        0x560330, 0x46FC7B, 0x6BABF0, 0xCFBC20, 0x9AF436, 0x1DA9E3,
        0x91615E, 0xE61B08, 0x659985, 0x5F14A0, 0x68408D, 0xFFD880,
        0x4D7327, 0x310606, 0x1556CA, 0x73A8C9, 0x60E27B, 0xC08C6B,
    ];
    static readonly double ExpC2 = B(ExpPolyBits[0]), ExpC3 = B(ExpPolyBits[1]), ExpC4 = B(ExpPolyBits[2]), ExpC5 = B(ExpPolyBits[3]);
    static readonly double[] PowA = BA(PowPolyBits), PowTab = BA(PowTabBits);
    static readonly double[] LogA = BA(LogPolyBits), LogB1 = BA(LogPoly1Bits), LogTab = BA(LogTabBits), LogTab2 = BA(LogTab2Bits);
}
