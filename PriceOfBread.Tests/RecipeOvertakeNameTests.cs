using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1995) c287nt：追い越しの知らせの名は読み口 Catalog.RecipeLabel から読む（〈従来の製法〉〈旧製法〉の字は出ない）・職人の作り手の鍵は〈工房〉（作者 12-17「労働者-工場なら、職人-工房が対になって良い」）。
/// 盤面は試験の中で置く（州の作り手を入れ替えて LogRecipeTransitions を呼ぶ）。期待の字は作者の答え（A109「鯨油が良い」）と発見の表の行の名のリテラルで書く（口から作らない）。</summary>
public class RecipeOvertakeNameTests
{
    static (Simulation sim, World w, Region r) Board(params Producer[] ps)
    {
        var multi = new MultiNationSim([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in multi.Nations) n.TelemetryEnabled = false;
        multi.StepQuarter();
        var sim = multi.Nations[0];
        var w = sim.World;
        var r = w.Regions.Find(x => x.Producers.Count > 0)!;
        foreach (int g in ps.Select(p => p.GoodId).Distinct().ToArray()) r.Producers.RemoveAll(p => p.GoodId == g);
        r.Producers.AddRange(ps);
        r.RecipeTransitionFlags = new byte[Catalog.Goods.Length];
        w.PendingLog.Clear();
        return (sim, w, r);
    }

    static void Log(Simulation sim)
        => typeof(Simulation).GetMethod("LogRecipeTransitions", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);

    static Producer P(int g, string key, double output) => new() { GoodId = g, RecipeName = key, Productivity = 1, Output = output, Scale = 1 };

    /// <summary>N1：鍵が空の旧の作り手（灯油・発見の行なし）が追い越されると、旧の名は財の基本の作り方の名〈鯨油〉。〈従来の製法〉の字は出ない。</summary>
    [Fact]
    public void N1_鍵が空の旧の作り手の名は財の基本の作り方の名()
    {
        int g = Catalog.LampOilId;
        Assert.True(Catalog.DiscoveryRowOf(g, "") < 0 && Catalog.DiscoveryRowOf(g, "石油ケロシン") >= 0, "前提：灯油の鍵が空の行は発見の行を持たず、石油ケロシンは持つ");
        var (sim, w, _) = Board(P(g, "", 1), P(g, "石油ケロシン", 10));
        Log(sim);
        var rec = w.PendingLog.Records.Single(x => x.Form == EventForm.RecipeOvertook);
        Assert.Equal("石油ケロシン", (string)rec.Args[1]);
        Assert.Equal("鯨油", (string)rec.Args[2]);
        Assert.DoesNotContain("従来の製法", rec.Text);
        Assert.Contains("鯨油を上回った", rec.Text);
    }

    /// <summary>N2：工房（旧の職人）の作り手が追い越されると、旧の名は〈工房〉。</summary>
    [Fact]
    public void N2_工房の作り手が追い越されると旧の名は工房()
    {
        int g = Catalog.LampOilId;
        var (sim, w, _) = Board(P(g, Improvement.ArtisanRecipeName, 1), P(g, "石油ケロシン", 10));
        Log(sim);
        var rec = w.PendingLog.Records.Single(x => x.Form == EventForm.RecipeOvertook);
        Assert.Equal("工房", (string)rec.Args[2]);
        Assert.DoesNotContain("職人を上回った", rec.Text);
    }

    /// <summary>N3：発見の行を持つ鍵が空の作り手（鋼＝転炉鋼）が新製法の時、新の名は今と同じ字（発見の表の行の名）。</summary>
    [Fact]
    public void N3_発見の行の基本の作り手の新の名は行の名のまま()
    {
        int g = Catalog.SteelId;
        int row = Catalog.DiscoveryRowOf(g, "");
        Assert.True(row >= 0 && Catalog.DiscoveryRowOf(g, "坩堝鋼") < 0, "前提：鋼の鍵が空の行は発見の行（転炉鋼）・坩堝鋼は旧の側");
        var (sim, w, _) = Board(P(g, "坩堝鋼", 1), P(g, "", 10));
        Log(sim);
        var rec = w.PendingLog.Records.Single(x => x.Form == EventForm.RecipeOvertook);
        Assert.Equal("転炉鋼", (string)rec.Args[1]);
        Assert.Equal(Catalog.Discoveries[row].Name, (string)rec.Args[1]);
        Assert.Equal("坩堝鋼", (string)rec.Args[2]);
    }

    /// <summary>N5：別の財の発見の行で開く作り方（鋼の骨組み＝転炉鋼の行）も新しい側に数える。⚠突然変異：自分の行だけで分ける→両方が古い側になり知らせが出ない。</summary>
    [Fact]
    public void N5_別の財の行で開く作り方も新しい側に数える()
    {
        int g = Catalog.BuildingId;
        var frame = P(g, "鋼の骨組み", 10); frame.OpenedByRow = Catalog.DiscoveryRowNamed("転炉鋼");
        Assert.True(frame.DiscoveryRow < 0 && frame.OpenedByRow >= 0, "前提：鋼の骨組みは自分の行を持たない");
        var (sim, w, _) = Board(P(g, "", 1), frame);
        Log(sim);
        var rec = w.PendingLog.Records.Single(x => x.Form == EventForm.RecipeOvertook);
        Assert.Equal(("鋼の骨組み", "木造"), ((string)rec.Args[1], (string)rec.Args[2]));
    }

    /// <summary>N6：新しい作り方が 2 つある時、新の名も旧の名も作った量が最大の物（並びの順ではない）。⚠突然変異：並びの最初の名を取る→〈鋳鉄の骨組みが木造を上回った〉になる。</summary>
    [Fact]
    public void N6_新の名と旧の名は作った量が最大の作り方()
    {
        int g = Catalog.BuildingId;
        var frame = P(g, "鋼の骨組み", 5); frame.OpenedByRow = Catalog.DiscoveryRowNamed("転炉鋼");
        Assert.True(P(g, "鋳鉄の骨組み", 1).OpeningRow >= 0 && P(g, "煉瓦造", 1).OpeningRow < 0, "前提：鋳鉄の骨組みは新しい側・煉瓦造は古い側");
        var (sim, w, _) = Board(P(g, "", 1), P(g, "煉瓦造", 3), P(g, "鋳鉄の骨組み", 2), frame);
        Assert.All(w.Regions, r => Assert.Equal(r.Producers.Count, r.Producers.Select(p => (p.GoodId, p.RecipeName)).Distinct().Count()));   // 1 つの州に同じ作り方の作り手は 1 つ＝最大の作り手が最大の作り方
        Log(sim);
        var rec = w.PendingLog.Records.Single(x => x.Form == EventForm.RecipeOvertook);
        Assert.Equal(("鋼の骨組み", "煉瓦造"), ((string)rec.Args[1], (string)rec.Args[2]));
    }

    /// <summary>N7：比べるのは作った量そのもの（規模は能力を通して入っている）。⚠突然変異：規模をもう 1 度掛ける→作った量が少ないのに知らせが出る。</summary>
    [Fact]
    public void N7_規模を二重に掛けない()
    {
        int g = Catalog.LampOilId;
        var kerosene = P(g, "石油ケロシン", 5); kerosene.Scale = 10;
        var (sim, w, _) = Board(P(g, "", 6), kerosene);
        Log(sim);
        Assert.DoesNotContain(w.PendingLog.Records, x => x.Form == EventForm.RecipeOvertook);
        kerosene.Output = 7;
        Log(sim);
        Assert.Single(w.PendingLog.Records, x => x.Form == EventForm.RecipeOvertook);
    }

    /// <summary>N4：世界が作る職人の作り手の鍵は〈工房〉で、工房の判定（Improvement.ColumnOf が -1）と職人の没落の数えが新しい鍵で働く。</summary>
    [Fact]
    public void N4_工房の鍵で工房の判定と職人の没落の数えが働く()
    {
        var multi = new MultiNationSim([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        int seen = 0;
        foreach (var r in multi.Nations[0].World.Regions)
            foreach (var p in r.Producers)
            {
                Assert.NotEqual("職人", p.RecipeName);
                if (p.RecipeName != "工房") continue;
                seen++;
                Assert.Equal(-1, Improvement.ColumnOf(p));
            }
        Assert.True(seen >= 4, $"前提：工房の作り手が少ない（{seen}）");

        int g = Catalog.ClothingId;
        var artisan = P(g, "工房", 10); var factory = P(g, "", 1);
        var (sim, w, r0) = Board(artisan, factory);
        bool Ruined(EventRecord x) => x.Form == EventForm.ArtisansRuined && x.Text.Contains(r0.Name + "：");   // 盤を置いた州だけ（ほかの州は開幕の工房の減りで本物の知らせが出る）
        Log(sim);   // 工房が過半（10/11）
        Assert.DoesNotContain(w.PendingLog.Records, Ruined);
        artisan.Output = 1; factory.Output = 10;
        Log(sim);   // 工房が 1/4 未満（1/11）
        var rec = w.PendingLog.Records.Single(Ruined);
        Assert.Equal(Catalog.Goods[g].Name, (string)rec.Args[0]);
    }
}
