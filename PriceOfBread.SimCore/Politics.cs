namespace PriceOfBread.SimCore;

public static class Politics
{
    public static double FreedomFromLaws(Suffrage suffrage, CensorshipLaw press)
    {
        double political = suffrage switch
        {
            Suffrage.Universal => 0.65,
            Suffrage.AdultMale => 0.55,
            Suffrage.Census => 0.50,
            _ => 0.20,
        };
        return PoliticalQuantities.Clamp01(political + 0.25 * PressFreedom(press));
    }

    public static double PressFreedom(CensorshipLaw press) => press switch
    {
        CensorshipLaw.FreePress => 1.0,
        CensorshipLaw.Censorship => 0.6,
        _ => 0.0,
    };

    /// <summary>(2341) 報道の法が、この層の読む新聞のうち禁じる割合（0〜1）。国営のみ＝全て・検閲＝与党の族でない思想の割合・自由報道＝無し。法は範囲を決めるだけで、実際に消えるのは州の届きの分。
    /// 思想の和がまだ 0 の層は保守とみなす（得票の式 Parliament.ComputeVotes と同じ）。</summary>
    internal static double PressBannedShare(CensorshipLaw law, double[] shares, int governingFamily)
    {
        if (law != CensorshipLaw.Censorship) return law == CensorshipLaw.FreePress ? 0.0 : 1.0;
        double own = 0, sum = 0;
        for (int k = 0; k < shares.Length; k++) { sum += shares[k]; if (PoliticalQuantities.FamilyOf(k) == governingFamily) own += shares[k]; }
        return sum < 1e-9 ? (governingFamily == 0 ? 0.0 : 1.0) : 1.0 - own / sum;
    }

    public static CensorshipLaw FoundingPress(Polity p) => p switch
    {
        Polity.Republic => CensorshipLaw.FreePress,
        Polity.ConstitutionalMonarchy => CensorshipLaw.Censorship,
        _ => CensorshipLaw.StatePressOnly,
    };

    public static Suffrage PolitySuffrage(Polity p) => p switch
    {
        Polity.Republic => Suffrage.AdultMale,
        Polity.ProletarianDictatorship => Suffrage.AdultMale,
        Polity.ConstitutionalMonarchy => Suffrage.Census,
        Polity.BourgeoisDictatorship => Suffrage.Census,
        _ => Suffrage.None,
    };

    internal static double ConsciousnessConversion(EducationLaw law) => law switch
    {
        EducationLaw.Public => 1.0,
        EducationLaw.Compulsory => 1.0,
        EducationLaw.Religious => 0.15,
        _ => 0.1,
    };

    internal static double LivingWant(Pop p)
    {
        double s = p.NeedFill;   // (1746) 充足の比（旧の欄 Satisfaction と同じ値）
        double refv = p.LivingRef < 0 ? s : p.LivingRef;
        return refv - s;
    }

    /// <summary>(1877) 少数派の闘争の駆動＝MinorityMilitancy×(1−中核の割合)（州の算入の残り inclusionLeft を掛ける前の形・民族の効きの無い世界では 0）。
    /// 闘争度の目標（Step の少数派の項）と、参政権の範囲の 2 法の好みの脅し（PolicyPreferences.ScopeCell＝その 1 段が取り除く少数派の闘争の目標）が同じ口を読む。</summary>
    internal static double MinorityMilitancyDrive(World w, Coefficients c, Pop p)
        => w.EthnicEnabled ? c.MinorityMilitancy * (1.0 - p.CoreEthnicShare.Value) : 0;

    internal static double FamineDrive(Pop p, Coefficients c)
    {
        if (!(c.FamineDriveGain > 0) || !(p.FoodNeed > 1e-9)) return 0;
        double fill = p.FoodMet / p.FoodNeed;
        if (fill > 1) fill = 1;
        double refv = p.FoodRef < 0 ? fill : p.FoodRef;
        double drive = c.FamineDriveGain * (refv - fill - c.FamineDropOnset);
        return PoliticalQuantities.Clamp01(drive);
    }

    internal static double Discontent(World w, Coefficients c, Pop p) => LivingDiscontent(c, p);

    private static double LivingDiscontent(Coefficients c, Pop p)
    {
        // (1371)(1670) 不満度 D＝Clamp01(WantWeight×Pos(R−s))・声の項を持たない（(1846) 読まない引数 2 つと法の隔たりの係数を消した）
        double want = LivingWant(p);
        return PoliticalQuantities.Clamp01(c.WantWeight * PoliticalQuantities.Pos(want));   // Pos＝!(x>0) ? 0 : x（NaN も 0）
    }

    /// <summary>保持力 Coercion の式（Step が毎四半期 w.Coercion へ書く）。
    /// BaseCoercion × 正統性 × 支払い率（厭戦も戦時も読まない）。</summary>
    internal static double CoercionNow(World w, Coefficients c)
    {
        return w.BaseCoercion * w.Legitimacy * w.FiscalFundingRatio.Value;
    }

    /// <summary>(1984) 闘争度の目標の 2 項＝権力の喪失と飢え（作者 12-16・台帳 A103「権力の喪失と飢えの 2 つだけ」・設計 militancy_two_1216.md §3〈AI の推奨・確認待ち〉）。
    /// 喪失＝少数派（MinorityMilitancy×(1−中核)×州の算入の残り）＋外国の支配（ForeignRuleLossWeight×州の Rule[2]）＋徴兵（ConscriptLossWeight×州の徴兵の割合・大衆の層だけ）。
    /// foreignRule＝州の支配のうち外国の分（Rule[0] と Dominance は闘争度を読んで決まるので読まない＝輪にしない）。conscriptShare＝徴兵の戦時（ConscriptWarNow）の州の兵÷(兵＋庶民)・それ以外は 0（呼び手が州ごとに 1 回出す）。
    /// [PORT:P1] 飢餓の駆動項（設計メモ §7-3）。</summary>
    internal static (double Loss, double Famine) MilitancyTargetTerms(World w, Coefficients c, Pop p, double inclusionLeft, double foreignRule, double conscriptShare)
    {
        double minorityMil = MinorityMilitancyDrive(w, c, p);
        if (w.EthnicEnabled)
            minorityMil *= inclusionLeft;
        double loss = minorityMil + c.ForeignRuleLossWeight * foreignRule + (IsMassPop(p) ? c.ConscriptLossWeight * conscriptShare : 0);
        double famineMil = FamineDrive(p, c);
        return (loss, famineMil);
    }

    /// <summary>(2002) 徴兵の項が立つ戦時＝徴兵の法が選抜以上（Military.Step の lawConscripts と同じ読み＝志願兵の国は戦時も徴募しない）で、外国との戦争（CivilWarParent の無い戦争）に加わっている。内戦だけの国では立たない（内戦→闘争度→蜂起の熱の正の輪を切る）。</summary>
    internal static bool ConscriptWarNow(World w) => w.ConscriptionLaw >= ConscriptionLaw.Selective && w.Diplomacy is { } d && w.SelfPower is { } sp && d.Wars.Exists(x => x.CivilWarParent is null && (x.A == sp || x.B == sp));
    /// <summary>(1984) 州の徴兵の割合＝atWar（(2002) 呼び手は ConscriptWarNow）なら州の兵÷(州の兵＋州の庶民)・それ以外と分母 0 は 0（復員で兵が庶民へ戻ると消える）。</summary>
    internal static double RegionConscriptShare(Region r, bool atWar)
    {
        if (!atWar) return 0;
        double soldiers = 0, commoners = 0;
        foreach (var p in r.Pops) { if (p.IsSoldier) soldiers += p.Size; else if (p.IsCommoner) commoners += p.Size; }
        return soldiers + commoners > 1e-9 ? soldiers / (soldiers + commoners) : 0;
    }

    /// <summary>意識を目標へ寄せる一歩（力学の書き手はここだけ。Step は k＝寄りの速さ、開幕の置き OpenConsciousness は k＝1＝寄り切った所）。momentum＝便乗の勢い（0〜1）。受けた教育の中身 SchoolingConvStock は読むだけ。
    /// (2341) reach＝その層の州の届き（RegionStateReach）。報道は〈届いた新聞のうち、取り締まりを逃れて読める分〉で効く（法の段の点数は掛けない）。</summary>
    private static void StepConsciousness(World w, Coefficients c, Pop p, double reach, double momentum, double k)
    {
        double urban = p.IsUrban ? c.UrbanConsciousnessBoost : 1.0;
        double bandwagon = c.BandwagonWeight * momentum * (1.0 - p.Literacy);
        double readable = p.NewsFill * (1.0 - reach * PressBannedShare(w.Censorship, p.IdeologyShares, w.GoverningParty));
        double press = 0.75 + 0.5 * readable;
        // [PORT:P2] 意識targetへの寄与＝識字×教育変換×都市化＋便乗、×報道（読める新聞）。遅い変数＝速い興奮は闘争度(P1)の仕事
        double target = PoliticalQuantities.Clamp01((p.Literacy * p.SchoolingConvStock * urban + bandwagon) * press);
        p.Consciousness = PoliticalQuantities.Toward(p.Consciousness, target, k);
    }

