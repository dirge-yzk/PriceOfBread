namespace PriceOfBread.SimCore;

// (1166) c115sv：兵 0 の崖（旗 SoldierVacancyFromZero は (1682) で焼いた・Meritocracy.cs）の恒等の計器 soldiervac_s（国×四半期）。事前登録 measurements/m1166_20261116_prereg_sv.txt。
//   口は Meritocracy.Step の州の空きを組んだ直後（SoldierVacEnter）と州の終わり（SoldierVacExit）。Instruments.On の時だけ呼ばれる。助走の月は数えない。
//   大きさ 0 の州の埋まり（後−前）と、空き（soldierVac0＝エンジンの局所の値を受け取る＝限界）を超えた量を数える。
//   同じ盤面で、大きさ＞0 の兵の今の読み（EarnedPerMonth÷Size）と、新しい読み（徴募の母数の単価×国の兵の受け取りの比 seatPayRate）を計器が自分で組んで比べる
//   （eqSumLogLast・Now の列は指示の元の形＝×(1−U)・記録。eqSumLogK が採る形）
//   （単価は計器が州の POP を自分で回して組む＝Military.RecruitWage を呼ばない）。力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない。
public static partial class Instruments
{
    internal const string SoldierVacHeaderText = "year\tq\tnation\tlawCode\tatWarFlag\tregions\tzeroStart\tzeroVac\tzeroVacColonial\tzeroFilled"
        + "\tfillZeroK\tvacZeroK\toverfillZeroK\tfillPosK\toverfillPosK\teqN\teqSumLogLast\teqMaxAbsLogLast\teqSumLogNow\teqMaxAbsLogNow"
        + "\tseatPayRate\teqSumLogK\teqMaxAbsLogK"
        + "\tdrawWarHomeK\tdrawWarColonialK\tdrawWarMilPopHome\tdrawWarMilPopColonial\tdrawPeaceHomeK\tdrawPeaceColonialK"
        + "\trecruitWageEarnedUnit\trecruitWageLaborPriceUnit\tlaborUnsoldShare\trecruitWageFoodUnit"
        + "\tenterFarmerK\tenterWorkerK\tenterServantK\tenterMiddleK\tenterOtherK\tpayRegionMonthsCount\tpayMultipleRatio\tpayRuleGapMaxRatio\tpayCutPeaceMonthsCount";

    sealed class SoldierVacAcc
    {
        public int Regions, ZeroStart, ZeroVac, ZeroVacColonial, ZeroFilled, EqN;
        public double FillZero, VacZero, OverZero, FillPos, OverPos, EqSumLast, EqMaxLast, K, EqSumK, EqMaxK;
        public double CurStart, CurVac, Seats, NatMan; public bool CurOn;   // Seats・NatMan＝社会移動の頭の国の平時の席と兵役の母数（計器が自分で組む）
        public double DrawConsHome, DrawConsCol, DrawConsMilHome, DrawConsMilCol, DrawVolHome, DrawVolCol;   // (1206) 徴募の引き（Military.DrawFromPool）：強制（conscription 真）の量・足した闘争度×人口・強制でない量＝本国格／植民地格
        public double RwEarnUnit, RwLaborUnit, RwUnsold, RwFoodUnit;   // (1826) c246rw 社会移動の頭の国の単価：旧の式（所得の欄）・新しい式（人力の労働の売れた量×州の値段）・人力の労働の売れ残りの割合（自給の分を含む）・兵 1 人の食の費用（募集の 2 階級の頭数の重み）
        public readonly double[] Enter = new double[5];   // 社会移動で兵の席へ入った人（千人）の出し手：農民・工場労働者・使用人・中流・ほか
        public int PayRegionMonths, PayCutMonths; public double PayBill, PayPlain, PayGapMax;   // 志願制の月初の基本の給料：州×月の数・平時に枠で削られた月・請求の和・兵×1 人分の和・〈max(席, 兵)×1 人分〉からの最大のずれ（割合）
    }
    sealed class SoldierVacSink { public System.IO.StreamWriter? W; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, SoldierVacAcc> SoldierVacAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, SoldierVacSink> SoldierVacSinks = new();

