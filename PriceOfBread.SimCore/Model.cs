namespace PriceOfBread.SimCore;

public enum GoodTier { Staple, Daily, Luxury, Intermediate, Producer, Service }

public enum EducationLaw { None, Religious, Public, Compulsory }

public enum CrownForm { None, Absolutist, Despotic, Shogunate }

public enum SeizureForm { None, Bourgeois, Proletarian, Military, Anarchy }

public enum Polity
{
    Absolutist,
    Despotic,
    Shogunate,
    ConstitutionalMonarchy,
    Republic,
    BourgeoisDictatorship,
    ProletarianDictatorship,
    MilitaryDictatorship,
    Anarchy,
}

public enum PowerRank
{
    Minor,
    Middle,
    Secondary,
    Great,
}

public enum Ideology
{
    Traditionalism,
    Reactionism,
    Liberalism,
    Republicanism,
    Nationalism,
    Socialism,
    Communism,
    Anarchism,
    Imperialism,
    Fascism,
    Royalism,
}

public enum RegionState { Active, Locked }

public enum TreasuryCat
{
    Tax, Tariff, StateMonopoly, Borrow, Devalue, StateFactory, TributeIn, OtherIn,
    Army, Navy, Admin, Education, Welfare, Pension, EngineerInvite,
    Interest, DebtRepay, FactoryBuild, Subsidy, TributeOut, WarCost, OtherOut,
    Count,
}

public enum RegionTier { Core, Integrated, Colonial }

public enum Terrain { Plain, WaterMajor, WaterMinor, Hill, Forest, Mountain, Barren }

public enum Basin { Atlantic, Mediterranean, BlackSea, IndianOcean, Pacific, Baltic, RedSea, Caspian }
public static class Basins { public const int Count = 8; }

public sealed class Good
{
    public int Id;
    public string Name = "";
    public GoodTier Tier;

    public double BaseNeed;
    public double RefPrice;
    public double Elasticity;
    public bool IsColonial;
    public double WearRatePerMonth;
    public double Durability => 1.0 - WearRatePerMonth;
    public bool NonTradeable;
    public bool GrainChain;
    public double Nutrition;
}

public sealed class Pop
{
    public int ClassId;
    public string ClassName = "";
    public bool IsUrban;
    public double Size;
    public MoneyStock Savings { get => _savings; init => _savings = value; }
    private MoneyStock _savings;
    public MoneyStock Debt; internal double BillDue => Debt.Value > 0 ? Math.Min(Debt.Value, Math.Max(0, _savings.Value)) : 0.0;   // 荷の借りのうち、今の貯蓄で払える分＝返し残した商人の次の荷の枠（清算の頭で、返す前に読む）
    /// <summary>次の清算の頭で返す荷の代金＝翌月の食の代金 <paramref name="nextFood"/> と〈返した後の稼ぎに掛かる税〉の両方が残る、一番大きい額（借りまで）。返した額は稼ぎからも引かれる＝稼ぎに掛かる分は返すほど軽い。
    /// b＝貯蓄−食−稼ぎによらない税・E＝今の稼ぎ・K＝E に掛かる税：b≧E なら返した後の稼ぎは残らない＝b。違えば x＝b−K×(1−x÷E) を解いた (b−K)÷(1−K÷E)・b≦K なら返さない（率の和が 1 を超える層でも割り算が負に回らない）。
    /// 読むのは <see cref="Fiscal.BillKeep"/>（清算・社会移動の上の層の物差し・計器が同じ 1 本）。</summary>
    internal double BillBack(double nextFood, Fiscal.TaxAhead tax)
    {
        if (!(Debt.Value > 0)) return 0.0;
        double e = EarnedPerMonth.Value, b = _savings.Value - nextFood - tax.Fixed;
        if (b < e) b = b > tax.OnEarned ? (b - tax.OnEarned) / (1.0 - tax.OnEarned / e) : 0.0;
        return Math.Min(Debt.Value, Math.Max(0, b));
    }
    internal double CargoRoom => Math.Max(0.0, (_savings - Debt).Value);   // 商人の居ない州で、この層が引き受けられる荷の代金＝貯蓄−借り（手形を振り出しても返しても変わらない）
    public MoneyStock BondHoldings;
    public double NeedFill => NeedTotal > 1e-9 ? PoliticalQuantities.Clamp01(NeedMet / NeedTotal) : 1.0;   // (1746) 充足の比（不満度の材料だけが読む・旧の欄 Satisfaction の書き手 EconomyStep と同じ式）
    public double Satisfaction => NeedFill;   // (1746) 画面と Runner の読み口だけ（SimCore の判断は読まない・台帳 B018）
    public double Literacy;
    public double Consciousness;
    public double Militancy;
    public MoneyPerMonth LastEarnedPerMonth;
    public double[] IdeologyShares = new double[Ideologies.Count];
    public bool Closed;
    [System.NonSerialized] public double SubsistenceShare;
    /// <summary>(2414) c384led 自分の畑と変換に取った労働の単位（その月の Scratch.SsT の控え＝月の終わりに消える物を画面と計器のために残す）。毎月書き直す・保存に載せない・エンジンは読まない（読み手は LaborSupply.TimeUseOf だけ）。</summary>
    [System.NonSerialized] internal double SubsistenceUnits;
    public bool IsModernElite;
    public bool IsSoldier;
    public bool IsCommoner => !Closed && !IsSoldier;
    public bool IsCriminal => ClassId == PopClass.Criminal;
    public Share MilitiaShare;
    public double EducationFill = 1.0;
    public double LivingRef = -1.0;
    public double FoodRef = -1.0;

    public double SchoolingConvStock;   // 字の読める人 1 人あたりの、受けた教育の中身（Politics.ConsciousnessConversion の値の平均）。書くのは開幕・植民地の州・Blend・TechEducation.GrowLiteracy
    public double HealthFill;
    public double NewsFill;
    public double RadioFill;
    public Share UnemploymentRate;
    public Share UnemploymentEma = new Share(-1.0);
    public double[] Ages = StdAges();
    public Share ChildLaborRate;
    public Share CoreEthnicShare = new Share(1.0);

    public double MilLoss;   // (1984) 闘争度の目標の喪失の項（少数派＋外国の支配＋徴兵）＝表示と計器の内訳（旧 MilVoice・MilNation）
    public double MilFamine;

