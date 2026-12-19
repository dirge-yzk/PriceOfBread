using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(2003) c288pi 計器 absrent_s と、再点火の請求の行（spend の ReignitionOrder）の層の付け直し（事前登録 measurements/m2003_20261217_prereg_pi.txt の T1）。
/// 盤面は試験の中で置く：英とスペイン（種 83）のスペインのペルー州（銀の産地）で、不在地主の産地の産出を 0・作りたい量を正にし、在地の持ち主の貯蓄を 0・首都の投資家の貯蓄を厚くする。
/// 期待はエンジンの作業配列でなく売り手の側の受け取り（全ての層の貯蓄の増え）と首都の投資家の貯蓄の増減から手で決める。
/// ⚠突然変異 M1（層の付け直しを外して在地の持ち主の層へ戻す）で赤・M2（請求の呼びを外す）で赤・M3（正味の呼びを外す）で赤。</summary>
[Collection("Instruments")]
public class AbsRentInstrumentTests
{
    private readonly ITestOutputHelper _out;
    public AbsRentInstrumentTests(ITestOutputHelper o) { _out = o; }

    [Fact]
    public void T1_請求の和は売り手の受け取りと一致し_spendの行は首都の投資家の層に付く()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_absrent_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables(null);
            var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
            var w = sim.Nations[1].World;
            var col = w.Regions.First(r => r.Name == "ペルー");
            Assert.Equal(RegionTier.Colonial, col.Tier);
            var abs = col.Producers.Where(p => Colonial.AbsenteeRgo(col, p)).ToList();
            Assert.True(abs.Count >= 1, "前提が崩れた：ペルー州に不在地主の産地が無い");
            int oi = abs[0].OwnerPopIndex;
            foreach (var p in abs)
            {
                p.Output = 0; p.DesiredOutput = 50.0; p.LastInputFill = 0;
                double mc = EconomyStep.MineralSelfCost(p, col, w.Coef, w) + EconomyStep.InputCostPerUnit(p, col, col, w.Coef);
                Assert.True(mc > 0);
                col.Markets[p.GoodId].Price = Math.Max(col.Markets[p.GoodId].Price, 3 * mc);
                foreach (var inp in p.Inputs) col.Markets[inp.GoodId].Stock = Math.Max(col.Markets[inp.GoodId].Stock, 1e6);
            }
            var local = col.Pops[oi]; local.SetSavings(0);
            var inv = w.Region.Pops[w.Region.InvestorPopIndex]; inv.SetSavings(1e6);
            local.ClassId = PopClass.Noble;   // 盤面：在地の持ち主を貴族の層に置く（首都の投資家は資本家＝層が違わないと付け直しは見えない）
            Assert.NotEqual(local.ClassId, inv.ClassId);
            var others = w.AllPops().Where(p => !ReferenceEquals(p, inv) && !ReferenceEquals(p, local)).ToList();
            var s0 = others.Select(p => p.Savings.Value).ToArray();
            double i0 = inv.Savings.Value;
            EconomyStep.Run(col, w.Coef, 1.0, w.Bank, w);
            double receipt = 0; for (int k = 0; k < others.Count; k++) receipt += others[k].Savings.Value - s0[k];
            double di = inv.Savings.Value - i0;
            var c = Instruments.AbsRentCells(w, col);   // months billAbs billLocal sentNet filledByCapital nAbs
            double D(int i) => double.Parse(c[i], System.Globalization.CultureInfo.InvariantCulture);
            var buf = Instruments.SpendBuf(w);
            int slot = Instruments.ExtraSlot(Instruments.SpendExtra.ReignitionOrder);
            double AtCls(int cls) => buf[(cls * Instruments.SpendW + slot) * 4];
            _out.WriteLine($"受け取り={receipt:G8}・請求(計器)={D(1):G8}・局所={D(2):G6}・送る={D(3):G6}・埋め={D(4):G8}・首都の投資家の増減={di:G8}・産地={c[5]}・spend 首都層={AtCls(inv.ClassId):G8}・在地層={AtCls(local.ClassId):G6}");
            Assert.Equal(1.0, D(0));
            Assert.True(D(1) > 1e-6, "前提が崩れた：請求が立たない");
            Assert.Equal(receipt, D(1) + D(2), 6);
            Assert.True(D(4) > 0 && D(3) == 0, "前提が崩れた：正味が負でない");
            Assert.Equal(-di, D(4), 6);
            Assert.Equal(D(1), AtCls(inv.ClassId), 6);
            Assert.Equal(0.0, AtCls(local.ClassId), 6);
            Assert.Equal((double)abs.Count, D(5));
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void T2_請求が立った月に_spendの首都の投資家の層の内訳の和が階級の行に閉じる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_absrent_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables(null);
            var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
            var w = sim.Nations[1].World;
            var col = w.Regions.First(r => r.Name == "ペルー");
            Assert.Equal(RegionTier.Colonial, col.Tier);
            var abs = col.Producers.Where(p => Colonial.AbsenteeRgo(col, p)).ToList();
            Assert.True(abs.Count >= 1, "前提が崩れた：ペルー州に不在地主の産地が無い");
            int oi = abs[0].OwnerPopIndex;
            foreach (var p in abs)
            {
                p.Output = 0; p.DesiredOutput = 50.0; p.LastInputFill = 0;
                double mc = EconomyStep.MineralSelfCost(p, col, w.Coef, w) + EconomyStep.InputCostPerUnit(p, col, col, w.Coef);
                Assert.True(mc > 0);
                col.Markets[p.GoodId].Price = Math.Max(col.Markets[p.GoodId].Price, 3 * mc);
                foreach (var inp in p.Inputs) col.Markets[inp.GoodId].Stock = Math.Max(col.Markets[inp.GoodId].Stock, 1e6);
            }
            var local = col.Pops[oi]; local.SetSavings(0);
            var inv = w.Region.Pops[w.Region.InvestorPopIndex]; inv.SetSavings(1e6);
            local.ClassId = PopClass.Noble;   // 盤面：在地の持ち主を貴族の層に置く（首都の投資家は資本家＝層が違わないと付け直しは見えない）
            Assert.NotEqual(local.ClassId, inv.ClassId);
            w.WarmupFrozen = false;
            Instruments.Begin(w);
            foreach (var p in w.AllPops()) p.PaidPerMonth = default;   // 盤面：今月の支払いを 0 から数える
            EconomyStep.Run(col, w.Coef, 1.0, w.Bank, w);
            Instruments.MonthClose(w);
            var c = Instruments.AbsRentCells(w, col);
            double bill = double.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture);
            var buf = Instruments.SpendBuf(w);
            double sum = 0; for (int k = 0; k < Instruments.SpendW; k++) sum += buf[(inv.ClassId * Instruments.SpendW + k) * 4];
            double cls = Instruments.ClsPaidAcc(w, inv.ClassId);
            _out.WriteLine($"請求(計器)={bill:G8}・内訳の和={sum:G10}・階級の行={cls:G10}");
            Assert.True(bill > 1e-6, "前提が崩れた：請求が立たない");
            Assert.True(Math.Abs(sum - cls) <= 1e-9 * Math.Max(1.0, Math.Abs(cls)), $"内訳の和 {sum} が階級の行 {cls} に閉じない（差 {sum - cls}・請求 {bill}）");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}