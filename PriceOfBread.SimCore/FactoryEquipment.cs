namespace PriceOfBread.SimCore;

internal static class FactoryEquipment
{
    internal static bool Eligible(Producer s)
        => s.BuysLabor && !s.IsRgo && s.GoodId >= 0 && s.GoodId < Catalog.Goods.Length && Catalog.Goods[s.GoodId].Tier != GoodTier.Service;

    internal static bool On(Coefficients c, bool warmFrozen) => !warmFrozen;

    // === (1587) c180fv 旗 FactorySlots：工場の器（旗 1 の道・既定 0）。Scale＝席の数・能力＝席の労働÷素の l×倍率 ===

    /// <summary>旗 1 で席の置きが済んだ州（置きの前の月は今の式のまま）。</summary>
    internal static bool SlotsActive(Coefficients c, Region r) => SlotsActive(c, r.SlotsPlaced);
    internal static bool SlotsActive(Coefficients c, bool placed) => placed;

    /// <summary>労働の投入の素の量 l（電化で減る前）。電化は倍率と労働の買いの側で既に効くので、能力は素の l で割る（3 重にしない）。無ければ表の値。</summary>
    internal static double RawLabor(Producer s)
    {
        foreach (var inp in s.Inputs) if (inp.GoodId == Catalog.LaborId && inp.QtyPerOutput > 0) return inp.QtyPerOutput;
        return Catalog.LaborPerOutputOf(s.GoodId);
    }

    /// <summary>席の能力＝Scale×λ0÷l×boost（boost＝今の工場の倍率）。</summary>
    internal static double SlotCapacity(Producer s, double boost) => s.Scale * Simulation.SlotLaborPerHead / RawLabor(s) * boost;

    /// <summary>席 1 つの束の数 B＝SlotCapitalYears×席の年の付加価値÷(束の参照の費用×(1＋工賃の率))。席 1 つ＝月の労働 λ0→産出 λ0÷l→付加価値＝産出×(FactoryVa＋l×労働の参照価格)。</summary>
    internal static double SlotBundleCount(Coefficients c)
    {
        double l = Catalog.LaborPerOutputOf(Catalog.LaborId);
        double vaPerMonth = Simulation.SlotLaborPerHead / l * (Catalog.FactoryVa + l * Catalog.ServiceRefPrice(Catalog.LaborId));
        double b = c.SlotCapitalYears * Calendar.PerMonthToPerYear(vaPerMonth) / (EconomyStep.BundleRef(c) * (1.0 + c.ConstructionLaborWageFrac));
        return b > 1e-9 ? b : 1e-9;
    }

    /// <summary>(2170) 段 Z 席 1 つの束の数 B を読む 1 本の口（作り手を取る）。今は全ての作り手で <see cref="SlotBundleCount"/> と同じ値（作り方ごとの値は段 2 で入れる）。</summary>
    internal static double BundlesPerSlot(Producer p, Coefficients c) => SlotBundleCount(c);

    /// <summary>席の置き（1 回）＝(1602) 頭数＞0 の工場は Scale←HeadsLastMonth×Productivity×l÷λ0 を直に代入（新旧の比を作らない）・倒産か門の閉じた工場は 0・
    /// 眠っている工場（門が開き倒産でなく頭数 0）は取り分×州の換算 k（頭数から置いた席の和÷その工場の取り分の和）を直に代入（Renormalize しない）。
    /// BuiltScale←置く前の国営の比×新しい Scale。国営の目標は〈目標−棟〉の差を保って席の棟へ置き直す。頭数の立った工場が無い州は置かない（待つ）。</summary>
    internal static void PlaceSlots(Region r, Coefficients c)
    {
        if (r.SlotsPlaced || !PlaceRate(r, c, out double k)) return;
        foreach (var s in r.Producers)
        {
            if (!Eligible(s) || !PlacedSeats(r, s, k, out double ns, out double nb)) continue;
            int units0 = World.FloorUnits(s, c, false);
            s.Scale = ns;
            s.BuiltScale = nb;
            s.StateTarget = Math.Max(0, s.StateTarget - units0 + World.FloorUnits(s, c, true));   // (1602) ① 国営の目標は〈目標−棟〉の差を保って席の棟へ置き直す（(1957) 切り捨ての棟で数える＝置いた直後に端数を建ても売りもしない）
        }
        r.SlotsPlaced = true;
    }

