namespace PriceOfBread.SimCore;

public static class PlayText
{
    public static readonly string[] MilitancyPartNames = ["権力の喪失", "飢餓"];

    /// <summary>(2234) 次の一歩の 1 行（画面の吹き出しと報告が同じ 1 本）。段の法＝〈政治資本消費:min(計, 残り)　正統性 −計〉・率の軸＝〈政治資本消費:四半期に 門の額・計 計　正統性 −計〉。
    /// 止まる時は不足の量を <see cref="ShortText"/> で添える。数は×100。</summary>
    public static string GateLine(World w, Government.StepQuote q)
    {
        bool stock = !q.Ok && (q.Reason == Government.ReasonNoCapitalStock || q.Reason == Government.ReasonNoLegitimacy);
        if (!q.Ok && !stock) return $"制定:不可（{q.Reason}）";
        if (q.Ok && !(q.Total > 0)) return "制定:可能（政治資本消費:0）";
        string cost = q.PerQuarter ? $"四半期に {Hundredths(q.Gate)}・計 {q.Total * 100:F0}" : (q.Ok ? $"{System.Math.Min(q.Total, System.Math.Max(0, w.PoliticalCapitalMax - w.MandateSpent)) * 100:F0}" : $"{q.Total * 100:F0}");
        if (q.Ok) return $"制定:可能（政治資本消費:{cost}　正統性 −{q.Total * 100:F0}）";
        return $"制定:不可（政治資本消費:{cost}　{ShortText(w, q.Gate, q.Reason)}）";
    }

    /// <summary>(2234) 止まる時の不足の量（×100）。資本で止まる＝〈政治資本が m 不足〉（額が上限を超え満タンで開く段は、満タンまでの使った量）。正統性で止まる＝〈正統性が n 不足〉（使いかけなら〈正統性が n・政治資本が m 不足〉）。
    /// n＝額の（1/指数）乗＋今期の請求−正統性。1 以上は切り上げの整数・1 未満は小数 2 桁の切り上げ。</summary>
    public static string ShortText(World w, double gate, string reason)
    {
        double max = w.PoliticalCapitalMax, used = w.MandateSpent;
        if (reason == Government.ReasonNoLegitimacy)
        {
            double n = DetMath.Pow(gate, 1.0 / w.Coef.MandateOverStockLegitPower) + w.MandateSpentNew - w.Legitimacy;
            return used > 0 ? $"正統性が {Hundredths(n)}・政治資本が {Hundredths(used)} 不足" : $"正統性が {Hundredths(n)} 不足";
        }
        double m = gate > max && Government.LegitimacyCovers(w, gate) ? used : gate - (max - used);
        return $"政治資本が {Hundredths(m)} 不足";
    }

