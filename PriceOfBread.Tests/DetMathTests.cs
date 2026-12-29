using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1618) c187dm（台帳 A053）：SimCore の数学の関数を OS に依らない DetMath（musl 1.2.4 から移植）へ。
/// G1・G2 番人（盤面＝SimCore のソースそのもの）：SimCore の .cs（DetMath.cs を除く）は System.Math の 8 関数（Pow・Exp・Log・Log10・Sin・Cos・Atan2・Acos）と
///   ToString("R") を使わない（OS の libm とランタイムの版で末尾のビットと桁の数が変わる＝Windows と Linux の世界が割れる）。
/// G3 DetMath.cs は OS の数学の関数を呼ばない（四則・Sqrt・Abs・Floor・BitConverter だけ）。
/// G4 格子の入力で DetMath と System.Math の差は 1 ULP 以内。G5 端の値は .NET の約束どおり（期待は字で書く）。
/// G6 固定の入力の 16 進：(i) 正しく丸めた値が数学の定数で分かる物・(ii) Windows の Math と DetMath がずれる入力（DetMath が Math を呼ぶ形を Windows で赤にする）。
/// ⚠突然変異（measurements/m1618_20261204/mutation.txt）：1 か所を Math.Pow・System.Math.Sin へ戻す＝G1 赤・"G17" を "R" へ戻す＝G2 赤・DetMath.Pow が Math.Pow を呼ぶ＝G3・G6 赤・
///   Exp の定数を変える＝G4・G6 赤・Atan2 の x&lt;0 の符号を逆にする＝G4・G5 赤・Log の負の枝を Log(|x|) にする＝G5 赤。</summary>
public class DetMathTests
{
    private static string SimCoreDir([CallerFilePath] string self = "")
        => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(self))!, "PriceOfBread.SimCore");

    private static List<string> SimCoreFiles()
    {
        string root = SimCoreDir();
        string sep = Path.DirectorySeparatorChar.ToString();
        return Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(sep + "obj" + sep) && !f.Contains(sep + "bin" + sep))
            .OrderBy(f => f, StringComparer.Ordinal).ToList();
    }

    // 反証役の中：8 関数の外（Tan・Tanh・Cbrt ほか）・double.<関数>( の総称・MathF.・using static System.Math も拾う（Sqrt・Abs・Floor・FusedMultiplyAdd・ScaleB など正しく丸める物は除く）
    private const string OsMathNames = "Pow|Exp|Exp2|Exp10|ExpM1|Exp2M1|Exp10M1|Log10|Log2|Log|LogP1|Log2P1|Log10P1|Sin|Cos|Tan|Sinh|Cosh|Tanh|Asinh|Acosh|Atanh|SinCos|Atan2|Atan|Acos|Asin|Cbrt|Hypot|RootN|SinPi|CosPi|TanPi|AsinPi|AcosPi|AtanPi|Atan2Pi|SinCosPi";
    private static readonly Regex OsMath = new(@"(?<![\w.])((System\.)?Math|double|Double)\.(" + OsMathNames + @")\s*\(|\bMathF\.|using\s+static\s+System\.Math\s*;");
    private static readonly Regex DetCall = new(@"\bDetMath\.(Pow|Exp|Log10|Log|Sin|Cos|Atan2|Acos)\s*\(");
    private static readonly Regex RFormat = new(@"ToString\(\s*""[Rr]""");

    private static List<string> Hits(Regex rx, bool skipDetMath, out int files, out int detCalls)
    {
        var hits = new List<string>(); files = 0; detCalls = 0;
        foreach (var f in SimCoreFiles())
        {
            if (skipDetMath && Path.GetFileName(f) == "DetMath.cs") continue;
            files++;
            var lines = File.ReadAllLines(f);
            for (int i = 0; i < lines.Length; i++)
            {
                if (rx.IsMatch(lines[i])) hits.Add($"{Path.GetFileName(f)}:{i + 1}");
                detCalls += DetCall.Matches(lines[i]).Count;
            }
        }
        return hits;
    }

    [Fact]
    public void G1_SimCoreはOSの数学の関数を呼ばない()
    {
        var hits = Hits(OsMath, skipDetMath: true, out int files, out int det);
        Assert.True(files >= 150, $"走査したファイル {files}（150 以上のはず）");
        Assert.True(det >= 139, $"DetMath の呼び {det}（置き換えた 148 から (1668) c199rp が DetMath.Pow を 1 本・(1899) c264cx が計器の幾何平均の Log・Exp と CrossSubstitution の Pow を 3 本消し、役務の値段の線が値段の帯の Log・Pow・Exp を消した 139 以上のはず）");
        Assert.True(hits.Count == 0, $"OS の数学の関数の呼びが {hits.Count} 件（DetMath へ）：{string.Join(" ", hits.Take(20))}");
    }

    [Fact]
    public void G2_SimCoreは往復の書式Rを使わない()
    {
        var hits = Hits(RFormat, skipDetMath: false, out int files, out _);
        Assert.True(files >= 150, $"走査したファイル {files}（150 以上のはず）");
        Assert.True(hits.Count == 0, $"ToString(\"R\") が {hits.Count} 件（\"G17\" へ）：{string.Join(" ", hits.Take(20))}");
    }

    [Fact]
    public void G3_DetMathはOSの数学の関数を呼ばない()
    {
        string p = Path.Combine(SimCoreDir(), "DetMath.cs");
        var src = File.ReadAllLines(p);
        Assert.True(src.Length > 1000, $"DetMath.cs の行 {src.Length}");
        var bad = new Regex(@"(?<![\w.])(System\.)?Math\.(Pow|Exp|Exp2|Log10|Log2|Log|Sin|Cos|Tan|Sinh|Cosh|Tanh|Atan2|Atan|Acos|Asin|Cbrt|FusedMultiplyAdd|ScaleB|ILogB)\s*\(|\bMathF\.");
        var hits = src.Select((l, i) => (l, i)).Where(t => bad.IsMatch(t.l)).Select(t => $":{t.i + 1}").ToList();
        Assert.True(hits.Count == 0, $"DetMath.cs が OS の数学の関数を呼ぶ：{string.Join(" ", hits)}");
        Assert.Contains(src, l => l.Contains("public static double Pow(double x, double y)"));
    }

    // ---- G4 格子：SplitMix64（試験の中の固定の種）で四則とビットだけから入力を作る
    private sealed class Rng(ulong s)
    {
        private ulong _s = s;
        public ulong Next()
        {
            ulong z = _s += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
        public double U() => (Next() >> 11) * (1.0 / 9007199254740992.0);
        public double In(double lo, double hi) => lo + (hi - lo) * U();
        public double LogUniform(int emin, int emax)
        {
            long e = emin + (long)(Next() % (ulong)(emax - emin + 1));
            double m = 1.0 + U();
            return BitConverter.Int64BitsToDouble(((e + 1023) << 52) | (BitConverter.DoubleToInt64Bits(m) & 0x000F_FFFF_FFFF_FFFFL));
        }
    }

    /// <summary>順序づけた整数の差（符号をまたいでも単調）＝ULP の数。</summary>
    private static long Ulps(double a, double b)
    {
        static long Ord(double x) { long i = BitConverter.DoubleToInt64Bits(x); return i < 0 ? long.MinValue - i : i; }
        return Math.Abs(Ord(a) - Ord(b));
    }

    private static void Grid(string name, int n, ulong seed, Func<Rng, (double, double)> mk, Func<double, double, double> os, Func<double, double, double> det, ref int checkedCount, List<string> bad)
    {
        var r = new Rng(seed);
        for (int i = 0; i < n; i++)
        {
            var (x, y) = mk(r);
            double m = os(x, y), d = det(x, y);
            checkedCount++;
            if (double.IsNaN(m) || double.IsNaN(d)) { if (double.IsNaN(m) != double.IsNaN(d)) bad.Add($"{name}({x:G17},{y:G17}) NaN の食い違い {m:G17}/{d:G17}"); continue; }
            if (double.IsInfinity(m) || double.IsInfinity(d)) { if (m != d) bad.Add($"{name}({x:G17},{y:G17}) ∞ の食い違い {m:G17}/{d:G17}"); continue; }
            if (Ulps(m, d) > 1) bad.Add($"{name}({x:G17},{y:G17}) {Ulps(m, d)} ULP {m:G17}/{d:G17}");
        }
    }

    [Fact]
    public void G4_格子の入力でSystemMathと1ULP以内()
    {
        int n = 0; var bad = new List<string>();
        Grid("Pow", 4000, 1, r => (10.0 * (1.0 - r.U()), r.In(-5, 5)), Math.Pow, DetMath.Pow, ref n, bad);
        Grid("Pow", 2000, 2, r => (r.In(0.9, 1.1), r.In(-1000, 1000)), Math.Pow, DetMath.Pow, ref n, bad);
        Grid("Pow", 2000, 3, r => (r.LogUniform(-60, 60), r.In(-8, 8)), Math.Pow, DetMath.Pow, ref n, bad);
        Grid("Pow", 1000, 4, r => (-r.In(0.1, 10), Math.Floor(r.In(-20, 20))), Math.Pow, DetMath.Pow, ref n, bad);
        Grid("Exp", 4000, 5, r => (r.In(-50, 50), 0), (x, _) => Math.Exp(x), (x, _) => DetMath.Exp(x), ref n, bad);
        Grid("Exp", 2000, 6, r => (r.In(-745, 709.7), 0), (x, _) => Math.Exp(x), (x, _) => DetMath.Exp(x), ref n, bad);
        Grid("Exp", 1000, 7, r => (r.In(-1e-6, 1e-6), 0), (x, _) => Math.Exp(x), (x, _) => DetMath.Exp(x), ref n, bad);
        Grid("Log", 4000, 8, r => (r.LogUniform(-997, 997), 0), (x, _) => Math.Log(x), (x, _) => DetMath.Log(x), ref n, bad);
        Grid("Log", 2000, 9, r => (r.In(0.5, 2.0), 0), (x, _) => Math.Log(x), (x, _) => DetMath.Log(x), ref n, bad);
        Grid("Log10", 4000, 10, r => (r.LogUniform(-997, 997), 0), (x, _) => Math.Log10(x), (x, _) => DetMath.Log10(x), ref n, bad);
        Grid("Sin", 4000, 11, r => (r.In(-1e4, 1e4), 0), (x, _) => Math.Sin(x), (x, _) => DetMath.Sin(x), ref n, bad);
        Grid("Sin", 2000, 12, r => (r.In(-4, 4), 0), (x, _) => Math.Sin(x), (x, _) => DetMath.Sin(x), ref n, bad);
        Grid("Sin", 1000, 13, r => (r.In(-1e12, 1e12), 0), (x, _) => Math.Sin(x), (x, _) => DetMath.Sin(x), ref n, bad);
        Grid("Cos", 4000, 14, r => (r.In(-1e4, 1e4), 0), (x, _) => Math.Cos(x), (x, _) => DetMath.Cos(x), ref n, bad);
        Grid("Cos", 2000, 15, r => (r.In(-4, 4), 0), (x, _) => Math.Cos(x), (x, _) => DetMath.Cos(x), ref n, bad);
        Grid("Atan2", 4000, 16, r => (r.In(-1e3, 1e3), r.In(-1e3, 1e3)), Math.Atan2, DetMath.Atan2, ref n, bad);
        Grid("Atan2", 2000, 17, r => (r.In(-1, 1) * r.LogUniform(-30, 30), r.In(-1, 1) * r.LogUniform(-30, 30)), Math.Atan2, DetMath.Atan2, ref n, bad);
        Grid("Acos", 4000, 18, r => (r.In(-1, 1), 0), (x, _) => Math.Acos(x), (x, _) => DetMath.Acos(x), ref n, bad);
        Grid("Acos", 1000, 19, r => (1.0 - r.LogUniform(-50, -2), 0), (x, _) => Math.Acos(x), (x, _) => DetMath.Acos(x), ref n, bad);
        Assert.True(n >= 50_000, $"比べた入力 {n}");
        Assert.True(bad.Count == 0, $"1 ULP を超えた・型が食い違った入力 {bad.Count} 件：{string.Join(" ／ ", bad.Take(10))}");
    }

    // ---- G5 端の値（期待は字で書く＝System.Math から作らない）
    private static void Same(double expect, double got, string what)
        => Assert.True(BitConverter.DoubleToInt64Bits(expect) == BitConverter.DoubleToInt64Bits(got) || (double.IsNaN(expect) && double.IsNaN(got)),
            $"{what}：期待 {expect:G17}（{BitConverter.DoubleToInt64Bits(expect):X16}）・DetMath {got:G17}（{BitConverter.DoubleToInt64Bits(got):X16}）");

    private const double Nan = double.NaN, Inf = double.PositiveInfinity, NInf = double.NegativeInfinity, Pz = 0.0;
    private static readonly double Nz = BitConverter.Int64BitsToDouble(unchecked((long)0x8000000000000000UL));
    private static readonly double Pi = BitConverter.Int64BitsToDouble(0x400921FB54442D18L);
    private static readonly double PiHalf = BitConverter.Int64BitsToDouble(0x3FF921FB54442D18L);
    private static readonly double PiQuarter = BitConverter.Int64BitsToDouble(0x3FE921FB54442D18L);
    private static readonly double Pi3Quarter = BitConverter.Int64BitsToDouble(0x4002D97C7F3321D2L);
    private const double Sub = double.Epsilon;   // 最小の非正規数 2^-1074

    [Fact]
    public void G5_Powの端の値()
    {
        Same(1, DetMath.Pow(Nan, 0), "Pow(NaN,0)"); Same(1, DetMath.Pow(Nan, Nz), "Pow(NaN,-0)"); Same(1, DetMath.Pow(-3.5, 0), "Pow(-3.5,0)");
        Same(1, DetMath.Pow(1, Nan), "Pow(1,NaN)"); Same(1, DetMath.Pow(1, Inf), "Pow(1,∞)"); Same(1, DetMath.Pow(-1, Inf), "Pow(-1,∞)"); Same(1, DetMath.Pow(-1, NInf), "Pow(-1,-∞)");
        Same(Nan, DetMath.Pow(Nan, 1), "Pow(NaN,1)"); Same(Nan, DetMath.Pow(2, Nan), "Pow(2,NaN)");
        Same(-8, DetMath.Pow(-2, 3), "Pow(-2,3)"); Same(4, DetMath.Pow(-2, 2), "Pow(-2,2)"); Same(-0.5, DetMath.Pow(-2, -1), "Pow(-2,-1)");
        Same(Nan, DetMath.Pow(-8, 1.0 / 3.0), "Pow(-8,1/3)"); Same(Nan, DetMath.Pow(-2, 0.5), "Pow(-2,0.5)");
        Same(Inf, DetMath.Pow(Pz, -1), "Pow(+0,-1)"); Same(NInf, DetMath.Pow(Nz, -1), "Pow(-0,-1)"); Same(Inf, DetMath.Pow(Pz, -2), "Pow(+0,-2)"); Same(Inf, DetMath.Pow(Nz, -2), "Pow(-0,-2)");
        Same(Pz, DetMath.Pow(Pz, 3), "Pow(+0,3)"); Same(Nz, DetMath.Pow(Nz, 3), "Pow(-0,3)"); Same(Pz, DetMath.Pow(Nz, 2), "Pow(-0,2)"); Same(Pz, DetMath.Pow(Pz, 0.5), "Pow(+0,0.5)");
        Same(Pz, DetMath.Pow(Inf, -1), "Pow(∞,-1)"); Same(Inf, DetMath.Pow(Inf, 0.5), "Pow(∞,0.5)"); Same(NInf, DetMath.Pow(NInf, 3), "Pow(-∞,3)"); Same(Nz, DetMath.Pow(NInf, -3), "Pow(-∞,-3)"); Same(Inf, DetMath.Pow(NInf, 2), "Pow(-∞,2)");
        Same(Pz, DetMath.Pow(0.5, Inf), "Pow(0.5,∞)"); Same(Inf, DetMath.Pow(2, Inf), "Pow(2,∞)"); Same(Pz, DetMath.Pow(2, NInf), "Pow(2,-∞)"); Same(Inf, DetMath.Pow(0.5, NInf), "Pow(0.5,-∞)");
        Same(Inf, DetMath.Pow(2, 1024), "Pow(2,1024)"); Same(Sub, DetMath.Pow(2, -1074), "Pow(2,-1074)"); Same(Pz, DetMath.Pow(2, -1076), "Pow(2,-1076)");
        Same(1024, DetMath.Pow(2, 10), "Pow(2,10)"); Same(0.25, DetMath.Pow(0.5, 2), "Pow(0.5,2)"); Same(3, DetMath.Pow(9, 0.5), "Pow(9,0.5)"); Same(7, DetMath.Pow(7, 1), "Pow(7,1)");
    }

    [Fact]
    public void G5_ExpとLogとLog10の端の値()
    {
        Same(1, DetMath.Exp(Pz), "Exp(+0)"); Same(1, DetMath.Exp(Nz), "Exp(-0)"); Same(Pz, DetMath.Exp(NInf), "Exp(-∞)"); Same(Inf, DetMath.Exp(Inf), "Exp(∞)"); Same(Nan, DetMath.Exp(Nan), "Exp(NaN)");
        Same(Inf, DetMath.Exp(710), "Exp(710)"); Same(Pz, DetMath.Exp(-746), "Exp(-746)"); Same(1, DetMath.Exp(Sub), "Exp(非正規数)");
        Same(NInf, DetMath.Log(Pz), "Log(+0)"); Same(NInf, DetMath.Log(Nz), "Log(-0)"); Same(Nan, DetMath.Log(-1), "Log(-1)"); Same(Nan, DetMath.Log(NInf), "Log(-∞)"); Same(Nan, DetMath.Log(-Sub), "Log(-非正規数)");
        Same(Pz, DetMath.Log(1), "Log(1)"); Same(Inf, DetMath.Log(Inf), "Log(∞)"); Same(Nan, DetMath.Log(Nan), "Log(NaN)");
        Same(BitConverter.Int64BitsToDouble(unchecked((long)0xC0874385446D71C3UL)), DetMath.Log(Sub), "Log(2^-1074)＝-1074·ln2");
        Same(NInf, DetMath.Log10(Pz), "Log10(+0)"); Same(NInf, DetMath.Log10(Nz), "Log10(-0)"); Same(Nan, DetMath.Log10(-1), "Log10(-1)");
        Same(Pz, DetMath.Log10(1), "Log10(1)"); Same(Inf, DetMath.Log10(Inf), "Log10(∞)"); Same(Nan, DetMath.Log10(Nan), "Log10(NaN)");
    }

    [Fact]
    public void G5_三角とAtan2とAcosの端の値()
    {
        Same(Pz, DetMath.Sin(Pz), "Sin(+0)"); Same(Nz, DetMath.Sin(Nz), "Sin(-0)"); Same(Sub, DetMath.Sin(Sub), "Sin(非正規数)"); Same(-Sub, DetMath.Sin(-Sub), "Sin(-非正規数)");
        Same(Nan, DetMath.Sin(Inf), "Sin(∞)"); Same(Nan, DetMath.Sin(NInf), "Sin(-∞)"); Same(Nan, DetMath.Sin(Nan), "Sin(NaN)");
        Same(1, DetMath.Cos(Pz), "Cos(+0)"); Same(1, DetMath.Cos(Nz), "Cos(-0)"); Same(1, DetMath.Cos(Sub), "Cos(非正規数)");
        Same(Nan, DetMath.Cos(Inf), "Cos(∞)"); Same(Nan, DetMath.Cos(NInf), "Cos(-∞)"); Same(Nan, DetMath.Cos(Nan), "Cos(NaN)");
        Same(PiQuarter, DetMath.Atan2(1, 1), "Atan2(1,1)"); Same(Pi3Quarter, DetMath.Atan2(1, -1), "Atan2(1,-1)");
        Same(-Pi3Quarter, DetMath.Atan2(-1, -1), "Atan2(-1,-1)"); Same(-PiQuarter, DetMath.Atan2(-1, 1), "Atan2(-1,1)");
        Same(Pz, DetMath.Atan2(Pz, Pz), "Atan2(+0,+0)"); Same(Nz, DetMath.Atan2(Nz, Pz), "Atan2(-0,+0)");
        Same(Pi, DetMath.Atan2(Pz, Nz), "Atan2(+0,-0)"); Same(-Pi, DetMath.Atan2(Nz, Nz), "Atan2(-0,-0)");
        Same(Pi, DetMath.Atan2(Pz, -1), "Atan2(+0,-1)"); Same(-Pi, DetMath.Atan2(Nz, -1), "Atan2(-0,-1)");
        Same(Pz, DetMath.Atan2(Pz, 1), "Atan2(+0,1)"); Same(Nz, DetMath.Atan2(Nz, 1), "Atan2(-0,1)");
        Same(PiHalf, DetMath.Atan2(1, Pz), "Atan2(1,+0)"); Same(-PiHalf, DetMath.Atan2(-1, Nz), "Atan2(-1,-0)");
        Same(PiQuarter, DetMath.Atan2(Inf, Inf), "Atan2(∞,∞)"); Same(Pi3Quarter, DetMath.Atan2(Inf, NInf), "Atan2(∞,-∞)");
        Same(-Pi3Quarter, DetMath.Atan2(NInf, NInf), "Atan2(-∞,-∞)"); Same(-PiQuarter, DetMath.Atan2(NInf, Inf), "Atan2(-∞,∞)");
        Same(Pz, DetMath.Atan2(1, Inf), "Atan2(1,∞)"); Same(Pi, DetMath.Atan2(1, NInf), "Atan2(1,-∞)"); Same(PiHalf, DetMath.Atan2(Inf, 1), "Atan2(∞,1)");
        Same(Nan, DetMath.Atan2(Nan, 1), "Atan2(NaN,1)"); Same(Nan, DetMath.Atan2(1, Nan), "Atan2(1,NaN)");
        Same(Pz, DetMath.Acos(1), "Acos(1)"); Same(Pi, DetMath.Acos(-1), "Acos(-1)"); Same(PiHalf, DetMath.Acos(Pz), "Acos(+0)"); Same(PiHalf, DetMath.Acos(Nz), "Acos(-0)");
        Same(Nan, DetMath.Acos(BitConverter.Int64BitsToDouble(0x3FF0000000000001L)), "Acos(1 の次)"); Same(Nan, DetMath.Acos(-1.5), "Acos(-1.5)");
        Same(Nan, DetMath.Acos(Inf), "Acos(∞)"); Same(Nan, DetMath.Acos(Nan), "Acos(NaN)");
    }

    // ---- G7 指紋：関数ごとに 2 万個の入力（試験の中の SplitMix64）の DetMath の結果のビット列の SHA-256＝1 ビットの変化も赤（G4 の 1 ULP の幅で見えない誤りを拾う）。
    //   値は Windows（.NET 10.0.5）で取った。DetMath は四則とビットだけ＝OS とランタイムで同じはず（作者のセッションが合流の後に Linux で照らす）。
    private static string Fingerprint(int n, ulong seed, Func<Rng, double> f)
    {
        var r = new Rng(seed);
        using var h = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        var b8 = new byte[8];
        for (int i = 0; i < n; i++) { BitConverter.TryWriteBytes(b8, BitConverter.DoubleToInt64Bits(f(r))); h.AppendData(b8); }
        return Convert.ToHexStringLower(h.GetHashAndReset());
    }

    [Fact]
    public void G7_関数ごとの指紋()
    {
        const int n = 20_000;
        var got = new (string Name, string Expect, string Got)[]
        {
            ("Pow",   "3b27fdf27aa01c504d93b6f900478ecc6d4b58888b6bf17028a632234544225c", Fingerprint(n, 101, r => DetMath.Pow(10.0 * (1.0 - r.U()), r.In(-5, 5)))),
            ("Exp",   "fa584f16db77b46afa2788a9e872571eacec9e039f8e1a5346265724a6bfcec4", Fingerprint(n, 102, r => DetMath.Exp(r.In(-745, 709.7)))),
            ("Log",   "983eb80068d83cf5f9bf79a4ebc2b0498cdea4f51761005f47ac3a3faaa15626", Fingerprint(n, 103, r => DetMath.Log(r.LogUniform(-997, 997)))),
            ("Log10", "99dccb2759a0322307440aa8b32ec1a8f16b0d92da70a150e77ed3b38383903f", Fingerprint(n, 104, r => DetMath.Log10(r.LogUniform(-997, 997)))),
            ("Sin",   "dec791f318642c780289f1f3180bec341b67ae85461f50a85cb54bd0085d2b8d", Fingerprint(n, 105, r => DetMath.Sin(r.In(-1e4, 1e4)))),
            ("Cos",   "bdc3b7c33c9dcf9b6b101ed5fa7080d3886c2d2d49159390b1663114d1485a3e", Fingerprint(n, 106, r => DetMath.Cos(r.In(-1e4, 1e4)))),
            ("Atan2", "2972ab84281908fc5a4ccb59a8ffa01305f0a97b1a79818c6e43a004697b5674", Fingerprint(n, 107, r => DetMath.Atan2(r.In(-1e3, 1e3), r.In(-1e3, 1e3)))),
            ("Acos",  "e5eebec2b90254cdbee88e8ed463e7f5bf5236ec2b79847e8516916c3189b290", Fingerprint(n, 108, r => DetMath.Acos(r.In(-1, 1)))),
        };
        var bad = got.Where(g => g.Expect != g.Got).Select(g => $"{g.Name}={g.Got}").ToList();
        Assert.True(bad.Count == 0, $"指紋が違う {bad.Count} 関数：{string.Join(" ", bad)}");
    }

    // ---- G6 固定の入力の 16 進（Windows・.NET 10.0.5 の DetMath の値＝作者のセッションが合流の後に Linux で照らす）
    private static double H(ulong u) => BitConverter.UInt64BitsToDouble(u);
    private static void Hex(ulong expect, double got, string what)
        => Assert.True(BitConverter.DoubleToUInt64Bits(got) == expect, $"{what}：期待 {expect:X16}・DetMath {BitConverter.DoubleToUInt64Bits(got):X16}");

    [Fact]
    public void G6_固定の入力の16進()
    {
        // (i) 正しく丸めた値が数学の定数で分かる物（e・ln10・log10(2)・sin1・cos1・π/4・π/2）
        Hex(0x4005BF0A8B145769UL, DetMath.Exp(1), "Exp(1)＝e");
        Hex(0x40026BB1BBB55516UL, DetMath.Log(10), "Log(10)＝ln10");
        Hex(0x3FD34413509F79FFUL, DetMath.Log10(2), "Log10(2)");
        Hex(0x3FEAED548F090CEEUL, DetMath.Sin(1), "Sin(1)");
        Hex(0x3FE14A280FB5068CUL, DetMath.Cos(1), "Cos(1)");
        Hex(0x3FE921FB54442D18UL, DetMath.Atan2(1, 1), "Atan2(1,1)＝π/4");
        Hex(0x3FF921FB54442D18UL, DetMath.Acos(0), "Acos(0)＝π/2");
        // (ii) Windows（.NET 10.0.5）の System.Math と末尾 1 ビットずれる入力（measurements/m1618_20261204/bench_windows.txt の [diff] の最初の入力）＝DetMath が Math を呼ぶ形はここで赤
        Hex(0x3F6D41CE9689A57EUL, DetMath.Pow(H(0x40115D1C35AFFA56UL), H(0xC00EB499D9A38BA3UL)), "Pow(ずれる入力)");
        Hex(0x4218A4031A36436CUL, DetMath.Exp(H(0x4037FFB2439050E8UL)), "Exp(ずれる入力)");
        Hex(0x3FF0FF37694E143FUL, DetMath.Log(H(0x400724F37266A72FUL)), "Log(ずれる入力)");
        Hex(0x4038D83B63061A91UL, DetMath.Log10(H(0x45172333784748EEUL)), "Log10(ずれる入力)");
        Hex(0x3FDC1CA053769CA7UL, DetMath.Sin(H(0x40C1AC1EECD7E428UL)), "Sin(ずれる入力)");
        Hex(0xBFCC76C59ED64AACUL, DetMath.Cos(H(0xC0BE38656AAB142CUL)), "Cos(ずれる入力)");
        Hex(0xBFFEF08D926E09DBUL, DetMath.Atan2(H(0xC083B5FB2DCFCDBCUL), H(0xC06DF0EF7A961CACUL)), "Atan2(ずれる入力)");
        Hex(0x3FF11F692B3E7A59UL, DetMath.Acos(H(0x3FDEB7EE6AF62A20UL)), "Acos(ずれる入力)");
    }
}
