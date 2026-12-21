using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 鋼市場AI側の5フラグ（2026-08-16・診断=docs/202608/20260816_鋼市場診断_部分完了.md／実装節=同docの末尾）のON経路。
/// #1 AiIndustrialCeilingFrontier〔(591) で旧の包絡ごと消した〕／#2 AiWorldPriceEntry／#3 AiBuildGuardRelax／#4 AiSupplyChainEyes／#5 AiProtectiveTariff。
/// ⚠5本とも2026-08-16の点火梯子で**点火済み**（既定0→#1は0.6・他4本は1.0）。#2〜#5 の旗（AiWorldPriceEntry・AiBuildGuardRelax・AiSupplyChainEyes・AiProtectiveTariff）は 2026-10-18 に焼き込み＝OFF側（旧挙動）の対照は旗ごと消えた。
/// ここでは**既定値の番人**（＝いま live である値の宣言）と**ON側の挙動**を見る。
/// </summary>
public class SteelMarketAiTests
{
    private static MultiNationSim FourNations()
        => new([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);

    /// <summary>着工の余地を作る（判断そのものは変えない）。TryBuildFacility の**金の律速3本**は全て財政バッファ
    /// （＝月次義務の5か月分）を分母に持つので、Last*義務が未計上のQ0（バッファ=床の1.0）では
    /// 身の丈ゲート（工場費用≤1.0×バッファ）に**どの工場も通らない**＝ON/OFFの差が観測できない。
    /// 行政請求だけを立ててバッファを作り、国庫を <paramref name="treasuryOverBuffer"/> 倍に置く
    /// （1.0以上＝財政逼迫0＝既定ガードも通る／1.0未満＝逼迫>0＝既定ガードで止まる＝#3(b)の対照）。</summary>
    private static void GiveBuildRoom(World w, double treasuryOverBuffer)
    {
        w.LastAdminClaimPerMonth = new MoneyPerMonth(1_000_000);                     // バッファ＝FiscalStressBufferMonths(5)×これ
        w.SetTreasuryRaw(treasuryOverBuffer * UtilityAgent.FiscalBufferOf(w));
    }

    /// <summary>国営工場カウンターに意志が立っている生産者の数（着工の観測窓＝AIもプレイヤーも同じ World.SetStateTarget を通る）。</summary>
    private static int WilledCount(World w)
    {
        int n = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers) if (p.StateTarget > 0) n++;
        return n;
    }

    /// <summary>その州で「エンジンの動詞が掴む個体」（World.FindFactory＝SetStateTarget と同じ1本）である非役務の生産者。
    /// 代替レシピで同じ財の個体が複数ある州でカウンターが噛み合わない事故を避ける。</summary>
    private static Producer PickBuildable(Region rg)
        => rg.Producers.First(p => Catalog.Goods[p.GoodId].Tier != GoodTier.Service
                                   && !p.Bankrupt && p.ConstructionLeft <= 0 && FactoryEquipment.Eligible(p)   // (1975) c283ns 席になる工場を選ぶ（RGO は民間の目標が床の後より上＝1 棟が Scale を動かさず建たない＝財政と門の番人の盤面の前提が成り立たない）
                                   && ReferenceEquals(World.FindFactory(rg, p.GoodId), p));

    /// <summary>その州の参照価格建ての費用錨（TryBuildFacility の分母 rp と同一式）。</summary>
    private static double RefAnchor(Region rg, int goodId) => Catalog.RefPrices[goodId] * Math.Max(rg.PriceLevel, 1e-9);

    // ============ (a) 既定値の番人（5フラグとも点火済み＝いまこの値で live） ============

    [Fact]
    public void 世界価格は毎四半期各国へ注入される()
    {
        var on = FourNations();
        on.Run(2);
        Assert.All(on.Nations, n => Assert.NotNull(n.World.WorldGoodsPrices));
    }

    // ============ (c) #2 AiWorldPriceEntry＝逆インセンティブの反転 ============

