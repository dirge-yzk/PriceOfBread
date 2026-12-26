using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(874) c73tc cearn_s の末尾 4 列（importBudgetExcessMaxPerClearingSub・importPaidPayerSizeLe1e12PerQuarter・importPaidPayerSizeMidPerQuarter・importPaidPayerSizeGt1e9PerQuarter）と、
/// 枠の列 importBudgetStartPerQuarter（(2237) 本体が渡した枠・(868) の旧の規則の予算の列は消した）と払い手の種類 kind 2（商人の人数 ≦1e-12）・kind 3（商人の添字なし）の番人。事前登録 measurements/m874_20261106_prereg_tc.txt [3]。
/// 期待は計器と別の出所（試験が自分で置いた額と人数から手で計算）から作る。
/// ⚠突然変異（measurements/m874_20261106/mut_M1.txt〜mut_M3.txt）：M1 補助の絞りを外す→「補助は Subsidy だけ…」が赤／M2 帯を四半期の末の人数で振る→「帯は払いの時点…」が赤。
/// 末尾の列 importBudgetExcessMaxPerClearingSubLive（人数 ≦1e-12 の払い手の払いが無かった清算だけの超過の最大）の番人は〈人の居ない払い手の払いがあった清算は…〉（突然変異 MB1・MB2＝measurements/m880_20261106/mut_MB1.txt・mut_MB2.txt）。事前登録 measurements/m880_20261106_prereg_id.txt [3][4]。</summary>
[Collection("Instruments")]
public class CearnTradeColumnsTests
{
    private static readonly string BmPath = System.IO.Path.Combine("x", "PriceOfBread.SimCore", "BilateralMarket.cs");   // CearnFileName は名前だけを見る＝道は走る機械の区切りで組む（(2255) 逆斜線の字は Linux で名が切れず赤だった）

