using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2277) 社会保障を足りない分から決める線：月を進めて見る側（盤の API だけ＝旧のコードでも組める・旧では赤）。
/// 救貧法の段から、食の代金−手持ちが国庫から層へ払われる。お金は貯蓄から国庫へ動かして 0 にする（湧かせない・貨幣保存の番人が通る）。</summary>
public class WelfareNeedBehaviorTests
{
    private static (Simulation Sim, World W) Drained(SocialSecurityLaw law)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent());
        sim.Run(1);
        var w = sim.World;
        foreach (var r in w.Regions) { r.Rule = [1.0, 0.0, 0.0, 0.0]; r.AdminFill = 1.0; }
        w.SocialSecurityLaw = law; w.SocialSecurity = (int)law / 3.0;
        DrainToTreasury(w);
        return (sim, w);
    }

    /// <summary>全ての層の貯蓄を国庫へ（お金は動くだけ）＝手持ちが 0 の盤。</summary>
    private static void DrainToTreasury(World w)
    {
        var pops = w.AllPops().ToList(); double tot = pops.Sum(p => System.Math.Max(0, p.Savings.Value));
        World.Transfer((w, pops), (w, null, null), tot, TreasuryCat.OtherOut, fromHeld: tot);
    }

    /// <summary>試験 1：救貧法の段で、手持ちの無い層へ食の代金が払われる（旧は 0 円）。請求と国庫の払いの両方。</summary>
    [Fact]
    public void 救貧法の段で手持ちの無い層へ払われる()
    {
        var (sim, w) = Drained(SocialSecurityLaw.PoorLaw);
        double t0 = w.TreasuryLedger[(int)TreasuryCat.Welfare];
        sim.Run(1);
        Assert.True(w.LastWelfareCostPerMonth.Value > 0, "請求が立たない");
        Assert.True(w.TreasuryLedger[(int)TreasuryCat.Welfare] - t0 < 0, "国庫から払われない");   // 台帳は支出が負
    }

    private static void Month(MultiNationSim sim) { for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay(); }

    /// <summary>試験 11：月初に払った金がその月の食に使われる。手持ち 0 の層は、払いが州の計算の後なら何も買えない。請求の欄は同じ月の額＝国庫の払いは その欄×その月の支払い率。
    /// ⚠突然変異：払いを州の環の後へ移す→赤。</summary>
    [Fact]
    public void 月初に払った金がその月の食に使われる()
    {
        var (sim, w) = Drained(SocialSecurityLaw.PoorLaw);
        foreach (var p in w.AllPops()) p.Debt = default;
        double t0 = w.TreasuryLedger[(int)TreasuryCat.Welfare];
        for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
        double claim = w.LastWelfareCostPerMonth.Value, paid = t0 - w.TreasuryLedger[(int)TreasuryCat.Welfare];
        Assert.True(claim > 0 && w.FiscalFundingRatio.Value > 0, "前提が崩れた：請求か払いが立たない");
        Assert.True(System.Math.Abs(paid - claim * w.FiscalFundingRatio.Value) <= 1e-9 * claim, $"払い {paid}・同じ月の請求×支払い率 {claim * w.FiscalFundingRatio.Value}");
        double spent = w.AllPops().Where(p => !p.IsSoldier).Sum(p => p.PaidPerMonth.Value);
        Assert.True(spent > 0.5 * paid, $"その月の買い物 {spent} が、月初に払った {paid} の半分にも届かない＝払いがその月に使われていない");
    }

    /// <summary>年金の段：社会保障と年金の 2 行とも、国庫の台帳の払いが その行の請求×その月の支払い率。薬代の肩代わり（同じ台帳の区分）は最大の割合を 0 に置いて切る。
    /// ⚠突然変異：Fiscal.PayRelief の年金の Transfer を止める→赤。</summary>
    [Fact]
    public void 年金の段では社会保障と年金の払いがどちらも請求と支払い率で決まる()
    {
        var (sim, w) = Drained(SocialSecurityLaw.Pension);
        w.Coef.InsuranceCoverageMax = new Share(0); foreach (var r in w.Regions) r.InsuranceCoverage = 0;
        int both = 0;
        for (int m = 0; m < 12; m++)
        {
            w.SocialSecurityLaw = SocialSecurityLaw.Pension;
            foreach (var p in w.AllPops()) p.UnemploymentRate = new Share(0.3);
            double wel0 = w.TreasuryLedger[(int)TreasuryCat.Welfare], pen0 = w.TreasuryLedger[(int)TreasuryCat.Pension];
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            double rate = w.FiscalFundingRatio.Value, wel = w.LastWelfareCostPerMonth.Value * rate, pen = w.LastPensionCostPerMonth.Value * rate;
            double welPaid = wel0 - w.TreasuryLedger[(int)TreasuryCat.Welfare], penPaid = pen0 - w.TreasuryLedger[(int)TreasuryCat.Pension];
            Assert.True(System.Math.Abs(penPaid - pen) <= 1e-9 * System.Math.Max(1, pen), $"{m + 1} か月目：年金の払い {penPaid}・請求×支払い率 {pen}");
            Assert.True(System.Math.Abs(welPaid - wel) <= 1e-9 * System.Math.Max(1, wel), $"{m + 1} か月目：社会保障の払い {welPaid}・請求×支払い率 {wel}");
            if (pen > 0 && wel > 0) both++;
        }
        Assert.True(both > 0, "前提が崩れた：2 行の請求が同時に立つ月が無い");
    }

    /// <summary>国庫が足りない月：給付の請求が国の請求の和に入る＝払える額÷支払い率（請求の和）が、給付を断った同じ盤より、給付の請求の分だけ多い。年金の段は、手持ちを食の代金の 0.95 倍・先月の稼ぎを 2 倍に置く（層としてはほぼ足りる＝1 人ずつ数える人の分だけが立ち、年金の行にも請求が出る）。
    /// 借りと切り下げの口は閉じる＝払える額は国庫と先月の歳入だけ（100）。国債の利払いの請求を 1000 に置く＝給付を断った盤でも、行政・水・軍の請求の大きさに頼らずに支払い率が 1 を割る。⚠突然変異：Simulation の請求の和から社会保障と年金を外す→赤・年金だけを外す→年金の段で赤。</summary>
    [Theory]
    [InlineData(SocialSecurityLaw.PoorLaw)]
    [InlineData(SocialSecurityLaw.Pension)]
    public void 国庫が足りない月は給付の請求の分だけ支払い率が下がる(SocialSecurityLaw law)
    {
        (double Rate, double Claims, double Relief, double Pension) Run(bool cut)
        {
            var (sim, w) = Drained(SocialSecurityLaw.PoorLaw);
            w.SocialSecurityLaw = law; w.SocialSecurity = w.Policy.SocialSecurityTarget = (int)law / 3.0;   // 目標も同じ段＝四半期の頭の法の一歩で下がらない
            foreach (var p in w.AllPops()) p.UnemploymentRate = new Share(0.3);
            if (law == SocialSecurityLaw.Pension)
                foreach (var r in w.Regions)
                {
                    var bill = new double[r.Pops.Count]; EconomyStep.FoodBills(r, w, w.Coef, bill, out _); var held = bill.Select(b => 0.95 * b).ToList();
                    if (held.Sum() > 0) World.Transfer((w, null), (w, r.Pops, held), held.Sum(), TreasuryCat.OtherOut);
                    for (int k = 0; k < bill.Length; k++) r.Pops[k].EarnedPerMonth = new MoneyPerMonth(2 * bill[k]);   // 手持ちは稼ぎの分＝稼ぎを抜くと 0
                }
            var one = w.AllPops().First(p => p.IsSoldier && p.Size > 0);
            World.Transfer((w, null), (w, [one], null), w.Treasury.Value, TreasuryCat.OtherOut);   // 国庫を空に（お金は受け手でない兵士の層へ動くだけ）
            w.LastRevenuePerMonth = new MoneyPerMonth(100); w.LastInterestPerMonth = new MoneyPerMonth(1000);   // 薄い歳入の見込みと、その 10 倍の利払いの請求＝給付が無くても請求の和に届かない盤
            foreach (var r in w.Regions) if (cut) r.AdminFill = 0;
            w.BorrowCooldownMonths = 99; w.MonetaryLaw = MonetaryStandardLaw.Gold; w.Policy.MonetaryTarget = (int)MonetaryStandardLaw.Gold; w.OnGoldStandard = true; w.Convertibility = 1.0; w.Coef.ConvertibilityDropSpeed = new FractionPerQuarter(0); double dev0 = w.CumulativeDevaluation;
            double payable = System.Math.Max(0, w.Treasury.Value) + w.LastRevenuePerMonth.Value;
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            Assert.Equal(dev0, w.CumulativeDevaluation);   // 前提：切り下げが払える額を埋めていない
            return (w.FiscalFundingRatio.Value, payable / w.FiscalFundingRatio.Value, (w.LastWelfareCostPerMonth + w.LastPensionCostPerMonth).Value, w.LastPensionCostPerMonth.Value);
        }
        var a = Run(false); var b = Run(true);
        string all = $"給付あり {a}・断った盤 {b}";
        Assert.True(a.Relief > 0 && b.Relief == 0 && b.Rate > 0 && b.Rate < 1 && (a.Pension > 0.01 * a.Relief) == (law == SocialSecurityLaw.Pension), "前提が崩れた：" + all);
        Assert.True(a.Rate < b.Rate, "給付の請求が支払い率を下げない：" + all);
        Assert.True(System.Math.Abs(a.Claims - b.Claims - a.Relief) <= 1e-6 * a.Claims, "請求の和の差が給付の請求と合わない：" + all);
    }

    /// <summary>試験 13：助走の間は請求が 0・国庫からの払いも 0。最初の請求は 1784 年の 1 か月目。
    /// ⚠突然変異：Fiscal.Relief の助走の条件を外す→赤。（基線との盤の一致は、基線と枝の両方の木で開幕の盤のハッシュを出して比べた＝コミットの文）</summary>
    [Fact]
    public void 助走の間は請求も払いも0で_最初の月から請求が立つ()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], 1789, _ => new NullAgent());
        void DrainAll() { foreach (var n in sim.Nations) DrainToTreasury(n.World); sim.RebaselineInvariants(); }   // 助走の開幕の盤は貯蓄が厚く請求が立たない＝四半期ごとに手持ちを 0 へ（条件を外すと請求が立つ盤）
        int seen = 0;
        DrainAll();
        sim.StartWarmup(() =>
        {
            foreach (var n in sim.Nations) { Assert.Equal(0.0, n.World.LastWelfareCostPerMonth.Value); Assert.Equal(0.0, n.World.LastPensionCostPerMonth.Value); }
            seen++; DrainAll();
        });
        Assert.True(seen >= 4, $"前提が崩れた：助走の四半期が {seen}");
        foreach (var n in sim.Nations) Assert.Equal(0.0, n.World.LastWelfareCostPerMonth.Value);
        Month(sim);
        Assert.True(sim.Nations.Sum(n => n.World.LastWelfareCostPerMonth.Value) > 0, "最初の月に請求が立たない＝試験が何も見ていない");
    }

    /// <summary>試験 16：保存して読み込んだ直後の 3 か月の請求が、続けて走らせた時と 1 ビットも違わない（農家の自給が在る盤・全ての国を年金の段に置いて稼ぎと税も読ませる）。1 か月目は手持ちが全て 0＝代金の割り振りに並びが無いので、手持ちに差の付く 2 か月目からも見る。
    /// ⚠突然変異：農家の層を Pop.SubsistenceShare＞0（保存に載らない）で見分ける→読み込みの直後だけ請求が増えて赤。</summary>
    [Fact]
    public void 読み込んだ直後の月の請求が続けて走らせた時と同じ()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789, _ => new NullAgent());
        sim.StartWarmup(); sim.StepQuarter();
        foreach (var n in sim.Nations) { n.World.SocialSecurityLaw = SocialSecurityLaw.Pension; n.World.SocialSecurity = 1.0; n.World.Policy.SocialSecurityTarget = 1.0; DrainToTreasury(n.World); foreach (var p in n.World.AllPops()) p.UnemploymentRate = new Share(0.3); }
        Assert.True(sim.Nations.Sum(n => n.World.Regions.Sum(r => r.LastSubsistenceOutput)) > 0, "前提が崩れた：農家の自給が無い盤");
        using var ms = new System.IO.MemoryStream(); SaveGame.Save(sim, ms); ms.Position = 0;
        var loaded = SaveGame.Load(ms);
        double wel = 0, pen = 0;
        for (int m = 1; m <= 3; m++)
        {
            Month(sim); Month(loaded); wel = pen = 0;
            Assert.Equal(sim.Nations.Count, loaded.Nations.Count);
            for (int i = 0; i < sim.Nations.Count; i++)
            {
                var a = sim.Nations[i].World; var b = loaded.Nations[i].World;
                Assert.True(a.LastWelfareCostPerMonth.Value == b.LastWelfareCostPerMonth.Value && a.LastPensionCostPerMonth.Value == b.LastPensionCostPerMonth.Value,
                    $"{m} か月目・{a.SelfPower?.Name}：続けた請求 {a.LastWelfareCostPerMonth.Value:R}・{a.LastPensionCostPerMonth.Value:R}／読み込んだ請求 {b.LastWelfareCostPerMonth.Value:R}・{b.LastPensionCostPerMonth.Value:R}");
                wel += a.LastWelfareCostPerMonth.Value; pen += a.LastPensionCostPerMonth.Value;
            }
            Assert.True(wel > 0 && pen > 0, $"前提が崩れた：{m} か月目に請求が立たない");
        }
    }

    /// <summary>試験 17：手持ちを 0 にしたフランス 1 国の盤で、12 か月回しても請求が 1 月おきに上下しない（1 つの月だけが両隣の半分に届かない・2 倍を超える、が無い）。
    /// 見るのは〈配った次の月に請求が消える〉式の側の揺れだけ。世界の走りの上下（飢えの出入り・食の値段と手持ちの動き）は見ない＝世界の請求が上下しない証拠には使えない。
    /// ⚠突然変異：C−S を〈先月に食べられなかった分〉に替える→配った月の次が 0 に近づいて赤。</summary>
    [Fact]
    public void 請求が1月おきに上下しない()
    {
        var (sim, w) = Drained(SocialSecurityLaw.PoorLaw);
        var c = new System.Collections.Generic.List<double>();
        for (int m = 0; m < 12; m++)
        {
            for (int d = 0; d < Calendar.DaysPerMonth; d++) sim.StepDay();
            c.Add(w.LastWelfareCostPerMonth.Value);
        }
        string row = string.Join("・", c.Select(v => v.ToString("G4")));
        Assert.True(c.Count(v => v > 0) >= 6, "前提が崩れた：請求が続かない " + row);
        for (int m = 1; m + 1 < c.Count; m++)
        {
            double lo = System.Math.Min(c[m - 1], c[m + 1]), hi = System.Math.Max(c[m - 1], c[m + 1]);
            Assert.False(c[m] < 0.5 * lo || c[m] > 2 * hi, $"{m + 1} か月目だけが飛ぶ：{row}");
        }
    }
}
