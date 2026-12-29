using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>専売にできる財は、買い手が上乗せを払い、その額が丸ごと国庫へ入る（線 fx/svcmonopoly・〈AI の推奨・確認待ち〉）。
/// 前は教育と医療だけ、上乗せが欲しい量を減らすのに誰も払わず、国庫に 1 円も入らなかった。家事奉仕と物は対照（前から払っている）。
/// 見る式：家計の払い＋国の肩代わり＝作り手の売上＋国庫の入り。①家計だけ ②義務教育の国の買い戻し ③保険の肩代わり ④梯子の全ての財 ⑤専売の無い盤のビット ⑥世界の中でお金が湧かず消えない ⑦手持ちが足りない月も、払いの和は手持ちを超えない ⑧支出の計器の国庫の取り分。
/// 期待値は手の算術：率 0.30・漏れの上の端 0.6・行政の足り 0.5 → 国庫に届く率 0.30×(1−0.6×0.5)＝0.21。
/// ⚠突然変異（2026-12-28 に手元で赤を見た）：役務の道の TakeMonopoly を外す→①②④⑥⑦赤／買い手の払いに上乗せを入れない→①②⑥⑦⑧赤／上乗せを作り手の売上にも入れる→①②⑥⑦赤（お金が湧く）／
/// 国の買い戻しにも上乗せを取る→②赤／役務だけ漏れを通さない（率 0.30 のまま）→①②④⑦⑧赤／選んでいない財にも取る（率 0.30）→①②④⑤⑦⑧赤／予算から上乗せを引き忘れる→⑦だけ赤／支出の計器に国庫の取り分を渡さない→⑧だけ赤。
/// ③は前から正しい道の番＝上の 8 つでは赤にならない。</summary>
[Collection("Instruments")]   // ⑧ が計器の口を開け閉めする＝計器のほかの試験と並べて走らせない
public class ServiceMonopolyTests
{
    private const double Price = 4.0, Rate = 0.21;

    private static int GoodId(string kind) => kind switch { "教育" => Catalog.EducationId, "医療" => Catalog.HealthcareId, "医薬品" => Catalog.MedicineId, _ => Catalog.DomesticServiceId };