    /// <summary>(1971) c282ns 0 の 131：世界の値段が 0.05 の門を開け、儲けの率が正なら建つ（儲けの率が負なら、同じ盤面で世界の値段が門を開けても建たない）。
    /// 盤面：自国の値段は参照の 0.5 倍（自国の値段の比は −0.5＝0.05 の門の下）・SmoothedMargin −0.5（国内の門も閉じる）・世界の着値だけが参照の 100 倍。
    /// 儲けの率は州×財の信号（席の道は儲けの帳・器の外の個体は 1 棟の限界の率）で置く＝h（正）と −0.5h（負）。自国の値段が自分の費用を上回る（器の外の個体の mc を値段の 1/4 に置く）。
    /// 史実の型＝安い英国鋼が入ってくるからこそ独米は製鉄所を建てた（世界の値段が門を開ける）。建つかは儲けの率で決まる。突然変異〈儲けの率を読まない〉で負の盤面が赤（measurements/m1971_20261217/mutation.txt）。</summary>
    [Fact]
    public void 世界の値段が門を開け儲けの率が正なら建つ()
    {
        Assert.Equal(1, WorldOpenedBuild(+1.0));    // 儲けの率 h（ハードルの上）＝世界へ売れる門と儲けで参入
        Assert.Equal(0, WorldOpenedBuild(-0.5));    // 儲けの率 −0.5h（ハードルの下）＝世界の値段が門を開けても建たない
    }

    /// <summary>0 の 131 の盤面（フランス・州 0 の着工できる個体 1 つ）で、儲けの率を <paramref name="rateOverH"/>×h に置いて四半期の選びを回し、個体の目標の増えを返す。</summary>
    private static int WorldOpenedBuild(double rateOverH)
    {
        var w = FourNations().Nations[0].World;   // フランス
        GiveBuildRoom(w, 1.5);
        Assert.Equal(0.0, UtilityAgent.FiscalStressOf(w));   // 前提：既定の財政ガード（逼迫0必須）は通る
        Assert.Equal(0, WilledCount(w));                     // 前提：未達の意志ゼロ
        var rg = w.Regions[0];
        var pr = PickBuildable(rg);
        double rp = RefAnchor(rg, pr.GoodId);
        rg.Markets[pr.GoodId].Price = 0.5 * rp;   // 自国 relExcess = −0.5 ＜ 参入閾値 0.05
        pr.SmoothedMargin = -0.5;                 // 国内の門も閉じる
        var wgp = new double[Catalog.Goods.Length];
        wgp[pr.GoodId] = 100.0 * rp;              // 世界の着値だけが高い（他財は0＝世界チャネルは開かない）
        w.WorldGoodsPrices = wgp;
        Assert.True(pr.Scale > 0, "前提：Scale のある個体");
        if (!FactoryEquipment.SeatUnits(pr, w.Coef, rg.SlotsPlaced))
        {
            pr.MarginalCost = 0.25 * 0.5 * rp / w.CostPriceLevel;   // 器の外の個体：自分の費用を自国の値段の 1/4 に置く
            foreach (var inp in pr.Inputs) if (inp.GoodId >= 0 && inp.GoodId < rg.Markets.Length && inp.GoodId != pr.GoodId) rg.Markets[inp.GoodId].Price = 0.0;   // (1975) c283ns 投入の値段 0（席になる工場を選んだ＝投入の費用が自国の値段を超えない盤面へ）
        }
        double mc = EconomyStep.MineralSelfCost(pr, rg, w.Coef, w) + EconomyStep.InputCostPerUnit(pr, rg, rg, w.Coef);
        Assert.True(FactoryEquipment.SeatUnits(pr, w.Coef, rg.SlotsPlaced) || 0.5 * rp > mc, "前提：器の外の個体の自国の値段が費用を上回る " + mc);
        double h = w.GovBondRatePerYear.Value / 12.0;
        StateBuildSignalTests.ProfitRateGood(w, rg, pr.GoodId, rateOverH * h);
        var v = UtilityAgent.FacilityBuildScore(w, rg, pr);
        Assert.True(v.WorldOpened && v.Excess > 0.05, "前提：世界の値段が門を開ける " + v.Excess);
        Assert.Equal(rateOverH * h, v.Signal, 9);   // 前提：儲けの率は置いたとおり
        int t0 = pr.StateTarget;
        new UtilityAgent().DecideQuarter(w);
        return pr.StateTarget - t0;
    }

    // ============ (d) #3 AiBuildGuardRelax＝三重ガードの緩和 ============

