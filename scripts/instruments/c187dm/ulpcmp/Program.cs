// c187dm（反証役の低 2）：Linux の System.Math の記録（lx の mathprint_linux_hex・関数ごとに先頭 10,000 個）と、
// 同じ入力（lx/mathprint と同じ SplitMix64 種 12345 の作り方）での DetMath（この機械）と Windows の System.Math の ULP の差を数える。
// 使い方：dotnet run -c Release -- <mathprint_linux_hex.txt.gz> <出力.txt>
using System.IO.Compression;
using System.Text;
using PriceOfBread.SimCore;

const int NHex = 10_000;
var lin = new Dictionary<string, long[]>();
using (var gz = new GZipStream(File.OpenRead(args[0]), CompressionMode.Decompress))
using (var rd = new StreamReader(gz))
{
    string l;
    while ((l = rd.ReadLine()) != null)
    {
        var p = l.Split('\t');
        if (!lin.TryGetValue(p[0], out var a)) lin[p[0]] = a = new long[NHex];
        a[int.Parse(p[1])] = Convert.ToInt64(p[2], 16);
    }
}
var funcs = new (string Name, Func<Rng, double[]> In, Func<double[], double> Det, Func<double[], double> Win)[]
{
    ("Pow",   r => [10.0 * (1.0 - r.U()), -5.0 + 10.0 * r.U()], a => DetMath.Pow(a[0], a[1]), a => Math.Pow(a[0], a[1])),
    ("Exp",   r => [-50.0 + 100.0 * r.U()],                      a => DetMath.Exp(a[0]), a => Math.Exp(a[0])),
    ("Log",   r => [LogUniform(r)],                               a => DetMath.Log(a[0]), a => Math.Log(a[0])),
    ("Log10", r => [LogUniform(r)],                               a => DetMath.Log10(a[0]), a => Math.Log10(a[0])),
    ("Sin",   r => [-1e4 + 2e4 * r.U()],                          a => DetMath.Sin(a[0]), a => Math.Sin(a[0])),
    ("Cos",   r => [-1e4 + 2e4 * r.U()],                          a => DetMath.Cos(a[0]), a => Math.Cos(a[0])),
    ("Atan2", r => [-1e3 + 2e3 * r.U(), -1e3 + 2e3 * r.U()],      a => DetMath.Atan2(a[0], a[1]), a => Math.Atan2(a[0], a[1])),
    ("Acos",  r => [-1.0 + 2.0 * r.U()],                          a => DetMath.Acos(a[0]), a => Math.Acos(a[0])),
};
var sb = new StringBuilder();
sb.Append($"# ulpcmp：関数ごとに先頭 {NHex} 個・機械 {System.Runtime.InteropServices.RuntimeInformation.OSDescription} / {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}\n");
sb.Append("関数\t個数\tDetMath対Linux_0ULP\t1ULP\t2ULP以上\t最大ULP\tWinMath対Linux_0ULP\t1ULP\t2ULP以上\t最大ULP\tDetMath対WinMath_0ULP\t1ULP\t2ULP以上\t最大ULP\n");
foreach (var (name, mkIn, det, win) in funcs)
{
    var rng = new Rng(12345);
    var L = lin[name];
    var c = new long[3, 4];
    for (int i = 0; i < NHex; i++)
    {
        var a = mkIn(rng);
        long d = BitConverter.DoubleToInt64Bits(det(a)), w = BitConverter.DoubleToInt64Bits(win(a)), x = L[i];
        Add(c, 0, Ulp(d, x)); Add(c, 1, Ulp(w, x)); Add(c, 2, Ulp(d, w));
    }
    sb.Append(name).Append('\t').Append(NHex);
    for (int k = 0; k < 3; k++) sb.Append($"\t{c[k, 0]}\t{c[k, 1]}\t{c[k, 2]}\t{c[k, 3]}");
    sb.Append('\n');
}
File.WriteAllText(args[1], sb.ToString(), new UTF8Encoding(false));
Console.Write(sb.ToString());

static long Ord(long b) => b < 0 ? long.MinValue - b : b;
static long Ulp(long a, long b) { long d = Ord(a) - Ord(b); return d < 0 ? -d : d; }
static void Add(long[,] c, int k, long u) { if (u == 0) c[k, 0]++; else if (u == 1) c[k, 1]++; else c[k, 2]++; if (u > c[k, 3]) c[k, 3] = u; }
static double LogUniform(Rng r)
{
    while (true)
    {
        long e = -997 + (long)(r.Next() % 1995UL);
        double m = 1.0 + r.U();
        double x = BitConverter.Int64BitsToDouble(((e + 1023) << 52) | (BitConverter.DoubleToInt64Bits(m) & 0x000F_FFFF_FFFF_FFFFL));
        if (x > 1e-300 && x <= 1e300) return x;
    }
}
sealed class Rng(ulong s)
{
    ulong _s = s;
    public ulong Next()
    {
        ulong z = _s += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
    public double U() => (Next() >> 11) * (1.0 / 9007199254740992.0);
}