    /// <summary>(1817) c243cw 置きの読み口（純関数・状態を書かない）：州の換算 k＝頭数から置いた席の和÷その工場の取り分の和（取り分 1 あたりの席）。
    /// 対象＝Eligible・倒産でない・頭数＞0・門が開いた工場。頭数の立った工場が無い州（席の和≦0）と旗 0 は偽＝置かない（待つ）。PlaceSlots と Meritocracy.CapitalistSeatWorth が読む。</summary>
    internal static bool PlaceRate(Region r, Coefficients c, out double k)
    {
        k = 0.0;
        // (1951) 旗 FactorySlots・RecipeEquipment は焼き込んだ（旗 0 の門を消した）
        double sumSeat = 0, sumShare = 0;
        foreach (var s in r.Producers)
        {
            if (!Eligible(s) || s.Bankrupt || !(s.HeadsLastMonth > 0) || !(Discovery.Gate(r, s) > 0)) continue;
            double ns = HeadSeats(s);
            if (!(ns >= 0)) continue;
            sumSeat += ns; sumShare += s.Scale;
        }
        if (!(sumSeat > 0)) return false;
        k = sumShare > 1e-12 ? sumSeat / sumShare : 0.0;
        return true;
    }

    /// <summary>(1817) c243cw 置きの読み口（純関数）：Eligible な工場 1 つを置いた時の席 ns（倒産か門の閉じた工場は 0・頭数＞0 は HeadSeats・眠りは取り分×k）と
    /// 国営の席 nb（置く前の国営の比×ns・国営の席の無い工場は今の BuiltScale のまま）。ns が NaN か負なら偽＝置きはこの工場に触れない。</summary>
    internal static bool PlacedSeats(Region r, Producer s, double k, out double ns, out double nb)
    {
        ns = s.Bankrupt || !(Discovery.Gate(r, s) > 0) ? 0.0 : s.HeadsLastMonth > 0 ? HeadSeats(s) : s.Scale * k;
        if (!(ns >= 0)) { nb = s.BuiltScale; return false; }
        double ratio = s.BuiltScale > 1e-9 ? Math.Min(1.0, s.BuiltScale / Math.Max(s.Scale, 1e-9)) : 0.0;
        nb = s.BuiltScale > 1e-9 ? ratio * ns : s.BuiltScale;
        return true;
    }

    private static double HeadSeats(Producer s) => s.HeadsLastMonth * s.Productivity * RawLabor(s) / Simulation.SlotLaborPerHead;

    /// <summary>(1602) ② 旗 1 の頭数＝注入された人数＝席×稼働（産出÷能力・1 を超えない）＝席を超えない。能力 0・NaN は 0。</summary>
    internal static double InjectedHeads(Producer s)
    {
        double u = s.Capacity > 0 ? s.MadeOutput / s.Capacity : 0.0;   // (b1219 board2 L1) 稼働＝作る量（計画×前の月の充足の見込み）÷能力
        double h = s.Scale * (u < 1.0 ? u : 1.0);
        return h > 0 ? h : 0.0;
    }

    /// <summary>(1953) c278fb 満額の 1 回の国営の建設の席 u（費用の比 ρ＝k÷u の分母）。置き済みの州の工場では材料の束÷B＝民間の席と同じ値段の席。
    /// 席の道でない作り手（RGO・置く前の州）は倍率の単位の <see cref="Coefficients.FactoryBuildScale"/>。1 棟＝この u（World.StateUnits・不足 g＝目標×u−国営の持分）。</summary>
    internal static double UnitSeats(Producer p, Coefficients c, bool placed)
    {
        if (!SeatUnits(p, c, placed)) return c.FactoryBuildScale;
        return SeatsOfBundles(p, c, c.FactoryMaterialFrac.Value * Catalog.FactorySpec(p.GoodId).Cost / EconomyStep.BundleRef(c));   // (1606) ③ 民間と同じ〈建った束÷B〉（束＝国営の建設が買う材料の束の量＝AccumulateFactoryBuild の参照の量）・(1953) 全ての財で費用＞0＝u＞0（u≦0 の代わりの枝は消した）
    }

    /// <summary>(1602) ① 満額の 1 回の席を席の値段で解く道（置き済み・Eligible）。</summary>
    internal static bool SeatUnits(Producer p, Coefficients c, bool placed) => placed && Eligible(p);

