using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(837) 線 c67ss：自給の段 1 の表 <c>subst_s</c>（読むだけ）の番人＝計器の不変条件。事前登録 measurements/m837_20261104_prereg_ss.txt の S1〜S4。
/// 期待は計器と別の出所から作る：D1・D2 は手で書いた表（S1）・農業労働の能力と売れた量は labor_s（エンジンの IsHumanLaborSupply を通る別の計器・S2）・
/// Q2 の材料は試験が POP から自前の式で数えた値（S4）。開幕の比（S3）の D1 の帯は紙の見積もり（0.884×0.89÷(0.7×1.10)＝1.02）から腕の前に置いた（D2 の帯 0.06 は助走を通した ident の生で読む＝下の注）。
/// 突然変異（使い捨ての木・measurements/m837_20261104_mutation.txt）：Mu1 能力を産出で読む・Mu4 較正の定数を 1.1 に戻す・Mu5 D1 の clamp を外す。</summary>
[Collection("Instruments")]
public class SubstInstrumentTests
{
    private static MultiNationSim Two(ulong seed)
        => new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: seed) { DiplomacyFrozen = true };

    internal static List<Dictionary<string, string>> Rows(string path, string? header)
    {
        var lines = System.IO.File.ReadAllLines(path);
        if (header is not null) Assert.Equal(header, lines[0]);
        var h = lines[0].Split('\t');
        var res = new List<Dictionary<string, string>>();
        foreach (var l in lines.Skip(1))
        {
            var c = l.Split('\t');
            Assert.Equal(h.Length, c.Length);
            var d = new Dictionary<string, string>();
            for (int i = 0; i < h.Length; i++) d[h[i]] = c[i];
            res.Add(d);
        }
        return res;
    }
    internal static double D(Dictionary<string, string> row, string col)
        => row[col] == "nan" ? double.NaN : double.Parse(row[col], System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>英仏を n 四半期回し、出力のフォルダを返す（計器は閉じる）。</summary>
    internal static (string Dir, MultiNationSim Sim) Run(ulong seed, int quarters, Action<MultiNationSim, int>? after = null, Action<MultiNationSim, int>? before = null)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_subst_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Two(seed);
        try
        {
            for (int q = 0; q < quarters; q++) { sim.StepQuarter(); before?.Invoke(sim, q); Instruments.Quarter(sim, seed, q); after?.Invoke(sim, q); }
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        return (dir, sim);
    }

    /// <summary>S1：D1・D2 の純関数を手の表と突き合わせる（能力の基準と産出の基準で値が違う表・clamp・産出 0 の枝）。</summary>
    [Fact]
    public void D1とD2は手の表のとおり()
    {
        Assert.Equal(0.7, Instruments.SubstD1(3, 10), 12);          // 能力 10 のうち 3 しか売れない＝売れ残り 0.7
        Assert.Equal(0.0, Instruments.SubstD1(12, 10), 12);         // 売れた量が能力を超えても負の売れ残りにしない（clamp）
        Assert.True(double.IsNaN(Instruments.SubstD1(5, 0)));       // 能力が 0＝nan
        Assert.Equal(1.0 - 3.0 / 3.3, Instruments.SubstD2(3, 3.3), 12);   // 産出の基準＝同じ売れた量でも売れ残りが小さい
        Assert.Equal(0.0, Instruments.SubstD2(5, 0), 12);           // 産出 0＝今の失業の式の Eps の枝と同じ 0
        Assert.Equal(0.0, Instruments.SubstD2(12, 10), 12);
        Assert.True(Instruments.SubstD1(3, 10) > Instruments.SubstD2(3, 3.3) + 0.5, "能力の基準と産出の基準が同じ値になっている");
        Assert.Equal(0.7 * 0.89 * 20000, Instruments.SubstDerived(0.7, 0.89, 20000), 9);
    }

    /// <summary>S2：英仏の 3 四半期。行の D1 が行の能力と売れた量から組んだ値に合い、国ごとの能力と売れた量の和が labor_s に合う（labor_s はエンジンの IsHumanLaborSupply を通る別の計器）。</summary>
    [Fact]
    public void 売れ残りは能力の基準で数え_国の和はlabor_sに合う()
    {
        var (dir, sim) = Run(1789UL, 3);
        var rows = Rows(System.IO.Path.Combine(dir, "subst_s1789.tsv"), Instruments.SubstHeaderText);
        Assert.NotEmpty(rows);
        int withCap = 0;
        foreach (var r in rows)
        {
            double cap = D(r, "farmCapPerMonth"), sold = D(r, "farmSoldPerMonth"), prod = D(r, "farmProducedPerMonth");
            double d1 = D(r, "unsoldD1Share"), d2 = D(r, "unsoldD2Share");
            if (cap > 0)
            {
                withCap++;
                double want = Math.Clamp(1.0 - sold / cap, 0.0, 1.0);
                Assert.True(Math.Abs(d1 - want) <= 1e-6, $"D1 が能力の基準でない {r["nation"]} {r["region"]} q{r["quarter"]}：{d1} ≠ {want}");
            }
            else Assert.True(double.IsNaN(d1));
            double want2 = prod > 1e-9 ? Math.Clamp(1.0 - sold / prod, 0.0, 1.0) : 0.0;
            Assert.True(Math.Abs(d2 - want2) <= 1e-6, $"D2 が産出の基準でない {r["nation"]} {r["region"]} q{r["quarter"]}：{d2} ≠ {want2}");
        }
        Assert.True(withCap > rows.Count / 2, $"能力の正の行が少ない {withCap}/{rows.Count}");
        // 国ごと・四半期ごとの和＝labor_s（列 farmCapPerMonth・farmSoldPerMonth）
        var lab = Rows(System.IO.Path.Combine(dir, "labor_s1789.tsv"), null);
        int matched = 0;
        foreach (var l in lab)
        {
            double capL = D(l, "farmCapPerMonth"), soldL = D(l, "farmSoldPerMonth");
            var mine = rows.Where(r => r["nation"] == l["nation"] && r["quarter"] == l["quarter"]).ToList();
            double capS = mine.Sum(r => D(r, "farmCapPerMonth")), soldS = mine.Sum(r => D(r, "farmSoldPerMonth"));
            Assert.True(Math.Abs(capS - capL) <= 1e-6 * Math.Max(1, Math.Abs(capL)), $"能力の和が labor_s と違う {l["nation"]} q{l["quarter"]}：{capS} ≠ {capL}");
            Assert.True(Math.Abs(soldS - soldL) <= 1e-6 * Math.Max(1, Math.Abs(soldL)), $"売れた量の和が labor_s と違う {l["nation"]} q{l["quarter"]}：{soldS} ≠ {soldL}");
            if (capL > 0) matched++;
        }
        Assert.True(matched >= 3, $"labor_s と突き合わせた行が少ない {matched}");
    }

    /// <summary>S3：開幕の比。(2104) c315ss 自給を先に（台帳 A114）で割合の基準（開幕の割合 0.7）が消えた＝旧の〈自給率 0.7 の州で D1÷名目が 0.90〜1.15〉は旧の規則の較正の番人なので、
    /// 新しい規則の性質へ書き換えた：開幕の四半期に農家の層のいる州の大半で自給の割合（subRateWeighted＝α）が 1（労働が足りる）・D2 の導いた自給は D1 より小さい（旧の番人から残る性質）。</summary>
    [Fact]
    public void 開幕の比はD1で1に近くD2では遠い()
    {
        var (dir, _) = Run(1789UL, 1);
        var rows = Rows(System.IO.Path.Combine(dir, "subst_s1789.tsv"), Instruments.SubstHeaderText);
        double d1 = 0, d2 = 0; int n = 0, full = 0;
        foreach (var r in rows)
        {
            if (!(D(r, "subPopK") > 0) || double.IsNaN(D(r, "derivedD1PerMonth"))) continue;
            d1 += D(r, "derivedD1PerMonth"); d2 += D(r, "derivedD2PerMonth"); n++;
            if (D(r, "subRateWeighted") == 1.0) full++;
        }
        Assert.True(n >= 5, $"農家の層のいる州の行が少ない {n}");
        Assert.True(full >= 0.9 * n, $"開幕に労働の足りる州が少ない {full}/{n}");
        Assert.True(d2 < d1, $"D2 の導いた自給が D1 以上 {d2} ≥ {d1}");
    }

    /// <summary>S4：Q2 の材料（人頭税の請求・所得税の上界・地代の受け手別の和・必要量の値）が、試験が POP から自前の式で数えた値に合う。</summary>
    [Fact]
    public void Q2の材料は試験がPOPから数えた値に合う()
    {
        // 試験が盤面を置く（Quarter を呼ぶ前）：人頭税の段を正にし、閉鎖階級と兵士の POP にも Subsistence を置く＝人頭税の対象の述語（平民だけ）が効く盤面にする（突然変異 Mu8 の穴を塞ぐ）
        var (dir, sim) = Run(1789UL, 2, before: (s, q) =>
        {
            if (q != 1) return;
            foreach (var n0 in s.Nations)
            {
                n0.World.PollTax = 0.5;
                // (2104) c315ss 閉鎖階級と兵士の POP に割合の基準を置く盤面は消した＝自給の割合は毎月の頭が農家の層にだけ書く（基準の欄が無い）
            }
        });   // 最後の四半期の世界の状態は Quarter を呼んだ直後と同じ（計器は何も書き換えない）
        var rows = Rows(System.IO.Path.Combine(dir, "subst_s1789.tsv"), Instruments.SubstHeaderText).Where(r => r["quarter"] == "1").ToList();
        int checkedRows = 0; double pollAll = 0, incAll = 0, othersAll = 0, valueAll = 0, closedSubPop = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; string nat = Instruments.NameOf(w);
            foreach (var reg in w.Regions)
            {
                var row = rows.FirstOrDefault(r => r["nation"] == nat && r["region"] == reg.Name);
                if (row is null) continue;
                double poll = 0, inc = 0, others = 0, farmers = 0, subPop = 0;
                foreach (var p in reg.Pops)
                {
                    double rent = Math.Max(0, p.LandRentPerMonth.Value);
                    if (p.SubsistenceShare > 0)   // (2104) c315ss 担い手＝その月の自給の割合 α＞0 の層
                    {
                        subPop += p.Size; farmers += rent;
                        if (!p.IsCommoner) closedSubPop += p.Size;
                        if (w.PollTax > 1e-9 && p.IsCommoner && !p.IsCriminal) poll += w.Coef.PollTaxRate * w.CostPriceLevel * w.PollTax * p.Size;
                        inc += w.TaxRate.Value * Math.Max(0, p.LastEarnedPerMonth.Value);
                    }
                    else others += rent;
                }
                Assert.True(Math.Abs(D(row, "pollClaimPerMonth") - poll) <= 1e-6 * Math.Max(1, poll), $"人頭税の請求が違う {nat} {reg.Name}");
                Assert.True(Math.Abs(D(row, "incomeTaxUpperPerMonth") - inc) <= 1e-6 * Math.Max(1, inc), $"所得税の上界が違う {nat} {reg.Name}");
                Assert.True(Math.Abs(D(row, "rentToOthersPerMonth") - others) <= 1e-6 * Math.Max(1, others), $"他の層の地代が違う {nat} {reg.Name}");
                Assert.True(Math.Abs(D(row, "rentToFarmersPerMonth") - farmers) <= 1e-6 * Math.Max(1, farmers), $"担い手の地代が違う {nat} {reg.Name}");
                Assert.True(Math.Abs(D(row, "subPopK") - subPop) <= 1e-6 * Math.Max(1, subPop), $"担い手の人数が違う {nat} {reg.Name}");
                // 必要量の値＝担い手の人数×主食の名目の必要量の和×必要量で重み付けた主食の値段（試験が Catalog と市場から自前で組む）
                double need = 0, pw = 0, pn = 0;
                for (int g = 0; g < Math.Min(reg.Markets.Length, Catalog.Goods.Length); g++)
                    if (Catalog.Goods[g].Tier == GoodTier.Staple) { need += Catalog.Goods[g].BaseNeed; pw += Catalog.Goods[g].BaseNeed * reg.Markets[g].Price; pn += Catalog.Goods[g].BaseNeed; }
                double value = subPop * need * (pn > 0 ? pw / pn : 0);
                Assert.True(Math.Abs(D(row, "stapleNeedValuePerMonth") - value) <= 1e-6 * Math.Max(1, value), $"主食の必要量の値が違う {nat} {reg.Name}");
                Assert.True(Math.Abs(D(row, "stapleNeedPerCapita") - need) <= 1e-9, "主食の名目の必要量が違う");
                pollAll += poll; incAll += inc; othersAll += others; valueAll += value; checkedRows++;
            }
        }
        Assert.True(checkedRows >= 10, $"突き合わせた行が少ない {checkedRows}");
        Assert.True(valueAll > 0 && (pollAll > 0 || incAll > 0 || othersAll > 0), "材料が全て 0＝何もしない計器で緑にならない");
        Assert.True(pollAll > 0, "人頭税の請求が全て 0＝述語（平民だけ）の試験にならない");
        Assert.Equal(0.0, closedSubPop);   // (2104) c315ss 担い手は農家の層だけ（平民）＝閉鎖階級と兵士は担い手にならない（旧の盤面の述語の試験は置けない）
    }

    /// <summary>(2104) c315ss 自給を先に（台帳 A114）の列 ss*（段 2 の焼きの列 s2* と段 3-0 の列 s3* は機構ごと消えたので、その試験〔段 2 の列・s3 の 6 本〕をこの 1 本へ書き換えた）。
    /// 計器は自分で農家の層・作物の行・需要の門・製法の鎖を組む＝エンジンの食べた量（州の LastSubsistenceOutput）と計器の α×ĥ×N が合う。平年の州（ĥ＝1・α＝1）では食べた量＝必要 N（世帯の主食の分を作る）。
    /// 何もしない実装（割合の基準のまま＝食べた量が必要の 0.7 前後）では ĥ＝1 の行で食べた量÷必要＝1 が立たない（突然変異 M12・M11 と同じ向き）。</summary>
    [Fact]
    public void 自給を先にの列は計器とエンジンを並べる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_substss_" + Guid.NewGuid().ToString("N"));
        var sim = Two(1791UL);
        sim.StartWarmup(quartersOverride: 1);
        Instruments.Configure(dir, "*");
        try { for (int q = 0; q < 3; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1791UL, q); } }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        var rows = Rows(System.IO.Path.Combine(dir, "subst_s1791.tsv"), Instruments.SubstHeaderText).Where(r => r["quarter"] != "0" && D(r, "ssNeedInst") > 0).ToList();
        Assert.True(rows.Count >= 20, $"農家の層のいる州が少ない {rows.Count}");
        int full = 0;
        foreach (var r in rows)
        {
            double a = D(r, "ssAlpha"), hh = D(r, "ssHhat"), need = D(r, "ssNeedInst"), eatE = D(r, "ssEatenEngine"), eatI = D(r, "ssEatenInst");
            Assert.InRange(a, 0.0, 1.0);
            Assert.True(Math.Abs(D(r, "ssFoodNeedEngine") / need - 1.0) <= 0.2, "その月の必要と四半期の末の必要が桁で違う");
            Assert.True(Math.Abs(eatE - eatI) <= 1e-9 * Math.Max(1.0, eatI), $"食べた量が計器とエンジンで違う {eatE} vs {eatI}");
            Assert.True(D(r, "ssLstarInst") > 0, "要る労働が 0");
            Assert.True(D(r, "ssSurplusInst") >= 0 && D(r, "ssOverlap") >= 0);
            Assert.InRange(D(r, "ssLandInst"), 0.0, 1.0);
            if (a == 1.0 && hh == 1.0) { full++; double fn = D(r, "ssFoodNeedEngine"); Assert.True(Math.Abs(eatE / fn - 1.0) <= 1e-9, $"平年で食べた量が必要と違う {eatE}/{fn}"); }
        }
        Assert.True(full >= 10, $"平年で労働の足りる州が少ない {full}");
    }
}
