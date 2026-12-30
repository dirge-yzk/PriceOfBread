namespace PriceOfBread.SimCore;

public static class LaborSupply
{
    private static bool HasSchool(Region r) => Catalog.EducationId < r.Markets.Length;

    private static double Need(double supplyFill) => PoliticalQuantities.Clamp01(1.0 - supplyFill);

    public static double FemaleParticipation(Region r, Coefficients c, double supplyFill)
        => PoliticalQuantities.Clamp01(c.FemalePartBase + c.FemaleNeedWeight * Need(supplyFill) * r.WomenWageRetention);

    public static double ChildLaborRate(Pop p, Region r, Coefficients c, double supplyFill)
    {
        double schoolAttend = SchoolAttend(p, r, supplyFill);
        return PoliticalQuantities.Clamp01(r.ChildLaborLegal * (1.0 - schoolAttend));
    }

    /// <summary>(2414) c384led 10〜14 歳の子のうち学校に居る割合（児童労働の式の就学の項を括り出した物＝同じ式）。</summary>
    internal static double SchoolAttend(Pop p, Region r, double supplyFill)
        => HasSchool(r) ? p.EducationFill * (1.0 - Need(supplyFill)) : 0.0;

    /// <summary>大人の働き手（人口 1 人あたり・成人男性に直した人数）＝15〜64 歳の男＋女×参加×女の重み＋老いの割引×（65 歳以上の同じ和）。</summary>
    internal static double AdultWork(double[] ages, Coefficients c, double part, double wF)
        => Pop.AgeShareOfSpan(ages, AgeSpan.Work15To65, 0) + Pop.AgeShareOfSpan(ages, AgeSpan.Work15To65, 1) * part * wF
         + c.OldLaborFactor * (Pop.AgeShareOfSpan(ages, AgeSpan.Old65Up, 0) + Pop.AgeShareOfSpan(ages, AgeSpan.Old65Up, 1) * part * wF);

    // (2210) c340lb 労働の基準＝世界の定数（台帳 A143 の線 1）。標準の人口・動力 0・子の労働 0 の働き手で割る＝能力の 1 は〈標準の人口〉。
    // 兵士を抜かれた層・戦死で男が減った層は 1 を下回り、機械と子の労働で上回る。基準に子の労働 0 を取るので、子が全員働くと 9.3% 上ぶれる（作り方の 7.0 の水準と一緒に農の手間の線で決める）。
    /// <summary>技師の標準の人口の、大人の女の割合。Simulation が開幕の技師に置く値と同じ（ずれは LaborBaseTests が見る）。</summary>
    internal const double EngineerAdultFemaleShare = 0.02;
    private static readonly double[] EngineerAges = StdEngineerAges();

    private static double[] StdEngineerAges()
    {
        var p = new Pop();
        p.SetAdultFemaleShare(EngineerAdultFemaleShare);
        return p.Ages;
    }

    /// <summary>手作業の基準（工場労働力か農業労働力を売る層）。</summary>
    internal static double HandLaborBase(Coefficients c) => AdultWork(Pop.StdAgesRef, c, c.FemalePartBase, c.FemaleHandLaborWeight);

    /// <summary>技師の基準（高度労働力だけを売る層）。</summary>
    internal static double EngineerLaborBase(Coefficients c) => AdultWork(EngineerAges, c, c.FemalePartBase, 1.0);

    /// <summary>1 週の出来が一番多い時間。法の無い工場はこの時間まで働く（これより長くは疲れで出来が減る）。</summary>
    internal const double PeakWeekHours = 63.0;
    private const double WorkDaysPerWeek = 6.0;

    /// <summary>週 <paramref name="hours"/> 時間働いた 1 人の出来（疲れの無い時間に直した数）＝h÷(1＋(h÷63)の 8 乗÷7)。</summary>
    internal static double WeekOutput(double hours)
    {
        double x = hours / PeakWeekHours, x2 = x * x, x4 = x2 * x2;
        return hours / (1.0 + x4 * x4 / 7.0);
    }

    /// <summary>労働時間の法が全員に届いた時の、工場の働き手の出来の倍（法が無い時を 1）。無制限と 12 時間は 1＝縛らない。</summary>
    internal static double LawHoursOutput(WorkHours law)
        => WeekOutput(System.Math.Min(PeakWeekHours, law.Hours() * WorkDaysPerWeek)) / WeekOutput(PeakWeekHours);

    // === (2414) c384led 時間の帳（台帳 A184）：1 週 112 時間を 雇われ・自営・家事と自給・学校・仕事なし・休み へ分ける。画面と計器だけが読む（エンジンは読まない）===

    /// <summary>起きている時間＝1 日 16 時間×7 日（台帳 A145）。</summary>
    public const double AwakeWeekHours = 112.0;
    /// <summary>男の家事（週）＝日本の農家の壮年の男 年 423 時間の史料から置いた画面だけの数。</summary>
    public const double MenHouseworkWeekHours = 8.0;
    /// <summary>学校（週）＝日本の小学校 1 日 約 6 時間×6 日から置いた画面だけの数。</summary>
    public const double SchoolWeekHours = 36.0;

