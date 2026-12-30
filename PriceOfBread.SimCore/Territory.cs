namespace PriceOfBread.SimCore;

public static class Territory
{
    private const double MaxMigrationFraction = 0.2;

    /// <summary>(1575) S10-048 国ごとの州の間の距離の表（州の並び×州の並び・まだ求めていない組は NaN）。州の並びが変われば作り直す。
    /// 国（World）に弱く結び付けて持つ＝セーブに載らない・ロードの後は作り直す。値は Geo.DistanceKm の同じ式。</summary>
    internal sealed class RegionKmTable
    {
        internal Region[] Regs = [];
        internal double[] Km = [];
    }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, RegionKmTable> KmTables = new();

    internal static RegionKmTable KmTableFor(World w, List<Region> active)
    {
        var t = KmTables.GetValue(w, static _ => new RegionKmTable());
        bool same = t.Regs.Length == active.Count;
        for (int i = 0; same && i < active.Count; i++) same = ReferenceEquals(t.Regs[i], active[i]);
        if (!same)
        {
            int k = active.Count;
            t.Regs = active.ToArray();
            t.Km = new double[k * k];
            System.Array.Fill(t.Km, double.NaN);
        }
        return t;
    }

    internal static double PairKm(RegionKmTable t, int s, int d, double[] lat, double[] lon)
    {
        ref double slot = ref t.Km[s * t.Regs.Length + d];
        if (double.IsNaN(slot)) slot = Geo.DistanceKm(lat[s], lon[s], lat[d], lon[d]);
        return slot;
    }

    public static void Step(World w, Coefficients c)
    {
        var active = new List<Region>();
        foreach (var r in w.Regions) active.Add(r);
        int k = active.Count;
        if (k < 2) return;

        var opp = new double[k]; var dv = new double[k]; var stay = new double[k]; var lat = new double[k]; var lon = new double[k]; var classes = new int[k];
        for (int i = 0; i < k; i++)
        {
            var r = active[i];
            opp[i] = OppChecked(r, c);
            dv[i] = MoveValue(r, opp[i]);   // (1349) 行き先の値打ちに残る値打ちと同じ食の充足（MoveValue）
            stay[i] = StayValue(r, opp[i], c);   // (1335) 越境と同じ残る値打ち（StayValue）
            (lat[i], lon[i]) = Places.Coord(r.Name);
            foreach (var p in r.Pops) if (!p.IsSoldier) classes[i] |= 1 << p.ClassId;
        }
        var kmT = KmTableFor(w, active);   // (1575) S10-048 州の間の距離は国ごとの表から引く（州の並びが変われば作り直す）
        var plan = new List<(int S, int D, double F)>();
        var inflow = new double[k];
        var gap = new double[k];
        var size0 = new double[k][];
        long seenPairs = 0;
        for (int s = 0; s < k; s++)
        {
            if (!double.IsFinite(stay[s])) continue;
            seenPairs += k;
            double gMax = 0, wSum = 0;
            for (int d = 0; d < k; d++)
            {
                gap[d] = 0;
                if (d == s || !double.IsFinite(dv[d])) continue;
                double g = dv[d] - stay[s] - c.TransportFriction;
                if (!(g > 0)) continue;
                double km = PairKm(kmT, s, d, lat, lon);   // (1575) S10-048
                g -= EntryFrictionTerm(km, c);
                if (!(g > 0)) continue;
                gap[d] = g; wSum += g;
                if (g > gMax) gMax = g;
            }
            if (!(wSum > 0)) continue;
            double fraction = PoliticalQuantities.ClampOr(c.RegionMobility * gMax, 0, MaxMigrationFraction, 0.0);
            size0[s] = new double[active[s].Pops.Count];
            for (int i = 0; i < size0[s].Length; i++) size0[s][i] = active[s].Pops[i].Size;
            for (int d = 0; d < k; d++)
            {
                if (!(gap[d] > 0)) continue;
                double f = fraction * (gap[d] / wSum);
                plan.Add((s, d, f));
                inflow[d] += f * Movable(active[s], classes[d]);
            }
        }
        w.Cost[CostLedger.MigrationPairs] += seenPairs;
        var scale = new double[k];
        for (int d = 0; d < k; d++) if (inflow[d] > 0) scale[d] = ReceiveScale(active[d], inflow[d], c);
        foreach (var (s, d, f) in plan)
        {
            double g = f * scale[d];
            if (g > 0) MoveRegion(active[s], active[d], g, size0[s]!, c);
        }
    }