    /// <summary>州の徴募の母数（兵でない SoldierRecruitClassA・B）の単価＝(1826) c246rw 人力の労働の売れた量×州の値段の和（<see cref="SoldierVacLaborBill"/>）÷働き盛り（keep なら頭数）の和 が食を買った後に残す分＋1 人の食の費用（<see cref="SoldierVacFood"/>）。
    /// <paramref name="cadre"/>＝幹部の給与の充足×割合＝代金÷働き盛り に掛けて足す（受け取りの満額）。<paramref name="multiple"/>＝空席の倍（<see cref="SoldierVacMultiple"/>・基本の給料だけに掛かる）。
    /// 計器が自分で組む（Military.RecruitWage を呼ばない）。旧の所得の欄の前の月と今の月の 2 つの読みは 1 つになった（(1826) c246rw 列 eqSumLogNow・eqMaxAbsLogNow は eqSumLogLast・eqMaxAbsLogLast と同じ値を書く＝表の形と c115sv/gates_sv.py の読みを保つ）。</summary>
    static double SoldierVacUnit(World w, Region r, Coefficients c, bool keep, double cadre, double multiple = 1.0)
    {
        double wa = 0, heads = 0;
        foreach (var p in r.Pops)
        {
            if (p.IsSoldier || (p.ClassId != c.SoldierRecruitClassA && p.ClassId != c.SoldierRecruitClassB)) continue;
            wa += p.Size * p.AgeShare(16, 60); heads += p.Size;
        }
        SoldierVacLaborBill(r, c, out double pe, out _, out _);
        double cash = wa > 1e-9 ? pe / wa : 0, perHead = heads > 1e-9 ? pe / heads : 0;
        double food = SoldierVacFood(w, r, c, heads, out double own);
        return multiple * (food + System.Math.Max(0, (keep ? perHead : cash) + own - food)) + cadre * cash;
    }

    /// <summary>計器が自分で組む志願制の空席の倍＝max(席, 兵)÷兵（兵は 1 人〔.001 千人〕以上で割る。徴兵制は 1）。Military.VolunteerPayMultiple を呼ばない。</summary>
    static double SoldierVacMultiple(World w, Region r, double size, double seats, double natMan)
        => w.ConscriptionLaw >= ConscriptionLaw.Selective || !(natMan > 1e-9) ? 1.0 : System.Math.Max(1.0, seats * (Military.RegionManpower(r, w.Coef) / natMan) / System.Math.Max(0.001, size));

    /// <summary>州の兵 1 人の食の費用＝1 人の主食の必要×州の今の安い食の単価。<paramref name="own"/>＝募集の 2 階級が自分の畑で食べた量（頭数あたり）×同じ単価。</summary>
    static double SoldierVacFood(World w, Region r, Coefficients c, double heads, out double own)
    {
        double unit = EconomyStep.CheapFoodUnit(r, c, w, out double need);
        own = heads > 1e-9 && r.LastSubsistenceOutput > 0 ? r.LastSubsistenceOutput * unit / heads : 0;
        return need * unit;
    }

    /// <summary>(1826) c246rw 州の募集の 2 階級（兵でない A・B）を LaborPopIndex に持つ人力の労働の作り手（労働力か農業労働力・レシピ名が空・投入なし・倒産でない）の
    /// 売れた量×州の値段の和（bill）・売れた量の和・産出の和。売れた量＝産出×州の市場の LastSold÷LastProduced（LastProduced が 0 なら 0）。計器が自分で組む（Military を呼ばない）。</summary>
    static void SoldierVacLaborBill(Region r, Coefficients c, out double bill, out double sold, out double output)
    {
        bill = 0; sold = 0; output = 0;
        foreach (var s in r.Producers)
        {
            if (s.GoodId != Catalog.LaborId && s.GoodId != Catalog.FarmLaborId) continue;
            if (s.Bankrupt || s.RecipeName.Length != 0 || s.Inputs.Count != 0) continue;
            if (s.LaborPopIndex < 0 || s.LaborPopIndex >= r.Pops.Count || s.GoodId >= r.Markets.Length) continue;
            var lp = r.Pops[s.LaborPopIndex];
            if (lp.IsSoldier || (lp.ClassId != c.SoldierRecruitClassA && lp.ClassId != c.SoldierRecruitClassB)) continue;
            var m = r.Markets[s.GoodId];
            double q = m.LastProduced > 1e-12 ? s.Output * (m.LastSold / m.LastProduced) : 0;
            if (s.Output > 0) output += s.Output;
            if (!(q > 0)) continue;
            sold += q;
            if (m.Price > 0) bill += q * m.Price;
        }
    }

