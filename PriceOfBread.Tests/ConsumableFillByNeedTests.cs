using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2323) c363af 弾薬と馬（摩耗 1＝武器庫に残らない財）の寄与は、その財の必要の量まで＝余った消耗品が銃と大砲の不足を埋めない。
/// 事前登録 measurements/m2323_20261227_prereg_af.txt [3]（G1〜G7・G7 は InstrumentsArmsTests の A4）。
/// (2347) 国軍は消耗品を必要の量までしか買わない＝必要の 3 倍の納入は関数へ直に渡して見る。盤の側は〈必要ちょうどを買い、充足は手の式のまま〉。
/// 期待は手の数：1783 年の基本段の必要の比＝小銃 1.0・弾薬 0.8・大砲 0.4・馬 0.1（和 2.3）と、市場の配り率・武器庫の中身・値段だけから作る（エンジンの充足の関数を呼ばない）。</summary>
public class ConsumableFillByNeedTests
{
    internal const double Rifle = 1.0, Ammo = 0.8, Artillery = 0.4, Horse = 0.1, Sum = 2.3;
    internal const double S = 1000.0;   // 平時の軍の規模（盤で置く）
    internal static readonly (int Id, double Rate, bool Durable)[] Land =
        [(Catalog.RifleId, Rifle, true), (Catalog.AmmunitionId, Ammo, false), (Catalog.ArtilleryId, Artillery, true), (Catalog.HorseId, Horse, false)];