    internal static double MigrationDecay(double km, Coefficients c)
        => c.MigrationDistanceScale > 0 ? 1.0 / (1.0 + km / c.MigrationDistanceScale) : 1.0;   // (1408) 項 6：時代の伸縮の因子 EraFactor（常に 1.0）を外した

    internal static double EntryFrictionTerm(double km, Coefficients c)
        => c.MigrationDistanceScale > 0 ? c.TransportFriction * km / c.MigrationDistanceScale : 0.0;

    private static double Movable(Region src, int dstClasses)
    {
        double m = 0;
        foreach (var sp in src.Pops)
            if (sp.IsCommoner && (dstClasses >> sp.ClassId & 1) != 0) m += sp.Size;
        return m;
    }

    private static double ReceiveScale(Region dst, double planned, Coefficients c)
    {
        double cap = (Calendar.PerQuarterToPerMonth(c.ImmigrationReceiveCapPerQuarter) * ReceiveRoom(dst, c) * AbsorbFoodHousing(dst, c)).Value;   // 行き先の空き×率×(食×住居)^指数
        return planned <= cap ? 1.0 : cap > 0 ? cap / planned : 0.0;
    }

    private static double OppChecked(Region r, Coefficients c)
    {
        double o = Opportunity(r, c);
        if (Simulation.ConservationProbe && !double.IsFinite(o))
            Console.Error.WriteLine($"[非有限診断] Territory.Opportunity {r.Name}={o}　pop={r.SumPopulation()} 賃金P={r.WagePremium} 工業={r.TotalIndustrialization} 住居={r.HousingFill} 耕地={r.ArableLand} 生産性={r.ProductivityBonus}");
        return o;
    }

    internal static double Opportunity(Region r, Coefficients c)
    {
        double pop = r.SumPopulation();
        double land = LandFactor(r, r.SumRuralPopulation(), c);
        double wagePull = 1.0 + c.OpportunityWageWeight * (r.WagePremium - 1.0);
        if (!(pop >= 1.0)) return r.ProductivityBonus * wagePull * land;
        // (2008) c289mu：失業の率 (1−失業÷人口) を直に掛けない（思想⑨・2 の 80）＝失業の水準は稼ぎ wagePull（失業者の稼ぎ 0 を含む 1 人あたりの稼ぎ）・行き先の職の空きは JobRoom が数える。
        // (2198) c338md：不満度・闘争度・犯罪を読まない（台帳 A138・名簿 121）。値打ちの中で飢えを数えるのは StayValue・MoveValue の食の充足だけ（国をまたぐ側は流出の上限の緩めにも食の充足が入る＝国をまたぐ移民の作り直し A090）。
        double housingFriction = 1.0 - c.HousingMigrationFriction * (1.0 - r.HousingFill);
        return r.ProductivityBonus * wagePull * land * housingFriction;
    }

    internal static double LandFactor(Region r, double ruralLabor, Coefficients c)
    {
        if (r.ArableLand >= 1e8) return 1.0;
        double ratio = r.ArableLand / Math.Max(1.0, ruralLabor);
        return Math.Min(1.0, DetMath.Pow(ratio, c.LandDiminishExponent));
    }

    internal static double Holding(Region r, Coefficients c)
    {
        if (r.ArableLand >= 1e8) return 1.0;
        double ratio = r.ArableLand / Math.Max(1.0, r.SumRuralPopulation());
        return DetMath.Pow(Math.Max(1.0, ratio), c.LandDiminishExponent);
    }

