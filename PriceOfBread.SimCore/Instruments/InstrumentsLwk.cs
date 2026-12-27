namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・シミュの状態を足さない（蓄えは ConditionalWeakTable＝計器の物）。〔履歴 InstrumentsLwk.cs#1〕
public static partial class Instruments
{
    internal const string LwkHeaderText = "quarter\tyear\tnation\tregion\tpopIndex\tclassName\trole\tmShare\tm0Share\tpartShare\tpart0Share\tclrShare\tclr0Share"
        + "\twFemIndex\twChildIndex\tmenIndex\tfemOldIndex\tfemNewIndex\tchildOldIndex\tchildNewIndex\tworkOldIndex\tworkNewIndex\tworkEngineIndex"
        + "\tinitialWorkEngineIndex\tinitialWorkOldShadowIndex\tinitialWorkNewShadowIndex\tmilitiaShare"
        + "\tlawReachShare\tlawHoursMulIndex\tlawHoursCode";   // 右端の 3 列＝州の届き（計器が治める割合×行政の足り具合を自分で数える）と、エンジンがこの層の行に掛けた労働時間の法の倍（工場の労働力の外は 1）と、その経済の月に州を持っていた国の労働時間の法（0＝8 時間・1＝10・2＝12・3＝無制限・国が無ければ −1）。表は割譲の後に書くので、行の国の法とは違うことがある

    private sealed class LwkReg { public double M; public byte[] Role = []; public Coefficients? Coef; }
    private sealed class LwkRec
    {
        public bool HasInit, Fresh;
        public double InitOld, InitNew, M0, Part0, Clr0;
        public int PopIndex, Role, LawCode;
        public double M, Part, Clr, WF, WC, Men, FemOld, FemNew, ChildOld, ChildNew, WorkOld, WorkNew, WorkEng, InitEng, Militia, Reach, LawMul;
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, LwkReg> LwkRegs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Pop, LwkRec> LwkRecs = new();

    /// <summary>hook A（EconomyStep の供給のループの前・毎月）：計器が自分で州の m と POP の役割を数える。</summary>
    internal static void LwkRegion(Region r, Coefficients c)
    {
        if (!Tg.LwkRec) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ・(1771) labor_s も控えを読む
        var reg = LwkRegs.GetOrCreateValue(r);
        reg.Coef = c;
        int n = r.Pops.Count;
        if (reg.Role.Length < n) reg.Role = new byte[n];
        for (int i = 0; i < reg.Role.Length; i++) reg.Role[i] = 0;
        // (1750) c223se 計器が自分で数える m＝州の労働力の産出のうち蒸気機関と電動のレシピの産出の割合（エンジンの関数は呼ばない）。
        double num = 0.0, den = 0.0;
        foreach (var s in r.Producers)
        {
            int lp = s.LaborPopIndex;
            if (lp >= 0 && lp < n)
            {
                if (s.GoodId == Catalog.LaborId) reg.Role[lp] |= 1;
                if (s.GoodId == Catalog.FarmLaborId) reg.Role[lp] |= 2;
                if (s.GoodId == Catalog.AdvLaborId) reg.Role[lp] |= 4;
            }
            if (s.GoodId != Catalog.LaborId || !(s.Output > 0)) continue;
            den += s.Output;
            if (s.RecipeName == "蒸気機関" || s.RecipeName == "電動") num += s.Output;
        }
        double m = Catalog.LaborId < r.Markets.Length && den > 0 ? num / den : 0.0;
        reg.M = m >= 0 ? m : 0.0;
    }