    /// <summary>席の増え＝建った束 built÷B を重み <see cref="SlotWeight"/>（州の中の和で割る）で配る。Renormalize はしない（和は保たれず増える）。重みの和が 0 なら候補に等分。戻り値＝配った席の合計。
    /// 束のうち <paramref name="newShare"/> は番号 <paramref name="pick"/> の工場 1 つ（まだ 1 スロット無い所の見込みで建てる分＝<see cref="PrivateBuildMoney"/>）へ、残りを重みで配る。その工場が候補でなくなっていれば全部を重みで配る。</summary>
    internal static double DistributeSlots(Region r, Coefficients c, double built, long[]? cost, double newShare = 0.0, int pick = -1)
    {
        if (!(built > 0)) return 0;
        var ps = r.Producers;
        var flags = Flags(ps.Count);
        double sumW = 0; int nCand = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            var s = ps[i];
            flags[i] = 0;
            if (!Eligible(s) || !(Discovery.Gate(r, s) > 0) || s.Bankrupt) continue;
            flags[i] = 2; nCand++;
            sumW += SlotWeight(s);
        }
        if (cost is not null) cost[CostLedger.RecipeEquipmentScans] += 3L * ps.Count;
        if (nCand == 0) return 0;
        if (!(newShare > 0 && (uint)pick < (uint)ps.Count && flags[pick] == 2)) newShare = 0.0;
        double given = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            if (flags[i] != 2) continue;
            var s = ps[i];
            double w = sumW > 1e-12 ? SlotWeight(s) / sumW : 1.0 / nCand;
            if (newShare > 0) w = (1.0 - newShare) * w + (i == pick ? newShare : 0.0);
            double d = SeatsOfBundles(s, c, built) * w;
            s.Scale += d; given += d;
        }
        return given;
    }

    /// <summary>(2143) c324sw 席の配りの重み＝儲け SmoothedMargin×届いた比の多くて 1 回の読み（稼働 1 以上で FillOf＝1 の端は比を読まない）。席が正の工場は埋まり <see cref="FillOf"/>（産出×前の月の比÷能力＝比を既に含む）、
    /// 席 0 の工場（FillOf が 1 を返す側）は前の月の比 LastInputFill。旧の形は席が正の工場にも LastInputFill を掛け直していた（同じ比の 3 回目の読み＝二重計上・root1221_window.md 問い 2）。
    /// 旧の vac の引数（置いていない州では埋まりを掛けない枝）は本体の呼びで常に真だった（呼びは EconomyStep の SlotsActive の時だけ）＝枝ごと消した。</summary>
    private static double SlotWeight(Producer s)
    {
        double m = s.SmoothedMargin;
        double g = !(s.Scale > 0) ? s.LastInputFill : FillOf(s);
        return m > 0 && g > 0 ? m * g : 0.0;   // 否定形の番＝NaN は 0 側へ倒す
    }

    /// <summary>民間の建設の望み（月のお金）：Money＝D・Est＝そのうち、まだ 1 スロット無い工場の見込みの分 k×E・Pick＝その工場の番号（無ければ −1）・
    /// Gains／Losses＝民間の取り分を掛けた儲けの和と損の和（k は掛けない・損は正の数）・K＝k。</summary>
    internal readonly record struct BuildMoney(double Money, double Est, int Pick, double Gains, double Losses, double K)
    {
        /// <summary>建った束のうち見込みの工場へ行く割合＝E÷(儲けの項＋E)。</summary>
        internal double EstShare => Money > 0 ? Est / Money : 0.0;
    }

    /// <summary>民間の建設の望み D＝k×(儲けの項＋E)・k＝δ÷(h＋δ)（h＝国債の利回りの月の率 <paramref name="hold"/>・δ＝スロットの傷みの月の率 <paramref name="wear"/>）。k は〈儲けのうち、傷みに合わせて建て直しと建て増しへ回す割合〉＝傷みが無ければ建てず、国債の方が儲かるほど減る。
    /// 儲けの項＝max(0, Σ 民間の取り分×(前の月の売上−費用))。赤字の工場の損も持ち主が払っているので引く。和が負の州は、儲けからは建てない（お金が無い＝削る下限ではない）。
    /// E＝州の工場のうち最良の 1 つの［(1−スロット)×(値段−原価)×1 スロットの能力×採算（<paramref name="oneSeat"/>）×前の月の投入の届き］＝工場の無い州が 0 に固まらないための見込み。全部を足すと同じ人手と資材で全部の工場を満席で建てる勘定になる（二重計上）ので 1 つだけ。
    /// 数える工場＝<see cref="DistributeSlots"/> の候補と同じ（工場・発見の門が開いた・倒産していない）。スロット＝置き済みの州は Scale・置く前の州は頭数から（頭数 0 は 0）。工場の空きは売れた量＝儲けに出ているので掛けない。比べは全て否定形＝NaN は足さない側。</summary>
    internal static BuildMoney PrivateBuildMoney(Region r, RatePerMonth hold, RatePerMonth wear, double[] gate, double[] oneSeat, double[] mc, long[]? cost)
    {
        var e = Earnings(r, null, true, gate, oneSeat, mc, cost);
        double k = wear > default(RatePerMonth) ? wear / (hold + wear) : 0.0;
        return new BuildMoney(k * (e.NetGain + e.Est), k * e.Est, e.Pick, e.Gains, e.Losses, k);
    }

    /// <summary>州の工場の 1 か月の稼ぎと値打ち（月のお金・自国の通貨。状態ではない＝その場で数える）：Gains／Losses＝儲けの和と損の和（損は正の数）・Est＝まだ 1 スロット無い最良の 1 工場の見込み・Pick＝その番号（無ければ −1）・
    /// Worth＝今あるスロットの値打ち・EstWorth＝見込みの工場の足りないスロットの値打ち（どちらもスロットの数×1 スロットの束の数×束の今の費用×(1＋工賃の率)。国を渡さない呼びでは 0）。</summary>
    internal readonly record struct SlotEarnings(double Gains, double Losses, double Est, int Pick, double Worth, double EstWorth)
    {
        /// <summary>儲けの項＝儲けの和−損の和。負の州は 0（損の州は、儲けからは建てない・お金が無い＝削る下限ではない）。</summary>
        internal double NetGain => Gains - Losses > 0 ? Gains - Losses : 0.0;
    }

    /// <summary>州の工場を 1 周して稼ぎと値打ちを数える 1 本の式。民間の建設の望み（<see cref="PrivateBuildMoney"/>・Run の中の控えの配列を渡す）と、AI の近代化・外国の資本の信号（<see cref="World.FactoryReturns"/>・国 <paramref name="w"/> を渡し、配列は渡さない＝今の盤面から同じ関数で求める）が読む。
    /// <paramref name="privateOnly"/>＝真なら民間の取り分だけ（建てる人・貸す人の手に入る分）・偽なら国の分も合わせた工場の全部。</summary>
    internal static SlotEarnings Earnings(Region r, World? w, bool privateOnly, double[]? gate, double[]? oneSeat, double[]? mc, long[]? cost)
    {
        var ps = r.Producers;
        if (cost is not null) cost[CostLedger.RecipeEquipmentScans] += ps.Count;
        double gains = 0, losses = 0, best = 0, bundles = 0, estBundles = 0; int pick = -1;
        for (int i = 0; i < ps.Count; i++)
        {
            var s = ps[i];
            if (!Eligible(s) || s.Bankrupt) continue;
            double g = gate is null ? Discovery.Gate(r, s) : gate[i];
            if (!(g > 0)) continue;
            double share = privateOnly ? 1.0 - World.StateProfitShare(s) : 1.0;
            double own = share * (s.LastRevenue - s.LastCost);
            if (own > 0) gains += own; else if (own < 0) losses -= own;
            double slots = r.SlotsPlaced ? s.Scale : s.HeadsLastMonth > 0 ? HeadSeats(s) : 0.0;
            if (w is not null && slots > 0) bundles += share * slots * BundlesPerSlot(s, w.Coef);
            if (!(slots < 1.0)) continue;
            double unitCost, made;
            if (w is null) { unitCost = mc![i]; made = oneSeat![i]; } else made = EconomyStep.OneSeatNow(s, w, r, g, out unitCost);
            double e = (1.0 - slots) * ((r.Markets[s.GoodId].Price - unitCost) * made) * s.LastInputFill;
            if (e > best) { best = e; pick = i; if (w is not null) estBundles = (1.0 - slots) * BundlesPerSlot(s, w.Coef); }
        }
        double unit = w is null ? 0.0 : EconomyStep.BundleCost(r, w.Coef) * (1.0 + w.Coef.ConstructionLaborWageFrac);   // 束 1 つの値段（材料＋工賃）＝民間の建設が払う値段と同じ
        return new SlotEarnings(gains, losses, best, pick, bundles * unit, estBundles * unit);
    }

    /// <summary>(1614) 工場の埋まり＝注入された人数÷席（＝稼働・席を超えない＝1 以下）。席が 0・NaN の工場は 1（空きの席が無い＝掛けない側）。席が正で能力 0 は 0。(1621) AI の +1 棟の点数では器の外の個体（RGO・採掘ほか＝棟が Scale）にも同じ 1 本を掛ける＝min(産出÷能力,1)（鉱脈の無い州の採掘は 0）。</summary>
    internal static double FillOf(Producer s)
    {
        double sc = s.Scale;
        if (!(sc > 0)) return 1.0;
        double o = InjectedHeads(s) / sc;
        return o >= 0 ? o : 1.0;   // 否定形でない比較＝NaN（席が無限など）は 1 側（掛けない）へ倒す
    }

    // === (1787) c234sk 台帳の読み口と信号の関数（恒等・読むだけ・状態を足さない） ===

    /// <summary>席の持ち分の読み口。国の席＝BuiltScale・民間の席＝Scale−min(BuiltScale, Scale)・持ち主の層＝OwnerPopIndex・国の取り分＝World.StateProfitShare と同じ式（BuiltScale÷max(Scale, 1e-9) の上限 1・足す順も王の枠の足し方も同じ）。</summary>
    internal readonly record struct SeatHolding(double StateSeats, double PrivateSeats, int OwnerPop, double StateShare);

    internal static SeatHolding Holdings(Producer p)
    {
        double f = p.BuiltScale > 1e-9 ? Math.Min(1.0, p.BuiltScale / Math.Max(p.Scale, 1e-9)) : 0.0;
        if (p.LandShares is { Length: 5 } ls) f += (1.0 - f) * ls[4];   // LandShareCrownSlot〔履歴 World.cs#284〕
        return new SeatHolding(p.BuiltScale, p.Scale - Math.Min(p.BuiltScale, p.Scale), p.OwnerPopIndex, f);
    }

    /// <summary>州×財の信号に数える工場＝席の道（SeatUnits）・倒産でない・席が正。</summary>
    internal static bool SignalCounts(Producer p, Coefficients c, bool placed) => SeatUnits(p, c, placed) && !p.Bankrupt && p.Scale > 0;

    /// <summary>州×財の 1 か月分の集め：儲けの和 π（前の環の帳に、他州と外国への代金が載った後の値を呼び手が渡す）・席の和・席の埋まりの重みつきの和（Σ席×FillOf）・工場の数。</summary>
    internal struct SignalAcc { public double Profit, Seats, FillSeats; public int N; }

    internal static void SignalAdd(ref SignalAcc a, Producer p, double profit)
    {
        a.Profit += profit; a.Seats += p.Scale; a.FillSeats += p.Scale * FillOf(p); a.N++;
    }

    /// <summary>信号 e＝Σπ−h×Σ(席×P)（P＝今の席の値段・h＝月のハードル）。席の和が 0 以下か NaN なら信号は無い（NaN を返す＝席 0 の財は呼び手が別に見積もる）。</summary>
    internal static double SignalExcess(in SignalAcc a, double seatPrice, double hMonth)
        => a.Seats > 0 ? a.Profit - hMonth * (a.Seats * seatPrice) : double.NaN;

    /// <summary>(1606) ③ 建った束→席＝束÷B（民間の席の増えと国営の 1 棟の席の 1 本の式）。</summary>
    internal static double SeatsOfBundles(Producer p, Coefficients c, double bundles) => bundles / BundlesPerSlot(p, c);

    /// <summary>(1606) ① 席の傷み・(1625) 国営の席も同じ率：Scale と BuiltScale を両方 (1−dep) 倍（器は持ち主に依らず傷む＝国営持分 BuiltScale÷Scale は保つ・BuiltScale≦Scale も保つ）。
    /// 傷んで棟（(1630) 四捨五入＝半棟を割る）が目標を下回った国営の工場は、既存の World.StepStateTargets が建て直す（置き換えの投資）。Scale が正でない・NaN の個体は触らない側。</summary>
    internal static void WearSlots(Region r, double dep, long[]? cost)
    {
        var ps = r.Producers;
        if (cost is not null) cost[CostLedger.RecipeEquipmentScans] += ps.Count;
        double k = 1.0 - dep;
        for (int i = 0; i < ps.Count; i++)
        {
            var s = ps[i];
            if (!Eligible(s)) continue;
            if (s.Scale > 0) { s.Scale *= k; s.BuiltScale *= k; }
        }
    }

    internal static double Distribute(Region r, Coefficients c, double points, double indBefore, long[]? cost)
    {
        if (!(points > 0)) return 0;
        var ps = r.Producers;
        var flags = Flags(ps.Count);
        double sumScale = 0, sumW = 0, pBefore = 0; int nCand = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            var s = ps[i];
            flags[i] = 0;
            if (!Eligible(s)) continue;
            sumScale += s.Scale;
            if (!(Discovery.Gate(r, s) > 0)) continue;
            double pr = s.Scale - s.BuiltScale; if (pr > 0) pBefore += pr;
            if (s.Bankrupt) { flags[i] = 1; continue; }
            flags[i] = 2; nCand++;
            double m = s.SmoothedMargin;
            if (m > 0) sumW += m;
        }
        if (cost is not null) cost[CostLedger.RecipeEquipmentScans] += 3L * ps.Count;
        if (nCand == 0) return 0;
        double ind = indBefore > 0 ? indBefore : 0;
        double phi = points / (ind + points);
        double basis = sumScale > c.FactoryBuildScale ? sumScale : c.FactoryBuildScale;
        double add = basis * phi;
        if (!(add > 0)) return 0;
        double given = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            if (flags[i] != 2) continue;
            var s = ps[i];
            double w = sumW > 1e-12 ? (s.SmoothedMargin > 0 ? s.SmoothedMargin / sumW : 0.0) : 1.0 / nCand;
            double d = add * w;
            s.Scale += d; given += d;
        }
        if (!(pBefore > 1e-12)) return given;
        Renormalize(ps, flags, pBefore);
        return given;
    }

    internal static void Retire(Region r, Producer s, long[]? cost) => RetireMany(r, [s], cost);

    /// <summary>(1575) S05-076 同じ州・同じ月の引退をまとめて 1 回で縮め直す（引退する全ての生産者を除いた残りへ、引退の分を 1 回で配る）。</summary>
    internal static void RetireMany(Region r, List<Producer> retiring, long[]? cost)
    {
        if (retiring.Count == 0) return;
        var ps = r.Producers;
        var flags = Flags(ps.Count);
        double pBefore = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            var q = ps[i];
            flags[i] = 0;
            if (retiring.Contains(q) || !Eligible(q) || !(Discovery.Gate(r, q) > 0)) continue;
            double pr = q.Scale - q.BuiltScale; if (pr > 0) pBefore += pr;
            flags[i] = 1;
        }
        if (cost is not null) cost[CostLedger.RecipeEquipmentScans] += 2L * ps.Count;
        double freed = 0;
        foreach (var s in retiring)
        {
            double f = s.Scale - s.BuiltScale; if (f > 0) freed += f;
            s.Scale = 0;
        }
        Renormalize(ps, flags, pBefore + freed);
    }

    private static void Renormalize(List<Producer> ps, byte[] flags, double target)
    {
        double pMixed = 0, pPure = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            if (flags[i] == 0) continue;
            var s = ps[i];
            if (s.BuiltScale > 1e-9) { double pr = s.Scale - s.BuiltScale; if (pr > 0) pMixed += pr; }
            else if (s.Scale > 0) pPure += s.Scale;
        }
        double need = target - pMixed;
        double k = pPure > 1e-12 && need > 0 ? need / pPure : 1.0;
        if (pPure > 1e-12 && k != 1.0)
            for (int i = 0; i < ps.Count; i++)
            {
                if (flags[i] == 0) continue;
                var s = ps[i];
                if (!(s.BuiltScale > 1e-9) && s.Scale > 0) s.Scale *= k;
            }
    }

    [ThreadStatic] private static byte[]? flagBuf;
    private static byte[] Flags(int n)
    {
        var b = flagBuf;
        if (b is null || b.Length < n) flagBuf = b = new byte[Math.Max(n, 256)];
        return b;
    }

    internal static bool InSet(Region r, Producer s) => Eligible(s) && Discovery.Gate(r, s) > 0;
}