    /// <summary>政治資本の量を×100 で（1 以上は切り上げの整数・1 未満は小数 2 桁の切り上げ・0 以下は 0）。9 桁で丸めてから切り上げる＝0.07×100 が 7.000000000000001 でも 8 にしない。</summary>
    internal static string Hundredths(double v)
    {
        double s = System.Math.Round(v * 100, 9);
        if (!(s > 0)) return "0";
        if (s >= 1) return System.Math.Ceiling(s).ToString("F0", System.Globalization.CultureInfo.InvariantCulture);
        return (System.Math.Ceiling(System.Math.Round(s * 100, 9)) / 100).ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static bool IsPrereqStop(bool ok, string reason) => !ok && reason.Length > 0 && !Government.IsPoliticalGateReason(reason);

    public static string FormatPrereq(string reason)
    {
        const string tail = "）が前提";
        int open = reason.IndexOf('（');
        if (open > 0 && reason.EndsWith(tail, System.StringComparison.Ordinal) && open + 1 < reason.Length - tail.Length)
        {
            string state = reason[(open + 1)..^tail.Length];
            if (!state.Contains('（') && !state.Contains('）'))
                return $"前提 {reason[..open]}:{state}";
        }
        return reason;
    }

    public static string NextStepLine(World w, Government.StepQuote q)
        => IsPrereqStop(q.Ok, q.Reason)
            ? "制定:不可　" + FormatPrereq(q.Reason)
            : GateLine(w, q);


    public static string PolityRegimeJa(Polity? p) => p switch
    {
        Polity.Absolutist => "絶対君主制",
        Polity.Despotic => "専制君主制",
        Polity.ConstitutionalMonarchy => "立憲君主制",
        Polity.Shogunate => "幕府",
        Polity.Republic => "共和制",
        Polity.BourgeoisDictatorship => "ブルジョア独裁",
        Polity.ProletarianDictatorship => "プロレタリア独裁",
        Polity.MilitaryDictatorship => "軍事独裁",
        Polity.Anarchy => "無政府",
        _ => "—",
    };

    public readonly record struct EndingStandingRow(int Order, string Name, double Score, Polity Polity, double Population, double IronShare, bool IsPlayer);

    public static bool IsEnded(World w) => IsEnded(w.Year);

    public static bool IsEnded(int year) => year >= Calendar.EndYear;

    public static string WarResultWord(bool? won) => won is null ? "白紙講和" : won.Value ? "勝利" : "敗北";

    public static List<EndingStandingRow> EndingStandings(IEnumerable<World> worlds, World player)
    {
        var wl = worlds.ToList();
        var shares = new double[wl.Count][];
        for (int k = 0; k < wl.Count; k++) shares[k] = new double[NationalScore.ScoreTerms.Count];
        var sc = NationalScore.ShareScores(wl, shares);
        var order = Enumerable.Range(0, wl.Count).OrderByDescending(k => sc[k]).ToList();
        var rows = new List<EndingStandingRow>(wl.Count);
        for (int i = 0; i < order.Count; i++)
        {
            var w = wl[order[i]];
            rows.Add(new EndingStandingRow(i + 1, w.SelfPower?.Name ?? w.Region.Name, sc[order[i]],
                PowerAffinity.PolityFromShares(w),
                w.TotalPopulation, shares[order[i]][NationalScore.ScoreTerms.IronIndex], ReferenceEquals(w, player)));
        }
        return rows;
    }

    public static string ScoreBreakdownText(World player)
    {
        var ws = NationalScore.NationWorldsOf(player);
        int ip = ws.IndexOf(player);
        var sc = NationalScore.Scores(ws);
        var lines = NationalScore.Breakdowns(ws)[ip];
        double mine = sc[ip], top = 0; string topName = "";
        for (int i = 0; i < ws.Count; i++)
            if (sc[i] > top) { top = sc[i]; topName = ws[i].SelfPower?.Name ?? ""; }
        string gap = top > mine + 1e-9 ? $"首位 {topName} との差 {top - mine:F1}" : "首位";
        return string.Join("\n", lines.Select(l => $"{l.Label} {l.Points:F1}")) + $"\n合計 {mine:F1}　{gap}";
    }

    public static List<ExplainLedger.Term> ExplainTerms(World w, string quantity)
    {
        var rows = new List<ExplainLedger.Term>();
        if (w.Explain is not { } led) return rows;
        foreach (var t in led.Get(quantity).Where(t => System.Math.Abs(t.Delta) >= 5e-4).OrderByDescending(t => t.Delta)) rows.Add(t);
        return rows;
    }

    public static string SignedLine(double delta, string reason, System.Func<double, string> fmt)
        => $"{(delta >= 0 ? "＋" : "−")}{fmt(System.Math.Abs(delta))}　{reason}";

    public const string CapitalistClass = "資本家", BureaucratClass = "官僚", ArtisanClass = "職人", MerchantClass = "商人";

    public static int ClassLayerOf(Pop p)
        => (p.Closed || p.ClassName == CapitalistClass) ? 0 : (p.IsModernElite || p.ClassName is BureaucratClass or ArtisanClass or MerchantClass) ? 1 : 2;

    public static readonly string[] ClassLayerNames = ["上流", "中流", "下流"];

    public static List<(string Layer, double Mean)> ClassLayerMeans(World w, System.Func<Pop, double> selector)
    {
        double[] mass = new double[3], sz = new double[3];
        foreach (var p in w.AllPops()) { int layer = ClassLayerOf(p); mass[layer] += p.Size * selector(p); sz[layer] += p.Size; }
        var rows = new List<(string, double)>();
        for (int i = 0; i < 3; i++) if (sz[i] > 1e-9) rows.Add((ClassLayerNames[i], mass[i] / sz[i]));
        return rows;
    }

    public static string PriceLevelText(World w) => !w.MonetaryEnabled ? "—" : w.PriceLevel.ToString("P0");
    public static string ExchangeRateText(World w) => !w.MonetaryEnabled ? "—" : w.ExchangeRate.ToString("P0");
    public static string EducationSpendingText(World w) => $"教育費（予算の割合） {w.Policy.EducationSpendingTarget:P0}　実効 {w.EducationSpending:P0}";

    public static string CoverText(World w)
        => w.Bank is null ? "—" : $"{w.SpecieCoverRatio():P0}";

    public static string PoliticalCapitalText(World w)
    {
        double bMax = w.PoliticalCapitalMax, aNow = System.Math.Max(0, bMax - w.MandateSpent);
        return w.MandateSpent > bMax ? $"{aNow * 100:F1} / {bMax * 100:F1}（超過 {(w.MandateSpent - bMax) * 100:F1}）" : $"{aNow * 100:F1} / {bMax * 100:F1}";   // (2234) 小数 1 桁＝残り 18.6 を 19／19 と丸めて満タンに見せない
    }

    /// <summary>政治資本の在庫と回復の 1 行（法の画面・作者 2026-12-04「現在量と月ごとの取得量を法タブに表示」）：「残り / 最大　＋回復/月」。
    /// 回復は四半期の段で 1 度に入る量を月あたりに直した速さ（満タンの時も今の速さを出す＝使った後にどれだけで戻るか）。物差しは代価の表示と同じ ×100。</summary>
    public static string PoliticalCapitalWithGainText(World w)
    {
        double gain = Calendar.PerQuarterToPerMonth(PoliticalQuantities.PoliticalCapitalRefill(w, w.Coef)) * 100;
        string g = gain >= 10 ? gain.ToString("F0") : gain >= 1 ? gain.ToString("F1") : gain.ToString("F2");
        return $"{PoliticalCapitalText(w)}　＋{g}/月";
    }

    public static string PoliticalCapitalTip(World w)
    {
        var c = w.Coef;
        double bMax = w.PoliticalCapitalMax;
        double aff = Ideologies.SupportAt(Ideologies.National(w), PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c), c.IdeologyAffinitySlope);
        double sup = System.Math.Max(0, System.Math.Min(1, (aff - Ideologies.AffMin) / (Ideologies.AffMax - Ideologies.AffMin)));
        double pe = PowerShares.ParliamentEffective(w);
        double seats = w.PartySeats[0] + w.PartySeats[1] + w.PartySeats[2];
        double maxSeat = System.Math.Max(w.PartySeats[0], System.Math.Max(w.PartySeats[1], w.PartySeats[2]));
        double split = seats > 1e-9 ? System.Math.Max(0, System.Math.Min(1, 1.0 - maxSeat / seats)) : 0;
        double rate = PoliticalQuantities.PoliticalCapitalRate(w);
        double toFull = !(rate > 0) ? 0 : c.MandateRefillQuarters / rate * (bMax > 0 && w.MandateSpent > bMax ? w.MandateSpent / bMax : 1.0);
        return $"正統性 {w.Legitimacy:F2}　現政体の支持 {sup:F2}"
             + $"\n議会の実効統制 {pe:F2}　議席の分裂 {split:F2}　内戦 {(w.InCivilWar ? 1 : 0)}"
             + $"\n実行度 {rate:F2}　満タンまでの四半期 {toFull:F0}";
    }

