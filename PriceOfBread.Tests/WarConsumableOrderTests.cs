using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;
using static PriceOfBread.Tests.ConsumableFillByNeedTests;

namespace PriceOfBread.Tests;

/// <summary>(2347) c368mh 国軍は弾薬と馬を平時の必要まで買い、戦時の上乗せは武器庫の財（銃と大砲）だけを、必要の費用を引いた残りの予算で買う。
/// 事前登録 measurements/m2347_20261227_prereg_mh.txt [4]（G1〜G4・G6〜G8・反証の後の G9 と G9b。G5 は Tests.Ui の WarConsumableScreenTests）。
/// 期待は手の数：参照の値段 小銃 2.189・弾薬 1.486・火砲 2.330・馬 0.894、比 1.0・0.8・0.4・0.1、戦時 3 倍。
/// 必要の費用 N＝4.3992u・上乗せの費用 X＝6.242u（u＝0.01×物価の水準×S）。
/// (2431) c388rfp 参照の値段が 1783 年に開いた作り方の費用になった（小銃 1.9834→2.189・火砲 4.077345→2.330）＝手の数と、手の数から置いた予算を同じ式で出し直した（Assert の数と許しの幅は同じ）。下の〈着手前〉〈(2367) の前〉の数は旧の参照のまま。
/// (2367) c373ao 値段の買い控えと予算の割りは 1 度ずつ：割り＝予算÷(必要×値段の門×値段の和)。値段が 2.5 倍（門 0.5）の盤は G8・G9・G11〜G13（事前登録 measurements/m2367_20261228_prereg_ao.txt [4]）。</summary>
[Collection("Instruments")]   // (2367) G8 が計器の全体の口（Instruments.Configure）を開く＝同じ口を使う試験と並べて走らせない
public class WarConsumableOrderTests(Xunit.Abstractions.ITestOutputHelper log)
{
    const double X = 6.242;           // 2×(2.189＋0.4×2.330)
    const double Extra9 = 0.737071;   // (9−N)÷X
    const double Need3 = 0.681942;    // 3÷N
    const double NeedCost = 4.3992; // N＝必要の費用（u 単位）

