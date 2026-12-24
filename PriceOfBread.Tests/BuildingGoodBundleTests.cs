using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (550) 線 fb：工場の建屋の財（建造物）と、建設の資材の束の〈建造物＋機械〉の 2 枠。事前登録 <c>measurements/fb550_20261025_prereg.txt</c>。
/// 束は 2 枠（建造物＋機械）・作り手は全ての州に 5 本（既定の木造＋煉瓦造・鋳鉄の骨組み・鋼の骨組み・鉄筋コンクリート造）。(2092) c310bg で旗 BuildingGoodBundle を旗ごと焼き込んだ（旗 0 の半分の試験は消し・旧の鋼の束は最小の世界の分岐と 4 枠の律速だけが残る）。
/// 期待は本体の式の写しでなく<b>手の値</b>で書く（参照価格は Runner の <c>refprice</c> の出力・量は事前登録の数字）。係数は Scenario.Coef に差す（州の構築時に届く＝IvfInitialValuesTests の先例）。
/// </summary>
public class BuildingGoodBundleTests
{
    private static Simulation Make(NationConfig cfg, Action<Coefficients> set, ulong seed = 41)
    {
        var sc = cfg.ToScenario(seed, sharedWorld: true);
        var co = new Coefficients();
        set(co);
        typeof(Scenario).GetProperty(nameof(Scenario.Coef))!.SetValue(sc, co);
        return new Simulation(sc, new NullAgent());
    }

    private static Region CapitalRegion(World w) => w.Regions.First(r => r.CapitalEnabled && r.InvestorPopIndex >= 0);

    private static double RefCost(Producer p) => Catalog.FactoryVa + p.Inputs.Sum(i => i.QtyPerOutput * Catalog.RefPrices[i.GoodId]);

    // ---------------------------------------------------------------- 財・旗・量の既定（手の値）

    [Fact]
    public void 建造物の財は末尾129で_投入と損耗と参照価格は手の値()
    {
        Assert.InRange(Catalog.BuildingId, 0, Catalog.Goods.Length - 1);      // (555 追記2) 番号の末尾固定は書かない（他の線が財を足すと赤になる）。名前と投入で引く
        var g = Catalog.Goods[Catalog.BuildingId];
        Assert.Equal("建造物", g.Name);
        Assert.True(g.NonTradeable);                                   // 建屋は運べない
        Assert.Equal(0.0, g.BaseNeed);                                 // 家計の需要は無い（買い手は建設の束だけ）
        Assert.Equal(0.00168, g.WearRatePerMonth);                     // 年 2%（作者の答え「推奨で」）
        Assert.Equal(2, g.Inputs.Length);
        Assert.Equal(1.0, g.Inputs.Single(i => i.GoodId == Catalog.LumberId).QtyPerOutput);
        Assert.Equal(0.25, g.Inputs.Single(i => i.GoodId == Catalog.LimestoneId).QtyPerOutput);   // (2144) c324rs 0.15→0.25（作り方の量の 0.25 刻み・事前登録 m2144 2 節）
        // 参照価格の手の値（(2144) の作り方の量の刻みで 1.273→1.327・事前登録 m2144 の 3-1）は記録（他の線が製材・石灰石の費用を動かすと赤になる固定は書かない）
        // 既存の財の番号は動かない（末尾に足しただけ）
        Assert.True(Catalog.SodaAshId < Catalog.BuildingId && Catalog.LumberId < Catalog.BuildingId && Catalog.LimestoneId < Catalog.BuildingId);
    }

    [Fact]
    public void 量は事前登録のとおり_鋼の束の量は動かしていない()
    {
        var c = new Coefficients();
        Assert.Equal(2.3969, c.ConsBuilding);
        Assert.Equal(0.15, c.ConsMachine);
        Assert.Equal((1.0, 0.15, 0.4, 0.5), (c.ConsSteel, c.ConsMachine, c.ConsCement, c.ConsLumber));
    }