    private static MultiNationSim Two() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };

    private static string NewDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_c73tc_" + Guid.NewGuid().ToString("N"));

    private static void Done(string dir) { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }

    [Fact]
    public void 補助はSubsidyだけを足し輸出の関税の戻しは足さない()
    {
        string dir = NewDir(); Instruments.Configure(dir, "*");
        try
        {
            var sim = Two(); var w = sim.Nations[0].World; Instruments.Begin(w);
            var r = w.Regions.First(x => x.MerchantPopIndex >= 0 && x.Pops[x.MerchantPopIndex].Size > 1e-12);
            var m = r.Pops[r.MerchantPopIndex]; m.Debt = new MoneyStock(5); m.SetSavings(100);
            var a = Instruments.CearnAccOf(r)!; a.Clear();
            Instruments.CearnImportHeadInto(a, r, 100);   // 頭の在庫 100（2 つの在庫とも）
            Instruments.Route(BmPath, 1141, 'T', 'P'); Instruments.CearnRoute(TreasuryCat.Subsidy, null);
            Instruments.Sav(m, Instruments.SavKind.Give, 25);   // 売買方針の補助（払いの前に払い手へ）
            Instruments.Route(BmPath, 1165, 'T', 'P'); Instruments.CearnRoute(TreasuryCat.Tariff, null);
            Instruments.Sav(m, Instruments.SavKind.Give, 40);   // 輸出の関税の戻し（払いの後・Subsidy ではない）
            Instruments.Route(BmPath, 1150, 'P', 'T'); Instruments.CearnRoute(TreasuryCat.Tariff, null);
            Instruments.Sav(m, Instruments.SavKind.Take, -150);   // 払い 150
            Instruments.CearnImportFoldInto(a);
            Assert.Equal(150.0 - (100 + 25 + 40), a.ImpExMax);        // 今の列は 2 つとも足す（記録として残す）
            Assert.Equal(150.0 - (100 + 25), a.ImpExMaxSub);          // 新しい列は Subsidy だけ
            // :1141 だけの盤面では 2 列が一致する（(880) Sav の口を通して州の台帳に入れる）
            var b = a; b.Clear();
            Instruments.CearnImportHeadInto(b, r, 100);
            Instruments.Route(BmPath, 1141, 'T', 'P'); Instruments.CearnRoute(TreasuryCat.Subsidy, null);
            Instruments.Sav(m, Instruments.SavKind.Give, 25);
            Instruments.Route(BmPath, 1150, 'P', 'T'); Instruments.CearnRoute(TreasuryCat.Tariff, null);
            Instruments.Sav(m, Instruments.SavKind.Take, -150);
            Instruments.CearnImportFoldInto(b);
            Assert.Equal(b.ImpExMax, b.ImpExMaxSub);
            Assert.Equal(25.0, b.ImpExMaxSub);
            // 手形の清算（債務 0 の人の居る商人＝予算 ∞）は新しい列も畳まない
            m.Debt = new MoneyStock(0);
            var c = new Instruments.CearnAcc();
            Instruments.CearnImportHeadInto(c, r, double.PositiveInfinity);
            Instruments.CearnImportSubsidySubInto(c, 25); Instruments.CearnImportPaidInto(c, 1e6);
            Instruments.CearnImportFoldInto(c);
            Assert.True(double.IsNegativeInfinity(c.ImpExMaxSub));
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 帯は払いの時点の払い手の人数で決まり四半期の末の人数ではない()
    {
        string dir = NewDir(); Instruments.Configure(dir, "*");
        try
        {
            var sim = Two(); var w = sim.Nations[0].World; Instruments.Begin(w);
            var r = w.Regions.First(x => x.Pops.Count > 0);
            var p = r.Pops.First(); var a = Instruments.CearnAccOf(r)!; a.Clear();
            Instruments.Route(BmPath, 1150, 'P', 'T'); Instruments.CearnRoute(TreasuryCat.Tariff, null);
            p.Size = 0; Instruments.Sav(p, Instruments.SavKind.Take, -10);            // ≦1e-12
            p.Size = 1e-12; Instruments.Sav(p, Instruments.SavKind.Take, -1);         // 境界は下の帯（≦1e-12）
            p.Size = 5e-10; Instruments.Sav(p, Instruments.SavKind.Take, -7);         // 1e-12 超〜1e-9
            p.Size = 1e-9; Instruments.Sav(p, Instruments.SavKind.Take, -2);          // 境界は中の帯（≦1e-9）
            p.Size = 1.0; Instruments.Sav(p, Instruments.SavKind.Take, -3);           // 1e-9 超
            Assert.Equal(11.0, a.ImpPaidBand[0]);
            Assert.Equal(9.0, a.ImpPaidBand[1]);
            Assert.Equal(3.0, a.ImpPaidBand[2]);
            Assert.Equal(a.ImpPaid, a.ImpPaidBand.Sum(), 9);   // 3 列の和 = importPaidPerQuarter
            Assert.Equal(23.0, a.ImpPaid, 9);
            Instruments.Route(System.IO.Path.Combine("x", "Other.cs"), 1, 'P', 'T');   // BilateralMarket.cs 以外の払いは数えない
            Instruments.Sav(p, Instruments.SavKind.Take, -5);
            Assert.Equal(23.0, a.ImpPaid, 9);
        }
        finally { Done(dir); }
    }

    [Fact]
    public void 枠の列は本体から渡した枠_払い手の種類はkind2と3_書き出しの行を通して()   // (2237) 旧＝旧の規則の予算の写し（列ごと消した）。枠の式は計器に写さない
    {
        {
            string dir = NewDir(); Instruments.Configure(dir, "*");
            try
            {
                var sim = Two();
                var w = sim.Nations[0].World; Instruments.Begin(w);
                var rs = w.Regions.Where(x => x.MerchantPopIndex >= 0 && x.Pops.Count(p => p.Size > 1e-12) >= 2).Take(2).ToList();
                var r2 = rs[0]; var r3 = rs[1];
                var m2 = r2.Pops[r2.MerchantPopIndex]; m2.Size = 0; m2.Debt = new MoneyStock(3); m2.SetSavings(40);   // kind 2：商人の人数 ≦1e-12・返し残し
                r3.MerchantPopIndex = -1;   // kind 3：商人の添字なし（枠は有限でも〈返し残し〉でない）
                var a2 = Instruments.CearnAccOf(r2)!; a2.Clear(); Instruments.CearnImportHeadInto(a2, r2, 25);
                var a3 = Instruments.CearnAccOf(r3)!; a3.Clear(); Instruments.CearnImportHeadInto(a3, r3, 60);
                Assert.Equal(2, a2.ImpKind); Assert.Equal(3, a3.ImpKind);
                Assert.Equal(25.0, a2.ImpBudget); Assert.Equal(60.0, a3.ImpBudget);
                Assert.Equal(0, a2.BillBlocked); Assert.Equal(0, a3.BillBlocked);   // 旧の主張〈空の商人の返し残し＝1〉を替えた：返し残しは人の居る商人だけ・商人の居ない州は別の列で数える（線 1）
                Assert.Equal(1, a2.NoMerch); Assert.Equal(1, a3.NoMerch);
                // 書き出しの行を通す：Quarter が cearn_s の行を書く（列に同じ値が出る）
                a3.ImpPaidBand[0] = 1; a3.ImpPaidBand[1] = 2; a3.ImpPaidBand[2] = 4; a3.ImpPaid = 7; a3.ImpExMaxSub = 0.5;
                string nation = Instruments.NameOf(w);
                Instruments.Quarter(sim, 7UL, 0);
                Instruments.Close(sim);
                var file = System.IO.Directory.GetFiles(dir, "cearn_s*").Single();
                var lines = System.IO.File.ReadAllLines(file);
                Assert.Equal(Instruments.CearnHeaderText, lines[0]);
                var h = lines[0].Split('\t'); int Ix(string n) => Array.IndexOf(h, n);
                var row2 = lines.Skip(1).Select(l => l.Split('\t')).Single(c => c[2] == nation && c[3] == r2.Name);
                var row3 = lines.Skip(1).Select(l => l.Split('\t')).Single(c => c[2] == nation && c[3] == r3.Name);
                double D(string[] c, string n) => double.Parse(c[Ix(n)], System.Globalization.CultureInfo.InvariantCulture);
                Assert.Equal("2", row2[Ix("importPayerKind")]); Assert.Equal("3", row3[Ix("importPayerKind")]);
                Assert.DoesNotContain("importOldRuleBudgetStartPerQuarter", h);
                Assert.Equal(25.0, D(row2, "importBudgetStartPerQuarter")); Assert.Equal(60.0, D(row3, "importBudgetStartPerQuarter"));
                Assert.Equal(1.0, D(row3, "importPaidPayerSizeLe1e12PerQuarter"));
                Assert.Equal(2.0, D(row3, "importPaidPayerSizeMidPerQuarter"));
                Assert.Equal(4.0, D(row3, "importPaidPayerSizeGt1e9PerQuarter"));
                Assert.Equal(0.5, D(row3, "importBudgetExcessMaxPerClearingSub"));
                Assert.Equal(-25.0, D(row2, "importBudgetExcessMaxPerClearingSub"), 6);   // 払い 0・枠 25
                Assert.Equal(D(row2, "importBudgetExcessMaxPerClearing"), D(row2, "importBudgetExcessMaxPerClearingSub"));   // 補助が無ければ 2 列は一致
                var rx = w.Regions.First(x => !ReferenceEquals(x, r2) && !ReferenceEquals(x, r3));
                var rowx = lines.Skip(1).Select(l => l.Split('	')).Single(c => c[2] == nation && c[3] == rx.Name);
                Assert.Equal("nan", rowx[Ix("importBudgetExcessMaxPerClearingSub")], ignoreCase: true);   // 清算が無ければ未定義
            }
            finally { Done(dir); }
        }
    }

    /// <summary>(880) 末尾の列 importBudgetExcessMaxPerClearingSubLive：人数 ≦1e-12 の払い手の 0 でない払いがあった清算は畳まない（Sub の列は畳む）・次の清算の頭で印が戻る・額 0 の払いは印を付けない・書き出しの行（未定義は nan）。
    /// 期待は試験が置いた頭の在庫（商人の貯蓄 100・債務 5）と払いの額から手で計算する。</summary>
    [Fact]
    public void 人の居ない払い手の払いがあった清算は新しい列に畳まない_次の頭で印が戻る()
    {
        string dir = NewDir(); Instruments.Configure(dir, "*");
        try
        {
            var sim = Two(); var w = sim.Nations[0].World; Instruments.Begin(w);
            var r = w.Regions.First(x => x.MerchantPopIndex >= 0 && x.Pops[x.MerchantPopIndex].Size > 1e-12 && x.Pops.Count >= 2);
            var m = r.Pops[r.MerchantPopIndex]; m.Debt = new MoneyStock(5); m.SetSavings(100);
            var other = r.Pops.First(p => !ReferenceEquals(p, m)); double os = other.Size;
            var a = Instruments.CearnAccOf(r)!; a.Clear();
            Instruments.Route(BmPath, 1150, 'P', 'T'); Instruments.CearnRoute(TreasuryCat.Tariff, null);
            // 清算 1：人の居る払い手だけ（150）＝超過 50
            Instruments.CearnImportHeadInto(a, r, 100);
            Instruments.Sav(m, Instruments.SavKind.Take, -150);
            Instruments.CearnImportFoldInto(a);
            Assert.Equal(50.0, a.ImpExMaxSub); Assert.Equal(50.0, a.ImpExMaxSubLive);
            // 清算 2：人数 0 の払い手の払い（10）と人の居る払い手（390）＝超過 300。Sub は畳み、新しい列は畳まない
            Instruments.CearnImportHeadInto(a, r, 100);
            other.Size = 0; Instruments.Sav(other, Instruments.SavKind.Take, -10); other.Size = os;
            Instruments.Sav(m, Instruments.SavKind.Take, -390);
            Instruments.CearnImportFoldInto(a);
            Assert.Equal(300.0, a.ImpExMaxSub); Assert.Equal(50.0, a.ImpExMaxSubLive);
            // 清算 3：頭で印が戻る＝人の居る払い手の超過 120 を畳む
            Instruments.CearnImportHeadInto(a, r, 100);
            Instruments.Sav(m, Instruments.SavKind.Take, -220);
            Instruments.CearnImportFoldInto(a);
            Assert.Equal(300.0, a.ImpExMaxSub); Assert.Equal(120.0, a.ImpExMaxSubLive);
            // 清算 4：人数 0 の払い手の額 0 の払いは印を付けない＝超過 130 を畳む
            Instruments.CearnImportHeadInto(a, r, 100);
            other.Size = 0; Instruments.Sav(other, Instruments.SavKind.Take, 0); other.Size = os;
            Instruments.Sav(m, Instruments.SavKind.Take, -230);
            // 書き出しの行（Quarter が最後の清算を畳んでから書く）
            string nation = Instruments.NameOf(w);
            Instruments.Quarter(sim, 7UL, 0);
            Instruments.Close(sim);
            var file = System.IO.Directory.GetFiles(dir, "cearn_s*").Single();
            var lines = System.IO.File.ReadAllLines(file);
            Assert.Equal(Instruments.CearnHeaderText, lines[0]);
            Assert.EndsWith("\timportBudgetExcessMaxPerClearingSubLive\tmerchantDebt\testateDebtSettledPerQuarter\tbillBlockedClearings\tbillBlockedDustClearings\temptyDebtAfterEstate\testateDebtMovedPerQuarter\theirDebtSettledPerQuarter\theirDebtAfterSettleSum\tbillWithHeirDebtClearings\tmerchantStockSalesPerQuarter\tnoMerchantClearings\tnoMerchantFrameSpentClearings\tnoMerchantDebtOverHalfClearings", lines[0]);   // (927) (910) の型へ戻す＝尾の全部を EndsWith で確かめる（(880) の列の位置と (910)・(920) の尾 7 列・尾に列が増えたら赤でこの文字列を伸ばす）
            var h = lines[0].Split('\t'); int Ix(string n) => Array.IndexOf(h, n);
            var row = lines.Skip(1).Select(l => l.Split('\t')).Single(c => c[2] == nation && c[3] == r.Name);
            Assert.Equal(h.Length, row.Length);
            double D(string[] c, string n) => double.Parse(c[Ix(n)], System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(300.0, D(row, "importBudgetExcessMaxPerClearingSub"));
            Assert.Equal(130.0, D(row, "importBudgetExcessMaxPerClearingSubLive"));
            var rx = w.Regions.First(x => !ReferenceEquals(x, r));
            var rowx = lines.Skip(1).Select(l => l.Split('\t')).Single(c => c[2] == nation && c[3] == rx.Name);
            Assert.Equal("nan", rowx[Ix("importBudgetExcessMaxPerClearingSubLive")], ignoreCase: true);   // 清算が無ければ未定義
        }
        finally { Done(dir); }
    }

    /// <summary>エンジンを通す：商人が人数 0 の州の荷の代金は、人の居る層だけが払う＝最初の帯（払い手の人数 1e-12 以下）は 0。3 列の和 = importPaidPerQuarter。旧の主張〈空の商人が払う＝最初の帯が正〉を替えた（線 1）。</summary>
    [Fact]
    public void 商人の居ない州の荷の代金は人の居る層だけが払い_三列の和は払った額()
    {
        string dir = NewDir(); Instruments.Configure(dir, "*");
        try
        {
            var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
            sim.Coef.ClearingIdleSearchQuarters = 1;
            var gd = sim.Nations[0].World.Region.Goods
                .First(g => !g.IsColonial && !g.NonTradeable && g.Tier != GoodTier.Staple && !g.GrainChain && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, g.Id) < 0);
            double wp = sim.Market.Price[gd.Id];
            var all = new List<Region>();
            foreach (var n in sim.Nations) { n.World.Tariff = 0; foreach (var rgT in n.World.Regions) rgT.RailTrack = 1e9; n.World.ShipCapacity = 1e9; Instruments.Begin(n.World); foreach (var r in n.World.Regions) all.Add(r); }   // (1097) 鉄道は州の線路＝準備に州の線路の行を足した（旗 RailByRegion は (1702) で焼き込み済み・国の線路の容量は州の線路の和＝欄への代入は無い）
            var ports = all.Where(r => r.IsPort).ToList();
            var seller = ports[0];
            var buyer = all.First(r => !ReferenceEquals(r, seller) && r.MerchantPopIndex >= 0 && r.MerchantPopIndex < r.Pops.Count
                                       && r.Pops.Count(p => p.Size > 1e-6 && !ReferenceEquals(p, r.Pops[r.MerchantPopIndex])) >= 2);
            foreach (var r in all)
            {
                var m = r.Markets[gd.Id]; m.LastDemand = 0; m.LastProduced = 0; m.LastExport = 0; m.LastImport = 0;
                if (ReferenceEquals(r, seller)) { m.Price = 0.5 * wp; m.Stock = 5000; m.TargetStock = 10; m.LastDemand = 10; m.LastProduced = 10; }
                else if (ReferenceEquals(r, buyer)) { m.Price = 2.0 * wp; m.Stock = 0; m.TargetStock = 50; m.LastDemand = 500; m.LastProduced = 0; }
                else { m.Price = wp; m.Stock = 0; m.TargetStock = 0; }
            }
            foreach (var r in all) foreach (var p in r.Pops) { p.Debt = new MoneyStock(0); if (p.Size > 1e-6) p.SetSavings(Math.Max(p.Savings.Value, 1e4)); }
            var mer = buyer.Pops[buyer.MerchantPopIndex]; mer.Size = 0; mer.SetSavings(1e7);
            var a = Instruments.CearnAccOf(buyer)!; a.Clear();
            sim.Market.Step(sim.Nations, sim.Coef);
            Assert.True(buyer.Markets[gd.Id].LastImport > 1e-9, "前提が崩れた：買い手の州が輸入していない");
            Assert.True(a.ImpPaid > 0, "前提が崩れた：払いが記録されていない");
            Assert.Equal(a.ImpPaid, a.ImpPaidBand.Sum(), 9);
            Assert.Equal(0.0, a.ImpPaidBand[0]); Assert.Equal(1e7, mer.Savings.Value); Assert.Equal(0.0, mer.Debt.Value);   // 空の商人の貯蓄は相続の段が渡すまで動かない
        }
        finally { Done(dir); }
    }

    /// <summary>(2325) c363sm 右端の 3 列（noMerchantClearings・noMerchantFrameSpentClearings・noMerchantDebtOverHalfClearings）の名と値の対応。
    /// 商人が 0 人で住民の居る州で、枠と他の住民の借りを替えた 3 回の清算を計器の口へ渡し、書き出しの行を列の名で引く。
    /// 期待は試験が置いた額から手で作る：清算 3 回＝3・うち払いが枠の 98% 以上＝2（1 回目は払い＝枠・2 回目は払い＝枠の 1/4・3 回目は払い＝枠）・借りが州の貯蓄の半分を超えた＝1（3 回目だけ 0.75 倍）。3 つの数は互いに違う＝列を入れ替えても 3 つ目を 0 にしても赤。
    /// 突然変異＝InstrumentsCearn.cs の書き出しで NoMerchSpent と NoMerchDebt を入れ替える／NoMerchDebt を 0 で書く。</summary>
    [Fact]
    public void 商人の居ない州の清算の右端3列は名の通りの値を書く()
    {
        string dir = NewDir(); Instruments.Configure(dir, "*");
        try
        {
            var sim = Two();
            var w = sim.Nations[0].World; Instruments.Begin(w);
            var r = w.Regions.First(x => x.MerchantPopIndex >= 0 && x.Pops.Count(p => p.Size > 1e-12) >= 3);
            var m = r.Pops[r.MerchantPopIndex]; m.Size = 0; m.Debt = new MoneyStock(0); m.SetSavings(0);
            var live = r.Pops.Where(p => p.Size > 1e-12).ToList();
            foreach (var p in r.Pops) { p.Debt = new MoneyStock(0); p.SetSavings(p.Size > 1e-12 ? 100 : 0); }
            double sav = 100.0 * live.Count;   // 州の貯蓄の和（試験が置いた値）
            var a = Instruments.CearnAccOf(r)!; a.Clear();
            Instruments.CearnImportHeadInto(a, r, 10); a.ImpPaidClr = 10;      // 1 回目：借り 0・払い＝枠（使い切り）
            Instruments.CearnImportHeadInto(a, r, 20); a.ImpPaidClr = 5;       // 2 回目：借り 0・払い＝枠の 1/4
            live[0].Debt = new MoneyStock(0.75 * sav);
            Instruments.CearnImportHeadInto(a, r, 30); a.ImpPaidClr = 30;      // 3 回目：他の住民の借り＝州の貯蓄の 0.75 倍（半分超）・払い＝枠
            Instruments.CearnImportFoldInto(a);
            string nation = Instruments.NameOf(w);
            Instruments.Quarter(sim, 7UL, 0);
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Directory.GetFiles(dir, "cearn_s*").Single());
            var h = lines[0].Split('\t'); int Ix(string n) { int k = Array.IndexOf(h, n); Assert.True(k >= 0, "列が無い " + n); return k; }
            var row = lines.Skip(1).Select(l => l.Split('\t')).Single(c => c[2] == nation && c[3] == r.Name);
            Assert.Equal("3", row[Ix("noMerchantClearings")]);
            Assert.Equal("2", row[Ix("noMerchantFrameSpentClearings")]);
            Assert.Equal("1", row[Ix("noMerchantDebtOverHalfClearings")]);
        }
        finally { Done(dir); }
    }
}
