namespace PriceOfBread.SimCore;

/// <summary>AI の国の税の選び（四半期に 1 回・設計 root1227_taxchoice.md §3 ③・〈AI の推奨・確認待ち〉）。
/// 足すのは〈このまま 12 か月で国庫が 0 を割る〉時だけ、外すのは外しても 12 か月で備えの月数分へ戻る時だけ。足す時は、増える税収あたりに失う正統性
/// （上げる門の額＋後で下げる門の額＋暮らしから減る分）の小さい順、外す時は戻る正統性の大きい順。
/// 書くのは税の目標と専売の財だけ＝施行は法の門（Government.Step）、率は四半期に数 % ずつ付く。動かさない税の目標は、施行中の段へ置き直さない（置き直すと、付く途中の率が元の段へ丸められて永久に付かない）。
/// 値は毎回その場の盤から出す（控えを持たない）。</summary>
internal static class AiTax
{
    private static readonly PolicyAxis[] Laws = [PolicyAxis.IncomeTax, PolicyAxis.ProgressiveTax, PolicyAxis.PollTax, PolicyAxis.LandTax];
    private const int TariffAt = 4, EstateAt = 5, GoodsAt = 6;   // 候補の番号：0〜3＝税の法・4＝関税・5＝相続税・6 から＝専売の財（Goods の並び）
    /// <summary>専売にできる財（<see cref="World.StateMonopolyStepOf"/> が梯子に載せた物・財の番号の順）。</summary>
    internal static readonly int[] Goods = Enumerable.Range(0, Catalog.Goods.Length).Where(g => World.StateMonopolyStepOf[g] >= 0).ToArray();
    private static readonly TreasuryCat[] Budgeted = [TreasuryCat.Army, TreasuryCat.Navy, TreasuryCat.Admin, TreasuryCat.Education, TreasuryCat.Welfare, TreasuryCat.FactoryBuild, TreasuryCat.Subsidy];

    /// <summary>先月の支出（1 か月）。Net＝国営の損益と属国の貢納を差し引いた額・Gross＝入りを引かない総額。支払い率で切られた州の分は割り戻す＝払えなかった月に縮まない。賠償の受け取りは引かない。</summary>
    internal static (double Net, double Gross) SpendingPerMonth(World w)
    {
        double r = w.FiscalFundingRatio.Value, regrow = r > 0 ? 1.0 / r : 0.0;
        double s = (w.LastInterestPerMonth + w.LastWelfareCostPerMonth + w.LastPensionCostPerMonth + w.LastColonialUpkeepPerMonth).Value
                 + w.GovDebt.Value * w.Coef.BondRepayFracPerMonth.Value
                 + Calendar.PerQuarterToPerMonth(w.LastTributeOutPerQuarter);
        double state = 0;
        foreach (var rg in w.Regions)
        {
            double cut = 0;
            foreach (var cat in Budgeted) cut += Math.Max(0, rg.StateSpent[(int)cat]);
            s += regrow * cut; state += rg.StateSpent[(int)TreasuryCat.StateFactory];
            rg.EnsureSites();
            foreach (var pr in rg.StateSites!)
                if (pr.ConstructionLeft > 0) s += Calendar.PerDayToPerMonth(pr.ConstructionPayPerDay) * World.ConstructionAfford(rg, w.Coef);
        }
        return (s + state - Calendar.PerQuarterToPerMonth(w.LastTributeInPerQuarter), s + Math.Max(0, state));
    }

    /// <summary>2 つの線。足す線＝今の歳入がこれを下回るなら 12 か月で国庫が 0 を割る・外す線＝外してもこれを割らないなら 12 か月で備え（総額の備えの月数分）へ戻る。助走の間の国庫は明けに置き直す作り物＝どちらも支出。</summary>
    internal static (double Add, double Drop) Lines(World w, double net, double gross)
        => w.WarmupFrozen ? (net, net)
         : (net - w.Treasury.Value / Fiscal.ReserveMonths, net + (w.Coef.FiscalStressBufferMonths * gross - w.Treasury.Value) / Fiscal.ReserveMonths);

