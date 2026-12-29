using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 遠い植民地の補給の船の見込み（AI が国の無い土地を取る前の損得だけが読む）と、輸出作物の不在地主。（植民地POP〔住民・搾取・不満〕と独立は Colony オブジェクトの機構で、試合で一度も回らないので 2026-10-18 に削除した。）
/// </summary>
public class ColonialPopTests
{
    /// <summary>★2026-09-28（植民地の費用の側・R2）：補給の船の見込み（Colonial.ShipBurdenOf）は、行（州）の数でなく質量（人口ウェイト）で数える。
    /// 資源の無い遠い前哨（英の前哨の中で最も遠い州）は、それより近い最大の植民地より見込みが小さい
    /// （旧＝行ごとに同じ重み＝遠い前哨の方が大きかった・英1783 の距離の71%が資源の無い前哨16州）。
    /// ⚠この番人は構築時の一括昇格（既定 ColoniesAreRegions=1）の盤面で測る＝植民地格の州。</summary>
    [Fact]
    public void 補給の船の見込みは行の数でなく質量で数える_資源の無い遠い前哨は近い大植民地より小さい()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        double Km(Region r) { var cc = Places.Coord(r.Name); return Geo.SeaDistanceKm(w.Latitude, w.Longitude, cc.Lat, cc.Lon, false, false); }
        var cols = w.Regions.Where(r => r.Tier == RegionTier.Colonial).ToList();
        var outpost = cols.Where(r => r.Resources.Length == 0).OrderByDescending(Km).First();
        var big = cols.Where(r => Km(r) < Km(outpost)).OrderByDescending(r => r.SumPopulation()).First();
        Assert.True(Km(outpost) > Km(big) && outpost.SumPopulation() < big.SumPopulation(),
            $"前提が崩れている（前哨 {outpost.Name} {Km(outpost):F0}km・{outpost.SumPopulation():F0}／大植民地 {big.Name} {Km(big):F0}km・{big.SumPopulation():F0}）");
        double Of(Region r) => Colonial.ShipBurdenOf(w, w.Coef, r.Name, r.SumPopulation());
        double o = Of(outpost), g = Of(big);
        Assert.True(o > 0, $"前哨の見込みが 0（{o}）＝比べられない");
        Assert.True(o < g, $"遠い前哨 {outpost.Name} の見込み {o:G4} が近い大植民地 {big.Name} の {g:G4} 以上＝行の数で数えている");
    }

    // ===== 2026-10-02 (173) 植民地の残り（R1・c6・R4）の番人 =====
    // ⚠要約の出どころ：R1 の受け手（不在地主＝本国首都の投資家 POP）と作物で分けること・R4 の線（汽船を急ぐ程度に経済的・汽船は石炭を足すが占有を減らす）は作者の裁定
    //   （2026-09-28・09-29）。輸出作物の判別（賦存かつ主食でない）・缶詰の撤去・占有の軽くし方（容量倍で割る）・燃料の分け方は AI の推奨（作者の承認は未確認）。

    private static Region ColonyWith(World w, int good) =>
        w.Regions.First(r => r.Tier == RegionTier.Colonial && r.Producers.Any(p => p.GoodId == good && Colonial.AbsenteeRgo(r, p)));

    /// <summary>★(173) R1＋c6：植民地格の州の賦存の輸出作物（主食でない）は大農園＝地代の取り分は本国の賦存州と同じ PlantationRentShare・持ち主の口座は資本家・
    /// 不在地主の判別が立つ。賦存の主食（トウモロコシ）は現地の地主のまま（自作農の床・持ち主は農民・不在地主でない＝「現地の地主＝今の持ち主」は AI の読み・(177) 反証役 vc1#7）。盤面＝英西の構築の直後（西の中央メキシコ＝サトウキビ・トウモロコシの賦存）。
    /// ⚠突然変異「主食も上書き」「上書きを外す」で赤。</summary>
    [Fact]
    public void 植民地の賦存の輸出作物は不在地主の大農園で主食は現地の地主のまま()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[1].World;
        var mex = w.Regions.First(r => r.Name == "中央メキシコ");
        Assert.Equal(RegionTier.Colonial, mex.Tier);
        var sugar = mex.Producers.First(p => p.IsRgo && p.GoodId == Catalog.SugarCaneId);
        var maize = mex.Producers.First(p => p.IsRgo && p.GoodId == Catalog.MaizeId);
        Assert.True(Colonial.AbsenteeRgo(mex, sugar), "サトウキビ（賦存・主食でない）が不在地主の大農園と判別されない");
        Assert.Equal(w.Coef.PlantationRentShare.Value, sugar.RentShare.Value);
        Assert.Equal(PopClass.Capitalist, mex.Pops[sugar.OwnerPopIndex].ClassId);
        Assert.False(Colonial.AbsenteeRgo(mex, maize), "トウモロコシ（主食）が不在地主の大農園と判別された");
        Assert.True(maize.RentShare.Value < w.Coef.PlantationRentShare.Value, $"主食の地代の取り分が大農園の値（{maize.RentShare.Value}）＝現地の地主のままでない");
        Assert.Equal(PopClass.Peasant, mex.Pops[maize.OwnerPopIndex].ClassId);
    }

    /// <summary>★(173) R1：輸出代金（清算の受け取り＝InternationalMarket.PaySales）のうち植民地の輸出作物の大農園の地代は本国の首都の投資家へ直接（所得にも書く）・
    /// 在地の持ち主の口座は受け取らない・賃金は在地の労働へ。盤面＝英仏の英（ジャマイカのサトウキビ）。⚠突然変異「受け手を在地の持ち主へ戻す」で赤。</summary>
    [Fact]
    public void 植民地の輸出作物の輸出代金の地代は本国の首都の投資家が受け取る()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        var col = ColonyWith(w, Catalog.SugarCaneId);
        var inv = w.Region.Pops[w.Region.InvestorPopIndex];
        var pr = col.Producers.First(p => p.GoodId == Catalog.SugarCaneId && Colonial.AbsenteeRgo(col, p));
        var local = col.Pops[pr.OwnerPopIndex];
        double i0 = inv.Savings.Value, ie0 = inv.EarnedPerMonth.Value, l0 = local.Savings.Value;
        double paid = InternationalMarket.PaySales((null, null), col, Catalog.SugarCaneId, 1000.0, w);
        Assert.Equal(1000.0, paid, 6);
        Assert.True(inv.Savings.Value - i0 > 1.0, $"本国の首都の投資家が地代を受け取らない（{inv.Savings.Value - i0}）");
        Assert.Equal(inv.Savings.Value - i0, inv.EarnedPerMonth.Value - ie0, 9);
        Assert.Equal(l0, local.Savings.Value, 9);
    }

    /// <summary>★(173) R1：国内の売上の地代は④で在地の口座に入り州の月末の精算で貯蓄になる＝精算の後に不在地主へ送る（Colonial.RemitAbsenteeRent）。
    /// 黒字＝在地の口座→首都の投資家（貯蓄・所得・地代の記録が同じ額だけ移る）・赤字＝首都の投資家が在地の口座を埋める。⚠突然変異「送らない」「所得の記録を動かさない」で赤。</summary>
    [Fact]
    public void 植民地の輸出作物の国内の地代は精算の後に本国の首都の投資家へ送られる()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        var col = ColonyWith(w, Catalog.SugarCaneId);
        var inv = w.Region.Pops[w.Region.InvestorPopIndex];
        var local = col.Pops[PopClass.Capitalist];
        local.SetSavings(500); local.LandRentPerMonth = new MoneyPerMonth(200); local.EarnedPerMonth = new MoneyPerMonth(200);
        double i0 = inv.Savings.Value, ie0 = inv.EarnedPerMonth.Value, il0 = inv.LandRentPerMonth.Value;
        var net = new double[col.Pops.Count];
        net[PopClass.Capitalist] = 200;
        Colonial.RemitAbsenteeRent(w, col, net);
        Assert.Equal(300, local.Savings.Value, 9); Assert.Equal(0, local.EarnedPerMonth.Value, 9); Assert.Equal(0, local.LandRentPerMonth.Value, 9);
        Assert.Equal(i0 + 200, inv.Savings.Value, 9); Assert.Equal(ie0 + 200, inv.EarnedPerMonth.Value, 9); Assert.Equal(il0 + 200, inv.LandRentPerMonth.Value, 9);
        Assert.Equal(0, net[PopClass.Capitalist]);
        net[PopClass.Capitalist] = -50;   // 赤字＝不在地主が埋める
        Colonial.RemitAbsenteeRent(w, col, net);
        Assert.Equal(350, local.Savings.Value, 9); Assert.Equal(50, local.EarnedPerMonth.Value, 9);
        Assert.Equal(i0 + 150, inv.Savings.Value, 9); Assert.Equal(ie0 + 150, inv.EarnedPerMonth.Value, 9);
    }

    /// <summary>★(173) R1（呼び手の側＝EconomyStep の④）：植民地格の州の月の決算で、輸出作物の大農園が国内で売った地代は首都の投資家の貯蓄へ着く
    /// （＝不在地主の大農園の地代の和）・在地の資本家の口座には残らない。盤面＝英仏の英のジャマイカ（コーヒー＝州の住民が飲む）に住民の貯蓄を入れて1か月。
    /// ⚠突然変異「④で積まない」「精算の後に送らない」で赤。</summary>
    [Fact]
    public void 植民地の月の決算で輸出作物の地代は首都の投資家へ着く()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        var col = ColonyWith(w, Catalog.CoffeeId);
        // ★(227)：ジャマイカの住民を史実の約25万人へ直したら（旧 100万人）、コーヒーの国内の売り先が4分の1になり大農園の地代が赤字（-3.3）になった＝この番人が見るのは地代の送り先で住民数ではない。
        //   盤面を旧の規模（100万人）へ戻して測る（住民の人数を一括で掛ける・貯蓄は旧と同じ1POPあたり 1e5）。
        double upscale = 1000.0 / col.SumPopulation();
        foreach (var p in col.Pops) if (p.Size > 1e-9) { p.Size *= upscale; p.SetSavings(p.Savings.Value + 1e5); }
        var inv = w.Region.Pops[w.Region.InvestorPopIndex];
        double i0 = inv.Savings.Value;
        EconomyStep.Run(col, w.Coef, 1.0, w.Bank, w);
        double rent = 0;
        foreach (var p in col.Producers) if (Colonial.AbsenteeRgo(col, p)) rent += p.LastRevenue - p.LastCost;
        Assert.True(rent > 1e-6, $"前提が崩れた：不在地主の大農園に国内の地代が立たない（{rent}）");
        Assert.Equal(rent, inv.Savings.Value - i0, 6);
    }

    /// <summary>★(1221) c123tc：赤字のまま規模を伸ばさない（条件なし）。盤面＝英仏の英のジャマイカ（コーヒー・砂糖の大農園）の限界費用を 20 倍にして値段が費用を下回る生産者を作り、
    /// EconomyStep.Run を 3 か月。月の損益（収入−支出）が負だった月は、その生産者の規模がその月に増えない。旗 EndowmentCostFollowsAbundance 1 の盤面は規模 1.010→1.115 と伸びる
    /// （measurements/m1218_20261118/board1.tsv）＝その型の番人。⚠突然変異「規模の目標を 1+|利幅|」で赤。</summary>
    [Fact]
    public void 赤字の月に生産者の規模は増えない()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        var col = ColonyWith(w, Catalog.CoffeeId);
        double upscale = 1000.0 / col.SumPopulation();
        foreach (var p in col.Pops) if (p.Size > 1e-9) { p.Size *= upscale; p.SetSavings(p.Savings.Value + 1e5); }
        var prs = col.Producers.Where(p => Colonial.AbsenteeRgo(col, p)).ToList();
        Assert.True(prs.Count >= 2, $"不在地主の大農園が少ない（{prs.Count}）");
        foreach (var p in prs) p.MarginalCost *= 20.0;   // 値段を費用より下に置く
        int deficitMonths = 0;
        for (int m = 0; m < 3; m++)
        {
            var before = prs.Select(p => p.Scale).ToArray();
            EconomyStep.Run(col, w.Coef, 1.0, w.Bank, w);
            for (int i = 0; i < prs.Count; i++)
            {
                if (!(prs[i].LastRevenue - prs[i].LastCost < 0)) continue;
                deficitMonths++;
                Assert.True(prs[i].Scale <= before[i] + 1e-12, $"赤字の月（{m + 1}か月目・{Catalog.Goods[prs[i].GoodId].Name}）に規模が増えた：{before[i]:G6}→{prs[i].Scale:G6}");
            }
        }
        Assert.True(deficitMonths >= 2, $"赤字の生産者の月が少ない（{deficitMonths}）＝前提の盤面が立っていない");
    }

}
