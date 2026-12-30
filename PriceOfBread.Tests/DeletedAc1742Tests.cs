using System;
using System.IO;
using System.Linq;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1742) c221ac 廃止した値の計器の列が出なくなった番人（機構と不変条件）。事前登録 measurements/m1742_20261209_prereg_ac.txt の T2。
/// scalars_s・anchor_s・fiscal_s を短い走りで書かせ、(a) 消した列の名が見出しに無い (b) 全ての行の列の数が見出しと同じ、を読む。
/// 期待は見出しの文字列から数える（計器の関数を呼ばない）。突然変異＝見出しへ born を戻す／国庫の区分を 1 つ戻す→赤。</summary>
[Collection("Instruments")]
public class DeletedAc1742Tests
{
    [Fact]
    public void 消した列は見出しに無く_全ての行の列の数は見出しと同じ()
    {
        var run = InstrumentHookClosureTests.Run("scalars_s,anchor_s,fiscal_s");
        try
        {
            var gone = new (string Table, string[] Cols)[]
            {
                ("scalars_s", ["born", "effCorruption", "workHoursValue"]),   // workHoursValue＝(2417) 実の労働時間の欄ごと消した（同じ場所は法の段 workHoursLawCode）
                ("anchor_s", ["born"]),
                ("fiscal_s", ["ledgerAntiCorruptionPerMonth", "ledgerMegaprojectPerMonth", "ledgerColonialUpkeepPerMonth", "claimColonialUpkeepPerMonth"]),
            };
            foreach (var (table, cols) in gone)
            {
                string path = Path.Combine(run.Dir, table + "1789.tsv");
                Assert.True(File.Exists(path), table + " が出ていない（対照）");
                var lines = File.ReadAllLines(path);
                Assert.True(lines.Length > 5, table + " の行が少ない（対照）：" + lines.Length);
                var head = lines[0].Split('\t');
                foreach (var c in cols) Assert.DoesNotContain(c, head);
                for (int i = 1; i < lines.Length; i++)
                    Assert.True(lines[i].Split('\t').Length == head.Length, $"{table} の {i} 行目の列の数 {lines[i].Split('\t').Length} が見出し {head.Length} と違う");
            }
        }
        finally { try { Directory.Delete(run.Dir, true); } catch { } }
    }
}
