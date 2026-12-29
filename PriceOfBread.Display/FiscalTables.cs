namespace PriceOfBread.SimCore.Display;

/// <summary>財政の表が読む標本（App が四半期と月の境で採る差分）。教育費・専売益・外資の流れの実績は州の累積の差分＝今の盤面からは導けないので、採る側（App）が渡す。
/// <see cref="LedgerDiff"/>＝国庫の台帳の月の差分（<see cref="TreasuryCat"/> の添字）。</summary>
public sealed record FiscalFlows(double EduMonthly, double StateMonopolyMonthly, double ForeignInMonthly, double ForeignOutMonthly, IReadOnlyList<double> LedgerDiff)
{
    public static FiscalFlows Zero { get; } = new(0, 0, 0, 0, []);
}

/// <summary>予算の表の 1 行（支出か収入の 1 項）。<see cref="Forecast"/>＝予測（目標の段ベース）・<see cref="Actual"/>＝実効（今いま実際に流れている額）。
/// <see cref="Stage"/>＝その項の段の押し釦（無ければ <see cref="StageCell.None"/>）。<see cref="Tip"/>＝項の名前にカーソルを合わせた時の文。
/// <see cref="NoForecast"/>＝予測を出さない項（実績だけの項）。<see cref="NoAmounts"/>＝金額を出さない項。</summary>
public sealed record BudgetLine(string Key, string Name, double Forecast, double Actual, StageCell Stage, string? Tip, bool NoForecast = false, bool NoAmounts = false, bool Total = false);

/// <summary>予算の予想（支出と収入の項・合計）。<see cref="FiscalTables.Budget"/> が盤面を読んで組む。</summary>
public sealed record BudgetResult(IReadOnlyList<BudgetLine> Spend, IReadOnlyList<BudgetLine> Income,
    double SpendForecast, double SpendActual, double IncomeForecast, double IncomeActual)
{
    public static BudgetResult Empty { get; } = new([], [], 0, 0, 0, 0);
    /// <summary>予測の収支（収入−支出）。</summary>
    public double BalanceForecast => IncomeForecast - SpendForecast;
    /// <summary>実績の収支（入った額−払った額）＝国庫の台帳の収支＝ヘッダーの国庫の月の増減。</summary>
    public double BalanceActual => IncomeActual - SpendActual;
}

/// <summary>金融の表の 1 行（名前・値の文字・段の押し釦）。</summary>
public sealed record FinanceLine(string Key, string Name, string Value, StageCell Stage, string? Tip);

/// <summary>国債と外資信用の表の 1 行。</summary>
public sealed record DebtLine(string Key, string Group, string Name, string Value);

/// <summary>財政と貨幣のページの表（設計 §3-3）。支出・収入・国庫の台帳・金融・国債と外資信用。
/// 予測と実効の額は旧 App の予算予想（<c>UpdateForecast</c>）を本体の目録へ移した物＝式は同じ（税の予想は <see cref="Fiscal.ForecastTax"/>・軍事費の器は <see cref="Military.EnvelopeAt"/> ほか全てエンジンの 1 本を読む）。
/// 盤面は読むだけ（書き込みは段の押し釦を押した時だけ。行き先は <see cref="NationPolicy"/> の目標の欄・技師の招聘の段だけは <see cref="World.EngineerInviteFrac"/>）・状態を持たない。</summary>
public static class FiscalTables
{
    /// <summary>関税の上限（下限は <see cref="Coefficients.TariffFloor"/>・負＝ダンピング）。</summary>
    public const double TariffCeil = 0.75;
    /// <summary>政策金利の上限（(2379) 名簿 360：0.5→1.0＝AI の目標は 0〜約 0.95 まで動き本体は 0〜1 を受ける＝プレイヤーだけ 0.5 で止めない）。</summary>
    public const double InterestCeil = 1.0;
    private const int LeverStages = 4;   // レバーの段の区間数（ボタンは 5 個）

    // ===== レバーの 5 段（法ではない 4 本＝行政費・技師の招聘・関税・政策金利）=====

    /// <summary>レバーの 5 段。値＝そのレバー自身の下限と上限を 4 等分してエンジンの 0.05 格子へ乗せた 5 点。最上段も数（B31）。
    /// 現在段＝施行値・目標段＝目標値の写像（税の段と同じ）。新しい上限・下限は作らない。</summary>
    /// <param name="names">段の名（5 個）。無ければ割合の文字。無次元の値を百分率で出さない行（政策金利）が渡す。</param>
    /// <param name="offGridDark">真＝段の値の格子に乗らない値（開幕の技師の招聘 8% など）は最寄りの段を光らせず、どの段も光らせない（−1）。</param>
    private static StageCell Lever(World w, string title, double lo, double hi, Func<double> cur, Func<double> tgt, Action<double> set, string[]? names = null, bool offGridDark = false, bool highFirst = false)
    {
        // highFirst＝高い値の段を左に置く（政策金利＝大幅引締が左・作者 2026-12-16）。段の番号を裏返すだけで、段の値は同じ式
        double Value(int k) => Government.Q5(lo + (hi - lo) * (highFirst ? LeverStages - k : k) / (double)LeverStages);
        int Low(double v) => !(hi - lo > 1e-9) ? 0 : Math.Clamp((int)Math.Round((v - lo) / (hi - lo) * LeverStages, MidpointRounding.AwayFromZero), 0, LeverStages);   // 否定形＝NaN/退化した幅は最下段へ
        int Nearest(double v) => highFirst ? LeverStages - Low(v) : Low(v);
        int Stage(double v) { int k = Nearest(v); return offGridDark && !(Math.Abs(v - Value(k)) < 1e-6) ? -1 : k; }
        var labels = new string[LeverStages + 1];
        for (int i = 0; i < labels.Length; i++) labels[i] = names is not null ? names[i] : DisplayFormat.Share(Value(i));   // 割合の段は最後も数（行政費・近代化投資は 100%・関税は 75%）
        return StageGate.Make(w, null, title, labels, 0, () => Stage(cur()), () => Stage(tgt()), v => set(Value(v)));
    }