    /// <summary>暮らしの見込みの盤：大衆の層ごとの〈払い 1 あたりの充足の落ち×人数〉と、天命と正統性の今の値。</summary>
    internal sealed class Living
    {
        private readonly World _w; private readonly double _want, _mass, _foodNeed, _illit, _clergy, _consc; private readonly bool _clergyModeled; private readonly double _base;
        internal readonly double[] PopWeight;                 // 層の並び（TaxScan.Pops）＝人数×充足÷払い（大衆でない層と払いの無い層は 0）
        internal readonly double[][] ClassWeight;             // 州×階級＝Σ(人数×充足)÷Σ払い（大衆の層だけ）
        internal readonly double SpendWeight, SavingWeight;   // 払い 1 を皆の買い物の割合で負う時と、貯蓄の割合で負う時の重み

        internal Living(World w, Fiscal.TaxScan scan)
        {
            _w = w; PopWeight = new double[scan.Pops.Count]; ClassWeight = new double[w.Regions.Count][];
            double paidAll = 0, savAll = 0, spend = 0, sav = 0; int pi = 0;
            for (int ri = 0; ri < w.Regions.Count; ri++)
            {
                var up = new double[PopClass.Count]; var dn = new double[PopClass.Count];
                foreach (var p in w.Regions[ri].Pops)
                {
                    double paid = Math.Max(0, p.PaidPerMonth.Value), held = Math.Max(0, p.Savings.Value);
                    _foodNeed += p.FoodNeed; paidAll += paid; savAll += held;
                    if (p.ClassId == PopClass.Clergy) { _clergyModeled = true; _clergy += p.Size; }
                    if (Politics.IsMassPop(p))
                    {
                        _mass += p.Size;
                        if (paid > 0)
                        {
                            double fill = p.Size * p.NeedFill;
                            PopWeight[pi] = fill / paid; up[p.ClassId] += fill; dn[p.ClassId] += paid;
                            spend += fill; sav += held * (fill / paid);
                        }
                    }
                    pi++;
                }
                for (int k = 0; k < up.Length; k++) up[k] = dn[k] > 0 ? up[k] / dn[k] : 0;
                ClassWeight[ri] = up;
            }
            SpendWeight = paidAll > 0 ? spend / paidAll : 0; SavingWeight = savAll > 0 ? sav / savAll : 0;
            var (conscSum, sizeSum) = Politics.ConsciousnessSum(w); _consc = sizeSum > 1e-9 ? conscSum / sizeSum : 0; _illit = PoliticalQuantities.IlliterateShare(w); _want = Politics.AvgMassLivingWant(w);
            _base = Politics.LegitimacyFlowAt(w, w.Coef, _want, w.FoodFill, _illit, _clergyModeled, _clergy, _consc);
        }

        /// <summary>大衆の充足の平均が fillDrop 落ち（負＝戻る）、国の食の届きが foodDrop 落ちた時に、慣れるまで（1÷LivingRefSpeed 四半期）に失う正統性。</summary>
        internal double Loss(double fillDrop, double foodDrop) => PerQuarter(fillDrop, foodDrop) / _w.Coef.LivingRefSpeed;
        internal double PerQuarter(double fillDrop, double foodDrop)
            => _base - Politics.LegitimacyFlowAt(_w, _w.Coef, _want + fillDrop, _w.FoodFill - foodDrop, _illit, _clergyModeled, _clergy, _consc);
        /// <summary>重みつきの和（人数×充足の落ち）から、大衆の充足の平均の落ちへ。</summary>
        internal double Mean(double weighted) => _mass > 0 ? weighted / _mass : 0;
        /// <summary>食の量から、国の食の届きへ。</summary>
        internal double FoodShare(double quantity) => _foodNeed > 0 ? quantity / _foodNeed : 0;
    }

    /// <summary>1 つの候補。Plan＝〈目標〉の歳入で動く額・Now＝〈今〉の歳入で動く額・Score＝動く税収 1 あたりの正統性（足す時は失う分・外す時は戻る分）・Burden＝税収 1 あたりの大衆の充足の落ち（Score が同じ時の順）。</summary>
    internal readonly record struct Option(int Id, double Plan, double Now, double Score, double Burden);