    /// <summary>1 人の 1 週の時間。<see cref="Rest"/>＝休み（残り）＝食事・身じたく・通勤を含む。</summary>
    public readonly record struct WeekTime(double Employed, double SelfEmployed, double Unpaid, double Idle, double School, double Rest)
    {
        /// <summary>休みを除いた和。</summary>
        public double Busy => Employed + SelfEmployed + Unpaid + Idle + School;
        public static WeekTime operator *(WeekTime t, double k) => new(t.Employed * k, t.SelfEmployed * k, t.Unpaid * k, t.Idle * k, t.School * k, t.Rest * k);
        public static WeekTime operator +(WeekTime a, WeekTime b) => new(a.Employed + b.Employed, a.SelfEmployed + b.SelfEmployed, a.Unpaid + b.Unpaid, a.Idle + b.Idle, a.School + b.School, a.Rest + b.Rest);
    }

    /// <summary>労働の作り手の行 1 本：能力 K・その月に作った量 M・市場の売れた割合 v（LastSold÷LastProduced）。</summary>
    internal readonly record struct LaborRow(double Capacity, double Made, double SoldRatio);

    /// <summary>稼ぐ枠のうちの割合。<see cref="Self"/>＝自分の畑と変換の時間 T÷(ΣK＋T)・<see cref="Sold"/>＝ΣM×v÷(ΣK＋T)・<see cref="Idle"/>＝残り（仕事なし）。</summary>
    internal readonly record struct TimeShares(double Self, double Sold, double Idle);

    /// <summary>作り手の行から 3 つの割合を出す。M が一時に K を超える月は分母の K を M と読む（割合の値域）。数でない値・分母 0 は仕事なし 1。
    /// 人数を読まない（時間の単位だけ）＝人口が増減しても動かない。</summary>
    internal static TimeShares TimeSharesOf(System.ReadOnlySpan<LaborRow> rows, double selfUnits)
    {
        double den = selfUnits > 0 ? selfUnits : 0.0, num = 0.0;
        double self = den;
        foreach (var r in rows)
        {
            double k = r.Capacity > 0 ? r.Capacity : 0.0, m = r.Made > 0 ? r.Made : 0.0, v = r.SoldRatio > 0 ? (r.SoldRatio < 1.0 ? r.SoldRatio : 1.0) : 0.0;
            den += k > m ? k : m;
            num += m * v;
        }
        if (!(den > 1e-12)) return new TimeShares(0.0, 0.0, 1.0);
        double a = self / den, s = num / den;
        if (a + s > 1.0) s = 1.0 - a;
        return new TimeShares(a, s, 1.0 - a - s);
    }

    public enum Person { Man, Woman, Child }

    /// <summary>1 人の 1 週。<paramref name="earnWeek"/>＝稼ぐ枠の元（工場労働者は 63−届き×(63−法の時間)・ほかは 63）。<paramref name="employedOfSold"/>＝売れた分のうち雇われの割合（工場・技師は 1・農民は鉱山の割合）。
    /// 女＝参加×枠・家事 63×(1−参加)・男＝枠・家事 8・子＝63×児童労働の率・学校 36×就学の割合・家事なし。65 歳以上は枠が <paramref name="oldFactor"/> 倍。</summary>
    internal static WeekTime TimeOf(Person who, bool old, double earnWeek, double participation, double childRate, double schoolAttend, double oldFactor, TimeShares sh, double employedOfSold)
    {
        double slot, housework = 0.0, school = 0.0;
        switch (who)
        {
            case Person.Man: slot = earnWeek; housework = MenHouseworkWeekHours; break;
            case Person.Woman: slot = participation * earnWeek; housework = PeakWeekHours * (1.0 - participation); break;
            default: slot = PeakWeekHours * childRate; school = SchoolWeekHours * schoolAttend; break;
        }
        if (old && who != Person.Child) slot *= oldFactor;
        double sold = slot * sh.Sold, emp = sold * employedOfSold, selfEmp = sold - emp;
        double unpaid = housework + slot * sh.Self, idle = slot * sh.Idle;
        double busy = emp + selfEmp + unpaid + idle + school;
        return new WeekTime(emp, selfEmp, unpaid, idle, school, AwakeWeekHours - busy);
    }

    /// <summary>層の時間の帳：15〜64 歳の男・65 歳以上の男・15〜64 歳の女・65 歳以上の女・10〜14 歳の子の 5 つの時間と、それぞれの人の割合（層の人数に対する割合）。
    /// 男・女は老いを混ぜた物、<see cref="Old"/> は 65 歳以上の男女、<see cref="Mean"/> は 10 歳以上の平均（人数で重みを付ける）。</summary>
    public sealed record TimeUse(WeekTime ManWork, WeekTime ManOld, WeekTime WomanWork, WeekTime WomanOld, WeekTime Child,
                                 double ManWorkShare, double ManOldShare, double WomanWorkShare, double WomanOldShare, double ChildShare)
    {
        public WeekTime Men => Mix(ManWork, ManWorkShare, ManOld, ManOldShare);
        public WeekTime Women => Mix(WomanWork, WomanWorkShare, WomanOld, WomanOldShare);
        public WeekTime Old => Mix(ManOld, ManOldShare, WomanOld, WomanOldShare);
        public double MenShare => ManWorkShare + ManOldShare;
        public double WomenShare => WomanWorkShare + WomanOldShare;
        public double Heads => MenShare + WomenShare + ChildShare;
        public WeekTime Mean => Heads > 1e-12 ? (Men * MenShare + Women * WomenShare + Child * ChildShare) * (1.0 / Heads) : default;
    }