    /// <summary>技師の招聘の 5 段（0・5・10・15・20%）の格子に乗らない値か（開幕の 8% など）。乗らない値は段を光らせず、名に値を添える。</summary>
    private static bool OffGrid(double v) => !(v > -1e-6 && v < EngineerInviteTop + 1e-6 && Math.Abs(v / EngineerInviteStep - Math.Round(v / EngineerInviteStep)) < 1e-6);

    /// <summary>技師の招聘の段の上端（画面と遊ぶ道具の置ける段の並びの端。AI の値を切る上限ではない）。段は 0・5・10・15・20%。</summary>
    public const double EngineerInviteTop = 0.20;
    private const double EngineerInviteStep = EngineerInviteTop / LeverStages;

    /// <summary>遊ぶ道具の命令を最寄りの段の値へ丸める（画面の段ボタンと同じ 5 点・端の外は端・NaN は呼び手が先に断る）。</summary>
    public static double EngineerInviteNearestStage(double v)
    {
        double k = Math.Clamp(Math.Round(v / EngineerInviteStep, MidpointRounding.AwayFromZero), 0, LeverStages);
        return Government.Q5(EngineerInviteTop * k / LeverStages);
    }

    /// <summary>政策金利の 5 段の名（締める方から＝左が高い金利・作者 2026-12-16「大幅引締-引締-中立-緩和-大幅緩和の並びに」）。</summary>
    private static readonly string[] RateStageNames = ["大幅引締", "引締", "中立", "緩和", "大幅緩和"];

    /// <summary>段の名（段の外は「—」）。</summary>
    private static string StageName(StageCell st, int level) => level - st.LevelBase >= 0 && level - st.LevelBase < st.Labels.Count ? st.Labels[level - st.LevelBase] : DisplayFormat.NoValue;

    private static StageCell FiscalStageOf(World w, string key) => StageGate.Of(w, FiscalCatalog.Stages.First(s => s.Key == key));

    // ===== 予算（支出と収入）=====

