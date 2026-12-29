using System.Collections.Generic;
using System.IO;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(418) 日用品の自給（00-CE2 案 B）の番人（事前登録 measurements/ce_20261019_prereg.txt の D1〜D8）。
/// 農家の手仕事を実の生産者の行（<c>RecipeName</c>＝〈家内工業〉・8 財＝(2001) でビールと蒸留酒を酒へ畳んで 7 財・(2080) で製材を足した・(2087) で紙〈木 2.0〉を足した＝9 財）にする規則（旗 <c>HouseholdProductionEnabled</c> は (811) で焼き込み＝常に建つ）。期待値は本体の表（<c>Simulation.HouseholdGoods</c> と財の表の投入）から作らず、
/// 下の手書きの表（財→財の表の投入と量＝工場の連鎖の最後の一段・(418) 追記3 の形 ③）と、職人の工房の手計算の値（衣料の生産性 1.8×7×0.6・自己費用 0.35）で書く（同語反復にしない）。
/// 機構と不変条件の番人であって、創発の主張（手仕事の産出の割合・日用品の充足）は成績表と計器 <c>house_s</c> が見る。
/// 本土の州は 1 国の Simulation の構築（下の <c>Nation</c>）・昇格した植民地の州は MultiNationSim の構築（下の <c>Multi</c>）で建つ。
/// ★点検後の形：財の表の投入に農業労働力を最後の投入として足す（RGO と同じ規則に載せる）。
/// ⚠突然変異（それぞれ赤になることを確かめた）：投入 1 本の入れ替え（衣料の染料→塩）／担い手を農民から貴族へ／FacilityBuildScore の述語を外す／職人の比 0.6 を 0.5 に／農業労働力の投入を外す／FindFactory の述語を外す。</summary>
public class HouseholdProductionTests
{
    /// <summary>本土の州だけの 1 国の世界。</summary>
    private static World Nation(NationConfig cfg)
        => new Simulation(cfg.ToScenario(41, sharedWorld: true), new NullAgent()).World;

    private static IEnumerable<World> Worlds()
    {
        yield return Nation(NationConfig.Britain());
        yield return Nation(NationConfig.France());
    }