    /// <summary>開幕の意識と思想の取り分を盤面から置く（呼び手＝MultiNationSim.WarmupEconomy の終わり）。助走は政治を止めるので、置かないと全員が意識 0 で始まり、最初の約 20 年の圧力が寄りの速さだけで決まる。
    /// 便乗の勢いは 0＝まだ誰も動いていない。政治の止まっている国は触らない。政治資本の上限の欄も、置いた思想から同じ式で出し直す。</summary>
    internal static void OpenConsciousness(List<World> worlds)
    {
        bool split = Ideologies.BuildCultureSplit(worlds);   // 四半期の末の締めと同じ表で思想を出す
        foreach (var w in worlds)
        {
            if (!w.PoliticsEnabled) continue;
            foreach (var r in w.Regions) { double reach = RegionStateReach(r); foreach (var p in r.Pops) StepConsciousness(w, w.Coef, p, reach, momentum: 0, k: 1.0); }   // 与党は初期値の保守・思想の和は 0（議会はまだ開いていない）＝検閲の国は禁じる分 0 から始まる
            Ideologies.UpdateShares(w);
            w.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(w);   // 助走の中の Government.Step が意識 0 のまま書いた値を置き直す（開幕の画面と、施行より前に決める AI の門が読む）
        }
        if (split) Ideologies.ClearCultureSplit(worlds);
    }

    public static void Step(World w, Coefficients c)
    {
        if (!w.PoliticsEnabled) return;

        bool memFades = w.CumulativeDevaluation > 0; double keep = w.LostRegionsCumulative > 1e-9 || memFades ? 1.0 - w.ReplacementRate(Calendar.MonthsPerQuarter) : 1.0;   // (1729) c217dv：率は 1 回だけ導く（2 行のまま＝行数を保つ）
        if (w.LostRegionsCumulative > 1e-9) w.LostRegionsCumulative *= keep; if (memFades) w.CumulativeDevaluation *= keep;   // 切り下げの記憶も失地の記憶と同じ率で薄れる（QuarterEnd は MonthSettle の後＝その四半期の切り下げは足した後に薄れる）

        if (w.PendingRevoltDemand != 0)
        {
            double now = FactionSnapshot.AxisPosition(w, (PolicyAxis)(Math.Abs(w.PendingRevoltDemand) - 1)), was = w.PendingRevoltDemandPos;
            if (w.PendingRevoltDemand > 0 ? !(now <= was + 1e-9) : !(now >= was - 1e-9))
            {
                w.PendingRevoltDemand = 0;
                foreach (var r in w.Regions) if (ReferenceEquals(r, w.PendingRevoltSite))
                    foreach (var p in r.Pops) if (p.IsCommoner) p.Militancy *= c.ReformMilitancyRelief;
                w.PendingRevoltSite = null;
            }
        }

        double momentum = PoliticalQuantities.Clamp01((w.ReformistPower + w.RadicalPower) / Math.Max(1, PoliticalQuantities.EffectiveCoerce(w, c)) * c.BandwagonSensitivity);

        bool inRevolt = w.InCivilWar || w.RevoltingFaction is not null || w.PendingRebelRegions is not null;
        bool atWarNow = ConscriptWarNow(w);   // (2002) 徴兵の項の戦時＝徴兵の法が選抜以上×外国との戦争（(1984) は w.AtWarNow＝内戦と志願兵の国も含めた）
        bool clergyModeled = false; double clergySize = 0;
        foreach (var milReg in w.Regions)
        {
        double inclusionLeft = w.EthnicEnabled ? 1.0 - PoliticalQuantities.Clamp01(RegionAvgSuffrageInclusion(w, milReg)) : 1.0;   // 州ごとに 1 回（州の POP の中核度と規模は環の中で書かれない）
        double foreignRule = milReg.Rule.Length == 4 ? milReg.Rule[2] : 0, conscriptShare = RegionConscriptShare(milReg, atWarNow), reach = RegionStateReach(milReg);   // (1984) 州ごとに 1 回（環の中で兵と庶民の人数と Rule は書かれない）
        foreach (var p in milReg.Pops)
        {
        {
            if (p.MilitiaShare.Value > 0 && !inRevolt) p.MilitiaShare = default;
            StepConsciousness(w, c, p, reach, momentum, c.ConsciousnessSpeed);
        }
        {
            if (p.LivingRef < 0) p.LivingRef = p.NeedFill;
            double foodFill = p.FoodNeed > 1e-9 ? Math.Min(1.0, p.FoodMet / p.FoodNeed) : double.NaN;
            if (p.FoodRef < 0 && foodFill >= 0) p.FoodRef = foodFill;
            var (loss, famineMil) = MilitancyTargetTerms(w, c, p, inclusionLeft, foreignRule, conscriptShare);
            // [PORT:P1] 闘争度targetへの寄与（加算項）＝権力の喪失／飢餓の 2 本（(1984) 法の隔たりは消した・生活の失望は不満度だけが持つ＝闘争度の目標に入らない・★(431)(551)）。新規機構はこのポートに独立加算で接続する。
            {
                p.MilLoss = loss;
                p.MilFamine = famineMil;
            }
            double sum = loss + famineMil;
            double target = PoliticalQuantities.Clamp01(sum);
            p.Militancy = PoliticalQuantities.Toward(p.Militancy, target, c.MilitancySpeed);
            if (c.LivingRefSpeed > 0)
                p.LivingRef = PoliticalQuantities.Toward(p.LivingRef, p.NeedFill, c.LivingRefSpeed);
            if (c.LivingRefSpeed > 0 && foodFill >= 0)
                p.FoodRef = PoliticalQuantities.Toward(p.FoodRef, foodFill, c.LivingRefSpeed);
        }
            if (p.ClassId == PopClass.Clergy) { clergyModeled = true; clergySize += p.Size; }
        }
        }

        Ideologies.UpdateShares(w);

        var (hope, conscSum, sizeSum) = MeasureMobilization(w, c);
        double reformist = w.ReformistPower, radical = w.RadicalPower;
        double uneduShare = PoliticalQuantities.IlliterateShare(w);   // (1746) 満足度の平均と未教育層の満足は消した（天命・協力度・一党支配の門の読み手を消した・台帳 B018）


        double dynErodeMul = 1.0, dynRegenMul = 1.0;
        {   // 天命：Step の先頭の `!w.PoliticsEnabled` の早い return の後ろ＝政治が止まっている国では DynasticMandate は動かない
            if (w.DynasticMandate < 0) w.DynasticMandate = 0.5;
            double dmPrev = w.DynasticMandate;
            var (dmLiving, dmFood) = MandateParts(c, AvgMassLivingWant(w), w.FoodFill); double dynPerf = dmLiving + dmFood;   // (1746) 大衆の符号つきの不満度（中立点＝参照点 R＝s・新しい閾値なし）＝暮らしが参照点より良ければ天命を足し、悪ければ削る
            double dmTarget = PoliticalQuantities.Clamp01(0.5 + dynPerf);
            w.DynasticMandate = PoliticalQuantities.Toward(w.DynasticMandate, dmTarget, c.DynMandateEmaRate);
            if (w.Explain != null)
            {
                double r = c.DynMandateEmaRate;
                w.Explain.Reset("DynasticMandate");
                w.Explain.Add("DynasticMandate", "前期からの天命(履歴の累積)", dmPrev);
                w.Explain.Add("DynasticMandate", "中立への回帰", r * (0.5 - dmPrev));
                w.Explain.Add("DynasticMandate", "大衆の暮らしの評価(符号つきの不満度)", r * dmLiving);
                w.Explain.Add("DynasticMandate", "飢えの評価", r * dmFood);
                double dmClamp = r * ((dmTarget - 0.5) - dynPerf);
                if (dmClamp != 0) w.Explain.Add("DynasticMandate", "評価の飽和", dmClamp);
            }
            (dynErodeMul, dynRegenMul) = MandateMuls(w, c, w.DynasticMandate, uneduShare, clergyModeled, clergySize);
        }
        double avgConsc = sizeSum > 1e-9 ? conscSum / sizeSum : 0;
        double erosion = LegitimacyErosion(w, c, avgConsc, dynErodeMul, out double institutionalGap, out double constErode, out double domErode);   // (2174) 敗戦の侵食の項（係数×敗戦の衝撃）は戦勝の加算と組で消した＝名簿 129・249
        if (w.Explain != null)
        {
            w.Explain.Reset("Legitimacy");
            w.Explain.Add("Legitimacy", "前期からの正統性(履歴の累積)", w.Legitimacy);
            w.Explain.Add("Legitimacy", "自然回復(安定期の信任回復)", LegitimacyRegen(w, c, dynRegenMul));
            w.Explain.Add("Legitimacy", "制度ギャップ侵食(意識と参政権・報道の乖離)", -c.LegitimacyErosionRate * institutionalGap * dynErodeMul);
        }
        if (constErode != 0) w.Explain?.Add("Legitimacy", "議会の反王党派議席(立憲君主の形骸化)", -constErode);
        if (domErode != 0) w.Explain?.Add("Legitimacy", "一党支配の私物化(多元的正統性の毀損)", -domErode);
        double legStart = w.Legitimacy;
        double leg = w.Legitimacy - erosion + c.LegitimacyRegenRate * Math.Max(0, 1 - w.Legitimacy) * dynRegenMul;
        double mandateClaim = w.MandateSpentNew;
        leg -= mandateClaim;
        w.Explain?.Add("Legitimacy", "マンデート行使(政治資本で反対を押し切る)", -mandateClaim);
        w.MandateSpentNew = 0;
        double refill = PoliticalQuantities.PoliticalCapitalRefill(w, c);
        // 回復＝上限÷満タンまでの四半期×実行度（非有限・負は 0）の 1 本。画面の法の回復の表示と同じ関数。
        w.MandateSpent = Math.Max(0, w.MandateSpent - refill);
        double legClamped = PoliticalQuantities.Clamp01(leg);
        if (w.Explain != null && legClamped != leg)
            w.Explain.Add("Legitimacy", legClamped > leg ? "下限クランプ(0未満を切上げ)" : "上限クランプ(1超を切下げ)", legClamped - leg);
        w.Legitimacy = legClamped;
        double orderFloor = 1.0 - hope;
        double legFloor = orderFloor * (1.0 - PoliticalQuantities.Clamp01(w.DefeatShock));   // 床は秩序の受け入れだけ
        if (w.Legitimacy < legFloor)
        {
            w.Explain?.Add("Legitimacy", "政変続きへの失望(秩序の受け入れ)", legFloor - w.Legitimacy);
            w.Legitimacy = legFloor;
        }
        bool eroding = w.Legitimacy < legStart;
        w.DefeatShock = c.DefeatShockDecayPerQuarter.Remaining(w.DefeatShock);
        w.VictoryShock = c.DefeatShockDecayPerQuarter.Remaining(w.VictoryShock);
        w.FamineMemory = w.FamineMemory * c.FamineMemoryKeepPerQuarter + Math.Max(0, c.DynMandateFoodAnchor - w.FoodFill);

        w.Coercion = CoercionNow(w, c);
        double coerce = PoliticalQuantities.EffectiveCoerce(w, c);

        Factions.Step(w, c);
        bool capitalHeld = w.SecedingRegion is not null;
        if (!capitalHeld) Transition(w, c, reformist, radical, coerce, eroding);
        bool capitalRose = w.PendingRebelRegions is not null;
        CheckSecession(w, c, coerce);
        StepRuleShares(w, c);
        if (!capitalRose && !capitalHeld) CheckFactionRevolt(w, c, coerce);
        if (!capitalRose && !capitalHeld) CheckRegionalRevolt(w, c, coerce);

        // 自由度は貯めない（World.Freedom が法から計算する・行の数を保つ注）

        CrownParliament.Step(w, c);
    }