    /// <summary>(1335) c140hf：出る州の残る値打ち＝機会×残る人の土地の持ち分×食の充足（越境の送出 MultiNationSim.StepMigration と国内の Step〔旗 DomesticStayFoodFill 1〕が呼ぶ 1 本）。</summary>
    internal static double StayValue(Region r, Coefficients c) => StayValue(r, Opportunity(r, c), c);

    internal static double StayValue(Region r, double opportunity, Coefficients c) => opportunity * Holding(r, c) * r.FoodFill;

    /// <summary>(1349) c142ds：行き先の値打ち＝機会×食の充足（残る値打ち StayValue と同じ食の項・持ち分は掛けない）。国内の Step と越境の MultiNationSim.MigrateBetweenNations が旗 DestFoodSymmetric 1 で呼ぶ 1 本。</summary>
    internal static double MoveValue(Region r, double opportunity) => opportunity * r.FoodFill;

    /// <summary>(1436) c154ha：受け入れの上限の〈量〉＝行き先の空き（千人）＝農村の空き max(0, 耕地−農村)＋職の空き。耕地 ≥1e8 は土地の制約なし（LandFactor と同じ切り）。
    /// 国内（ReceiveScale）と越境（CrossBorderRecvCap）が呼ぶ 1 本。</summary>
    internal static double ReceiveRoom(Region r, Coefficients c)
        => (r.ArableLand >= 1e8 ? r.ArableLand : Math.Max(0.0, r.ArableLand - r.SumRuralPopulation())) + JobRoom(r, c);

    /// <summary>(1449) 越境の 1 州の受け入れの上限（千人/四半期）＝率×行き先の空き×法の率×(食×住居)^指数（国内の ReceiveScale と同じ空きと同じ (食×住居)^指数・(1443)）。
    /// 読み手＝MultiNationSim.MigrateBetweenNations（州の上限）と SelfPlay の移民制限法の締める段の目標（法の率 1 の上限の州の和・(1458)）。</summary>
    internal static double CrossBorderRecvCap(Region r, Coefficients c, double lawCap)
    {
        double capRate = c.ImmigrationReceiveCapPerQuarter.Value;
        return capRate * ReceiveRoom(r, c) * lawCap * AbsorbFoodHousing(r, c);
    }

    /// <summary>(1436) 職の空き（千人）＝一般の労働の市場の前の清算の足りない量（LastShortage・労働の単位）を頭数へ換えた物。
    /// ＝人力の売り手の頭数×不足÷(人力の産出＋不足)（上限は頭数・(1443)）。(1766) 頭数の配りの下では頭数は POP ごとに 1 回・産出は全ての労働力の作り手。</summary>
    internal static double JobRoom(Region r, Coefficients c)
    {
        if (Catalog.LaborId >= r.Markets.Length) return 0.0;
        double shortage = r.Markets[Catalog.LaborId].LastShortage;
        if (!(shortage > 0)) return 0.0;
        double heads = 0, output = 0;
        // (1766) c227mw 頭数の配りの下：頭数は POP ごとに 1 回・産出はその POP の全ての労働力の作り手（人力と並存レシピ）＝不足の単位を同じ人が作る単位で人へ換える
        int np = r.Pops.Count;
        System.Span<bool> seen = np <= 256 ? stackalloc bool[np] : new bool[np];
        foreach (var s in r.Producers)
        {
            if (!EconomyStep.IsHeadsShareLabor(s) || (uint)s.LaborPopIndex >= (uint)np) continue;
            if (!seen[s.LaborPopIndex]) { seen[s.LaborPopIndex] = true; heads += r.Pops[s.LaborPopIndex].Size; }
            output += s.MadeOutput;   // (b1219 board2 L1) 作った量
        }
        return heads * shortage / (output + shortage);   // (1443) 不足＞0＝分母は正
    }