    /// <summary>層の時間の帳。労働の財を売らない層（兵・資本家など）・倒産でない人の作り手の行が無い層は null（帯を出さない）。</summary>
    public static TimeUse? TimeUseOf(World w, Region r, Pop p)
    {
        int idx = r.Pops.IndexOf(p);
        if (idx < 0 || p.IsSoldier) return null;
        var rows = new System.Collections.Generic.List<LaborRow>();
        int good = -1;
        foreach (var s in r.Producers)
        {
            if (s.LaborPopIndex != idx || s.Bankrupt || !Catalog.IsLaborGood(s.GoodId)) continue;
            if (s.GoodId != Catalog.AdvLaborId && !EconomyStep.IsHumanLaborSupply(s)) continue;
            if (good < 0) good = s.GoodId;
            if (s.GoodId != good) continue;
            var m = r.Markets[s.GoodId];
            rows.Add(new LaborRow(s.Capacity, s.MadeOutput, m.LastProduced > 1e-9 ? m.LastSold / m.LastProduced : 0.0));
        }
        if (good < 0) return null;
        var c = w.Coef;
        var sh = TimeSharesOf(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(rows), p.SubsistenceUnits);
        bool farm = good == Catalog.FarmLaborId;
        double mine = 0.0;
        if (farm)
        {
            double all = 0.0, min = 0.0;
            foreach (var s in r.Producers)
            {
                if (s.Bankrupt) continue;
                foreach (var inp in s.Inputs)
                {
                    if (inp.GoodId != Catalog.FarmLaborId) continue;
                    double u = s.MadeOutput * inp.QtyPerOutput;
                    if (!(u > 0)) continue;
                    all += u; if (Catalog.IsMineral(s.GoodId)) min += u;
                }
            }
            mine = all > 0 ? min / all : 0.0;
        }
        double employedOfSold = farm ? mine : 1.0;
        double earn = PeakWeekHours;
        if (good == Catalog.LaborId)
        {
            double lawWeek = System.Math.Min(PeakWeekHours, w.WorkHours.Hours() * WorkDaysPerWeek);
            earn = PeakWeekHours - Politics.RegionStateReach(r) * (PeakWeekHours - lawWeek);
        }
        double part = FemaleParticipation(r, c, p.SupplyFill), childRate = ChildLaborRate(p, r, c, p.SupplyFill), attend = SchoolAttend(p, r, p.SupplyFill);
        double oldF = c.OldLaborFactor;
        double manW = Pop.AgeShareOfSpan(p.Ages, AgeSpan.Work15To65, 0), manO = Pop.AgeShareOfSpan(p.Ages, AgeSpan.Old65Up, 0);
        double womW = Pop.AgeShareOfSpan(p.Ages, AgeSpan.Work15To65, 1), womO = Pop.AgeShareOfSpan(p.Ages, AgeSpan.Old65Up, 1);
        double kid = Pop.AgeShareOfSpan(p.Ages, AgeSpan.Child10To15, -1);
        return new TimeUse(TimeOf(Person.Man, false, earn, part, childRate, attend, oldF, sh, employedOfSold), TimeOf(Person.Man, true, earn, part, childRate, attend, oldF, sh, employedOfSold),
            TimeOf(Person.Woman, false, earn, part, childRate, attend, oldF, sh, employedOfSold), TimeOf(Person.Woman, true, earn, part, childRate, attend, oldF, sh, employedOfSold),
            TimeOf(Person.Child, false, earn, part, childRate, attend, oldF, sh, employedOfSold), manW, manO, womW, womO, kid);
    }

    private static WeekTime Mix(WeekTime a, double wa, WeekTime b, double wb)
        => wa + wb > 1e-12 ? (a * wa + b * wb) * (1.0 / (wa + wb)) : a;

    /// <summary>働きに出る人の数（層の人数×働き手の割合＝失業保険 Fiscal.AloneShare と同じ数え方）×失業の率＝画面の失業者。</summary>
    public static double JobSeekers(Region r, Pop p, Coefficients c, double unemploymentRate)
    {
        double part = FemaleParticipation(r, c, p.SupplyFill);
        double wk = AdultWork(p.Ages, c, part, 1.0);
        double u = PoliticalQuantities.Clamp01(unemploymentRate);
        return p.Size * wk * u;
    }

    /// <summary>労働の単位数を、丸ごと働く 1 人（1 席＝<see cref="Simulation.SlotLaborPerHead"/> 単位）の人数へ。従業員の換算の 1 本。</summary>
    public static double FullTimeHeads(double laborUnits) => laborUnits / Simulation.SlotLaborPerHead;
}
