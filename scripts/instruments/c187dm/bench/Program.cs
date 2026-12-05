// (1618) c187dm の小さな計測：DetMath と System.Math を同じ入力で比べる（記録だけ・門ではない）。
// 使い方：dotnet run -c Release --project scripts/instruments/c187dm/bench -- <mathprint_linux.txt> <mathprint_linux_hex.txt.gz> <出力.txt>
//   入力は lx の mathprint と同じ作り（SplitMix64 種 12345・関数ごとに作り直す・各 1,000,000 個）＝Linux の記録の指紋と照らせる。
// 出力の段：
//   [diff]  関数ごとに DetMath と Math のビットがずれた数・最大の ULP の差・ずれた最初の入力 3 つ（16 進）
//   [linux] DetMath の結果の SHA-256 と Linux の System.Math の SHA-256（mathprint_linux.txt）・先頭 10,000 個の 16 進の一致の数
//   [time]  1 回の呼びのナノ秒（Math・DetMath を交互に 5 回ずつ・中央値）と比
//   [const] 固定の入力の DetMath と Math の 16 進
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using PriceOfBread.SimCore;

const int N = 1_000_000;
const ulong Seed = 12345;
var sb = new StringBuilder();
void W(string s) { sb.Append(s).Append('\n'); Console.WriteLine(s); }

var funcs = new (string Name, Func<Rng, double[]> In, Func<double[], double> M, Func<double[], double> D)[]
{
    ("Pow",   r => [10.0 * (1.0 - r.U()), -5.0 + 10.0 * r.U()], a => Math.Pow(a[0], a[1]), a => DetMath.Pow(a[0], a[1])),
    ("Exp",   r => [-50.0 + 100.0 * r.U()],                      a => Math.Exp(a[0]),       a => DetMath.Exp(a[0])),
    ("Log",   r => [LogUniform(r)],                               a => Math.Log(a[0]),       a => DetMath.Log(a[0])),
    ("Log10", r => [LogUniform(r)],                               a => Math.Log10(a[0]),     a => DetMath.Log10(a[0])),
    ("Sin",   r => [-1e4 + 2e4 * r.U()],                          a => Math.Sin(a[0]),       a => DetMath.Sin(a[0])),
    ("Cos",   r => [-1e4 + 2e4 * r.U()],                          a => Math.Cos(a[0]),       a => DetMath.Cos(a[0])),
    ("Atan2", r => [-1e3 + 2e3 * r.U(), -1e3 + 2e3 * r.U()],      a => Math.Atan2(a[0], a[1]), a => DetMath.Atan2(a[0], a[1])),
    ("Acos",  r => [-1.0 + 2.0 * r.U()],                          a => Math.Acos(a[0]),      a => DetMath.Acos(a[0])),
};

var linux = new Dictionary<string, string>();
foreach (var ln in File.ReadAllLines(args[0]))
{
    var c = ln.Split('\t');
    if (c.Length == 3 && !ln.StartsWith('#') && c[0] != "関数") linux[c[0]] = c[2];
}
var linuxHex = new Dictionary<string, string[]>();
using (var gz = new GZipStream(File.OpenRead(args[1]), CompressionMode.Decompress))
using (var rd = new StreamReader(gz))
{
    string l;
    while ((l = rd.ReadLine()) != null)
    {
        var c = l.Split('\t');
        if (!linuxHex.TryGetValue(c[0], out var arr)) linuxHex[c[0]] = arr = new string[10_000];
        arr[int.Parse(c[1])] = c[2];
    }
}