    /// <summary>社会移動の頭（州の移動の前）：国の大きさ＞0 の兵が実際に受け取った比＝Σ兵の EarnedPerMonth÷Σ（兵の大きさ×計器が組む単価）を計器が自分で組む。</summary>
    internal static void SoldierVacBegin(World w)
    {
        if (!Tg.SoldierVac) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (w.WarmupFrozen || !Wants("soldiervac_s")) return;
        var a = SoldierVacAccs.GetValue(w, _ => new SoldierVacAcc());
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        double num = 0, den = 0; a.Seats = ConscriptTgtSeats(w, out a.NatMan, out _, out _, out _, out _);
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                if (!p.IsSoldier) continue;
                if (p.Size > 1e-9)
                {
                    num += System.Math.Max(0, p.EarnedPerMonth.Value);
                    den += p.Size * SoldierVacUnit(w, r, w.Coef, keep, w.MilitaryTrainingFill * w.Coef.MilitaryCadrePayRatio, SoldierVacMultiple(w, r, p.Size, a.Seats, a.NatMan));
                }
                break;
            }
        a.K = den > 1e-9 ? num / den : 0;
        double eSum = 0, bSum = 0, pSum = 0, sSum = 0, oSum = 0, fSum = 0, hSum = 0, hr = 0;   // (1826) c246rw 国の旧と新の単価（同じ分母）と売れ残りの割合
        foreach (var r in w.Regions)
        {
            foreach (var p in r.Pops)
            {
                if (p.IsSoldier || (p.ClassId != w.Coef.SoldierRecruitClassA && p.ClassId != w.Coef.SoldierRecruitClassB)) continue;
                eSum += System.Math.Max(0, p.EarnedPerMonth.Value);
                pSum += keep ? p.Size : p.Size * p.AgeShare(16, 60);
                hr += p.Size;
            }
            hSum += hr; fSum += hr * SoldierVacFood(w, r, w.Coef, hr, out _); hr = 0;
            SoldierVacLaborBill(r, w.Coef, out double bl, out double sq, out double oq);
            bSum += bl; sSum += sq; oSum += oq;
        }
        a.RwEarnUnit = pSum > 1e-9 ? eSum / pSum : 0;
        a.RwLaborUnit = pSum > 1e-9 ? bSum / pSum : 0;
        a.RwFoodUnit = hSum > 1e-9 ? fSum / hSum : 0;
        a.RwUnsold = oSum > 1e-12 ? 1.0 - sSum / oSum : 0;
    }

    internal static void SoldierVacEnter(World w, Region r, Pop soldier, double vac0)
    {
        if (!Tg.SoldierVac) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (w.WarmupFrozen || !Wants("soldiervac_s")) return;
        var a = SoldierVacAccs.GetValue(w, _ => new SoldierVacAcc());
        a.CurOn = true; a.CurStart = soldier.Size; a.CurVac = vac0;
        a.Regions++;
        if (soldier.Size <= 1e-9)
        {
            a.ZeroStart++;
            if (vac0 > 1e-9) { a.ZeroVac++; if (r.Tier == RegionTier.Colonial) a.ZeroVacColonial++; }
            return;
        }
        double actual = System.Math.Max(0, soldier.EarnedPerMonth.Value) / soldier.Size;
        if (!(actual > 0)) return;
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        double rate = System.Math.Max(0, 1.0 - soldier.UnemploymentRate.Value);
        double mult = SoldierVacMultiple(w, r, soldier.Size, a.Seats, a.NatMan), fLast = SoldierVacUnit(w, r, w.Coef, keep, 0, mult) * rate;
        if (!(fLast > 0)) return;
        double fK = SoldierVacUnit(w, r, w.Coef, keep, w.MilitaryTrainingFill * w.Coef.MilitaryCadrePayRatio, mult) * a.K;
        if (fK > 0) { double lK = DetMath.Log(fK / actual); a.EqSumK += lK; if (System.Math.Abs(lK) > a.EqMaxK) a.EqMaxK = System.Math.Abs(lK); }
        double lL = DetMath.Log(fLast / actual);
        a.EqN++; a.EqSumLast += lL;
        if (System.Math.Abs(lL) > a.EqMaxLast) a.EqMaxLast = System.Math.Abs(lL);
    }