    /// <summary>(1436) 受け入れの能力＝(食×住居)^指数（土地は空きの量 ReceiveRoom が読む＝同じ原因を 2 回読まない）。</summary>
    internal static double AbsorbFoodHousing(Region r, Coefficients c)
    {
        if (!(c.ImmigrationAbsorbExponent > 0)) return 1.0;
        double slack = PoliticalQuantities.Clamp01(r.FoodFill) * PoliticalQuantities.Clamp01(r.HousingFill);
        if (!(slack > 0)) return 0;
        return DetMath.Pow(slack, c.ImmigrationAbsorbExponent);
    }

    private static void MoveRegion(Region src, Region dst, double fraction, double[] size0, Coefficients c)
    {
        for (int i = 0; i < src.Pops.Count; i++)
        {
            var sp = src.Pops[i];
            if (sp.Closed || sp.IsSoldier || sp.IsCriminal) continue;
            double moveSize = size0[i] * fraction;
            if (!(moveSize > 1e-9)) continue;
            if (dst.PopOf(sp.ClassId) is not { } dp) continue;
            MoveBetweenRegions(sp, dp, moveSize, c);
            if (Instruments.On) Instruments.Migrated(src, dst, moveSize);
        }
    }
    internal static void MoveBetweenRegions(Pop sp, Pop dp, double moveSize, Coefficients c) => Pop.Blend(sp, dp, moveSize);

    internal enum Rehoming
    {
        Ceded,
        Seceded,
        Returned,
        Sovereign,
    }

    /// <summary>建国の時：<paramref name="leaving"/> が建てる国と親の国で、中核の民族が同じか。札が同じでも、出て行く人が親の国で中核でなければ、新しい国の中核はその人たち＝違う。植民地だけの独立も同じ。</summary>
    internal static bool SameCoreOnFounding(World parent, IReadOnlyList<Region> leaving)
        => leaving.Any(r => r.Tier != RegionTier.Colonial)
           && Diplomacy.MajorityCultureReligion(leaving, null).culture is { Length: > 0 } c && c == Diplomacy.MajorityCultureReligion(parent).culture && MainlyCore(leaving, c);

    /// <summary>再併合の時：<paramref name="returning"/> の国と、それを戻した後の親の国で、中核の民族が同じか。親に残った州だけで数えると、中核の人が出て行った間に替わった札と比べてしまう。</summary>
    internal static bool SameCoreOnReturn(World parent, IReadOnlyList<Region> returning)
        => returning.Any(r => r.TierInParent is { } t && t != RegionTier.Colonial)
           && Diplomacy.MajorityCultureReligion(returning, null).culture is { Length: > 0 } c && c == Diplomacy.MajorityCultureReligion([.. parent.Regions, .. returning], null).culture;

    /// <summary>植民地格でない州の、文化の札が <paramref name="culture"/> の人のうち、中核の人が中核でない人より少なくないか。</summary>
    private static bool MainlyCore(IReadOnlyList<Region> regions, string culture)
    {
        double core = 0, other = 0;
        foreach (var r in regions)
            if (r.Tier != RegionTier.Colonial && r.Culture == culture)
                { double k = Diplomacy.CoreHeads(r); core += k; other += r.SumPopulation() - k; }
        return core >= other;
    }

