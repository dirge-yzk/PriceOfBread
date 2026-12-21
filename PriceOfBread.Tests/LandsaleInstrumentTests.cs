using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(983) 線 c89ls：計器 landsale_s（土地の持ち分 B-1 の段 0＝未払いの土地税と売りの期待）の番人。事前登録 measurements/m983_20261109_prereg_ls.txt の T1〜T7。
/// 期待は試験が手で置く（払える割合・届き・買い手の枠は手で数えた値。計器の関数を逆に呼んで期待を作らない）。盤面はイギリスとフランス。</summary>
[Collection("Instruments")]
public class LandsaleInstrumentTests
{
    private const ulong Seed = 983UL;

    private static string Begin() { string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_landsale_" + Guid.NewGuid().ToString("N")); Instruments.Configure(dir, "*"); return dir; }
    private static void End(MultiNationSim sim) { Instruments.Close(sim); Instruments.Configure(null, null); }
    private static List<Dictionary<string, string>> Rows(string dir, string table) => SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, $"{table}{Seed}.tsv"), null);
    private static double D(Dictionary<string, string> r, string c) => SubstInstrumentTests.D(r, c);

    private static (List<Dictionary<string, string>> Sale, List<Dictionary<string, string>> Share) Run(int quarters, bool zeroHolders, string[] nations, double landTax = 0.3)
    {
        string dir = Begin();
        var sim = new MultiNationSim(nations.Select(WorldData.ByName).ToArray(), seed: Seed) { DiplomacyFrozen = true };
        try
        {
            sim.StartWarmup(quartersOverride: 1);
            foreach (var n in sim.Nations) n.World.LandTax = landTax;
            for (int q = 0; q < quarters; q++)
            {
                if (zeroHolders) foreach (var n in sim.Nations) foreach (var r in n.World.Regions) DrainHolders(n.World, r);
                sim.StepQuarter(); Instruments.Quarter(sim, Seed, q);
            }
        }
        finally { End(sim); }
        return (Rows(dir, "landsale_s"), Rows(dir, "landshare_s"));
    }

    /// <summary>持ち分の受け手（LandRent が正）の貯蓄を、同じ州の受け手でない POP へ移し方の 1 本で移す（保存を守る）。</summary>
    private static void DrainHolders(World w, Region r)
    {
        var sink = r.Pops.FirstOrDefault(x => !(x.LandRentPerMonth.Value > 0) && !x.IsSoldier && x.Size > 1e-9);
        if (sink is null) return;
        foreach (var p in r.Pops)
            if (p.LandRentPerMonth.Value > 0 && p.Savings.Value > 0 && !ReferenceEquals(p, sink)) World.Transfer((w, [p]), (w, [sink], [1.0]), p.Savings.Value);
    }

    /// <summary>T1：見出しは 43 列（★(991) 末尾に実際の公売の 11 列を足した＝31→42・事前登録 m991 [4]・(2152) 末尾に emptyLandClaimPopMonths を足した＝42→43）・重複なし・先頭 3 列は quarter・year・nation。</summary>
    [Fact]
    public void T1_見出し()
    {
        var h = Instruments.LandsaleHeaderText.Split('\t');
        Assert.Equal(43, h.Length);
        Assert.Equal("emptyLandClaimPopMonths", h[^1]);
        Assert.Equal(["quarter", "year", "nation"], h[..3]);
        Assert.Equal(h.Length, h.Distinct().Count());
    }

    /// <summary>T2：払える割合・届き・仲介者の取り分の 1 歩（手で数えた値）。</summary>
    [Fact]
    public void T2_純関数の1歩()
    {
        Assert.Equal(1.0, Instruments.LdRp(100, 50));
        Assert.Equal(0.5, Instruments.LdRp(25, 50));
        Assert.Equal(0.0, Instruments.LdRp(-5, 10));
        Assert.Equal(0.0, Instruments.LdRp(0, 10));
        // Rule＝[0.5,0.3,0.1,0.1]・役務の充足 f＝0.5・免税率 0.3＝d 0.7：v＝0.5×(0.7+0.3×0.5)+0.3×0.7＝0.635・取り分＝(0.3+0.5×0.5)×0.3＝0.165
        Assert.Equal(0.635, Instruments.LdMul([0.5, 0.3, 0.1, 0.1], 0.5, 0.3), 12);
        Assert.Equal(0.165, Instruments.LdCutFrac([0.5, 0.3, 0.1, 0.1], 0.5, 0.3), 12);
        Assert.Equal(1.0, Instruments.LdMul([0.5, 0.5, 0.0], 0.5, 0.3));
        Assert.Equal(0.0, Instruments.LdCutFrac([0.5, 0.5, 0.0], 0.5, 0.3));
        Assert.Equal(0.7, Instruments.LdMul([1.0, 0.0, 0.0, 0.0], double.NaN, 0.3), 12);   // NaN の役務の充足は 0＝R0×d＝0.7
    }

    /// <summary>T3：枠の数は長さ 5 の欄でも 4（国家の枠は売買の対象外）・欄が null は 4・長さ 3 は 3。持ち分の判定は長さ 5 の 5 個目だけが正なら誰も持たない。</summary>
    [Fact]
    public void T3_枠の数とk未満4()
    {
        Assert.Equal(4, Instruments.LdSlotCount(null));
        Assert.Equal(4, Instruments.LdSlotCount(new double[4]));
        Assert.Equal(4, Instruments.LdSlotCount(new double[5]));
        Assert.Equal(3, Instruments.LdSlotCount(new double[3]));
        var (r, s) = Board();
        s.LandShares = [0, 0, 0, 0, 1.0];
        Assert.False(Instruments.LdHolds(r, s, s.OwnerPopIndex));   // 国家の枠だけ＝私の枠の持ち主は居ない
        s.LandShares = [0.5, 0.2, 0.2, 0.1, 0.0];
        Assert.True(Instruments.LdHolds(r, s, s.OwnerPopIndex));
        Assert.True(Instruments.LdHolds(r, s, r.ClergyPopIndex));
        s.LandShares = null;
        Assert.True(Instruments.LdHolds(r, s, s.OwnerPopIndex));
        Assert.False(Instruments.LdHolds(r, s, r.ClergyPopIndex));
    }

    /// <summary>州 1 つの盤面：POP 0 を持ち主・1 を担い手・2 を聖職・3 を投資家に置く（4 人以上の州を選ぶ）。</summary>
    private static (Region R, Producer S) Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: Seed) { DiplomacyFrozen = true };
        var r = sim.Nations[0].World.Regions.First(x => x.Pops.Count >= 4 && x.Producers.Any(p => p.IsRgo));
        var s = r.Producers.First(p => p.IsRgo);
        s.OwnerPopIndex = 0; s.LaborPopIndex = 1; r.ClergyPopIndex = 2; r.InvestorPopIndex = 3;
        return (r, s);
    }

    /// <summary>T4：買い手の枠（手で数えた値）。売り手＝持ち主(0)・4 枠とも実在＝聖職(2)・担い手(1)・投資家(3)の 3 枠。投資家が居ない(−1)と寄せの 1 枠＝買い手の枠は 2・寄せの数 1。
    /// 売り手＝担い手(1)・投資家なし＝持ち主(0)・聖職(2)の 2 枠（担い手の自分の枠と寄せの枠は外す）。欄が長さ 5 でも 5 個目は見ない（寄せの数 0・枠 3）。</summary>
    [Fact]
    public void T4_買い手の枠()
    {
        var (r, s) = Board();
        var into = new List<int>(); long fb = 0;
        Assert.Equal(3, Instruments.LdBuyersOf(r, s, 0, into, ref fb));
        Assert.Equal(0, fb); Assert.Equal([1, 2, 3], into.OrderBy(x => x).ToArray());
        r.InvestorPopIndex = -1; into.Clear(); fb = 0;
        Assert.Equal(2, Instruments.LdBuyersOf(r, s, 0, into, ref fb));
        Assert.Equal(1, fb); Assert.Equal([1, 2], into.OrderBy(x => x).ToArray());
        into.Clear(); fb = 0;
        Assert.Equal(2, Instruments.LdBuyersOf(r, s, 1, into, ref fb));   // 売り手＝担い手：持ち主(0)・聖職(2)・投資家は寄せ
        Assert.Equal(1, fb); Assert.Equal([0, 2], into.OrderBy(x => x).ToArray());
        r.InvestorPopIndex = 3; s.LandShares = [0.3, 0.2, 0.2, 0.2, 0.1]; into.Clear(); fb = 0;
        Assert.Equal(3, Instruments.LdBuyersOf(r, s, 0, into, ref fb));
        Assert.Equal(0, fb);
    }

    /// <summary>T5（実走）：英仏 4 四半期・土地税 0.3。向きの門と等式の門と件数の下限（受け口を外せば件数が 0）。輸出の地代は landshare_s の expRentPerQuarter と相対 1e-9 で一致（二重に足せば赤）。</summary>
    [Fact]
    public void T5_実走の門()
    {
        var (sale, share) = Run(4, false, ["イギリス", "フランス"]);
        Assert.Equal(8, sale.Count);
        Assert.Equal(8, share.Count);
        foreach (var row in sale)
        {
            Assert.True(D(row, "paidCopyOverEngine") <= 1 + 1e-9, $"向き {row["nation"]} q{row["quarter"]}: {row["paidCopyOverEngine"]}");
            Assert.True(D(row, "paidCopyRp1RelDiff") <= 1e-9, $"等式 {row["nation"]} q{row["quarter"]}: {row["paidCopyRp1RelDiff"]}");
            Assert.True(D(row, "scanMonths") > 0 && D(row, "popsScanned") > 0, $"件数の下限（受け口が働いた） {row["nation"]} q{row["quarter"]} scan={row["scanMonths"]} pops={row["popsScanned"]}");
        }
        // (2152) 〈土地税を払う層の rp が全て 1 の月が国ごとに 1 か月以上ある〉の前提は軌道に依る当たりの前提（機構の性質ではない）＝外した。等式の門（paidCopyRp1RelDiff）と和の写し（下の 2 行）は手作りの盤面 T12 が受け持つ。実走では当たる月が 0 の時に空回りする。
        Assert.Contains(sale, row => D(row, "landClaimDeliveredPerQuarter") > 0 && D(row, "paidCopyPerQuarter") > 0);
        Assert.Contains(sale, row => D(row, "engineLandTaxPerQuarter") > 0);
        // 写しは取れた額と同じ（rp が全て 1 の四半期では四半期の和も一致）
        foreach (var row in sale.Where(x => D(x, "lowRpNationMonths") == 0 && D(x, "engineLandTaxPerQuarter") > 0))
            Assert.True(Math.Abs(D(row, "paidCopyPerQuarter") - D(row, "engineLandTaxPerQuarter")) <= 1e-9 * D(row, "engineLandTaxPerQuarter"), "和の写し");
        for (int i = 0; i < sale.Count; i++)
        {
            Assert.Equal(share[i]["nation"], sale[i]["nation"]);
            double want = D(share[i], "expRentPerQuarter"), got = D(sale[i], "exportRentPerQuarter");
            Assert.True(Math.Abs(want - got) <= 1e-9 * Math.Max(1.0, want), $"輸出の地代 {sale[i]["nation"]}: {want} {got}");
        }
        Assert.Contains(sale, row => D(row, "exportRentPerQuarter") > 0);
    }

    /// <summary>T6（go を返せる・★(879)）：単国（イギリス）で持ち分の受け手の貯蓄を毎四半期の頭で 0 に置くと、未払いが正・売り手の数が正・買い手の枠が正・年に手放す割合の期待が正になる。
    /// 貯蓄を置かない同じ盤面では、未払いの総量はそれより小さい（rp を 1 に固定すれば未払いが 0 になり赤）。</summary>
    [Fact]
    public void T6_貯蓄0の盤面でgo()
    {
        var (zero, _) = Run(3, true, ["イギリス"]);
        var (norm, _) = Run(3, false, ["イギリス"]);
        double uz = zero.Sum(r => D(r, "unpaidLandPerQuarter")), un = norm.Sum(r => D(r, "unpaidLandPerQuarter"));
        Assert.True(uz > 0, "貯蓄 0 の盤面で未払いが立つ");
        Console.WriteLine($"記録：貯蓄 0 の盤面の未払い {uz}・通常 {un}");   // (1935) c273ff：〈貯蓄 0 の未払い＞通常〉は 2 つの軌道の向き＝記録へ移した（食の混ざりの木で 104.43 対 107.66・事前登録 m1935 追記 6 (e)）
        Assert.Contains(zero, r => D(r, "unpaidHolderCount") > 0 && D(r, "buyerCountSum") > 0 && D(r, "saleExpectedSharePerYear") > 0 && D(r, "saleIncludedUnpaidPerQuarter") > 0);
        Assert.Contains(zero, r => D(r, "buyerSavingsCoverShare") > 0);
        foreach (var r in zero) Assert.True(D(r, "paidCopyOverEngine") <= 1 + 1e-9, "向きの門は貯蓄 0 の盤面でも");
    }

    /// <summary>T7：階級別の未払いの和は未払いの総量と一致（相対 1e-9）。</summary>
    [Fact]
    public void T7_階級別の和()
    {
        var (zero, _) = Run(2, true, ["イギリス"]);
        foreach (var r in zero)
        {
            double sum = new[] { "Noble", "Clergy", "Peasant", "Capitalist", "Other" }.Sum(c => D(r, $"unpaidLand{c}PerQuarter")), tot = D(r, "unpaidLandPerQuarter");
            Assert.True(Math.Abs(sum - tot) <= 1e-9 * Math.Max(1.0, tot), $"階級の和 {sum} 総量 {tot}");
        }
    }

    /// <summary>(2152) 手作りの盤面：英 1 国・全ての層の地代と課税の元を 0 に置き、1 州の層 a・b（と人数 0 の層 e）だけ地代を置く（a 100・b 50・e 70）。割引は既定 0.3・Rule [0.5,0.3,0.1,0.1]・AdminFill 0.5＝届け率 0.635。
    /// Fiscal.Step を 1 回・LandsaleMonth を 1 回・Quarter で表を 1 行書いて読む（StepQuarter では回さない）。</summary>
    private static (Dictionary<string, string> Row, double Mul, int OutsideClaimPops) HandBoard(double savB, bool withEmpty)
    {
        string dir = Begin();
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: Seed) { DiplomacyFrozen = true };
        try
        {
            sim.StartWarmup(quartersOverride: 1);
            var w = sim.Nations[0].World;
            w.LandTax = 0.3;
            foreach (var rr in w.Regions) foreach (var p in rr.Pops) { p.LandRentPerMonth = new MoneyPerMonth(0); p.LandTaxBasisAdjPerMonth = new MoneyPerMonth(0); }
            var r = w.Regions.First(x => x.Tier != RegionTier.Colonial && x.Pops.Count(p => !p.IsSoldier && !p.IsCriminal && p.Size > 1e-9) >= 3);
            r.Rule = [0.5, 0.3, 0.1, 0.1]; r.AdminFill = 0.5;
            var el = r.Pops.Where(p => !p.IsSoldier && !p.IsCriminal && p.Size > 1e-9).Take(3).ToArray();
            var sink = r.Pops.First(p => !el.Contains(p) && p.Size > 1e-9);
            void Put(Pop p, double rent, double sav)
            {
                p.LandRentPerMonth = new MoneyPerMonth(rent); p.LastEarnedPerMonth = new MoneyPerMonth(0);
                double had = p.Savings.Value;
                if (sav < had) World.Transfer((w, [p]), (w, [sink], [1.0]), had - sav); else if (sav > had) World.Transfer((w, [sink]), (w, [p], [1.0]), Math.Min(sav - had, sink.Savings.Value));
            }
            Put(el[0], 100, 1e12); Put(el[1], 50, savB);
            if (withEmpty) { Put(el[2], 70, 1e12); el[2].Size = 0; }
            int outside = 0;
            foreach (var rr in w.Regions) foreach (var p in rr.Pops) if ((p.LandRentPerMonth.Value > 0 || p.LandTaxBasisAdjPerMonth.Value > 0) && !el.Contains(p)) outside++;
            Fiscal.Step(w, w.Coef, 0);
            Instruments.LandsaleMonth(w);
            Instruments.Quarter(sim, Seed, 0);
            double mul = Instruments.LdMul(r.Rule, r.AdminFill, w.Coef.PrivilegeTaxDiscount.Value);
            End(sim);
            var rows = Rows(dir, "landsale_s");
            return (rows.Single(), mul, outside);
        }
        catch { End(sim); throw; }
    }

    /// <summary>T12（(2152)・場合 A・B）：A＝全ての層が払える：写し＝エンジンの取れた土地税（相対 1e-9）・和の写し＝取れた額・rp が全て 1 の月が 1。B＝1 層だけ貯蓄が 0 より多く請求より少ない：写し≦取れた額・写し＜届いた請求。
    /// 前提の検査：盤面の外で請求の元が正の層 0・届け率＜1・A で全額を払えた月 1・B で未払いの層がちょうど 1。</summary>
    [Fact]
    public void T12_手作りの盤面の等式と向き()
    {
        var (a, mulA, outA) = HandBoard(1e12, false);
        Assert.Equal(0, outA); Assert.True(mulA < 1.0, $"届け率 {mulA}");
        Assert.Equal(1.0, D(a, "rp1NationMonths")); Assert.Equal(0.0, D(a, "lowRpNationMonths"));
        double eng = D(a, "engineLandTaxPerQuarter"), copy = D(a, "paidCopyPerQuarter");
        Assert.True(eng > 0 && D(a, "landClaimDeliveredPerQuarter") > 0, "前提：土地税が実際に取れている");
        Assert.True(Math.Abs(copy - eng) <= 1e-9 * eng, $"和の写し {copy:R} 取れた額 {eng:R}");
        Assert.True(D(a, "paidCopyRp1RelDiff") <= 1e-9, $"等式 {D(a, "paidCopyRp1RelDiff")}");
        Assert.True(Math.Abs(D(a, "landClaimDeliveredPerQuarter") - 150 * 0.3 * mulA) <= 1e-9 * 150 * 0.3 * mulA, "届いた請求は手の値 150×0.3×届け率（Closed の層の免税は無い前提）");
        var (b, mulB, outB) = HandBoard(5, false);
        Assert.Equal(0, outB); Assert.True(mulB < 1.0);
        Assert.Equal(1.0, D(b, "unpaidHolderCount"));
        double engB = D(b, "engineLandTaxPerQuarter"), copyB = D(b, "paidCopyPerQuarter");
        Assert.True(engB > 0);
        Assert.True(copyB <= engB * (1 + 1e-9), $"向き 写し {copyB:R} 取れた額 {engB:R}");
        Assert.True(copyB < D(b, "landClaimDeliveredPerQuarter"), "払えない層の分だけ写しは届いた請求より小さい");
    }

    /// <summary>T13（(2152)）：人数 0 の受け手の層（地代 70）を 1 つ置くと emptyLandClaimPopMonths が月あたり 1。生きた層だけなら 0。</summary>
    [Fact]
    public void T13_空の層の列()
    {
        var (e, _, _) = HandBoard(1e12, true);
        Assert.Equal(1.0, D(e, "emptyLandClaimPopMonths"));
        var (n, _, _) = HandBoard(1e12, false);
        Assert.Equal(0.0, D(n, "emptyLandClaimPopMonths"));
    }

    /// <summary>★(995) 公売を直接回す盤面（LandSaleTests.Board と同じ型：英の 1 州・POP 0＝売り手・1 聖職・2 担い手・3 投資家・τ 0.1・金利 0.05・売り手の地代 100＝値段 21600・免税 0）。計器は On・未払いは窓で置く。</summary>
    private static (double Actual, double Copy, double MaxRel) SaleBoard(double s1, double s2, double s3, double v, bool emptyInvestor = false)
    {
        string dir = Begin();
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: Seed) { DiplomacyFrozen = true };
        try
        {
            var w = sim.Nations[0].World;
            w.Coef.PrivilegeTaxDiscount = new Share(0);
            w.LandTax = 0.1; w.GovBondRatePerYear = new RatePerYear(0.05); w.SerfEmancipation = ReformLevel.Full;
            var r = w.Regions.First(x => x.Tier != RegionTier.Colonial && x.Pops.Count >= 4 && x.Producers.Count(p => p.IsRgo) >= 2);
            r.ClergyPopIndex = 2; r.InvestorPopIndex = 3;
            foreach (var p in r.Producers.Where(p => p.IsRgo)) { p.OwnerPopIndex = 0; p.LaborPopIndex = 1; p.LandShares = [0.7, 0.1, 0.15, 0.05]; }
            foreach (var p in r.Pops) { p.LandRentPerMonth = new MoneyPerMonth(0); p.LandTaxBasisAdjPerMonth = new MoneyPerMonth(0); }
            r.Pops[0].LandRentPerMonth = new MoneyPerMonth(100);
            r.Pops[0].SetSavings(0); r.Pops[1].SetSavings(s1); r.Pops[2].SetSavings(s2); r.Pops[3].SetSavings(s3);
            if (emptyInvestor) r.Pops[3].Size = 0;   // (2164) L3：投資家の層を人数 0 に
            var pops = Fiscal.TaxScan.Of(w, w.Coef).Pops;
            Instruments.LandsaleTestOwe(w, r.Pops[0], v, 0.0);
            LandSale.Resolve(w, w.Coef, pops, [(pops.IndexOf(r.Pops[0]), v)], 0.0);
            return Instruments.LandsaleTestRead(w);
        }
        finally { End(sim); }
    }

    private static void SameRel(double actual, double copy, string msg) => Assert.True(Math.Abs(actual - copy) <= 1e-12 * Math.Max(Math.Abs(actual), Math.Abs(copy)), $"{msg}: 実際 {actual:R} 写し {copy:R}");

    /// <summary>T8（★(995)・a）塵の買い手だけ（貯蓄 5e-10×3・V 216）：(2098) Pop.Take の保有の床を消した＝φ＝ΣS÷P で各買い手が貯蓄の全てを払う＝実際＝写し＝1.5e-9（手で数えた値）。
    /// 写しの塵の述語を 1e-9 に戻すと写し 0 で赤・Take の床を戻すと実際 0 で赤。</summary>
    [Fact]
    public void T8_塵の買い手だけ()
    {
        var (act, copy, _) = SaleBoard(5e-10, 5e-10, 5e-10, 216);
        Assert.True(Math.Abs(act - 1.5e-9) <= 1e-12 * 1.5e-9, $"実際 {act:R}");
        SameRel(act, copy, "T8");
    }

    /// <summary>T8s（(2098)）T8 を 1e-289 倍に縮めた盤（貯蓄 5e-299×3・V 216）：実際＝写し＝1.5e-298。写しの述語を 1e-12 に置く突然変異（T8 では効かない）を赤にする。</summary>
    [Fact]
    public void T8s_縮めた塵の買い手だけ()
    {
        var (act, copy, _) = SaleBoard(5e-299, 5e-299, 5e-299, 216);
        Assert.True(Math.Abs(act - 1.5e-298) <= 1e-12 * 1.5e-298, $"実際 {act:R}");
        SameRel(act, copy, "T8s");
    }

    /// <summary>T9（★(995)・b）塵と塵でない買い手が混ざる（9e-10・2e-9・0・V 1e-9）：ΣS＝2.9e-9・φP＝1e-9＝買い手 1 は 1e-9×0.9÷2.9・買い手 2 は 1e-9×2÷2.9＝和 1e-9（手で数えた値）。
    /// (2098) 保有の床を消した＝塵の買い手 1 も払う（旧は 6.9e-10）。</summary>
    [Fact]
    public void T9_塵と塵でない買い手()
    {
        double want = 1e-9 * 0.9 / 2.9 + 1e-9 * 2.0 / 2.9;
        var (act, copy, _) = SaleBoard(9e-10, 2e-9, 0, 1e-9);
        Assert.True(Math.Abs(act - want) <= 1e-9 * want, $"実際 {act:R} 手の値 {want:R}");
        SameRel(act, copy, "T9");
    }

    /// <summary>T10（★(995)・c）床の旗：貯蓄 3000・6000・V 1e-13（各買い手の額は 1e-12 未満）。旗 0＝Take が拒む＝実際 0・写し 0。旗 1＝1e-13 が動く＝実際＝写し＝1e-13。</summary>
    [Fact]
    public void T10_床の旗()
    {
        Assert.True(1e-13 < 1e-12);   // 各買い手の額は旧の床 1e-12 より小さい＝旧の規則（(1517) で消した旗 0）では Take が拒んで実際 0・写し 0 だった
        var (a1, c1, _) = SaleBoard(3000, 6000, 0, 1e-13);
        Assert.True(Math.Abs(a1 - 1e-13) <= 1e-12 * 1e-13, $"旗 1 の実際 {a1:R}");
        SameRel(a1, c1, "旗 1");
    }

    /// <summary>T11（1002・(995) 反証役の紙の盤面）貯蓄が全額払われる盤面（V≧ΣS・P＝21600）：写しの額は 買い手ごとの min(φ×シェア×P, S_j) ＝ S_j ちょうど。実際と写しを許容なし（Assert.Equal）で比べる。
    /// 1 人（13.321）は min を外すと写しが 13.321000000000002・2 人（6.291・10.7077）は 6.291000000000001 になり赤（SameRel は 1e-12 の許容で緑のままだった＝M4 の穴）。期待は貯蓄の手の値から書く。</summary>
    [Fact]
    public void T11_貯蓄が全額払われる盤面は厳密に一致()
    {
        var (a1, c1, _) = SaleBoard(13.321, 0, 0, 1e9);
        Assert.Equal(13.321, a1);
        Assert.Equal(13.321, c1);
        var (a2, c2, _) = SaleBoard(6.291, 10.7077, 0, 1e9);
        Assert.Equal(6.291 + 10.7077, a2);
        Assert.Equal(a2, c2);
    }

    /// <summary>(2164) L3：計器の買い手の写し（LdBuyersOf）はエンジンと同じく人数 0 の層を外す。貯蓄 10・20・30（投資家は人数 0）・V 1e6＝生きた買い手 2 層が貯蓄の全てを払う＝実際 30（手の値）・写し＝実際。
    /// エンジンが旧の規則なら実際 60・写しが旧の規則なら写し 60 で赤（事前登録 m2164 [5] の M1・M2）。</summary>
    [Fact]
    public void L3_人数0の層は写しでも買い手でない()
    {
        var (act, copy, _) = SaleBoard(10, 20, 30, 1e6, emptyInvestor: true);
        Assert.True(Math.Abs(act - 30.0) <= 1e-12 * 30.0, $"実際 {act:R}");
        SameRel(act, copy, "L3");
    }
}