    /// <summary>予算の予想。目標（段で置いた値）と今の人口の状態で組む予測と、エンジンが書く実績の診断を読む実効を、項ごとに並べる。</summary>
    public static BudgetResult Budget(World w, FiscalFlows f)
    {
        var c = w.Coef;
        // 税の予想の 4 列はエンジンの徴税の走査と同じ査定の関数を目標の率で呼ぶ（課税への同意・身分の免税・前の月の所得・国庫へ届く割合・仲介者の取り分・払える割合・犯罪者の除外）
        var (gIncome, gProg, gPoll, gLand) = Fiscal.ForecastTax(w, c, w.Policy.IncomeTaxTarget, w.Policy.ProgressiveTaxTarget, w.Policy.PollTaxTarget, w.Policy.LandTaxTarget);
        double net = gIncome + gProg + gPoll + gLand;
        // 関税：直近の貿易額（世界価格建て＝金建て・清算 1 回＝1 か月）を為替で割って自国の通貨にし、率を掛ける（清算の関税・財政の見込みと同じ換算）。正＝輸入関税収入／負＝輸出補助（ダンピング＝コスト）
        double tImpVal = w.LastImportValue / w.FxRate, tExpVal = w.LastExportValue / w.FxRate;
        double TariffRev(double rate) => (rate >= 0 ? tImpVal : tExpVal) * rate;
        double tariffGross = TariffRev(w.Policy.TariffTarget);
        double interest = Fiscal.InterestClaim(w, Fiscal.CouponAfterRollover(w, c)).Interest;
        // 軍事費の器（段×器の割合×使える歳入＋戦時段の割合×借入の余地）から兵士の給与の請求を引いた残り＝装備の上限（エンジンの Military.EnvelopeAt と同じ 1 本）
        double mil = Military.MonthlyClaimForecast(w, c, Government.MilitaryTotalTarget(w, w.Policy));   // (2234) 給与＋陸＋海＋幹部（本体と同じ割り当て・旧は枠の全額）
        double budgetBase = net + Math.Max(0, tariffGross) + f.StateMonopolyMonthly;   // 基数＝税＋正の関税＋専売の益（Fiscal.Step の budgetBase と同じ）
        double admin = c.AdminBudgetFrac.Value * w.Policy.AdminSpendingTarget * budgetBase * Fiscal.AdminDistanceMean(w);
        // 実績の行政費には上下水道の払いが入っている＝見込みにも足す（月初の決算と同じ関数・先月の歳入の所だけ見込みの歳入に替える。国庫が溜まりの線を超える月だけ、線の兵の給与の分が違う＝決算は給与の請求を 0 に戻してから線を引き、ここは先月の給与の請求で引く）
        double nationPop = w.TotalPopulation, spendable = w.SpendableRevenueOf(budgetBase);
        foreach (var rg in w.Regions) admin += Fiscal.WaterBudget(w, rg, w.Policy.AdminSpendingTarget, spendable, nationPop);
        // 社会保障と年金は同じ法の段＝目標を本体と同じ丸めで段に直し、両方へ渡す
        var socialLaw = Government.SocialSecurityTargetLaw(w.Policy);
        var relief = Fiscal.Relief(w, c, socialLaw);   // (2277) 本体（Simulation）と同じ 1 本・目標の段で
        double medicine = 0;   // 薬代の肩代わり（実績の区分に入っている）＝薬を買った量×値段×(1＋専売＋流通の上乗せ)×最大の割合×目標の段÷最大の段
        foreach (var rg in w.Regions)
        {
            var mk = rg.Markets[Catalog.MedicineId];
            if (mk.PopBought is not { } pb) continue;
            double bought = 0; foreach (var q in pb) bought += q;
            var (stateMonop, distM, _, _) = EconomyStep.BuyerWedge(rg, c, Catalog.MedicineId, false);   // 上乗せは買い手の払いと同じ 1 本（専売の漏れを含む）
            medicine += bought * mk.Price * (1 + stateMonop + distM);
        }
        medicine *= c.InsuranceCoverageMax.Value * (int)socialLaw / (double)Government.SocialSecurityMaxLevel;
        double wel = relief.WelfareClaim + medicine;
        double pen = relief.PensionClaim;
        double ind = Calendar.PerQuarterToPerMonth(w.EngineerInvitePlanned());   // 予測＝枠×招聘へ回す割合（実際に払う額の上の端・来る技師が少なければ実際は小さい）

        // 実績＝国庫の台帳の月の差分（実際に払った額・入った額）。税の 4 行だけは種類ごとの実際の税収（台帳では税収の 1 区分）
        // 相続税の実績は台帳の「その他の収入」の中にある＝台帳が立っている間はその月の差分を超えない（月のずれで負の行を作らない）
        double aEstate = f.LedgerDiff.Any(x => x != 0) ? Math.Min(w.LastEstateDutyPerMonth, Math.Max(0, LedgerOf(f, TreasuryCat.OtherIn))) : w.LastEstateDutyPerMonth, estRateNow = Government.InheritanceRate(w.Inheritance), estRateTgt = Government.InheritanceRate(w.Policy.Inheritance);
        double aIncome = w.LastTaxIncomePerMonth.Value, aProg = w.LastTaxProgressivePerMonth.Value, aPoll = w.LastTaxPollPerMonth.Value, aLand = w.LastTaxLandPerMonth.Value;
        // 4 行の実績は最後の月の値。台帳の差が月の差（画面の呼び手＝月の境ごとに 1 か月の差）なら台帳の税との比はほぼ 1。何か月かの平均を渡す呼び手（試験の盤）は単位を揃えて渡す
        //   台帳が立っている間は、台帳の税を最後の月の 4 つの比で分ける
        //   （和が 0 の時は 4 行を 0 にし、台帳の税は下の「その他」へ畳む）。台帳がまだ立っていない間は最後の月の値のまま
        if (f.LedgerDiff.Any(x => x != 0))
        {
            double taxSum = aIncome + aProg + aPoll + aLand, taxLedger = LedgerOf(f, TreasuryCat.Tax);
            if (taxSum > 0) { double k = taxLedger / taxSum; aIncome *= k; aProg *= k; aPoll *= k; aLand *= k; }
            else { aIncome = 0; aProg = 0; aPoll = 0; aLand = 0; }
        }
        double Paid(TreasuryCat cat) => -LedgerOf(f, cat);   // 支出側の払った額（出る＝負なので反転）
        double In(TreasuryCat cat) => LedgerOf(f, cat);      // 収入側の入った額

        double colonialUp = (w.LastColonialUpkeepPerMonth * w.FiscalFundingRatio).Value;
        double tribOut = Calendar.PerQuarterToPerMonth(w.LastTributeOutPerQuarter * w.FiscalFundingRatio.Value);
        double tribIn = Calendar.PerQuarterToPerMonth(w.LastTributeInPerQuarter);

        string indTip;
        {
            var (trad, modern, mass) = InterestGroups.Blocs(w);
            double tot = trad + modern + mass; double tradShare = tot > 1e-9 ? trad / tot : 0;
            indTip = $"旧体制の反対 -{DisplayFormat.Share(Math.Min(1.0, c.EngineerInviteOldGuardResist * tradShare))}　旧支配層の政治力 {DisplayFormat.Share(tradShare)}";
        }
        string adminTip = $"行政力　{DisplayFormat.Share(w.AdminEfficiency)}\n行政費　目標 {DisplayFormat.Share(w.Policy.AdminSpendingTarget)}　実効 {DisplayFormat.Share(w.AdminSpending)}"
            + string.Concat(PlayText.ExplainTerms(w, "AdminEfficiency").Select(t => "\n" + PlayText.SignedLine(t.Delta, t.Reason, v => DisplayFormat.Share(v))));
        string Pair(double target, double eff) => $"目標 {DisplayFormat.Share(target)}　実効 {DisplayFormat.Share(eff)}";

        BudgetLine Line(string key, string name, double fc, double ac, StageCell? st = null, string? tip = null, bool noFc = false, bool noAmounts = false)
            => new(key, name, fc, ac, st ?? StageCell.None, tip, noFc, noAmounts);

        var spend = new List<BudgetLine>
        {
            // 軍事費の段は合計だけに掛かる＝段と合計の額を 1 行に置く（陸海の内訳の行は作者指示 2026-11-23 で消した）
            Line("military", "軍事費", mil, Paid(TreasuryCat.Army) + Paid(TreasuryCat.Navy), FiscalStageOf(w, nameof(NationPolicy.MilitarySpendingTarget))),
            Line("admin", "行政費", admin, Paid(TreasuryCat.Admin), Lever(w, "行政費", 0, 1, () => w.AdminSpending, () => w.Policy.AdminSpendingTarget, v => w.Policy.AdminSpendingTarget = v), adminTip),
            Line("education", "教育費", f.EduMonthly, Paid(TreasuryCat.Education), FiscalStageOf(w, nameof(NationPolicy.EducationSpendingTarget)), PlayText.EducationSpendingText(w)),
            Line("welfare", "社会保障", wel, Paid(TreasuryCat.Welfare), StageGate.Of(w, LawCatalog.In(LawSlot.Welfare).First())),
            // 開幕の 8% は段の格子（0・5・10・15・20%）に乗らない＝どの段も光らせず、ホバーに目標と実効の本当の値を出す
            Line("engineerInvite", OffGrid(w.EngineerInviteFrac) ? $"技師の招聘 {DisplayFormat.Share(w.EngineerInviteFrac)}" : "技師の招聘", ind, Paid(TreasuryCat.EngineerInvite), Lever(w, "技師の招聘", 0, EngineerInviteTop, () => w.EngineerInviteFrac, () => w.EngineerInviteFrac, v => w.EngineerInviteFrac = v, offGridDark: true), indTip + "\n" + Pair(w.EngineerInviteFrac, w.EngineerInviteFrac)),
            Line("interest", "国債の利払い", interest, Paid(TreasuryCat.Interest)),
            Line("pension", "年金の給付", pen, Paid(TreasuryCat.Pension)),
        };
        // 予測の列を持たない項は、予測の合計に足す見込みの額を Forecast に持つ（列は隠す）
        if (colonialUp > 1e-9 || Paid(TreasuryCat.ColonialUpkeep) > 1e-9) spend.Add(Line("colonial", "植民地の維持", colonialUp, Paid(TreasuryCat.ColonialUpkeep)));   // 予測の列も出す＝見出しの予測は見える行の和（V1）
        if (tribOut > 1e-9 || Paid(TreasuryCat.TributeOut) > 1e-9) spend.Add(Line("tributeOut", "宗主への貢納", tribOut, Paid(TreasuryCat.TributeOut)));
        // 国債の元本の出入り（2026-11-11 作者指示「国債の支払いなどもここに入れる」）＝国庫の台帳の実績（月の差分）をそのまま読む
        double repay = Paid(TreasuryCat.DebtRepay), borrow = In(TreasuryCat.Borrow);
        spend.Add(Line("debtRepay", "国債の償還", 0, Math.Max(0, repay), noFc: true));   // 起債と対で常に出す（B30）
        // 民間の外資の流れ（流入・流出）は国庫に入らない＝この表には置かない（国債と外資信用の表へ・V1）

        var income = new List<BudgetLine>
        {
            Line("incomeTax", "所得税", gIncome, aIncome, FiscalStageOf(w, nameof(NationPolicy.IncomeTaxTarget)), Pair(w.Policy.IncomeTaxTarget, w.TaxRate.Value)),
            Line("progressiveTax", "累進課税", gProg, aProg, FiscalStageOf(w, nameof(NationPolicy.ProgressiveTaxTarget)), Pair(w.Policy.ProgressiveTaxTarget, w.ProgressiveTax)),
            Line("pollTax", "人頭税", gPoll, aPoll, FiscalStageOf(w, nameof(NationPolicy.PollTaxTarget)), Pair(w.Policy.PollTaxTarget, w.PollTax)),
            Line("landTax", "土地税", gLand, aLand, FiscalStageOf(w, nameof(NationPolicy.LandTaxTarget)), Pair(w.Policy.LandTaxTarget, w.LandTax)),
            // 相続税：実績＝エンジンが書く今月の相続の移転（台帳では「その他の収入」の区分＝下の台帳の行から同じ額を引く）。
            //   予測＝実績×（目標の率÷今の率）。今の率が 0 の間は額の素（亡くなった人の貯蓄）を読む口が無い＝予測の列は空ける
            Line("estateDuty", "相続税", estRateNow > 0 ? aEstate * estRateTgt / estRateNow : 0, aEstate, StageGate.Of(w, LawCatalog.In(LawSlot.Estate).First()), noFc: !(estRateNow > 0) && estRateTgt > 0),
            // 専売に率のレバーは無い（材を選ぶのみ＝生産ページの財ごと）。ここは対象の広さ・実効率・実績
            Line("monopoly", "専売", f.StateMonopolyMonthly, In(TreasuryCat.StateMonopoly), tip: $"負担 {DisplayFormat.Share(w.StateMonopolyBreadth)}　実効 {DisplayFormat.Share(w.StateMonopolyBreadth * c.StateMonopolyMargin)}"),
            Line("tariff", "関税", tariffGross, In(TreasuryCat.Tariff),
                 Lever(w, "関税", c.TariffFloor, TariffCeil, () => w.Tariff, () => w.Policy.TariffTarget, v => w.Policy.TariffTarget = Math.Clamp(v, c.TariffFloor, TariffCeil)),
                 Pair(w.Policy.TariffTarget, w.Tariff)),
        };
        if (tribIn > 1e-9 || In(TreasuryCat.TributeIn) > 1e-9) income.Add(Line("tributeIn", "属国からの貢納", tribIn, In(TreasuryCat.TributeIn)));
        income.Add(Line("debtBorrow", "国債の起債", 0, Math.Max(0, borrow), noFc: true));   // 償還と対で常に出す・外資の流入（民間）とは別の量（B30）

        // 台帳の区分のうち上の行に属さない物（工場の建設・補助金・戦費など）は、0 でない時だけ行を足す＝実績の合計が台帳と同じ物を数える
        var covered = new HashSet<TreasuryCat> { TreasuryCat.Army, TreasuryCat.Navy, TreasuryCat.Admin, TreasuryCat.Education, TreasuryCat.Welfare, TreasuryCat.EngineerInvite, TreasuryCat.Interest,
            TreasuryCat.Pension, TreasuryCat.ColonialUpkeep, TreasuryCat.TributeOut, TreasuryCat.DebtRepay, TreasuryCat.Tax, TreasuryCat.StateMonopoly, TreasuryCat.Tariff, TreasuryCat.TributeIn, TreasuryCat.Borrow };
        foreach (var item in FiscalCatalog.Items)
        {
            if (covered.Contains(item.Cat)) continue;
            double d = LedgerOf(f, item.Cat);
            if (item.Cat == TreasuryCat.OtherIn && f.LedgerDiff.Any(x => x != 0)) d -= aEstate;   // 相続税は上の行が出す（同じ額を 2 度数えない・台帳がまだ立っていない間は引かない）
            if (!(Math.Abs(d) >= 50.0)) continue;   // 表示の解像度（£0.1k 刻み）で 0 になる額は行にしない（下の「その他」へ畳む）
            if (item.Cat == TreasuryCat.WarCost && d > 0) income.Add(Line("reparationsIn", "賠償の受け取り", 0, d, noFc: true));   // 賠償を受け取った月は戦費の区分が正＝収入の側の行にする（戦費の行は払った額だけ）
            else if (item.Side == FiscalSide.Outlay) spend.Add(Line("cat." + item.Cat, item.Name, 0, -d, noFc: true));
            else income.Add(Line("cat." + item.Cat, item.Name, 0, d, noFc: true));
        }

        // 行にしなかった小さい区分と税の 4 行の食い違いは、台帳の収支との差として側ごとに「その他」へ畳む＝実績の合計の差が国庫の収支（台帳）と厳密に一致する（V1）
        double ActSum(List<BudgetLine> ls) => ls.Where(l => !l.NoAmounts).Sum(l => l.Actual);
        double rest = LedgerBalance(f) - (ActSum(income) - ActSum(spend));
        //   同じ側に台帳の区分の「その他の収入／その他の支出」の行が既にあれば、その行が受ける（「その他の収入」と「その他」の 2 行が並ばない・2026-11-12）
        if (f.LedgerDiff.Any(x => x != 0) && rest >= 0.5) AddRest(income, "restIn", "cat.OtherIn", rest);
        else if (f.LedgerDiff.Any(x => x != 0) && rest <= -0.5) AddRest(spend, "restOut", "cat.OtherOut", -rest);

        // 四半期に 1 回だけ動く区分（貢納の出入り）は、台帳の月の差分では払った月に 3 か月分・他の月は 0 になる＝「/月」の列の単位に合わない。
        //   行の実績は予測と同じ月あたり（直近の四半期の額÷3）で出し、均した分と実際の差は同じ側の「その他」が受ける
        //   ＝側ごとの実績の合計は国庫の台帳の額のまま（ヘッダーの収支・上の「その他」の畳みと一致を保つ）。台帳がまだ立っていない（0 のまま）時は実際の額をそのまま出す。
        if (f.LedgerDiff.Any(x => x != 0))
        {
            Smooth(spend, "tributeOut", "restOut", "cat.OtherOut", tribOut, Paid(TreasuryCat.TributeOut));
            Smooth(income, "tributeIn", "restIn", "cat.OtherIn", tribIn, In(TreasuryCat.TributeIn));
        }

        double Fc(List<BudgetLine> ls) => ls.Where(l => !l.NoAmounts && !l.NoForecast).Sum(l => l.Forecast);
        return new BudgetResult(spend, income, Fc(spend), ActSum(spend), Fc(income), ActSum(income));
    }