    static World Nation()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 4242, _ => new UtilityAgent());
        sim.StepQuarter();
        return sim.Nations.Select(n => n.World).First(w => Instruments.NameOf(w) == "フランス");
    }

    /// <summary>戦時の倍率 war・陸の予算 budget×u の盤。市場は全ての財が山積み・武器庫は空＝武器庫の中身がその月の納入。</summary>
    static double Set(Region r, Coefficients c, double war, double budget)
    {
        Arm(r, c, war, supply: 1000.0, held: 0.0);
        foreach (var (g, rate, _) in Land) r.Markets[g].Stock = S * rate * 1000.0;
        double u = 0.01 * r.PriceLevel * S;
        r.MilitaryBudget = r.MilitaryBudgetCeiling = budget * u;
        r.NavalOrder = null;
        r.Markets[Catalog.CrudeOilId].LastProduced = 0;   // (2445) 先月の原油の産出 0＝輜重の燃料の無い盤（銃・大砲・弾薬・馬だけの手の数）。燃料の盤は Fuel が置く
        return u;
    }

    /// <summary>1 か月の納入÷平時の必要（財ごと）。銃と大砲は武器庫、弾薬と馬は〈同じ盤で予算だけ 0〉との需要の差×配り率。</summary>
    static Dictionary<int, double> Got(double war, double budget)
    {
        var w = Nation(); var r = w.Region; Set(r, w.Coef, war, budget);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        var w0 = Nation(); var r0 = w0.Region; Set(r0, w0.Coef, war, 0.0);
        EconomyStep.Run(r0, w0.Coef, 1.0, w0.Bank, w0);
        var got = new Dictionary<int, double>();
        foreach (var (g, rate, durable) in Land)
        {
            Assert.Equal(1.0, r.Markets[g].LastRation.Value, 12);   // 前提：市場は足りている
            got[g] = durable ? r.ArmsStock![g] / (S * rate) : (r.Markets[g].LastDemand - r0.Markets[g].LastDemand) / (S * rate);
        }
        return got;
    }

    [Theory]
    [InlineData(1e6)]
    [InlineData(9.0)]
    public void G1_戦時でも弾薬と馬は必要ちょうどを買う(double budget)
    {
        var got = Got(3.0, budget);
        Assert.Equal(1.0, got[Catalog.AmmunitionId], 9);   // 着手前は 3 倍・1.84 倍
        Assert.Equal(1.0, got[Catalog.HorseId], 9);
    }

    [Fact]
    public void G2_予算が足りない戦時は浮いた分が銃と大砲へ行く()
    {
        var got = Got(3.0, 9.0);
        const double before = 3.0 * 9.0 / 13.1976;   // (2347) の着手前の式の手の数（3N＝13.1976）＝2.0458
        foreach (int g in new[] { Catalog.RifleId, Catalog.ArtilleryId })
        {
            Assert.Equal(1.0 + 2.0 * Extra9, got[g], 5);   // 2.47414
            Assert.True(got[g] > 1.16 * before, $"財 {g}：{got[g]}・着手前 {before}");
        }
    }

    [Theory]
    [InlineData(3.0)]
    [InlineData(1.0)]
    public void G2b_予算が足りれば銃と大砲は戦時の倍率だけ買う(double war)
    {
        var got = Got(war, 1e6);
        Assert.Equal(1.0, got[Catalog.RifleId] / war, 9);   // 値段の門は 0.01 倍の値段でも 1−3e-10＝倍率との比で読む
        Assert.Equal(1.0, got[Catalog.ArtilleryId] / war, 9);
        Assert.Equal(1.0, got[Catalog.AmmunitionId], 9);
    }

    [Theory]
    [InlineData(1e6)]
    [InlineData(3.0)]
    public void G3_平時の見積もりは着手前とビットまで同じで_発注と払いは望む量の費用で割った式(double budget)
    {
        var w = Nation(); var r = w.Region; var c = w.Coef;
        Set(r, c, 1.0, budget);
        var rates = new double[c.MilitaryGoods.Length];
        for (int k = 1; k <= 50; k++)
        {
            r.MilitaryScalePeace = r.MilitaryScale = S * (1.0 + k / 7.0);   // 割り切れない規模
            for (int b = 0; b < rates.Length; b++)
            {
                int g = c.MilitaryGoods[b];
                rates[b] = Land.FirstOrDefault(x => x.Id == g).Rate;
                r.Markets[g].Price = 0.01 * Catalog.RefPrices[g] * (1.0 + b / 11.0 + k / 13.0);
            }
            double est = 0;   // 着手前の式：見積もり＝Σ規模×比×乗数×値段・割り＝min(1, 予算÷見積もり)・発注＝規模×比×乗数×割り
            for (int b = 0; b < rates.Length; b++) est += r.MilitaryScale * rates[b] * EconomyStep.LandMul(c, c.MilitaryGoods[b]) * r.Markets[c.MilitaryGoods[b]].Price;
            double want = 0;   // (2367) 望む量の費用＝Σ規模×比×乗数×値段×門（門＝1÷(1＋(値段÷参照÷2.5)^4)）。割りの分母はこちら
            for (int b = 0; b < rates.Length; b++) { int g = c.MilitaryGoods[b]; double p = r.Markets[g].Price; want += r.MilitaryScale * rates[b] * EconomyStep.LandMul(c, g) * p / (1.0 + Math.Pow(p / (Catalog.RefPrices[g] * r.PriceLevel) / 2.5, 4)); }
            double afford = Math.Min(1.0, r.MilitaryBudgetCeiling / want);
            var plan = EconomyStep.PlanBaseArms(r, c, rates, r.MilitaryBudgetCeiling, 0);   // 原油の無い盤＝燃料は 0
            Bits(est, plan.EstCost); Near(want * afford, plan.PaidCost);
            for (int b = 0; b < rates.Length; b++)
            {
                double mul = EconomyStep.LandMul(c, c.MilitaryGoods[b]);
                Near(r.MilitaryScale * rates[b] * mul * afford, plan.Order(EconomyStep.BaseArmsNeedQty(r, rates[b], mul), EconomyStep.BaseArmsWarQty(r, c, b, rates[b], mul)));
            }
        }
    }

    static void Near(double e, double a) => Assert.True(Math.Abs(a - e) <= 1e-12 * Math.Abs(e), $"期待 {e:R}・実際 {a:R}");
    static void Bits(double e, double a) => Assert.Equal(BitConverter.DoubleToInt64Bits(e), BitConverter.DoubleToInt64Bits(a));

    [Fact]
    public void G4_必要に届かない予算では戦時も平時と同じだけ弾薬を買う()
    {
        var war = Got(3.0, 3.0); var peace = Got(1.0, 3.0);
        foreach (var (g, _, _) in Land)
        {
            Assert.Equal(Need3, war[g], 5);
            Assert.Equal(peace[g], war[g], 9);
        }
    }

    /// <summary>値段が参照の 2.5 倍＝値段の門 0.5（建設率の半減点）・戦時 3 倍・予算 budget の盤。supply≧0 なら弾薬と馬の市場の在庫＝平時の必要×supply。</summary>
    static World Dear(double budget, double supply = -1)
    {
        var w = Nation(); DearSet(w, budget, supply);
        EconomyStep.Run(w.Region, w.Coef, 1.0, w.Bank, w);
        return w;
    }

    /// <summary>戻り値＝予算の単位（値段を 0.01 倍から 2.5 倍へ＝u×250）。</summary>
    static double DearSet(World w, double budget, double supply = -1)
    {
        var r = w.Region; double u = Set(r, w.Coef, 3.0, budget * 250.0);
        foreach (var (g, rate, durable) in Land)
        {
            r.Markets[g].Price = 2.5 * Catalog.RefPrices[g] * r.PriceLevel;
            if (supply >= 0 && !durable) r.Markets[g].Stock = S * rate * supply;
        }
        return u * 250.0;
    }

    /// <summary>1 か月の納入÷平時の必要（銃と大砲は空から始めた武器庫、弾薬と馬は予算だけ 0 の双子との需要の差）。前提：市場は足りている。</summary>
    static double GotOver(Region r, Region r0, int g, double rate, bool durable)
    {
        Assert.Equal(1.0, r.Markets[g].LastRation.Value, 12);
        return (durable ? r.ArmsStock![g] : r.Markets[g].LastDemand - r0.Markets[g].LastDemand) / (S * rate);
    }

    /// <summary>(2367) 値段の門 0.5・戦時 3 倍。望む量の費用＝平時 2.1996・上乗せ 3.121（必要の費用の半分）。手の数：
    /// 予算 1.0998＝全ての財 0.25 倍（着手前 0.125）・2.1996＝0.5 倍（着手前 0.25）・3.7601（上乗せの半分まで）＝弾薬と馬 0.5・銃と大砲 1.0（着手前 0.434686）・9＝弾薬と馬 0.5 のまま〔値段の買い控えは残る〕・銃と大砲 1.5（着手前 1.068218）。
    /// 払いは min(予算, 5.3206)＝足りない予算は使い切り、超えない（着手前は半分を使い残した）。</summary>
    [Theory]
    [InlineData(1.0998, 0.25, 0.25)]
    [InlineData(2.1996, 0.5, 0.5)]
    [InlineData(3.7601, 0.5, 1.0)]
    [InlineData(9.0, 0.5, 1.5)]
    public void G11_値段が高い月は望む量を1度だけ決めて_予算が足りない分だけ減らす(double budget, double consumable, double arms)
    {
        var w = Nation(); double unit = DearSet(w, budget); var r = w.Region; var r0 = Dear(0.0).Region;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        foreach (var (g, rate, durable) in Land)
            Assert.Equal(durable ? arms : consumable, GotOver(r, r0, g, rate, durable), 5);
        double paid = (r.StateSpent[(int)TreasuryCat.Army] - r.SoldierPayBudget) / unit;
        Assert.Equal(Math.Min(budget, 5.3206), paid, 5);
        Assert.True(paid <= budget * (1 + 1e-9), $"払い {paid:R} が予算 {budget:R} を超えた");
    }

    /// <summary>(2383) 軍の請求（予算の信号 MilitaryAffordRaw＝予算÷見積もり）の見積もりは、値段の門の前の費用のまま：値段が 2.5 倍（門 0.5）・戦時 3 倍の盤で、見積もり÷単位＝必要 4.3992＋上乗せ 6.242＝10.6412（手の数）。
    /// 払いの割り（G11）は望む量の費用 5.3206（＝その半分）を見ている＝請求と割りの分母は別の物差し。予算 3.0 なら 3÷10.6412＝0.281923。突然変異「見積もりにも値段の門を掛ける」→ 3÷5.3206＝0.563846 で赤。</summary>
    [Fact]
    public void G11b_軍の請求は値段の門の前の費用のまま()
    {
        var w = Nation(); DearSet(w, 3.0); var r = w.Region;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(3.0 / 10.6412, r.MilitaryAffordRaw, 5);
        Assert.Equal(0.281923, r.MilitaryAffordRaw, 5);
    }

    /// <summary>(2387) c377sm 軍の請求の割り当ての側：EconomyStep.MilitaryProcurementNeed（予算の信号と別の入口）も値段の門の前の費用を返す。値段 2.5 倍（門 0.5）の同じ盤で、戦時 3 倍の請求－平時の請求＝上乗せの費用 6.242（手の数・単位 2.5×物価の水準×S）。平時の請求は必要の費用 4.3992（上の段の財が足す分があれば差だけが基本段の物＝上の段は戦時の倍に依らない）。
    /// 突然変異：EconomyStep.MilitaryProcurementNeed の中の PlanBaseArms(…).EstCost だけに値段の門 0.5 を掛ける（EstCost → NeedWantCost＋WarWantCost）→ 先の Assert（平時の行）が 2.1996 で赤（その行を外すと差は 3.121）・G11b（予算の信号の側）は緑のまま。</summary>
    [Fact]
    public void G11c_軍需調達の必要額は値段の門の前の費用で_戦時の上乗せは手の数だけ増える()
    {
        var wWar = Nation(); double unit = DearSet(wWar, 3.0);
        var wPeace = Nation(); DearSet(wPeace, 3.0);
        var rp = wPeace.Region; rp.MilitaryScale = rp.MilitaryScalePeace; rp.MilitaryWarMultLast = 1.0;
        double war = EconomyStep.MilitaryProcurementNeed(wWar.Region, wWar.Coef);
        double peace = EconomyStep.MilitaryProcurementNeed(rp, wPeace.Coef);
        Assert.Equal(4.3992, peace / unit, 5);   // 試験の盤では上の段の財が足す分は 0
        Assert.Equal(6.242, (war - peace) / unit, 5);
    }

    [Fact]
    public void G12_予算0の月は注文0で_予算が戻れば注文も戻る()
    {
        var w = Nation(); var r = w.Region;
        DearSet(w, 0.0); EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(0.0, r.ArmsStock![Catalog.RifleId]); Assert.Equal(0.0, r.ArmsStock[Catalog.ArtilleryId]);
        Assert.Equal(0.0, r.StateSpent[(int)TreasuryCat.Army] - r.SoldierPayBudget, 9);
        DearSet(w, 9.0); EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(1.5, r.ArmsStock![Catalog.RifleId] / (S * Rifle), 5);
        Assert.Equal(1.5, r.ArmsStock[Catalog.ArtilleryId] / (S * Artillery), 5);
    }

    /// <summary>(2367) 財ごとに門が違う平時の盤：弾薬だけ 2.5 倍（門 0.5）、小銃・大砲・馬は参照の値段（門 1÷(1＋0.4^4)＝0.975039）。望む量の費用 4.616265（参照の値段の単位）・予算はその半分 2.308133。
    /// 手の数：弾薬 0.25・ほか 0.487520。分母を〈必要×値段〉6.1824 にすると割りは 0.373339、門を財の平均で掛けると比 0.25：0.4875 が崩れる。</summary>
    [Fact]
    public void G13_高い財だけを控え_安い財の割りは高い財の門で減らない()
    {
        World Mixed(double budget)
        {
            var w = Nation(); var r = w.Region; Set(r, w.Coef, 1.0, budget * 100.0);
            foreach (var (g, _, _) in Land) r.Markets[g].Price = (g == Catalog.AmmunitionId ? 2.5 : 1.0) * Catalog.RefPrices[g] * r.PriceLevel;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return w;
        }
        var a = Mixed(2.308132605).Region; var z = Mixed(0.0).Region;
        foreach (var (g, rate, durable) in Land)
            Assert.Equal(g == Catalog.AmmunitionId ? 0.25 : 0.487520, GotOver(a, z, g, rate, durable), 5);
    }

    /// <summary>反証役の点検（中）：世界の戦時の行の 94% は値段の門が 1 に届かない。門は必要の量の発注にも掛かる＝弾薬は必要に届かず、着手前より減る。受けた規則として数で固定する。
    /// 手の数：弾薬・馬 0.5。(2367) 銃と大砲は割りの分母が望む量の費用になって 0.5×(1＋2)＝1.5（(2367) の前は予算の割りも値段を読み 1.068218）・充足 (0.9×0.5＋1.4×0.02×1.5)÷2.3＝0.213913（同 0.208657）。予算 9 は望む量の費用 5.3206 に足りている＝残る 0.5 は値段の買い控えだけ（作者 2026-08-03 の指示）。</summary>
    [Fact]
    public void G9_予算が足りても値段が高い月は弾薬を必要の半分しか買わない()
    {
        var r = Dear(9.0).Region; var r0 = Dear(0.0).Region;
        foreach (var (g, rate, durable) in Land)
        {
            Assert.Equal(1.0, r.Markets[g].LastRation.Value, 12);   // 前提：市場は足りている
            double got = durable ? r.ArmsStock![g] : r.Markets[g].LastDemand - r0.Markets[g].LastDemand;
            Assert.Equal(durable ? 1.5 : 0.5, got / (S * rate), 5);
        }
        Assert.Equal(0.213913, r.MilitaryEquipFill, 5);
    }

    /// <summary>品薄：弾薬と馬の在庫が必要の 0.3 倍（月の頭に弾薬 0.5%・馬 4% が傷む）。届く量 A を、国の注文 o とほかの買い手の注文 D が注文の比で分ける＝o×min(1, A÷(o＋D))。
    /// o は手の数（必要×0.5）・A と D は国の予算が 0 の双子の市場から。着手前の値 before はログだけ（分け前の式は注文について増える一方なので hand と before の大小は式から決まる＝Assert にしない）。</summary>
    [Fact]
    public void G9b_品薄の月は必要の量の注文の分だけ配られる()
    {
        var r = Dear(9.0, 0.3).Region; var r0 = Dear(0.0, 0.3).Region;
        double fill = 0;
        foreach (var (g, rate, durable) in Land)
        {
            if (durable) { fill += 0.02 * r.ArmsStock![g]; Assert.Equal(1.5, r.ArmsStock[g] / (S * rate), 5); continue; }
            double need = S * rate, a = 0.3 * need * (1.0 - (g == Catalog.HorseId ? 0.04 : 0.005)) + r0.Markets[g].LastProduced, d = r0.Markets[g].LastDemand;
            double Take(double o) => o * Math.Min(1.0, a / (o + d));
            double got = (r.Markets[g].LastDemand - d) * r.Markets[g].LastRation.Value, hand = Take(0.5 * need), before = Take(0.919768 * need);
            Assert.True(r.Markets[g].LastRation.Value < 0.99, $"前提：財 {g} は品薄（配り率 {r.Markets[g].LastRation.Value}）");
            log.WriteLine($"財 {g}：届く量 {a / need}・ほかの買い手 {d / need}・国 {got / need}・着手前 {before / need}（必要＝1）");
            Assert.Equal(hand / need, got / need, 6);
            fill += got;
        }
        Assert.Equal(fill / (S * Sum), r.MilitaryEquipFill, 6);
    }

    /// <summary>輜重の燃料（原油）：戦時の規模の倍率 war・陸の予算 budget×u・先月の原油の産出が門を越える盤（oil）か門の下の盤で、予算 0 の双子との原油の需要の差÷(S×MotorFuelRate)。
    /// 本体は basePlan.Order(平時の規模×率, (今の規模−平時)×率)×値段の門＝銃と大砲と同じ割り（EconomyStep.cs の輜重の燃料の行）。弾薬と馬は戦時の上乗せが 0（消耗品）なので平時の必要の 1 倍＝燃料の割りは弾薬と違う。
    /// pay≧0 なら払いの予算 MilitaryBudget だけを pay×u へ置く（割りの予算 MilitaryBudgetCeiling は budget×u のまま）＝割りが必要を賄っても、払いの残りが上位の段（機関銃・戦車・空軍の燃料）へ流れない盤を作れる。</summary>
    static double Fuel(double war, double budget, bool oil, double pay = -1.0)
    {
        double Demand(double bud)
        {
            var w = Nation(); var r = w.Region; var c = w.Coef; double u = Set(r, c, war, bud);
            if (pay >= 0 && bud > 0) r.MilitaryBudget = pay * u;
            w.Discovered![Catalog.DiscoveryRowOf(Catalog.AutomobileId, "")] = true; r.Discovered = w.Discovered;   // (2445) 輜重の燃料は自動車の発見の後だけ立つ
            r.Markets[Catalog.AutomobileId].Price = 0.01 * Catalog.RefPrices[Catalog.AutomobileId] * r.PriceLevel; r.Markets[Catalog.AutomobileId].Stock = 1e9;
            var m = r.Markets[Catalog.CrudeOilId];
            m.Price = 0.01 * Catalog.RefPrices[Catalog.CrudeOilId] * r.PriceLevel; m.Stock = 1e9;   // 値段の門 1・市場は山積み
            m.LastProduced = Colonial.OilViableProductionFrac * S * war * c.MotorFuelRate * (oil ? 2.0 : 0.5);   // (2445) 門が読む先月の産出＝門（戦時の規模の必要の 0.25）の 2 倍か半分
            EconomyStep.Run(r, c, 1.0, w.Bank, w);
            return m.LastDemand;
        }
        double rate = Nation().Coef.MotorFuelRate;
        Assert.True(rate > 0, "前提：輜重の燃料の率");
        return (Demand(budget) - Demand(0.0)) / (S * rate);
    }

    [Fact]
    public void G10_輜重の燃料は平時の必要に戦時の上乗せを予算の余りの分だけ足して注文する()
    {
        double f = 0.05 * Catalog.RefPrices[Catalog.CrudeOilId] + 0.02 * Catalog.RefPrices[Catalog.AutomobileId];   // (2445) 輜重の燃料と、発見済みに置いた自動車の必要の費用（u 単位・どちらも戦時の上乗せは 2 倍）＝割りの分母にも入る（前は銃と大砲の割りをそのまま使い、燃料の代金は予算の外だった）
        double war = Fuel(3.0, 9.0, true);
        Assert.Equal(1.0 + 2.0 * (9.0 - NeedCost - f) / (X + 2.0 * f), war, 5);      // 銃と大砲と同じ割り（弾薬と馬は平時の必要の 1 倍）。戦時の倍率 3 をそのまま掛けた 3 でも・平時の必要だけの 1 でもない
        Assert.Equal(3.0 / (NeedCost + f), Fuel(1.0, 3.0, true), 5);   // 平時：予算が必要に届かない盤は 予算÷必要の費用 の割り
        Assert.Equal(1.0, Fuel(1.0, 9.0, true, pay: NeedCost + f), 5);   // 平時で割りの予算が必要を賄う盤（9u＞必要 4.3992u）は必要の 1 倍＝払いの予算を必要の費用ちょうどに置き、上位の段へ余りを流さない（払いも 9u なら上位の段が原油を足して 1 倍にならない）
        Assert.Equal(0.0, Fuel(3.0, 9.0, false), 12);  // 原油の産出が門（必要の 0.25）に届かなければ注文を立てない（供給実在の門）
    }

    [Fact]
    public void G6_国庫の払いは予算ちょうどで_州の貯蓄へ全部届く()
    {
        var w = Nation(); var r = w.Region;
        double u = Set(r, w.Coef, 3.0, 9.0), s0 = r.SumSavings().Value;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double paid = r.StateSpent[(int)TreasuryCat.Army] - r.SoldierPayBudget;
        Assert.True(Math.Abs(paid - 9.0 * u) <= 1e-9 * paid, $"陸軍の払い {paid:R}・予算 {9.0 * u:R}");
        double external = r.StateSpent.Sum(), ds = r.SumSavings().Value - s0;
        Assert.True(Math.Abs(ds - external) <= 1e-3 * paid, $"州の貯蓄の増え {ds:R}・国庫の払い {external:R}・武器の払い {paid:R}");
    }

    [Fact]
    public void G7_戦時の必要額の増しは銃と大砲の上乗せだけ()
    {
        var w = Nation(); var r = w.Region; var c = w.Coef;
        double u = Set(r, c, 1.0, 1e6), peace = EconomyStep.MilitaryProcurementNeed(r, c);
        r.MilitaryScale = 3.0 * S; r.MilitaryWarMultLast = 3.0;
        double war = EconomyStep.MilitaryProcurementNeed(r, c);
        Assert.Equal(X, (war - peace) / u, 5);   // 着手前は 9.785076
    }

    /// <summary>値段 0.01 倍（門 1・予算 9u）と、(2367) 値段 2.5 倍（門 0.5・予算 3.7601＝上乗せの望む量の半分まで）の 2 盤。arms・consumable＝発注÷平時の必要の手の数。</summary>
    [Theory]
    [InlineData(0.01, 9.0, 1.0, 1 + 2 * Extra9, 1.0)]
    [InlineData(2.5, 3.7601, 0.5, 1.0, 0.5)]
    public void G8_計器の発注の写しも同じ手の数(double price, double budget, double gate, double arms, double consumable)
    {
        const ulong seed = 4242;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mh_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("armsfill_s");
        try
        {
            var sim = new MultiNationSim(WorldData.Nations(), seed, _ => new UtilityAgent());
            Instruments.Phase(sim, seed, "open");
            sim.StepQuarter();
            var w = sim.Nations.Select(n => n.World).First(x => Instruments.NameOf(x) == "フランス"); var r = w.Region;
            Instruments.PriceStep(w, 1.0, 1.0, 0.0, 0.0, 0.0, early: true);   // 計器の値段の門が読む〈締めの物価〉を、発注の時の州の物価にそろえる
            double u = Set(r, w.Coef, 3.0, 9.0), unit = u * price / 0.01;
            void Prices() { foreach (var (g, _, _) in Land) r.Markets[g].Price = price * Catalog.RefPrices[g] * r.PriceLevel; }
            Prices(); r.MilitaryBudget = r.MilitaryBudgetCeiling = budget * unit;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            Prices();   // 発注の時の値段へ戻す（月の終わりに動いた分）
            r.MilitaryBudgetCeiling = budget * unit;
            Instruments.Quarter(sim, seed, 100);
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"armsfill_s{seed}.tsv"));
            var h = lines[0].Split('\t'); var row = lines.Skip(1).Select(l => l.Split('\t')).Single(x => x[0] == "q100" && x[2] == "フランス");
            double D(string n) => double.Parse(row[Array.IndexOf(h, n)], System.Globalization.CultureInfo.InvariantCulture);
            foreach (var (name, rate, k) in new[] { ("rifle", Rifle, arms), ("artillery", Artillery, arms), ("ammo", Ammo, consumable), ("horse", Horse, consumable) })
            {
                Assert.Equal(k, D(name + "OrderQty") / (S * rate), 5);
                Assert.Equal(k, D(name + "GotQty") / (S * rate), 5);
                Assert.Equal(k / 3.0 / gate, D(name + "AffordShare"), 5);   // 割り＝発注÷(戦時の必要×値段の門)
                Assert.Equal(gate, D(name + "PriceGateShare"), 5);
                Assert.Equal(3.0, D(name + "WantQty") / (S * rate), 9);
            }
            // エンジンの側：武器庫は空から始めた＝中身がその月の納入（計器の写しがエンジンの発注と離れたら赤）
            Assert.Equal(r.ArmsStock![Catalog.RifleId] / S, D("rifleGotQty") / S, 5);
            Assert.Equal(r.ArmsStock[Catalog.ArtilleryId] / S, D("artilleryGotQty") / S, 5);
            Assert.Equal(D("engineEquipFillShare"), D("fillContribQtyTotal") / D("wantQtyTotal"), 8);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
