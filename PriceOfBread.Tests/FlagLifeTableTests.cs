using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>旗の寿命の表の番人（(1548) c173zj・裁定の台帳 A026・作者 2026-12-02「旗に寿命」）。
/// 表 scripts/instruments/flags/flag_life.tsv は Coefficients の public double の欄のうち既定がちょうど 0 か 1 の物を 1 行ずつ持つ。
/// 期待値の出所は表（手で書いた物）で、Coefficients から作らない。日付も波の現在値も読まない（波の番号だけ）。
/// 新しい旗や係数を既定 0／1 で足したら、表に行を足さない限り赤になる。</summary>
public class FlagLifeTableTests
{
    private static readonly string[] Kinds = ["旗", "重み", "器", "診断"];

    private static List<string[]> Rows()
    {
        string p = Path.Combine(GoodIdGuardTests.RepoRoot(), "scripts", "instruments", "flags", "flag_life.tsv");
        var lines = File.ReadAllLines(p).Where(l => l.Length > 0 && !l.StartsWith('#')).ToList();
        Assert.Equal("名", lines[0].Split('\t')[0]);
        return lines.Skip(1).Select(l => l.Split('\t')).ToList();
    }

    private static IEnumerable<FieldInfo> DoubleFields() =>
        typeof(Coefficients).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.FieldType == typeof(double));

    [Fact]
    public void 表の全ての行の名はCoefficientsにあり既定が表と同じである()
    {
        var c = new Coefficients();
        var rows = Rows();
        Assert.True(rows.Count >= 100, $"表の行が少なすぎる（{rows.Count}）＝読み損ねの疑い");
        foreach (var r in rows)
        {
            Assert.Equal(6, r.Length);
            var f = typeof(Coefficients).GetField(r[0]);
            Assert.True(f is not null && f.FieldType == typeof(double), $"表の「{r[0]}」が Coefficients の public double に無い（消した・改名したなら表の行も外す）");
            double v = (double)f!.GetValue(c)!;
            Assert.True(v == double.Parse(r[1]), $"「{r[0]}」の既定が表と違う（表 {r[1]}・今 {v}）＝既定を変えたなら表の行を直す");
        }
    }

    [Fact]
    public void 既定が0か1の欄は全て表にある()
    {
        var c = new Coefficients();
        var inTable = new HashSet<string>(Rows().Select(r => r[0]));
        var missing = DoubleFields().Where(f => { double v = (double)f.GetValue(c)!; return v == 0.0 || v == 1.0; })
            .Select(f => f.Name).Where(n => !inTable.Contains(n)).ToList();
        Assert.True(missing.Count == 0, "旗の寿命の表に無い欄（既定が 0 か 1）：" + string.Join("・", missing) + "＝表に行（種類・点けた波・期限）を足す");
    }

    [Fact]
    public void 表の行の形が正しい()
    {
        var rows = Rows();
        Assert.Equal(rows.Count, rows.Select(r => r[0]).Distinct().Count());
        foreach (var r in rows)
        {
            Assert.Contains(r[2], Kinds);
            Assert.Contains(r[1], new[] { "0", "1" });
            if (r[2] == "旗")
            {
                if (r[3] == "不明") Assert.Equal("不明", r[4]);
                else
                {
                    Assert.True(int.TryParse(r[3], out int w), $"旗「{r[0]}」の点けた波が数でも不明でもない");
                    Assert.True(int.TryParse(r[4], out int dl), $"旗「{r[0]}」の期限が数でも不明でもない");
                    Assert.Equal(w + 2, dl);
                }
            }
            else
            {
                Assert.Equal("-", r[3]);
                Assert.Equal("-", r[4]);
            }
        }
    }
}
