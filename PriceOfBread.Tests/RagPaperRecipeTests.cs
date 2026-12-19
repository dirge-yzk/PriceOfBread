using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

// (2068) c305rp 紙の作り方のデータ：ぼろ布製紙の投入は麻だけ（新しい綿布を買わない＝欧州の早い紙は使い古しの亜麻と麻のぼろから漉いた）。
// R1：作り手の投入の並びに綿布が無く、麻がある（データの番人）。
// R2：麻が余り綿布が手に入らない盤（全ての州で綿布の作り手と、ぼろ布製紙の他に綿布を読む作り手を外し、綿布の在庫 0・麻の在庫を積む）で 1 四半期回すと、
//     どの州にも綿布の需要が立たず（ぼろ布製紙が綿布を注文しない）、ぼろ布製紙の作り手の材料の充足（LastMaterialFill＝労働を除く投入の届いた比の最小）が 1 に近い。
//     期待値は盤から決まる＝綿布を読む者を全て外したので需要 0・麻は需要の何倍も積んだので届いた比 1（エンジンの式から写さない）。
public class RagPaperRecipeTests
{
    private const string Rag = "ぼろ布製紙";

    [Fact]
    public void R1_ぼろ布製紙の投入は麻だけで綿布を読まない()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var rag = sim.World.Regions.SelectMany(r => r.Producers).Where(p => p.RecipeName == Rag).ToList();
        Assert.True(rag.Count >= 1, "ぼろ布製紙の作り手が居ない");
        foreach (var p in rag)
        {
            Assert.Equal(Catalog.PaperId, p.GoodId);
            Assert.DoesNotContain(p.Inputs, i => i.GoodId == Catalog.CottonClothId);
            // 紙 1 あたりの繊維（ぼろ）の量は旧の麻 0.6＋綿布 0.4 と同じ 1.0＝出典で直すまで量は変えない（事前登録 m2068 の形）。
            var hemp = Assert.Single(p.Inputs, i => i.GoodId == Catalog.HempId);
            Assert.Equal(1.0, hemp.QtyPerOutput);
        }
    }

    [Fact]
    public void R2_綿布の無い州でぼろ布製紙は綿布を注文せず麻で充足する()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var w = sim.World;
        int removed = 0;
        foreach (var r in w.Regions)
        {
            // 綿布の作り手・綿布を読む他の作り手・麻を読む他の作り手（帆布ほか）を外す＝綿布と麻の需要はぼろ布製紙だけが立てうる盤。
            removed += r.Producers.RemoveAll(p => p.GoodId == Catalog.CottonClothId
                || (p.RecipeName != Rag && p.Inputs.Any(i => i.GoodId == Catalog.CottonClothId || i.GoodId == Catalog.HempId)));
            r.Markets[Catalog.CottonClothId].Stock = 0;
            r.Markets[Catalog.HempId].Stock = 1e7;
        }
        Assert.True(removed >= w.Regions.Count, $"外した作り手 {removed}（盤が綿布の作り手を持っていない）");
        sim.Run(1);
        // 3 つの条件を全て数えてから判定する＝突然変異ごとにどの条件で赤かを 1 つずつ読める（反証役の指摘・事前登録 m2068 の追記 2）。
        var fails = new System.Collections.Generic.List<string>();
        double clothDemand = w.Regions.Sum(r => r.Markets[Catalog.CottonClothId].LastDemand);
        if (!(clothDemand <= 1e-9)) fails.Add($"[C1] 綿布の需要 {clothDemand:G6}（ぼろ布製紙の他に綿布を読む者は居ない盤）");
        var rag = w.Regions.SelectMany(r => r.Producers).Where(p => p.RecipeName == Rag && p.Output > 0).ToList();
        // C0 も数えてから判定する（追記 3：C0 で先に止まると C1 の赤が読めない）。C2 は記録の条件（追記 3：Output>0 の絞りは届かなかった作り手を外すので、材料の欠けでは赤にならない）。
        if (rag.Count < 1) fails.Add("[C0] 計画のあるぼろ布製紙の作り手が居ない");
        // (2074) C2 は値を数えて Assert の文に書き添えるだけ＝fails に足さない（事前登録 m2074 の 4.・μ1 で C2 は赤にならず拘束が無い＝追記 3 の規則の適用）。
        // (2074) 名の〈麻で充足する〉は C0（産出のある作り手が居る）で間接に見るだけ＝C2 は記録・麻の量は R1 が守る（腕の前の反証役の低 1）。
        string c2Note = rag.Count < 1 ? "" : $" [C2 記録] ぼろ布製紙の材料の充足の最小 {rag.Min(p => p.LastMaterialFill):G6}（麻を積んだ盤）";
        // 麻で充足した＝麻を実際に注文した（麻を読む者はぼろ布製紙だけの盤＝需要が 0 なら麻を読んでいない）。
        double hempDemand = w.Regions.Sum(r => r.Markets[Catalog.HempId].LastDemand);
        if (!(hempDemand > 0)) fails.Add($"[C3] 麻の需要 {hempDemand:G6}（ぼろ布製紙が麻を注文していない）");
        Assert.True(fails.Count == 0, string.Join(" / ", fails) + c2Note);
    }
}