    /// <summary>(b)財政ガード＝借入と同じ1行（国家の支払い率 r＜1 で止まる・2026-09-28 段2-1）。
    /// 旧＝緩和なしは「国庫がバッファ満額でないと建てない」・緩和ありは「維持費＋利払いを国庫で賄える限り」＝どちらも r の1本になり、財政の門では緩和の旗が効かない
    /// （旗は並行着工の側＝下の番人に残る）。国庫がバッファの半分でも r＝1 なら建ち、r＜1 なら国中どこにも1件も立たない。</summary>
    [Fact]
    public void 財政ガードは国家の支払い率が1未満の月だけ着工を止める()
    {
        foreach (double r in new[] { 0.9, 1.0 })
        {
            var w = FourNations().Nations[0].World;
            GiveBuildRoom(w, 0.5);   // 国庫＝バッファの半分（旧の緩和なしのガードなら止まる額）
            w.FiscalFundingRatio = new Share(r);
            var rg = w.Regions[0];
            var pr = PickBuildable(rg);
            rg.Markets[pr.GoodId].Price = 2.0 * RefAnchor(rg, pr.GoodId);   // relExcess=1.0＝不足の深い財
            pr.SmoothedMargin = 0.5;                                        // 採算も黒字＝#2に頼らず旧判断だけで建つ候補
            StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す

            new UtilityAgent().DecideQuarter(w);

            if (r >= 1) Assert.Equal(1, pr.StateTarget);
            else Assert.Equal(0, WilledCount(w));   // r＜1＝国中どこにも1件も立たない
        }
    }

    /// <summary>(a)並行着工：旧は「全国のどこかに未達の意志があれば**全国** return」＝AI国は世界で同時1件（年4棟）。
    /// 緩和後は意志の残る州だけ静止し、他州は並行して着工する（金の天井＝月次出費の律速は残る）。</summary>
    [Fact]
    public void 州ごとに並行着工する()
    {
        {
            var w = FourNations().Nations[0].World;
            GiveBuildRoom(w, 1.5);
            var active = w.Regions.ToList();
            Assert.True(active.Count >= 2, "テスト前提が崩れた：並行着工は多州国でしか観測できない");
            foreach (var rg in active)   // 全州に「不足の深い黒字財」を1つずつ置く＝州ごとの最良が必ず存在する
            {
                var pr = PickBuildable(rg);
                rg.Markets[pr.GoodId].Price = 2.0 * RefAnchor(rg, pr.GoodId);
                pr.SmoothedMargin = 0.5;
                StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す
            }

            new UtilityAgent().DecideQuarter(w);

            Assert.True(WilledCount(w) >= 2, $"並行着工が起きていない（意志の立った生産者={WilledCount(w)}）");   // 旧＝全国で同時1件
        }
    }

    // ============ (e) #4 AiSupplyChainEyes＝連鎖の律速を読む目 ============

    /// <summary>下流の財が「不足していて儲かる」のに、その材料が配給されている（Fill が低い）とき、
    /// 旧AIは下流を建てて詰まりを深くした。目を持つAIは**上流から**建てる（生産タブでプレイヤーが読むのと同じ「供給:n%」）。</summary>
    [Fact]
    public void 連鎖の目は上流の律速財を先に建てる()
    {
        {
            var w = FourNations().Nations[0].World;
            GiveBuildRoom(w, 1.5);
            var rg = w.Regions[0];
            var (down, up) = FindChainPair(w, rg);
            rg.Markets[down.GoodId].Price = 100.0 * RefAnchor(rg, down.GoodId);   // 下流＝全国で突出した不足（eff≈99）
            down.SmoothedMargin = 1.0;                                            // 旧判断でも建つ候補
            rg.Markets[up.GoodId].LastRation = new Share(0.0);                               // 上流＝配給0％＝連鎖の律速（Fill=0）
            rg.Markets[up.GoodId].Price = 100.0 * RefAnchor(rg, up.GoodId);   // (1966) 律速の上流は不足で値段と儲けが立つ（上流の口の元は上流の財の信号）
            up.SmoothedMargin = 0.0;                                          // (1966) 上流は本線の SmoothedMargin の門の下＝上流の口だけで選ばれる
            // 上流の優先は上流の信号 × (1+(1−Fill))＝2 倍。下流自身は下流の信号 × (1+失業の重み×失業率)＝失業0なら1 ＝argmax が決定論
            foreach (var pp in w.AllPops()) pp.UnemploymentRate = new Share(0.0);
            StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は儲けの信号＝値段の比を儲けへ写す（上流の口は下流の信号の率×2）

            new UtilityAgent().DecideQuarter(w);

            // (2144) c324rs ちょうど 1 → 1 以上（㉜：旧の木は原油の採油の機械の投入〔この線で消した〕で〈原油→機械〉の組を選び、機械の工場の費用 110000 と予算から 1 だった・新しい木は〈鉄→鉄鉱石〉で 4・事前登録 m2144 追記 4）
            Assert.True(up.StateTarget >= 1, $"律速の上流 {Catalog.Goods[up.GoodId].Name} を建てていない（下流 {Catalog.Goods[down.GoodId].Name}・上流 {up.StateTarget}）");     // 律速点から建てる（旧＝価格の高い下流を建てて詰まりを深くする）
            Assert.Equal(0, down.StateTarget);   // 詰まった下流は後回し
        }
    }

