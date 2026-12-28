using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 merchm_s・craftm_s（測りの枝だけ）：短い実走で、手取り＝拾った部分の和・荷の仕入れ値の帳が閉じ、計器を点けても世界は同じビットで進む。わざと別の書き手を足すと、ずれの列に出る。</summary>
[Collection("Instruments")]
public class MerchMonthInstrumentTests
{
    private static double D(IReadOnlyDictionary<string, string> r, string k) => double.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture);

    private static (MultiNationSim Sim, List<Dictionary<string, string>> M, List<Dictionary<string, string>> C) Run(bool on, int quarters, Action<MultiNationSim, int>? poke = null)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mm_" + System.Guid.NewGuid().ToString("N"));
        if (on) { Instruments.Configure(dir, "*"); Instruments.SelectTables("merchm_s,craftm_s"); }
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("清")], seed: 1789UL);
        try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); if (on) Instruments.Quarter(sim, 1789UL, q); poke?.Invoke(sim, q); } }
        finally { if (on) { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); } }
        if (!on) return (sim, [], []);
        return (sim, Rows("merchm_s1789.tsv"), Rows("craftm_s1789.tsv"));
        List<Dictionary<string, string>> Rows(string f)
        {
            var l = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, f)); var h = l[0].Split('\t');
            return l.Skip(1).Select(x => { var v = x.Split('\t'); Assert.Equal(h.Length, v.Length); return h.Zip(v).ToDictionary(p => p.First, p => p.Second); }).ToList();
        }
    }

    [Fact]
    public void 実走で手取りの内訳と荷の帳が閉じ世界は変わらない()
    {
        var bare = Run(false, 8).Sim; var (sim, m, c) = Run(true, 8);
        Assert.Equal(Of(bare), Of(sim));
        Assert.True(m.Count > 200 && c.Count > 200, $"行 {m.Count}・{c.Count}");
        foreach (var r in m)
        {
            double scale = System.Math.Abs(D(r, "margin")) + D(r, "cutLot") + D(r, "back") + D(r, "comm") + 1e-9;
            Assert.True(System.Math.Abs(D(r, "resid")) / scale < 1e-9, $"商人の手取りのずれ {r["region"]} {r["quarter"]}-{r["month"]} {r["resid"]}／{scale}");
            Assert.True(System.Math.Abs(D(r, "ledgerGap")) / (D(r, "costB") + D(r, "cargoNew") + 1e-9) < 1e-9, $"荷の帳のずれ {r["region"]} {r["ledgerGap"]}");
            Assert.True(System.Math.Abs(D(r, "marginCalc") - D(r, "margin")) <= 1e-9 * scale, $"流通の取り分 {r["marginCalc"]}・{r["margin"]}");
            Assert.True(System.Math.Abs(D(r, "billNew") - D(r, "cargoNew")) <= 1e-9 * (D(r, "cargoNew") + 1e-9), $"手形 {r["billNew"]}・荷 {r["cargoNew"]}");
            Assert.Equal("0", r["unknownRef"]);
        }
        foreach (var r in c) Assert.True(System.Math.Abs(D(r, "resid")) / (D(r, "salesHome") + D(r, "salesExport") + System.Math.Abs(D(r, "net")) + 1e-9) < 1e-9, $"職人の手取りのずれ {r["region"]} {r["resid"]}");
        // 月の並び：1〜3 が同じ数ずつ（最後の月だけ、まだ閉じていない）・前の月の終わりの荷＝次の月の頭の荷
        foreach (var g in m.GroupBy(r => r["region"]))
        {
            var l = g.OrderBy(r => int.Parse(r["quarter"]) * 3 + int.Parse(r["month"])).ToList();
            for (int i = 1; i < l.Count; i++) { if (int.Parse(l[i]["quarter"]) * 3 + int.Parse(l[i]["month"]) != int.Parse(l[i - 1]["quarter"]) * 3 + int.Parse(l[i - 1]["month"]) + 1) continue; Assert.Equal(l[i - 1]["costEnd"], l[i]["costB"]); Assert.Equal(l[i - 1]["cargoNew"], l[i]["cargoPrev"]); }
        }
        Assert.Equal(["1", "2", "3"], m.Select(r => r["month"]).Distinct().Order());
        Assert.True(m.Sum(r => D(r, "cargoNew")) > 0 && m.Sum(r => D(r, "soldCost")) > 0 && m.Sum(r => D(r, "restThin")) > 0 && m.Sum(r => D(r, "handsEng") + D(r, "handsBur")) > 0 && c.Sum(r => D(r, "salesHome")) > 0, "前提：荷・売り・休ませた行・手を挙げた人が在る");
        double named = m.Sum(r => D(r, "comm")), sea = m.Sum(r => D(r, "freight")), rest = m.Sum(r => System.Math.Abs(D(r, "otherInc")) + System.Math.Abs(D(r, "runOther")));
        Assert.True(named > 0 && sea > 0 && m.Sum(r => D(r, "exportCost")) > 0 && rest < 0.01 * (named + sea), $"名札：口銭 {named}・運賃 {sea}・名の付かない入り {rest}");
        Assert.Contains(m, r => r["topLossGood"] != "-" && D(r, "topLoss") > 0); Assert.Contains(m, r => r["topCargoPrevGood"] != "-" && D(r, "topCargoPrev") <= D(r, "cargoPrev") * (1 + 1e-9));
        Assert.All(m, r => Assert.Equal("0", r["month"] == "1" ? r["restThin"] : r["restIdle"]));   // 輸入の無い行を休ませるのは四半期の 2・3 か月目の清算・順番待ちは 1 か月目の清算だけ
        static (double, double)[] Of(MultiNationSim s) => s.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops).Select(p => (p.Size, p.Savings.Value)).ToArray();
    }

    /// <summary>計器の知らない所で商人の稼ぎの欄へ 7 を書くと、その月のその州の行だけが、ちょうど 7 ずれる。</summary>
    [Fact]
    public void 知らない書き手はずれの列に出る()
    {
        string name = ""; double size = 0;
        var (_, m, _) = Run(true, 5, (sim, q) => { if (q != 2) return; var r = sim.Nations[1].World.Regions.First(x => x.MerchantPop is { Size: > 1e-6 }); name = r.Name; size = r.MerchantPop!.Size; r.MerchantPop!.EarnedPerMonth += new MoneyPerMonth(7); });
        var bad = m.Where(r => System.Math.Abs(D(r, "resid")) > 1).ToList();
        var one = Assert.Single(bad); Assert.Equal(name, one["region"]); Assert.Equal("2", one["quarter"]); Assert.Equal("3", one["month"]); Assert.Equal(7, D(one, "resid"), 1e-6); Assert.True(size > 0);
    }
}