    public double RemainingBudget;
    public double GoodDemand;
    public double GoodNeed;
    public double NeedMet;
    public double NeedTotal;
    public double FoodMet;
    public double FoodNeed;
    public double SupplyFill
    {
        get
        {
            double need = FoodNeed + NeedTotal;
            if (!(need > 0)) return 1.0;
            double v = (FoodMet + NeedMet) / need;
            return PoliticalQuantities.Clamp01(v);
        }
    }
    public double FoodFill => FoodNeed > 1e-9 ? PoliticalQuantities.Clamp01(FoodMet / FoodNeed) : 1.0;
    public MoneyPerMonth PaidPerMonth;
    public MoneyPerMonth EarnedPerMonth;
    public MoneyPerMonth LandRentPerMonth;
    public MoneyPerMonth LandTaxBasisAdjPerMonth;
    public MoneyPerMonth IndustrialRentPerMonth;
    public MoneyPerMonth SubsistenceValuePerMonth;

    internal static void Carry(Pop from, Pop to, MoneyStock savings, MoneyStock debt, MoneyStock bond) => Carry(from, to, savings, debt, bond, savings, debt);

    internal static void Carry(Pop from, Pop to, MoneyStock savings, MoneyStock debt, MoneyStock bond, MoneyStock savingsIn, MoneyStock debtIn)
    {
        if (PopWindow.Verify) PopWindow.GuardWrite("運搬");
        from._savings -= savings; from.Debt -= debt; from.BondHoldings -= bond;
        to._savings += savingsIn; to.Debt += debtIn; to.BondHoldings += bond;
        if (Instruments.On) { Instruments.Sav(from, Instruments.SavKind.CarryOut, -savings.Value); Instruments.Sav(to, Instruments.SavKind.CarryIn, savingsIn.Value); Instruments.CearnCarryDebt(to, debtIn.Value); }
    }

    internal static double Distribute(List<Pop> pops, double amount, List<double>? weights = null, bool income = false, double totalKnown = double.NaN)
    {
        if (!(Math.Abs(amount) > 0)) return 0;
        if (pops.Count == 0) return amount;
        if (PopWindow.Verify) PopWindow.GuardWrite("按分");
        if (weights is not null && weights.Count != pops.Count) throw new InvariantViolationException("按分：重みの数が受け手の数と違う（累計が額に届かず貨幣が消える）");
        double total = 0;
        if (!double.IsNaN(totalKnown) && !PopWindow.Verify) total = totalKnown;   // (1575) S01-055 呼び手（World.Transfer）が同じ並び・同じ順で求めた和
        else if (weights is null) foreach (var p in pops) total += p.Size;
        else foreach (var x in weights) total += x;
        if (!(total > 0)) return amount;   // 割り算 cum÷total の 0 避け（和が 0 か数でない値なら配らずに返す・(2098) 旧の 1e-9 の崖を消した）
        // (1543) 取り分＝重みの累計の割合の差。累計は total と同じ順に足す＝最後は比 1 で upTo＝amount（配り切る）。
        // 累計は減らない＝取り分の符号は amount と同じ・重み 0 はちょうど 0（旧の〈最後だけ amount−done〉は端数で符号が反転した）。
        double cum = 0, prev = 0;
        for (int i = 0; i < pops.Count; i++)
        {
            cum += weights is null ? pops[i].Size : weights[i];
            double upTo = amount * (cum / total);
            double share = upTo - prev;
            prev = upTo;
            pops[i]._savings += new MoneyStock(share); if (income) pops[i].EarnedPerMonth += new MoneyPerMonth(share);
            if (Instruments.On) Instruments.Sav(pops[i], income ? Instruments.SavKind.GiveIncome : Instruments.SavKind.Give, share);
        }
        return 0;
    }

    internal static double Take(List<Pop> payers, double amount, List<double>? weights = null, List<double>? taken = null, double heldKnown = double.NaN)
    {
        double moved = 0;
        if (weights is null)
        {
            double held = 0;
            if (!double.IsNaN(heldKnown) && !PopWindow.Verify) held = heldKnown;
            else
            {
                foreach (var p in payers) held += Math.Max(0, p._savings.Value);
                if (!double.IsNaN(heldKnown)) PopWindow.Check("払い手の保有の合計", heldKnown, held);
            }
            double take = Math.Min(amount, held);
            if (!(take > 0)) return 0;   // take＝min(額, 保有)＞0 なら保有≧take＞0（下の割り算は 0 割りにならない・数でない保有は Math.Min が数でない値でここ）・(2098) 旧の保有の床 1e-9 を消した
            if (PopWindow.Verify) PopWindow.GuardWrite("取り立て");
            foreach (var p in payers) { double s = take * (Math.Max(0, p._savings.Value) / held); p._savings -= new MoneyStock(s); moved += s; taken?.Add(s); if (Instruments.On) Instruments.Sav(p, Instruments.SavKind.Take, -s); }
            return moved;
        }
        double tw = 0;
        foreach (var x in weights) tw += x;
        if (!(tw > 0)) return 0;
        if (PopWindow.Verify) PopWindow.GuardWrite("取り立て");
        double scale = amount / tw;
        for (int i = 0; i < payers.Count; i++)
        {
            double claim = weights[i] * scale, h = Math.Max(0, payers[i]._savings.Value);
            double s = !(claim > 0) ? 0 : claim <= h ? claim : h;
            if (s > 0) { payers[i]._savings -= new MoneyStock(s); moved += s; if (Instruments.On) Instruments.Sav(payers[i], Instruments.SavKind.Take, -s); }
            taken?.Add(s);
        }
        return moved;
    }

    internal void SettleMonth()
    {
        if (PopWindow.Verify) PopWindow.GuardWrite("月末の精算");
        _savings += Calendar.OneMonthOf(EarnedPerMonth - PaidPerMonth);
        if (Instruments.On) Instruments.Sav(this, Instruments.SavKind.Settle, Calendar.OneMonthOf(EarnedPerMonth - PaidPerMonth).Value);
    }