    /// <summary>台帳との差 <paramref name="amount"/> を側へ足す。同じ側に <paramref name="otherKey"/>（その他の収入／支出）の行があればそこへ加え、無ければ「その他」の行を作る。</summary>
    private static void AddRest(List<BudgetLine> side, string restKey, string otherKey, double amount)
    {
        int o = side.FindIndex(l => l.Key == otherKey);
        if (o >= 0) side[o] = side[o] with { Actual = side[o].Actual + amount };
        else side.Add(new BudgetLine(restKey, "その他", 0, amount, StageCell.None, null, NoForecast: true));
    }

    /// <summary>行 <paramref name="key"/> の実績を月あたりに均した額 <paramref name="avg"/> へ置き換え、実際の額 <paramref name="actual"/> との差を同じ側の <paramref name="restKey"/>（その他）へ入れる。行が無ければ何もしない。</summary>
    private static void Smooth(List<BudgetLine> side, string key, string restKey, string otherKey, double avg, double actual)
    {
        int i = side.FindIndex(l => l.Key == key);
        if (i < 0) return;
        double diff = actual - avg;
        side[i] = side[i] with { Actual = avg };
        if (!(Math.Abs(diff) >= 0.5)) { side[i] = side[i] with { Actual = actual }; return; }   // 差が表示の解像度より小さければ均さない（実際の額のまま）
        int r = side.FindIndex(l => l.Key == restKey);
        if (r < 0) r = side.FindIndex(l => l.Key == otherKey);   // 「その他」の行が無くても、同じ側に「その他の収入／支出」の行があればそこが受ける（2 行に分かれて並べない）
        if (r >= 0) side[r] = side[r] with { Actual = side[r].Actual + diff };
        else side.Add(new BudgetLine(restKey, "その他", 0, diff, StageCell.None, null, NoForecast: true));
    }

