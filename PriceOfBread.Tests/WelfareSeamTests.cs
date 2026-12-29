using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>月初の給付（足りない分）と、翌月の食を残す決まり・兵の給与の先渡し・使用人の職探しを合わせた所の番人。</summary>
public class WelfareSeamTests
{
    private static World Board()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        foreach (var r in w.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0; }
        w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw; w.SocialSecurity = 0;
        foreach (var p in w.AllPops()) p.SetSavings(1e9 * p.Size);
        return w;
    }

    /// <summary>州の食の棚を、安い食 1 種（値段 1・量 cheapQty）と高い食 1 種（値段 3・いくらでも）だけにする。傷む率の掛からない〈先月の産出〉に置く。</summary>
    private static void Shelf(Region r, double cheapQty)
    {
        r.LastSubsistenceOutput = 0;
        foreach (var g in r.Goods) if (g.Nutrition > 0) { r.Markets[g.Id].Stock = 0; r.Markets[g.Id].LastProduced = 0; }
        var foods = r.Goods.Where(g => g.Tier == GoodTier.Staple && g.BaseNeed > 0).Take(2).ToArray(); Assert.Equal(2, foods.Length);
        r.Markets[foods[0].Id].Price = 1; r.Markets[foods[0].Id].LastProduced = cheapQty;
        r.Markets[foods[1].Id].Price = 3; r.Markets[foods[1].Id].LastProduced = 1e12;
    }

    private static double[] Bills(Region r, World w, out double u) { var b = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, b, out u); return b; }

    /// <summary>給付の食の代金と、借りを返す時に残す翌月の食の代金は、同じ棚（籠・値段・在る量・自給の率）を読む：州の和は〈残す代金〉の和と同じ、物が足りない州ではそれ以下（給付は在る分の代金だけ）。
    /// ⚠突然変異：どちらかの側だけ、傷む率・発見の門・農家の自給を変える→赤。</summary>
    [Fact]
    public void 給付の食の代金の和は翌月に残す食の代金の和と同じ()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("ロシア")], seed: 1UL) { DiplomacyFrozen = true };
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        int same = 0, farm = 0;
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                double bill = Bills(r, n.World, out _).Sum(), keep = 0; var next = EconomyStep.NextFoodOf(r, n.World);
                for (int i = 0; i < r.Pops.Count; i++) keep += next.Of(r, i);
                if (!(keep > 0)) { Assert.Equal(0.0, bill); continue; }
                Assert.True(bill <= keep * (1 + 1e-10), $"{r.Name}：給付の代金 {bill:R} が、残す代金 {keep:R} を超える");
                if (bill >= keep * (1 - 1e-10)) { same++; if (next.SelfShare > 0.01) farm++; }
            }
        Assert.True(same > 10 && farm > 5, $"前提：物の足りる州が {same}・そのうち自給の在る州が {farm}");
    }

    /// <summary>兵の給与は食を買う前に渡るので、兵は今月の給与の分だけ手持ちが在る層として在庫を分け合う。貯蓄 0 の兵が給与で食を買える盤では、一番貧しい層の代金は安い食の分（1 人あたり、必要×安い食の買い値）のまま。
    /// 給与の請求も 0 なら、兵が比 0 で先に並び、貧しい層の代金は高い食を含む。⚠突然変異：FoodBills の兵の手持ちから今月の給与を外す→赤。</summary>
    [Fact]
    public void 兵は今月の給与を持つ層として在庫を分け合う()
    {
        var w = Board(); int seen = 0;
        foreach (var r in w.Regions)
        {
            if (r.SoldierPopIndex < 0) continue;
            int fi = EconomyStep.SubsistencePop(r), k = r.Pops.FindIndex(p => p.Size > 1e-6 && !p.IsSoldier && r.Pops.IndexOf(p) != fi); if (k < 0) continue;
            var s = r.Pops[r.SoldierPopIndex]; s.Size = r.Pops[k].Size; s.SetSavings(0);
            Shelf(r, 0); Bills(r, w, out double u); if (!(u > 0)) continue;
            double need = u * r.Pops[k].Size; Shelf(r, need);
            r.Pops[k].SetSavings(0.01 * need);
            r.SoldierPayBudget = 1000 * need; double poor = Bills(r, w, out _)[k];
            r.SoldierPayBudget = 0; double behind = Bills(r, w, out _)[k];
            var (sm, dm, mr, ins) = EconomyStep.BuyerWedge(r, w.Coef, r.Goods.First(g => g.Tier == GoodTier.Staple && g.BaseNeed > 0).Id, false);
            double hand = need * (1 + sm + dm + mr) * (1 - ins);
            Assert.True(Math.Abs(poor - hand) <= 1e-9 * hand, $"{r.Name}：給与の在る兵の後ろに並んだ {poor:R}（手の計算 {hand:R}）");
            Assert.True(behind > 1.5 * hand, $"前提が崩れた：給与の無い兵が先に並ばない盤 {behind:R}");
            seen++;
        }
        Assert.True(seen > 0, "前提が崩れた：兵の居る州が無い");
    }

    /// <summary>翌月の食と〈返した後の稼ぎに掛かる税〉を残して借りを返した層は、食の値段が 1 つの時だけ、給付を受けない（国庫が商人の借りを肩代わりしない）。所得税 10% の盤：食 F・貯蓄 3F・稼ぎ 4F・借り 100F → 返す額 (2F−0.4F)÷0.9＝1.778F・残り 1.222F・返した後の税 0.222F・手持ち F。値段が 2 つ以上の州では、残す食は州の平均の単価・給付は貧しい順の単価なので、残した層にも差の分の給付が出る＝この番人は見ない。残さずに返すと、同じ層の請求が食の代金まるごとになる＝残す決まりと給付は同じ食を 1 度だけ数える。
    /// ⚠突然変異：Pop.BillBack が翌月の食を残さない→赤／次の税を残さない→返す額 2F・給付が 0.2F 立って赤。</summary>
    [Fact]
    public void 食の値段が1つなら食と税を残して借りを返した層は給付を受けない()
    {
        var w = Board(); int seen = 0;
        w.TaxRate = new Share(0.1); w.ProgressiveTax = 0; w.PollTax = 0; w.LandTax = 0; w.Coef.TitheRate = default; w.Coef.TaxConsentWeight = 0;   // 税は稼ぎの 10% だけ
        foreach (var r in w.Regions)
        {
            if (r.MerchantPop is not { Size: > 1e-6 } m) continue;
            Shelf(r, 0);   // 食は 1 種の値段だけ
            var next = EconomyStep.NextFoodOf(r, w); double food = next.Of(r, r.MerchantPopIndex); if (!(food > 0)) continue;
            double Claim() { var plan = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw); int i = plan.Pops.IndexOf(m); return i < 0 ? 0 : plan.Welfare[i]; }
            m.SetSavings(3 * food); m.Debt = new MoneyStock(100 * food); m.EarnedPerMonth = new MoneyPerMonth(4 * food);
            double back = Fiscal.BillKeep.Of(w, r, 0).Back(w, r, r.MerchantPopIndex), hand = 1.6 / 0.9 * food; Assert.True(Math.Abs(back - hand) <= 1e-9 * food, $"返す額 {back:R}・手の計算 {hand:R}");
            m.SetSavings(3 * food - back); m.EarnedPerMonth = new MoneyPerMonth(4 * food - back);   // 返した額は稼ぎからも引かれる
            Assert.True(Claim() <= 1e-9 * food, $"{r.Name}：食と税を残した商人の請求 {Claim():R}（食の代金 {food:R}）");
            m.SetSavings(0); Assert.True(Math.Abs(Claim() - food) <= 1e-9 * food, $"{r.Name}：手持ちの無い商人の請求 {Claim():R}（食の代金 {food:R}）");
            m.SetSavings(1e9 * m.Size); m.Debt = default; seen++;
        }
        Assert.True(seen > 0, "前提が崩れた：商人の居る州が無い");
    }

    /// <summary>給付を断つ試験の道具（ReliefCut）は、給付のほかを動かさない：請求の立たない盤（全ての層の手持ちが厚い）では、道具で進めた 1 か月と普通の 1 か月が、保存される欄の全てで 1 ビットも違わない。手持ちの無い盤では、普通の月は請求が立ち、道具の月は 0。
    /// ⚠突然変異：道具が月初に行政の足り具合（Region.AdminFill）を 0 に置く→赤。</summary>
    [Fact]
    public void 給付を断つ道具は給付のほかを動かさない()
    {
        static Simulation Start(double perHead)   // 手持ちを国庫へ集め、1 人あたり perHead を発行の台帳を通して配る（お金の保存の番人を通る置き方）
        {
            var s = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); s.Run(1);
            var w = s.World; w.SocialSecurityLaw = SocialSecurityLaw.PoorLaw; w.SocialSecurity = 0;
            foreach (var r in w.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0; }
            var pops = w.AllPops().ToList(); double held = pops.Sum(p => Math.Max(0, p.Savings.Value));
            World.Transfer((w, pops), (w, null, null), held, TreasuryCat.OtherOut, fromHeld: held);
            if (perHead > 0) World.Transfer((null, null), (w, pops, pops.Select(p => p.Size).ToList()), perHead * pops.Sum(p => p.Size), TreasuryCat.Devalue, outside: World.Outside.Fiat);
            return s;
        }
        static Simulation Plain(Simulation s) { for (int d = 0; d < Calendar.DaysPerMonth; d++) s.StepDay(); return s; }
        static Simulation Cut(Simulation s) { ReliefCut.Month(s); return s; }
        var a = Plain(Start(1000)); var b = Cut(Start(1000));
        Assert.Equal(0.0, a.World.LastWelfareCostPerMonth.Value);
        var diff = SaveGame.StateDiffOf(a, b, 8); Assert.True(diff.Compared > 1000, $"前提が崩れた：比べた欄が {diff.Compared}");
        Assert.True(diff.Values == 0, $"違う欄 {diff.Values}：{string.Join("・", diff.Samples)}");
        Assert.True(Plain(Start(0)).World.LastWelfareCostPerMonth.Value > 0, "前提が崩れた：手持ちの無い盤で請求が立たない");
        var e = Cut(Start(0)); Assert.True(Fiscal.Relief(e.World, e.World.Coef, SocialSecurityLaw.PoorLaw).SeenPops > 0, "道具の後に口が閉じたまま");
    }

    /// <summary>給付は使用人の暮らしの読み（職探しに出る割合）へ入らない＝給付が在るから飢えた職に留まる、という 2 つ目の道は無い。⚠突然変異：PayRelief の Transfer を稼ぎに数える→赤。</summary>
    [Fact]
    public void 給付は使用人の職探しの割合を変えない()
    {
        var w = Board(); int seen = 0;
        foreach (var r in w.Regions)
        {
            if (r.ServantPopIndex < 0 || !(r.Pops[r.ServantPopIndex].Size > 1e-6)) continue;
            var s = r.Pops[r.ServantPopIndex]; s.SetSavings(0); s.EarnedPerMonth = s.LastEarnedPerMonth = new MoneyPerMonth(1e-3 * s.Size);
            double before = Meritocracy.ServantShort(r, out _); var plan = Fiscal.Relief(w, w.Coef, SocialSecurityLaw.PoorLaw);
            if (!plan.Pops.Contains(s) || !(before > 0)) continue;
            w.SetTreasuryRaw(1e12); Fiscal.PayRelief(w, plan, 1.0);
            Assert.True(s.Savings.Value > 0, "前提が崩れた：給付が渡っていない");
            s.LastEarnedPerMonth = s.EarnedPerMonth;   // 職探しは先月の欄を読む＝次の月の頭が写すのと同じに置く
            Assert.Equal(before, Meritocracy.ServantShort(r, out _)); seen++;
        }
        Assert.True(seen > 0, "前提が崩れた：給付を受ける使用人が居ない");
    }
}