    internal static double UnionLegality(LaborUnionLaw law) => law switch { LaborUnionLaw.Tolerated => 1.0, LaborUnionLaw.Controlled => 0.5, _ => 0.0 };

    internal static (double Hope, double ConscSum, double SizeSum) MeasureMobilization(World w, Coefficients c)
    {
        double unionMob = c.UnionMobilization * UnionLegality(w.LaborUnion);
        double reformist = 0, radical = 0; var (conscSum, sizeSum) = ConsciousnessSum(w);   // 平均の意識の母数は兵士も入れる
        foreach (var p in w.AllPops())
        {
            if (p.IsSoldier) continue;
            reformist += p.Size * p.Consciousness * (1 - p.Militancy);
            radical += p.Size * p.Consciousness * p.Militancy;
            if (unionMob > 0 && IsMassPop(p))
                reformist += p.Size * p.Consciousness * unionMob;
            double whoActs = 1.0 - p.Consciousness;
            radical += p.Size * Math.Max(0, p.Militancy - c.RiotMilitancyThreshold) * c.DesperationChallengeWeight * whoActs;
        }
        // (1743) 外圧の追い風の倍は消した（行の数を保つ注）
        double hope = 1.0 / Math.Max(1.0, w.RecentRegimeChanges);
        reformist *= hope;
        radical *= hope;
        w.ReformistPower = reformist;
        w.RadicalPower = radical;
        return (hope, conscSum, sizeSum);
    }

    /// <summary>(2280) c354pm 政変の門が比べる値の読むだけの 1 組＝行き先の政体（今の政体の座標の寄せ・系統の実績・ブルジョワ独裁への足しを入れた支持の最大）・今と最良の支持・
    /// 行き先が今と違い慣性を超えたか（<see cref="Passes"/>）・超えた時だけ、離反した兵の分を保持の側から挑戦の側へ移した後の挑戦と保持。超えない時の <see cref="Challenge"/> と <see cref="Coerce"/> は移す前の値。</summary>
    internal readonly struct CoupRead
    {
        public Polity Attractor { get; init; }
        public double Best { get; init; }
        public double Cur { get; init; }
        public bool Passes { get; init; }
        public double Challenge { get; init; }
        public double Coerce { get; init; }
        public double HoldA { get; init; }
        public double SCurS { get; init; }
        public double SAttS { get; init; }
        public double SoldierW { get; init; }
    }