    /// <summary>国庫の台帳のその区分の月の差分（正＝入り・負＝出）。台帳がまだ立っていなければ 0。</summary>
    private static double LedgerOf(FiscalFlows f, TreasuryCat cat) => (int)cat < f.LedgerDiff.Count ? f.LedgerDiff[(int)cat] : 0;

    /// <summary>支出と収入の表の列。実績の列は国庫の台帳が書いた実際の額（支出＝払った額・収入＝入った額）。</summary>
    private static IReadOnlyList<Column<BudgetLine>> BudgetColumns(string actualName) =>
    [
        Col.Text<BudgetLine>("name", "項目", l => l.Name, l => l.Tip),
        Col.Stage<BudgetLine>("stage", "段階", l => l.Stage),
        Col.Number<BudgetLine>("forecast", "予測", Unit.MoneyPerMonth, l => l.Forecast, hide: l => l.NoAmounts || l.NoForecast),
        Col.Number<BudgetLine>("actual", actualName, Unit.MoneyPerMonth, l => l.Actual, hide: l => l.NoAmounts),
        // 予測との差＝実績−予測（外部の画面レビュー 2026-12-16「予測と実績の差を二つの列から暗算する必要がある」）。予測の無い項は出さない。外れの大きい行の色分けは閾値になるので置かない
        Col.Number<BudgetLine>("diff", "予測との差", Unit.MoneyPerMonth, l => l.Actual - l.Forecast, hide: l => l.NoAmounts || l.NoForecast),
    ];