    internal static double Blend(Pop from, Pop to, double n, bool draft = false, double femaleAccess = double.NaN, double literacy = double.NaN,
                                 double coreAtDest = double.NaN, bool money = true, double draftLo = 20, double draftHi = 40,
                                 [System.Runtime.CompilerServices.CallerFilePath] string routeFile = "", [System.Runtime.CompilerServices.CallerLineNumber] int routeLine = 0)
    {
        if (Instruments.On) Instruments.Route(routeFile, routeLine, 'P', 'P');
        if (!(n > 1e-12) || !(from.Size > 1e-12) || ReferenceEquals(from, to)) return 0;
        if (PopWindow.Verify) PopWindow.GuardWrite("人の移動");
        if (n > from.Size) n = from.Size;
        double s0 = from.Size, t0 = to.Size, t1 = t0 + n;
        BlendAges(from, to, n, s0, t0, draft, draftLo, draftHi, femaleAccess);
        double cLit = double.IsNaN(literacy) ? from.Literacy : literacy;
        double cCore = double.IsNaN(coreAtDest) ? from.CoreEthnicShare.Value : coreAtDest;
        double rest = s0 - n, readTo = to.Literacy * t0, readIn = cLit * n;   // 字の読める人の数（受け手に居た人・移る人）
        if (readTo + readIn > 0) to.SchoolingConvStock = (to.SchoolingConvStock * readTo + from.SchoolingConvStock * readIn) / (readTo + readIn);
        if (rest > 1e-12 && cLit != from.Literacy) from.Literacy = PoliticalQuantities.Clamp01((from.Literacy * s0 - cLit * n) / rest);
        to.Literacy = PoliticalQuantities.Clamp01((to.Literacy * t0 + cLit * n) / t1);
        to.Militancy = PoliticalQuantities.Clamp01((to.Militancy * t0 + from.Militancy * n) / t1);
        to.Consciousness = PoliticalQuantities.Clamp01((to.Consciousness * t0 + from.Consciousness * n) / t1);
        to.CoreEthnicShare = new Share(PoliticalQuantities.Clamp01((to.CoreEthnicShare.Value * t0 + cCore * n) / t1));
        var ti = to.IdeologyShares; var fi = from.IdeologyShares;
        for (int i = 0; i < ti.Length && i < fi.Length; i++) ti[i] = (ti[i] * t0 + fi[i] * n) / t1;
        double frac = n / s0;
        MoneyStock sav = from.Savings * frac, debt = from.Debt * frac, bond = from.BondHoldings * frac;
        from.Size -= n; to.Size += n;
        if (Instruments.On) Instruments.UrxRtFlow(from, to, n, routeFile);
        if (money) Carry(from, to, sav, debt, bond);
        return n;
    }

    private static void BlendAges(Pop from, Pop to, double n, double s0, double t0, bool draft, double draftLo, double draftHi, double femaleAccess)
    {
        int nb = from.Ages.Length;
        if (to.Ages.Length != nb) throw new InvalidOperationException($"年齢の層の器が送り手と受け手で違う（{nb} と {to.Ages.Length}）");
        var L = AgeLayout.OfLength(nb);
        Span<double> took = stackalloc double[AgeLayout.MaxSlots]; took = took[..nb];
        bool female = !draft && !double.IsNaN(femaleAccess);
        if (!draft && !female)
            for (int k = 0; k < took.Length; k++) took[k] = from.Ages[k] * n;
        else
        {
            Span<double> cnt = stackalloc double[AgeLayout.MaxSlots]; cnt = cnt[..nb];
            Span<double> w = stackalloc double[AgeLayout.MaxSlots]; w = w[..nb];
            for (int k = 0; k < cnt.Length; k++) cnt[k] = from.Ages[k] * s0;
            for (int b = 0; b < L.Bands; b++)
            {
                if (draft) { w[2 * b] = L.Overlap(b, draftLo, draftHi); w[2 * b + 1] = 0; continue; }
                w[2 * b] = w[2 * b + 1] = 1.0;
                if (b < L.AdultFirstBand) continue;
                double t = from.Ages[2 * b] + from.Ages[2 * b + 1];
                double phi = t > 1e-300 ? from.Ages[2 * b + 1] / t : 0;
                w[2 * b + 1] = femaleAccess;
                w[2 * b] = phi < 1 ? (1.0 - phi * femaleAccess) / (1.0 - phi) : 1.0;
            }
            TakeWeighted(cnt, took, w, n);
            if (s0 - n > 1e-12) from.SetAgesFromCounts(cnt);
        }
        Span<double> dst = stackalloc double[AgeLayout.MaxSlots]; dst = dst[..nb];
        for (int k = 0; k < dst.Length; k++) dst[k] = to.Ages[k] * t0 + took[k];
        to.SetAgesFromCounts(dst);
    }

    internal void Rebase(World from, World to)
    {
        double sav0 = _savings.Value;
        _savings = World.CrossFx(from, to, _savings);
        if (Instruments.On) Instruments.Sav(this, Instruments.SavKind.Rebase, _savings.Value - sav0);
        Debt = -World.CrossFx(from, to, -Debt);
        double k = from.FxRate / to.FxRate;   // 先月と今月の流れ（税・贅沢の割り当て・主食の予算が次の月に読む）も同じ率で＝数字の刻みだけが替わる・お金は動かない＝台帳に積まない
        LastEarnedPerMonth *= k; EarnedPerMonth *= k; PaidPerMonth *= k; LandRentPerMonth *= k; LandTaxBasisAdjPerMonth *= k; IndustrialRentPerMonth *= k; SubsistenceValuePerMonth *= k;
    }

    public static readonly AgeLayout Layout = AgeLayout.FromEnvironment();
    internal const double StdPyramidGrowth = 0.005;

    internal static readonly double[] StdAgesRef = StdAges();
    internal static double StdShare(double lo, double hi, int sex = -1) => AgeShareOf(StdAgesRef, lo, hi, sex);

    internal static double[] StdAges() => StdAges(Layout);
    internal static double[] StdAges(AgeLayout l)
    {
        var a = new double[2 * l.Bands];
        for (int b = 0; b < l.Bands; b++) a[2 * b] = a[2 * b + 1] = 0.5 * l.Pyramid[b];
        return a;
    }

    internal static double[] SoldierAges() => SoldierAges(Layout);
    internal static double[] SoldierAges(AgeLayout l)
    {
        var a = new double[2 * l.Bands];
        double s = l.Pyramid[l.SoldierBandA] + l.Pyramid[l.SoldierBandB];
        a[2 * l.SoldierBandA] = l.Pyramid[l.SoldierBandA] / s; a[2 * l.SoldierBandB] = l.Pyramid[l.SoldierBandB] / s;
        return a;
    }