    internal static void Rehome(Region r, Rehoming how, bool sameCore = false)
    {
        // (2057) c302tx 州が移っても市場の月の帳（作った分・売れた量・輸入・輸出・不足・世帯の買い・前の在庫）は 0 に戻さない＝州と一緒に移る。
        //   旧＝0 に戻し、移した州は次の月まる 1 か月、値段の歩（MarketFlow の流れ・在庫の側・輸出）と次の Run の初め（PrevImport の写し・SubsistenceHead の売れ）で
        //   〈作った分 0・輸出 0・輸入 0・売れた量 0〉と読まれて値段が跳ねた。帳（在庫＝前の在庫＋作った分＋輸入−売れた量−輸出）は移す前に閉じている＝書き直さない。
        //   月の帳を戻すのは今どおり次の EconomyStep.Run の初め。経緯は docs/history/Territory.cs.md の Rehome の節。
        switch (how)
        {
            case Rehoming.Ceded:
                if (r.Tier != RegionTier.Colonial) r.Tier = RegionTier.Integrated;
                if (!sameCore) foreach (var p in r.Pops) p.CoreEthnicShare = new Share(0.0);
                r.TierInParent = null;
                break;
            case Rehoming.Seceded:
                if (!sameCore) foreach (var p in r.Pops) p.CoreEthnicShare = new Share(1.0) - p.CoreEthnicShare;
                r.TierInParent = r.Tier;
                r.AnnexBaggage = 0;
                break;
            case Rehoming.Returned:
                if (!sameCore) foreach (var p in r.Pops) p.CoreEthnicShare = new Share(1.0) - p.CoreEthnicShare;
                if (r.TierInParent is { } tp) r.Tier = tp;
                r.TierInParent = null;
                break;
            case Rehoming.Sovereign:
                r.Tier = RegionTier.Core;
                r.Dominance = 1.0;
                break;
        }
    }

    internal static int DroppedStateTarget(int target, int units) => Math.Min(target, units);

    internal static double TransferRegion(World from, World? to, Region r, Rehoming how, bool sameCore = false)
    {
        Instruments.ClsXferIfOn(from, to, r);   // (1946) clsflow_s の xferOutK・xferInK（計器・力学の値を書かない）
        bool wasCapital = r.Id == 0;
        MoneyStock S = r.SumSavings(), D = default; double P = r.SumPopulation();
        foreach (var p in r.Pops) D += p.Debt;
        MoneyStock B = S - D;
        double sh = Transport.SeaShare(Transport.ShareBasis(from, from.Coef), r, from.Coef);
        if (!(sh > 0)) sh = 0;
        Transport.NoteRailMove(from, r);
        double ship = from.ShipCapacity * sh;
        from.ShipCapacity -= ship;
        from.Regions.Remove(r);
        if (how == Rehoming.Ceded && r.FleetUnits is { } cededFleet)
        {
            var homeReg = wasCapital ? NextCapital(from) : from.Regions.Find(q => q.Id == 0);
            if (homeReg is not null)
            {
                var dstFleet = homeReg.FleetUnits ??= new double[cededFleet.Length];
                double returned = 0;
                for (int k = 0; k < cededFleet.Length && k < dstFleet.Length; k++) { dstFleet[k] += cededFleet[k]; returned += cededFleet[k]; }
                r.FleetUnits = null;
                if (Instruments.On) Instruments.FleetReturned(from, returned);
            }
        }
        from.CumulativeTradeFlow -= B; from.NotTrade(-B); from.PopulationDelta -= P;
        if (Instruments.On) Instruments.InheritIntentBefore(from, r, how);
        foreach (var pr in r.Producers) { pr.StateTarget = DroppedStateTarget(pr.StateTarget, World.CeilUnits(pr, from.Coef, r.SlotsPlaced)); pr.FrozenLandRentPerMonth = null; }
        if (Instruments.On) Instruments.InheritIntentAfter(from, r);
        MoneyStock Din = D, Bin = B;
        if (to is not null && to.FxRate != from.FxRate)
        {
            MoneyStock Sin = default; Din = default;
            foreach (var p in r.Pops) { p.Rebase(from, to); Sin += p.Savings; Din += p.Debt; }
            Bin = Sin - Din;
            foreach (var m in r.Markets) { m.Price = m.Price * from.FxRate / to.FxRate; m.ReservationWage = m.ReservationWage * from.FxRate / to.FxRate; }   // 値段の数字も貯蓄と同じ率で先の通貨へ＝金建ての値段と買える量は移る前と同じ（お金の量でない＝台帳に積まない・工事の日払い ConstructionPayPerDay は参照価格の単位＝換算しない）
            double k = from.FxRate / to.FxRate;   // 先月の帳＝作り手の売上と費用・精算済みの国の支出（次の月初の請求と歳入の基数が読む）。画面の累計（教育費・専売益）は換算しない・月初に書き直す予算の欄は下で 0 にする
            foreach (var pr in r.Producers) { pr.LastRevenue *= k; pr.LastCost *= k; }
            for (int i = 0; i < r.StateSpent.Length; i++) r.StateSpent[i] *= k;
        }
        if (Instruments.On) Instruments.RegionMoved(from, to, r, how);
        from.Bank!.Carry(to?.Bank, D, Din);
        if (to is not null)
        {
            Adopt(to, r);
            r.AnnexBaggage = to.SelfPower is { } tp && tp.Id == r.OriginPowerId ? 0.0 : P;
            foreach (var p in r.Pops) Fiscal.BookForeignDebt(p, p.BondHoldings, from, to);
            to.CumulativeTradeFlow += Bin; to.NotTrade(Bin); to.PopulationDelta += P;
            Transport.Receive(to, ship, from.ShipSteamShare.Value);
        }
        if (wasCapital) { var cap = NextCapital(from); Instruments.CapColPickIfOn(from); if (cap is not null) from.SetCapital(cap); Instruments.CapColSetIfOn(from); }   // (1304) c135nc capcol_s の受け口
        bool backToColony = how == Rehoming.Returned && r.TierInParent == RegionTier.Colonial && r.Tier != RegionTier.Colonial;
        RegionTier tierLeft = r.Tier;
        Rehome(r, how, sameCore);
        if (how == Rehoming.Ceded && to is not null)
        {
            if (r.Rule.Length == 4) { r.Rule[1] += r.Rule[0]; r.Rule[0] = 0; }
            if (to.SelfPower is { } tsp)
            {
                string key = tsp.BaseName.Length > 0 ? tsp.BaseName : tsp.Name;
                for (int k = 0; k < r.ForeignShares.Length && k < r.ForeignRulers.Length; k++)
                    if (r.ForeignRulers[k] == key) r.ForeignShares[k] = 0;
            }
        }
        r.MilitaryBudget = r.NavalBudget = r.AdminBudget = r.InfraBudget = r.SoldierPayBudget = 0; r.NavalOrder = null;   // 前の国の予算を、新しい国の請求として読ませない（どれも次の月初に書き直す）
        if (backToColony && to?.Diplomacy is { } dg)
        {
            if (tierLeft == RegionTier.Core) dg.SovereignColonialRegions--;
        }
        return ship;
    }