    /// <summary>その州で「下流＝非労働の材を実際に使う生産者」と「その材の生産者」の組を探す（財カタログの変更に追随）。</summary>
    private static (Producer Down, Producer Up) FindChainPair(World w, Region rg)
    {
        foreach (var d in rg.Producers)
        {
            if (Catalog.Goods[d.GoodId].Tier == GoodTier.Service || d.Bankrupt || d.ConstructionLeft > 0) continue;
            if (!ReferenceEquals(World.FindFactory(rg, d.GoodId), d)) continue;
            foreach (var it in ProductionDiag.ExplainCost(w, rg, d.GoodId).Items)
            {
                if (it.IsLabor || !(it.Qty > 1e-9)) continue;
                if (it.GoodId < 0 || it.GoodId >= Catalog.Goods.Length) continue;
                if (Catalog.Goods[it.GoodId].Tier == GoodTier.Service) continue;
                var u = World.FindFactory(rg, it.GoodId);
                if (u is null || u.Bankrupt || u.ConstructionLeft > 0 || ReferenceEquals(u, d)) continue;
                if (Catalog.FactorySpec(it.GoodId).Cost > UtilityAgent.FiscalBufferOf(w)) continue;   // 身の丈ゲートに通る上流だけ
                return (d, u);
            }
        }
        throw new InvalidOperationException("テスト前提が崩れた：首都州に『材料を国内で作れる下流財』が1つも無い");
    }

    // ============ (e2) 眠った生産者の採算は着工の門で読まない（(187) 反証役 vb2#1） ============