W($"# (1618) c187dm bench：{RuntimeInfo()}");
W("[diff]\t関数\tずれた数\t割合\t最大ULP\tずれた最初の入力（16 進・引数,…→Math/DetMath）");
var inputs = new Dictionary<string, double[][]>();
var b8 = new byte[8];
var linuxLines = new List<string>();
foreach (var (name, mkIn, fm, fd) in funcs)
{
    var rng = new Rng(Seed);
    var ins = new double[N][];
    int nd = 0; long maxUlp = 0; var first = new List<string>(); int hexSame = 0;
    using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    var lh = linuxHex[name];
    for (int i = 0; i < N; i++)
    {
        var a = ins[i] = mkIn(rng);
        double ym = fm(a), yd = fd(a);
        long bm = BitConverter.DoubleToInt64Bits(ym), bd = BitConverter.DoubleToInt64Bits(yd);
        BitConverter.TryWriteBytes(b8, bd); h.AppendData(b8);
        if (i < 10_000 && $"{bd:x16}" == lh[i]) hexSame++;
        if (bm != bd)
        {
            nd++;
            long u = (double.IsFinite(ym) && double.IsFinite(yd)) ? Math.Abs(bm - bd) : long.MaxValue;
            if (u > maxUlp) maxUlp = u;
            if (first.Count < 3) first.Add(string.Join(",", a.Select(x => $"{BitConverter.DoubleToInt64Bits(x):x16}")) + $"→{bm:x16}/{bd:x16}");
        }
    }
    inputs[name] = ins;
    W($"[diff]\t{name}\t{nd}\t{(double)nd / N:F6}\t{maxUlp}\t{string.Join(" ", first)}");
    string hd = Convert.ToHexStringLower(h.GetHashAndReset());
    linuxLines.Add($"[linux]\t{name}\tDetMath(Windows)={hd}\tMath(Linux)={linux.GetValueOrDefault(name, "?")}\t同じ={(hd == linux.GetValueOrDefault(name) ? "はい" : "いいえ")}\t先頭1万の16進の一致={hexSame}");
}
foreach (var l in linuxLines) W(l);

W("[time]\t関数\tMath(ns)\tDetMath(ns)\t比(DetMath÷Math)\t（交互に 5 回ずつの中央値・1,000,000 回の呼び）");
foreach (var (name, _, fm, fd) in funcs)
{
    var ins = inputs[name];
    var tm = new List<double>(); var td = new List<double>();
    double sink = 0;
    for (int rep = 0; rep < 6; rep++)
    {
        var sw = Stopwatch.StartNew(); for (int i = 0; i < N; i++) sink += fm(ins[i]); sw.Stop();
        if (rep > 0) tm.Add(sw.Elapsed.TotalNanoseconds / N);
        sw.Restart(); for (int i = 0; i < N; i++) sink += fd(ins[i]); sw.Stop();
        if (rep > 0) td.Add(sw.Elapsed.TotalNanoseconds / N);
    }
    tm.Sort(); td.Sort();
    W($"[time]\t{name}\t{tm[2]:F2}\t{td[2]:F2}\t{td[2] / tm[2]:F3}\t(sink {(double.IsNaN(sink) ? 0 : 1)})");
}

W("[const]\t式\tDetMath\tMath");
void C(string what, double d, double m) => W($"[const]\t{what}\t{BitConverter.DoubleToInt64Bits(d):X16}\t{BitConverter.DoubleToInt64Bits(m):X16}");
C("Exp(1)", DetMath.Exp(1), Math.Exp(1));
C("Log(10)", DetMath.Log(10), Math.Log(10));
C("Log10(2)", DetMath.Log10(2), Math.Log10(2));
C("Sin(1)", DetMath.Sin(1), Math.Sin(1));
C("Cos(1)", DetMath.Cos(1), Math.Cos(1));
C("Atan2(1,1)", DetMath.Atan2(1, 1), Math.Atan2(1, 1));
C("Acos(0)", DetMath.Acos(0), Math.Acos(0));
C("Pow(1.5,2.5)", DetMath.Pow(1.5, 2.5), Math.Pow(1.5, 2.5));
C("Log(double.Epsilon)", DetMath.Log(double.Epsilon), Math.Log(double.Epsilon));

File.WriteAllText(args[2], sb.ToString(), new UTF8Encoding(false));
return;

static string RuntimeInfo() => $"{System.Runtime.InteropServices.RuntimeInformation.OSDescription} / {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription} / {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}";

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