    internal static double[] MaleAgeWeights(AgeLayout l, double lo, double hi)
    {
        var w = new double[2 * l.Bands];
        for (int b = 0; b < l.Bands; b++) w[2 * b] = l.Overlap(b, lo, hi);
        return w;
    }

    internal void SetAdultFemaleShare(double female)
    {
        var l = AgeLayout.OfLength(Ages.Length);
        for (int b = l.AdultFirstBand; b < l.Bands; b++)
        {
            double t = Ages[2 * b] + Ages[2 * b + 1];
            Ages[2 * b] = t * (1.0 - female); Ages[2 * b + 1] = t * female;
        }
    }

    public double AgeShare(double lo, double hi, int sex = -1) => AgeShareOf(Ages, lo, hi, sex);

    internal static double AgeShareOf(double[] a, double lo, double hi, int sex)
    {
        var l = AgeLayout.OfLength(a.Length);
        double s = 0;
        for (int b = 0; b < l.Bands; b++)
        {
            double ov = l.Overlap(b, lo, hi);
            if (ov > 0) s += ov * (sex < 0 ? a[2 * b] + a[2 * b + 1] : a[2 * b + sex]);
        }
        return s;
    }

    /// <summary>定数の（下限・上限）の組の読み口＝<see cref="AgeShareOf(double[], double, double, int)"/> と同じ重み（表の写し）を同じ順で足し、0 の層を同じ条件で飛ばす＝同じビット。</summary>
    /// <remarks>名前を <c>AgeShare</c> の多重定義にしない＝定数の 0 はどの列挙型へも暗黙に変わるので、<c>AgeShare(0, 15)</c> が（組・性）の版に横取りされる。</remarks>
    internal double AgeShareSpan(AgeSpan span, int sex = -1) => AgeShareOfSpan(Ages, span, sex);

    internal static double AgeShareOfSpan(double[] a, AgeSpan span, int sex)
    {
        var w = AgeLayout.OfLength(a.Length).SpanWeight[(int)span];
        double s = 0;
        for (int b = 0; b < w.Length; b++)
        {
            double ov = w[b];
            if (ov > 0) s += ov * (sex < 0 ? a[2 * b] + a[2 * b + 1] : a[2 * b + sex]);
        }
        return s;
    }

    internal static double[] MortalityWeights(double crudeBirthRate) => MortalityWeights(crudeBirthRate, Layout);
    internal static double[] MortalityWeights(double crudeBirthRate, AgeLayout l)
    {
        var w = new double[2 * l.Bands];
        double inflow = crudeBirthRate;
        for (int b = 0; b < l.Bands; b++)
        {
            double outflow = b < l.Bands - 1 ? Calendar.PerMonthToPerYear(l.Outflow(b, l.Pyramid[b])) : 0.0;
            double mu = (inflow - outflow) / l.Pyramid[b] - StdPyramidGrowth;
            if (!(mu > 0)) mu = 0;
            w[2 * b] = w[2 * b + 1] = mu;
            inflow = outflow;
        }
        return w;
    }

    internal void StepAges(double size0, double births, double deaths, double[] mortW)
    {
        int nb = Ages.Length;
        Span<double> n0 = stackalloc double[AgeLayout.MaxSlots]; n0 = n0[..nb];
        Span<double> n = stackalloc double[AgeLayout.MaxSlots]; n = n[..nb];
        for (int k = 0; k < n.Length; k++) n[k] = n0[k] = Ages[k] * size0;
        if (deaths > 0)
        {
            Span<double> tmp = stackalloc double[AgeLayout.MaxSlots]; tmp = tmp[..nb];
            Span<double> took = stackalloc double[AgeLayout.MaxSlots]; took = took[..nb];
            n0.CopyTo(tmp);
            TakeWeighted(tmp, took, mortW, deaths);
            for (int k = 0; k < n.Length; k++) n[k] -= took[k];
        }
        AgeOneMonth(n0, n);
        if (births > 0) { n[0] += 0.5 * births; n[1] += 0.5 * births; }
        for (int k = 0; k < n.Length; k++) if (!(n[k] > 0)) n[k] = 0;
        SetAgesFromCounts(n);
    }

    internal void KillAges(double sizeBefore, double d, ReadOnlySpan<double> w)
    {
        int nb = Ages.Length;
        Span<double> n = stackalloc double[AgeLayout.MaxSlots]; n = n[..nb];
        Span<double> took = stackalloc double[AgeLayout.MaxSlots]; took = took[..nb];
        for (int k = 0; k < n.Length; k++) n[k] = Ages[k] * sizeBefore;
        TakeWeighted(n, took, w, d);
        SetAgesFromCounts(n);
    }

    internal static void DisasterWeights(Span<double> w, double excess)
    {
        var l = AgeLayout.OfLength(w.Length);
        for (int b = 0; b < l.Bands; b++)
        {
            double v = l.Lower[b] < 10.0 || l.Lower[b] >= 60.0 ? 1.0 + excess : 1.0;
            w[2 * b] = w[2 * b + 1] = v;
        }
    }

    internal static void AgeOneMonth(ReadOnlySpan<double> n0, Span<double> n)
    {
        var l = AgeLayout.OfLength(n.Length);
        for (int b = 0; b < l.Bands - 1; b++)
            for (int s = 0; s < 2; s++)
            {
                double o = l.Outflow(b, n0[2 * b + s]);
                n[2 * b + s] -= o; n[2 * b + 2 + s] += o;
            }
    }

    internal static void TakeWeighted(Span<double> n, Span<double> took, ReadOnlySpan<double> w, double d)
    {
        for (int iter = 0; iter <= n.Length && d > 1e-12; iter++)
        {
            double sw = 0, sn = 0;
            for (int k = 0; k < n.Length; k++) { sn += n[k]; if (!w.IsEmpty) sw += w[k] * n[k]; }
            bool uniform = w.IsEmpty || !(sw > 1e-300);
            if (uniform) sw = sn;
            if (!(sw > 1e-300)) break;
            double f = d / sw, left = 0; bool clipped = false;
            for (int k = 0; k < n.Length; k++)
            {
                double r = f * (uniform ? 1.0 : w[k]) * n[k];
                if (!(r > 0)) continue;
                if (r >= n[k]) { r = n[k]; clipped = true; }
                n[k] -= r; took[k] += r; left += r;
            }
            d -= left;
            if (!clipped) break;
        }
    }