    /// <summary>建造物の組の参照価格の合計÷鋼の組の参照の合計が手の比 1.026463 に（相対で 0.02% 以内）合う（(2144) c324rs：旧は 1＝費用中立の較正・作り方の量の 0.25 刻みで建造物の参照が上がり、PrivateIndPerConstruction・FactoryMaterialFrac・巨大建造物の BuildUnits の参照の組は 2.6% 重くなる＝記録）。
    /// 期待は係数の量×参照価格の手の和（生きた RefPrices から）で作り、<c>BundleRef</c> の呼び戻しと突き合わせる。</summary>
    [Fact]
    public void 建造物の組の参照価格の合計は鋼の組と揃い_BundleRefは建造物の組()
    {
        double[] rp = Catalog.RefPrices;
        double steelSet = 1.0 * rp[Catalog.SteelId] + 0.15 * rp[Catalog.MachineryId] + 0.4 * rp[Catalog.CementId] + 0.5 * rp[Catalog.LumberId];
        double buildSet = 2.3969 * rp[Catalog.BuildingId] + 0.15 * rp[Catalog.MachineryId];
        Assert.True(steelSet > 3 && buildSet > 3);
        // (2144) c324rs 作り方の量の 0.25 刻み（費用中立の逆算はしない＝設計 root1221_recipestep.md 2 節）：建造物の組÷鋼の組＝手の比 1.026463（直した道具 refprice_paper.py の 3.8279363÷3.72925・事前登録 m2144 追記 4）。旧は 1 の 0.02% 以内（費用中立の旧の規則）
        Assert.True(Math.Abs(buildSet / steelSet / 1.026463 - 1.0) < 2e-4, $"建造物の組÷鋼の組が手の比 1.026463 から 0.02% を超えて離れた（{buildSet} 対 {steelSet}）");
        Assert.Equal(buildSet, EconomyStep.BundleRef(new Coefficients()), 9);           // 建造物の組
    }

    // ---------------------------------------------------------------- 作り手：全ての州に 5 本

    [Fact]
    public void 作り手は全ての州に5本_入力と門の印は手の値()
    {
        var on = Make(NationConfig.Britain(), c => { });
        int castRow = Catalog.DiscoveryRowNamed("鋳鉄の骨組み"), bessemerRow = Catalog.DiscoveryRowNamed("転炉鋼"), rcRow = Catalog.DiscoveryRowNamed("鉄筋コンクリート");
        Assert.True(castRow >= 0 && bessemerRow >= 0 && rcRow >= 0);
        Assert.True(castRow > bessemerRow && castRow > rcRow);              // 新しい行は表の後ろにだけ足す（dz2 の規則・表の長さは固定しない）
        Assert.Equal((Catalog.BuildingId, "鉄筋コンクリート造"), (Catalog.Discoveries[rcRow].Good, Catalog.Discoveries[rcRow].Recipe));   // 行の持ち主は建造物（必要性は建造物の値段で測る）
        int regions = 0;
        foreach (var r in on.World.Regions)
        {
            var rows = r.Producers.Where(p => p.GoodId == Catalog.BuildingId).ToList();
            Assert.Equal(5, rows.Count); regions++;
            var wood = rows.Single(p => p.RecipeName == "");
            var brick = rows.Single(p => p.RecipeName == "煉瓦造");
            var cast = rows.Single(p => p.RecipeName == "鋳鉄の骨組み");
            var steel = rows.Single(p => p.RecipeName == "鋼の骨組み");
            var rc = rows.Single(p => p.RecipeName == "鉄筋コンクリート造");
            double Q(Producer p, int g) => p.Inputs.Where(i => i.GoodId == g).Sum(i => i.QtyPerOutput);
            // 投入（1 単位あたり）の手の値
            // (2144) c324rs 作り方の量の 0.25 刻み（事前登録 m2144 2 節の手の値・旧の値は同じ節の〈旧→新〉）
            Assert.Equal((1.0, 0.25), (Q(wood, Catalog.LumberId), Q(wood, Catalog.LimestoneId)));
            Assert.Equal((0.75, 0.5, 0.5), (Q(brick, Catalog.ClayId), Q(brick, Catalog.CoalId), Q(brick, Catalog.LumberId)));
            Assert.Equal((0.25, 0.75, 0.25), (Q(cast, Catalog.IronId), Q(cast, Catalog.ClayId), Q(cast, Catalog.CoalId)));
            Assert.Equal((0.25, 0.5, 0.125), (Q(steel, Catalog.SteelId), Q(steel, Catalog.ClayId), Q(steel, Catalog.CoalId)));
            Assert.Equal((0.25, 0.125, 0.25), (Q(rc, Catalog.CementId), Q(rc, Catalog.SteelId), Q(rc, Catalog.LimestoneId)));
            // 生産性は全ての段で木造と同じ（隠れた倍率を作らない）・労働と高度労働の投入は同じ
            foreach (var p in rows)
            {
                Assert.Equal(wood.Productivity, p.Productivity);
                Assert.Equal(wood.LaborPopIndex, p.LaborPopIndex); Assert.Equal(wood.OwnerPopIndex, p.OwnerPopIndex);
                Assert.Equal(Q(wood, Catalog.LaborId), Q(p, Catalog.LaborId)); Assert.Equal(Q(wood, Catalog.AdvLaborId), Q(p, Catalog.AdvLaborId));
            }
            // 門：木造・煉瓦造＝1783 年から（行も印も無い）／鋳鉄の骨組み＝新しい行／鋼の骨組み＝転炉鋼の行／鉄筋コンクリート造＝自分の行・住居の鉄筋コンクリートは同じ行に開かせる
            Assert.Equal((-1, -1), (wood.DiscoveryRow, wood.OpenedByRow));
            Assert.Equal((-1, -1), (brick.DiscoveryRow, brick.OpenedByRow));
            Assert.Equal((castRow, -1), (cast.DiscoveryRow, cast.OpenedByRow));
            Assert.Equal((-1, bessemerRow), (steel.DiscoveryRow, steel.OpenedByRow));
            Assert.Equal((rcRow, -1), (rc.DiscoveryRow, rc.OpenedByRow));
            var house = r.Producers.Single(p => p.GoodId == Catalog.HousingId && p.RecipeName == "鉄筋コンクリート");
            Assert.Equal((-1, rcRow), (house.DiscoveryRow, house.OpenedByRow));
        }
        Assert.True(regions > 0);
    }

