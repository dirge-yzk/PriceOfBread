using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(1024) 線 c96kf：計器 K1（清算の充填の内訳＝表 cscx_s は (1570) で消え・積算の口は (1577) で消えた）・K2 <c>pxstep_s</c>（価格の歩の枝）・K3 <c>merch_s</c> の末尾 7 列（商人・職人の社会移動の道の量と転落の門）の番人。
/// 事前登録 measurements/m1024_20261110_prereg_kf.txt の T1〜T5。期待は手で置く（エンジンの関数は期待に使わない）：
/// （T1＝csc_s と cscx_s の充填の和の突き合わせは (1570) で 2 表ごと消した。）T2 はエンジンの台帳（cost）の件数・T3 は売り手の価格の掃引で着値≧自州価格が現れること・T4 は人数の保存（前後の差）と手で置いた貯蓄・T5 は逐次と並列の同じ出力。
/// 突然変異（使い捨ての木）：M1 無効の判定の向きを逆（T3）・M2 枝を 1 つ落とす（T2）・M3 道を 1 本落とす（T4）・M4 蓄えを州ごとでなく共有にして同期なしで足す（T5）・M5 csc_s の鍵に格を足す（ident）。
/// 限界：T3 は float の等号（着値＝自州価格ちょうど）を作れない＝境界の ≧ と ＞ の違いは検査できない（測度 0）。計器の表を書くので Instruments の収集に入れる。</summary>
[Collection("Instruments")]
public class ClearingFillInstrumentTests
{
    private static MultiNationSim Two(ulong seed)
        => new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: seed) { DiplomacyFrozen = true };

    private static string NewDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_kf_" + Guid.NewGuid().ToString("N"));

    /// <summary>T2：StepDay を実際の州に 3 通りの歩（10 日・monthStart あり／なし・1 日）で呼ぶ。枝の件数の和（止まっている財を除く）は台帳の PriceGoods・日次の日数は PriceDailyRuns に一致し、other は 0。</summary>
    [Theory]
    [InlineData(10, true)]
    [InlineData(10, false)]
    [InlineData(1, true)]
    public void T2_pxstepの枝の和は台帳と一致する(int days, bool monthStart)
    {
        string dir = NewDir();
        Instruments.Configure(dir, "*");
        try
        {
            var sim = Two(1789UL);
            sim.StepQuarter();
            long goods = 0, nonEmpty = 0;
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
            {
                var (c0, u0) = Instruments.PxGet(r);
                var cost = new long[CostLedger.Count];
                if (!monthStart) MarketFlow.StepDay(r, n.World.Coef, days, cost, true, n.World.MinimumWage);   // 先に月初で回して止まる財を作る
                var (c1, u1) = Instruments.PxGet(r);
                Array.Clear(cost);
                MarketFlow.StepDay(r, n.World.Coef, days, cost, monthStart, n.World.MinimumWage);
                var (c2, u2) = Instruments.PxGet(r);
                var d = new long[c2.Length]; var du = new long[c2.Length];
                for (int b = 0; b < d.Length; b++) { d[b] = c2[b] - c1[b]; du[b] = u2[b] - u1[b]; }
                int dormant = Array.IndexOf(Instruments.PxBranchNames, "dormant"), other = Array.IndexOf(Instruments.PxBranchNames, "other");
                long sumNoDormant = 0, sumRuns = 0; for (int b = 0; b < d.Length; b++) { if (b != dormant) sumNoDormant += d[b]; sumRuns += du[b]; }
                Assert.Equal(0L, d[other]);
                Assert.Equal(cost[CostLedger.PriceGoods], sumNoDormant);
                Assert.Equal(cost[CostLedger.PriceDailyRuns] + cost[CostLedger.PriceDailyRunsSvc], sumRuns);
                goods += sumNoDormant; if (d.Sum() > 0) nonEmpty++;
                _ = c0; _ = u0;
            }
            Assert.True(goods > 50 && nonEmpty > 5, $"歩に入った財が少ない（前提の破れ）{goods} {nonEmpty}");
        }
        finally { Instruments.Configure(null, null); }
    }

    /// <summary>T3（(1577) c178tb で表を介さない形へ＝計器の積算の口 ScopeXGet は消した）：買い手 1 州・売り手 1 州（価格を買い手の価格の frac 倍に掃引）。エンジンの量を直に読む＝買い手の輸入（成約）と台帳 ClearingFills（充填の件数）。
    /// 売り手が十分安いと成約し、着値が自州価格以上の売り手からは充填が走っても成約しない（旧の計器の〈無効な充填〉＝充填のうち着値≧自州価格）。成約する frac は安い側の連続した帯になる。</summary>
    [Fact]
    public void T3_着値が自州価格以上の売り手からは買わず安い売り手からだけ買う()
    {
        var res = new List<(double Frac, long Fills, double Imp)>();
        for (int i = 0; i <= 40; i++)
        {
            double frac = 0.20 + 0.025 * i;
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };
            var gd = sim.Nations[0].World.Region.Goods.First(x => !x.IsColonial && !x.NonTradeable && x.Tier != GoodTier.Staple && !x.GrainChain && Array.IndexOf(new[] { Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId }, x.Id) < 0);
            int g = gd.Id; double wp = sim.Market.Price[g];
            var all = new List<Region>();
            sim.Coef.ClearingIdleSearchQuarters = 1; sim.Coef.ClearingPartnerScope = 1;
            foreach (var n in sim.Nations) { n.World.Tariff = 0; foreach (var rgT in n.World.Regions) rgT.RailTrack = 1e9; n.World.ShipCapacity = 1e9; foreach (var r in n.World.Regions) { r.LastTradePotential = 0; all.Add(r); } }   // (1097) 旗 RailByRegion＝1：鉄道は州の線路
            var seller = all.First(r => r.IsPort && r.Tier != RegionTier.Colonial);
            Region? buyer = null;
            foreach (var r in all)
            {
                var m = r.Markets[g]; m.LastDemand = 0; m.LastProduced = 0; m.LastExport = 0; m.LastImport = 0; m.PrevImport = 0; m.PrevExport = 0; m.LastShortage = 0;
                if (ReferenceEquals(r, seller)) { m.Price = frac * 8.0 * wp; m.Stock = 1e6; m.TargetStock = 10; m.LastDemand = 10; m.LastProduced = 1e5; }
                else if (buyer is null && r.Tier != RegionTier.Colonial) { m.Price = 8.0 * wp; m.Stock = 0; m.TargetStock = 50; m.LastDemand = 500; m.LastProduced = 0; buyer = r; }
                else { m.Price = wp; m.Stock = 0; m.TargetStock = 0; }
            }
            foreach (var n in sim.Nations) { n.World.Year = 1800; n.World.Quarter = 1; }
            sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
            res.Add((frac, sim.CostTotals()[CostLedger.ClearingFills], buyer!.Markets[g].LastImport));
        }
        string dump = string.Join(" | ", res.Select(r => $"{r.Frac:0.000}:{r.Fills}/{r.Imp:0.###}"));
        Assert.True(res.Any(r => r.Fills >= 1 && r.Imp > 1e-9), "安い売り手から買えていない " + dump);
        Assert.True(res.Any(r => r.Fills >= 1 && r.Imp <= 1e-9), "充填は走ったのに成約しない帯（着値が自州価格以上）が現れない " + dump);
        var cheap = res.Where(r => r.Fills >= 1).OrderBy(r => r.Frac).First();
        Assert.True(cheap.Imp > 1e-9, "最も安い売り手から成約していない " + dump);
        var dear = res.Where(r => r.Fills >= 1).OrderByDescending(r => r.Frac).First();
        Assert.True(dear.Imp <= 1e-9, "最も高い売り手の充填は成約しない（着値が自州価格以上） " + dump);
        // 成約する frac は安い側の連続した帯（着値は売り手の値段に単調＝高い側で買えて安い側で買えない frac は無い）
        bool seenNoDeal = false;
        foreach (var r in res.OrderBy(x => x.Frac))
        {
            if (r.Imp <= 1e-9) seenNoDeal = true;
            else Assert.False(seenNoDeal, $"frac {r.Frac:0.000}：安い側で成約しないのに高い側で成約している " + dump);
        }
        // 自州価格以上の売り手（frac≧1）からは買わない
        Assert.All(res.Where(r => r.Frac >= 1.0), r => Assert.True(r.Imp <= 1e-9, $"frac {r.Frac:0.000}：売り手の値段が自州価格以上なのに買っている " + dump));
    }

    private static Region MerchBoard(MultiNationSim sim, double merchantSav, double artisanSav, double workerSav)
    {
        var w = sim.Nations[0].World;
        Region? pick = null;
        foreach (var r in w.Regions)
            if (r.MeritFromIndex >= 0 && r.MeritToIndex >= 0 && r.MerchantPopIndex >= 0 && r.ArtisanPopIndex >= 0 && r.InvestorPopIndex >= 0
                && r.MeritFromIndex != r.MerchantPopIndex && r.MeritFromIndex != r.ArtisanPopIndex) { pick = r; break; }
        Assert.NotNull(pick);
        foreach (var p in pick!.Pops) { p.Size = 10; p.SetSavings(100); }
        pick.Pops[pick.MeritFromIndex].SetSavings(workerSav);
        pick.Pops[pick.MerchantPopIndex].Size = 5; pick.Pops[pick.MerchantPopIndex].SetSavings(merchantSav);
        pick.Pops[pick.ArtisanPopIndex].Size = 7; pick.Pops[pick.ArtisanPopIndex].SetSavings(artisanSav);
        pick.Pops[pick.MeritFromIndex].EarnedPerMonth = new MoneyPerMonth(10); pick.Pops[pick.MeritFromIndex].LastEarnedPerMonth = new MoneyPerMonth(10);        // 労働者の所得＝頭数あたり 1
        pick.Pops[pick.MerchantPopIndex].EarnedPerMonth = new MoneyPerMonth(15); pick.Pops[pick.MerchantPopIndex].LastEarnedPerMonth = new MoneyPerMonth(15);      // 商人＝頭数あたり 3＝魅力 3÷(1×1.5)＝2（アンカーの年所得の項が転落の閾値を押し上げすぎない）
        pick.Pops[pick.ArtisanPopIndex].EarnedPerMonth = new MoneyPerMonth(15); pick.Pops[pick.ArtisanPopIndex].LastEarnedPerMonth = new MoneyPerMonth(15);
        return pick;
    }

    /// <summary>T4：商人の人数の差＝（①* で入った）−（③′ の資本家への昇格）−（転落）。3 つの道を別々の盤面で発火させ、道の量の和が前後の差に一致し、発火した道だけが 0 でない。
    /// 転落の盤面では門の計器の値が 1（エンジンが落とした＝計器の門も開）、昇格・入口の盤面では 0。</summary>
    [Theory]
    [InlineData("entry")]
    [InlineData("rise")]
    [InlineData("fall")]
    public void T4_道の量の和は商人の人数の差と一致する(string kind)
    {
        string dir = NewDir();
        Instruments.Configure(dir, "*");
        try
        {
            var sim = Two(1789UL);
            sim.StepQuarter();
            var w = sim.Nations[0].World;
            var r = kind switch
            {
                "entry" => MerchBoard(sim, 50, 70, 400),    // 商人・職人の 1 人あたり貯蓄 10＝平均並み（昇格も転落もしない）・労働者の元手は平均以上
                "rise" => MerchBoard(sim, 1e6, 70, 400),    // 商人だけが桁違いに裕福＝資本家へ昇格
                _ => MerchBoard(sim, 50, 70, 400),          // 商人の稼ぎを下で点の半分に置く＝中流の出の門が開く
            };
            if (kind == "fall") r.Pops[r.MerchantPopIndex].EarnedPerMonth = r.Pops[r.MerchantPopIndex].LastEarnedPerMonth = new MoneyPerMonth(0.75 * r.Pops[r.MerchantPopIndex].Size);   // (2189) 点＝労働者の頭数あたり 1×1.5 の半分（旧は商人の貯蓄 0）
            if (kind != "rise") w.Coef.CapitalRiseRatePerQuarter = new RatePerQuarter(0);   // (1806) c240cr 昇格は持ち金の比で連続（閾値を消した）＝入口と転落の盤面でも持ち金が正の商人が少し昇る。
            // 入口と転落の盤面は昇格の率 0 で他の道から切り離す（旧＝閾値 8×錨の下なので昇らなかった）。昇格の道は rise の盤面が見る。
            var merchant = r.Pops[r.MerchantPopIndex];
            var (b0, _, _) = Instruments.MerchStepGet(r);
            double size0 = merchant.Size;
            Meritocracy.Step(w, w.Coef);
            var (b1, sav, gate) = Instruments.MerchStepGet(r);
            var d = new double[5]; for (int i = 0; i < 5; i++) d[i] = b1[i] - b0[i];
            double delta = merchant.Size - size0;
            double viaRoutes = d[0] - d[2] - d[3];
            Assert.Equal(delta, viaRoutes, 9);
            if (kind == "entry") { Assert.True(d[0] > 0.01, $"入口が発火しない {d[0]}"); Assert.True(d[1] > 0.01, "職人への入口が発火しない"); Assert.Equal(0.0, d[2], 12); Assert.Equal(0.0, d[3], 12); Assert.Equal(0.0, gate); }
            if (kind == "rise") { Assert.True(d[2] > 0.0001, $"昇格が発火しない {d[2]}"); Assert.Equal(0.0, d[3], 12); Assert.Equal(0.0, gate); }
            if (kind == "fall") { Assert.True(d[3] > 0.0001, $"転落が発火しない {d[3]}"); Assert.Equal(0.0, d[2], 12); Assert.Equal(1.0, gate); Assert.Equal(10.0, sav, 12); }
            Assert.False(double.IsNaN(sav), "門の位置を通らなかった（前提の破れ）");
        }
        finally { Instruments.Configure(null, null); }
    }

    /// <summary>T4b：実走（4 四半期）の merch_s。末尾の列が見出しどおりで、エンジンが商人を転落させた行（merchFallOut＞0）は計器の門も開（1）・道の量は 0 以上・入口の量があれば門は評価済み。</summary>
    [Fact]
    public void T4b_実走のmerch_sの末尾の列は整合する()
    {
        string dir = NewDir();
        Instruments.Configure(dir, "*");
        var sim = Two(1789UL);
        try { for (int q = 0; q < 8; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "merch_s1789.tsv"), Instruments.MerchHeaderText);
        int fell = 0, evaluated = 0, entered = 0, miss = 0;
        foreach (var r in rows)
        {
            double fo = SubstInstrumentTests.D(r, "merchFallOut"), pi = SubstInstrumentTests.D(r, "merchPettyIn"), co = SubstInstrumentTests.D(r, "merchCapRiseOut");
            Assert.True(fo >= -1e-9 && pi >= -1e-9 && co >= -1e-9 && SubstInstrumentTests.D(r, "artisanFallOut") >= -1e-9 && SubstInstrumentTests.D(r, "artisanPettyIn") >= -1e-9);
            double gate = SubstInstrumentTests.D(r, "merchFallGateIn");
            if (!double.IsNaN(gate)) evaluated++;
            if (fo > 1e-9) { fell++; if (gate != 1.0) miss++; }
            if (pi > 1e-9) entered++;
        }
        Assert.True(rows.Count > 100, "行が少ない");
        Assert.True(evaluated > 0, "門が 1 度も評価されていない");
        Assert.Equal(0, miss);   // エンジンが落とした行は計器の門も開
        _ = fell; _ = entered;
    }

    /// <summary>T5：同じ盤面の 2 つの世界で、全ての州の StepDay を逐次と並列（州ごと）で回し、pxstep_s の出力がバイト一致する（蓄えが州ごと＝共有の書き手が無い）。</summary>
    [Fact]
    public void T5_StepDayを並列と逐次で回してもpxstepはバイト一致する()
    {
        string Run(bool parallel)
        {
            string dir = NewDir();
            Instruments.Configure(dir, "*");
            var sim = Two(1789UL);
            try
            {
                sim.StepQuarter();
                var regs = sim.Nations.SelectMany(n => n.World.Regions.Select(r => (r, n.World))).ToList();
                for (int rep = 0; rep < 6; rep++)
                {
                    if (parallel) Parallel.ForEach(regs, x => MarketFlow.StepDay(x.r, x.Item2.Coef, 10, null, rep % 2 == 0, x.Item2.MinimumWage));
                    else foreach (var x in regs) MarketFlow.StepDay(x.r, x.Item2.Coef, 10, null, rep % 2 == 0, x.Item2.MinimumWage);
                }
                Instruments.Quarter(sim, 1789UL, 3);   // 年の終わりの四半期＝pxstep_s を書く（書き手の掃除は Close が Sink を持つ試合だけ閉じる）
            }
            finally { Instruments.Close(sim); Instruments.Configure(null, null); }
            return System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "pxstep_s1789.tsv"));
        }
        string seq = Run(false), par = Run(true);
        Assert.True(seq.Split('\n').Length >= 2 + 2 * 2 * 4, "pxstep_s の行が少ない");   // 頭と末尾＋2 国×本国と植民地×4 つの枝（労働・役務・財の近い式・財の日ごと）。役務の近い式の枝は fx/serviceprice で消した
        Assert.Equal(seq, par);
    }
}