    internal void SetAgesFromCounts(ReadOnlySpan<double> n)
    {
        double s = 0;
        for (int k = 0; k < n.Length; k++) { if (!(n[k] > 0)) continue; s += n[k]; }
        if (!(s > 1e-300)) return;
        for (int k = 0; k < n.Length; k++) Ages[k] = n[k] > 0 ? n[k] / s : 0.0;
    }

    internal double EnteringAdultsMonthly() => EnteringAdultsMonthlyOf(Ages);
    internal static double EnteringAdultsMonthlyOf(double[] a)
    {
        var l = AgeLayout.OfLength(a.Length);
        return l.Outflow(l.EntryBand, a[2 * l.EntryBand]) + l.Outflow(l.EntryBand, a[2 * l.EntryBand + 1]);
    }

    internal double GenerationalMix(double x, double xIn, int months)
    {
        double e = months * EnteringAdultsMonthly(), a = AgeShare(AgeLayout.OfLength(Ages.Length).AdultAge, double.PositiveInfinity);
        return a + e > 1e-300 ? (a * x + e * xIn) / (a + e) : x;
    }

    internal static double StdReplacementRate(int months)
    {
        double e = months * EnteringAdultsMonthlyOf(StdAgesRef), a = AgeShareOf(StdAgesRef, Layout.AdultAge, double.PositiveInfinity, -1);
        return e / (a + e);
    }
}

public readonly record struct Input(int GoodId, double QtyPerOutput);

public sealed class Producer
{
    public int GoodId;
    public double Productivity;
    public double Capacity;
    internal double HeadsLastMonth;
    public double LaborWeight;
    public double Output
    {
        get => _output;
        set { if (_siteRegion is { } sr) sr.GdpVersion++; _output = value; }
    }
    private double _output;
    public double DesiredOutput;
    // (1144) T1 A-1 の写し（流れの値・セーブに書かない・思想⑩の点検＝盤面から導けない〈その月の供給①の入力〉を清算まで運ぶだけ・毎月の清算の後に 0 へ戻す）：
    //   T1OutPrev＝供給①の Toward の前の産出・T1Base＝能力×投入充足×在庫の調整（未発明は −1）・T1Mc＝供給①の mc。3 つとも 0＝写しが無い。読み手は清算の A-1 と計器 t1buy_s だけ。
    [System.NonSerialized] internal double T1OutPrev, T1Base, T1Mc;
    public double MarginalCost;
    public int OwnerPopIndex;
    public int LaborPopIndex;
    public Share RentShare;
    public MoneyPerMonth? FrozenLandRentPerMonth;
    public double[]? LandShares;
    public List<Input> Inputs = [];
    public double LastInputFill = 1.0;
    /// <summary>(b1219 board2 L1) その月に作った量＝計画 Output×その月の届いた比の最小 LastInputFill（新しい状態ではない・2 つの欄の積）。月の締めの後から次の月の供給①の前までは前の月に作った量、供給①の後は計画×前の月の充足の見込み。</summary>
    internal double MadeOutput => Output * LastInputFill;
    public double LastMaterialFill = 1.0;
    public double Scale = 1.0;
    public double SmoothedMargin;
    public bool Bankrupt;
    public double BuiltScale
    {
        get => _builtScale;
        set
        {
            if (_siteRegion is { } sr && (value > 1e-9) != (_builtScale > 1e-9)) sr.SitesDirty = true;
            _builtScale = value;
        }
    }
    private double _builtScale;
    [System.NonSerialized] internal Region? _siteRegion;
    public Share MothballFrac;
    public int StateTarget;
    public double ConstructionLeft
    {
        get => _constructionLeft;
        set
        {
            if (_siteRegion is { } sr && ((value > 0) != (_constructionLeft > 0) || (value <= 0) != (_constructionLeft <= 0))) sr.SitesDirty = true;
            _constructionLeft = value;
        }
    }
    private double _constructionLeft;
    public double ConstructionPayPerDay;
    public Share SubsidyRate;
    public bool Subsidized => SubsidyRate.Value > 1e-9;
    public double LastRevenue, LastCost;
    public bool BuysLabor;
    public bool IsRgo;
    public string RecipeName = "";
    public int SiteRow = -1;
    public bool SiteFound;
    public int DiscoveryRow
    {
        get
        {
            if (_discGood != GoodId || !ReferenceEquals(_discRecipe, RecipeName))
            {
                _discRow = Catalog.DiscoveryRowOf(GoodId, RecipeName);
                _retRow = Catalog.RetiredByRowOf(GoodId, RecipeName);
                _discGood = GoodId; _discRecipe = RecipeName;
            }
            return _discRow;
        }
    }
    public int RetiredByRow { get { _ = DiscoveryRow; return _retRow; } }
    public int OpenedByRow = -1;
    [System.NonSerialized] private int _discRow = -1, _retRow = -1, _discGood = int.MinValue;
    [System.NonSerialized] private string? _discRecipe;
    public int[] EffGoods = [];
    public double EffFill;
}

public sealed class Market
{
    public double Price;
    public double Stock;
    public double TargetStock;

    public double PrevStock;
    public double LastProduced
    {
        get => _lastProduced;
        set
        {
            if (_liveRegion is { } lr && (_lastDemand < DeadEps && value < DeadEps) != (_lastDemand < DeadEps && _lastProduced < DeadEps)) lr.LiveDirty = true;
            _lastProduced = value;
        }
    }
    private double _lastProduced;
    public double LastSold;
    public double LastShortage;
    public double LastImport;
    public double LastExport;
    public double PrevImport;
    /// <summary>〔例外 新しい状態変数を作らない A158・名簿 E007〕在庫 <see cref="Stock"/> のうち商人の物（着いた荷）の割合。残りは作り手の物。今の量からは導けない（同じ在庫でも来歴で違う）ので持つ。
    /// 在庫はよく混ざっていると見る＝減る時（傷み・売れ・州の外・国と船の買い・造幣）は割合が変わらないので書かない。書くのは増える 2 か所だけ：荷が着く <see cref="ReceiveCargo"/> と、月の作った量が混ざる <see cref="MixOutput"/>。
    /// どちらも 0〜1 の数の重みつきの平均＝在庫を超えない。開幕は 0（全て作り手の物）で、助走の荷が混ざって決まる。開幕の在庫の置き直しと使わなかった投入の戻しは、割合を保ったまま在庫を動かす。</summary>
    public Share MerchantShare;

