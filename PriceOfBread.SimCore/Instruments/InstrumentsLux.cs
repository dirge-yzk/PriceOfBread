namespace PriceOfBread.SimCore;

// 下見の腕 arms6/lux の計器 lux_s（読むだけ・四半期×国×階級。挙げた国だけ。同じ階級の層が州に 2 つあったか非有限が出た国は挙げていなくても出す）。
// お金の列は 3 か月×州の和（自国の通貨）＝3 で割ると月の額。pop…の列は州×月の数。助走の月は数えない。
//   割り当ての側（EconomyStep.ResidualLambda）：earned・tax・port・needPaid・construction（発注の見込み）・conGap（建てたいが予算で切られた額）・debtRead（月の頭の借り＝並べるだけ・割り当ては読まない。earned が手取り）・allot・cutNegative。
//   別の口：billRepaid・billLeft＝清算の頭で実際に返した額と返し残し（BilateralMarket）・portPaid＝港へ実際に払った額（MultiNationSim）・luxOrdered・luxPaid＝消費の周で実際に注文した額と払った額。
public static partial class Instruments
{
    internal const string LuxHeaderText = "year\tquarter\tnation\tclassId\tclassName\tpopMonths\tearned\ttax\tport\tneedPaid\tconstruction\tconGap\tdebtRead\tallot\tcutNegative\tbillRepaid\tbillLeft\tportPaid\tluxOrdered\tluxPaid\tsavingsStockSum\tpopXZero\tpopDup\tnonFinite";
    const int LuxCols = 19;
    sealed class LuxAcc { public readonly double[,] V = new double[NC, LuxCols]; public readonly string[] Name = new string[NC]; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, LuxAcc> LuxAccs = new();

    static LuxAcc? LuxOf(World w, Pop p, out int i)
    {
        i = (uint)p.ClassId < (uint)NC ? p.ClassId : NC - 1;
        if (w.WarmupFrozen || !Wants("lux_s")) return null;
        var a = LuxAccs.GetValue(w, _ => new LuxAcc()); a.Name[i] ??= p.ClassName;
        return a;
    }

    internal static void LuxPop(World w, Pop p, double e, double t, double h, double b, double c, double gap, double sumW, double before, bool dup)
    {
        if (LuxOf(w, p, out int i) is not { } a) return;
        double x = LuxuryResidual.Allot(before);
        void S(int col, double v) => a.V[i, col] += v;
        S(0, 1); S(1, e); S(2, t); S(3, h); S(4, b); S(5, c); S(6, gap); S(7, p.Debt.Value); S(8, x); S(9, before < 0 ? -before : 0); S(15, p.Savings.Value);
        S(16, p.Size > 0 && !(x > 0) ? 1 : 0); S(17, dup ? 1 : 0); S(18, double.IsFinite(before) && double.IsFinite(sumW) ? 0 : 1);
    }
    /// <summary>清算の頭：借りのあった層が実際に返した額と、返した後に残った借り。</summary>
    internal static void LuxRepay(World w, Pop p, double back, double left) { if (LuxOf(w, p, out int i) is { } a) { a.V[i, 10] += back; a.V[i, 11] += left; } }
    /// <summary>四半期の末に投資家が港へ実際に払った額。</summary>
    internal static void LuxPortPaid(World w, Pop p, double paid) { if (LuxOf(w, p, out int i) is { } a) a.V[i, 12] += paid; }
    /// <summary>贅沢の財と家事奉仕：層が注文した額（予算で切った後・買い値）と払った額。</summary>
    internal static void LuxOrder(World w, Pop p, double ordered, double paid) { if (LuxOf(w, p, out int i) is { } a) { a.V[i, 13] += ordered; a.V[i, 14] += paid; } }

    static void LuxFold(Sink sk, ulong seed, World w, int q, bool picked)
    {
        if (!Wants("lux_s") || !LuxAccs.TryGetValue(w, out var a)) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        for (int i = 0; i < NC; i++)
        {
            if (!(a.V[i, 0] > 0) || (!picked && !(a.V[i, 17] > 0) && !(a.V[i, 18] > 0))) continue;
            sk.Lux ??= Open("lux", seed);
            if (!sk.LuxHeader) { sk.Lux.WriteLine(LuxHeaderText); sk.LuxHeader = true; }
            var row = new string[LuxCols];
            for (int k = 0; k < LuxCols; k++) row[k] = F(a.V[i, k]);
            sk.Lux.WriteLine(I(w.Year) + "\t" + I(q) + "\t" + NameOf(w) + "\t" + I(i) + "\t" + (a.Name[i] ?? "") + "\t" + string.Join('\t', row));
        }
        System.Array.Clear(a.V);
    }
}
