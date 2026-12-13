using System;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1853) c253lb 削除の束 β（戦時配給・軍需輸出の禁止・同業組合・技術者の出国禁止の法 4 本・台帳 A033・A079）の門。
/// 盤面は試験の中で置く。事前登録と突然変異の表は measurements/m1853_20261214_prereg_lb.txt。
/// G1 消した名が無い・G2 軍需財の売り手の届きは緊張の高い相手でも非軍需財と同じ式・G3 技術者の流れに禁止の掛け算が無い・G4 買い手の楔に同業組合の項が無い。</summary>
public class BundleBetaRemovalTests
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static bool Has(Type t, string name) => t.GetMember(name, All).Length > 0;

    [Fact]
    public void G1_消した名は型と欄と係数と口に無い()
    {
        var axes = Enum.GetNames<PolicyAxis>();
        foreach (var n in new[] { "WartimeRationing", "MilitaryExport", "SpecialistExitBan", "Guild" })
            Assert.DoesNotContain(n, axes);
        foreach (var n in new[] { "WartimeRationing", "MilitaryExportBan", "SpecialistExitLaw", "Guild" })
        {
            Assert.False(Has(typeof(NationPolicy), n), $"NationPolicy.{n} が残る");
            Assert.False(Has(typeof(World), n), $"World.{n} が残る");
        }
        foreach (var n in new[] { "SpecialistExitBan", "LastSpecialistExit", "MilitaryExportAccess" })
            Assert.False(Has(typeof(World), n), $"World.{n} が残る");
        Assert.False(Has(typeof(Diplomacy), "MilitaryExportAccess"), "Diplomacy.MilitaryExportAccess が残る");
        foreach (var n in new[] { "MilitaryExportGoods", "MilitaryExportTensionThreshold", "MilitaryExportPrefScale", "MilitaryExportAccessFloor",
                                  "SpecialistExitBanPrefScale", "GuildLawGate", "GuildRentPremium" })
            Assert.False(Has(typeof(Coefficients), n), $"係数 {n} が残る");
        Assert.False(Has(typeof(UtilityAgent), "GuildTargetFromBoard"), "UtilityAgent.GuildTargetFromBoard が残る");
        Assert.False(Has(typeof(EconomyStep), "GuildShares"), "EconomyStep.GuildShares が残る");
        Assert.False(Has(typeof(Privileges), "Guild") || Has(typeof(Privileges), "GuildDegree"), "特権の同業組合が残る");
        Assert.Equal(5, Privileges.Count);
        var asm = typeof(World).Assembly;
        Assert.Null(asm.GetType("PriceOfBread.SimCore.GuildLaw"));
        Assert.Null(asm.GetType("PriceOfBread.SimCore.SpecialistExitLaw"));
        // 対照：残すと決めた法（民間の武器購入）は在る＝名を探す口が働いている
        Assert.Contains("CivilianArms", axes);
        Assert.True(Has(typeof(NationPolicy), "CivilianArmsBan") && Has(typeof(World), "CivilianArmsBan") && Has(typeof(Coefficients), "RebelArmsMarketEnabled"));
    }

    // ---------------------------------------------------------------- G2 ----------------------------------------------------------------

    static readonly int[] MilGoods = [Catalog.RifleId, Catalog.AmmunitionId, Catalog.ArtilleryId, Catalog.WarshipId];

    /// <summary>2 国の港の盤面（TradeClearingTests と同じ置き方）：売り手の国の港 1 つが安く在庫が厚い・他の州は高く在庫 0 の買い手。
    /// <paramref name="tension"/> は売り手の国と相手の緊張・相手の交易の比重は 0.9（旧の禁止の国なら届きは床 0.1 まで削られた盤面）。</summary>
    static double SellerExport(int good, double tension)
    {
        var sim = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789) { DiplomacyFrozen = true };
        sim.Coef.ClearingIdleSearchQuarters = 1;
        double wp = sim.Market.Price[good];
        foreach (var n in sim.Nations)
        {
            n.World.Tariff = 0; n.World.ShipCapacity = 1e9;
            foreach (var r in n.World.Regions) r.RailTrack = 0;
        }
        var seller = sim.Nations[0].World.Regions.First(r => r.IsPort);
        Assert.Contains(sim.Nations[1].World.Regions, r => r.IsPort);
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                var m = r.Markets[good];
                m.LastExport = 0; m.LastImport = 0;
                if (ReferenceEquals(r, seller)) { m.Price = 0.5 * wp; m.Stock = 5000; m.TargetStock = 100; m.LastDemand = 100; m.LastProduced = 100; }
                else { m.Price = 2.0 * wp; m.Stock = 0; m.TargetStock = 50; m.LastDemand = 500; m.LastProduced = 0; }
            }
        var a = sim.Nations[0].World.SelfPower!; var b = sim.Nations[1].World.SelfPower!;
        b.TradeWeight = 0.9;
        if (tension > 0) sim.Diplomacy.AddTension(a, b, tension, TensionReason.Initial);
        Assert.True(Math.Abs(sim.Diplomacy.Tension(a, b) - tension) < 1e-9, $"前提：緊張 {sim.Diplomacy.Tension(a, b)} が置けていない");
        sim.Market.Step(sim.Nations, sim.Coef);
        return seller.Markets[good].LastExport;
    }

    [Fact]
    public void G2_軍需財の売り手の届きは緊張の高い相手でも非軍需財と同じ式()
    {
        var probe = new MultiNationSim([WorldData.ByName("ジェノヴァ"), WorldData.ByName("トスカーナ")], seed: 1789);
        int civ = probe.Nations[0].World.Region.Goods
            .First(g => !g.IsColonial && !g.NonTradeable && g.Tier != GoodTier.Staple && !g.GrainChain && Array.IndexOf(MilGoods, g.Id) < 0).Id;
        foreach (int g in new[] { Catalog.RifleId, civ })
        {
            double calm = SellerExport(g, 0), tense = SellerExport(g, 80);
            Assert.True(calm > 1e-6, $"対照：財 {g} が 1 件も売れていない（{calm}）");
            Assert.Equal(calm, tense);   // 緊張 80（旧の閾値 60 の上）でも同じ量＝届きは access×鎖国の因子だけ
        }
    }

    // ---------------------------------------------------------------- G3 ----------------------------------------------------------------

    static double Spec(Region r)
    {
        double s = 0;
        foreach (var cls in new[] { PopClass.Engineer, PopClass.Researcher }) { var p = r.PopOf(cls); if (p is not null && p.Size > 0) s += p.Size; }
        return s;
    }

    [Fact]
    public void G3_技術者の流れは送り国の溜めと上限の率だけで決まる()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("アメリカ"),
                                      WorldData.ByName("プロイセン"), WorldData.ByName("ロシア"), WorldData.ByName("スペイン")], seed: 1789,
                                     coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        sim.StepQuarter();
        foreach (var n in sim.Nations) n.World.RecruitBudget = 0;
        var c = sim.Coef;
        var dst = sim.Nations[4].World;
        foreach (var r in dst.Regions) r.Markets[Catalog.AdvLaborId].LastShortage = 0;
        var vac = dst.Regions.First(r => r.PopOf(PopClass.Engineer) is not null && double.IsFinite(Territory.Opportunity(r, c)));
        vac.Markets[Catalog.AdvLaborId].LastShortage = 5.0;
        dst.RecruitBudget = 1e12;   // 予算は縛らない＝人数は溜め×上限の率
        // 期待（試験が自分で数える）：送り国ごとに専門職が最も多い州の人数×上限の率の最大
        double best = 0; Region? bestR = null;
        for (int s = 0; s < sim.Nations.Count; s++)
        {
            if (s == 4) continue;
            Region? rr = null; double pl = 0;
            foreach (var r in sim.Nations[s].World.Regions) { double sz = Spec(r); if (sz > pl) { pl = sz; rr = r; } }
            if (rr is null || !double.IsFinite(Territory.Opportunity(rr, c))) continue;
            double h = pl * c.RecruitMaxFracOfSource.Value;
            if (h > best) { best = h; bestR = rr; }
        }
        Assert.True(bestR is not null && best > 1e-6, "前提：送り出せる国が無い");
        double before = Spec(bestR!);
        typeof(MultiNationSim).GetMethod("RecruitSpecialists", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);
        double moved = before - Spec(bestR!);
        Assert.True(moved > 1e-6, $"対照：技術者が動いていない（{moved}）");
        Assert.True(Math.Abs(moved / best - 1.0) <= 1e-9, $"動いた量 {moved} が溜め×上限の率 {best} と違う（比 {moved / best}）＝禁止の掛け算が残る");
    }

    // ---------------------------------------------------------------- G4 ----------------------------------------------------------------

    [Fact]
    public void G4_職人の自営レシピの財の買い値に同業組合の項が無い()
    {
        Assert.DoesNotContain(typeof(ProductionDiag.PriceParts).GetProperties(), p => p.Name.Contains("Guild"));
        var s = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        s.Run(8);
        var w = s.World; var c = w.Coef;
        int checkedGoods = 0;
        foreach (var r in w.Regions)
        {
            if (r.ArtisanPopIndex < 0) continue;
            foreach (var pr in r.Producers)
            {
                int gi = pr.GoodId;
                if (!(pr.Output > 0) || pr.LaborPopIndex != r.ArtisanPopIndex || pr.OwnerPopIndex != r.ArtisanPopIndex) continue;
                if (gi == Catalog.SaltId || gi == Catalog.TeaId || gi == c.MedicalGoodId) continue;   // 独占レントと保険の無い財だけ
                var g = r.GoodOf(gi);
                bool service = g?.Tier == GoodTier.Service;
                var parts = ProductionDiag.ExplainPrice(w, r, gi);
                double sm = r.StateMonopolyMargins is { } ctr && gi < ctr.Length && ctr[gi] > 1e-9 ? ctr[gi] * (1.0 - c.StateMonopolyLeakMax * (1.0 - r.AdminFill)) : 0;
                double dm = r.MerchantPopIndex >= 0 && !service ? c.MerchantMargin : 0;
                Assert.Equal(sm, parts.StateMonopoly);
                Assert.Equal(dm, parts.DistributionMargin);
                Assert.Equal(0.0, parts.MonopolyRent);
                Assert.Equal(0.0, parts.Insurance);
                Assert.Equal(parts.MarketPrice * (1 + sm + dm + 0.0) * (1 - 0.0), parts.BuyerPrice);
                checkedGoods++;
            }
        }
        Assert.True(checkedGoods >= 1, $"対照：職人の自営レシピの財が 1 つも無い（{checkedGoods}）");
    }
}