    /// <summary>荷が着く（州と州の清算・国庫の準備の金属を商人が買う）：在庫と輸入の帳を増やし、着いた分を商人の物として混ぜる。q は正。</summary>
    internal void ReceiveCargo(double q)
    {
        double s = Stock;
        Stock += q; LastImport += q;
        MerchantShare = new Share((MerchantShare.Value * s + q) / Stock);
    }

    /// <summary>月の売り上げを分ける直前に 1 度：月の頭の在庫（傷んだ後）に、その月に作った量（作り手の物）を混ぜる。</summary>
    internal void MixOutput()
    {
        double all = PrevStock + LastProduced;
        if (all > 0) MerchantShare = MerchantShare * (PrevStock / all);
    }
    public double PrevExport;
    public double LastDemand
    {
        get => _lastDemand;
        set
        {
            if (_liveRegion is { } lr && (value < DeadEps && _lastProduced < DeadEps) != (_lastDemand < DeadEps && _lastProduced < DeadEps)) lr.LiveDirty = true;
            _lastDemand = value;
        }
    }
    private double _lastDemand;
    internal const double DeadEps = 1e-9;
    [System.NonSerialized] internal Region? _liveRegion;
    internal bool FlowAsleep;
    internal double ClearFailLp;
    internal Region[]? ClearPartners;
    public double ReservationWage;
    public Share LastRation = new Share(1.0);
    public double[]? PopBought;
    public double[] SpoilLog = new double[12];
    public int SpoilIdx;
    public double SpoiledLastYear { get { double s = 0; for (int i = 0; i < 12; i++) s += SpoilLog[i]; return s; } }
}