    /// <summary>(2144) c324rs 作り方の量の 0.25 刻み（線 1）：煉瓦造は木造の＋8.1%（手の比 1.4340÷1.3270＝1.0806・旧の＋0.3% は費用中立の換算の近さ）・順は同じ（事前登録 measurements/m2144_20261221_prereg_rs.txt 7 節 9）。
    /// 段の参照の単位費用の順序（確証なし・AI の推奨）：煉瓦造 1.434 ＞ 木造 1.327 ＞ 鋳鉄の骨組み 1.224 ＞ 鋼の骨組み 1.210 ＞ 鉄筋コンクリート造 1.024。期待は手の値（refprice の出力）。</summary>
    [Fact]
    public void 段の参照の単位費用の順序と手の値()
    {
        var r = Make(NationConfig.Britain(), c => { }).World.Regions[0];
        double Cost(string recipe) => RefCost(r.Producers.First(p => p.GoodId == Catalog.BuildingId && p.RecipeName == recipe));
        // RefCost＝自己費用 0.06＋全ての投入（労働 0.5×0.5＝0.25・高度労働 0.02×0.8＝0.016 を含む）×参照価格
        double wood = Cost(""), brick = Cost("煉瓦造"), cast = Cost("鋳鉄の骨組み"), steel = Cost("鋼の骨組み"), rc = Cost("鉄筋コンクリート造");
        Assert.True(brick > wood && System.Math.Abs(brick / wood / 1.0806 - 1.0) <= 0.01, $"煉瓦造 {brick:F3} が木造 {wood:F3} を手の比 1.0806 の 1% 以内で上回っていない");
        Assert.True(wood > cast && cast > steel && steel > rc, $"段の順序が崩れた（木造 {wood:F3}・鋳鉄 {cast:F3}・鋼 {steel:F3}・RC {rc:F3}）");
        // 手の値（木造 1.3270・煉瓦造 1.4340・鋳鉄 1.2235・鋼 1.2097・RC 1.0241＝(2144) の量・旧の量の値は事前登録 m2144 の 3-1）は記録（順序と煉瓦造の比だけが機構の主張）
    }

    // ---------------------------------------------------------------- 束の選び（BundleOf）・費用・律速

    private static void SetPrices(Region r, double steel, double machine, double cement, double lumber, double building)
    {
        r.Markets[Catalog.SteelId].Price = steel; r.Markets[Catalog.MachineryId].Price = machine; r.Markets[Catalog.CementId].Price = cement; r.Markets[Catalog.LumberId].Price = lumber;
        r.Markets[Catalog.BuildingId].Price = building;
    }

