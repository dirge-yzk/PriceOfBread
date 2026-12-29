using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>試験の盤で水道を止める道具：水道局の作り手を外し、州の水の充足を 0 と置く。作り手の居ない州は充足を書かない＝その後も 0 のまま（注文 0・充足 0）。
/// 都市の必要を 0 にすると充足が 1 に変わり、衛生・薬・養える量まで動くので使わない。</summary>
internal static class WaterBoard
{
    internal static void Stop(World w)
    {
        int n = 0;
        foreach (var r in w.Regions)
        {
            if (r.Producers.RemoveAll(p => p.GoodId == Catalog.InfrastructureId) == 0) continue;   // もともと水道局の無い州は充足 1 のまま
            r.InfraFill = 0; n++;
        }
        Assert.True(n > 0, "前提が崩れた：水道局の在る州が無い");
    }
}

/// <summary>国の水（上下水道）の予算の番人（設計 root1229_waterbudget 版 2・事前登録 measurements/waterbudget_20261229_prereg.txt の W1〜W8 と、反証の後に足した〈国庫が厚い月〉）。
/// 予算＝min(都市の必要×今の値段, 段×行政の割合×使えるお金×州の水の必要÷国の行政の必要)。月初に、全ての予算と同じ支払い率を 1 度だけ掛ける。
/// 期待は Fiscal.WaterBudget を呼ばず、盤の人数・値段・係数から手で書く。</summary>
public class WaterBudgetTests
{
    private const int Water = Catalog.InfrastructureId;