public sealed class Region
{
    /// <summary>(1575) S11-051 財→売り手の候補の生産者（Producers の並び・PaySales が引く）。生産者の数か四半期が変われば作り直す。セーブに載らない。</summary>
    [System.NonSerialized] internal List<Producer>?[]? SellerIdx;
    [System.NonSerialized] internal int SellerIdxCount, SellerIdxStamp;
    public byte[]? RecipeTransitionFlags;
    public int Id;
    public string Name = "";
    public RegionState State = RegionState.Active;
    public bool IsPort;
    public double PortCapacity;
    public double LastPortThroughput;
    public string LastLandPartnerName = "";
    public double LastLandPartnerFlow;
    public string NearestPortName = "";
    public double PortLandKm;
    public string TransitPortName = "";
    public double TransitLandKm;
    public string TransitPort2Name = "";
    public double TransitLand2Km;
    public string LastTransitPortName = "";
    /// <summary>州が海へ出る港の候補と、そこまでの陸の距離（km）。0・1＝借りる外国の港（近い順）、2＝自国の港。清算がこの順に使える物を選ぶ。</summary>
    internal (string Name, double LandKm) PortLink(int k) => k switch { 0 => (TransitPortName, TransitLandKm), 1 => (TransitPort2Name, TransitLand2Km), _ => (NearestPortName, PortLandKm) };
    public Basin SeaBasin;
    public double LastWarIntensity;
    public double TariffInterest;
    public int OriginPowerId = -1;
    public double AnnexBaggage;
    public double AnchorPopulation;
    public bool NationHasPort;
    public double CrimeRate;
    public double PriceLevel = 1.0;
    public double WagePremium = 1.0;
    public Share FarmRentCap = new Share(1.0);
    public double ProductivityBonus { get; init; } = 1.0;
    public double ArableLand = 1e9;
    public bool CapitalEnabled;
    public double Industrialization;
    public int InvestorPopIndex = -1;
    public int MeritFromIndex = -1;
    public int MeritToIndex = -1;
    public int ClergyPopIndex = -1;
    public int TeacherPopIndex = -1;
    public int BureaucratPopIndex = -1;
    public int DoctorPopIndex = -1;
    public int CriminalPopIndex = -1;
    public int SoldierPopIndex = -1;
    public int MerchantPopIndex = -1;
    internal Pop? MerchantPop => MerchantPopIndex >= 0 && MerchantPopIndex < Pops.Count ? Pops[MerchantPopIndex] : null;
    public int ArtisanPopIndex = -1;
    public int ServantPopIndex = -1;
    public double AdminFill = 1.0;
    public bool LastPortFrozen;
    /// <summary>律速率（四半期の最初の清算が書く）＝海で通った荷の船の時間÷望んだ荷の船の時間。通らなかった荷が無い州と、港が凍った州は 1。</summary>
    public double LastTradeThrottle = 1.0;
    /// <summary>海の潜在量（清算の 1 回あたり＝月あたり）＝海の道で通った荷＋この州の国の船が尽きて（か港が凍って）通らなかった荷の重さの、この四半期のここまでの清算の平均（最初の清算が書き直す）。実の荷だけ＝休眠の倍は掛けない。港が凍った四半期は前の値を残す。港の待ち・船の時間（Transport.SailTime）が読む。</summary>
    public double LastTradePotential;
    /// <summary>〔例外 ⑩ 台帳番号待ち・訳は E014 と同じ〕海の運び＝海の潜在量と同じ荷×海の実の km の半分（両端の州に半分ずつ）。船の時間（目標・割譲の船の移し・汽船の倍・燃料）が読む。凍った四半期は前の値。
    /// 船の種類で km の効く分と港の効く分の割合が違うので、重さと 1 つの数からは両方の船の時間を出せない。次の清算の前に船の買いが読むので、成約からその場で作れない。</summary>
    public double LastSeaHaul;
    /// <summary>〔例外 ⑩ E014・名簿 495〕陸の潜在量（四半期の最初の清算が書く）＝陸の道で通った荷＋海の道で通った荷のうちこの内陸の州の分。線路の目標と機関車の必要性が読む。
    /// 今ある欄（輸入と輸出の量・海の潜在量）は道の種類を持たないので導けない。線路の買いと清算の頭の φ が次の清算の前に読むので、成約からその場で作れない。</summary>
    public double LastLandPotential;
    /// <summary>〔例外 ⑩ E014・名簿 495〕陸の運び＝陸の潜在量と同じ荷×この州の側で陸を運んだ実の km。機関車の必要性（馬で運ぶ費用）が読む。導けない理由は LastLandPotential と同じ。</summary>
    public double LastLandHaul;
    public bool CivilWarActive;
    public double AdminBudget;
    public double InfraFill = 1.0;
    public double InfraBudget;
    public double SoapFill;
    public double InsuranceCoverage;
    public double MonopolyRentFactor = 1.0;
    public int NationalizedMask;
    /// <summary>(1587) 旗 FactorySlots の席の置きを済ませたか。助走の後（か助走の無い世界の最初の月の後）に 1 回だけ置く＝済みを Scale や頭数の値から言い切れないので欄に持つ（セーブに載る）。</summary>
    public bool SlotsPlaced;
    public double TotalIndustrialization => Industrialization;
    public double HousingFill = 1.0;
    /// <summary>(1789) c235el 州の水力の素の量（メガワット・年の平均の流れの包蔵水力・places.json の hydro）。読み込みで決まり書き換えない（耕地 ArableLand と同じ地理の不変のデータ）。無い州は 0。</summary>
    public double HydroPotential;
    internal double Sanitation(Coefficients c) => PoliticalQuantities.Clamp01(InfraFill + c.SoapSanitationWeight * SoapFill);   // (1789) c235el 電化インフラの上乗せは財ごと消した（代わりの重みは置かない・台帳 A070）
    /// <summary>(1789) c235el 席の機械 1 台＝千馬力＝0.75 MW（人の単位 1＝千人の席・k 10・人 1 人 0.1 馬力＝単位の換算）。</summary>
    internal const double HydroMwPerSeat = 0.75;
    /// <summary>(1789) c235el 機械の席 1 つの労働＝k×λ0（k 10・λ0＝<see cref="Simulation.SlotLaborPerHead"/>）＝水車の産出を席の単位へ直す。</summary>
    internal const double HydroSeatLabor = 10.0 * Simulation.SlotLaborPerHead;
    /// <summary>(1789) c235el 作り方〈電動〉の電力の投入（労働 1 あたり）＝水力発電の電力を、それで回る席の単位へ直す。</summary>
    internal const double HydroElecPerLabor = 0.25;
    internal static bool IsHydroRecipe(Producer p) => (p.GoodId == Catalog.LaborId && p.RecipeName == "水車") || (p.GoodId == Catalog.ElectricityId && p.RecipeName == "水力発電");
    /// <summary>(1789) c235el 水の効き η＝H÷(H＋E＋D_w)：H＝HydroPotential÷0.75（席の単位）・D_w＝水車の前の月の実際の産出÷(k×λ0)・E＝水力発電の前の月の実際の産出÷0.25÷(k×λ0)。
    /// H＝0 で 0・H＞0 なら分母≧H＞0。E・D_w は前の月の実際の産出で数え、今の月の能力に掛ける＝その月の合計の効きは H を超えうる。上限で削らない（E・D_w が増えるほど η は飽和で下がる）。</summary>
    internal double HydroEta()
    {
        double h = HydroPotential / HydroMwPerSeat;
        if (!(h > 0)) return 0.0;
        double dw = 0.0, e = 0.0;
        foreach (var p in Producers)
        {
            if (p.GoodId == Catalog.LaborId && p.RecipeName == "水車") dw += p.MadeOutput;   // (b1219 board2 L1) 前の月の実際の産出＝作った量
            else if (p.GoodId == Catalog.ElectricityId && p.RecipeName == "水力発電") e += p.MadeOutput;
        }
        return HydroEtaOf(h, e / HydroElecPerLabor / HydroSeatLabor, dw / HydroSeatLabor);
    }
    internal static double HydroEtaOf(double h, double e, double dw) => h > 0 ? h / (h + e + dw) : 0.0;
    public double MilitaryAffordRaw = 1.0;
    public double SoldierPayBudget;
    public double CompulsoryEduFunding;
    public double EducationSpending;
    public double RailTrack;
    public double[]? StateMonopolyMargins;
    public double WomenWageRetention;
    public double ChildLaborLegal = 1.0;
    public int[] Resources = [];
    public string Culture = "", Religion = "";
    public double[]? ConstructionCarryover;
    public double HarvestFactor = 1.0;
    public double LastSubsistenceOutput;
    public double WeatherBandFactor = 1.0;
    public double FoodFill = 1.0;
    // 掘った量の累計（財の単位・鉱物ごと＝MineralSlot で引く）。null＝まだ鉱物を掘っていない州。初めの量は持たず、財の数×作り手の生産性から毎回導く（DepositInitial）。
    public double[]? MineralMined;
    private static readonly int[] MineralSlots = BuildMineralSlots();
    public static readonly int MineralSlotCount = System.Linq.Enumerable.Count(MineralSlots, k => k >= 0);
    private static int[] BuildMineralSlots()
    {
        var s = new int[Catalog.Goods.Length]; int n = 0;
        for (int g = 0; g < s.Length; g++) s[g] = Catalog.IsMineral(g) ? n++ : -1;
        return s;
    }
    /// <summary>財の番号→鉱物の席（鉱物でなければ −1）。</summary>
    public static int MineralSlot(int good) => (uint)good < (uint)MineralSlots.Length ? MineralSlots[good] : -1;
    /// <summary>作り手の鉱脈の初めの量＝財の延べ人手 DepositLaborMonths×生産性＝開いた月の人数や規模では動かない。0＝尽きない財・産地でない州（生産性 0）・鉱物でない財。</summary>
    internal static double DepositInitial(Producer p) => Catalog.Goods[p.GoodId].DepositLaborMonths * p.Productivity;
    /// <summary>作り手の鉱脈の品位（まだ掘っていない州・鉱物でない財は 1）。</summary>
    public double MineralGrade(Producer p, Coefficients c) { int k = MineralSlot(p.GoodId); return k >= 0 && MineralMined is { } m ? GradeOf(m[k], DepositInitial(p), c) : 1.0; }
    /// <summary>品位＝残りの割合（frac＝1−掘った累計÷初めの量）と膝・床から導く。初めの量 ≤1e-9（尽きない財・産地でない州）は frac＝1。膝を切ると床から 1 へ線形・NaN は低下なし側へ倒す。</summary>
    internal static double GradeOf(double mined, double ini, Coefficients c)
    {
        double frac = ini > 1e-9 ? 1.0 - mined / ini : 1.0;
        double knee = System.Math.Clamp(c.DepositGradeKnee.Value, 1e-6, 1.0);
        double grade = frac >= knee ? 1.0 : c.DepositGradeFloor + (1.0 - c.DepositGradeFloor) * System.Math.Max(0, frac) / knee;
        if (!(grade >= c.DepositGradeFloor && grade <= 1.0)) grade = 1.0;   // NaNは品位低下なし側へ倒す（否定形＝ClampはNaNを消さない）
        return grade;
    }
    public bool[]? Discovered;
    public double MilitaryScalePeace;
    public double MilitaryWarMultLast;
    public double MilitaryScale;
    public double MilitaryBudget;
    public double NavalBudget;
    public double MilitaryBudgetCeiling;
    public double MilitaryEquipFill = 1.0;
    public Dictionary<int, double>? ArmsStock;

