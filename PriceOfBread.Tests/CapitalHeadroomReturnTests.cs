using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1581) c179hr 外資の余地を核の収益の 1 本へ（設計 design_abolish_techind_1202.md の段 7・旗 CapitalHeadroomFromReturn）。
/// 事前登録 measurements/m1581_20261204_prereg_hr.txt の G1・G2・G4。盤面は試験の中で置く。旗は試験の中で 1 に置く（既定に依らない）。
/// 期待は手計算のリテラルか別の出所（計器が自分で数えた値・World.MeanIndustrialization）から作る。</summary>
[Collection("Instruments")]   // G4a が Instruments の静的な切り替えを触る
public class CapitalHeadroomReturnTests
{
    private static Simulation Britain() => new(NationConfig.Britain().ToScenario(41), new NullAgent());

    // ---- G1 国の平均だけを動かしても余地は動かない ------------------------------------------------------------
    [Fact]
    public void G1_旗1は国の平均の工業化度だけを動かしても余地が動かない()
    {
        var w = Britain().World; var c = w.Coef; var r = w.Region;
        c.CapitalHeadroomFromReturn = 1;
        r.Industrialization = 0.5; r.OldVintageCapital = 0; r.StrandedVintage = 0;
        double mean0 = w.MeanIndustrialization, h0 = CapitalMarket.Headroom(c, w);
        // 旧世代と座礁を同じ量だけ足す＝総量（国の平均が読む）は +2・稼働の量（設備の収益が読む＝Ind+Old−Stranded）は同じ
        foreach (var x in w.Regions) { x.OldVintageCapital += 2.0; x.StrandedVintage += 2.0; }
        double mean1 = w.MeanIndustrialization, h1 = CapitalMarket.Headroom(c, w);
        Assert.True(mean1 - mean0 >= 1.9, $"対照：国の平均が動いていない（{mean0:R}→{mean1:R}）");
        Assert.True(h0 > 0, $"前提が崩れた：余地が 0（首都の州が適格でない）");
        Assert.Equal(h0, h1, 12);
        // 対照：同じ盤面の旧の式は平均どおりに動く（手計算 max(0, 4−平均)）
        c.CapitalHeadroomFromReturn = 0;
        Assert.Equal(Math.Max(0, 4.0 - mean1), CapitalMarket.Headroom(c, w), 12);
        Assert.True(Math.Abs(Math.Max(0, 4.0 - mean1) - Math.Max(0, 4.0 - mean0)) >= 1.0, "対照：旧の式の余地が盤面の上で動かない");
    }

    // ---- G2 設備の収益を動かすと余地が動く --------------------------------------------------------------------
    [Fact]
    public void G2_旗1は設備の収益のハードルが上がると余地が下がり_収益が無ければ0()
    {
        var w = Britain().World; var c = w.Coef; var r = w.Region;
        c.CapitalHeadroomFromReturn = 1;
        r.Industrialization = 0.5; r.OldVintageCapital = 0; r.StrandedVintage = 0;
        foreach (var x in w.Regions) { x.CrowdingPremium = 0; x.FinancialHeat = 0; }
        double mean0 = w.MeanIndustrialization;
        double hLow = CapitalMarket.Headroom(c, w);
        foreach (var x in w.Regions) x.CrowdingPremium = 0.05;   // ハードル +0.075（押し出しの重み 1.5）
        double hMid = CapitalMarket.Headroom(c, w);
        foreach (var x in w.Regions) x.CrowdingPremium = 1e3;    // ハードル≫粗の収益＝どの州も持ち分 0（手計算）
        double hZero = CapitalMarket.Headroom(c, w);
        Assert.Equal(mean0, w.MeanIndustrialization, 15);   // 対照：国の平均は動かしていない
        Assert.True(hLow > 0 && hLow < 4.0, $"前提が崩れた：余地が (0, 4) の外（{hLow:R}）＝持ち分が 0 か 1 に張り付いている");
        Assert.True(hMid < hLow, $"ハードルを上げても余地が下がらない（{hLow:R}→{hMid:R}）＝余地が設備の収益を読んでいない");
        Assert.Equal(0.0, hZero);
    }

    // ---- G4b 計器の数えはエンジンの旧と新の値と一致 -----------------------------------------------------------
    [Fact]
    public void G4b_計器の旧と新の数えはエンジンの余地の旗0と旗1に一致()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], 1789, _ => new NullAgent());
        int differ = 0, checkedN = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; var c = w.Coef;
            w.Region.CrowdingPremium = 0.02; w.Region.OldVintageCapital += 0.3; w.Region.StrandedVintage += 0.1;
            var h = Instruments.HdroomCount(w, c);
            c.CapitalHeadroomFromReturn = 0;
            Assert.Equal(CapitalMarket.Headroom(c, w), h.Old, 12);
            Assert.Equal(Math.Max(0, c.CapitalIndTarget - w.MeanIndustrialization), h.Old, 12);
            c.CapitalHeadroomFromReturn = 1;
            Assert.Equal(CapitalMarket.Headroom(c, w), h.New, 12);
            Assert.True(h.Eligible >= 1, $"前提が崩れた：{w.Region.Name} に適格の州が無い");
            if (Math.Abs(h.Old - h.New) > 1e-3) differ++;
            checkedN++;
        }
        Assert.Equal(3, checkedN);
        Assert.True(differ >= 1, "対照：旧と新が全ての国で同じ（盤面が旗を区別しない）");
    }

    // ---- G4a 通しの走りで hdroom_s の行はエンジンが使った余地と一致 --------------------------------------------
    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void G4a_hdroom_sの行はエンジンが使った余地を旗の側の列で写す(double flag)
    {
        const int Quarters = 3;
        var coef = new Coefficients { CapitalHeadroomFromReturn = flag };
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_hdroom_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], 1789, _ => new NullAgent(), coef) { DiplomacyFrozen = true };
            try { for (int q = 0; q < Quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
            finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "hdroom_s1789.tsv"));
            Assert.Equal(Instruments.HdroomHeaderText, lines[0]);
            var h = lines[0].Split('\t'); int C(string k) => Array.IndexOf(h, k);
            int rows = 0, differ = 0;
            foreach (var l in lines.Skip(1))
            {
                var r = l.Split('\t');
                double D(string k) => double.Parse(r[C(k)], System.Globalization.CultureInfo.InvariantCulture);
                Assert.Equal(flag, D("flag"));
                double sel = flag > 0 ? D("headroomNew") : D("headroomOld");
                double want = sel * D("absorb"), got = D("headroomUsedAbs");
                Assert.True(Math.Abs(want - got) <= 1e-9 * Math.Max(1.0, Math.Abs(want)), $"行 {l}：エンジンの余地 {got:R} ≠ 計器の旗の側×吸収 {want:R}");
                Assert.True(Math.Abs(D("ret") - (got * D("gate") + D("policyTerm"))) <= 1e-9 * Math.Max(1.0, Math.Abs(D("ret"))), $"行 {l}：ret が余地×門＋金利の項でない");
                if (Math.Abs(D("headroomOld") - D("headroomNew")) > 1e-3) differ++;
                rows++;
            }
            Assert.True(rows >= 3 * Quarters, $"対照：hdroom_s の行が {rows}（3 国×{Quarters} 四半期＝{3 * Quarters} 未満）");
            Assert.True(differ >= 1, "対照：旧と新の列が全ての行で同じ（旗を区別しない）");
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