    /// <summary>hook B（EconomyStep の労働の塊・民兵の前）：エンジンが使った <paramref name="workEngine"/> と参加率 <paramref name="part"/> と割る基準 <paramref name="laborBase"/> と労働時間の法の倍 <paramref name="lawMul"/> を受け取り、法の段は国 <paramref name="world"/> から計器が読む、旧と新の式は計器が書く。</summary>
    internal static void LwkWork(Region r, int lp, double part, double workEngine, double laborBase, double lawMul, World? world)
    {
        if (!Tg.LwkRec) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ・(1771) labor_s も控えを読む
        if (!LwkRegs.TryGetValue(r, out var reg) || reg.Coef is not { } c || lp < 0 || lp >= r.Pops.Count || lp >= reg.Role.Length) return;
        var p = r.Pops[lp];
        var rec = LwkRecs.GetOrCreateValue(p);
        int role = reg.Role[lp];
        double old = c.OldLaborFactor;
        double men = (p.AgeShare(15, 65, 0) + old * p.AgeShare(65, double.PositiveInfinity, 0));
        double femBase = (p.AgeShare(15, 65, 1) * part + old * p.AgeShare(65, double.PositiveInfinity, 1) * part);
        double kids = p.AgeShare(10, 15), clr = p.ChildLaborRate.Value;
        double wf, wc;
        if ((role & 1) != 0) { wf = c.FemaleHandLaborWeight + (1.0 - c.FemaleHandLaborWeight) * reg.M; wc = c.ChildHandLaborWeight + (1.0 - c.ChildHandLaborWeight) * reg.M; }
        else if ((role & 2) != 0) { wf = c.FemaleHandLaborWeight; wc = c.ChildHandLaborWeight; }
        else { wf = 1.0; wc = c.ChildWorkFactor; }
        double femOld = femBase, femNew = femBase * wf, chOld = kids * c.ChildWorkFactor * clr, chNew = kids * wc * clr;
        double wOld = men + femOld + chOld, wNew = men + femNew + chNew;
        if (!rec.HasInit) { rec.HasInit = true; rec.InitOld = wOld; rec.InitNew = wNew; rec.M0 = reg.M; rec.Part0 = part; rec.Clr0 = clr; }
        rec.PopIndex = lp; rec.Role = role; rec.M = reg.M; rec.Part = part; rec.Clr = clr; rec.WF = wf; rec.WC = wc;
        rec.Men = men; rec.FemOld = femOld; rec.FemNew = femNew; rec.ChildOld = chOld; rec.ChildNew = chNew; rec.WorkOld = wOld; rec.WorkNew = wNew;
        rec.WorkEng = workEngine; rec.InitEng = laborBase; rec.Militia = p.MilitiaShare.Value; rec.Fresh = true;
        double In01(double x) => x > 0 ? System.Math.Min(1.0, x) : 0.0;
        rec.Reach = (r.Rule.Length == 4 ? In01(r.Rule[0]) : 1.0) * In01(r.AdminFill); rec.LawMul = lawMul; rec.LawCode = world is null ? -1 : (int)world.WorkHours;
    }

    /// <summary>(1771)(1774) 働き手の能力＝人数×生産性×働き手の割合（hook B の控え WorkEng＝エンジンが使った働き手の割合を読む・式を写さない）に、民兵を引いた後の割合（控えの Militia が 0 より大きい時だけ max(0,1−民兵) を掛ける＝エンジン EconomyStep.cs の民兵を引く行と同じ形）。財 <paramref name="goodId"/> が工場の労働力の時だけ、労働時間の法の倍（控えの LawMul）も掛ける。控えが無ければ非数。</summary>
    internal static double LwkWorkerCap(Pop p, double productivity, int goodId)
    {
        if (!(LwkRecs.TryGetValue(p, out var rec) && rec.HasInit)) return double.NaN;
        double cap = p.Size * productivity * rec.WorkEng;
        if (rec.Militia > 0) cap *= System.Math.Max(0.0, 1.0 - rec.Militia);
        if (goodId == Catalog.LaborId) cap *= rec.LawMul;
        return cap;
    }

    /// <summary>計器の子の重み（pop_s の影が読む）：この POP を労働の hook で見ていれば計器の w_子、見ていなければ ChildWorkFactor。</summary>
    internal static double LwkChildWeight(Pop p, Coefficients c) => LwkRecs.TryGetValue(p, out var rec) && rec.HasInit ? rec.WC : c.ChildWorkFactor;

    static void LwkFold(Sink sk, ulong seed, World w, int q, bool yearEnd)
    {
        if (!Tg.Lwk) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!yearEnd) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string nation = NameOf(w);
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                if (!LwkRecs.TryGetValue(p, out var x) || !x.Fresh) continue;
                x.Fresh = false;
                sk.Lwk ??= Open("lwk", seed);
                if (!sk.LwkHeader) { sk.Lwk.WriteLine(LwkHeaderText); sk.LwkHeader = true; }
                sk.Lwk.WriteLine(string.Join('\t', I(q), I(w.Year), nation, r.Name, I(x.PopIndex), p.ClassName, I(x.Role), F(x.M), F(x.M0), F(x.Part), F(x.Part0), F(x.Clr), F(x.Clr0),
                    F(x.WF), F(x.WC), F(x.Men), F(x.FemOld), F(x.FemNew), F(x.ChildOld), F(x.ChildNew), F(x.WorkOld), F(x.WorkNew), F(x.WorkEng),
                    F(x.InitEng), F(x.InitOld), F(x.InitNew), F(x.Militia), F(x.Reach), F(x.LawMul), I(x.LawCode)));
            }
    }
}