    /// <summary>支出の表の実績の列の名。</summary>
    public const string SpendActualName = "払った額";
    /// <summary>収入の表の実績の列の名。</summary>
    public const string IncomeActualName = "入った額";

    /// <summary>支出の表（予算の予想の支出の項）。一番下の行＝合計（作者指示 2026-11-23「収入と支出の合計は一番下の行に」）。</summary>
    public static Table<BudgetLine> Spend(BudgetResult r)
        => new("fiscal.spend", "支出", Page.FiscalMoney, (_, _) => WithTotal(r.Spend, "spend.total", r.SpendForecast, r.SpendActual), l => l.Key, l => l.Name, BudgetColumns(SpendActualName), Total: l => l.Total);

    /// <summary>収入の表（予算の予想の収入の項）。一番下の行＝合計。</summary>
    public static Table<BudgetLine> Income(BudgetResult r)
        => new("fiscal.income", "収入", Page.FiscalMoney, (_, _) => WithTotal(r.Income, "income.total", r.IncomeForecast, r.IncomeActual), l => l.Key, l => l.Name, BudgetColumns(IncomeActualName), Total: l => l.Total);

    /// <summary>項の行の後に合計の行を足す（予測と実績の合計は予算の予想が数えた額そのもの＝行の足し直しはしない）。項が無ければ足さない。</summary>
    private static IReadOnlyList<BudgetLine> WithTotal(IReadOnlyList<BudgetLine> side, string key, double forecast, double actual)
        => side.Count == 0 ? side : [.. side, new BudgetLine(key, "合計", forecast, actual, StageCell.None, null, Total: true)];

    // ===== 国庫の台帳の合計 =====

    /// <summary>国庫の台帳の月の差分の合計（＝収支。ヘッダーの収支と厳密に一致する）。台帳の表は支出と収入の表へ吸収した（2026-11-12）。</summary>
    public static double LedgerBalance(FiscalFlows f) => f.LedgerDiff.Sum();

    // ===== 金融 =====