    /// <summary>財は 1 つ（〈・〉でつなぐと複数・返す市場は先頭の財）・作り手も商人も居ない（在庫の売上は州の人の稼ぎへ入る）・手持ちは厚い。poor＝労働者の手持ちを 0 にする。money＝層ごとの手持ち。</summary>
    private static (Region R, Market M, Pop[] Pops) Run(string kind, double[]? margins, double eduFunding = 0, double insurance = 0, bool poor = false, double[]? money = null, bool food = false)
    {
        string[] kinds = kind.Split('・'); int gi = GoodId(kinds[0]);
        var markets = new Market[Catalog.Goods.Length];
        for (int i = 0; i < markets.Length; i++) markets[i] = new Market { Price = 1.0, Stock = 0, TargetStock = 1 };
        var goods = kinds.Select(k => new Good { Id = GoodId(k), Name = k, Tier = k == "医薬品" ? GoodTier.Daily : GoodTier.Service, BaseNeed = 0.05, RefPrice = 1.0, Elasticity = 0.5, WearRatePerMonth = 0.0, NonTradeable = true }).ToList();
        if (food) goods.Insert(0, new Good { Id = Catalog.BreadId, Name = "パン", Tier = GoodTier.Staple, BaseNeed = 0.05, RefPrice = 1.0, Elasticity = 0.5, WearRatePerMonth = 0.0, NonTradeable = true, Nutrition = 1.0 });   // (2370) 食を役務より先に買う盤（財の並びの先頭＝先に買う）
        Pop[] pops = [new Pop { ClassId = 0, ClassName = "貴族", Size = 40, Closed = true, Literacy = 1.0 }, new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 100, Literacy = 0.5 }];
        foreach (var p in pops) { p.SetSavings(1e6); p.EarnedPerMonth = new MoneyPerMonth(p.Size); }
        if (money is not null) for (int i = 0; i < pops.Length; i++) pops[i].SetSavings(money[i]);
        if (poor) { pops[1].SetSavings(0); pops[1].EarnedPerMonth = new MoneyPerMonth(0); }
        var r = new Region { Id = 0, Name = "テスト", Discovered = Enumerable.Repeat(true, 4096).ToArray(), Goods = goods, Pops = [.. pops], Producers = [], Markets = markets, AdminFill = 0.5, CompulsoryEduFunding = eduFunding, EduBudget = 1e12, InsuranceCoverage = insurance };
        r.StateMonopolyMargins = margins;
        foreach (var g in goods) { markets[g.Id].Price = Price; markets[g.Id].Stock = 1e3; }
        EconomyStep.Run(r, new Coefficients { EduPerChild = 0.3 });
        return (r, markets[gi], pops);
    }

    private static double[] On(string kind) { var m = new double[Catalog.Goods.Length]; foreach (var k in kind.Split('・')) m[GoodId(k)] = 0.30; return m; }
    private static double Paid(Pop[] pops) => pops.Sum(p => p.PaidPerMonth.Value);
    private static double Earned(Pop[] pops) => pops.Sum(p => p.EarnedPerMonth.Value);
    private static double Taken(Region r) => -r.StateSpent[(int)TreasuryCat.StateMonopoly];

    [Theory]
    [InlineData("教育")]
    [InlineData("医療")]
    [InlineData("家事奉仕")]
    public void 役務の専売は買い手が払いその額が国庫へ入る(string kind)
    {
        var (r, m, pops) = Run(kind, On(kind));
        double bought = m.PopBought!.Sum();
        Assert.True(bought > 1e-6, "前提が崩れた：誰も買っていない");
        Assert.Equal(bought * Price * Rate, Taken(r), 9);
        Assert.Equal(bought * Price * Rate, r.CumStateMonopolyRevenue, 9);
        Assert.Equal(bought * Price * (1 + Rate), Paid(pops), 9);
        Assert.Equal(bought * Price, Earned(pops), 9);   // 作り手の売上に上乗せは入らない
    }

    [Fact]
    public void 義務教育の国の買い戻しは元の値段で払い上乗せは家計が買った分だけから入る()
    {
        var (r, m, pops) = Run("教育", On("教育"), eduFunding: 0.5, poor: true);
        double own = m.PopBought!.Sum(), state = r.StateSpent[(int)TreasuryCat.Education];
        Assert.True(own > 1e-6 && state > 1e-6, $"前提が崩れた：家計が買った量 {own}・国の払い {state}");
        Assert.Equal((m.LastSold - own) * Price, state, 9);
        Assert.Equal(own * Price * Rate, Taken(r), 9);
        Assert.Equal(m.LastSold * Price, Earned(pops), 9);
        Assert.Equal(Earned(pops) + Taken(r), Paid(pops) + state, 9);
    }

    [Fact]
    public void 保険の肩代わりが在っても払いの和は売上と国庫の入りに合う()
    {
        var (r, m, pops) = Run("医薬品", On("医薬品"), insurance: 0.4);
        double bought = m.PopBought!.Sum(), relief = r.StateSpent[(int)TreasuryCat.Welfare];
        Assert.True(bought > 1e-6, "前提が崩れた：誰も買っていない");
        Assert.Equal(bought * Price * (1 + Rate) * 0.4, relief, 9);
        Assert.Equal(bought * Price * Rate, Taken(r), 9);
        Assert.Equal(Earned(pops) + Taken(r), Paid(pops) + relief, 9);
    }

    [Theory]
    [InlineData("教育")]
    [InlineData("医療")]
    public void 専売の無い盤は払いが値段かける量とビットまで同じで国庫の欄は正の0(string kind)
    {
        var (r, m, pops) = Run(kind, new double[Catalog.Goods.Length]);
        var (none, _, popsNone) = Run(kind, null);   // 専売の表を渡されていない州
        Assert.True(m.PopBought!.Sum() > 1e-6, "前提が崩れた：誰も買っていない");
        for (int i = 0; i < pops.Length; i++)
        {
            Assert.Equal(BitConverter.DoubleToInt64Bits(m.PopBought![pops[i].ClassId] * Price), BitConverter.DoubleToInt64Bits(pops[i].PaidPerMonth.Value));
            Assert.Equal(BitConverter.DoubleToInt64Bits(popsNone[i].PaidPerMonth.Value), BitConverter.DoubleToInt64Bits(pops[i].PaidPerMonth.Value));
        }
        foreach (var x in new[] { r, none })
        {
            Assert.Equal(0L, BitConverter.DoubleToInt64Bits(x.StateSpent[(int)TreasuryCat.StateMonopoly]));
            Assert.Equal(0L, BitConverter.DoubleToInt64Bits(x.CumStateMonopolyRevenue));
        }
    }

    /// <summary>2 つとも専売で、手持ちが欲しい分の 4 分の 3 しか無い月。先に買った役務の上乗せを予算から引き忘れると、後の役務をその分だけ余計に買い、払いが手持ちを超える（貯蓄が負になる）。</summary>
    [Fact]
    public void 手持ちが足りない月も専売の払いの和は手持ちを超えない()
    {
        const string Both = "教育・医療";
        double[] money = [.. Run(Both, On(Both)).Pops.Select(p => 0.75 * p.PaidPerMonth.Value)];   // 手持ちが厚い時の払いの 4 分の 3
        var (r, _, pops) = Run(Both, On(Both), money: money);
        for (int i = 0; i < pops.Length; i++)
        {
            Assert.True(money[i] > 1e-6 && pops[i].EducationFill > 0 && pops[i].HealthFill > 0, $"前提が崩れた：{pops[i].ClassName} が 2 つとも買っていない（手持ち {money[i]}・教育 {pops[i].EducationFill}・医療 {pops[i].HealthFill}）");
            Assert.Equal(money[i], pops[i].PaidPerMonth.Value, 9);   // 足りない月は手持ちを丁度使い切る
        }
        Assert.Equal(Earned(pops) + Taken(r), Paid(pops), 9);
    }

    /// <summary>(2370) ⑦ の食つき：食（パン）を先に買った後も、教育と医療の払い（上乗せ込み）の和は翌月の食の代金を残した額を超えない。手の数＝役務の払い＝(教育の買い＋医療の買い)×値段×(1＋率)・食の払い＝層の払いの総額−役務の払い・
    /// 食と役務の払いの和は手持ちに丁度なる（足りない月は使い切る）。⚠突然変異：予算から上乗せを引き忘れる→赤。</summary>
    [Fact]
    public void 食を先に買った後も専売の役務の払いの和は残りの手持ちを超えない()
    {
        const string Both = "教育・医療";
        var rich = Run(Both, On(Both), food: true);   // 手持ちが厚い月
        var eduR = rich.R.Markets[Catalog.EducationId].PopBought!; var medR = rich.R.Markets[Catalog.HealthcareId].PopBought!;
        double[] money = [.. rich.Pops.Select(p => { double svcRich = (eduR[p.ClassId] + medR[p.ClassId]) * Price * (1 + Rate); return 2 * (p.PaidPerMonth.Value - svcRich) + 0.75 * svcRich; })];   // 今月の食と翌月の食（食以外の物は翌月の食の代金を残した余りで買う）を除くと、役務の払いは満額の 4 分の 3 しか残らない手持ち
        var (r, _, pops) = Run(Both, On(Both), money: money, food: true);
        var edu = r.Markets[Catalog.EducationId].PopBought; var med = r.Markets[Catalog.HealthcareId].PopBought;
        Assert.True(edu is not null && med is not null, $"前提が崩れた：教育 {edu is not null}・医療 {med is not null}（手持ち {string.Join("・", money)}・食の需要 {r.Markets[Catalog.BreadId].LastDemand}・食の売れ {r.Markets[Catalog.BreadId].LastSold}・払い {string.Join("・", pops.Select(p => p.PaidPerMonth.Value))}）");
        for (int i = 0; i < pops.Length; i++)
        {
            int c = pops[i].ClassId;
            double svc = (edu![c] + med![c]) * Price * (1 + Rate), foodPay = pops[i].PaidPerMonth.Value - svc;
            Assert.True(money[i] > 1e-6 && foodPay > 1e-6 && svc > 1e-6, $"前提が崩れた：{pops[i].ClassName} が食か役務を買っていない（手持ち {money[i]}・食 {foodPay}・役務 {svc}）");
            Assert.True(svc <= money[i] - 2 * foodPay + 1e-9, $"{pops[i].ClassName}：役務の払い {svc} が食の後の残り（翌月の食の分を除く）{money[i] - 2 * foodPay} を超えた（手持ち {money[i]}・食 {foodPay}）");
            Assert.Equal(money[i] - 2 * foodPay, svc, 9);   // 足りない月は残りを丁度使い切る
        }
    }

    /// <summary>開幕の英の 1 月。梯子の財を全部専売にし、国庫の入りを〈家計が買った量×値段×届く率〉の財ごとの和と照らす＝どの財が抜けても合わない。茶の東インド会社の上乗せは資本家へ入る（投資家の居る州）ので混じらない。</summary>
    [Fact]
    public void 梯子に在る全ての財の上乗せの和が国庫の入りに合う()
    {
        var (r, w) = StateEduDemandTests.Setup(1.0, poorPeasantsAndWorkers: false, funding: 0.0, adminFill: 0.5);
        w.SetStateMonopolyTier(World.StateMonopolyMaxTier);
        r.StateMonopolyMargins = w.StateMonopolyMargins;
        double cum = r.CumStateMonopolyRevenue;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double want = 0; var bought = new List<int>();
        for (int g = 0; g < Catalog.Goods.Length; g++)
        {
            if (World.StateMonopolyStepOf[g] < 0 || r.Markets[g].PopBought is not { } pb || !(pb.Sum() > 1e-9)) continue;
            want += pb.Sum() * r.Markets[g].Price * Rate; bought.Add(g);
        }
        Assert.True(r.InvestorPopIndex >= 0 && bought.Contains(Catalog.EducationId) && bought.Contains(Catalog.HealthcareId) && bought.Count > 10, $"前提が崩れた：買われた財 {string.Join("・", bought.Select(g => Catalog.Goods[g].Name))}");
        Assert.True(Math.Abs(Taken(r) - want) <= 1e-9 * want, $"国庫の入り {Taken(r):R}・財ごとの和 {want:R}");
        Assert.True(Math.Abs(r.CumStateMonopolyRevenue - cum - want) <= 1e-9 * want, "予算の画面が読む累計が国庫の入りと違う");
    }

    [Fact]
    public void 支出の表の国庫の取り分にも教育と医療の上乗せが載る()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_svcmono_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables(null);
            var (r, w) = StateEduDemandTests.Setup(1.0, poorPeasantsAndWorkers: false, funding: 0.0, adminFill: 0.5);
            r.StateMonopolyMargins = On("教育・医療");
            Array.Clear(Instruments.SpendBuf(w));
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            var buf = Instruments.SpendBuf(w);
            foreach (int g in new[] { Catalog.EducationId, Catalog.HealthcareId })
            {
                double At(int col) => Enumerable.Range(0, buf.Length / 4 / Instruments.SpendW).Sum(c => buf[(c * Instruments.SpendW + g) * 4 + col]);   // 払い・量・売上・国庫の取り分
                double sale = r.Markets[g].PopBought!.Sum() * r.Markets[g].Price;
                Assert.True(sale > 1e-6, "前提が崩れた：誰も買っていない");
                Assert.True(Math.Abs(At(2) - sale) <= 1e-9 * sale && Math.Abs(At(3) - sale * Rate) <= 1e-9 * sale && Math.Abs(At(0) - At(2) - At(3)) <= 1e-9 * sale,
                    $"{Catalog.Goods[g].Name}：払い {At(0):R}・売上 {At(2):R}・国庫の取り分 {At(3):R}（買った額 {sale:R}）");
            }
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 梯子に在る全ての財は選ぶと国庫に入りお金は湧かず消えない()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789, agentFactory: _ => new NullAgent());
        sim.Run(4);
        var w = sim.Nations[0].World; var dry = new List<string>(); int seen = 0; bool edu = false, doc = false;
        double Closed() => w.BaseMoney.Value - w.CumulativeTradeFlow.Value - w.CumulativeGoldMinted.Value - w.CumulativeFiatIssued.Value;   // 台帳に無いお金の増減が無ければ動かない（ConservationTests と同じ量）
        for (int g = 0; g < Catalog.Goods.Length; g++)
        {
            if (World.StateMonopolyStepOf[g] < 0) continue;
            w.SetStateMonopolyTier(0); Assert.True(w.SetStateMonopolyOn(g, true));
            var before = w.Regions.ToDictionary(r => r, r => r.CumStateMonopolyRevenue); double kept = Closed(); sim.Run(1);
            Assert.True(Math.Abs(Closed() - kept) <= 1e-4, $"{Catalog.Goods[g].Name}：お金が {Closed() - kept} 動いた");
            if (!(w.Regions.Sum(r => r.Markets[g].PopBought?.Sum() ?? 0) > 1e-9)) continue;   // 家計が買わない財（労働力・行政など）は、選んでも負担も入りも無い
            seen++; edu |= g == Catalog.EducationId; doc |= g == Catalog.HealthcareId;
            if (!(w.Regions.Sum(r => before.TryGetValue(r, out double b) ? r.CumStateMonopolyRevenue - b : 0) > 0)) dry.Add(Catalog.Goods[g].Name);   // 前も今も持つ州だけの増え＝州を失っても得ても、累計の和の段差が混じらない
        }
        Assert.True(edu && doc && seen > 15, $"前提が崩れた：買われた財 {seen}・教育 {edu}・医療 {doc}");
        Assert.True(dry.Count == 0, "家計が上乗せの分だけ買い控えるのに国庫に入らない財：" + string.Join("・", dry));
    }
}