    private static MultiNationSim Multi()
        => new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };

    /// <summary>手書きの表（産出 1 単位あたり・財の表の factory の投入を見て手で書いた＝工場の連鎖の最後の一段）。</summary>
    private static readonly (int Good, (int In, double Q)[] Inputs)[] Expected =
    [
        (Catalog.ClothingId,      [(Catalog.CottonClothId, 0.5), (Catalog.DyeId, 0.25)]),   // (2161) c330r2 0.25 刻み（線 2）
        (Catalog.FurnitureId,     [(Catalog.LumberId, 0.5), (Catalog.LeatherId, 0.25)]),
        (Catalog.PreservedMeatId, [(Catalog.MeatId, 0.5), (Catalog.FlourId, 0.25), (Catalog.SaltId, 0.125)]),   // (2161) c330r2 0.25 刻み・塩は名指しの 0.125（旧 0.6・0.2688・0.05）・★(493) G11：塩漬けに塩を足した（小麦粉 0.3→0.2688・塩 0.05＝費用中立・家内工業の行は工場の連鎖の最後の一段を写す）
        (Catalog.DriedFishId,     [(Catalog.FishId, 2.25), (Catalog.SaltId, 0.125)]),   // (2161) c330r2 0.25 刻み・塩は名指しの 0.125（旧 2.2・0.2）・(1917) c269mt 漁獲の歩留まり
        (Catalog.LiquorId,        [(Catalog.WheatId, 0.5)]),   // (2001) c288sk ビールと蒸留酒を酒へ畳んだ（基本の作り方〈醸造所〉の麦 0.5）
        (Catalog.CheeseId,        [(Catalog.LivestockId, 0.5)]),
        (Catalog.LeatherGoodsId,  [(Catalog.LeatherId, 0.5), (Catalog.FurId, 0.25), (Catalog.DyeId, 0.25)]),
        (Catalog.LumberId,        [(Catalog.TimberId, 1.0)]),   // (2080) c308lm 手挽きの製材（建設の輪の入口・財の表の製材所と同じ木 1.0）
        (Catalog.PaperId,         [(Catalog.TimberId, 2.0)]),   // (2087) c309wp 手漉きの紙（楮・三椏・竹の繊維を木で表す・財の表の木材パルプ製紙〈木 1.404＋硫酸＋ソーダ灰〉と違う投入）
    ];

    private static void AssertHomeRows(Region r)
    {
        var rows = r.Producers.Where(p => p.RecipeName == "家内工業").ToList();
        Assert.Equal(9, rows.Count);   // (2001) c288sk 8→7   // (2080) c308lm 7→8＝製材を足した   // (2087) c309wp 8→9＝紙を足した
        for (int k = 0; k < Expected.Length; k++)
        {
            var row = rows[k];
            Assert.Equal(Expected[k].Good, row.GoodId);
            Assert.Equal(Expected[k].Inputs.Length + 1, row.Inputs.Count);   // 原料＋農業労働力 1 本
            for (int j = 0; j < Expected[k].Inputs.Length; j++)
            {
                Assert.Equal(Expected[k].Inputs[j].In, row.Inputs[j].GoodId);
                Assert.Equal(Expected[k].Inputs[j].Q, row.Inputs[j].QtyPerOutput);
            }
            // 工場の労働力・高度労働力は雇わない。農業労働力は RGO の行と同じ量（手書きの 0.4＝自家農家の産出 1 単位あたり）を最後の 1 本で買う
            Assert.DoesNotContain(row.Inputs, i => i.GoodId == Catalog.LaborId || i.GoodId == Catalog.AdvLaborId);
            Assert.Equal(Catalog.FarmLaborId, row.Inputs[^1].GoodId);
            Assert.Equal(Expected[k].Good == Catalog.PreservedMeatId ? 2.0 : Expected[k].Good == Catalog.DriedFishId ? 1.3 : 0.4, row.Inputs[^1].QtyPerOutput);   // (1917) c269mt 加工肉・干物は加工の手間（手書き 2.0・1.3）・他は 0.4
            // 担い手＝所有者＝農民
            Assert.Equal(row.LaborPopIndex, row.OwnerPopIndex);
            Assert.Equal(PopClass.Peasant, r.Pops[row.LaborPopIndex].ClassId);
            Assert.False(row.BuysLabor); Assert.False(row.IsRgo);
            Assert.Equal(1.0, row.Scale); Assert.Equal(30.0, row.Output); Assert.Equal(0.35, row.MarginalCost); Assert.Equal(0.0, row.RentShare.Value);   // 自己費用は職人と同じ 0.35（手書き）
        }
        Assert.Equal(1.8 * 7.0 * 0.6, rows[0].Productivity, 12);   // 衣料の生産性＝手計算 1.8×7×0.6
    }

    [Fact]
    public void 職人の比と自己費用は手書きの値のまま()
    {
        Assert.Equal(0.6, Simulation.HandcraftProductivityRatio);
        Assert.Equal(0.35, Simulation.HandcraftSelfCost);
        Assert.Equal("家内工業", Simulation.HouseholdRecipeName);
    }

    [Fact]
    public void 手仕事の行は既存の行の後ろに連続して入る()
    {
        int regions = 0;
        foreach (var w in Worlds())
            foreach (var r in w.Regions)
            {
                regions++;
                int first = r.Producers.FindIndex(p => p.RecipeName == "家内工業");
                Assert.True(first > 0, "手仕事の行が無い／先頭にある");
                // 手仕事の行は既存の行の後ろ（先頭の個体〔FindProducer の規約〕は変わらない）＝最初の手仕事の行より後ろは、末尾の〈教会の学校〉（(2213) 台帳 A148）と〈消毒の診療〉の 2 行を除いて全て手仕事の行
                Assert.Equal("教会の学校", r.Producers[^2].RecipeName); Assert.Equal("消毒の診療", r.Producers[^1].RecipeName);
                Assert.All(r.Producers.Skip(first).SkipLast(2), p => Assert.Equal("家内工業", p.RecipeName));
            }
        Assert.True(regions > 10, "前提が崩れた：州が少ない");
    }

    [Fact]
    public void 本土の全ての州に家内工業の行が手書きの表どおりに入る()
    {
        int regions = 0;
        foreach (var w in Worlds()) foreach (var r in w.Regions) { regions++; AssertHomeRows(r); }
        Assert.True(regions > 10);
    }

    [Fact]
    public void 昇格した植民地の州にも同じ家内工業の行が入る()
    {
        // 昇格した植民地の州〔MultiNationSim が建てる〕にも行が入る＝行を持つ州の数が本土の州だけの世界（Worlds）より多いことで確かめる。
        var sim = Multi();
        int on = 0;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
            if (r.Producers.Any(p => p.RecipeName == "家内工業")) { on++; AssertHomeRows(r); }
        int offCount = 0;
        foreach (var w in Worlds()) foreach (var r in w.Regions) if (r.Producers.Any(p => p.RecipeName == "家内工業")) offCount++;
        Assert.True(on - offCount > 10, $"前提が崩れた：増える植民地の州が少ない（本土 {offCount} → {on}）");
    }

    [Fact]
    public void 職人の行は括り出した定数でも手計算の値のまま()
    {
        int seen = 0;
        foreach (var w in Worlds())
            foreach (var r in w.Regions)
                foreach (var p in r.Producers.Where(p => p.RecipeName == Improvement.ArtisanRecipeName && p.GoodId == Catalog.ClothingId))
                {
                    seen++;
                    Assert.Equal(1.8 * 7.0 * 0.6, p.Productivity, 12);
                    Assert.Equal(0.35, p.MarginalCost); Assert.Equal(30.0, p.Output); Assert.Equal(1.0, p.Scale);
                }
        Assert.True(seen > 5, "前提が崩れた：職人の衣料の行が少ない");
    }

    [Fact]
    public void 発見の門は1で眠らず国営の工場の候補からは外れる()
    {
        int seen = 0;
        foreach (var w in Worlds())
            foreach (var r in w.Regions)
            {
                var def = r.Producers.First(p => p.GoodId == Catalog.ClothingId && p.RecipeName != "家内工業" && p.RecipeName != Improvement.ArtisanRecipeName);   // 比較の相手＝同じ財の既定の行
                foreach (var row in r.Producers.Where(p => p.RecipeName == "家内工業"))
                {
                    seen++;
                    Assert.Equal(1.0, Discovery.Gate(r, row));
                    Assert.Equal((byte)0, EconomyStep.SleepState(r, row, w.Coef));
                    Assert.True(double.IsNaN(UtilityAgent.FacilityBuildScore(w, r, row).Score));
                }
                Assert.False(double.IsNaN(UtilityAgent.FacilityBuildScore(w, r, def).Score), "前提が崩れた：既定の行まで候補外（NaN の理由が述語でなくなった）");
            }
        Assert.True(seen > 10);
    }

    [Fact]
    public void 国営の工場の動詞が掴む個体は手仕事の行にならない()
    {
        int checkedGoods = 0;
        foreach (var w in Worlds())
        {
            var r = w.Regions[0];
            foreach (var gid in new[] { Catalog.ClothingId, Catalog.LiquorId, Catalog.CheeseId })
            {
                var def = r.Producers.First(p => p.GoodId == gid && p.RecipeName != "家内工業" && p.RecipeName != Improvement.ArtisanRecipeName);
                Assert.NotEqual("家内工業", World.FindFactory(r, gid)!.RecipeName);
                // 既定の行の門を閉じても（未発見の産地の扱い）、動詞は手仕事の行へ付け替わらない＝門が閉じた既定の行（または職人）を返す
                int row = def.SiteRow; bool found = def.SiteFound;
                def.SiteRow = 0; def.SiteFound = false;
                try { Assert.NotEqual("家内工業", World.FindFactory(r, gid)!.RecipeName); checkedGoods++; }
                finally { def.SiteRow = row; def.SiteFound = found; }
            }
        }
        Assert.Equal(6, checkedGoods);
    }

    [Fact]
    public void 短い走行は完走し産出は有限で保存の往復が一致する()
    {
        var sim = Multi();
        sim.StartWarmup();
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        double homeOut = 0; int rows = 0;
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                foreach (var p in r.Producers)
                {
                    Assert.True(double.IsFinite(p.Output) && p.Output >= 0 && double.IsFinite(p.Scale), $"産出が有限でない: 財 {p.GoodId} {p.RecipeName}");
                    if (p.RecipeName == "家内工業") { rows++; homeOut += p.Output; }
                }
                Assert.All(r.Pops, p => Assert.True(double.IsFinite(p.Size) && double.IsFinite(p.Savings.Value)));
            }
        Assert.True(rows > 80);
        Assert.True(homeOut > 0, "手仕事の行がまったく産まない：前提が崩れた");
        using var ms1 = new MemoryStream();
        SaveGame.Save(sim, ms1);
        ms1.Position = 0;
        var sim2 = SaveGame.Load(ms1);
        using var ms2 = new MemoryStream();
        SaveGame.Save(sim2, ms2);
        Assert.Equal(ms1.ToArray(), ms2.ToArray());
        int again = 0;
        foreach (var n in sim2.Nations) foreach (var r in n.World.Regions) again += r.Producers.Count(p => p.RecipeName == "家内工業");
        Assert.Equal(rows, again);
    }
}
