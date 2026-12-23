using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(328) 流れG ①：労働力の財に並ぶ動力の別レシピの自己費用を生産性の比で割る器
/// （<see cref="Simulation.ApplyRecipeCostFollowsProductivity"/>・★(331) 点火・c201fc で旗 RecipeCostFollowsProductivity を焼き込み）の番人。旗 0 の世界の代わりは、播種の自己費用の手の表（動力の割り前の値）と、器をもう 1 回かけた世界。
/// 期待は式の写しでなく**手で書いた表**（レシピ→自己費用の播種の値と生産性の比。値は goods.json の productivity と Simulation.cs のレシピの字面から人が読んだ物＝
/// 実装の計算とは別の出所）と、作者の原則（同一生産コスト辺りの産出能力＝自己費用×生産性が人力と同じ）の関係で書く。</summary>
public class RecipeCostTests
{
    static Simulation Seed(Coefficients c) =>
        new(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName("イギリス"), Seed = 1, Coef = c }, new NullAgent());

    static Producer? Find(Region r, int good, string recipe) => r.Producers.Find(p => p.GoodId == good && p.RecipeName == recipe);

    [Fact]
    public void 動力のレシピの自己費用は生産性の比で割られ_手で書いた表と一致する()
    {
        var on = Seed(new Coefficients());
        var rOn = on.World.Regions[0];
        // (レシピ, 財, 播種の自己費用, 生産性の比＝人が goods.json とレシピの字面から読んだ値)
        var table = new (string Recipe, int Good, double Mc0, double Ratio)[]
        {
            ("畜力", Catalog.LaborId, 0.35, 1.3), ("蒸気機関", Catalog.LaborId, 0.35, 2.0), ("電動", Catalog.LaborId, 0.35, 2.5), ("水車", Catalog.LaborId, 0.40, 1.1),
        };
        foreach (var (recipe, good, mc0, ratio) in table)
        {
            var b = Find(rOn, good, recipe);
            Assert.True(b is not null, $"{Catalog.Goods[good].Name}の{recipe}が無い");
            Assert.Equal(mc0 / ratio, b!.MarginalCost, 12);        // 自己費用÷生産性の比（播種の値は手の表）
            Assert.Equal(ratio, b.Productivity / Find(rOn, Catalog.LaborId, "")!.Productivity, 12);   // 生産性の比は表のとおり（生産性は触らない）
        }
        // 会計の恒等が成り立たない物（職人・工場の別レシピ）が動かないことは下の〈動くのは労働力の動力レシピだけ〉が全州で見る
        // 作者の原則（同一生産コスト辺りの産出能力）：播種の自己費用が同じ 0.35 の動力は、自己費用×生産性が人力と同じ（= 同じ費用で出る産出が生産性に比例）
        var human = Find(rOn, Catalog.LaborId, "")!;
        Assert.Equal(0.35, human.MarginalCost, 12);   // 基準レシピ（人力）は動かない
        foreach (var name in new[] { "畜力", "蒸気機関", "電動" })
        {
            var p = Find(rOn, Catalog.LaborId, name)!;
            Assert.Equal(human.MarginalCost * human.Productivity, p.MarginalCost * p.Productivity, 9);
        }
        // 蒸気の動力は、ゲート1で自己費用が人力の半分（0.175）= 構造的に高かった側が解ける
        Assert.True(Find(rOn, Catalog.LaborId, "蒸気機関")!.MarginalCost < human.MarginalCost);
    }

    [Fact]
    public void 器は投入と生産性を触らない()
    {
        var sim = Seed(new Coefficients());
        var ps = sim.World.Regions[0].Producers;
        var before = ps.Select(p => (p.Productivity, p.Inputs.Select(i => (i.GoodId, i.QtyPerOutput)).ToArray())).ToArray();
        Simulation.ApplyRecipeCostFollowsProductivity(ps);   // 播種で 1 回・ここで 2 回目＝自己費用はさらに割られるが投入と生産性は動かない
        for (int j = 0; j < ps.Count; j++)
        {
            Assert.Equal(before[j].Productivity, ps[j].Productivity);
            Assert.Equal(before[j].Item2, ps[j].Inputs.Select(i => (i.GoodId, i.QtyPerOutput)).ToArray());
        }
        var steam = Find(sim.World.Regions[0], Catalog.LaborId, "蒸気機関")!;
        Assert.Equal(0.35 / 2.0 / 2.0, steam.MarginalCost, 12);   // 2 回目の分（手の算術）
    }

    [Fact]
    public void 器が動かすのは労働力の動力レシピだけ_人力と一次産品と工場の別レシピと職人と基準の無い財は動かない()
    {
        var on = Seed(new Coefficients());
        int moved = 0, rgoSeen = 0, noBaseSeen = 0, factoryAltSeen = 0, artisanSeen = 0;
        for (int i = 0; i < on.World.Regions.Count; i++)
        {
            var a = on.World.Regions[i].Producers;
            var cost0 = a.Select(p => p.MarginalCost).ToArray();   // 播種の後（1 回目の器の後）の自己費用
            var prod0 = a.Select(p => p.Productivity).ToArray();
            Simulation.ApplyRecipeCostFollowsProductivity(a);      // 器をもう 1 回かける＝動く物だけが動く
            for (int j = 0; j < a.Count; j++)
            {
                Assert.Equal(prod0[j], a[j].Productivity);
                bool changed = cost0[j] != a[j].MarginalCost;
                if (changed) moved++;
                // 期待は構築とは別の出所＝財の名前（労働力）とレシピの名前
                var g = Catalog.Goods[a[j].GoodId];
                bool power = a[j].GoodId == Catalog.LaborId && a[j].RecipeName.Length > 0;
                if (a[j].IsRgo) rgoSeen++;
                if (a[j].RecipeName.Length > 0 && g.Tier == GoodTier.Service && a[j].GoodId != Catalog.LaborId) noBaseSeen++;
                if (a[j].RecipeName.Length > 0 && a[j].RecipeName != Improvement.ArtisanRecipeName && g.Tier != GoodTier.Service && !a[j].IsRgo) factoryAltSeen++;
                if (a[j].RecipeName == Improvement.ArtisanRecipeName) artisanSeen++;
                if (changed) Assert.True(power, $"動力でないのに自己費用が動いた：{g.Name}/{a[j].RecipeName}");
                if (!power) Assert.Equal(cost0[j], a[j].MarginalCost);
            }
        }
        Assert.True(moved > 0 && rgoSeen > 0 && noBaseSeen > 0 && factoryAltSeen > 0 && artisanSeen > 0, $"前提の確認：動いた{moved}・一次産品{rgoSeen}・基準の無い財{noBaseSeen}・工場の別レシピ{factoryAltSeen}・職人{artisanSeen}");
        // 教育の生産者は基準が無い＝動かない（(2213) 教師 0.4・聖職者は 1 人の手間が教師と同じになる 1.0）
        foreach (var p in on.World.Regions[0].Producers.FindAll(p => p.GoodId == Catalog.EducationId)) Assert.Equal(p.LaborPopIndex == on.World.Regions[0].ClergyPopIndex ? 1.0 : 0.4, p.MarginalCost, 12);
    }

    [Fact]
    public void 賦存の高い州でも動力の比は表のとおり_資源の州の基準レシピの賦存に影響されない()
    {
        // 反証役の点検（高）：旧の形は〈同じ財の基準レシピの賦存後の生産性〉で割ったので、資源の工場財（陶磁器・鋼・絹織物…）の州で比が 1/3.5 になった。
        // 動力は労働力の財（資源でない）だけを見るので、賦存の州（長崎・上海・ドレスデン・バーミンガム…）でも自己費用×生産性は人力と同じ。全国の開幕の州を通す。
        int regions = 0; var bad = new List<string>();
        foreach (var n in WorldData.Nations())
        {
            var sim = new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = n, Seed = 1, Coef = new Coefficients() }, new NullAgent());
            foreach (var r in sim.World.Regions)
            {
                var human = Find(r, Catalog.LaborId, "");
                if (human is null) continue;
                regions++;
                foreach (var (name, ratio) in new[] { ("畜力", 1.3), ("蒸気機関", 2.0), ("電動", 2.5) })
                {
                    var p = Find(r, Catalog.LaborId, name);
                    if (p is null || System.Math.Abs(p.MarginalCost - 0.35 / ratio) > 1e-12) bad.Add($"{n.Name}/{r.Name}/{name}");
                }
            }
        }
        Assert.True(regions > 100, $"州 {regions}＝テストにならない");
        Assert.True(bad.Count == 0, $"表と違う動力 {bad.Count}：" + string.Join("・", bad.Take(12)));
    }

    [Fact]
    public void 共有世界の植民地格の州も蒸気の動力の自己費用が畳まれる_PromoteColonyToRegion_の経路()
    {
        // 構築の経路が複数（BuildProvince／PromoteColonyToRegion）＝どれかが呼びを落とすと一部の州だけ畳まれない。BuildProvince は上のテスト（単国）が通す。
        // ⚠MultiNationSim の coef 引数は、開幕の国の州の播種（cfg.ToScenario が新しい係数を作る）には届かず、植民地格の州の昇格（w.Coef）にだけ届く
        //   ＝この経路の番人は植民地格の州を見る。開幕の国の州を共有世界で畳むには POB_COEF（Coefficients の構築時に読む）を使う。
        var sim = new MultiNationSim(WorldData.Nations(), 1, _ => new UtilityAgent(), new Coefficients());
        int colonial = 0; var notFolded = new List<string>();
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                if (r.Tier != RegionTier.Colonial) continue;
                var steam = Find(r, Catalog.LaborId, "蒸気機関");
                if (steam is null) continue;
                colonial++;
                if (System.Math.Abs(steam.MarginalCost - 0.175) > 1e-12) notFolded.Add(r.Name);
            }
        Assert.True(colonial > 20, $"植民地格の州 {colonial}＝テストにならない");
        Assert.True(notFolded.Count == 0, $"畳まれていない植民地格の州 {notFolded.Count}/{colonial}：" + string.Join("・", notFolded.Take(12)));
    }
}