    [Fact]
    public void 束は建造物の組_最小の世界は鋼の組_費用は2枠の手の値()
    {
        var c0 = new Coefficients();
        var b0 = EconomyStep.ConsBundle.Steel(c0);   // 鋼の組の形（最小の世界の分岐と 4 枠の律速が読む）
        Assert.Equal(4, b0.Slots); Assert.False(b0.IsBuilding);
        Assert.Equal((Catalog.SteelId, Catalog.MachineryId, Catalog.CementId, Catalog.LumberId), (b0.G0, b0.G1, b0.G2, b0.G3));
        Assert.Equal((1.0, 0.15, 0.4, 0.5), (b0.Q0, b0.Q1, b0.Q2, b0.Q3));

        var on = Make(NationConfig.Britain(), c => { });
        var r1 = CapitalRegion(on.World); var c1 = on.World.Coef;
        SetPrices(r1, 3.0, 8.0, 2.0, 1.5, 1.3);
        var b1 = EconomyStep.BundleOf(r1, c1);
        Assert.Equal(2, b1.Slots); Assert.True(b1.IsBuilding);
        Assert.Equal((Catalog.BuildingId, Catalog.MachineryId), (b1.G0, b1.G1));
        Assert.Equal((2.3969, 0.15), (b1.Q0, b1.Q1));
        // 後ろの 2 枠は前の 2 枠の財を指す量 0（需要・費用に足しても 0 が加わるだけ）
        Assert.Equal((b1.G0, b1.G1, 0.0, 0.0), (b1.G2, b1.G3, b1.Q2, b1.Q3));
        Assert.Equal(2.3969 * 1.3 + 0.15 * 8.0, EconomyStep.BundleCost(r1, c1), 12);
        // 建造物の市場が州に無い世界（最小の試験の世界）は鋼の組へ戻る
        var small = new Region { Markets = new Market[Catalog.BuildingId] };
        for (int i = 0; i < small.Markets.Length; i++) small.Markets[i] = new Market { Price = 1.0 };
        Assert.False(EconomyStep.BundleOf(small, c1).IsBuilding);
    }

    [Fact]
    public void 律速は4枠が旧の式そのもの_2枠は前の2枠だけを読む()
    {
        // 4 枠（旧の式）：min(min(e0/q0, e1/q1), min(e2/q2, e3/q3))・分母の床 1e-9
        var s = EconomyStep.ConsBundle.Steel(new Coefficients());
        Assert.Equal(Math.Min(Math.Min(7.0 / 1.0, 3.0 / 0.15), Math.Min(2.0 / 0.4, 9.0 / 0.5)), s.Units(7.0, 3.0, 2.0, 9.0, 1e-9), 12);   // 2.0/0.4＝5 が最小
        Assert.Equal(0.0, s.Units(7.0, 3.0, 0.0, 9.0, 1e-9));                                                                          // 4 枠はセメント 0 なら 0（旧と同じ）
        // 2 枠：後ろの 2 枠（量 0）は律速に入らない＝e2・e3 が 0 でも前の 2 枠で決まる
        var b = EconomyStep.ConsBundle.Building(new Coefficients());
        Assert.Equal(Math.Min(10.0 / 2.3969, 3.0 / 0.15), b.Units(10.0, 3.0, 0.0, 0.0, 1e-9), 12);
        Assert.Equal(10.0 / 2.3969, b.Units(10.0, 99.0, 0.0, 0.0, 1e-9), 12);
        Assert.Equal(0.0, b.Units(0.0, 99.0, 5.0, 5.0, 1e-9));
    }

    // ---------------------------------------------------------------- 需要・決済・繰越が同じ組（資本家・国家・工場建設・国庫の投資の重み）

