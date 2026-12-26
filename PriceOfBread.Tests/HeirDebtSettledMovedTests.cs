using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(927) c81sm heirDebtSettledPerQuarter は〈実際に移った額〉（Bank.Lend の前後の債務の差）を数える。事前登録 measurements/m927_20261107_prereg_sm.txt [3]。
/// (2098) 取り立て（Pop.Take）の保有の床（held ≦1e-9 で 0）は消した＝塵の保有（5e-10）の決済も貯蓄の全てが移り、列はその額。旧の (927) の盤は床で 0 を返す前提だった。
/// 期待は試験が置いた貯蓄・債務から手で決める（計器の式を写さない）。エンジンの経路は清算（Market.Step）。</summary>
[Collection("Instruments")]
public class HeirDebtSettledMovedTests
{
    private static string NewDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c81sm_" + Guid.NewGuid().ToString("N"));
    private static void Done(string dir) { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }

    [Fact]
    public void 塵の保有の決済も移った額を足し_通常の決済は移った額を足す()
    {
        string dir = NewDir(); Instruments.Configure(dir, "*");
        try
        {
            // 貯蓄 5e-10・債務 3（返そうとする back＝min(3, 5e-10)＝5e-10・保有の床は (2098) で消した＝Pop.Take は 5e-10 を移す）
            var floor = BillBlockedColumnsTests.RunClearing((r, m, o) =>
            {
                m.Debt = new MoneyStock(0); m.SetSavings(100); BillBlockedColumnsTests.EmptyShelf(r);
                var h = o.First(p => p.Size > 1e-6); h.Debt = new MoneyStock(3); h.SetSavings(5e-10);
            }, out _);
            // 列は債務（3）の前後の差＝丸めは債務の桁（3 の 1 ulp＝4.4e-16）で、5e-10 に対し相対 1e-7 の桁（実測のずれ 4e-17）＝許しは債務の桁の丸め 1e-15×3（約 7 ulp・0 と 5e-10 は分かれる）
            Assert.True(Math.Abs(floor.HeirDebtSettled - 5e-10) <= 1e-15 * 3, $"塵の保有の決済で移った額 {floor.HeirDebtSettled:R} ≠ 5e-10");   // 保有の床を戻すと 0 で赤
            // 通常：貯蓄 100・債務 2＝2 がそのまま移る
            var normal = BillBlockedColumnsTests.RunClearing((r, m, o) =>
            {
                m.Debt = new MoneyStock(0); m.SetSavings(100);
                var h2 = o.First(p => p.Size > 1e-6); h2.Debt = new MoneyStock(2); h2.SetSavings(100);
            }, out _);
            Assert.Equal(2.0, normal.HeirDebtSettled, 9);
        }
        finally { Done(dir); }
    }
}