    /// <summary>兵の席へ入った 1 件（読むだけ）。<paramref name="src"/>＝出し手・<paramref name="moved"/>＝動いた人数。</summary>
    internal static void SoldierVacEnterFrom(World w, Region r, Pop src, double moved)
    {
        if (!Tg.SoldierVac) return;
        if (w.WarmupFrozen || !Wants("soldiervac_s") || !(moved > 0)) return;
        int i = r.Pops.IndexOf(src);
        int k = i >= 0 && i == r.ServantPopIndex ? 2 : src.ClassId == PopClass.Peasant ? 0 : src.ClassId == PopClass.Worker ? 1 : i >= 0 && Meritocracy.ClassOf(r, i) == 1 ? 3 : 4;
        SoldierVacAccs.GetValue(w, _ => new SoldierVacAcc()).Enter[k] += moved;
    }

    /// <summary>月初の志願制の基本の給料の請求 <paramref name="basePay"/>（州の並び・枠と支払い率を掛ける前）を、計器が自分で組む〈max(州の席, 兵)×1 人分〉と比べる（読むだけ）。兵が 1 人（.001 千人）に満たない州は比べない。
    /// payMultipleRatio＝請求の和÷（兵×1 人分の和）。<paramref name="fill"/>＝枠が払える割合（平時に 1 未満の月を数える）。</summary>
    internal static void SoldierVacPay(World w, double[] basePay, double fill)
    {
        if (!Tg.SoldierVac) return;
        if (w.WarmupFrozen || !Wants("soldiervac_s") || w.ConscriptionLaw >= ConscriptionLaw.Selective) return;
        var a = SoldierVacAccs.GetValue(w, _ => new SoldierVacAcc()); var c = w.Coef;
        if (fill < 1 && !w.AtWarNow) a.PayCutMonths++;
        double seats = ConscriptTgtSeats(w, out double natMan, out _, out _, out _, out _);
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri];
            if (r.SoldierPopIndex < 0) continue;
            double size = r.Pops[r.SoldierPopIndex].Size;
            if (!(size >= 0.001)) continue;
            double unit = SoldierVacUnit(w, r, c, false, 0), seat = natMan > 1e-9 ? seats * (Military.RegionManpower(r, c) / natMan) : 0, want = System.Math.Max(seat, size) * unit;
            a.PayRegionMonths++; a.PayBill += basePay[ri]; a.PayPlain += size * unit;
            if (want > 0) a.PayGapMax = System.Math.Max(a.PayGapMax, System.Math.Abs(basePay[ri] / want - 1.0));
        }
    }

    internal static void SoldierVacExit(World w, Region r, Pop soldier)
    {
        if (!Tg.SoldierVac) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (w.WarmupFrozen || !Wants("soldiervac_s")) return;
        var a = SoldierVacAccs.GetValue(w, _ => new SoldierVacAcc());
        if (!a.CurOn) return;
        a.CurOn = false;
        double fill = soldier.Size - a.CurStart;
        double over = System.Math.Max(0, fill - a.CurVac);
        if (a.CurStart <= 1e-9)
        {
            if (soldier.Size > 1e-9) a.ZeroFilled++;
            a.FillZero += fill; a.VacZero += a.CurVac; a.OverZero += over;
        }
        else { a.FillPos += fill; a.OverPos += over; }
    }

    /// <summary>(1206) 徴募の引き（Military.DrawFromPool の本体の後）：da＋db と、強制の時だけ足した闘争度×人口（引いた後の大きさ）を州の格ごとに貯める。Instruments.On の時だけ呼ばれる。</summary>
    internal static void SoldierVacDraw(World w, Region r, bool conscription, double moved, double milPop)
    {
        if (!Tg.SoldierVac) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (w.WarmupFrozen || !Wants("soldiervac_s")) return;
        var a = SoldierVacAccs.GetValue(w, _ => new SoldierVacAcc());
        bool col = r.Tier == RegionTier.Colonial;
        if (conscription)
        {
            if (col) { a.DrawConsCol += moved; a.DrawConsMilCol += milPop; } else { a.DrawConsHome += moved; a.DrawConsMilHome += milPop; }
        }
        else if (col) a.DrawVolCol += moved; else a.DrawVolHome += moved;
    }

    /// <summary>試験用：徴募の引きの累計の写し（本国の強制・植民地格の強制・本国の闘争度×人口・植民地格の闘争度×人口・本国の強制でない量・植民地格の強制でない量）と、累計の白紙化。</summary>
    internal static double[] SoldierVacDrawSnapshot(World w)
        => SoldierVacAccs.TryGetValue(w, out var a) ? [a.DrawConsHome, a.DrawConsCol, a.DrawConsMilHome, a.DrawConsMilCol, a.DrawVolHome, a.DrawVolCol] : new double[6];
    internal static void SoldierVacDrawReset(World w) => SoldierVacAccs.AddOrUpdate(w, new SoldierVacAcc());

    static void SoldierVacTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.SoldierVac) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!Wants("soldiervac_s") || sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        var sk = SoldierVacSinks.GetValue(sim, _ => new SoldierVacSink());
        if (sk.W is null) { sk.W = Open("soldiervac", seed); sk.W.WriteLine(SoldierVacHeaderText); }
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        int yearLabel = sim.Nations[0].World.Year;
        var sb = new System.Text.StringBuilder();
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var a = SoldierVacAccs.GetValue(w, _ => new SoldierVacAcc());
            sb.Clear();
            sb.Append(I(yearLabel)).Append('\t').Append(I(q)).Append('\t').Append(NameOf(w))
              .Append('\t').Append(I((int)w.ConscriptionLaw)).Append('\t').Append(w.AtWarNow ? "1" : "0")
              .Append('\t').Append(I(a.Regions)).Append('\t').Append(I(a.ZeroStart)).Append('\t').Append(I(a.ZeroVac))
              .Append('\t').Append(I(a.ZeroVacColonial)).Append('\t').Append(I(a.ZeroFilled));
            foreach (double v in new[] { a.FillZero, a.VacZero, a.OverZero, a.FillPos, a.OverPos })
                sb.Append('\t').Append(FR(v));
            sb.Append('\t').Append(I(a.EqN));
            foreach (double v in new[] { a.EqSumLast, a.EqMaxLast, a.EqSumLast, a.EqMaxLast, a.K, a.EqSumK, a.EqMaxK, a.DrawConsHome, a.DrawConsCol, a.DrawConsMilHome, a.DrawConsMilCol, a.DrawVolHome, a.DrawVolCol, a.RwEarnUnit, a.RwLaborUnit, a.RwUnsold, a.RwFoodUnit, a.Enter[0], a.Enter[1], a.Enter[2], a.Enter[3], a.Enter[4] })
                sb.Append('\t').Append(FR(v));
            sb.Append('\t').Append(I(a.PayRegionMonths)).Append('\t').Append(FR(a.PayPlain > 0 ? a.PayBill / a.PayPlain : 1.0)).Append('\t').Append(FR(a.PayGapMax)).Append('\t').Append(I(a.PayCutMonths));
            sk.W.WriteLine(sb.ToString());
            SoldierVacAccs.AddOrUpdate(w, new SoldierVacAcc());
        }
    }

    static void SoldierVacClose(MultiNationSim sim) { if (SoldierVacSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; } }
}
