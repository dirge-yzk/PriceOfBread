namespace PriceOfBread.SimCore;

// 下見の腕 arms6/debt3 の計器 lux_s（読むだけ・四半期×国×階級・挙げた国だけ）。腕 arms6/lux の同じ表と見出しをそろえた。書くのは billRepaid・billLeft だけ
// ＝清算の頭で実際に返した額と返し残し（3 か月×州の和・自国の通貨）。ほかの列は 0（割り当ての道が無い）。助走の月は数えない。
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

    /// <summary>清算の頭：借りのあった層が実際に返した額と、返した後に残った借り。</summary>
    internal static void LuxRepay(World w, Pop p, double back, double left) { if (!w.WarmupFrozen) MxRepay(p, back, left); if (LuxOf(w, p, out int i) is { } a) { a.V[i, 10] += back; a.V[i, 11] += left; } }

    static void LuxFold(Sink sk, ulong seed, World w, int q, bool picked)
    {
        if (!Wants("lux_s") || !LuxAccs.TryGetValue(w, out var a)) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        for (int i = 0; i < NC; i++)
        {
            if (!picked || !(a.V[i, 10] > 0 || a.V[i, 11] > 0)) continue;
            sk.Lux ??= Open("lux", seed);
            if (!sk.LuxHeader) { sk.Lux.WriteLine(LuxHeaderText); sk.LuxHeader = true; }
            var row = new string[LuxCols];
            for (int k = 0; k < LuxCols; k++) row[k] = F(a.V[i, k]);
            sk.Lux.WriteLine(I(w.Year) + "\t" + I(q) + "\t" + NameOf(w) + "\t" + I(i) + "\t" + (a.Name[i] ?? "") + "\t" + string.Join('\t', row));
        }
        System.Array.Clear(a.V);
    }
}
