namespace PriceOfBread.SimCore;

// 下見の腕 arms4/lux の計器 lux_s（読むだけ・四半期×国×階級。挙げた国だけ。同じ階級の層が州に 2 つあった国は挙げていなくても出す）。
// お金の列は 3 か月×州の和（自国の通貨）＝3 で割ると月の額。pop…の列は州×月の数。助走の月は数えない。
public static partial class Instruments
{
    internal const string LuxHeaderText = "year\tquarter\tnation\tclassId\tclassName\tpopMonths\tearned\ttax\tport\timportBill\tneedPaid\tconstruction\tunfilled\tallot\tcutNegative\tunfilledZero\tluxOrderedPrev\tluxShortPrev\tsavingsStockSum\tpopXZero\tpopXZeroPort\tpopAllZero\tpopDup\tnonFinite\tluxZeroPrev";
    const int LuxCols = 20;
    sealed class LuxAcc { public readonly double[,] V = new double[NC, LuxCols]; public readonly string[] Name = new string[NC]; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, LuxAcc> LuxAccs = new();

    internal static void LuxPop(World w, Pop p, double e, double t, double h, double m, double b, double c, in LuxuryResidual.Basket k, double u, double before, bool dup)
    {
        if (w.WarmupFrozen || !Wants("lux_s")) return;
        var a = LuxAccs.GetValue(w, _ => new LuxAcc());
        int i = (uint)p.ClassId < (uint)NC ? p.ClassId : NC - 1;
        a.Name[i] ??= p.ClassName;
        double x = LuxuryResidual.Allot(before);
        void S(int col, double v) => a.V[i, col] += v;
        S(0, 1); S(1, e); S(2, t); S(3, h); S(4, m); S(5, b); S(6, c); S(7, u); S(8, x); S(9, before < 0 ? -before : 0); S(10, LuxuryResidual.AddUnfilled ? k.UnfilledZero : 0);
        S(11, k.Ordered); S(12, k.Short); S(13, p.Savings.Value);
        bool zero = p.Size > 0 && !(x > 0);
        S(14, zero ? 1 : 0); S(15, zero && h > 0 && before + h > 0 ? 1 : 0); S(16, p.Size > 0 && k.WZero > 0 && !(k.WSeen > 0) ? 1 : 0); S(17, dup ? 1 : 0);
        S(18, double.IsFinite(before) && double.IsFinite(k.W) ? 0 : 1); S(19, k.UnfilledZero);   // 19＝まったく届かなかった財の注文の見積もり（U を足さない腕でも書く＝届いた割合の分母へ足す）
    }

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