    /// <summary>★(187) 眠った生産者（<see cref="EconomyStep.SleepState"/>＝1＝発見の門が0 で操業規模0・産出0）は (186) の眠りの間に採算の平滑が止まる
    /// ＝退場したレシピは退場した月の値で凍る。AI の着工の門（採算&gt;0）はその凍った値を読まない＝動いている個体が赤字の財を、凍った正の採算で建てない。
    /// 対照＝同じ盤面で産出をわずかに残す（眠りの条件から外れる＝今のまま採算を読む）と建つ＝門が読んでいるのは眠りの判定そのもの。
    /// 世界の着値の経路（採算を読まない）と連鎖の目（上流を選ぶ）は外してピンする。
    /// ★(260) 門が閉じた個体は眠りの有無に関わらず着工の候補外になった（<see cref="UtilityAgent.FacilityBuildScore"/> が NaN）＝(187) の「眠った個体の採算を読まない」は
    ///   この上位の規則に含まれる。対照は「同じ盤面で発見を済ませて門を開ける」と建つこと（門だけが建たない理由）。</summary>
    [Fact]
    public void 眠った生産者の凍った採算では着工しない()
    {
        foreach (bool asleep in new[] { true, false })
        {
            var w = FourNations().Nations[0].World;   // フランス
            GiveBuildRoom(w, 1.5);
            Assert.Equal(0.0, UtilityAgent.FiscalStressOf(w));   // 前提：財政の門は通る
            Assert.Equal(0, WilledCount(w));                     // 前提：未達の意志ゼロ
            foreach (var rr in w.Regions) foreach (var mm in rr.Markets) mm.LastRation = new Share(1.0);   // 配給の詰まりは無い＝連鎖の目が上流を足さない（上流を選ぶと下流の着工が見えない）
            w.WorldGoodsPrices = null;                           // 世界の着値の経路は閉じる（採算の門を通る候補だけを見る）
            Region? rg = null; Producer? pr = null;
            foreach (var r in w.Regions)
            {
                foreach (var p in r.Producers)
                {
                    if (p.GoodId < 0 || p.GoodId >= Catalog.Goods.Length || Catalog.Goods[p.GoodId].Tier == GoodTier.Service) continue;
                    if (p.Bankrupt || p.ConstructionLeft > 0 || p.BuiltScale > 1e-9 || p.SiteRow >= 0 || p.DiscoveryRow < 0 || p.RetiredByRow >= 0 || Discovery.Gate(r, p) > 0) continue;
                    if (!(Catalog.RefPrices[p.GoodId] > 0) || Catalog.FactorySpec(p.GoodId).Cost > UtilityAgent.FiscalBufferOf(w)) continue;
                    rg = r; pr = p; break;
                }
                if (pr is not null) break;
            }
            Assert.True(pr is not null && rg is not null, "テスト前提が崩れた：発見の門が0 の工場が1つも無い");
            pr!.Scale = 0; pr.Output = asleep ? 0 : 1e-6;   // 眠った個体／産出を残した個体（眠りの条件から外れる）＝どちらも門は閉じている
            Assert.Equal(asleep ? 1 : 0, EconomyStep.SleepState(rg!, pr, w.Coef));
            bool gateOpenControl = !asleep;                  // 2周目＝対照：発見を済ませて門を開ける（眠りの条件からも外れる＝今のまま採算を読む）
            if (gateOpenControl) { (rg!.Discovered ??= new bool[Catalog.Discoveries.Length])[pr.DiscoveryRow] = true; Assert.True(Discovery.Gate(rg, pr) > 0); }
            rg!.Markets[pr.GoodId].Price = 100.0 * RefAnchor(rg, pr.GoodId);   // 不足の深さは突出（他の財に負けない）
            pr.SmoothedMargin = 0.5;                                             // 凍った正の採算
            foreach (var q in rg.Producers) if (q.GoodId == pr.GoodId && !ReferenceEquals(q, pr)) q.SmoothedMargin = -0.5;   // 動いている後継は赤字
            StateBuildSignalTests.ProfitAsPriceAll(w, rg);   // (1966) 点数は州×財の儲けの信号＝値段の比を儲けへ写す（門が閉じた個体は点数が NaN のまま）
            new UtilityAgent().DecideQuarter(w);
            int willed = rg.Producers.Where(q => q.GoodId == pr.GoodId).Sum(q => q.StateTarget);
            if (!gateOpenControl) Assert.Equal(0, willed);                     // 門が閉じていれば凍った採算が正でも建たない
            else Assert.True(willed >= 1, $"対照で建たない（{willed}）＝盤面が着工できない＝番人が空回りしている");
        }
    }

    // ============ (f) #5 AiProtectiveTariff＝保護関税の反射 ============

    /// <summary>「自国産業が赤字」×「その財の輸入が急増」＝壁を作る（1879年独の鉄と穀物・1861年米モリル関税の型）。
    /// EMAはAI個体の記憶なので**同じエージェント**を2四半期続けて呼ぶ（1回目＝記憶の初期化・2回目＝前年比の判定）。</summary>
    [Fact]
    public void 輸入急増と自国財の赤字で関税目標が上がる()
    {
        {
            var w = FourNations().Nations[0].World;
            w.Tariff = 0.5;                     // 現在の関税＝反射の基点（目標は現在＋TariffReactionMax＝0.75）
            int gid = PickBuildable(w.Regions[0]).GoodId;
            foreach (var r in w.Regions)        // 自国産業が押されている（生産規模で加重した平均採算が赤字）
                foreach (var p in r.Producers)
                    if (p.GoodId == gid) { p.SmoothedMargin = -0.5; p.Scale = Math.Max(p.Scale, 1.0); p.Bankrupt = false; }
            double basis = Math.Max(1.0, (0.01 * w.NominalGdpPerMonth).Value);   // 規模の床（名目GDP×0.001）の10倍＝雑音でない輸入
            var imp = new double[Catalog.Goods.Length];
            imp[gid] = basis;
            w.ImportsByGood = imp;

            var agent = new UtilityAgent();
            agent.DecideQuarter(w);                                  // 1回目＝記憶を現在値で初期化（いきなり急増と誤認しない）
            Assert.True(w.Policy.TariffTarget < 0.75 - 1e-9,
                $"記憶の初期化だけで関税が跳ねている（目標={w.Policy.TariffTarget:F3}）");
            imp[gid] = basis * 5.0;                                  // 対EMA比5倍＝急増線1.5を超える
            agent.DecideQuarter(w);                                  // 2回目＝判定

            Assert.True(w.Policy.TariffTarget >= 0.75 - 1e-9,
                        $"輸入急増×自国赤字なのに壁を作らない（目標={w.Policy.TariffTarget:F3}）");
        }
    }