    /// <summary>州が多いイギリスの盤を、2 四半期の後の最初の月の締めの直前まで進める。<paramref name="frac"/>＝行政の割合（小さいと、どの州でも財布が縛る）。</summary>
    private static Simulation MonthEnd(double frac = 0.5)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(2);
        for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
        sim.StepDayOpen(); sim.StepDayDaily();
        sim.World.Coef.AdminBudgetFrac = new Share(frac);
        return sim;
    }

    /// <summary>水道局の在る州（無い州の予算は 0）。</summary>
    private static Region[] Served(World w) => w.Regions.Where(r => r.Producers.Any(p => p.GoodId == Water)).ToArray();
    private static double Urban(Region r) => r.Pops.Where(p => p.IsUrban).Sum(p => p.Size);
    private static double People(Region r) => r.Pops.Sum(p => p.Size);
    private static double Need(World w, Region r) => w.Coef.InfraNeedPerUrban * Urban(r);
    private static double AdminNeed(World w) => w.Coef.AdminNeedPerPop * w.Regions.Sum(r => People(r));
    /// <summary>都市の必要の全部を今の値段で買う額。</summary>
    private static double Whole(World w, Region r) => Need(w, r) * r.Markets[Water].Price;
    private static double Purse(World w, Region r, double spendable) => w.AdminSpending * w.Coef.AdminBudgetFrac.Value * spendable * Need(w, r) / AdminNeed(w);
    private static void Near(double want, double got, string what, double rel = 1e-9) => Assert.True(Math.Abs(want - got) <= rel * Math.Abs(want), $"{what}：期待 {want:G17}・実 {got:G17}");
    private static void FullRate(World w) => Assert.Equal(1.0, w.FiscalFundingRatio.Value);

    /// <summary>W1。残りの歳入（FiscalCapacityPerMonth）だけが 0 でも 2 倍でも、月初の水の予算は 1 ビットも動かない。⚠突然変異「元を残りの歳入（FiscalCapacityPerMonth）へ戻す」で赤。</summary>
    [Fact]
    public void 残りの歳入が変わっても水の予算は動かない()
    {
        double[] Board(double k)
        {
            var sim = MonthEnd(0.01); var w = sim.World;   // 財布が縛る盤
            Assert.True(w.FiscalCapacityPerMonth.Value > 0, "前提が崩れた：残りの歳入が 0");
            w.FiscalCapacityPerMonth *= k;
            sim.StepDayClose(); FullRate(w);
            return w.Regions.Select(r => r.InfraBudget).ToArray();
        }
        var same = Board(1); var none = Board(0); var twice = Board(2);
        Assert.True(same.Count(x => x > 0) >= 2, "前提が崩れた：水の予算の立つ州が 2 つ無い");
        Assert.Equal(same, none); Assert.Equal(same, twice);
    }

    /// <summary>W2。財布が縛る盤で水の値段が 10 倍なら、買う量は 10 分の 1・予算（払う額の端）は同じ・行政の予算も同じ。⚠突然変異「財布を外して必要×値段だけにする」で赤。</summary>
    [Fact]
    public void 財布が縛る時は値段が10倍なら量が10分の1で払いと行政の予算は同じ()
    {
        (Region[] R, double[] Want) Board(double k)
        {
            var sim = MonthEnd(0.01); var w = sim.World;
            foreach (var r in Served(w)) r.Markets[Water].Price = k * 2.0;   // 値段は手で置く（締めの中では動かない）
            foreach (var r in Served(w)) Assert.True(Purse(w, r, w.SpendableRevenue()) < 0.5 * Whole(w, r), $"前提が崩れた：{r.Name} で財布が縛らない");
            var need = Served(w).Select(r => Need(w, r)).ToArray();
            sim.StepDayClose(); FullRate(w);
            return (Served(w), Served(w).Select((r, i) => EconomyStep.StateProcureWant(need[i], k * 2.0, 1.0, r.InfraBudget, out _)).ToArray());
        }
        var (a, qa) = Board(1); var (b, qb) = Board(10);
        for (int i = 0; i < a.Length; i++)
        {
            Assert.True(a[i].InfraBudget > 0, "前提が崩れた：水の予算が 0");
            Assert.Equal(a[i].InfraBudget, b[i].InfraBudget);
            Assert.Equal(a[i].AdminBudget, b[i].AdminBudget);
            Near(qa[i] / 10, qb[i], "買う量");
        }
    }

    /// <summary>W3。財布が余る盤では、予算は必要×値段で止まり、必要の全部を買う。⚠突然変異「必要×値段で切らない」で赤。</summary>
    [Fact]
    public void 財布が余る時は必要の全部を買い要らない額を請求しない()
    {
        var sim = MonthEnd(); var w = sim.World;
        w.LastRevenuePerMonth *= 1000;   // 使えるお金も払える額も厚い
        var R = Served(w); var whole = R.Select(r => Whole(w, r)).ToArray(); var need = R.Select(r => Need(w, r)).ToArray(); var price = R.Select(r => r.Markets[Water].Price).ToArray();
        foreach (var r in Served(w)) Assert.True(Purse(w, r, w.SpendableRevenue()) > 2 * Whole(w, r) && Whole(w, r) > 0, $"前提が崩れた：{r.Name} で財布が余らない");
        sim.StepDayClose(); FullRate(w);
        for (int i = 0; i < R.Length; i++)
        {
            Near(whole[i], R[i].InfraBudget, "予算", 1e-12);
            Near(need[i], EconomyStep.StateProcureWant(need[i], price[i], 1.0, R[i].InfraBudget, out _), "買う量", 1e-12);
        }
    }

    /// <summary>W4・W5。財布が縛る月の予算は、手で書いた式と一致する。同じ人の数で都市の割合だけ増えた州は、水の予算が都市の人の比だけ増え、行政の予算は同じ。
    /// 首都（距離の割増 1）では、必要 1 単位あたりの額が水と行政で同じ。⚠突然変異「人口の割合で配る」「.5 と別の割合を置く」で赤。</summary>
    [Fact]
    public void 水の予算は都市の人の比で配り必要1単位あたりの額は行政と同じ()
    {
        (World W, double[] Urb, double[] Hand, double WaterUnit, double AdminUnit) Board(bool move)
        {
            var sim = MonthEnd(0.01); var w = sim.World; var r0 = w.Regions[0];
            if (move)
            {
                var farm = r0.Pops.Where(p => !p.IsUrban).MaxBy(p => p.Size)!; var town = r0.Pops.Where(p => p.IsUrban).MaxBy(p => p.Size)!;
                double k = 0.5 * farm.Size; Assert.True(k > 0.1 * Urban(r0), "前提が崩れた：移す人が少ない");
                farm.Size -= k; town.Size += k;
            }
            double sp = w.SpendableRevenue(), pop0 = People(r0), need0 = Need(w, r0);
            foreach (var r in Served(w)) Assert.True(Purse(w, r, sp) < 0.9 * Whole(w, r), $"前提が崩れた：{r.Name} で財布が縛らない");
            Assert.Same(r0, Served(w)[0]);
            var hand = Served(w).Select(r => Purse(w, r, sp)).ToArray(); var urb = Served(w).Select(r => Urban(r)).ToArray();
            Assert.Equal(1.0, Fiscal.AdminDistanceMul(w, r0));
            sim.StepDayClose(); FullRate(w);
            return (w, urb, hand, r0.InfraBudget / need0, r0.AdminBudget / (w.Coef.AdminNeedPerPop * pop0));
        }
        var a = Board(false); var b = Board(true);
        foreach (var x in new[] { a, b })
        {
            for (int i = 0; i < x.Hand.Length; i++) Near(x.Hand[i], Served(x.W)[i].InfraBudget, "手の式");
            Near(x.AdminUnit, x.WaterUnit, "必要 1 単位あたりの額");
        }
        Near(a.W.Regions[0].AdminBudget, b.W.Regions[0].AdminBudget, "行政の予算");
        Assert.True(b.Urb[0] > 1.1 * a.Urb[0], "前提が崩れた：都市の人が増えていない");
        Near(b.Urb[0] / a.Urb[0], b.W.Regions[0].InfraBudget / a.W.Regions[0].InfraBudget, "水の予算の比");
    }

    /// <summary>国庫が溜まりの線より厚い月も、首都（距離の割増 1）の必要 1 単位あたりの額は水と行政で同じ＝水も国庫の溜まりの分を使う。予算は、先月の歳入だけの財布より大きい。
    /// 月初の決算は兵の給与の請求を 0 に戻してから溜まりの線を引くので、使えるお金の手の値とは比べず、行政の予算との比で見る。⚠突然変異「水だけに先月の歳入を渡す」で赤。</summary>
    [Fact]
    public void 国庫が厚い月は水も行政と同じく国庫の溜まりの分を使う()
    {
        var sim = MonthEnd(0.01); var w = sim.World; var r0 = w.Regions[0];
        double revenue = w.LastRevenuePerMonth.Value;
        var payers = w.Regions.SelectMany(r => r.Pops).ToList(); double held = payers.Sum(p => Math.Max(0, p.Savings.Value)), add = 2 * UtilityAgent.OpulenceLineOf(w) + 40 * revenue - w.Treasury.Value;
        Assert.True(add > 0 && add < 0.5 * held, $"前提が崩れた：足す額 {add}・人の貯蓄 {held}");
        World.Transfer((w, payers), (w, null, null), add, TreasuryCat.OtherIn, fromHeld: held);   // 国庫を溜まりの線の 2 倍以上へ（人の貯蓄から移す）＝線を超えた分が、先月の歳入の 2 倍を超える
        Assert.Same(r0, Served(w)[0]); Assert.Equal(1.0, Fiscal.AdminDistanceMul(w, r0));
        double need = Need(w, r0), whole = Whole(w, r0), adminNeed = w.Coef.AdminNeedPerPop * People(r0), thin = Purse(w, r0, revenue);
        Assert.True(thin > 0, "前提が崩れた：先月の歳入だけの財布が 0");
        sim.StepDayClose(); FullRate(w);
        Assert.True(r0.InfraBudget < 0.9 * whole, "前提が崩れた：首都で財布が縛らない");
        Near(r0.AdminBudget / adminNeed, r0.InfraBudget / need, "必要 1 単位あたりの額");
        Assert.True(r0.InfraBudget > 2 * thin, $"国庫の溜まりの分が入っていない：予算 {r0.InfraBudget:G17}・先月の歳入だけの財布 {thin:G17}");
    }

    /// <summary>W6。払える額が請求に足りない月は、水の予算にも同じ支払い率が 1 度だけ掛かり、払った額は予算を超えない。国庫の行政費の支出＝行政の買い＋水の買い（量×月初の値段・水は 1 度だけ払う）。⚠突然変異「率を掛け忘れる」「2 度掛ける」「水の決済だけ 2 倍払う」で赤。</summary>
    [Fact]
    public void 払えない月の支払い率は水の予算に1度だけ掛かる()
    {
        var sim = MonthEnd(); var w = sim.World;
        double drain = w.Treasury.Value - 0.2 * w.LastRevenuePerMonth.Value;
        Assert.True(drain > 0, "前提が崩れた：国庫が薄い");
        World.Transfer((w, null), (w, [w.Regions[0].Pops[0]], [1.0]), drain, TreasuryCat.OtherOut);
        w.AdminSpending = 3.0; w.BorrowCooldownMonths = 1; w.Convertibility = 1.0;   // 請求が歳入を超え、借入と切り下げで埋められない月
        double sp = w.SpendableRevenue();
        var R = Served(w); var claim = R.Select(r => Math.Min(Whole(w, r), Purse(w, r, sp))).ToArray();
        var need = R.Select(r => Need(w, r)).ToArray(); var price = R.Select(r => r.Markets[Water].Price).ToArray();
        var admin = R.Select(r => w.Coef.AdminNeedPerPop * People(r) * r.Markets[Catalog.AdminId].Price * Fiscal.AdminDistanceMul(w, r)).ToArray();   // 行政の必要の全部を買う額
        sim.StepDayClose();
        double rate = w.FiscalFundingRatio.Value;
        Assert.True(rate > 0.05 && rate < 0.95, $"前提が崩れた：支払い率 {rate}");
        for (int i = 0; i < R.Length; i++)
        {
            var r = R[i];
            Assert.True(claim[i] > 0, "前提が崩れた：請求が 0");
            Near(rate * claim[i], r.InfraBudget, "率を掛けた予算");
            Assert.True(r.InfraFill * need[i] * price[i] <= r.InfraBudget * (1 + 1e-9), $"{r.Name} の払いが予算を超えた");
            double spent = r.StateSpent[(int)TreasuryCat.Admin], water = r.InfraFill * need[i] * price[i];   // 国庫が実際に払った行政費（水を含む）
            Assert.True(water > 0.01 * spent, $"前提が崩れた：{r.Name} の水の払い {water} が行政費 {spent} の中で小さすぎる");
            Near(r.AdminFill * admin[i] + water, spent, "国庫の行政費の支出");
        }
    }

    /// <summary>水の請求は支払い率の分母に入る：水道局だけを止めた双子と比べ、請求の和（払える額÷支払い率）の差が、手で書いた水の請求の和と合う。
    /// 払える額＝国庫＋先月の歳入（借入も切り下げも開かない月）。⚠突然変異「請求の和から水を外す」（計器の項目も一緒に外しても）で赤。</summary>
    [Fact]
    public void 水の請求の分だけ支払い率が下がる()
    {
        (double Rate, double Claims, double Water) Run(bool water)
        {
            var sim = MonthEnd(); var w = sim.World;
            double drain = w.Treasury.Value - 0.2 * w.LastRevenuePerMonth.Value;
            Assert.True(drain > 0, "前提が崩れた：国庫が薄い");
            World.Transfer((w, null), (w, [w.Regions[0].Pops[0]], [1.0]), drain, TreasuryCat.OtherOut);
            w.AdminSpending = 3.0; w.BorrowCooldownMonths = 99; w.MonetaryLaw = MonetaryStandardLaw.Gold; w.Policy.MonetaryTarget = (int)MonetaryStandardLaw.Gold; w.OnGoldStandard = true; w.Convertibility = 1.0; w.Coef.ConvertibilityDropSpeed = new FractionPerQuarter(0);
            double sp = w.SpendableRevenue(), hand = Served(w).Sum(r => Math.Min(Whole(w, r), Purse(w, r, sp))), dev0 = w.CumulativeDevaluation;
            if (!water) WaterBoard.Stop(w);
            double payable = Math.Max(0, w.Treasury.Value) + w.LastRevenuePerMonth.Value;
            sim.StepDayClose();
            Assert.Equal(dev0, w.CumulativeDevaluation);   // 前提：切り下げが払える額を埋めていない
            return (w.FiscalFundingRatio.Value, payable / w.FiscalFundingRatio.Value, water ? hand : 0);
        }
        var a = Run(true); var b = Run(false); string all = $"水あり {a}・水道局を止めた盤 {b}";
        Assert.True(a.Rate > 0.05 && b.Rate < 0.95 && a.Water > 0.01 * a.Claims, "前提が崩れた：" + all);
        Assert.True(a.Rate < b.Rate, "水の請求が支払い率を下げない：" + all);
        Assert.True(Math.Abs(a.Claims - b.Claims - a.Water) <= 1e-6 * a.Claims, "請求の和の差が水の請求と合わない：" + all);
    }

    /// <summary>W7・W8。段と使えるお金に比例し、都市の人 0・水道局無し・使えるお金が負か非数・行政の必要 0 では 0（負・非数・無限を出さない）。
    /// ⚠突然変異「段を読まない」「0 の下の端を外す」「行政の必要 0 の門を外す」「水道局の門を外す」で赤。</summary>
    [Fact]
    public void 段と使えるお金に比例し端では0になる()
    {
        var w = MonthEnd().World; var r = w.Regions[0];
        double people = w.Regions.Sum(x => People(x)), small = 0.1 * Whole(w, r) * AdminNeed(w) / Need(w, r);   // 段 1 で必要の額の 10 分の 1×行政の割合
        double one = Fiscal.WaterBudget(w, r, 0.4, small, people);
        Near(0.4 * w.Coef.AdminBudgetFrac.Value * 0.1 * Whole(w, r), one, "手の額");
        Near(2 * one, Fiscal.WaterBudget(w, r, 0.8, small, people), "段 2 倍");
        Near(2 * one, Fiscal.WaterBudget(w, r, 0.4, 2 * small, people), "使えるお金 2 倍");
        Assert.Equal(0.0, Fiscal.WaterBudget(w, r, 0.4, -small, people));
        Assert.Equal(0.0, Fiscal.WaterBudget(w, r, 0.4, double.NaN, people));
        Assert.Equal(0.0, Fiscal.WaterBudget(w, r, 0.4, small, 0));
        var sizes = r.Pops.Select(p => p.Size).ToArray();
        foreach (var p in r.Pops) if (p.IsUrban) p.Size = 0;
        Assert.Equal(0.0, Fiscal.WaterBudget(w, r, 0.4, small, people));
        for (int i = 0; i < sizes.Length; i++) r.Pops[i].Size = sizes[i];
        Assert.Equal(one, Fiscal.WaterBudget(w, r, 0.4, small, people));
        r.Producers.RemoveAll(p => p.GoodId == Water);
        Assert.Equal(0.0, Fiscal.WaterBudget(w, r, 0.4, small, people));
    }
}