    /// <summary>需要が走る道：資本家の建設の月を 1 回回し、建造物の需要が立つ（買い手は建設の束だけ）。</summary>
    [Fact]
    public void 資本家の建設の月は建造物の組の需要を立てる()
    {
        double[] Month(out double paid)
        {
            var sim = Make(NationConfig.Britain(), c => { });
            var w = sim.World; var r = CapitalRegion(w);
            r.Pops[r.InvestorPopIndex].SetSavings(1e9);   // 予算が建設の量を縛らない形
            var ex = Record.Exception(() => EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w));
            Assert.Null(ex);
            paid = r.Pops[r.InvestorPopIndex].PaidPerMonth.Value;
            return new[] { Catalog.BuildingId, Catalog.SteelId, Catalog.CementId, Catalog.MachineryId }.Select(g => r.Markets[g].LastDemand).ToArray();
        }
        var d1 = Month(out double p1);
        Assert.True(d1[0] > 0, $"建造物の需要が立たない（{d1[0]}）");   // 建造物の買い手は建設の束だけ
        Assert.True(p1 > 0);
    }

    // ★(599) 国家の建設（StateBuildQueue → stateConstruction）の試験は、段ごと物理削除したので消した（書き手は (583) から 0 本）。

    /// <summary>工場建設（着工中の生産者）の材料も同じ組。</summary>
    [Fact]
    public void 工場建設の材料は建造物の組()
    {
        double[] Month(bool underConstruction)
        {
            var sim = Make(NationConfig.Britain(), c => { });
            var w = sim.World; var r = CapitalRegion(w);
            r.Pops[r.InvestorPopIndex].SetSavings(1e9);
            if (underConstruction) foreach (var p in r.Producers) if (!p.IsRgo && p.GoodId == Catalog.ClothingId) { p.ConstructionLeft = 8; p.ConstructionPayPerDay = World.FactoryPayPerDay(p.GoodId, w.Coef, out _); break; }   // 工賃も実際の着工（World.BuildFactory）と同じ満額に置く＝素材の量に掛かる比 ρ が 0 にならない
            var ex = Record.Exception(() => EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w));
            Assert.Null(ex);
            return new[] { Catalog.BuildingId }.Select(g => r.Markets[g].LastDemand).ToArray();
        }
        // 比べは旗を読まない＝着工の有無だけ（資本家の建設の月でも建造物の需要は正＝b[0] > 0 だけでは工場建設の道を見ない）。突然変異：AccumulateFactoryBuild を空にする・ConstructionLeft の条件を偽にする（scripts/instruments/c311bt/）で赤。
        var a = Month(false);
        var b = Month(true);
        Assert.True(b[0] > a[0], $"着工中の生産者があっても建造物の需要が増えない（{a[0]} → {b[0]}）");
    }

    /// <summary>国庫の近代化投資の按分の重み（World.StateInvestWeight）の在庫の単位数も同じ組（手の値）。</summary>
    [Fact]
    public void 国庫の投資の重みは建造物の組の在庫で決まる()
    {
        double Weight(out double head)
        {
            var sim = Make(NationConfig.Britain(), c => { });
            var w = sim.World; var r = CapitalRegion(w);
            r.Markets[Catalog.SteelId].Stock = 100; r.Markets[Catalog.MachineryId].Stock = 100; r.Markets[Catalog.CementId].Stock = 100; r.Markets[Catalog.LumberId].Stock = 100;
            r.Markets[Catalog.BuildingId].Stock = 50;
            head = 1.0;   // (1572) 焼き込み：重みは手当だけ（余地を掛けない）
            Assert.True(head > 0);
            return w.StateInvestWeight(r);
        }
        double w1 = Weight(out double h1);
        Assert.Equal(h1 * Math.Min(50 / 2.3969, 100 / 0.15), w1, 9);                                          // 建造物の組の最小＝建造物 50÷2.3969（後ろの 2 枠は読まない）
    }

    /// <summary>繰越（建設で使い残した資材）は 2 枠の組で二重に積まれない：配給が満額（在庫が十分）の月は使い残しが無い＝繰越は 0 に戻る（後ろの 2 枠が前の 2 枠の財を指す量 0 の枠でも、繰越を足し戻さない）。</summary>
    [Fact]
    public void 建造物の組の繰越は二重に積まれない()
    {
        var sim = Make(NationConfig.Britain(), c => { });
        var w = sim.World; var r = CapitalRegion(w);
        r.Pops[r.InvestorPopIndex].SetSavings(1e9);
        r.Markets[Catalog.BuildingId].Stock = 1e9; r.Markets[Catalog.MachineryId].Stock = 1e9;   // 配給が満額
        r.ConstructionCarryover = new double[r.Markets.Length];
        r.ConstructionCarryover[Catalog.BuildingId] = 0.05; r.ConstructionCarryover[Catalog.MachineryId] = 0.005;   // 今月の需要（建造物 2.3969×束＝この州の月で約 0.26・機械 0.15×束＝約 0.04）より小さい＝全量が充当される
        var ex = Record.Exception(() => EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w));
        Assert.Null(ex);
        // 充当した繰越を二重に積み戻すと（後ろの 2 枠が前の 2 枠の財を指すので）建造物の繰越は 0.05×(1−損耗)・機械は 0.005×(1−損耗) 近くに戻る。正しくは使い切った分が戻らない（満額の月は使い残しが無い）
        Assert.True(r.ConstructionCarryover[Catalog.BuildingId] < 1e-9, $"建造物の繰越 {r.ConstructionCarryover[Catalog.BuildingId]}（充当した 0.05 が二重に積まれた疑い）");
        Assert.True(r.ConstructionCarryover[Catalog.MachineryId] < 1e-9, $"機械の繰越 {r.ConstructionCarryover[Catalog.MachineryId]}（充当した 0.005 が二重に積まれた疑い）");
    }

    // ---------------------------------------------------------------- 発見の門

    [Fact]
    public void 段の門は発見の行で開く_木造と煉瓦造は1783年から()
    {
        var on = Make(NationConfig.Britain(), c => { });
        var w = on.World; var r = CapitalRegion(w);
        int castRow = Catalog.DiscoveryRowNamed("鋳鉄の骨組み"), bessemerRow = Catalog.DiscoveryRowNamed("転炉鋼"), rcRow = Catalog.DiscoveryRowNamed("鉄筋コンクリート");
        Producer P(string recipe) => r.Producers.First(p => p.GoodId == Catalog.BuildingId && p.RecipeName == recipe);
        r.Discovered = w.Discovered;   // 国の配列への参照（Simulation が月次に写す＝構築直後は null）
        foreach (int row in new[] { castRow, bessemerRow, rcRow }) w.Discovered[row] = false;
        Assert.True(Discovery.Gate(r, P("")) > 0); Assert.True(Discovery.Gate(r, P("煉瓦造")) > 0);
        Assert.Equal(0.0, Discovery.Gate(r, P("鋳鉄の骨組み"))); Assert.Equal(0.0, Discovery.Gate(r, P("鋼の骨組み"))); Assert.Equal(0.0, Discovery.Gate(r, P("鉄筋コンクリート造")));
        w.Discovered[castRow] = true;
        Assert.True(Discovery.Gate(r, P("鋳鉄の骨組み")) > 0); Assert.Equal(0.0, Discovery.Gate(r, P("鋼の骨組み")));
        w.Discovered[bessemerRow] = true;
        Assert.True(Discovery.Gate(r, P("鋼の骨組み")) > 0); Assert.Equal(0.0, Discovery.Gate(r, P("鉄筋コンクリート造")));
        Producer house = r.Producers.First(p => p.GoodId == Catalog.HousingId && p.RecipeName == "鉄筋コンクリート");
        Assert.Equal(0.0, Discovery.Gate(r, house));   // 住居の側も鉄筋コンクリートの行まで閉じる
        w.Discovered[rcRow] = true;
        Assert.True(Discovery.Gate(r, P("鉄筋コンクリート造")) > 0); Assert.True(Discovery.Gate(r, house) > 0);
    }

    /// <summary>費用の表の並びは、作り方を開く行の年代の順（別の財の行で開く鋼の骨組みと住居の鉄筋コンクリートも年代を持つ）。⚠突然変異：自分の行だけで並べる→鋼の骨組みが鋳鉄の前。</summary>
    [Fact]
    public void 作り方の並びは開く行の年代の順()
    {
        var w = Make(NationConfig.Britain(), c => { }).World;
        string[] Names(int g) => ProductionDiag.ExplainRecipeCosts(w, g).Select(x => x.RecipeName).ToArray();
        Assert.Equal(["", "煉瓦造", "鋳鉄の骨組み", "鋼の骨組み", "鉄筋コンクリート造"], Names(Catalog.BuildingId));
        Assert.Equal(["", "鉄筋コンクリート"], Names(Catalog.HousingId));
    }

    /// <summary>検証ハーネスの〈下流の無い財〉の検査：建造物（作り手 5 本と買い手の建設の束が居る）を数えない。</summary>
    [Fact]
    public void 下流の無い財の検査に建造物を数えない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 83) { DiplomacyFrozen = true };
        sim.Run(2);
        var m = Metrics.Compute(sim);
        Assert.DoesNotContain(m.DeadEndNames ?? [], n => n.Contains("建造物"));
    }

    /// <summary>世界を走らせて保存則（Run の月次の検査）が通る（2 四半期）。</summary>
    [Fact]
    public void 世界を走らせて保存則が通る()
    {
        var sim = Make(NationConfig.Britain(), c => { });
        var ex = Record.Exception(() => sim.Run(2));
        Assert.Null(ex);
        var r = CapitalRegion(sim.World);
        Assert.True(r.Markets[Catalog.BuildingId].LastDemand >= 0 && !double.IsNaN(r.Markets[Catalog.BuildingId].Price));
    }
}