    /// <summary>専売の財ごとの 1 か月の入りの見込み（先月に家計が買った量×州の値段×標準の率×(1−漏れ)）と、大衆の充足と食の届きの落ち。上乗せで買う量が減る分は数えない。</summary>
    internal static (double Income, double Fill, double Food)[] Monopoly(World w, Living live)
    {
        var x = new (double Income, double Fill, double Food)[Goods.Length];
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri]; double net = EconomyStep.StateMonopolyNet(r, w.Coef, w.Coef.StateMonopolyMargin); var weight = live.ClassWeight[ri];
            for (int k = 0; k < Goods.Length; k++)
            {
                int gi = Goods[k];
                if (gi >= r.Markets.Length || r.Markets[gi].PopBought is not { } bought) continue;
                double q = 0, fill = 0, unit = r.Markets[gi].Price * net;
                for (int ci = 0; ci < bought.Length; ci++) { q += bought[ci]; if (ci < weight.Length) fill += bought[ci] * weight[ci]; }
                x[k].Income += q * unit; x[k].Fill += fill * unit; x[k].Food += q * net * Math.Max(0, Catalog.Goods[gi].Nutrition);
            }
        }
        for (int k = 0; k < x.Length; k++) x[k] = (x[k].Income, live.Mean(x[k].Fill), live.FoodShare(x[k].Food));
        return x;
    }

    /// <summary>1 回の決め。<paramref name="p"/>＝その国の目標。助走の間は開幕の盤の解きとして全ての国に（<see cref="MultiNationSim.WarmupEconomy"/>）、明けてからは AI の国だけが決めの中で呼ぶ。</summary>
    internal static void Decide(World w, NationPolicy p)
    {
        if (!w.FiscalEnabled) return;
        var c = w.Coef;
        bool warm = w.WarmupFrozen;   // 助走の間は法が動かない＝動かすのは専売の財だけ
        var (net, gross) = SpendingPerMonth(w);
        var (add, drop) = Lines(w, net, gross);

        var scan = Fiscal.TaxScan.Of(w, c); var live = new Living(w, scan); int scans = 2;
        double[] rate = [w.TaxRate.Value, w.ProgressiveTax, w.PollTax, w.LandTax];
        double[] goal = [p.IncomeTaxTarget, p.ProgressiveTaxTarget, p.PollTaxTarget, p.LandTaxTarget];
        var stage = new int[Laws.Length]; var cur = new int[Laws.Length]; var full = new double[Laws.Length];   // 目標の段・施行中の段・目標の段の率（施行が寄る先）
        for (int i = 0; i < Laws.Length; i++) { stage[i] = Government.TaxStage(Laws[i], goal[i]); cur[i] = Government.TaxStage(Laws[i], rate[i]); full[i] = Government.TaxValue(Laws[i], stage[i]); }
        double Direct(double[] at, double[]? by = null) { scans++; var (a, b, d, e) = Fiscal.ForecastTax(w, c, scan, at[0], at[1], at[2], at[3], by); return a + b + d + e; }
        double Swapped(double[] at, int i, double v, double[]? by = null) { double keep = at[i]; at[i] = v; double y = Direct(at, by); at[i] = keep; return y; }

        double tariffGoal = Government.Q5(p.TariffTarget), tariffBase = InternationalMarket.TariffYield(w, 1.0);   // 率 1 の時の入り＝0〜1 の間は率に比例する
        var mono = Monopoly(w, live); var on = new bool[Goods.Length]; double monoNow = 0;
        for (int k = 0; k < on.Length; k++) if (on[k] = w.StateMonopolyMargins[Goods[k]] > 1e-9) monoNow += mono[k].Income;
        double fixedIncome = w.LastTariffRevenuePerClearing + w.LastEstateDutyPerMonth + monoNow;
        double directNow = Direct(rate), now = directNow + fixedIncome, plan = now, directFull = directNow;
        double[] by0 = warm ? [] : new double[scan.Pops.Count], by1 = warm ? [] : new double[scan.Pops.Count];   // 層ごとの払い（目標の段の全部が付いた時・1 段動かした時）
        if (!warm) { directFull = Direct(full, by0); plan = directFull + fixedIncome + InternationalMarket.TariffYield(w, tariffGoal) - InternationalMarket.TariffYield(w, w.Tariff); }
        double now0 = now, plan0 = plan;

        PolicyPreferences.Profile? shared = null;
        double Off(PolicyAxis a, int from, double width) => Government.GateInfo(w, a, false, from, ref shared).Cost * width;   // 後で下げる時に払う額＝門の額×幅
        var options = new List<Option>(); var changed = new List<int>();
        void Take(int id, bool up)
        {
            changed.Add(id); int d = up ? 1 : -1;
            if (id >= GoodsAt) { on[id - GoodsAt] = up; return; }
            if (id < TariffAt) stage[id] += d;
            else if (id == TariffAt) p.TariffTarget = Math.Max(0, p.TariffTarget + d * Government.SliderStep);
            else p.Inheritance = (InheritanceLaw)((int)p.Inheritance + d);
        }
        double low = Math.Min(now, plan);
        if (low < add)
        {
            for (int k = 0; k < Goods.Length; k++)
                if (!on[k] && mono[k].Income > 0) options.Add(new(GoodsAt + k, mono[k].Income, mono[k].Income, live.Loss(mono[k].Fill, mono[k].Food) / mono[k].Income, mono[k].Fill / mono[k].Income));
            if (!warm)
            {
                void Law(int id, double y, double fill, double gateUp, double gateDown) { if (y > 0) options.Add(new(id, y, 0, (gateUp + gateDown + live.Loss(fill, 0)) / y, fill / y)); }
                for (int i = 0; i < Laws.Length; i++)
                {
                    if (stage[i] >= Government.TaxLawStages || stage[i] > cur[i]) continue;   // 施行中の段より 2 段上は置かない
                    var q = Government.StepInfo(w, Laws[i], true, stage[i] + 1, ref shared);
                    if (!q.Ok) continue;                                                      // 門で断られる段は飛ばす
                    Array.Clear(by1);
                    double y = Swapped(full, i, Government.TaxValue(Laws[i], stage[i] + 1), by1) - directFull, fill = 0;
                    for (int k = 0; k < by1.Length; k++) fill += (by1[k] - by0[k]) * live.PopWeight[k];
                    Law(i, y, live.Mean(fill), q.Total, Off(Laws[i], stage[i], Government.TaxLawTop(Laws[i]) / Government.TaxLawStages));
                }
                if (tariffGoal < 1.0 && tariffGoal <= Government.Q5(w.Tariff) + 1e-9 && Government.StepInfo(w, PolicyAxis.Tariff, true, 1, ref shared) is { Ok: true } tq)
                {
                    double y = Government.SliderStep * tariffBase;
                    Law(TariffAt, y, live.Mean(y * live.SpendWeight), tq.Total * (Government.SliderStep / Government.TariffScreenStep), Off(PolicyAxis.Tariff, 0, Government.SliderStep));
                }
                if (EstateStep(w, p, true) is var estate && estate > 0 && Government.GateInfo(w, PolicyAxis.Inheritance, true, (int)p.Inheritance + 1, ref shared) is { Ok: true } eq)
                    Law(EstateAt, estate, live.Mean(estate * live.SavingWeight), eq.Cost, Off(PolicyAxis.Inheritance, (int)p.Inheritance, 1.0));
            }
            options.Sort((a, b) => a.Score != b.Score ? a.Score.CompareTo(b.Score) : a.Burden != b.Burden ? a.Burden.CompareTo(b.Burden) : a.Id.CompareTo(b.Id));
            foreach (var o in options) { if (plan >= add) break; Take(o.Id, true); plan += o.Plan; now += o.Now; }
            foreach (var o in options) { if (now >= add) break; if (o.Id < GoodsAt || on[o.Id - GoodsAt]) continue; Take(o.Id, true); plan += o.Plan; now += o.Now; }   // 税が付くまでの差は財で埋める
        }
        else if (low > drop)
        {
            int kept = warm ? w.OpeningStateMonopolyTier : 0;   // 助走の間は、開幕の段より狭めない
            for (int k = 0; k < Goods.Length; k++)
                if (on[k] && World.StateMonopolyStepOf[Goods[k]] >= kept && mono[k].Income > 0)
                    options.Add(new(GoodsAt + k, mono[k].Income, mono[k].Income, -live.Loss(-mono[k].Fill, -mono[k].Food) / mono[k].Income, mono[k].Fill / mono[k].Income));
            if (!warm)
            {
                void Law(int id, double y, double yNow, double fill, double gate) { if (y > 0) options.Add(new(id, y, yNow, (-live.Loss(-fill, 0) - gate) / y, fill / y)); }
                for (int i = 0; i < Laws.Length; i++)
                {
                    if (stage[i] <= 0 || stage[i] < cur[i]) continue;   // 施行中の段より 2 段下は置かない（門の整形が 1 段下へ書き戻す＝外していないのに外した事になる）
                    var q = Government.StepInfo(w, Laws[i], false, stage[i] - 1, ref shared);
                    if (!q.Ok) continue;
                    double to = Government.TaxValue(Laws[i], stage[i] - 1), fill = 0; Array.Clear(by1);
                    double y = directFull - Swapped(full, i, to, by1), yNow = rate[i] > to ? directNow - Swapped(rate, i, to) : 0;
                    for (int k = 0; k < by1.Length; k++) fill += (by0[k] - by1[k]) * live.PopWeight[k];
                    Law(i, y, yNow, live.Mean(fill), q.Total);
                }
                if (tariffGoal > 0 && Government.StepInfo(w, PolicyAxis.Tariff, false, 0, ref shared) is { Ok: true } tq)
                {
                    double y = Government.SliderStep * tariffBase;
                    Law(TariffAt, y, Math.Clamp(w.Tariff - (tariffGoal - Government.SliderStep), 0, Government.SliderStep) * tariffBase, live.Mean(y * live.SpendWeight), tq.Total * (Government.SliderStep / Government.TariffScreenStep));
                }
                if (EstateStep(w, p, false) is var estate && estate > 0 && Government.GateInfo(w, PolicyAxis.Inheritance, false, (int)p.Inheritance - 1, ref shared) is { Ok: true } eq)
                    Law(EstateAt, estate, estate, live.Mean(estate * live.SavingWeight), eq.Cost);
            }
            options.Sort((a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.Burden != b.Burden ? b.Burden.CompareTo(a.Burden) : a.Id.CompareTo(b.Id));
            foreach (var o in options)
            {
                // 戻る正統性より下げる門の額が大きい税は、普段は下げない。ほかに外す物が無く、国庫が備えを超え、下げた後の歳入がまだ支出以上なら、損の一番小さい 1 本だけを 1 段下げる（片方向の錠にしない）
                if (o.Score < 0 && (changed.Count > 0 || !(w.Treasury.Value > c.FiscalStressBufferMonths * gross) || !(now - o.Now >= net))) break;
                if (Math.Min(now - o.Now, plan - o.Plan) < drop) continue;
                Take(o.Id, false); plan -= o.Plan; now -= o.Now;
            }
        }
        for (int i = 0; i < Laws.Length; i++)
        {
            if (!changed.Contains(i)) continue;   // 動かさない税の目標は残す
            double v = Government.TaxValue(Laws[i], stage[i]);
            switch (i) { case 0: p.IncomeTaxTarget = v; break; case 1: p.ProgressiveTaxTarget = v; break; case 2: p.PollTaxTarget = v; break; default: p.LandTaxTarget = v; break; }
        }
        for (int k = 0; k < Goods.Length; k++) w.SetStateMonopolyOn(Goods[k], on[k]);
        w.Cost[CostLedger.AiTaxPops] += (long)scans * scan.Pops.Count;   // 計算量の台帳：税の見込みと暮らしの盤が見た層
        if (Instruments.On) Instruments.TaxPick(w, net, gross, add, drop, now0, plan0, now, plan, monoNow, monoNow + mono.Select((m, k) => changed.Contains(GoodsAt + k) ? (on[k] ? m.Income : -m.Income) : 0).Sum(), changed, low < add);
    }

    /// <summary>相続税の段を 1 つ動かした時に動く税収。元（死者の貯蓄の月の流れ）は実収÷率で読む＝施行していない国では分からないので 0（自分からは始めない）。</summary>
    private static double EstateStep(World w, NationPolicy p, bool up)
    {
        double rate = Government.InheritanceRate(w.Inheritance);
        if (!(rate > 0) || !(w.LastEstateDutyPerMonth > 0)) return 0;
        int from = (int)p.Inheritance, to = from + (up ? 1 : -1);
        if (to < 0 || to > (int)InheritanceLaw.All || (up ? from > (int)w.Inheritance : from < (int)w.Inheritance)) return 0;   // 施行中の段から 2 段離さない
        return w.LastEstateDutyPerMonth / rate * Math.Abs(Government.InheritanceRate((InheritanceLaw)to) - Government.InheritanceRate((InheritanceLaw)from));
    }
}
