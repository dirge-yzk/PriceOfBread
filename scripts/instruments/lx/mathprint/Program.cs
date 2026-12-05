// 数学の関数の指紋（lx 2026-12-04）：OS の数学ライブラリの違いで System.Math の結果の末尾のビットがずれるかを見る。
// 使い方：dotnet run -c Release -- <出力.txt> <16進.txt.gz>
//   出力.txt   ＝関数ごとに 入力のビット列の SHA-256・結果のビット列の SHA-256（各 1,000,000 個）
//   16進.txt.gz＝関数ごとに先頭 10,000 個の結果の 16 進（行＝関数名 TAB 番号 TAB 結果の 16 進）
// 入力：関数ごとに SplitMix64（種 12345）を作り直し、u = (x >> 11) * 2^-53 ∈ [0,1) から作る。
//   入力は OS の数学ライブラリを通さない（四則とビット操作だけ）＝両 OS で同じ入力になる（入力の SHA-256 で確かめる）。
//   Log・Log10 の「(1e-300,1e300] を対数で一様」：2 進の指数を一様の整数・仮数を [1,2) で一様に選び、範囲外は引き直す
//   （超越関数を使わずに作るため、オクターブの中は対数でなく線形で一様＝おおよその対数一様）。
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

const int N = 1_000_000;
const int NHex = 10_000;
const ulong Seed = 12345;

string outTxt = args.Length > 0 ? args[0] : "mathprint.txt";
string outHex = args.Length > 1 ? args[1] : "mathprint_hex.txt.gz";

var funcs = new (string Name, Func<Rng, double[]> In, Func<double[], double> F)[]
{
    ("Pow",   r => [10.0 * (1.0 - r.U()), -5.0 + 10.0 * r.U()], a => Math.Pow(a[0], a[1])),
    ("Exp",   r => [-50.0 + 100.0 * r.U()],                      a => Math.Exp(a[0])),
    ("Log",   r => [LogUniform(r)],                               a => Math.Log(a[0])),
    ("Log10", r => [LogUniform(r)],                               a => Math.Log10(a[0])),
    ("Sin",   r => [-1e4 + 2e4 * r.U()],                          a => Math.Sin(a[0])),
    ("Cos",   r => [-1e4 + 2e4 * r.U()],                          a => Math.Cos(a[0])),
    ("Atan2", r => [-1e3 + 2e3 * r.U(), -1e3 + 2e3 * r.U()],      a => Math.Atan2(a[0], a[1])),
    ("Acos",  r => [-1.0 + 2.0 * r.U()],                          a => Math.Acos(a[0])),
};

var sb = new StringBuilder();
sb.Append($"# mathprint：各関数 {N} 個・SplitMix64 種 {Seed}（関数ごとに作り直す）\n");
sb.Append($"# 機械：{System.Runtime.InteropServices.RuntimeInformation.OSDescription} / {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription} / {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}\n");
sb.Append("関数\t入力のSHA-256\t結果のSHA-256\n");

using var gzFile = File.Create(outHex);
using var gz = new GZipStream(gzFile, CompressionLevel.Optimal);
using var hexW = new StreamWriter(gz, new UTF8Encoding(false)) { NewLine = "\n" };

var b8 = new byte[8];
foreach (var (name, mkIn, f) in funcs)
{
    var rng = new Rng(Seed);
    using var hIn = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    using var hOut = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    for (int i = 0; i < N; i++)
    {
        var a = mkIn(rng);
        foreach (var x in a) { BitConverter.TryWriteBytes(b8, BitConverter.DoubleToInt64Bits(x)); hIn.AppendData(b8); }
        double y = f(a);
        long bits = BitConverter.DoubleToInt64Bits(y);
        BitConverter.TryWriteBytes(b8, bits); hOut.AppendData(b8);
        if (i < NHex) hexW.WriteLine($"{name}\t{i}\t{bits:x16}");
    }
    sb.Append($"{name}\t{Convert.ToHexStringLower(hIn.GetHashAndReset())}\t{Convert.ToHexStringLower(hOut.GetHashAndReset())}\n");
}

File.WriteAllText(outTxt, sb.ToString(), new UTF8Encoding(false));
Console.Write(sb.ToString());

static double LogUniform(Rng r)
{
    while (true)
    {
        // 2^-997 ≈ 7.5e-301 ・ 2^997 ≈ 1.3e300：この指数の幅から選び、(1e-300,1e300] の外は引き直す
        long e = -997 + (long)(r.Next() % 1995UL);          // [-997, 997]
        double m = 1.0 + r.U();                                // [1,2)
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