    public double MilitaryQualityFill = 0.0;
    public RegionTier Tier;
    public RegionTier? TierInParent;
    public Terrain Terrain { get; init; }
    public double Dominance = 1.0;
    public double[] Rule = [1.0, 0.0, 0.0, 0.0];
    public double[] RuleInit = [1.0, 0.0, 0.0, 0.0];
    public double[] RuleStateYears = [-1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1];
    public int RuleStateHead;
    public int RuleStateLastYear = -1;
    public double RuleStateTenYearsAgo()
    {
        if (RuleStateYears.Length == 0) return -1;
        double v = RuleStateYears[RuleStateHead % RuleStateYears.Length];
        return v >= 0 ? v : -1;
    }
    public string[] ForeignRulers = [];
    public double[] ForeignShares = [];
    public double[]? FleetUnits;
    public double[]? NavalOrder;
    public double MilitaryTier3Fill = 0.0;
    public double MilitaryAirFill = 0.0;
    public double[] StateSpent = new double[(int)TreasuryCat.Count];
    public double CumEducationCost;
    public double CumStateMonopolyRevenue;
    public List<Good> Goods = [];
    public List<Pop> Pops = [];
    public List<Producer> Producers = [];
    public Market[] Markets = [];

    [System.NonSerialized] internal Producer[]? BuildSites;
    [System.NonSerialized] internal Producer[]? StateSites;
    [System.NonSerialized] internal bool SitesDirty;
    [System.NonSerialized] internal long GdpVersion;
    /// <summary>World.GdpPerMonth の取り直しの輪だけが書く州の産出の値（作業領域・セーブに載らない）。読むのは Transport.RailNeedShare だけ。</summary>
    [System.NonSerialized] internal double GdpOutputMemo;
    /// <summary>州の生産の名目の価値（役務を除く・Output×RefPrice の和）＝割譲の選びの GDP。</summary>
    internal double OutputRefValue()
    {
        double g = 0;
        foreach (var s in Producers) { var good = GoodOf(s.GoodId); if (good is null || good.Tier == GoodTier.Service) continue; g += s.MadeOutput * good.RefPrice; }   // (b1219 board2 L1) 作った量
        return g;
    }
    internal void EnsureSites()
    {
        if (BuildSites is not null && !SitesDirty) return;
        int nb = 0, ns = 0;
        foreach (var p in Producers)
        {
            p._siteRegion = this;
            bool b = !(p.ConstructionLeft <= 0);
            if (b) nb++;
            if (b || p.BuiltScale > 1e-9) ns++;
        }
        var bs = nb == 0 ? System.Array.Empty<Producer>() : new Producer[nb];
        var ss = ns == 0 ? System.Array.Empty<Producer>() : new Producer[ns];
        int ib = 0, iss = 0;
        foreach (var p in Producers)
        {
            bool b = !(p.ConstructionLeft <= 0);
            if (b) bs[ib++] = p;
            if (b || p.BuiltScale > 1e-9) ss[iss++] = p;
        }
        BuildSites = bs; StateSites = ss; SitesDirty = false;
    }

    [System.NonSerialized] internal Good[]? LiveGoods;
    [System.NonSerialized] internal bool LiveDirty;
    [System.NonSerialized] internal int ClearSellerPos;
    [System.NonSerialized] internal int ClearSellerStamp;
    internal Good[] EnsureLiveGoods()
    {
        if (LiveGoods is { } lg && !LiveDirty) return lg;
        var buf = _liveBuf;
        if (buf is null || buf.Length < Goods.Count) buf = _liveBuf = new Good[Goods.Count];
        int n = 0;
        foreach (var g in Goods)
        {
            var m = Markets[g.Id];
            if (!ReferenceEquals(m._liveRegion, this)) m._liveRegion = this;
            if (!(m.LastDemand < Market.DeadEps && m.LastProduced < Market.DeadEps)) buf[n++] = g;
        }
        var old = LiveGoods;
        bool same = old is not null && old.Length == n;
        for (int i = 0; same && i < n; i++) if (!ReferenceEquals(old![i], buf[i])) same = false;
        if (!same)
        {
            var arr = n == 0 ? System.Array.Empty<Good>() : new Good[n];
            System.Array.Copy(buf, arr, n);
            LiveGoods = arr;
        }
        LiveDirty = false;
        return LiveGoods!;
    }
    [System.ThreadStatic] private static Good[]? _liveBuf;

    private Good?[]? _goodById;
    public Good? GoodOf(int id)
    {
        if (_goodById is null)
        {
            int max = -1;
            foreach (var g in Goods) if (g.Id > max) max = g.Id;
            var arr = new Good?[max + 1];
            foreach (var g in Goods) arr[g.Id] = g;
            _goodById = arr;
        }
        return (uint)id < (uint)_goodById.Length ? _goodById[id] : null;
    }

    public MoneyStock SumSavings()
    {
        MoneyStock s = default;
        foreach (var p in Pops) s += p.Savings;
        return s;
    }

    public double SumPopulation()
    {
        double s = 0;
        foreach (var p in Pops) s += p.Size;
        return s;
    }

    public double SumUrbanPopulation()
    {
        double s = 0;
        foreach (var p in Pops) if (p.IsUrban) s += p.Size;
        return s;
    }

    public double SumRuralPopulation()
    {
        double s = 0;
        foreach (var p in Pops) if (!p.IsUrban) s += p.Size;
        return s;
    }

    public Pop? PopOf(int classId)
    {
        foreach (var p in Pops) if (p.ClassId == classId && !p.IsSoldier) return p;
        return null;
    }
}