    // ---- (1683) テストプレイ〈4 回目〉の報告の直し：Runner の報告だけが呼ぶ新しい関数（世界は読むだけ・模擬の歩は呼ばない） ----

    /// <summary>(1683) (a) 税 4 本（所得税・人頭税・土地税・累進）の置いた目標が 3 段の 0 段に丸まる時の注（教育費の注と同じ述語）。</summary>
    public static string TaxStageNote(PolicyAxis axis, double target)
    {
        if (!(target > 0.005)) return "";
        int stage = Government.TaxStage(axis, target);
        if (stage == 0) return $"（★置いた目標 {target:P0} は 3 段の 0 段に丸まる）";
        double eff = Government.Q4(axis, target);   // (1698) 0 でない段に丸まる時も、置いた目標と効く値（TaxValue(TaxStage)）を並べる＝段の値ちょうど（差 0.5 ポイント未満）は出さない
        return System.Math.Abs(eff - target) >= RoundNoteGap ? $"（★置いた目標 {target:P0} は 3 段の {stage} 段に丸まり {eff:P0} が効く）" : "";
    }

    /// <summary>(1698) 置いた値と効く値の差がこの幅（0.5 ポイント＝P0 の表示で同じに見える幅）未満なら丸めの注を出さない。</summary>
    private const double RoundNoteGap = 0.005;