    internal static Region? NextCapital(World from, IReadOnlyList<Region>? leaving = null)
    {
        // (1332) c139nc 格の順：leaving の外で最も高い格（Core＞Integrated＞Colonial＝Model.cs の RegionTier の並び）の州だけから選ぶ（(1694) c205fl 旗 NextCapitalCoreFirst・NextCapitalHomeFirst の焼き込み）
        RegionTier top = RegionTier.Colonial;
        foreach (var q in from.Regions) if (!(leaving is not null && leaving.Contains(q)) && q.Tier < top) top = q.Tier;
        Region? cap = null; double capBest = double.MinValue;
        foreach (var q in from.Regions)
        {
            if ((leaving is not null && leaving.Contains(q))) continue;
            if (q.Tier != top) continue;
            double g = q.OutputRefValue();   // (1392) 州の産出の参照価値＝Region.OutputRefValue（同じ式・同じ順）
            if (g > capBest || (g == capBest && (cap is null || q.Id < cap.Id))) { capBest = g; cap = q; }
        }
        return cap;
    }

    internal static void Adopt(World to, Region r)
    {
        int id = 1; foreach (var q in to.Regions) if (q.Id >= id) id = q.Id + 1;
        r.Id = id;
        to.Regions.Add(r); r.Discovered = to.Discovered; r.PriceLevel = to.PriceLevel;   // (1654) c196dr 州の解禁の表を受け手の国の配列へ（割譲・返還・植民の全ての口・参照で写さない）・(1672) 州の物価も受け手の国の物価へ（次の日の写しを待たない）
    }
}