    /// <summary>(2280) c354pm Transition の前半（行き先の選びと離反の移し）を読むだけの関数へ括り出した物。足し算と掛け算の順は元のまま。状態は変えない・計器も呼ばない
    /// （CoupGate を呼ぶ時と条件は Transition の側）。<paramref name="supports"/> が <see cref="Ideologies.Polities"/> の数以上の長さなら、政体ごとの最後の支持を並びの順に書く（画面のホバー）。</summary>
    internal static CoupRead ReadCoup(World w, Coefficients c, double reformist, double radical, double coerce, Span<double> supports = default)
    {
        double challenge = reformist + radical;
        var agg = Ideologies.National(w);
        double[] curCoord = PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c);
        double bourgeoisCoup = 0;
        if (c.BourgeoisCoupWeight > 0 && w.ParliamentEnabled && PolicyPreferences.HasLegislature(w.Polity))   // (1746) 満足度の門を消した＝同じ式の大衆の闘争度が危機を持つ
        {
            var (_, modernPower, _) = InterestGroups.Blocs(w);
            bourgeoisCoup = c.BourgeoisCoupWeight * modernPower * AvgMassMilitancy(w);
        }
        Polity attractor = w.Polity; double best = double.NegativeInfinity, cur = 0;
        bool fill = supports.Length >= Ideologies.Polities.Length; int k = 0;
        foreach (var pol in Ideologies.Polities)
        {
            double s = Ideologies.SupportAt(agg, pol == w.Polity ? curCoord : Ideologies.BasePolityCoord(pol), c.IdeologyAffinitySlope);
            if (pol == Polity.BourgeoisDictatorship) s += bourgeoisCoup;
            if (c.RegimeTrackRecordWeight > 0)   // [PORT:P4] 実績ストック→遷移支持の乗数（Max(0.05,·)＝符号保存）。負の支持は実績が良いほど 0 へ寄せる＝どちらの符号でも良い実績が支持を上げる
                s *= Math.Max(0.05, 1.0 + (s < 0 ? -1.0 : 1.0) * c.RegimeTrackRecordWeight * w.RegimeTrackRecord[CrownParliament.RegimeFamily(pol)]);
            if (pol == w.Polity) cur = s;
            if (s > best) { best = s; attractor = pol; }
            if (fill) supports[k++] = s;
        }
        if (attractor == w.Polity || best - cur <= c.PolityInertia * w.Legitimacy)
            return new CoupRead { Attractor = attractor, Best = best, Cur = cur, Passes = false, Challenge = challenge, Coerce = coerce, HoldA = 1.0 };
        double holdA = SoldierHoldShare(w, c, curCoord, attractor, out double sCurS, out double sAttS, out double soldierW);
        double challengeAfter = challenge;
        challengeAfter += coerce * (1.0 - holdA);
        return new CoupRead { Attractor = attractor, Best = best, Cur = cur, Passes = true, Challenge = challengeAfter, Coerce = coerce * holdA, HoldA = holdA, SCurS = sCurS, SAttS = sAttS, SoldierW = soldierW };
    }

    internal static void Transition(World w, Coefficients c, double reformist, double radical, double coerce, bool eroding)
    {
        double challenge = reformist + radical;
        var read = ReadCoup(w, c, reformist, radical, coerce);
        if (!read.Passes) return;
        Polity attractor = read.Attractor;
        if (Instruments.On) Instruments.CoupGate(w, attractor, read.SCurS, read.SAttS, read.HoldA, read.SoldierW, coerce, challenge);
        challenge = read.Challenge; coerce = read.Coerce;
        double anticipation = c.ReformAnticipationWeight > 0
            ? c.ReformAnticipationWeight * PoliticalQuantities.ChallengeRatio(challenge, coerce)
            : 0;
        bool reformFromAbove = !IsSeizure(attractor)
                             && w.Legitimacy < c.ReformFromAboveLegitThreshold + anticipation && eroding;
        if (challenge <= coerce && !reformFromAbove) { if (Instruments.On) Instruments.CoupRoute(w, 1); return; }
        if (!IsSeizure(attractor) && radical <= reformist && !(reformFromAbove && c.ReformGrantPcWidth > 0)) { if (Instruments.On) Instruments.CoupRoute(w, 2); return; }
        bool violent = (IsSeizure(attractor) || radical > reformist) && !reformFromAbove;
        if (violent && challenge < coerce * c.CivilWarLandslideRatio)
        {
            if (w.InCivilWar || w.PendingRebelRegions is not null) { if (Instruments.On) Instruments.CoupRoute(w, 7); return; }
            if (RaiseRevolt(w, w.Regions[0], attractor))
            {
                if (Instruments.On) Instruments.CoupRoute(w, 3);
                w.LogAdd(EventForm.CapitalRising, w.Year, [EventRef.Actor(w.SelfPower), EventRef.Place(w.Regions[0])]);
                return;
            }
        }
        if (reformFromAbove && c.GrantedControlOnReform > 0)
        {
            double grant = c.GrantedControlOnReform
                + c.ReformGrantPcWidth * PoliticalQuantities.ChallengeRatio(challenge, coerce);
            w.ParliamentControl = PoliticalQuantities.Clamp01(Math.Max(w.ParliamentControl, grant));
            w.ReformGrantCount++;
        }
        if (reformFromAbove) { if (Instruments.On) Instruments.CoupRoute(w, 4); return; }
        if (Instruments.On) Instruments.CoupRoute(w, 5, violent);
        ExecuteRegimeChange(w, c, attractor);
    }

    private static bool IsSeizure(Polity p) => p is Polity.BourgeoisDictatorship or Polity.ProletarianDictatorship
                                                 or Polity.MilitaryDictatorship or Polity.Anarchy;

    internal static void ExecuteRegimeChange(World w, Coefficients c, Polity target)
    {
        CrownParliament.ApplyRegime(w, c, target);
        if (Instruments.On) Instruments.CrownSource(w, 1);
        RaiseFoundingInstitutions(w, allowRevoke: true);
        if (target is Polity.ProletarianDictatorship or Polity.Anarchy) Fiscal.RepudiateDebt(w, c);
        var floor = target == Polity.ProletarianDictatorship ? ReformLevel.Full
                  : target == Polity.Republic ? ReformLevel.Limited
                  : (ReformLevel?)null;
        if (floor is { } fl && (int)w.LandReform < (int)fl)
        {
            w.LandReform = fl;
            w.Policy.LandReform = (ReformLevel)Math.Max((int)w.Policy.LandReform, (int)fl);
        }
    }

    public static void RaiseFoundingInstitutions(World w, bool allowRevoke = false)
    {
        var sufTarget = PolitySuffrage(w.Polity);
        var pressTarget = FoundingPress(w.Polity);
        if (allowRevoke)
        {
            int su = (int)w.Suffrage, pr = (int)w.Censorship;
            sufTarget = (Suffrage)Math.Clamp((int)sufTarget, su - 1, su + 1);
            pressTarget = (CensorshipLaw)Math.Clamp((int)pressTarget, pr - 1, pr + 1);
        }
        // 片方向の錠（Max の上げだけ）。改定を許す呼び出しで反動の政体のときだけ、目標へそのまま置く（A2-06＝2 つの枝の同じ 6 行を 1 本へ）
        if (allowRevoke && IsReactionaryPolity(w.Polity))
        {
            w.Suffrage = sufTarget;
            w.Policy.Suffrage = sufTarget;
            w.Censorship = pressTarget;
            w.Policy.Censorship = pressTarget;
        }
        else
        {
            var sufFloor = (Suffrage)Math.Max((int)w.Suffrage, (int)sufTarget);
            w.Suffrage = sufFloor;
            w.Policy.Suffrage = (Suffrage)Math.Max((int)w.Policy.Suffrage, (int)sufFloor);
            var pressFloor = (CensorshipLaw)Math.Max((int)w.Censorship, (int)pressTarget);
            w.Censorship = pressFloor;
            w.Policy.Censorship = (CensorshipLaw)Math.Max((int)w.Policy.Censorship, (int)pressFloor);
        }
    }

    private static bool IsReactionaryPolity(Polity p) => !PolicyPreferences.HasLegislature(p);

    private static bool RaiseRevolt(World w, Region seat, Polity polity)
    {
        if (w.StepsDiplomacy || w.SelfPower is null || w.LeavableRegions([seat], capital: true).Count == 0) return false;
        w.PendingRebelRegions = [seat];
        w.PendingRebelPolity = polity;
        w.HadCivilWar = true;
        return true;
    }

    internal static void SettleRevolt(World w, Coefficients c, bool rebelWon, Polity target, FactionState? movement, IEnumerable<Pop> rebels)
    {
        if (rebelWon)
        {
            if (target != w.Polity) { ExecuteRegimeChange(w, c, target); if (Instruments.On) Instruments.CrownSource(w, 3); }
            else if (movement is not null) ConcedeToFaction(w, c, movement);
        }
        else
        {
            foreach (var p in rebels) p.Militancy *= c.ReformMilitancyRelief;
        }
        SpendRevolt(w, movement);
    }

    internal static void SpendRevolt(World w, FactionState? movement)
    {
        if (movement is null) return;
        movement.Cohesion = 0;
        if (ReferenceEquals(w.RevoltingFaction, movement)) w.RevoltingFaction = null;
    }

    private static void CheckFactionRevolt(World w, Coefficients c, double coerce)
    {
        if (!w.ParliamentEnabled) return;   // 勢力の段の述語（NationConfig の有無）
        if (w.InCivilWar || w.PendingRebelRegions is not null) return;
        FactionState? best = null; double bestStrength = 0;
        foreach (var f in w.Factions)
        {
            if (f.Cohesion < c.FactionCohesionFightThreshold) continue;
            if (!w.Regions.Contains(f.Region)) continue;
            double strength = FactionStrength(w, c, f);
            if (strength > bestStrength) { bestStrength = strength; best = f; }
        }
        if (best is null) { ClearFactionCrisis(w); return; }
        double hold = LocalizedHold(w, c, best.Region, coerce);
        double militia = LoyalistMilitia(w, c, best);
        if (bestStrength <= hold + militia) { ClearFactionCrisis(w); return; }
        bool externalWar = false;
        if (w.Diplomacy is { } dipEx && w.SelfPower is { } spEx)
            foreach (var war in dipEx.Wars)
                if (war.CivilWarParent is null && (war.A == spEx || war.B == spEx)) { externalWar = true; break; }
        bool weakness = w.Legitimacy < c.FactionStrikeLegitimacy
                     || w.GdpDrawdown.Value > c.FactionStrikeDrawdown.Value
                     || externalWar;
        if (!weakness && bestStrength < (hold + militia) * c.FactionOverwhelmFactor) { ClearFactionCrisis(w); return; }
        CrisisThroughLawPath(w, c, best, coerce);
    }

    private static void TriggerFactionRevolt(World w, Coefficients c, FactionState best, double coerce)
    {
        w.FactionRevolts++;
        Polity target = NearestPolity(best.Ideo);
        if (RaiseRevolt(w, best.Region, target))
        {
            w.RevoltingFaction = best;
            w.LogAdd(EventForm.FactionRose, w.Year, [EventRef.Actor(w.SelfPower), EventRef.Place(best.Region)], Factions.DisplayName(best));
            return;
        }
        bool won = FactionStrength(w, c, best) > coerce + LoyalistMilitia(w, c, best);
        w.LogAdd(won
            ? EventForm.RevoltWon
            : EventForm.RevoltCrushed, w.Year, [EventRef.Actor(w.SelfPower)], Factions.DisplayName(best));
        SettleRevolt(w, c, won, target, best, best.Region.Pops);
    }

    private static string DemandsJa(List<FactionSnapshot.Demand> d) =>
        d.Count > 0 ? string.Join("・", d.ConvertAll(x => FactionSnapshot.DemandJa(x.Axis, x.Increase))) : "体制への漠然とした不満";

    private static void ClearFactionCrisis(World w)
    {
        if (w.PendingFactionCrisis is { } f) { f.CrisisDemands = null; f.CrisisDemandPos = null; }
        w.PendingFactionCrisis = null; w.PendingFactionCrisisDemands = "";
    }

    private static void CrisisThroughLawPath(World w, Coefficients c, FactionState best, double coerce)
    {
        if (!ReferenceEquals(w.PendingFactionCrisis, best) || best.CrisisDemands is null)
        {
            if (w.PendingFactionCrisis is { } prev && !ReferenceEquals(prev, best)) { prev.CrisisDemands = null; prev.CrisisDemandPos = null; }
            w.PendingFactionCrisis = best;
            RecordCrisisDemands(w, best);
            w.LogAdd(EventForm.DemandsRaised, w.Year, [EventRef.Actor(w.SelfPower)], Factions.DisplayName(best), w.PendingFactionCrisisDemands);
            return;
        }
        int moved = CrisisDemandsMoved(w, best);
        if (moved == 1)
        {
            RecordCrisisDemands(w, best);
            w.LogAdd(EventForm.DemandsLegislated, w.Year, [EventRef.Actor(w.SelfPower)], Factions.DisplayName(best));
            return;
        }
        if (moved == 2)
        {
            RecordCrisisDemands(w, best);
            w.LogAdd(EventForm.ConcededOtherAxis, w.Year, [EventRef.Actor(w.SelfPower)], Factions.DisplayName(best));
            return;
        }
        ClearFactionCrisis(w);
        TriggerFactionRevolt(w, c, best, coerce);
    }

    private static void RecordCrisisDemands(World w, FactionState f)
    {
        var d = FactionSnapshot.ComputeDemands(w, f.Bloc, lawsOnly: true);
        f.CrisisDemands = new int[d.Count]; f.CrisisDemandPos = new double[d.Count];
        for (int i = 0; i < d.Count; i++)
        {
            f.CrisisDemands[i] = d[i].Increase ? (int)d[i].Axis + 1 : -((int)d[i].Axis + 1);
            f.CrisisDemandPos[i] = FactionSnapshot.AxisPosition(w, d[i].Axis);
        }
        w.PendingFactionCrisisDemands = DemandsJa(d);
    }

    private static int CrisisDemandsMoved(World w, FactionState f)
    {
        int moved = 0;
        for (int i = 0; i < f.CrisisDemands!.Length; i++)
        {
            int code = f.CrisisDemands[i]; bool inc = code > 0;
            var axis = (PolicyAxis)(Math.Abs(code) - 1);
            double now = FactionSnapshot.AxisPosition(w, axis), was = f.CrisisDemandPos![i];
            bool advanced = inc ? !(now <= was + 1e-9) : !(now >= was - 1e-9);
            if (!advanced) advanced = Government.EnactingStage(w, axis, inc);
            if (!advanced) continue;
            if (i == 0) return 1;
            moved = 2;
        }
        return moved;
    }

    public static double FactionStrength(World w, Coefficients c, FactionState f)
    {
        double voice = f.Bloc == 0 ? 1.0 : InterestGroups.SuffrageGate(w.Suffrage, f.Bloc == 1, c);
        double silenced = 1.0 - voice;
        double heads = f.FightHeads;   // (1435) 戦う頭数 Σ N M（AvgMilitancy は Σ N M²÷Σ N M）
        double strength = heads * f.AvgMilitancy * f.Cohesion * silenced;
        if (c.RebelArmsMarketEnabled > 0) strength *= f.EquipFill;
        return strength;
    }

    internal static Polity NearestPolity(int ideo)
    {
        var oneHot = new double[Ideologies.Count]; oneHot[ideo] = 1.0;
        var coord = Ideologies.IdealPoint(oneHot);
        Polity best = Ideologies.Polities[0]; double bd = double.MaxValue;
        foreach (var pol in Ideologies.Polities)
        {
            var pc = Ideologies.BasePolityCoord(pol);
            double d = 0; for (int i = 0; i < 4; i++) { double x = coord[i] - pc[i]; d += x * x; }
            if (d < bd) { bd = d; best = pol; }
        }
        return best;
    }

    internal static double LoyalistMilitia(World w, Coefficients c, FactionState f)
    {
        if (c.LoyalistMilitiaWeight <= 0) return 0;
        var oneHot = new double[Ideologies.Count]; oneHot[f.Ideo] = 1.0;
        var fCoord = Ideologies.IdealPoint(oneHot);
        double militia = 0;
        var size = new double[2];
        var shares = new double[2][] { new double[Ideologies.Count], new double[Ideologies.Count] };
        foreach (var p in w.AllPops())
        {
            int pb = PolicyPreferences.BlocOf(p);
            if (pb >= 2 || pb == f.Bloc || p.IsSoldier) continue;
            size[pb] += p.Size;
            for (int i = 0; i < Ideologies.Count; i++) shares[pb][i] += p.IdeologyShares[i] * p.Size;
        }
        for (int b = 0; b < 2; b++)
        {
            if (b == f.Bloc || size[b] <= 1e-9) continue;
            for (int i = 0; i < Ideologies.Count; i++) shares[b][i] /= size[b];
            Span<double> ideal = stackalloc double[4]; Ideologies.IdealPointInto(shares[b], ideal);
            double d = 0; for (int i = 0; i < 4; i++) { double x = ideal[i] - fCoord[i]; d += x * x; }
            double dist = Math.Sqrt(d);
            militia += size[b] * Math.Max(0, dist - c.LoyalistDistanceFloor);
        }
        return c.LoyalistMilitiaWeight * militia;
    }

    internal static double LocalizedHold(World w, Coefficients c, Region region, double coerce)
    {
        if (!(c.FactionRevoltLocalCoerce > 0)) return coerce;
        double blend = PoliticalQuantities.Clamp01(c.FactionRevoltLocalCoerce);
        double share = region.SumPopulation() / Math.Max(1.0, w.TotalPopulation);
        if (!(share >= 0 && share <= 1)) share = 1.0;
        return coerce * ((1.0 - blend) + blend * share);
    }

    private static void ConcedeToFaction(World w, Coefficients c, FactionState f)
    {
        var demands = FactionSnapshot.ComputeDemands(w, f.Bloc);
        Instruments.LawstepSideBegin(w);   // 計器 lawstep_s（On は関数の中で読む）
        int steps = 0;
        for (int i = 0; i < demands.Count; i++)
            steps += ApplyDemand(w, c, demands[i].Axis, demands[i].Increase, i == 0 ? c.FactionConcessionSteps : 1);
        double spend = c.RevoltConcessionSpend * Math.Max(1, steps);
        if (Instruments.On) Instruments.ConcedeSpent(w, spend);
        w.MandateSpent += spend;
        w.MandateSpentNew += spend;
        foreach (var p in f.Region.Pops) if (p.IsCommoner) p.Militancy *= c.ReformMilitancyRelief;
        Instruments.LawstepSideEnd(w, 4);
        w.LogAdd(EventForm.DemandsAccepted, w.Year, [EventRef.Actor(w.SelfPower)], Factions.DisplayName(f));
    }

    internal static int ApplyDemand(World w, Coefficients c, PolicyAxis a, bool inc, int n)
    {
        var p = w.Policy;
        int StepEnumAxis(int cur, int max, Action<int> set)
        {
            int v = Math.Clamp(cur + (inc ? n : -n), 0, max);
            if (inc) while (v > cur && !Government.LawPrereq(w, a, v, c).Ok) v--;
            set(v); return Math.Abs(v - cur);
        }
        int Slide(double cur, Action<double> set, bool staged = false)
        {
            if (staged)
            {
                int s0 = Government.TaxStage(a, cur), s = Math.Clamp(s0 + (inc ? n : -n), 0, Government.TaxLawStages);
                if (inc) while (s > s0 && !Government.LawPrereq(w, a, s, c).Ok) s--;
                else while (s < s0 && !Government.LawPrereq(w, a, s, c).Ok) s++;
                if (s == s0) return 0;
                set(Government.TaxValue(a, s)); return 1;
            }
            double v = PoliticalQuantities.Clamp01(cur + (inc ? 1 : -1) * c.FactionConcessionSlider * n);
            set(v); return Math.Abs(v - cur) > 1e-9 ? 1 : 0;
        }
        int Flip(bool cur, Action<bool> set) { if (cur == inc) return 0; set(inc); return 1; }
        return a switch
        {
            PolicyAxis.Suffrage => StepEnumAxis((int)w.Suffrage, 3, v => { w.Suffrage = (Suffrage)v; p.Suffrage = w.Suffrage; }),
            PolicyAxis.EducationLaw => StepEnumAxis((int)w.EducationLaw, 3, v => { w.EducationLaw = (EducationLaw)v; p.EducationLaw = w.EducationLaw; }),
            PolicyAxis.Censorship => StepEnumAxis((int)w.Censorship, 2, v => { w.Censorship = (CensorshipLaw)v; p.Censorship = w.Censorship; }),
            PolicyAxis.LaborUnion => StepEnumAxis((int)w.LaborUnion, 2, v => { w.LaborUnion = (LaborUnionLaw)v; p.LaborUnion = w.LaborUnion; }),
            PolicyAxis.ShorterHours => StepEnumAxis((int)w.WorkHours, 3, v => { w.WorkHours = (WorkHours)v; p.WorkHours = w.WorkHours; }),
            PolicyAxis.CornLaws => StepEnumAxis((int)w.CornLaws, 2, v => { w.CornLaws = (ReformLevel)v; p.CornLaws = w.CornLaws; }),
            PolicyAxis.LandReform => StepEnumAxis((int)w.LandReform, 2, v => { w.LandReform = (ReformLevel)v; p.LandReform = w.LandReform; }),
            PolicyAxis.SerfEmancipation => StepEnumAxis((int)w.SerfEmancipation, 2, v => { w.SerfEmancipation = (ReformLevel)v; p.SerfEmancipation = w.SerfEmancipation; }),
            PolicyAxis.WomenRights => StepEnumAxis((int)w.WomenRights, 3, v => { w.WomenRights = (WomenRightsLaw)v; p.WomenRights = w.WomenRights; }),
            PolicyAxis.IncomeTax => Slide(w.TaxRate.Value, v => { w.TaxRate = new Share(v); p.IncomeTaxTarget = v; }, staged: true),
            PolicyAxis.SocialSecurity => Slide(w.SocialSecurity, v => { w.SocialSecurity = v; p.SocialSecurityTarget = v; }),
            PolicyAxis.Tariff => Slide(w.Tariff, v => { w.Tariff = v; p.TariffTarget = v; }),
            PolicyAxis.PollTax => Slide(w.PollTax, v => { w.PollTax = v; p.PollTaxTarget = v; }, staged: true),
            PolicyAxis.ProgressiveTax => Slide(w.ProgressiveTax, v => { w.ProgressiveTax = v; p.ProgressiveTaxTarget = v; }, staged: true),
            PolicyAxis.Coercion => Slide(PoliticalQuantities.Clamp01(w.BaseCoercion / Math.Max(1e-9, c.CoercionMax)), v => { w.BaseCoercion = v * c.CoercionMax; p.CoercionTarget = v * c.CoercionMax; }),
            PolicyAxis.EducationSpending => Slide(w.EducationSpending, v => { w.EducationSpending = v; p.EducationSpendingTarget = v; }, staged: true),
            PolicyAxis.LandTax => Slide(w.LandTax, v => { w.LandTax = v; p.LandTaxTarget = v; }, staged: true),
            PolicyAxis.ConscriptionLaw => StepEnumAxis((int)w.ConscriptionLaw, 2, v => { w.ConscriptionLaw = (ConscriptionLaw)v; p.ConscriptionLaw = w.ConscriptionLaw; }),
            PolicyAxis.SecretBallot => StepEnumAxis((int)w.SecretBallot, 1, v => { w.SecretBallot = (SecretBallotLaw)v; p.SecretBallot = w.SecretBallot; }),
            PolicyAxis.Bureaucracy => StepEnumAxis((int)w.Bureaucracy, 2, v => { w.Bureaucracy = (BureaucracyLaw)v; p.Bureaucracy = w.Bureaucracy; }),
            PolicyAxis.ChildLabor => Flip(w.ChildLaborAllowed, v => { w.ChildLaborAllowed = v; p.ChildLaborAllowed = v; }),
            PolicyAxis.StateReligion => StepEnumAxis((int)w.StateReligion, 2, v => { w.StateReligion = (StateReligionLaw)v; p.StateReligion = w.StateReligion; }),
            PolicyAxis.Antitrust => StepEnumAxis((int)w.Antitrust, 2, v => { w.Antitrust = (AntitrustLaw)v; p.Antitrust = w.Antitrust; }),
            PolicyAxis.MinimumWage => StepEnumAxis((int)w.MinimumWage, 3, v => { w.MinimumWage = (MinimumWageLaw)v; p.MinimumWage = w.MinimumWage; }),
            PolicyAxis.Inheritance => StepEnumAxis((int)w.Inheritance, 4, v => { w.Inheritance = (InheritanceLaw)v; p.Inheritance = w.Inheritance; }),
            PolicyAxis.CivilianArms => c.RebelArmsMarketEnabled > 0 ? Flip(w.CivilianArmsBan, v => { w.CivilianArmsBan = v; p.CivilianArmsBan = v; }) : 0,
            PolicyAxis.Nationalization => StepNationalization(w, p, inc),
            PolicyAxis.ImmigrationRestriction => StepEnumAxis((int)w.ImmigrationRestriction, 2, v => { w.ImmigrationRestriction = (ImmigrationLaw)v; p.ImmigrationRestriction = w.ImmigrationRestriction; }),
            PolicyAxis.MonetaryStandard => StepEnumAxis((int)w.MonetaryLaw, 2, v => { w.MonetaryLaw = (MonetaryStandardLaw)v; p.MonetaryTarget = v; }),
            PolicyAxis.CapitalMobility => Flip(w.CapitalControlLaw, v => { w.CapitalControlLaw = v; p.CapitalControlTarget = v; }),
            PolicyAxis.ColonialSuffrage => StepEnumAxis((int)w.ColonialSuffrage, 2, v => { w.ColonialSuffrage = (ColonialSuffrageLaw)v; p.ColonialSuffrage = w.ColonialSuffrage; }),
            PolicyAxis.MigrantNativeSuffrage => StepEnumAxis((int)w.MigrantNativeSuffrage, 1, v => { w.MigrantNativeSuffrage = (MigrantNativeSuffrageLaw)v; p.MigrantNativeSuffrage = w.MigrantNativeSuffrage; }),
            PolicyAxis.NavyUpkeep => ConcedeNavyUpkeep(w, p, inc, c.FactionConcessionSlider * n),
            _ => 0,
        };
    }

    private static int ConcedeNavyUpkeep(World w, NationPolicy p, bool inc, double step)
    {
        double navy = PoliticalQuantities.Clamp01(w.NavyUpkeep.Value + (inc ? step : -step));
        if (Math.Abs(navy - w.NavyUpkeep.Value) <= 1e-9) return 0;
        w.SetMilitaryUpkeep(w.ArmyUpkeep, new Share(navy));
        p.NavyUpkeepTarget = navy;
        p.ArmyUpkeepTarget = Math.Min(p.ArmyUpkeepTarget, 1.0 - navy);
        return 1;
    }

    private static int StepNationalization(World w, NationPolicy p, bool inc)
    {
        var flags = new (bool Cur, System.Action<bool> Set)[]
        {
            (w.NationalizeRailways, v => { w.NationalizeRailways = v; p.NationalizeRailways = v; }),
            (w.NationalizeMines, v => { w.NationalizeMines = v; p.NationalizeMines = v; }),
            (w.NationalizeMilitary, v => { w.NationalizeMilitary = v; p.NationalizeMilitary = v; }),
            (w.NationalizeOil, v => { w.NationalizeOil = v; p.NationalizeOil = v; }),
            (w.NationalizeElectricity, v => { w.NationalizeElectricity = v; p.NationalizeElectricity = v; }),
        };
        if (inc)
        {
            foreach (var f in flags) if (!f.Cur) { f.Set(true); return 1; }
            if (!w.NationalizeAll && Government.LawPrereq(w, PolicyAxis.NationalizationAll, 1, w.Coef).Ok)
            { w.NationalizeAll = true; p.NationalizeAll = true; return 1; }
            return 0;
        }
        if (w.NationalizeAll) { w.NationalizeAll = false; p.NationalizeAll = false; return 1; }
        for (int i = flags.Length - 1; i >= 0; i--) if (flags[i].Cur) { flags[i].Set(false); return 1; }
        return 0;
    }

    private static void CheckRegionalRevolt(World w, Coefficients c, double coerce)
    {
        if (c.RegionalRevoltThreshold <= 0) return;
        var (worst, worstHeat, crowd) = SelectRevoltRegion(w, c);
        if (worst is null || worstHeat <= c.RegionalRevoltThreshold) return;
        double strength = worstHeat * crowd * c.RegionalRevoltStrength;
        coerce = LocalizedHold(w, c, worst, coerce);
        if (strength <= coerce)
        {
            double dead = Math.Min(crowd * c.RevoltSuppressDeadFrac.Value, crowd);
            if (dead > 1e-9 && crowd > 1e-9)
                dead = w.KillPops(worst.Pops.FindAll(p => p.IsCommoner), null, dead, violent: true);
            // (2174) 鎮圧の正統性への一回の加算は消した＝名簿 219（残るのは死者）
            w.LogAdd(EventForm.RevoltSuppressed, w.Year, [EventRef.Actor(w.SelfPower), EventRef.Place(worst)], System.Math.Round(dead * 1000.0));   // 文の死者は人の数（内部の単位は千人・疫病の文と同じ）
        }
        else
        {
            ConcedeToRevolt(w, c, worst);
            w.LogAdd(EventForm.RevoltConceded, w.Year, [EventRef.Actor(w.SelfPower), EventRef.Place(worst)]);
        }
    }

    private static void ConcedeToRevolt(World w, Coefficients c, Region worst)
    {
        PolicyAxis axis; bool inc;
        if (w.CornLaws > ReformLevel.None) { axis = PolicyAxis.CornLaws; inc = false; }
        else if (w.WorkHours > WorkHours.Eight) { axis = PolicyAxis.ShorterHours; inc = false; }
        else if (w.SocialSecurityLaw < SocialSecurityLaw.Pension) { axis = PolicyAxis.SocialSecurity; inc = true; }
        else if (w.SerfEmancipation < ReformLevel.Full) { axis = PolicyAxis.SerfEmancipation; inc = true; }
        else if (w.Suffrage < Suffrage.AdultMale) { axis = PolicyAxis.Suffrage; inc = true; }
        else return;
        w.PendingRevoltDemand = inc ? (int)axis + 1 : -((int)axis + 1);
        w.PendingRevoltDemandPos = FactionSnapshot.AxisPosition(w, axis);
        w.PendingRevoltSite = worst;
        Parliament.TargetDemand(w, axis, inc);
    }

    /// <summary>分離の圧の項ごとの値。Pressure が CheckSecession の圧そのもの（計器 secession_s・rulepower_s の内訳もこの値）。</summary>
    internal readonly record struct SecParts(double Pressure, double TariffTerm, double EthnicTerm, double SuffrageFactor, double CrowdFactor, double CrowdK,
        double CultureDistance, double Militancy, double CoreShare, double Inclusion);

    /// <summary>州 r の分離の圧＝|関税の姿勢−州の関税の利害|×州の闘争度×尺度×(1＋文化の重み×文化の距離)（＋民族の加法項）×(1−選挙権の包含)×群衆÷(群衆＋最小人口) の項ごとの値。
    /// CheckSecession の中の式をそのまま出した純関数（演算の順は同じ）。tariffInterest は呼び手が渡す（エンジンは直前に RegionTariffInterest を代入した値・計器は前の四半期のエンジンの値）。</summary>
    internal static SecParts SecessionParts(World w, Coefficients c, Region r, Region cap, double stance, double tariffInterest)
    {
        double core = AvgRegionCoreShare(r);
        double cultDist = 1.0 - core;   // 文化と宗教の札の比べは Toward(…, 1.0 − core, 1.0) が必ず上書きしていた（名簿 524）＝中核でない割合そのもの
        double mil = AvgRegionMilitancy(r);
        double tariffTerm = Math.Abs(stance - tariffInterest) * mil * c.SecessionPressureScale * (1 + c.CultureSecessionWeight * cultDist);
        double pressure = tariffTerm, ethnic = 0;
        if (c.SecessionCultureAdditive > 0 && w.EthnicEnabled)
        {
            ethnic = c.SecessionCultureAdditive * c.MinorityMilitancy * cultDist * (1.0 - core) * mil;
            pressure += ethnic;
        }
        double incl = PoliticalQuantities.Clamp01(RegionAvgSuffrageInclusion(w, r));
        double suffF = 1.0 - incl;
        pressure *= suffF;
        double crowdSec = RegionCrowd(r);
        double crowdF = crowdSec > 0 ? crowdSec / (crowdSec + c.ColonyPromotionMinPop) : 0.0;
        pressure *= crowdF;
        return new SecParts(pressure, tariffTerm, ethnic, suffF, crowdF, crowdSec, cultDist, mil, core, incl);
    }

    /// <summary>州 r の分離の圧（SecessionParts の和）。首都（Regions[0]）はエンジンが計算しない（CheckSecession が飛ばす）。</summary>
    internal static double SecessionPressure(World w, Coefficients c, Region r, Region cap, double stance, double tariffInterest)
        => SecessionParts(w, c, r, cap, stance, tariffInterest).Pressure;

    internal static void CheckSecession(World w, Coefficients c, double coerce)
    {
        if (w.Regions.Count < 2) return;
        double stance = w.Tariff * 2 - 1;
        double hold = w.Legitimacy / (1 + w.TotalPopulation * c.SecessionHoldPerPop);
        hold += c.SecessionThreshold * (coerce / (coerce + c.PoliticalReferencePop));
        var cap = w.Regions[0];
        int restive = 0;
        var margins = new List<(Region R, double Hold, double Pressure)>();
        foreach (var r in w.Regions)
        {
            if (r.Id == 0) continue;
            r.TariffInterest = RegionTariffInterest(r);
            double pressure = SecessionPressure(w, c, r, cap, stance, r.TariffInterest);   // (1214) 圧の式は関数へ（計器 rulepower_s も同じ関数を読む）
            {
                double proj = 1.0;
                var rc = Places.Coord(r.Name);
                if (!(rc.Lat == 0 && rc.Lon == 0))
                {
                    double km = Geo.DistanceKm(w.Latitude, w.Longitude, rc.Lat, rc.Lon);
                    if (km > 0 && double.IsFinite(km)) proj = 1.0 / Fiscal.AdminDistanceMulOfKm(km, c.DistanceWarDecay);
                }
                double eff = hold * (1.0 + (proj - 1.0));
                margins.Add((r, eff, pressure));
            }
            if (pressure > c.SecessionThreshold) restive++;
        }
        double sharedDivDom = 1.0;
        {
            int civilFronts = 0;
            if (w.Diplomacy is { } dipCw && w.SelfPower is { } spCw)
                foreach (var war in dipCw.Wars) if (war.CivilWarParent == spCw) civilFronts++;
            if (civilFronts == 0 && w.RevoltingFaction is { } rfCw && w.Regions.Contains(rfCw.Region)) civilFronts = 1;
            restive += civilFronts;
            sharedDivDom = 1.0 + System.Math.Max(0, restive - 1);
            hold /= sharedDivDom;
        }
        foreach (var (r2, h2, p2) in margins)
        {
            double d = r2.Dominance + c.DominanceIntegralSpeed.Close(h2 / sharedDivDom - p2);
            if (!(d > 0)) d = 0; else if (d > 1) d = 1;
            r2.Dominance = d;
        }
        if (Instruments.On) Instruments.SecObserve(w, c, coerce, stance, hold, sharedDivDom, restive, margins);
        if (w.StepsDiplomacy || w.SelfPower is null) return;
        List<Region>? go = null;
        foreach (var (r3, _, _) in margins) if (!(r3.Dominance > 0)) (go ??= []).Add(r3);
        if (go is not null)
        {
            (w.PendingSecessionWars ??= []).AddRange(go);
            w.HadSecession = true;
            foreach (var r3 in go) w.LogAdd(EventForm.SecessionRose, w.Year, [EventRef.Place(r3), EventRef.Actor(w.SelfPower)]);
        }
    }

    /// <summary>支配の 4 区分（国家・在地・外国・無統治）を、州ごとに目標へ四半期 1 歩寄せる。州の数に依らない（分離の判定とは別の歩）。</summary>
    internal static void StepRuleShares(World w, Coefficients c)
    {
        {
            double rawOrder, mbar;
            {
                rawOrder = PoliticalQuantities.EffectiveCoerce(w, c) / Math.Max(1e-9, w.TotalPopulation * c.CrimeOrderPerPop);
                double milSum = 0, sizeSum = 0;
                foreach (var rm in w.Regions) { var (mm, ss) = RegionMilitancy(rm); milSum += mm; sizeSum += ss; }
                mbar = sizeSum > 1e-9 ? milSum / sizeSum : 0;
            }
            double intermediary = Privileges.IntermediaryDegree(w);
            foreach (var r4 in w.Regions)
            {
                if (r4.Rule.Length != 4) continue;
                double orderR;
                {
                    double mr = AvgRegionMilitancy(r4);
                    orderR = !(mr > 0) ? 1.0 : PoliticalQuantities.Clamp01(rawOrder * mbar / mr);
                }
                double tUngov = (1.0 - orderR) * (1.0 - RegionReach(w, c, r4));
                double tLocal = System.Math.Min(1.0 - tUngov, (r4.RuleInit.Length == 4 ? r4.RuleInit[1] : 0) * intermediary);
                double tForeign = ForeignShareSum(r4);
                double tState = System.Math.Max(0, 1.0 - tLocal - tForeign - tUngov);
                double[] t = [tState, tLocal, tForeign, tUngov];
                double sum = 0;
                for (int k = 0; k < 4; k++) { double v = r4.Rule[k] + c.RuleRelaxSpeed.Close(t[k] - r4.Rule[k]); if (!(v > 0)) v = 0; r4.Rule[k] = v; sum += v; }
                if (sum > 1e-9) for (int k = 0; k < 4; k++) r4.Rule[k] /= sum; else r4.Rule[0] = 1.0;
                if (r4.RuleStateLastYear != w.Year && r4.RuleStateYears.Length > 0)
                {
                    r4.RuleStateYears[r4.RuleStateHead % r4.RuleStateYears.Length] = r4.Rule[0];
                    r4.RuleStateHead = (r4.RuleStateHead + 1) % r4.RuleStateYears.Length;
                    r4.RuleStateLastYear = w.Year;
                }
            }
        }
    }

    private static double RegionTariffInterest(Region r)
    {
        double pull = 0, weight = 0;
        foreach (var good in r.Goods)
        {
            if (good.Id < 0 || good.Id >= r.Markets.Length || good.RefPrice <= 1e-9) continue;
            var m = r.Markets[good.Id];
            if (m.LastProduced <= 1e-9) continue;
            double competitiveness = PoliticalQuantities.ClampOr((m.Price - good.RefPrice) / good.RefPrice, -1.0, 1.0, 0);
            double wgt = m.LastProduced * good.RefPrice;
            pull += wgt * competitiveness; weight += wgt;
        }
        return weight > 1e-9 ? PoliticalQuantities.ClampOr(pull / weight, -1.0, 1.0, 0.0) : 0.0;
    }

    internal static double AvgRegionMilitancy(Region r)
    {
        var (mil, size) = RegionMilitancy(r);
        return size > 1e-9 ? mil / size : 0;
    }

    internal static (double Mil, double Size) RegionMilitancy(Region r)
    {
        double mil = 0, size = 0;
        foreach (var p in r.Pops) if (p.IsCommoner) { mil += p.Militancy * p.Size; size += p.Size; }
        return (mil, size);
    }

    internal static double RegionCrowd(Region r)
    {
        double crowd = 0; foreach (var p in r.Pops) if (p.IsCommoner) crowd += p.Size;
        return crowd;
    }

    internal static (Region? Region, double Heat, double Crowd) SelectRevoltRegion(World w, Coefficients c)
    {
        Region? worst = null; double worstHeat = 0, worstKey = 0, worstCrowd = 0;
        foreach (var r in w.Regions)
        {
            if (w.PendingRebelRegions is { } pend && pend.Contains(r)) continue;
            double heat = RegionRevoltHeat(r, c);
            double crowd = RegionCrowd(r);
            double key = heat * crowd;
            if (key > worstKey) { worstKey = key; worstHeat = heat; worstCrowd = crowd; worst = r; }
        }
        return (worst, worstHeat, worstCrowd);
    }

    internal static double RegionRevoltHeat(Region r, Coefficients c) => AvgRegionMilitancy(r);

    internal static double RegionAvgSuffrageInclusion(World w, Region r)   // (1865) 州の兵でない POP の人口で重みを付けた算入の平均＝定義は InterestGroups.SuffrageInclusion の 1 本（植民地格は植民地参政権を読む）
        => RegionAvgSuffrageInclusion(r, w.ColonialSuffrage, w.MigrantNativeSuffrage).Avg;

    /// <summary>(1869) 段を渡す口：2 法の段を渡して、州の算入の平均（Avg）と平均を取った兵でない POP の人口（Size）を返す。上の口は国の今の段で呼ぶ（足す順は同じ）。
    /// 2 法の好み（PolicyPreferences.ScopeCell）は、この口の段の差×Size で脅しと得を数える＝分離の圧と少数派の闘争が読む量と同じ定義。</summary>
    internal static (double Avg, double Size) RegionAvgSuffrageInclusion(Region r, ColonialSuffrageLaw colonial, MigrantNativeSuffrageLaw migrant)
    { double inc = 0, size = 0; foreach (var p in r.Pops) if (!p.IsSoldier) { inc += InterestGroups.SuffrageInclusion(r, p, colonial, migrant) * p.Size; size += p.Size; } return (size > 1e-9 ? inc / size : 1.0, size); }

    internal static double RegionReach(World w, Coefficients c, Region r)
    {
        var rc = Places.Coord(r.Name);
        if (rc.Lat == 0 && rc.Lon == 0) return 1.0;
        double km = Geo.DistanceKm(w.Latitude, w.Longitude, rc.Lat, rc.Lon);
        if (!(km > 0) || !double.IsFinite(km)) return 1.0;
        double v = 1.0 / Fiscal.AdminDistanceMulOfKm(km, c.DistanceWarDecay);
        return !(v > 0 && v <= 1.0) ? 1.0 : v;
    }

    /// <summary>(2341) 州の届き（0〜1）＝中央の支配×行政の充足。法の浸透（下の StateReach）が人口で重みを付けて読み、報道の取り締まり（StepConsciousness）が州ごとに読む。</summary>
    internal static double RegionStateReach(Region r) => RuleReach(r) * PoliticalQuantities.Clamp01(r.AdminFill);

    internal static double StateReach(World w, Coefficients c)
    {
        double num = 0, den = 0;
        foreach (var r in w.Regions)
        {
            double pop = r.SumPopulation();
            if (!(pop > 0)) continue;
            num += pop * RegionStateReach(r); den += pop;
        }
        return den > 0 ? num / den : 1.0;
    }

    internal static double ForeignPortShare(World w)
    {
        double num = 0, den = 0;
        foreach (var r in w.Regions)
        {
            if (!r.IsPort) continue;
            if (r.Tier == RegionTier.Colonial) continue;   // 植民地格の港を本国の関税の母集合に入れない
            double pop = r.SumPopulation();
            if (!(pop > 0)) continue;
            num += pop * ForeignShareSum(r); den += pop;
        }
        return den > 0 ? num / den : 0.0;
    }

    internal static double RuleReach(Region r)
    {
        if (r.Rule.Length != 4) return 1.0;
        double v = PoliticalQuantities.Clamp01(r.Rule[0]);
        return !(v >= 0 && v <= 1) ? 1.0 : v;
    }

    internal static double ForeignShareSum(Region r)
    {
        double v = 0; foreach (var x in r.ForeignShares) if (x > 0) v += x;
        return !(v >= 0) ? 0 : System.Math.Min(1.0, v);
    }
    internal static void AddForeignShare(Region r, string baseName, double amount)
    {
        if (!(amount > 0) || string.IsNullOrEmpty(baseName)) return;
        int k = System.Array.IndexOf(r.ForeignRulers, baseName);
        if (k < 0)
        {
            var names = new string[r.ForeignRulers.Length + 1]; var shares = new double[r.ForeignShares.Length + 1];
            System.Array.Copy(r.ForeignRulers, names, r.ForeignRulers.Length); System.Array.Copy(r.ForeignShares, shares, r.ForeignShares.Length);
            names[^1] = baseName; shares[^1] = 0; r.ForeignRulers = names; r.ForeignShares = shares; k = names.Length - 1;
        }
        r.ForeignShares[k] = System.Math.Min(1.0, r.ForeignShares[k] + amount);
    }

    internal static double RuleDelivery(Region r, Coefficients c)
    {
        if (r.Rule.Length != 4) return 1.0;
        double deliver = 1.0 - PoliticalQuantities.Clamp01(c.PrivilegeTaxDiscount.Value);
        double v = PoliticalQuantities.Clamp01(r.Rule[0]) * (deliver + (1.0 - deliver) * PoliticalQuantities.Clamp01(r.AdminFill)) + PoliticalQuantities.Clamp01(r.Rule[1]) * deliver;
        return !(v >= 0 && v <= 1) ? 1.0 : v;
    }

    internal static double AvgRegionCoreShare(Region r)
    {
        double core = 0, size = 0;
        foreach (var p in r.Pops) if (!p.IsSoldier) { core += p.CoreEthnicShare.Value * p.Size; size += p.Size; }
        return size > 1e-9 ? core / size : 1.0;
    }

    internal static double SoldierHoldShare(World w, Coefficients c, double[] curCoord, Polity attractor, out double sCur, out double sAtt, out double totalWeight)
    {
        var aggS = Ideologies.Soldiers(w, out totalWeight);
        var attCoord = Ideologies.BasePolityCoord(attractor);
        sCur = Ideologies.SupportAt(aggS, curCoord, c.IdeologyAffinitySlope);
        sAtt = Ideologies.SupportAt(aggS, attCoord, c.IdeologyAffinitySlope);
        return 1.0 - Ideologies.DefectionShare(aggS, curCoord, attCoord, c.IdeologyAffinitySlope);
    }

    public static double RevolutionPressure(World w)
        => PoliticalQuantities.ChallengeRatio(w.ReformistPower + w.RadicalPower, PoliticalQuantities.EffectiveCoerce(w, w.Coef));

    public static double GiniIndex(World w)
    {
        var wpcList = new List<(double pc, double size)>();
        foreach (var gp in w.AllPops()) { if (gp.Size <= 1e-9) continue; wpcList.Add((Math.Max(0, gp.Savings.Value) / gp.Size, gp.Size)); }
        double gini = 0;
        if (wpcList.Count > 1)
        {
            wpcList.Sort((a, b) => a.pc.CompareTo(b.pc));
            double totSize = 0, totWealth = 0; foreach (var e in wpcList) { totSize += e.size; totWealth += e.pc * e.size; }
            if (totSize > 1e-9 && totWealth > 1e-9)
            {
                double cumX = 0, cumY = 0, area = 0;
                foreach (var e in wpcList)
                {
                    double prevX = cumX, prevY = cumY;
                    cumX += e.size / totSize; cumY += e.pc * e.size / totWealth;
                    area += (cumX - prevX) * (cumY + prevY);
                }
                gini = 1.0 - area;
            }
        }
        return PoliticalQuantities.Clamp01(gini);
    }

    internal static bool IsMassPop(Pop p) => p.IsCommoner && !p.IsModernElite;

    public static double AvgMassMilitancy(World w)
    {
        double mil = 0, size = 0;
        foreach (var p in w.AllPops())
            if (IsMassPop(p)) { mil += p.Militancy * p.Size; size += p.Size; }
        return !(size > 1e-9) ? 0 : mil / size;
    }

    /// <summary>天命の目標の材料 2 つ＝大衆の暮らしの評価と飢えの評価（目標は 0.5＋2 つの和を 0〜1 に収めた値）。本体（Step）と、AI の税の選びの見込み（<see cref="LegitimacyFlowAt"/>）が同じ 1 本を呼ぶ。</summary>
    internal static (double Living, double Food) MandateParts(Coefficients c, double want, double foodFill)
        => (-c.WantWeight * want, Math.Min(0, foodFill - c.DynMandateFoodAnchor));

    /// <summary>人数×政治意識の和と人数の和（全ての層・兵士も入れる）＝国の平均の意識の元。動員の測り（<see cref="MeasureMobilization"/>）と、AI の税の選びの見込みが同じ 1 本を呼ぶ。</summary>
    internal static (double ConscSum, double SizeSum) ConsciousnessSum(World w)
    {
        double sum = 0, size = 0;
        foreach (var p in w.AllPops()) { sum += p.Consciousness * p.Size; size += p.Size; }
        return (sum, size);
    }

    /// <summary>正統性の自然回復（1 四半期）＝回復の速さ×1 までの残り×天命の倍率。理由の記録と、AI の税の選びの見込みが同じ 1 本を呼ぶ（歩みの行〔Step の leg〕と同じ式＝番人の指紋が見る行なので字のまま残す。ずれは試験 AiTaxTests.T14b が見る）。</summary>
    internal static double LegitimacyRegen(World w, Coefficients c, double dynRegenMul) => c.LegitimacyRegenRate * Math.Max(0, 1 - w.Legitimacy) * dynRegenMul;

    /// <summary>天命→正統性の侵食と回復の倍率（字の読めない人の割合と、国の宗教の法・聖職者の数で弱まる）。名君＝侵食が鈍る／暗君＝加速。[PORT:P3]</summary>
    internal static (double Erode, double Regen) MandateMuls(World w, Coefficients c, double mandate, double uneduShare, bool clergyModeled, double clergySize)
    {
        double dynE = (mandate - 0.5) * 2.0 * uneduShare;
        {   // 天命の宗教媒介
            double lawOpen = w.StateReligion switch { StateReligionLaw.InnerFreedom => 0.85, StateReligionLaw.ReligiousFreedom => 0.7, StateReligionLaw.StateAtheism => 0.0, _ => 1.0 };
            double illit = uneduShare * w.TotalPopulation;
            double capacity = clergyModeled && illit > 1e-9 ? Math.Min(1.0, clergySize / (illit * c.ClergyMediationPerCapita)) : 1.0;
            dynE *= 1.0 - (1.0 - lawOpen * capacity);
        }
        return (1.0 - c.DynMandateAmplify * dynE, 1.0 + c.DynMandateAmplify * dynE);
    }

    /// <summary>正統性の侵食（1 四半期）＝制度の隔たり＋立憲君主の反王党派の議席＋一党支配。</summary>
    internal static double LegitimacyErosion(World w, Coefficients c, double avgConsc, double dynErodeMul, out double institutionalGap, out double constErode, out double domErode)
    {
        institutionalGap = avgConsc * Math.Max(0, c.RepresentationThreshold - w.Freedom); constErode = domErode = 0;
        double erosion = (c.LegitimacyErosionRate * institutionalGap) * dynErodeMul;
        if (!w.ParliamentEnabled) return erosion;
        double maxSeat = Math.Max(w.PartySeats[0], Math.Max(w.PartySeats[1], w.PartySeats[2]));
        if (w.Polity == Polity.ConstitutionalMonarchy)
        {
            constErode = c.ConstMonarchyErosion * (w.PartySeats[1] + w.PartySeats[2]) * dynErodeMul;
            erosion += constErode;
        }
        if (PolicyPreferences.HasLegislature(w.Polity) && maxSeat > c.PartyDominanceThreshold.Value)   // (1746) 満足度の門を消した（基線で 93% の四半期が開いていた）
        {
            domErode = c.DominanceLegitimacyErosion * (maxSeat - c.PartyDominanceThreshold.Value) / (1 - c.PartyDominanceThreshold.Value) * dynErodeMul;
            erosion += domErode;
        }
        return erosion;
    }

    /// <summary>天命が目標に着いた時の、1 四半期の正統性の動き（回復−侵食・法の代価は入れない）。大衆の不満度 <paramref name="want"/> と国の食の届き <paramref name="foodFill"/> を変えた時の差を、AI の税の選びが読む。</summary>
    internal static double LegitimacyFlowAt(World w, Coefficients c, double want, double foodFill, double uneduShare, bool clergyModeled, double clergySize, double avgConsc)
    {
        var (living, food) = MandateParts(c, want, foodFill);
        double mandate = PoliticalQuantities.Clamp01(0.5 + (living + food));
        var (erode, regen) = MandateMuls(w, c, mandate, uneduShare, clergyModeled, clergySize);
        return LegitimacyRegen(w, c, regen) - LegitimacyErosion(w, c, avgConsc, erode, out _, out _, out _);
    }

    /// <summary>(1746) 大衆の規模加重の平均 R−s（<see cref="LivingWant"/>）。不満度 D＝Clamp01(WantWeight×Pos(R−s)) の Pos と切りを外した符号つきの形の材料＝協力度と天命が読む（中立点は参照点）。</summary>
    public static double AvgMassLivingWant(World w)
    {
        double want = 0, size = 0;
        foreach (var p in w.AllPops())
            if (IsMassPop(p)) { want += LivingWant(p) * p.Size; size += p.Size; }
        return !(size > 1e-9) ? 0 : want / size;
    }

    public static double AvgMassDiscontent(World w)
    {
        var c = w.Coef;
        double dis = 0, size = 0;
        foreach (var p in w.AllPops())
            if (IsMassPop(p)) { dis += Discontent(w, c, p) * p.Size; size += p.Size; }
        return !(size > 1e-9) ? 0 : dis / size;
    }
}