    /// <summary>兌換カバー率を出すか＝金本位に関わるとき（加入中・志向あり・兌換停止中）だけ意味を持つ。</summary>
    private static bool CoverVisible(World w) => w.MonetaryEnabled && (w.OnGoldStandard || w.Policy.MonetaryTarget >= 2 || w.GoldStandardSuspendedInCrisis);
    /// <summary>政策金利を掴めるか＝兌換を維持しながら資本も自由なら金利は自分のものでない（エンジンの Government と同じ条件式）。</summary>
    internal static bool InterestLeverEnabled(World w) => !(w.OnGoldStandard && !w.CapitalControlLaw && w.GoldStandardLaw);
    /// <summary>通貨改革を出すか＝発動条件を満たしたときだけ（押せない釦を置かない）。</summary>
    private static bool CurrencyReformVisible(World w)
    {
        var c0 = w.Coef;
        return !w.OnGoldStandard
            && Fiscal.CurrencyMemoryBroken(w.CumulativeDevaluation, w.NominalGdpPerMonth.Value, c0.CurrencyMemoryLineOfMonthlyGdp)
            && w.NoDevaluationMonths >= c0.CurrencyReformCalmMonths
            && w.FiscalFundingRatio >= c0.GoldStandardMinFunding;
    }

    /// <summary>名目 GDP の世界順位（国の一覧と同じ国の集合＝国力の並びに出る実国家で、自国より大きい国の数＋1）。ヘッダーの GDP の線の題が読む。</summary>
    public static int GdpRank(MultiNationSim sim, World w)
    {
        static double Gold(World x) => x.NominalGdpPerMonth.Value * x.FxRate;   // 各国の通貨の名目 GDP に為替を掛け、同じ物差し（金建て）で比べる
        double gdp = Gold(w);
        int rank = 1;
        foreach (var p in sim.Diplomacy.Powers) if (p.Nation is { } nw && nw != w && Gold(nw) > gdp) rank++;
        return rank;
    }

    /// <summary>法の無い行（物価・通貨価値・貿易収支・損失の負債化・家計債務・兌換カバー率）。画面は 2 段組（作者 2026-12-16「法がない部分は二段組に」）。</summary>
    private static IReadOnlyList<FinanceLine> FinanceLines(MultiNationSim sim, World w)
    {
        var rows = new List<FinanceLine>
        {
            new("price", "物価（開始時比）", PlayText.PriceLevelText(w), StageCell.None, null),
            new("fx", "通貨価値", PlayText.ExchangeRateText(w), StageCell.None, null),
        };
        if (w.ExportsByGood is not null && w.ImportsByGood is not null)   // 貿易収支＝市場の輸出と輸入の総額（市場の表の総額と同じ源・月割）の差。決済の前は出さない
        {
            var (ex, im) = TradeTables.Totals(w);
            double bal = (ex - im);
            rows.Add(new("tradeBalance", "貿易収支", $"{(bal >= 0 ? "＋" : "−")}{DisplayFormat.Money(Math.Abs(bal))}/月", StageCell.None, null));
        }
        rows.Add(new("lossFinanced", "損失の負債化の累計", DisplayFormat.Money(w.LossFinanced), StageCell.None, null));
        if (CoverVisible(w))
            rows.Add(new("cover", "兌換カバー率", PlayText.CoverText(w), StageCell.None,
                w.BroadMoney.Value <= 1e-9 ? null : $"基礎貨幣 {DisplayFormat.Money(w.BaseMoney.Value)}\n広義貨幣 {DisplayFormat.Money(w.BroadMoney.Value)}"));
        return rows;
    }

    /// <summary>金融政策の行（政策金利・通貨制度と資本移動の法・通貨改革）＝段の押し釦だけ。今の段は光る釦で見える＝「現在」の列は置かない（作者 2026-12-16「金融政策から現在表示を削除」）。</summary>
    private static IReadOnlyList<FinanceLine> FinancePolicyLines(MultiNationSim sim, World w)
    {
        var rows = new List<FinanceLine>();
        // 政策金利＝5 段（兌換維持＋資本自由で自分のものでない時は段ごと掴めなくする。行は消さない＝いま金利がいくらかは見えている必要がある）
        // 無次元の値を百分率で出さない＝段の名で出す（ホバーも同じ）。格子に乗らない値（金本位の自動の金利など）は最寄りの段の名
        var rate = Lever(w, "政策金利", 0, InterestCeil, () => w.InterestRate, () => w.Policy.InterestRateTarget, v => w.Policy.InterestRateTarget = Math.Min(v, InterestCeil), RateStageNames, highFirst: true);
        // 錠の間はエンジンが目標を捨てて金利を自動で動かす（Government）＝段の列の目標は〈効いている値〉（今の金利）で出す。目標の欄（AI や過去の指定）を出し続けない
        if (!InterestLeverEnabled(w)) rate = rate with { Target = rate.Current, CanSelect = _ => false, Why = _ => "兌換維持中" };
        rows.Add(new("policyRate", "政策金利", StageName(rate, rate.Current), rate, $"目標 {StageName(rate, rate.Target)}　実効 {StageName(rate, rate.Current)}"));
        // 通貨制度と資本移動は法（議会を通る）＝法の表の行。金本位は経済の画面で扱う（作者指示 2026-08-11）
        foreach (var def in LawCatalog.In(LawSlot.Econ))
            if (def.IsVisible(w)) rows.Add(new("law." + def.Key, def.Name, "", StageGate.Of(w, def), null));
        if (CurrencyReformVisible(w))
        {
            // 新平価を実力に取るか旧平価（1.00）に戻すかが決断（ポワンカレ 1926 と英 1925 の分岐）。段の押し釦の形で 2 つ並べる（現在の段は無い）
            var reform = new StageCell([$"新平価 {w.ExchangeRate:F2}", "旧平価 1.00"], 0, -1, -1, _ => true, _ => null,
                level => w.RequestCurrencyReform(level == 0 ? w.ExchangeRate : 1.0));
            rows.Add(new("reform", "通貨改革", "", reform, null));
        }
        return rows;
    }