    /// <summary>(1698) 政策金利の目標が 5% 刻み（Government.Q5）に丸まる時の注。金本位で目標を使わない間は GoldRateNote だけを出し、この注は重ねない。</summary>
    public static string RateStepNote(World w)
    {
        if (GoldRateNote(w).Length > 0) return "";
        double put = w.Policy.InterestRateTarget, eff = Government.Q5(PoliticalQuantities.Clamp01(put));
        return System.Math.Abs(eff - put) >= RoundNoteGap ? $"　（★置いた目標 {put:P0} は 5% 刻みに丸まり {eff:P0} が効く）" : "";
    }

    /// <summary>(1698) 報告の厭戦の行を出すか＝交戦中、または講和の後も厭戦が 0 と見なせない（0.5 ポイント以上）間。</summary>
    public static bool ExhaustionShown(bool atWarNow, double warExhaustion) => atWarNow || warExhaustion >= RoundNoteGap;

    /// <summary>(1683) (b) 金本位で資本移動が自由な間は政策金利の目標が使われない（Government.cs の政策金利の分岐と同じ述語）。</summary>
    public static string GoldRateNote(World w)
        => w.OnGoldStandard && !w.CapitalControlLaw && w.GoldStandardLaw ? "　★金本位で資本移動が自由な間は目標は使われない（実効は兌換カバー率から決まる）" : "";

    /// <summary>(1683) (c) 技師の招聘の〈枠〉（招聘へ回す額＝EngineerInvitePlanned）と〈実際の支出〉（国庫から出た額）を別の数で出す。四半期の値が無い呼び出しは累計だけ。</summary>
    public static string EngineerInviteText(double frac, double budget, double? spentQuarter, double spentTotal)
        => $"★技師の招聘 {frac:P0}（枠 {budget:N0}・実際の支出 " + (spentQuarter is { } q ? $"{q:N0}（直近の四半期）・累計 {spentTotal:N0}）" : $"累計 {spentTotal:N0}）");

    /// <summary>(1683) (d) 銀行と信用の 1 行（貸しの残高と金融過熱度）。</summary>
    public static string BankLine(World w)
    {
        string loans = w.Bank is null ? "—" : $"{w.Bank.Loans.Value:N0}";
        return $"銀行と信用： 貸しの残高 {loans}　金融過熱度 {w.FinancialHeat:F2}";
    }

    /// <summary>(1683) (e) 交戦中の戦争 1 本の戦況の行（自国側の戦勝点・経過の月）。厭戦は廃止の名＝PlayHarness の報告の行が出す。</summary>
    public static string ActiveWarLine(War war, Power self)
    {
        bool isA = war.A.Id == self.Id;
        var foe = isA ? war.B : war.A;
        double mine = isA ? war.Score : -war.Score;
        return $"  交戦中： {foe.Name}　経過 {war.Months} か月　自国側の戦勝点 {mine:+0.00;-0.00;0.00}";
    }

    /// <summary>(1683) (f) 関税の報復の偏りが 0 でない時の理由（目標＝置いた目標＋偏りを床〜100% で丸めた値）。</summary>
    // (2234) 丸めて 0 になる偏り（-0.004 → -0%）の注を出さない＝表示の P0 と同じ幅（RoundNoteGap）
    public static string TariffNote(World w)
        => System.Math.Abs(w.TariffRetaliationBias) < RoundNoteGap ? "" : $"（★報復の偏り {w.TariffRetaliationBias:+0%;-0%} が置いた目標に足される・床 {w.Coef.TariffFloor:P0}）";
}