    static World Nation()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 4242, _ => new UtilityAgent());
        sim.StepQuarter();
        return sim.Nations.Select(n => n.World).First(w => Instruments.NameOf(w) == "フランス");
    }

    /// <summary>首都の州に、平時の規模 S・戦時の倍率 war・使い切れない予算・安い値段（値段の門 1）を置く。弾薬と馬の在庫＝平時の必要×supply、銃と大砲の在庫 0、武器庫＝目標×held。</summary>
    internal static void Arm(Region r, Coefficients c, double war, double supply, double held)
    {
        // 前提：手の数の比と、未発見の汽船・自動車が必要に入らない事
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
        {
            int g = c.MilitaryGoods[b];
            if (Array.IndexOf(c.FleetGoodIds, g) >= 0) continue;
            var hand = Land.FirstOrDefault(x => x.Id == g);
            Assert.Equal(hand.Rate, c.MilitaryRates[b] * Discovery.GoodGate(r, g), 12);
        }
        c.ArmsWarWearScale = 0.0;   // 武器庫の減りは平時と同じ＝寄与の数え方だけを見る
        r.MilitaryScalePeace = S; r.MilitaryScale = S * war; r.MilitaryWarMultLast = war;
        r.MilitaryBudget = 1e12; r.MilitaryBudgetCeiling = 1e12;
        r.ArmsStock ??= new Dictionary<int, double>();
        foreach (var (g, rate, durable) in Land)
        {
            r.Markets[g].Price = 0.01 * Catalog.RefPrices[g] * r.PriceLevel;
            r.Markets[g].Stock = durable ? 0.0 : S * rate * supply;
            if (durable) r.ArmsStock[g] = held * S * rate / 0.02;   // 目標＝必要÷摩耗 0.02
        }
    }

    /// <summary>買えた量＝発注（武器庫の財は戦時の規模×比・(2347) 消耗品は平時の規模×比。予算と値段の門は 1）×市場の配り率。</summary>
    internal static double Bought(Region r, double war, int g, double rate) => S * (g == Catalog.AmmunitionId || g == Catalog.HorseId ? 1.0 : war) * rate * r.Markets[g].LastRation.Value;

    /// <summary>手の式の充足＝(弾薬と馬の min(必要, 買えた量)＋銃と大砲の 必要×武器庫÷目標)÷必要の和。</summary>
    internal static double HandFill(Region r, double war)
    {
        double sum = 0;
        foreach (var (g, rate, durable) in Land)
            sum += durable ? S * rate * Math.Min(1.0, r.ArmsStock![g] / (S * rate / 0.02)) : Math.Min(S * rate, Bought(r, war, g, rate));
        return sum / (S * Sum);
    }

    static double Multiple(Region r, double war, int g, double rate) => Bought(r, war, g, rate) / (S * rate);

    [Fact]
    public void G1_弾薬と馬が必要の3倍届いても銃と大砲の不足は埋まらない()
    {
        var w = Nation(); var r = w.Region;
        // 関数：必要の 3 倍の納入を直に渡す＝寄与は必要まで
        foreach (var (g, rate, _) in Land.Where(x => !x.Durable))
            Assert.Equal(S * rate, EconomyStep.ArmsFillContribution(r, w.Coef, w.Coef.MilitaryGoods, Array.IndexOf(w.Coef.MilitaryGoods, g), S * rate, 3.0 * S * rate, rate, S, 1.0, new Dictionary<int, double>(), false));
        Arm(r, w.Coef, war: 3.0, supply: 1000.0, held: 0.0);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(1.0, Multiple(r, 3.0, Catalog.AmmunitionId, Ammo), 9);   // 前提：必要ちょうどを買えた（配り率 1）
        Assert.Equal(1.0, Multiple(r, 3.0, Catalog.HorseId, Horse), 9);
        double arms = Land.Where(x => x.Durable).Sum(x => x.Rate * r.ArmsStock![x.Id] / (S * x.Rate / 0.02)) / Sum;
        Assert.InRange(arms, 0.0, 0.02);   // 前提：銃と大砲はほぼ 0（その月の作り手の分だけ）
        Assert.Equal(0.9 / 2.3 + arms, r.MilitaryEquipFill, 5e-10);   // 0.391・(2377) 差で比べる（G1b と同じ直し・丸めの境をまたぐ試験のバグ）
    }

    [Fact]
    public void G1b_武器庫が半分なら充足は手の式の7割で_1にならない()
    {
        var w = Nation(); var r = w.Region;
        Arm(r, w.Coef, war: 3.0, supply: 1000.0, held: 0.5);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(1.0, Multiple(r, 3.0, Catalog.AmmunitionId, Ammo), 9);
        Assert.InRange(r.MilitaryEquipFill, 0.67, 0.72);   // (0.9＋1.4×0.49)÷2.3＝0.690 と、その月の作り手の分
        Assert.Equal(HandFill(r, 3.0), r.MilitaryEquipFill, 5e-10);   // (2376) 9 桁に丸めてから比べると、差 1.0e-10 が丸めの境をまたいだ木で赤になる＝差で比べる（通る差の最大は 1e-9 未満から 5e-10 へ狭まる・G1c と同じ直し）
    }

    [Theory]
    [InlineData(0.6)]   // 市場に必要の 6 割前後
    [InlineData(2.4)]   // 市場に必要の 2 倍を超える在庫（(2347) から買うのは必要まで）
    public void G1c_戦時でも寄与は平時の必要で数える(double supply)
    {
        var w = Nation(); var r = w.Region;
        Arm(r, w.Coef, war: 3.0, supply: supply, held: 0.0);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double m = Multiple(r, 3.0, Catalog.AmmunitionId, Ammo);
        Assert.InRange(m, Math.Min(1.0, supply) - 0.4, supply < 1.0 ? 0.999 : 1.0);   // 前提：0.6 の盤は必要に届かず、2.4 の盤は必要まで
        Assert.Equal(HandFill(r, 3.0), r.MilitaryEquipFill, 1e-9);   // 差で比べる：9 桁に丸めてから比べると、差が 6e-11 でも丸めの境をまたいだ盤で赤になる（医療の材料を変えた木で起きた・差そのものは前と同じ）
    }

    [Fact]
    public void G2_全ての財が必要の量なら充足は1()
    {
        var w = Nation(); var r = w.Region;
        Arm(r, w.Coef, war: 1.0, supply: 1000.0, held: 1.0);
        foreach (var (g, rate, durable) in Land) if (durable) r.Markets[g].Stock = S * rate * 1000.0;   // 減った分（目標×0.02＝必要）を買い足せる
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(1.0, Multiple(r, 1.0, Catalog.AmmunitionId, Ammo), 9);
        Assert.Equal(1.0, r.MilitaryEquipFill, 5e-10);   // (2377) 差で比べる（G1b と同じ直し・丸めの境をまたぐ試験のバグ）
    }

    [Fact]
    public void G3_必要より少ない納入は寄与が納入とビットまで同じ()
    {
        var w = Nation(); var r = w.Region; var c = w.Coef;
        // 関数：割り切れない比の納入 200 個（割って掛け直すと最後の桁が動く）
        int iAmmo = Array.IndexOf(c.MilitaryGoods, Catalog.AmmunitionId);
        for (int k = 1; k <= 200; k++)
        {
            double want = S * Ammo * (1.0 + k / 7.0), got = want * k / 201.0;
            double x = EconomyStep.ArmsFillContribution(r, c, c.MilitaryGoods, iAmmo, want, got, Ammo, S, 1.0, new Dictionary<int, double>(), false);
            Assert.Equal(BitConverter.DoubleToInt64Bits(got), BitConverter.DoubleToInt64Bits(x));
        }
        // 盤：弾薬と馬が必要の半分前後しか届かない国
        Arm(r, c, war: 3.0, supply: 0.5, held: 0.0);
        EconomyStep.Run(r, c, 1.0, w.Bank, w);
        Assert.InRange(Multiple(r, 3.0, Catalog.AmmunitionId, Ammo), 0.2, 0.95);   // 前提：必要に届かない
        double sum = 0;
        foreach (var (g, rate, durable) in Land)
            sum += durable ? S * rate * r.ArmsStock![g] / (S * rate / 0.02) : Bought(r, 3.0, g, rate);   // 必要までの切りを使わない手の式
        Assert.Equal(sum / (S * Sum), r.MilitaryEquipFill, 5e-10);   // (2377) 差で比べる（G1b と同じ直し・丸めの境をまたぐ試験のバグ）
    }

    [Fact]
    public void G4_反乱勢力の武器庫と規模でも寄与は必要まで()
    {
        // 運動の発注は必要×(1 以下の率)＝世界では必要を超えない。同じ関数に運動の引数で必要の 3 倍を渡して確かめる。
        var sim = new Simulation(NationConfig.Britain().ToScenario(42), new NullAgent());
        sim.Run(20);
        var w = sim.World; var c = w.Coef; var r = w.Region;
        const double scale = 40.0;
        var stock = new Dictionary<int, double>();
        double want = 0, sum = 0;
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
        {
            var hand = Land.FirstOrDefault(x => x.Id == c.MilitaryGoods[b]);
            if (hand.Rate == 0.0) continue;
            double need = scale * hand.Rate; want += need;
            double got = hand.Durable ? 0.0 : 3.0 * need;
            double x = EconomyStep.ArmsFillContribution(r, c, c.MilitaryGoods, b, need, got, hand.Rate, scale, 1.0, stock, false);
            Assert.Equal(hand.Durable ? 0.0 : need, x);
            sum += x;
        }
        Assert.Equal(0.9 / 2.3, sum / want, 12);

        // 盤：財布の厚い運動が弾薬と馬を満額買い、銃と大砲の市場は空＝充足は 0.391 と武器庫の分
        Pop payer = r.Pops.Where(p => !p.Closed && !p.IsModernElite && !p.IsSoldier).OrderByDescending(p => p.Size).First();
        foreach (var p in r.Pops) p.Militancy = 0;
        payer.Militancy = 0.9; payer.LivingRef = payer.Satisfaction + 1.125;
        payer.SetSavings(1e9);
        var (bloc, ideo) = FactionSnapshot.BlocIdeo(payer);
        var f = new FactionState { Region = r, Bloc = bloc, Ideo = ideo, Size = payer.Size, FightHeads = payer.Size, AvgMilitancy = 0.9, Cohesion = 1.0 };
        w.Factions.Add(f);
        c.RebelArmsMarketEnabled = 1.0; c.ArmsWarWearScale = 0.0;
        foreach (var (g, rate, durable) in Land) { r.Markets[g].Price = 0.01 * Catalog.RefPrices[g] * r.PriceLevel; r.Markets[g].Stock = durable ? 0.0 : 1e7; }
        EconomyStep.Run(r, c, 1.0, null, w);
        Assert.NotNull(f.ArmsStock);   // 前提：運動が武器の決済を通った
        Assert.Equal(1.0, r.Markets[Catalog.AmmunitionId].LastRation.Value, 9);
        Assert.InRange(f.EquipFill, 0.9 / 2.3 - 1e-9, 0.9 / 2.3 + 0.02);
    }

    [Fact]
    public void G5_納入の無い月の次に納入が在れば必要の分だけ戻る()
    {
        var w = Nation(); var r = w.Region;
        Arm(r, w.Coef, war: 3.0, supply: 0.0, held: 0.0);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(HandFill(r, 3.0), r.MilitaryEquipFill, 5e-10);   // (2377) 差で比べる（G1b と同じ直し・丸めの境をまたぐ試験のバグ）
        Assert.InRange(r.MilitaryEquipFill, 0.0, 0.15);   // 前提：ほぼ 0（その月の作り手の分だけ）
        Arm(r, w.Coef, war: 3.0, supply: 1000.0, held: 0.0);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.InRange(r.MilitaryEquipFill, 0.9 / 2.3 - 1e-9, 0.9 / 2.3 + 0.02);
    }

    [Fact]
    public void G6_国庫の払いは買えた量の全部で_州の貯蓄へ届く()
    {
        var w = Nation(); var r = w.Region;
        Arm(r, w.Coef, war: 3.0, supply: 1000.0, held: 0.0);
        r.NavalOrder = null;   // 艦の払いを混ぜない
        var price = Land.ToDictionary(x => x.Id, x => r.Markets[x.Id].Price);
        double s0 = r.SumSavings().Value;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double paid = r.StateSpent[(int)TreasuryCat.Army] - r.SoldierPayBudget;   // 月の頭で 0 から積む欄＝今月の払い。同じ欄に載る兵の給与を除く
        double hand = Land.Sum(x => Bought(r, 3.0, x.Id, x.Rate) * price[x.Id]);
        Assert.Equal(1.0, Multiple(r, 3.0, Catalog.AmmunitionId, Ammo), 9);
        Assert.True(hand > 0 && Math.Abs(paid - hand) <= 1e-9 * hand, $"陸軍の払い {paid:R}・手の数 {hand:R}");
        // 作り手の売り上げの側：州の貯蓄の増え＝国庫が州へ払った和（専売の取り分は区分に負で載る＝州から国庫へ）
        double external = r.StateSpent.Sum(), ds = r.SumSavings().Value - s0;
        Assert.True(Math.Abs(ds - external) <= 1e-3 * hand, $"州の貯蓄の増え {ds:R}・国庫の払い {external:R}・武器の払い {hand:R}");
    }
}