    /// <summary>金融の表（物価・為替・貿易収支・損失の負債化・家計債務・兌換カバー率）。</summary>
    public static Table<FinanceLine> Finance { get; } = new("fiscal.finance", "金融", Page.Finance, FinanceLines, l => l.Key, l => l.Name,
    [
        Col.Text<FinanceLine>("name", "項目", l => l.Name, l => l.Tip),
        Col.Text<FinanceLine>("value", "現在", l => l.Value),
    ]);

    /// <summary>金融政策の表（政策金利・通貨制度・資本移動・通貨改革）。</summary>
    public static Table<FinanceLine> FinancePolicy { get; } = new("fiscal.policy", "金融政策", Page.Finance, FinancePolicyLines, l => l.Key, l => l.Name,
    [
        Col.Text<FinanceLine>("name", "項目", l => l.Name, l => l.Tip),
        Col.Stage<FinanceLine>("stage", "段階", l => l.Stage),
    ]);

    // ===== 国債と外資信用 =====

    private static IReadOnlyList<DebtLine> DebtLines(World w, FiscalFlows f)
    {
        var rows = new List<DebtLine>();
        double gdpYear = w.NominalGdpPerMonth.Value > 1e-9 ? Math.Min(9.99, Calendar.ToGdpYear(w.GovDebt, Calendar.PerMonthToPerYear(w.NominalGdpPerMonth)).Value) : 0;
        rows.Add(new("debtGdp", "国債", "対年GDP", $"{DisplayFormat.Share(gdpYear)}"));
        rows.Add(new("bondRate", "国債", "金利", $"{DisplayFormat.Share(w.GovBondRatePerYear)}"));
        if (w.GovDebt > default(MoneyStock)) rows.Add(new("bondPrice", "国債", "債券価格", $"{DisplayFormat.Share(w.BondPrice)}"));   // (2379) 国債の残高が 0 の国は価格を持つ物が無い＝行を足さない（金利の行は残す）
        if (w.ForeignDebt.Value > 1) rows.Add(new("foreignDebt", "国債", "うち対外", DisplayFormat.Money(w.ForeignDebt.Value)));
        if (w.AusterityIntensity > 0) rows.Add(new("austerity", "国債", "債務緊縮の強度", $"{DisplayFormat.Share(w.AusterityIntensity)}"));
        if (w.CumulativeDevaluation > 1) rows.Add(new("devaluation", "国債", "切下げ累計", DisplayFormat.Money(w.CumulativeDevaluation)));
        if (w.FiscalFundingRatio.Value < 1) rows.Add(new("funding", "国債", "支払い率", $"{DisplayFormat.Share(w.FiscalFundingRatio)}"));
        if (w.InsolvencyMonths > 0) rows.Add(new("arrears", "国債", "未払いの累計", $"月の請求の{w.InsolvencyMonths:F1}か月分"));
        var credit = CapitalMarket.CreditOf(w, w.Coef);   // (2379) 今の盤の値（前の清算の時の写しは持たない）
        rows.Add(new("credit", "外資信用", "総合評点", $"{DisplayFormat.Share(credit.Rating)}"));
        rows.Add(new("creditDebt", "外資信用", "国債残高評点", $"{DisplayFormat.Share(credit.DebtTerm)}"));
        rows.Add(new("creditFx", "外資信用", "為替評点", $"{DisplayFormat.Share(credit.FxTerm)}"));
        rows.Add(new("creditBond", "外資信用", "国債利回り評点", $"{DisplayFormat.Share(credit.BondTerm)}"));
        // 民間の外資の流れは国庫に入らない＝支出・収入の表でなくここに置く（V1）。流入と流出は片方が £0
        rows.Add(new("foreignIn", "外資信用", "民間外資流入", DisplayFormat.Money(f.ForeignInMonthly) + "/月"));
        rows.Add(new("foreignOut", "外資信用", "民間外資流出", DisplayFormat.Money(f.ForeignOutMonthly) + "/月"));
        return rows;
    }

    /// <summary>国債と外資信用の表（群＝国債・外資信用）。外資の流れの月の標本は App が採る（<see cref="FiscalFlows"/>）。</summary>
    public static Table<DebtLine> DebtOf(FiscalFlows f) => new("fiscal.debt", "国債と外資信用", Page.Finance, (_, w) => DebtLines(w, f), l => l.Key, l => l.Name,
    [
        Col.Text<DebtLine>("name", "項目", l => l.Name),
        Col.Text<DebtLine>("value", "現在", l => l.Value),
    ], l => l.Group);

    /// <summary>外資の流れの標本が無い（0）時の国債と外資信用の表（表の目録の一覧用）。</summary>
    public static Table<DebtLine> Debt { get; } = DebtOf(FiscalFlows.Zero);
}
