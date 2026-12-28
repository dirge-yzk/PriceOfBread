using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>税の選び方の線（fx/taxchoice）のコミット③：AI の税の選び（設計 root1227_taxchoice.md §3 ③・試験③-1〜14。③-10〔関税の応え〕は反証の直しで応えごと消した＝代わりは T16・T17・〈AI の推奨・確認待ち〉）。
/// 盤は仏と英を 1 年進めてから、支出を首都の陸の欄 1 つに置き（国債・利払い・貢納・工事は 0）、税・国庫を試験が置く。四半期を重ねる試験は、決めと法の施行だけを回し、国庫は試験が帳簿で足し引きする＝払いと買い物は動かない。
/// ⚠突然変異は全て赤（2026-12-27・28）：足す線を外す線に揃える→②③赤／後で下げる額を足さない→②④⑤赤／目標を施行中の段へ置き直す→⑥赤／〈目標〉の歳入で止めない→⑤赤／線を国庫で均さない→①⑥赤／
/// 大衆の負担か食の項を順に入れない→①⑧赤／門で断られる段を飛ばさない→①②⑧赤／払えなかった分を割り戻さない→⑦赤／片方向の錠の例外を外す→⑪赤／利払いの分母を歳入だけに戻す→⑫赤／助走の間も税を動かす→⑬赤／関税の下げか上げの候補を外す・関税の門の額を 500 倍→T16 赤／相続税の見込みを上げは巨大で下げは 0・相続税の歯止めを外す→T18 赤。直す前の木で T13・T14・T15・T16・T17・T18 の赤を見た。</summary>
public class AiTaxTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private static World Board()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789, agentFactory: _ => new NullAgent());
        sim.Run(4);
        var w = sim.Nations[0].World;
        w.GovDebt = w.ForeignDebt = new MoneyStock(0);
        foreach (var r in w.Regions) foreach (var p in r.Pops) p.BondHoldings = new MoneyStock(0);
        w.LastInterestPerMonth = w.LastWelfareCostPerMonth = w.LastPensionCostPerMonth = w.LastColonialUpkeepPerMonth = new MoneyPerMonth(0);
        w.LastTributeInPerQuarter = w.LastTributeOutPerQuarter = 0; w.FiscalFundingRatio = new Share(1.0); w.LastEstateDutyPerMonth = 0;
        foreach (var r in w.Regions) { Array.Clear(r.StateSpent); foreach (var pr in r.Producers) pr.ConstructionLeft = 0; }
        foreach (var n in sim.Nations) { n.World.Tariff = n.World.Policy.TariffTarget = 0; }
        w.LastTariffRevenuePerClearing = 0;
        SetTaxes(w, 0, 0, 0, 0); w.SetStateMonopolyTier(0); w.Legitimacy = 0.6; w.Suffrage = w.Policy.Suffrage = Suffrage.None;
        Refill(w); w.SetTreasuryRaw(0);
        return w;
    }

    private static void Refill(World w) { w.MandateSpent = w.MandateSpentNew = 0; w.PoliticalCapitalMax = 1; }
    private static void SetTaxes(World w, int income, int progressive, int poll, int land)
    {
        var p = w.Policy;
        p.IncomeTaxTarget = Government.TaxValue(PolicyAxis.IncomeTax, income); w.TaxRate = new Share(p.IncomeTaxTarget);
        w.ProgressiveTax = p.ProgressiveTaxTarget = Government.TaxValue(PolicyAxis.ProgressiveTax, progressive);
        w.PollTax = p.PollTaxTarget = Government.TaxValue(PolicyAxis.PollTax, poll);
        w.LandTax = p.LandTaxTarget = Government.TaxValue(PolicyAxis.LandTax, land);
    }
    private static void Spend(World w, double perMonth) => w.Regions[0].StateSpent[(int)TreasuryCat.Army] = perMonth;
    private static bool[] On(World w) => AiTax.Goods.Select(g => w.StateMonopolyMargins[g] > 1e-9).ToArray();
    private static AiTax.Living Life(World w) => new(w, Fiscal.TaxScan.Of(w, w.Coef));
    private static (double Income, double Fill, double Food)[] Mono(World w) => AiTax.Monopoly(w, Life(w));
    private static double Direct(World w, double a, double b, double c, double d) { var (i, g, p, l) = Fiscal.ForecastTax(w, w.Coef, a, b, c, d); return i + g + p + l; }
    /// <summary>この盤で今 1 か月に入る税（施行中の率の直接税＋関税＋選んでいる専売）。</summary>
    private static double Income(World w) { var m = Mono(w); var on = On(w); double x = Direct(w, w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax) + w.Tariff * w.LastImportValue / w.FxRate; for (int k = 0; k < on.Length; k++) if (on[k]) x += m[k].Income; return x; }
    private static double AllGoods(World w) => Mono(w).Sum(x => x.Income);
    private static int[] Stages(World w) => [Government.TaxStage(PolicyAxis.IncomeTax, w.Policy.IncomeTaxTarget), Government.TaxStage(PolicyAxis.ProgressiveTax, w.Policy.ProgressiveTaxTarget), Government.TaxStage(PolicyAxis.PollTax, w.Policy.PollTaxTarget), Government.TaxStage(PolicyAxis.LandTax, w.Policy.LandTaxTarget)];

    /// <summary>1 四半期：決め→法の施行→国庫へ（税−支出）×3。財の出し入れの数を返す。</summary>
    private static int Quarter(World w, double spend)
    {
        Spend(w, spend); var before = On(w);
        AiTax.Decide(w, w.Policy);
        int[] want = Stages(w), law = [Government.TaxStage(PolicyAxis.IncomeTax, w.TaxRate.Value), Government.TaxStage(PolicyAxis.ProgressiveTax, w.ProgressiveTax), Government.TaxStage(PolicyAxis.PollTax, w.PollTax), Government.TaxStage(PolicyAxis.LandTax, w.LandTax)];
        for (int i = 0; i < 4; i++) Assert.True(Math.Abs(want[i] - law[i]) <= 1, $"税 {i} の目標 {want[i]} が施行中の段 {law[i]} から 2 段離れた（四半期の門の整形が書き戻す＝動いていないのに動いた事になる）");
        UtilityAgent.GateAllLawTargets(w, w.Policy);   // 決めの後の門の整形（目標のもう 1 つの書き手）も本体と同じ順で通す
        Refill(w); Government.Step(w, w.Coef); Refill(w);
        w.LastTariffRevenuePerClearing = w.Tariff * w.LastImportValue / w.FxRate;
        w.SetTreasuryRaw(w.Treasury.Value + 3 * (Income(w) - spend));
        return before.Zip(On(w), (a, b) => a == b ? 0 : 1).Sum();
    }

    [Fact]
    public void T1_わずかに足りない時は反発の一番小さい物だけが動く_山が在れば専売は段2より下がる()
    {
        var w = Board();
        double all = AllGoods(w); Assert.True(all > 0, "前提が崩れた：専売の見込みが 0");
        Spend(w, 1e-6 * all);   // 国庫 0・歳入 0・支出はごくわずか
        AiTax.Decide(w, w.Policy);
        var on = On(w); var m = Mono(w);
        Assert.Equal(1, on.Count(x => x)); Assert.Equal([0, 0, 0, 0], Stages(w));
        int k = Array.IndexOf(on, true);
        for (int j = 0; j < m.Length; j++) if (m[j].Income > 0) Assert.True(m[k].Fill / m[k].Income <= m[j].Fill / m[j].Income + 1e-12, $"{Catalog.Goods[AiTax.Goods[k]].Name} より大衆の負担の軽い {Catalog.Goods[AiTax.Goods[j]].Name} が在る");
        // 山
        w.SetStateMonopolyTier(2); Spend(w, 0.01 * all); w.SetTreasuryRaw(100 * all);
        AiTax.Decide(w, w.Policy);
        Assert.True(w.StateMonopolyTier < 2 && !On(w).Zip(Mono(w)).Any(x => x.First && x.Second.Income > 0), "国庫の山が在るのに専売が残る");
    }

    /// <summary>往復しない＝専売の入りの向き（増やす・減らす）が替わるのは 25 年で 2 回まで（余る時は 1 度減らし、足りなくなれば 1 度増やし、国庫が備えまで溜まれば 1 度減らす）。
    /// 前は〈40 四半期の終わりの 10 四半期に 1 つも動かない〉で見ていた。新しい土台（main aa0b07865＋食と日用の組ほか）の盤では、足した後に国庫が備えへ届くのが 29〜35 四半期目になり、最後の 1 度の減らしがその窓に当たった＝往復でないのに赤。
    /// 〈外した財の付け直し 0〉では見ない：人頭税 1 段の 2 例は、初めの国庫が厚いので専売を全部外し、国庫が減ってから付け直すのが正しい動き。
    /// ⚠この見方での突然変異は未実行。足す線を外す線に揃えた時の入れ替わりは、盤を式で写した計算で中央 35〜67 回・（人頭税 1 段・0.6）は順を 2,000 通り替えても全部 3 回以上＝赤になる見込み（2026-12-28）。</summary>
    [Theory]
    [InlineData(0, 0.6)]
    [InlineData(1, 0.6)]   // 人頭税 1 段・専売半分から
    [InlineData(1, 0.3)]
    public void T2_T3_払いが一定なら財の出し入れが止まる(int poll, double share)
    {
        var w = Board(); double all = AllGoods(w), spend = share * all;
        if (poll > 0) { SetTaxes(w, 0, 0, poll, 0); int i = 0; foreach (int g in AiTax.Goods) if (i++ % 2 == 0) w.SetStateMonopolyOn(g, true); }
        w.SetTreasuryRaw((poll > 0 ? 12 : 2) * spend);
        int first = 0, turns = 0, way = 0; double Taxed() => Mono(w).Zip(On(w), (m, on) => on ? m.Income : 0).Sum();
        for (int q = 0; q < 100; q++)
        {
            double was = Taxed(); int n = Quarter(w, spend); if (q < 20) first += n;
            int to = n == 0 ? way : Math.Sign(Taxed() - was); if (way != 0 && to != way) turns++; way = to;
        }
        Assert.True(first > 0, "前提が崩れた：初めから何も動かない");
        Assert.True(turns <= 2, $"専売の入りの向きが 25 年で {turns} 回替わった＝財が往復する");
        Assert.InRange(w.Treasury.Value / spend, -1.0, 40.0);
    }

    /// <summary>払いは平時に全ての財の入りの <paramref name="peace"/> 倍・総動員の間はその <paramref name="war"/> 倍。
    /// 0.3×2.5＝0.75 は専売だけで足りる＝どの税の法も上がらない（後で下げる額を足さないと、上げるのが無料の税が専売より先に上がって赤）。0.6×2 は人頭税のほかの税で足りる。0.6×2.5 は足りずに人頭税も 1 段上がるが、戦争を重ねても 1 段のまま。
    /// ⚠所得税がもう最上段の盤では、同じ戦争を重ねるたびに人頭税が 1 段ずつ積もる（手の確かめ・2026-12-27）＝ここでは守れない。払いが平時 0.6 倍・戦時 3.5 倍なら、所得税が 0〜2 段でも積もる（反証）。止める線 13 で見る。</summary>
    [Theory]
    [InlineData(0.3, 2.5, 0, false)]
    [InlineData(0.6, 2.0, 0, true)]
    [InlineData(0.6, 2.5, 1, true)]
    public void T4_総動員と終戦を3回くり返しても人頭税の段が積もらない(double peace, double war, int most, bool laws)
    {
        var w = Board(); double all = AllGoods(w), spend = peace * all;
        w.SetTreasuryRaw(5 * spend);
        for (int q = 0; q < 20; q++) Quarter(w, spend);
        Assert.Equal(0, Stages(w)[2]);
        int peak = 0;
        for (int k = 0; k < 3; k++)
        {
            for (int q = 0; q < 8; q++) { Quarter(w, war * spend); peak = Math.Max(peak, Stages(w).Sum()); }
            for (int q = 0; q < 40; q++) Quarter(w, spend);
            Assert.True(Stages(w)[2] <= most, $"{k + 1} 回目の終戦の後の人頭税の段 {Stages(w)[2]}");
        }
        Assert.True(laws == peak > 0, laws ? "前提が崩れた：総動員でどの税も上がらない（専売だけで足りる盤）" : $"専売で足りる戦争なのに税の法が上がった（段の和 {peak}）");
    }

    [Fact]
    public void T5_足りない四半期が続いても税の目標は目標の歳入が線に届く所で止まる()
    {
        var w = Board(); double all = AllGoods(w);
        double step = Enumerable.Range(0, 4).Select(i => Direct(w, i == 0 ? Government.TaxValue(PolicyAxis.IncomeTax, 1) : 0, 0, i == 2 ? Government.TaxValue(PolicyAxis.PollTax, 1) : 0, i == 3 ? Government.TaxValue(PolicyAxis.LandTax, 1) : 0)).Where(x => x > 0).Min();
        double spend = all + 0.5 * step; Spend(w, spend);   // 全ての財でも、一番小さい税の 1 段の半分だけ足りない
        for (int q = 0; q < 6; q++) { AiTax.Decide(w, w.Policy); Refill(w); }   // 施行も国庫も動かさない＝足りないまま
        Assert.True(Stages(w).Sum() + (w.Policy.TariffTarget > 0 ? 1 : 0) >= 1, "足りないのに税の法が動かない");
        Assert.True(Stages(w).Count(x => x > 0) + (w.Policy.TariffTarget > 0 ? 1 : 0) <= 2, $"並びの前の税が全部いちどに上がった（{string.Join("/", Stages(w))}・関税 {w.Policy.TariffTarget}）");
        var at = Stages(w); double tariff = w.Policy.TariffTarget;
        for (int q = 0; q < 6; q++) { AiTax.Decide(w, w.Policy); Refill(w); }
        Assert.Equal(at, Stages(w)); Assert.Equal(tariff, w.Policy.TariffTarget);
    }

    [Fact]
    public void T6_目標を1段上げた後は何も選ばない四半期が続いても率が目標の段に着く()
    {
        var w = Board();
        SetTaxes(w, 0, 0, 0, 0); w.Policy.LandTaxTarget = Government.TaxValue(PolicyAxis.LandTax, 1);
        double goal = w.Policy.LandTaxTarget, direct = Direct(w, 0, 0, 0, goal);
        Assert.True(direct > 0, "前提が崩れた：土地税の見込みが 0");
        w.PoliticalLockEnabled = false;   // 門は別の番人
        double spend = direct;
        for (int q = 0; q < 200; q++)
        {
            Spend(w, spend); w.SetTreasuryRaw(14 * spend);   // 1 年の払いより多い国庫＝足す線は 0 の下・外す線は 0.25×支出＝間の幅にいる
            AiTax.Decide(w, w.Policy); Government.Step(w, w.Coef);
            Assert.Equal(goal, w.Policy.LandTaxTarget);
        }
        Assert.InRange(w.LandTax, 0.95 * goal, goal);
    }

    [Fact]
    public void T7_2つの線は請求を読まず払いが2倍なら足す線が上がる()
    {
        var w = Board(); double spend = AllGoods(w); Spend(w, spend); w.SetTreasuryRaw(3 * spend);
        var (net, gross) = AiTax.SpendingPerMonth(w);
        Assert.Equal(spend, net, 6); Assert.Equal(spend, gross, 6);
        var (add, drop) = AiTax.Lines(w, net, gross);
        Assert.Equal(spend - 3 * spend / 12, add, 6); Assert.Equal(spend + (5 - 3) * spend / 12, drop, 6);   // 手の数
        w.LastMilitaryClaimPerMonth = new MoneyPerMonth(1e12); w.LastAdminClaimPerMonth = new MoneyPerMonth(1e12); w.LastRevenuePerMonth = new MoneyPerMonth(1e12); w.LastTaxTopPerMonth = new MoneyPerMonth(1e12);
        Assert.Equal((net, gross), AiTax.SpendingPerMonth(w));
        Spend(w, 2 * spend); var s2 = AiTax.SpendingPerMonth(w);
        Assert.Equal(2 * spend - 3 * spend / 12, AiTax.Lines(w, s2.Net, s2.Gross).Add, 6);
        // 払えなかった月は割り戻す・国営の利と貢納は差し引き・総額は入りを引かない
        Spend(w, 0.5 * spend); w.FiscalFundingRatio = new Share(0.5); w.Regions[0].StateSpent[(int)TreasuryCat.StateFactory] = -0.2 * spend; w.LastTributeInPerQuarter = 0.3 * spend;
        var (n3, g3) = AiTax.SpendingPerMonth(w);
        Assert.Equal(spend - 0.2 * spend - 0.1 * spend, n3, 6); Assert.Equal(spend, g3, 6);
    }

    [Fact]
    public void T8_負担の軽い財が先_飢えの盤では主食が後ろ_門で断られる税は選ばない()
    {
        int StapleRank(double foodFill)
        {   // 財を 1 つずつ足した時に、主食（食の財の一番の売れ筋）が何番目に選ばれるか
            var w = Board(); w.FoodFill = foodFill; var m = Mono(w);
            int staple = Enumerable.Range(0, m.Length).Where(k => Catalog.Goods[AiTax.Goods[k]].Tier == GoodTier.Staple).MaxBy(k => m[k].Income);
            Assert.True(m[staple].Food > 0, "前提が崩れた：主食の専売が食の届きを落とさない");
            var life = Life(w);
            double S(int k) => life.Loss(m[k].Fill, m[k].Food) / m[k].Income;
            double mine = S(staple);
            // 本体の並び：主食を選ぶ前に、より軽い財が全部選ばれている
            double before = Enumerable.Range(0, m.Length).Where(k => m[k].Income > 0 && S(k) < mine).Sum(k => m[k].Income);
            Spend(w, before * (1 - 1e-9)); if (before > 0) { AiTax.Decide(w, w.Policy); Assert.False(w.StateMonopolyMargins[AiTax.Goods[staple]] > 1e-9, "より軽い財が残っているのに主食を選んだ"); }
            return Enumerable.Range(0, m.Length).Count(k => m[k].Income > 0 && S(k) < mine);
        }
        int fed = StapleRank(1.0), hungry = StapleRank(0.5);
        Assert.True(hungry > fed, $"飢えの盤でも主食の順が後ろへ回らない（{fed}→{hungry}）");
        var v = Board(); Spend(v, 100 * AllGoods(v)); v.Bureaucracy = BureaucracyLaw.Spoils;
        AiTax.Decide(v, v.Policy);
        Assert.Equal(0, Stages(v)[1]);               // 累進税は官僚制度の前提で断られる
        Assert.True(Stages(v).Sum() > 0);            // 通る税は上がる
        var z = Board(); Spend(z, 100 * AllGoods(z)); z.PoliticalCapitalMax = 0; z.MandateSpent = 1e9; z.Legitimacy = 0;   // 政治資本も正統性も無い国
        PolicyPreferences.Profile e = PolicyPreferences.Build(z); AiTax.Decide(z, z.Policy);
        for (int i = 0; i < 4; i++) { var a = new[] { PolicyAxis.IncomeTax, PolicyAxis.ProgressiveTax, PolicyAxis.PollTax, PolicyAxis.LandTax }[i]; if (PolicyPreferences.NetSupport(z, a, true, e) < 0) Assert.Equal(0, Stages(z)[i]); }
    }

    [Fact]
    public void T9_選挙権を広げた盤では足りて余るを1往復すると人頭税が抜ける()
    {
        var w = Board(); w.Suffrage = w.Policy.Suffrage = Suffrage.Universal; w.WomenRights = w.Policy.WomenRights = WomenRightsLaw.Suffrage;
        SetTaxes(w, 0, 0, 1, 0);
        double all = AllGoods(w);
        w.SetTreasuryRaw(0); for (int q = 0; q < 8; q++) Quarter(w, 0.8 * all);
        w.SetTreasuryRaw(10 * all); for (int q = 0; q < 24; q++) Quarter(w, 0.05 * all);
        Assert.Equal(0, Stages(w)[2]);
    }

    [Fact]
    public void T11_大衆の税が買い物に比べて重い盤と_山が減らずほかに外す物が無い盤で人頭税が下がる()
    {
        // 前提：普通の盤では、人頭税を 1 段下げる門の額が戻る正統性より大きい＝余っても普段は下げない
        World Poor(double paidScale, double treasuryMonths)
        {
            var w = Board(); SetTaxes(w, 0, 0, 2, 0);
            foreach (var r in w.Regions) foreach (var p in r.Pops) if (Politics.IsMassPop(p)) p.PaidPerMonth = new MoneyPerMonth(p.PaidPerMonth.Value * paidScale);
            double spend = 0.2 * Income(w); Spend(w, spend);   // 1 段下げても歳入は支出の 2 倍以上
            w.SetTreasuryRaw(treasuryMonths * spend);
            AiTax.Decide(w, w.Policy); return w;
        }
        Assert.True(Government.StepInfo(Board0(), PolicyAxis.PollTax, false, 0).Total > 0, "前提が崩れた：人頭税を下げる代価が無い");
        Assert.Equal(2, Stages(Poor(1.0, 4.9))[2]);        // 国庫が備えの内＝残す
        Assert.Equal(1, Stages(Poor(1.0, 500.0))[2]);      // 山が減らず、ほかに外す物が無い
        Assert.Equal(1, Stages(Poor(1e-3, 4.9))[2]);       // ジャワ型：大衆の税÷買い物が大きい＝戻る正統性が門の額を超える
        static World Board0() { var w = Board(); SetTaxes(w, 0, 0, 1, 0); return w; }
    }

    /// <summary>地租 3 段・人頭税 2 段・国庫は払いの 500 か月分。地租の下げは 1 段ずつしか施行されない＝その間に空の下げを数えると、〈ほかに外す物が無い時だけ〉の人頭税の番が来ない（直す前は 25〜30 四半期遅れた）。</summary>
    [Fact]
    public void T15_重い税が2本ある山の盤でも人頭税の番が来る()
    {
        var w = Board(); SetTaxes(w, 0, 0, 2, 3);
        double spend = 0.1 * Income(w); w.SetTreasuryRaw(500 * spend);
        int first = -1;
        for (int q = 0; q < 12 && first < 0; q++) { Quarter(w, spend); if (Stages(w)[2] < 2) first = q; }
        Assert.InRange(first, 0, 8);
    }

    /// <summary>輸入の在る盤（関税の元を試験が置く）。</summary>
    private static World Importing(double tariff, double importPerMonth)
    {
        var w = Board(); w.LastImportValue = importPerMonth * w.FxRate;
        w.Tariff = w.Policy.TariffTarget = tariff; w.LastTariffRevenuePerClearing = tariff * importPerMonth;
        return w;
    }

    [Fact]
    public void T16_関税も余れば1刻み下がり_足りなければ反発の小さい順に選ばれる()
    {
        double all = AllGoods(Board());
        // 余る：山が在り、ほかに外す物が無い
        var w = Importing(0.3, all); Spend(w, 0.01 * all); w.SetTreasuryRaw(500 * all);
        AiTax.Decide(w, w.Policy); Assert.Equal(0.25, w.Policy.TariffTarget, 9);
        // 余る：門の額が戻りより大きい税が 2 本なら、税収あたりの損の小さい方（輸入が大きい関税）だけが下がる
        w = Importing(0.3, 100 * all); SetTaxes(w, 0, 0, 1, 0); Spend(w, 0.01 * all); w.SetTreasuryRaw(1e5 * all);
        Assert.True(Government.StepInfo(w, PolicyAxis.Tariff, false, 0).Total > 0, "前提が崩れた：関税を下げる門の額が 0");
        AiTax.Decide(w, w.Policy); Assert.Equal((0.25, 1), (Math.Round(w.Policy.TariffTarget, 9), Stages(w)[2]));
        // 足りない：全ての財を既に選んでいる。輸入が大きければ税収あたりの門の額が小さい＝関税だけが上がり、輸入が小さければほかの税が先
        World Short(double import)
        {
            var v = Importing(0, import * all); foreach (int g in AiTax.Goods) v.SetStateMonopolyOn(g, true);
            Spend(v, 1.001 * AllGoods(v)); AiTax.Decide(v, v.Policy); return v;
        }
        var big = Short(20); Assert.Equal(Government.SliderStep, big.Policy.TariffTarget, 9); Assert.Equal([0, 0, 0, 0], Stages(big));
        var small = Short(1e-3); Assert.Equal(0.0, small.Policy.TariffTarget, 9); Assert.True(Stages(small).Sum() > 0);
    }

    [Fact]
    public void T17_相手の関税が変わっても自国の関税の決めは変わらない()
    {
        double Run(double other)
        {
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789, agentFactory: _ => new NullAgent());
            sim.Run(4); var w = sim.Nations[0].World;
            foreach (var n in sim.Nations) { n.World.Tariff = n.World.Policy.TariffTarget = 0.2; n.World.TradeValueSmoothed = 1; }
            sim.Nations[1].World.Tariff = sim.Nations[1].World.Policy.TariffTarget = other;
            AiTax.Decide(w, w.Policy); return w.Policy.TariffTarget;
        }
        Assert.Equal(Run(0.0), Run(0.9), 12);
    }

    /// <summary>実の清算の後：関税の見込みは国庫に入った額と一致し（運賃には掛からない）、目標を 0 に置いた〈目標〉の歳入は 0 で止まる＝負にならない。負になると、その分だけ余計に専売を足す。
    /// ⚠突然変異：荷の代金に運賃を足す→赤／外国の持分の港の減りを通さない→赤。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]   // 港の半分が外国の持分＝率も半分
    public void T19_関税の見込みは清算の実収と一致し_関税をやめる目標で歳入が負にならない(double foreign)
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789, agentFactory: _ => new NullAgent());
        sim.Run(4); var w = sim.Nations[0].World;
        if (foreign > 0) foreach (var r in w.Regions) if (r.IsPort) Politics.AddForeignShare(r, "イギリス", foreign);
        w.Tariff = 0.2; w.CornLaws = ReformLevel.None;
        sim.Market.Step(sim.Nations, sim.Coef);
        double got = w.LastTariffRevenuePerClearing;
        Assert.True(got > 1e-6 && w.ImportsByGood!.Sum() > 1.001 * w.LastImportValue, "前提が崩れた：関税の実収か運賃が無い");
        Assert.Equal(got, InternationalMarket.TariffYield(w, w.Tariff), got * 1e-9);
        // 決め：歳入も支出もごくわずかな盤に、同じ清算の額だけを載せる。目標 0 なら〈目標〉の歳入は 0＝軽い財 1 つで足りる
        var b = Board(); if (foreign > 0) foreach (var r in b.Regions) if (r.IsPort) Politics.AddForeignShare(r, "イギリス", foreign);
        b.LastImportValue = w.LastImportValue / w.FxRate * b.FxRate; b.LastTariffRevenuePerClearing = got; b.Tariff = 0.2; b.Policy.TariffTarget = 0;
        Spend(b, 1e-6 * AllGoods(b)); AiTax.Decide(b, b.Policy);
        Assert.Equal(1, On(b).Count(x => x));
    }

    [Fact]
    public void T18_施行中の相続税は足りなければ1段上がり余れば1段下がり_動いた税収は率の比で数える()
    {
        World Estate(InheritanceLaw law, double dutyPerMonth) { var w = Board(); w.Inheritance = w.Policy.Inheritance = law; w.LastEstateDutyPerMonth = dutyPerMonth; return w; }
        double all = AllGoods(Board());
        // Low 2%→Mid 6%：税収は 3 倍＝増える分は今の実収の 2 倍
        World Short(double lack) { var w = Estate(InheritanceLaw.Low, all); foreach (int g in AiTax.Goods) w.SetStateMonopolyOn(g, true); Spend(w, AllGoods(w) + all + lack * all); AiTax.Decide(w, w.Policy); return w; }
        var one = Short(1.99); Assert.Equal((InheritanceLaw.Mid, 0, 0.0), (one.Policy.Inheritance, Stages(one).Sum(), one.Policy.TariffTarget));
        var more = Short(2.01); Assert.Equal(InheritanceLaw.Mid, more.Policy.Inheritance); Assert.True(Stages(more).Sum() + (more.Policy.TariffTarget > 0 ? 1 : 0) > 0, "相続税だけでは足りないのに、ほかの税が動かない");
        // 余る：1 段だけ・施行が追い付くまで目標は 2 段離れない
        var rich = Estate(InheritanceLaw.Mid, 0.1 * all); Spend(rich, 0.01 * all); rich.SetTreasuryRaw(500 * all);
        AiTax.Decide(rich, rich.Policy); Assert.Equal(InheritanceLaw.Low, rich.Policy.Inheritance);
        AiTax.Decide(rich, rich.Policy); Assert.Equal(InheritanceLaw.Low, rich.Policy.Inheritance);
    }

    [Fact]
    public void T12_国庫が5か月分在る国債の国は税を半分にしても借入の門が閉じない()
    {
        var w = Board(); double rev = AllGoods(w);
        w.GovDebt = new MoneyStock(100 * rev); w.LastRevenuePerMonth = new MoneyPerMonth(rev); w.LastInterestPerMonth = new MoneyPerMonth(0.6 * rev);
        w.SetTreasuryRaw(5 * rev); w.Mobilized = true; w.BorrowCooldownMonths = 0;
        Assert.True(Fiscal.BorrowGateOpen(w, w.Coef));
        w.LastRevenuePerMonth = new MoneyPerMonth(0.5 * rev);
        Assert.True(Fiscal.BorrowGateOpen(w, w.Coef), "税を半分にしただけで借入の門が閉じた");   // 0.6÷(0.5＋5÷12)＝0.65＜0.67
        CrownParliament.SummonDelta(w, w.Coef, out double x);
        if (w.Coef.SummonParliamentRate > 0) Assert.Equal(0.6 / (0.5 + 5.0 / 12), x, 9);       // 議会の召集も同じ分母
        w.SetTreasuryRaw(0);
        Assert.False(Fiscal.BorrowGateOpen(w, w.Coef), "対照：国庫が空なら閉じる");
        w.SetTreasuryRaw(-10 * rev); w.LastRevenuePerMonth = new MoneyPerMonth(rev);
        Assert.True(Fiscal.BorrowGateOpen(w, w.Coef), "負の国庫は分母を減らさない");
    }

    [Fact]
    public void T13_助走の後は開幕の段の無い国にも専売が在り開幕の歳入が開幕の払いに届く()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789, _ => new UtilityAgent());
        var before = sim.Nations.Select(n => (Stages(n.World), n.World.Policy.TariffTarget)).ToArray();
        sim.StartWarmup();
        int others = 0, taxed = 0; var low = new List<string>();
        for (int i = 0; i < sim.Nations.Count; i++)
        {
            var w = sim.Nations[i].World;
            Assert.Equal(before[i].Item1, Stages(w)); Assert.Equal(before[i].TariffTarget, w.Policy.TariffTarget);   // 助走の間は税の目標を動かさない
            Assert.True(w.StateMonopolyTier >= w.OpeningStateMonopolyTier, $"{w.SelfPower!.Name}：開幕の段より狭まった");
            if (w.OpeningStateMonopolyTier == 0) { others++; if (On(w).Any(x => x)) taxed++; }
            double spend = AiTax.SpendingPerMonth(w).Net;
            if (!(w.LastRevenuePerMonth.Value >= 0.9 * spend)) low.Add($"{w.SelfPower!.Name} {w.LastRevenuePerMonth.Value / spend:F2}");
        }
        Assert.True(taxed > 0, $"開幕の段の無い国 {others} のどれにも専売が無い");
        // プレイヤーの国（助走も明けも担当の無い国）も、同じ解きで同じ高さの歳入と国庫から始まる
        var picked = sim.Nations.Where(n => n.World.OpeningStateMonopolyTier == 0 && On(n.World).Any(x => x)).Select(n => n.World.SelfPower!.Name).ToHashSet();
        var played = new MultiNationSim(WorldData.Nations(), 1789, c => picked.Contains(c.Name) ? new NullAgent() : new UtilityAgent()); played.StartWarmup();
        var ratio = new List<double>(); int same = 0; string seen = "";
        foreach (string name in picked)
        {
            var pw = played.Nations.Single(n => n.World.SelfPower!.Name == name).World; var aw = sim.Nations.Single(n => n.World.SelfPower!.Name == name).World;
            if (On(pw).Any(x => x)) same++;
            ratio.Add(pw.LastRevenuePerMonth.Value / aw.LastRevenuePerMonth.Value); seen += $"{name} 財 {On(aw).Count(x => x)}→{On(pw).Count(x => x)} 歳入 {ratio[^1]:F2} 国庫 {pw.Treasury.Value / aw.Treasury.Value:F2}／";
        }
        ratio.Sort();
        Assert.True(same >= picked.Count / 2 && same > 0, $"プレイヤーの国だけ専売の無い開幕：{seen}");   // 助走の間の AI のほかの決め（支出）の分だけ、選ぶ財の数はずれる
        Assert.True(ratio[ratio.Count / 2] is > 0.8 and < 1.25, $"プレイヤーの国の開幕の歳入が AI の国と違う：{seen}");
        output.WriteLine(seen);
        Assert.True(low.Count <= sim.Nations.Count / 10, $"開幕の歳入が払いの 0.9 倍に届かない国 {low.Count}：{string.Join("・", low)}");
    }

    [Fact]
    public void T14_専売を動かすAIの行は1か所_プレイヤーの目標は書き替えない()
    {
        // SimCore の全てのファイル：専売を書くのは定義（World）・開幕の置き（MultiNationSim）・AI の税の選び（AiTax）だけ。税の選びを呼ぶのは、助走の解き（全ての国）と AI の決めだけ
        var writes = new SortedDictionary<string, int>(StringComparer.Ordinal); var decides = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var (f, rel) in GoodIdGuardTests.CsFiles())
        {
            if (!GoodIdGuardTests.IsEngineRel(rel) || !rel.Contains(".SimCore/")) continue;
            string code = GoodIdGuardTests.StripCode(System.IO.File.ReadAllText(f)), name = rel["PriceOfBread.SimCore/".Length..];
            int n = System.Text.RegularExpressions.Regex.Matches(code, @"\bSetStateMonopoly(On|Tier)\s*\(").Count, d = System.Text.RegularExpressions.Regex.Matches(code, @"\bAiTax\.Decide\s*\(").Count;
            if (n > 0) writes[name] = n; if (d > 0) decides[name] = d;
        }
        Assert.Equal("AiTax.cs=1 MultiNationSim.cs=1 World.cs=3", string.Join(' ', writes.Select(x => $"{x.Key}={x.Value}")));
        Assert.Equal("MultiNationSim.cs=1 SelfPlay.cs=1", string.Join(' ', decides.Select(x => $"{x.Key}={x.Value}")));
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789, agentFactory: c => c.Name == NationConfig.France().Name ? new NullAgent() : new UtilityAgent());
        var w = sim.Nations[0].World; w.SelfPower!.IsPlayer = true; var p = w.Policy;
        p.PollTaxTarget = 0.123; p.LandTaxTarget = 0.234; p.IncomeTaxTarget = 0.111; p.TariffTarget = 0.077; w.SetTreasuryRaw(0);
        bool[] on = On(w);
        sim.Run(4);
        Assert.Equal((0.123, 0.234, 0.111, 0.077), (p.PollTaxTarget, p.LandTaxTarget, p.IncomeTaxTarget, p.TariffTarget)); Assert.Equal(on, On(w));
        var ai = sim.Nations[1].World; ai.SetTreasuryRaw(-100 * ai.NominalGdpPerMonth.Value);   // 対照：大きく足りない AI の英は、同じ四半期の決めで専売を選ぶ
        new UtilityAgent().DecideQuarter(ai);
        Assert.Contains(On(ai), x => x);
    }

    [Theory]
    [InlineData(0.05, 0.0, 1.0, 0.5)]
    [InlineData(0.05, 0.1, 0.7, 0.5)]    // 食の届きが錨（0.8）の下＝食の項も効く
    [InlineData(0.02, 0.3, 1.0, 0.5)]    // 錨をまたぐ
    [InlineData(0.05, 0.1, 0.7, 0.2)]    // 自然回復は 1 までの残りに比例する＝0.5 だけだと、残りと今の値を取り違えても合ってしまう
    [InlineData(0.05, 0.1, 0.7, 0.8)]
    public void T14b_暮らしの見込みは同じ落ちを入れた政治の歩みの差と一致する(double fillDrop, double foodDrop, double foodFill, double legitimacy)
    {
        (double Leg, double Loss) Run(double fill, double food)
        {
            var w = Board(); var c = w.Coef;
            c.DynMandateEmaRate = 1.0; c.LivingRefSpeed = 0; c.ConsciousnessSpeed = 0;   // 天命は 1 歩で目標へ・参照点と意識は動かさない＝1 歩の差がそのまま 1 四半期の見込み
            w.FoodFill = foodFill; w.Legitimacy = legitimacy; w.RecentRegimeChanges = 0; w.DefeatShock = 0;
            foreach (var p in w.AllPops()) { p.NeedMet = 0.7 * p.NeedTotal; p.LivingRef = 0.72; if (p.NeedTotal <= 1e-9) { p.NeedTotal = 1; p.NeedMet = 0.7; } p.Consciousness = 0.4; p.Literacy = 0.3; }
            double loss = Life(w).PerQuarter(fillDrop, foodDrop);
            foreach (var p in w.AllPops()) if (Politics.IsMassPop(p)) p.NeedMet = (0.7 - fill) * p.NeedTotal;
            w.FoodFill -= food;
            Politics.Step(w, c);
            return (w.Legitimacy, loss);
        }
        var a = Run(0, 0); var b = Run(fillDrop, foodDrop);
        Assert.True(a.Loss > 0, $"見込みが 0（{a.Loss}）");
        Assert.Equal(a.Loss, a.Leg - b.Leg, 9);
    }
}