    /// <summary>壁は「自国財」にだけ立てる＝国内に産業の無い財（原料・熱帯産品）の輸入が増えても関税は動かさない。
    /// ＝#5が「輸入急増」単独の反射でないことの番人（貿易/GDP帯を無意味に潰さない）。</summary>
    [Fact]
    public void 自国産業が黒字なら輸入が急増しても関税は動かない()
    {
        var w = FourNations().Nations[0].World;
        w.Tariff = 0.5;
        int gid = PickBuildable(w.Regions[0]).GoodId;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
                if (p.GoodId == gid) { p.SmoothedMargin = 0.5; p.Scale = Math.Max(p.Scale, 1.0); }   // 黒字＝押されていない
        double basis = Math.Max(1.0, (0.01 * w.NominalGdpPerMonth).Value);
        var imp = new double[Catalog.Goods.Length];
        imp[gid] = basis;
        w.ImportsByGood = imp;

        var agent = new UtilityAgent();
        agent.DecideQuarter(w);
        imp[gid] = basis * 5.0;
        agent.DecideQuarter(w);

        Assert.True(w.Policy.TariffTarget < 0.75 - 1e-9,
            $"自国産業が黒字なのに壁を作った（目標={w.Policy.TariffTarget:F3}）");
    }
    // ============ (260) 全国工場目標の「最初の州」の代用も門が閉じた州を選ばない ============

    /// <summary>★(260) 全国工場目標の展開は、物差し（<see cref="UtilityAgent.FacilityBuildScore"/>）が全州で測れない財でも意志を進める（最初の州の代用）。
    /// その代用が門の閉じた州に意志を置くと、着工できない意志は取り下げられて何も起きない＝開いた州があるのに進まない。
    /// 前の州は未発見・後の州は発見済みで、後の州の値段が測れない盤面（全州 NaN）を作り、意志が後の州に立つことを確かめる。</summary>
    [Fact]
    public void 全国工場目標の最初の州の代用は門が閉じた州を選ばない()
    {
        var sim = FourNations();
        World? w = null; int ia = -1, ib = -1; Producer? pa = null, pb = null;
        foreach (var n in sim.Nations)
        {
            for (int i = 0; i < n.World.Regions.Count && pb is null; i++)
            {
                var ra = n.World.Regions[i];
                foreach (var p in ra.Producers)
                {
                    if (p.DiscoveryRow < 0 || p.RetiredByRow >= 0 || p.SiteRow >= 0 || p.GoodId < 0 || Catalog.Goods[p.GoodId].Tier == GoodTier.Service) continue;
                    if (ra.Producers.Count(q => q.GoodId == p.GoodId) != 1) continue;   // 並存レシピの無い財
                    for (int j = i + 1; j < n.World.Regions.Count && pb is null; j++)
                    {
                        var rb = n.World.Regions[j];
                        if (rb.Producers.Count(x => x.GoodId == p.GoodId) != 1) continue;
                        var q = rb.Producers.First(x => x.GoodId == p.GoodId);
                        if (q.DiscoveryRow == p.DiscoveryRow && q.SiteRow < 0) { w = n.World; ia = i; pa = p; ib = j; pb = q; }
                    }
                    if (pb is not null) break;
                }
            }
            if (pb is not null) break;
        }
        Assert.True(pb is not null, "前提の盤面（同じ財の門つき生産者が前後2州にある国）が無い");   // 対照＝前提がある
        int row = pa!.DiscoveryRow, g = pa.GoodId;
        w!.Regions[ia].Discovered = new bool[Catalog.Discoveries.Length];
        w.Regions[ib].Discovered = new bool[Catalog.Discoveries.Length];
        w.Regions[ib].Discovered![row] = true;
        Assert.False(Discovery.Gate(w.Regions[ia], pa) > 0);
        Assert.True(Discovery.Gate(w.Regions[ib], pb!) > 0);
        foreach (var r in w.Regions) if (g < r.Markets.Length) r.Markets[g].Price = double.NaN;   // 全州で物差しが測れない
        w.SetFactoryTarget(g, 5);
        w.StepStateTargets();
        Assert.Equal(0, pa.StateTarget);                      // 閉じた州は代用の最初の州にも選ばれない
        Assert.True(pb!.StateTarget >= 1, "意志が開いた州に立たない");
    }
}
