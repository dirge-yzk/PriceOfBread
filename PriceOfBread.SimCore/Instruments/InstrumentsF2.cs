namespace PriceOfBread.SimCore;

// (1714) c211f2 食の 2 段の段 1 の計器 f2_s（国×四半期の 1 行）。事前登録 measurements/m1714_20261208_prereg_f2.txt。
//   力学の値を 1 つも書かない・乱数を引かない・エンジンに欄を足さない（累計は計器の ConditionalWeakTable）。Instruments.On の時だけ呼ばれる。助走の月は数えない。
//   旧と新を同じ盤面で両方数える：λ の分布と市場の必要は、主食の塊の頭で計器が自分の式（値は m.Price・籠は BaseNeed×人数×(1−自給率×収穫×天候)・
//   在庫は Stock＋前の月の産出）で解く＝エンジンの関数（StapleTwoTierHead・BuyerWedge）を呼ばない＝旗 0 でも同じ値が出る（旗 0 の〈もし 2 段なら〉の λ）。
//   popBoughtQty は主食 5 財の PopBought（階級の買った量の純記帳）の和を計器が自分で読む。got2 は 2 回目に移した直後の量（エンジンの作業欄）＝旗 0 は 0。
public static partial class Instruments
{
    internal const string F2HeaderText = "year\tq\tnation\tallPopK\tmarketNeedQty\tbelowMinPopK\tpopBoughtQty\tgot1Qty\tgot2Qty"
        + "\tgot2Good0Qty\tgot2Good1Qty\tgot2Good2Qty\tgot2Good3Qty\tgot2Good4Qty"
        + "\tunmetFoodQty\tunmetAboveMinQty\tregionMonthN\tcheapSwitchN\tabsDlnPxBreadRice\tabsDlnPxVegPotMaize"   // (1714) 追記 3：反証の中 1・中 2 の記録の列
        + "\tcMinOldSum\tcMinStockSum\tunmetAboveMinStockQty\trest2Good0Qty\trest2Good1Qty\trest2Good2Qty\trest2Good3Qty\trest2Good4Qty"   // (1718) c213fb：安い食の費用の旧（M×最安の値）と在庫で詰めた形の和・後者で予算≧の POP の不足・2 回目の初めの残りの在庫（締めの在庫＋2 回目に売れた量）
        + "\tcapDemGood0Qty\tcapDemGood1Qty\tcapDemGood2Qty\tcapDemGood3Qty\tcapDemGood4Qty\tregLeftUnmetN\tregLeftQty\tregUnmetQty"   // (1734) c218so：首都州の主食 5 財の LastDemand（四半期の最後の月の値＝tp20 F1 の〈需要〉の列）・同じ州×月に予算≧在庫で詰めた費用の POP の締めの後の不足と籠の主食の締めの在庫が両方正の州×月の数・その在庫の和・その不足の和
        + "\tbpLeftBuyN\tbpLeftBuyUnmetQty\tbpLeftBuyLeftQty"   // (1769) c228fq (b′)：同じ州×月に、締めの後に残った籠の主食の在庫と、残りの予算でその最も値の安い在庫から不足を買い切れる POP の不足が両方正（売れ残りと買える不足の同居）の州×月の数・その不足・その売れ残り
        + "\tz0RegN\tz0PopN\tz0BudMoney\tz0OldMoney\tz0NewMoney\tz0EngMoney\tz0OldOver1N\tz0NewOver1N\tz0EngOver1N\tz0OldOver2N\tz0EngOver2N\tz0OldMax\tz0EngMax\tebBindN\tebBindMoney"
        + "\tswRegN\tswPopN\tswBudMoney\tswOldMoney\tswNewMoney\tswEngMoney\tswOldOver1N\tswNewOver1N\tswEngOver1N\tswPartRegN\tswPartOldOver1N\tswPartEngOver1N\tswTinyRegN\tswEngMax"   // (1909) c267sw：2 回目を回した州×月（初めの予算＞0 の POP がある）の数・POP の行の数・初めの予算の和・記した需要の金額の和（計器が自分で数えた旧の形〔(1785) の空の棚の判定と積み U〕・新の形〔配り率の見込み ρ'＝min(1, 在庫÷上限の和) と届かない分の縛り τ'〕・エンジンの記した値）・金額÷予算が 1 を超える行の数・配り率 0〜1 の財が最後でない州×月とその中の 1 を超える行（旧・エンジン）・在庫が 0＜S≦1e-9×上限の和 の財がある州×月・エンジンの比の最大   // (1785) c234sb：在庫 0 の州×月（2 回目の籠の全ての財の在庫 0）の州×月の数・縛られうる POP の行の数・2 回目の初めの予算の和・記した需要の金額の和（計器が自分で数えた旧の形〔財ごとに同じ残りの予算で縛る〕・新の形〔前の財までに記した金額を引いた残りで縛る〕・エンジンが実際に記した値）・金額÷予算が 1 と 2 を超える行の数・比の最大
        + "\tswTakeN\tswTakeMoveQty\tswTakeGainN"
        + "\tdblCountN\toverBudgetPopK\tbelowCheapPopK"
        + "\tdblExcessQty\tdblRelMax\tdblRealN\tdblSelfN\tdblSelfExcess" + FoodFirstHeaderText;   // (1944) c275ff：二重計上の超えた量 Σmax(0, 記した和−(ΣM＋買い占め))・州×月の相対の超えの最大（÷(ΣM＋買い占め)）・相対 1e−9 を超えた州×月の件数（丸めと本物を分ける）   // (1935) c273ff：λ の 3 列を消し、州×月の二重計上の件数（エンジンの作業欄の写し）と、計器の式で籠の費用＞手元の額の人口・最も安い籠にも届かない人口   // (1913) c268sw：2 回目の配りの旧の形（記した需要 w×配り率）と新の形（計器が自分で書く届く見込みの分 d'＝min(w, F2Q×F2W×ρ') を先に配り、残りの在庫を w−d' に比で配る）を同じ盤面で数えた差＝新と旧で配りが変わった財×州×月の数・新で増えた量の和（＝旧から動いた量）・新で増えた POP×財の行の数（記録）

    static readonly int[] F2Staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly int[] F2Foods = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId, Catalog.PreservedMeatId, Catalog.DriedFishId, Catalog.CannedFoodId];   // (1935) f2c_s の列の順（食の 8 財）
    internal const string F2cHeaderText = "year\tq\tnation\tclassId\tclassName\tpopK\tqty_パン\tqty_米\tqty_野菜\tqty_ジャガイモ\tqty_トウモロコシ\tqty_加工肉\tqty_干物\tqty_缶詰\tsubQty\tsubValue\tfoodSpend\tflowBudget\tpW\tcNowW";   // (1935) c273ff 国×階級の食の表（年が 10 の倍数の年の第 4 四半期だけ・四半期の 3 か月の和÷3）

    internal sealed class F2Acc
    {
        public double AllPopK, MarketNeed, BelowMin, DblN, DblExc, DblRelMax, DblRealN, SelfN, SelfExc, SelfPanMax = 1, OverBud, BelowCheap, PopBought, Got2, Unmet, UnmetAboveMin, RegionMonths, CheapSwitches, DlnPref2, DlnCheap3;
        public double CMinOld, CMinStock, UnmetAboveMinStock;   // (1718)
        public readonly double[] Got2Good = new double[F2Staples.Length];
        public readonly double[] Rest2Good = new double[F2Staples.Length];   // (1718)
        public readonly double[] CapDem = new double[F2Staples.Length];   // (1734)
        public double RegLeftUnmetN, RegLeftQty, RegUnmetQty;   // (1734)
        public double BpN, BpUnmet, BpLeft;   // (1769)
        public double Z0RegN, Z0PopN, Z0Bud, Z0Old, Z0New, Z0Eng, Z0Old1, Z0New1, Z0Eng1, Z0Old2, Z0Eng2, Z0OldMax, Z0EngMax;   // (1785)
        public double SwRegN, SwPopN, SwBud, SwOld, SwNew, SwEng, SwOld1, SwNew1, SwEng1, SwPartRegN, SwPartOld1, SwPartEng1, SwTinyRegN, SwEngMax, SwTakeN, SwTakeMove, SwTakeGain;   // (1909)・(1913) swTake* c267sw の sw*（列の意味はヘッダーの注）
        public double EbBindN, EbBindMoney;   // (1785) 追記 2：全ての計器の月で、空の棚の財の記した需要が旧の形より小さい POP×財の行の数と (旧の形−記した需要)×買い値 の和
        public readonly double[] Dem1Good = new double[F2Staples.Length];   // (1734) 1 回目の中核の需要（エンジンの作業欄 F2CoreDem1 の写し・旗 0 は 0）＝表に書かない・試験が読む（2 回目の記帳の規則に依らない 1 回目の需要の口）
        public readonly System.Collections.Generic.List<bool> AboveMinStock = new();   // (1718)
        public Region? HeadRegion;
        public readonly double[] Ff = new double[(int)Instruments.Ff.Count]; internal readonly FoodFirstBuf FfBuf = new();   // (2313) 食の代金と再開の注文の順（InstrumentsFoodfirst.cs）
        // (1935) c273ff 国×階級の食の表 f2c_s の累計（階級の番号で引く・計器が自分の式で頭の盤面から解く値と、エンジンの純記帳 PopBought の写し）
        public double[] CPop = new double[16], CSub = new double[16], CSubV = new double[16], CFlow = new double[16], CPW = new double[16], CCNow = new double[16], CSpend = new double[16];
        public double[,] CQty = new double[16, 8]; public string?[] CName = new string?[16];
        public readonly System.Collections.Generic.List<bool> AboveMin = new();
    }
    /// <summary>州ごとの前の月の主食 5 財の値と最安の財（計器だけの写し・セーブに載らない）。</summary>
    sealed class F2Prev { public bool Has; public int Cheapest = -1; public readonly double[] Px = new double[F2Staples.Length]; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, F2Prev> F2Prevs = new();
    sealed class F2Sink { public System.IO.StreamWriter? W, C; }   // (1935) C＝f2c_s
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, F2Acc> F2Accs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, F2Sink> F2Sinks = new();
    /// <summary>(1785) 州ごとの 2 回目の作業欄（計器だけ・セーブに載らない）：F2Head で開き F2Tail で閉じる＝助走の月は開かない。POP ごとの 2 回目の初めの予算 Bo・新の形の積み UNew・旧と新の形とエンジンの記した金額の和。</summary>
    sealed class F2Z { public bool Active, Zero; public F2Acc? Acc; public double[] Bo = [], UNew = [], SOld = [], SNew = [], SEng = [];
        public bool Part, Tiny; public double[] UO2 = [], WO2 = [], SO2 = [], SN2 = [], SE2 = [], Tau2 = [], Rho2 = []; }   // (1909) c267sw の作業欄（計器だけ）：旧の形の積み・旧の形の記した量・金額の和 3 つ・新の形の τ'（POP ごと）と ρ'（財ごと）
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, F2Z> F2Zs = new();

    /// <summary>試験用：貯めた値の写し（無ければ null）。</summary>
    internal static F2Acc? F2Of(World w) => F2Accs.TryGetValue(w, out var a) ? a : null;

    /// <summary>主食の塊の頭（EconomyStep.Run・主食を 1 つも買う前）：計器が自分の式で POP ごとの λ を解き、分布を人口で貯める。</summary>
    internal static void F2Head(World w, Region r)
    {
        if (!Tg.F2 || w.WarmupFrozen) return;
        var a = F2Accs.GetValue(w, _ => new F2Acc());
        double panMax = 1.0;   // (1959) c279dr：買い占めの倍の主食の財の最大（計器が自分で Stock・TargetStock・PanicBuyWeight から読む）
        if (w.Coef.PanicBuyWeight > 0)
            foreach (var g in r.Goods)
            {
                if (g.Tier != GoodTier.Staple || g.Id >= r.Markets.Length) continue;
                var pm = r.Markets[g.Id];
                if (!(pm.TargetStock > 1e-9)) continue;
                double scarcity = 1.0 - System.Math.Min(1.0, System.Math.Max(0, pm.Stock) / pm.TargetStock);
                if (scarcity > 0.75) { double pn = 1.0 + w.Coef.PanicBuyWeight * (scarcity - 0.75) * 4.0; if (pn > panMax) panMax = pn; }
            }
        a.SelfPanMax = panMax;
        double pMin = double.PositiveInfinity;
        foreach (var g in r.Goods)
        {
            if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || g.Id >= r.Markets.Length) continue;
            var m = r.Markets[g.Id];
            if (m.Stock + m.LastProduced > 0 && m.Price < pMin) pMin = m.Price;
        }
        // (1714) 追記 3（反証の中 2・記録）：州×月の主食の値の対数の差の絶対値（パン・米と、野菜・ジャガイモ・トウモロコシ）と、在庫か産出のある最安の財（m.Price）の入れ替わり。
        var pv = F2Prevs.GetValue(r, _ => new F2Prev());
        int cheap = -1; double cheapPx = double.PositiveInfinity;
        for (int k = 0; k < F2Staples.Length; k++)
        {
            int g = F2Staples[k];
            if (g >= r.Markets.Length) continue;
            var m = r.Markets[g];
            if (m.Stock + m.LastProduced > 0 && m.Price < cheapPx) { cheapPx = m.Price; cheap = k; }
            if (pv.Has && pv.Px[k] > 0 && m.Price > 0) { double d = System.Math.Abs(DetMath.Log(m.Price / pv.Px[k])); if (k < 2) a.DlnPref2 += d; else a.DlnCheap3 += d; }
            pv.Px[k] = m.Price;
        }
        if (pv.Has) { a.RegionMonths += 1; if (cheap != pv.Cheapest) a.CheapSwitches += 1; }
        pv.Cheapest = cheap; pv.Has = true;
        a.HeadRegion = r; a.AboveMin.Clear(); a.AboveMinStock.Clear();
        { var z = F2Zs.GetValue(r, _ => new F2Z()); z.Active = true; z.Acc = a; }   // (1785)
        double harvest = r.HarvestFactor * r.WeatherBandFactor;
        // (1718) c213fb：在庫で詰めた安い食の費用の単価（計器の式＝値は m.Price・在庫は Stock＋前の月の産出・籠は BaseNeed＞0 の主食・必要の和を値の安い順に詰めた費用÷詰めた量＝届かない分は届いた量の平均の値）。
        // 籠の財を先に 1 周で拾い（必要の量の和 baseSum）、POP は 1 周だけ回す（計器の計算量）。
        var basket = new System.Collections.Generic.List<(double Px, double Avail)>();
        double baseSum = 0;
        foreach (var g in r.Goods)
        {
            if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || g.Id >= r.Markets.Length) continue;
            var m = r.Markets[g.Id];
            basket.Add((m.Price, m.Stock + m.LastProduced)); baseSum += g.BaseNeed;
        }
        double needSum = 0;
        foreach (var p in r.Pops) needSum += baseSum * p.Size * (1.0 - p.SubsistenceShare * System.Math.Min(harvest, 1.0));   // (2104) c315ss M＝N×(1−α×ĥ)
        basket.Sort((x, y) => x.Px.CompareTo(y.Px));
        double restNeed = needSum, fillCost = 0;
        foreach (var (px, av) in basket) { if (!(restNeed > 0)) break; if (!(av > 0)) continue; double q = System.Math.Min(av, restNeed); fillCost += q * px; restNeed -= q; }
        double filled = needSum - restNeed, unit = filled > 0 ? fillCost / filled : 0;
        // (1935) c273ff 食の混ざりの計器の式（エンジンの関数を呼ばない）：籠＝栄養が正で BaseNeed が正の財（値は m.Price）・
        //   P＝(流れ min(b, 稼ぎ＋b×世代の入れ替わりの率)〔b は下の bf〕＋自給 (N−M)×在庫で詰めた単価 unit)÷N・割合 s＝e×exp(−(p−p_min)÷P)÷Σ・籠の費用＞bf と b＜M×p_min の人口・今の籠の 1 単位の費用（主食 Σe p÷Σe）。
        var fb = new System.Collections.Generic.List<(double E, double Px)>();
        double fMin = double.PositiveInfinity, stE = 0, stEP = 0;
        foreach (var g in r.Goods)
        {
            if (!(g.Nutrition > 0) || !(g.BaseNeed > 0) || g.Id >= r.Markets.Length) continue;
            var m = r.Markets[g.Id];
            fb.Add((g.BaseNeed, m.Price));
            if (m.Price < fMin) fMin = m.Price;
            if (g.Tier == GoodTier.Staple) { stE += g.BaseNeed; stEP += g.BaseNeed * m.Price; }
        }
        double cNow = stE > 0 ? stEP / stE : 0;
        foreach (var p in r.Pops)
        {
            double need = 0, nAll = 0;
            foreach (var g in r.Goods)
            {
                if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || g.Id >= r.Markets.Length) continue;
                double mn = g.BaseNeed * p.Size * (1.0 - p.SubsistenceShare * System.Math.Min(harvest, 1.0));   // (2104) c315ss
                need += mn; nAll += g.BaseNeed * p.Size;
            }
            double b = p.RemainingBudget, cMin = need * pMin;
            a.AllPopK += p.Size; a.MarketNeed += need;
            if (need > 0 && b < cMin) a.BelowMin += p.Size;
            a.AboveMin.Add(need > 0 && !double.IsPositiveInfinity(pMin) && b >= cMin);
            bool open = need > 0 && !double.IsPositiveInfinity(pMin);
            if (open) { a.CMinOld += cMin; a.CMinStock += need * unit; }
            a.AboveMinStock.Add(open && b >= need * unit);
            double earned = p.LastEarnedPerMonth.Value; if (!(earned > 0)) earned = 0;
            // 〔線 fx/nextfood〕籠を選ぶ手元 bf＝翌月の食の代金（今月の代金−食の前に受け取った給与）を残した残り。安い食の代金までは必ず使える。棚が空の月は籠の最も安い値で数える（エンジンの F2CheapUnit と同じ）
            double bill = need * (unit > 0 ? unit : double.IsPositiveInfinity(fMin) ? 0 : fMin), early = Calendar.OneMonthOf(p.EarnedPerMonth).Value, bf = System.Math.Max(System.Math.Min(b, bill), b - System.Math.Max(0, bill - early));
            double flow = earned + bf * p.GenerationalMix(0.0, 1.0, 1); flow = !(flow > 0) ? 0 : flow < bf ? flow : bf;
            double sub = nAll - need, pu = nAll > 0 ? (flow + sub * unit) / nAll : 0;
            int c = (uint)p.ClassId < 16u ? p.ClassId : 15;
            a.CName[c] ??= p.ClassName;
            a.CPop[c] += p.Size; a.CSub[c] += sub; a.CSubV[c] += sub * unit; a.CFlow[c] += flow; a.CPW[c] += pu * p.Size; a.CCNow[c] += cNow * p.Size;
            if (need > 0 && !double.IsPositiveInfinity(fMin))
            {
                double sw = 0, sp = 0;
                foreach (var x in fb) { double wj = pu > 0 ? x.E * DetMath.Exp(-(x.Px - fMin) / pu) : (x.Px == fMin ? x.E : 0); sw += wj; sp += wj * x.Px; }
                if (sw > 0 && need * sp / sw > bf) a.OverBud += p.Size;
                if (b < need * fMin) a.BelowCheap += p.Size;
            }
        }
    }

    // (1959) c279dr：f2_s の二重計上を計器が自分で数える（ff の v 中〈世界の止める線は直しの有無を見分けない・直しの門は T18〉）。
    // 記した量＝食の財の Market.LastDemand（totalDemand）−家計の外の需要。許し＝Σ人数×Σ主食の e×(1−自給率×自給の印)×買い占めの倍の上の端。F2Tail の hhRec・mTot（エンジンの足し算）は読まない＝totalDemand の行だけが崩れても鳴る。
    // 家計の外の需要 6 本と自給の印は EconomyStep の作業欄にしか無い＝試験 T18 の手の式と同じ読みだけ反射で読む（指示の〈作業欄を新しく読まない〉からの逸脱・事前登録 [2]）。
    static readonly System.Reflection.FieldInfo? ScrHolder = typeof(EconomyStep).GetField("_scratch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
    static System.Reflection.FieldInfo? ScrF(string n) => typeof(EconomyStep).GetNestedType("Scratch", System.Reflection.BindingFlags.NonPublic)?.GetField(n);
    static readonly System.Reflection.FieldInfo?[] ScrOut = [ScrF("InputNeed"), ScrF("InvestDemand"), ScrF("MilitaryDemand"), ScrF("RebelDemand"), ScrF("InputTrickle"), ScrF("EffDemand")];
    static readonly System.Reflection.FieldInfo? ScrHh = ScrF("SsHh");   // (2104) c315ss ĥ（市場の必要＝N×(1−α×ĥ)）

    internal static (double Rec, double Allow) F2SelfCount(Region r, double panMax, object sc)
    {
        double rec = 0, allow = 0;
        var outs = new double[ScrOut.Length][];
        for (int k = 0; k < outs.Length; k++) outs[k] = (double[])ScrOut[k]!.GetValue(sc)!;
        double hh = (double)ScrHh!.GetValue(sc)!;
        foreach (var g in r.Goods)
        {
            if (!(g.Nutrition > 0) || g.Id >= r.Markets.Length) continue; int id = g.Id;
            double ext = 0; for (int k = 0; k < outs.Length; k++) ext += id < outs[k].Length ? outs[k][id] : 0;
            rec += r.Markets[id].LastDemand - ext;
        }
        foreach (var p in r.Pops)
            foreach (var g in r.Goods)
                if (g.Nutrition > 0 && g.Tier == GoodTier.Staple && g.BaseNeed > 0 && g.Id < r.Markets.Length) allow += g.BaseNeed * p.Size * (1.0 - p.SubsistenceShare * hh);
        return (rec, allow * panMax);
    }

    static void F2Self(F2Acc a, Region r)
    {
        if (ScrHolder?.GetValue(null) is not { } sc || ScrHh is null) return;
        var (rec, allow) = F2SelfCount(r, a.SelfPanMax, sc);
        double e = rec - allow;
        if (e > allow * 1e-9 && e > 1e-9) { a.SelfN += 1; a.SelfExc += e; }
    }

    /// <summary>消費の財のループの後：主食 5 財の階級の買った量の和（計器が自分で読む）と 2 回目に移した量（旗 0 は null＝0）を貯める。</summary>
    internal static void F2Tail(World w, Region r, double[]? sold2, double[]? dem1 = null, double hhRec = 0, double mTot = 0)
    {
        if (!Tg.F2 || w.WarmupFrozen) return;
        var a = F2Accs.GetValue(w, _ => new F2Acc());
        if (hhRec > mTot * (1 + 1e-12) + 1e-9) a.DblN += 1;   // (1935) 二重計上の州×月（判定は (1935) の追記 3 (d) のまま）
        F2Self(a, r);
        double exc = hhRec - mTot;   // (1944) 超えた量（家計の記した食の需要の和−(ΣM＋買い占めの分)）
        if (exc > 0)
        {
            a.DblExc += exc;
            double rel = mTot > 0 ? exc / mTot : 1.0;   // 分母 0 で記した量が正＝全てが超え（相対 1 と書く・非有限を書かない）
            if (rel > a.DblRelMax) a.DblRelMax = rel;
            if (exc > mTot * 1e-9) a.DblRealN += 1;   // (1944) 丸めと本物を分ける線＝相対 1e−9（事前登録 m1944 §3）
        }
        for (int k = 0; k < F2Foods.Length; k++)   // (1935) 階級の買えた量（PopBought の純記帳）と食費（買えた量×m.Price）
        {
            int g = F2Foods[k];
            if (g >= r.Markets.Length || r.Markets[g].PopBought is not { } pbf) continue;
            double px = r.Markets[g].Price;
            for (int c = 0; c < pbf.Length; c++) { int cc = c < 16 ? c : 15; a.CQty[cc, k] += pbf[c]; a.CSpend[cc] += pbf[c] * px; }
        }
        bool capital = ReferenceEquals(r, w.Region);   // (1734)
        for (int k = 0; k < F2Staples.Length; k++)
        {
            int g = F2Staples[k];
            if (g >= r.Markets.Length) continue;
            if (capital) a.CapDem[k] = r.Markets[g].LastDemand;   // (1734) 首都州の月の値で上書き＝四半期の最後の月が残る
            if (dem1 is not null && g < dem1.Length) a.Dem1Good[k] += dem1[g];   // (1734)
            if (r.Markets[g].PopBought is { } pb) foreach (var v in pb) a.PopBought += v;
            if (sold2 is not null && g < sold2.Length) { a.Got2 += sold2[g]; a.Got2Good[k] += sold2[g]; }
            a.Rest2Good[k] += r.Markets[g].Stock + (sold2 is not null && g < sold2.Length ? sold2[g] : 0);   // (1718) 2 回目の初めの残りの在庫（旗 0 は締めの在庫）
        }
        // (1714) 追記 3（反証の中 1・記録）：締めの後に残った食の不足 FoodNeed−FoodMet（Nutrition＝1 の間は量）と、そのうち頭で予算≧安い食の費用（計器の式）だった POP の分。
        bool match = ReferenceEquals(a.HeadRegion, r) && a.AboveMin.Count == r.Pops.Count && a.AboveMinStock.Count == r.Pops.Count;
        double uReg = 0;   // (1734) この州×月の予算≧在庫で詰めた費用の POP の不足
        for (int i = 0; i < r.Pops.Count; i++)
        {
            double u = r.Pops[i].FoodNeed - r.Pops[i].FoodMet;
            if (!(u > 0)) continue;
            a.Unmet += u;
            if (match && a.AboveMin[i]) a.UnmetAboveMin += u;
            if (match && a.AboveMinStock[i]) { a.UnmetAboveMinStock += u; uReg += u; }   // (1718)・(1734)
        }
        // (1734) c218so：(b) の州×月の読み＝同じ州に予算≧在庫で詰めた費用の POP の不足と籠の主食（BaseNeed＞0）の締めの在庫が両方正（国×四半期の和では州をまたぐので読めない＝(1724) の教訓②）。
        double left = 0;
        foreach (var g in r.Goods) { if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || g.Id >= r.Markets.Length) continue; double s = r.Markets[g.Id].Stock; if (s > 0) left += s; }
        FoodFirstTail(a, r, left);   // (2313)
        if (uReg > 0 && left > 0) { a.RegLeftUnmetN += 1; a.RegLeftQty += left; a.RegUnmetQty += uReg; }
        // (1769) c228fq (b′)：計器が自分で選ぶ＝籠の主食（BaseNeed＞0）のうち締めの在庫が正で市場の値が最も安い財 g*。締めの後の不足 u（栄養の単位）を g* の量 u÷Nutrition に直し、
        // 残りの予算がその量×g* の市場の値以上の POP の不足を数える（エンジンの作業欄を読まない）。
        if (left > 0)
        {
            Good? gs = null;
            foreach (var g in r.Goods) { if (g.Tier != GoodTier.Staple || !(g.BaseNeed > 0) || !(g.Nutrition > 0) || g.Id >= r.Markets.Length || !(r.Markets[g.Id].Stock > 0)) continue; if (gs is null || r.Markets[g.Id].Price < r.Markets[gs.Id].Price) gs = g; }
            double ub = 0;
            if (gs is not null)
                for (int i = 0; i < r.Pops.Count; i++) { double u = r.Pops[i].FoodNeed - r.Pops[i].FoodMet; if (u > 0 && r.Pops[i].RemainingBudget >= u / gs.Nutrition * r.Markets[gs.Id].Price) ub += u; }
            if (ub > 0) { a.BpN += 1; a.BpUnmet += ub; a.BpLeft += left; }
        }
        a.HeadRegion = null;
        if (F2Zs.TryGetValue(r, out var zt)) zt.Active = false;   // (1785)
    }

    /// <summary>(1785) c234sb：2 回目の財ごと（StapleWant2 の POP の 1 周の後・Instruments.On の時だけ）。計器が自分で選ぶ＝2 回目の順の j 番目の財の市場の在庫（Stock）を読み、
    /// 籠の全ての財の在庫が 0 の州×月だけを数える（払いが起きず予算が財をまたいで変わらない＝旧と新の形を同じ盤面で書ける）。配りの上限は 2 回目の作業欄（F2Q×F2W・残りの必要 R＝R）から、
    /// 縛りは計器の式で書く：旧の形 w＝min(上限, B÷買い値)・新の形 w＝min(上限, (B−前の財までに記した金額)÷買い値)（B≦0 か上限の外は 0）。エンジンの記した値は POP の GoodDemand を読む。
    /// 最後の財で、2 回目の初めの予算 Bo＞0 かつ旧の形の金額＞0 の POP を 1 行に数える（エンジンの関数を呼ばない・力学の値を書かない）。</summary>
    internal static void F2Want2(Region r, int j, int n, double[] f2q, double[] f2w, double[] f2r, double[] f2m, double[] f2bp, Good[] order)
    {
        if (!Tg.F2 || !F2Zs.TryGetValue(r, out var z) || !z.Active || z.Acc is null) return;
        int np = r.Pops.Count;
        if (j == 0)
        {
            if (z.Bo.Length < np) { z.Bo = new double[np]; z.UNew = new double[np]; z.SOld = new double[np]; z.SNew = new double[np]; z.SEng = new double[np]; }
            for (int i = 0; i < np; i++) { z.Bo[i] = r.Pops[i].RemainingBudget; z.UNew[i] = 0; z.SOld[i] = 0; z.SNew[i] = 0; z.SEng[i] = 0; }
            z.Zero = true;
        }
        int id = order[j].Id;
        if (!(r.Markets[id].Stock == 0)) z.Zero = false;
        bool eb = !(r.Markets[id].Stock > 0);   // (1785) 追記 2：空の棚の財（計器が自分で在庫を読む）
        double bp = f2bp[id];
        for (int i = 0; i < np; i++)
        {
            var p = r.Pops[i];
            double rem = f2r[i], b = p.RemainingBudget;
            if (rem > 1e-9 * f2m[i] && bp > 0)
            {
                double cap = System.Math.Min(f2q[i] * f2w[j], rem);
                double ao = b / bp, an = (b - z.UNew[i]) / bp;
                double wo = ao > 0 ? System.Math.Min(cap, ao) : 0, wn = an > 0 ? System.Math.Min(cap, an) : 0;
                z.SOld[i] += wo * bp; z.SNew[i] += wn * bp; z.UNew[i] += wn * bp;   // 在庫 0＝払いなし＝記した金額の全てが払われない
                if (eb && p.GoodDemand < wo) { z.Acc.EbBindN += 1; z.Acc.EbBindMoney += (wo - p.GoodDemand) * bp; }   // (1785) 追記 2：縛りが効いた行（旧の形＝今の残りの予算で縛る）
            }
            z.SEng[i] += p.GoodDemand * bp;
        }
        F2Sw(r, j, n, z, f2q, f2w, f2r, f2m, f2bp, order);   // (1909)
        if (j < n - 1 || !z.Zero) return;
        var a = z.Acc; bool any = false;
        for (int i = 0; i < np; i++)
        {
            double bo = z.Bo[i];
            if (!(bo > 0) || !(z.SOld[i] > 0)) continue;
            any = true;
            double ro = z.SOld[i] / bo, rn = z.SNew[i] / bo, re = z.SEng[i] / bo;
            a.Z0PopN += 1; a.Z0Bud += bo; a.Z0Old += z.SOld[i]; a.Z0New += z.SNew[i]; a.Z0Eng += z.SEng[i];
            if (ro > 1 + 1e-9) a.Z0Old1 += 1;
            if (rn > 1 + 1e-9) a.Z0New1 += 1;
            if (re > 1 + 1e-9) a.Z0Eng1 += 1;
            if (ro > 2) a.Z0Old2 += 1;
            if (re > 2) a.Z0Eng2 += 1;
            if (ro > a.Z0OldMax) a.Z0OldMax = ro;
            if (re > a.Z0EngMax) a.Z0EngMax = re;
        }
        if (any) a.Z0RegN += 1;
    }

    /// <summary>(1909) c267sw：2 回目の財ごと（F2Want2 から・Instruments.On の時だけ）。計器が自分で市場の在庫を読み、全ての 2 回目の州×月で
    /// 旧の形〔(1785)：在庫 0 の財だけ (B−U)÷買い値・在庫のある財は B÷買い値・U＝前の財までに記して払われなかった金額の積み〕と
    /// 新の形〔配り率の見込み ρ'＝min(1, 在庫÷Σ_i F2Q_i×F2W[j])・届かない分の縛り τ'＝(B−F2Q×P')÷(F2Q×Q')（0〜1）・w＝min(F2Q×F2W×(ρ'＋(1−ρ')τ'), R, B÷買い値)〕を数える。
    /// エンジンの関数を呼ばず、エンジンの (q÷rc)÷F2W と別の出所で ρ' を書く。払いはエンジンの今の残りの予算を読む（同じ盤面の反実仮想）。</summary>
    static void F2Sw(Region r, int j, int n, F2Z z, double[] f2q, double[] f2w, double[] f2r, double[] f2m, double[] f2bp, Good[] order)
    {
        int np = r.Pops.Count;
        if (j == 0)
        {
            if (z.UO2.Length < np) { z.UO2 = new double[np]; z.WO2 = new double[np]; z.SO2 = new double[np]; z.SN2 = new double[np]; z.SE2 = new double[np]; z.Tau2 = new double[np]; }
            if (z.Rho2.Length < n) z.Rho2 = new double[n];
            z.Part = false; z.Tiny = false;
            double pw = 0, qw = 0;
            for (int k = 0; k < n; k++)
            {
                double capSum = 0;
                for (int i = 0; i < np; i++) capSum += f2q[i] * f2w[k];
                double s = r.Markets[order[k].Id].Stock;
                double rho = capSum > 0 ? (s > 0 ? System.Math.Min(1.0, s / capSum) : 0) : 1;
                if (s > 0 && s <= 1e-9 * capSum) z.Tiny = true;
                z.Rho2[k] = rho;
                double bpk = f2bp[order[k].Id];
                pw += f2w[k] * rho * bpk; qw += f2w[k] * (1 - rho) * bpk;
            }
            for (int i = 0; i < np; i++)
            {
                double bo = z.Bo[i], pp = f2q[i] * pw, qq = f2q[i] * qw;
                z.Tau2[i] = qq > 0 ? (bo > pp ? System.Math.Min(1.0, (bo - pp) / qq) : 0) : 1;
                z.UO2[i] = 0; z.SO2[i] = 0; z.SN2[i] = 0; z.SE2[i] = 0;
            }
        }
        int id = order[j].Id;
        double st = r.Markets[id].Stock, bp = f2bp[id], sumO = 0, sumE = 0;
        for (int i = 0; i < np; i++)
        {
            var p = r.Pops[i];
            double rem = f2r[i], b = p.RemainingBudget, wo = 0, wn = 0;
            if (rem > 1e-9 * f2m[i] && bp > 0)
            {
                double ao = (st > 0 ? b : b - z.UO2[i]) / bp, an = b / bp;
                wo = ao > 0 ? System.Math.Min(System.Math.Min(f2q[i] * f2w[j], rem), ao) : 0;
                double k = z.Rho2[j] + (1 - z.Rho2[j]) * z.Tau2[i];
                wn = an > 0 ? System.Math.Min(System.Math.Min(f2q[i] * f2w[j] * k, rem), an) : 0;
            }
            z.WO2[i] = wo; sumO += wo; sumE += p.GoodDemand;
            z.SO2[i] += wo * bp; z.SN2[i] += wn * bp; z.SE2[i] += p.GoodDemand * bp;
        }
        F2TakeOldNew(r, j, z, f2q, f2w, st, sumE);   // (1913)
        double ro = sumO > 1e-12 ? System.Math.Min(st, sumO) / sumO : 0;   // 旧の形の配り率（呼び手の rationNow と同じ式を計器が書く）
        for (int i = 0; i < np; i++) z.UO2[i] += (z.WO2[i] - z.WO2[i] * ro) * bp;
        if (j < n - 1 && st > 0 && st < sumE) z.Part = true;   // 配り率 0〜1 の財が最後でない
        if (j < n - 1) return;
        var a = z.Acc!; bool any = false;
        for (int i = 0; i < np; i++)
        {
            double bo = z.Bo[i];
            if (!(bo > 0) || !(z.SO2[i] > 0 || z.SE2[i] > 0)) continue;
            any = true;
            double rO = z.SO2[i] / bo, rN = z.SN2[i] / bo, rE = z.SE2[i] / bo;
            a.SwPopN += 1; a.SwBud += bo; a.SwOld += z.SO2[i]; a.SwNew += z.SN2[i]; a.SwEng += z.SE2[i];
            if (rO > 1 + 1e-9) { a.SwOld1 += 1; if (z.Part) a.SwPartOld1 += 1; }
            if (rN > 1 + 1e-9) a.SwNew1 += 1;
            if (rE > 1 + 1e-9) { a.SwEng1 += 1; if (z.Part) a.SwPartEng1 += 1; }
            if (rE > a.SwEngMax) a.SwEngMax = rE;
        }
        if (!any) return;
        a.SwRegN += 1;
        if (z.Part) a.SwPartRegN += 1;
        if (z.Tiny) a.SwTinyRegN += 1;
    }

    /// <summary>(1913) c268sw：2 回目の財ごとの配りの旧の形と新の形を同じ盤面で数える（F2Sw から・Instruments.On の時だけ・エンジンの関数と作業欄 F2D を読まない）。
    /// 記した需要 w＝POP の GoodDemand・在庫 S＝計器が読んだ市場の在庫・届く見込みの分 d'＝min(w, F2Q×F2W×ρ'_j)（ρ' は F2Sw が自分で書いた Rho2）。
    /// 旧の形＝w×S÷Σw。新の形＝Σd'≧S なら d'×S÷Σd'、そうでなければ d'＋(w−d')×(S−Σd')÷(Σw−Σd')。Σw≦S か Σd'≧Σw の財は旧と新が同じ形＝数えない。
    /// 新で増えた量が旧の 1e-12 倍を超える POP の行を〈増えた行〉に数え、その量の和を〈動いた量〉に足す（丸めの差を数えない）。</summary>
    static void F2TakeOldNew(Region r, int j, F2Z z, double[] f2q, double[] f2w, double st, double sumW)
    {
        if (!(sumW > 1e-12) || !(sumW > st)) return;
        int np = r.Pops.Count;
        double rj = z.Rho2[j], sd = 0;
        for (int i = 0; i < np; i++) sd += System.Math.Min(r.Pops[i].GoodDemand, f2q[i] * f2w[j] * rj);
        if (!(sd < sumW)) return;
        double avail = st > 0 ? st : 0, mv = 0; int gain = 0;
        for (int i = 0; i < np; i++)
        {
            double w = r.Pops[i].GoodDemand, d = System.Math.Min(w, f2q[i] * f2w[j] * rj);
            double nw = sd >= avail ? (sd > 0 ? d * (avail / sd) : 0) : d + (w - d) * ((avail - sd) / (sumW - sd));
            double ol = w * (avail / sumW);
            if (nw - ol > 1e-12 * ol) { mv += nw - ol; gain++; }
        }
        if (gain == 0) return;
        var a = z.Acc!;
        a.SwTakeN += 1; a.SwTakeMove += mv; a.SwTakeGain += gain;
    }

    static void F2Table(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.F2 || sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        var sk = F2Sinks.GetValue(sim, _ => new F2Sink());
        if (sk.W is null) { sk.W = Open("f2", seed); sk.W.WriteLine(F2HeaderText); }
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        int yearLabel = sim.Nations[0].World.Year;
        var sb = new System.Text.StringBuilder();
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var a = F2Accs.GetValue(w, _ => new F2Acc());
            sb.Clear();
            sb.Append(I(yearLabel)).Append('\t').Append(I(q)).Append('\t').Append(NameOf(w))
              .Append('\t').Append(FR(a.AllPopK)).Append('\t').Append(FR(a.MarketNeed))
              .Append('\t').Append(FR(a.BelowMin)).Append('\t').Append(FR(a.PopBought)).Append('\t').Append(FR(a.PopBought - a.Got2)).Append('\t').Append(FR(a.Got2));
            for (int k = 0; k < a.Got2Good.Length; k++) sb.Append('\t').Append(FR(a.Got2Good[k]));
            sb.Append('\t').Append(FR(a.Unmet)).Append('\t').Append(FR(a.UnmetAboveMin)).Append('\t').Append(FR(a.RegionMonths)).Append('\t').Append(FR(a.CheapSwitches))
              .Append('\t').Append(FR(a.DlnPref2)).Append('\t').Append(FR(a.DlnCheap3));
            sb.Append('\t').Append(FR(a.CMinOld)).Append('\t').Append(FR(a.CMinStock)).Append('\t').Append(FR(a.UnmetAboveMinStock));   // (1718)
            for (int k = 0; k < a.Rest2Good.Length; k++) sb.Append('\t').Append(FR(a.Rest2Good[k]));
            for (int k = 0; k < a.CapDem.Length; k++) sb.Append('\t').Append(FR(a.CapDem[k]));   // (1734)
            sb.Append('\t').Append(FR(a.RegLeftUnmetN)).Append('\t').Append(FR(a.RegLeftQty)).Append('\t').Append(FR(a.RegUnmetQty));   // (1734)
            sb.Append('\t').Append(FR(a.BpN)).Append('\t').Append(FR(a.BpUnmet)).Append('\t').Append(FR(a.BpLeft));   // (1769)
            foreach (var v in new[] { a.Z0RegN, a.Z0PopN, a.Z0Bud, a.Z0Old, a.Z0New, a.Z0Eng, a.Z0Old1, a.Z0New1, a.Z0Eng1, a.Z0Old2, a.Z0Eng2, a.Z0OldMax, a.Z0EngMax, a.EbBindN, a.EbBindMoney }) sb.Append('\t').Append(FR(v));
            foreach (var v in new[] { a.SwRegN, a.SwPopN, a.SwBud, a.SwOld, a.SwNew, a.SwEng, a.SwOld1, a.SwNew1, a.SwEng1, a.SwPartRegN, a.SwPartOld1, a.SwPartEng1, a.SwTinyRegN, a.SwEngMax, a.SwTakeN, a.SwTakeMove, a.SwTakeGain, a.DblN, a.OverBud, a.BelowCheap, a.DblExc, a.DblRelMax, a.DblRealN, a.SelfN, a.SelfExc }) sb.Append('\t').Append(FR(v));   // (1909)   // (1785)
            foreach (var v in a.Ff) sb.Append('\t').Append(FR(v));   // (2313)
            sk.W.WriteLine(sb.ToString());
            if (yearLabel % 10 == 0 && q % 4 == 3)   // (1935) f2c_s：年が 10 の倍数の年の第 4 四半期だけ
            {
                if (sk.C is null) { sk.C = Open("f2c", seed); sk.C.WriteLine(F2cHeaderText); }
                for (int c = 0; c < 16; c++)
                {
                    if (!(a.CPop[c] > 0)) continue;
                    sb.Clear();
                    sb.Append(I(yearLabel)).Append('\t').Append(I(q % 4)).Append('\t').Append(NameOf(w)).Append('\t').Append(I(c)).Append('\t').Append(a.CName[c] ?? "");
                    sb.Append('\t').Append(FR(a.CPop[c] / 3));
                    for (int k = 0; k < F2Foods.Length; k++) sb.Append('\t').Append(FR(a.CQty[c, k] / 3));
                    foreach (var v in new[] { a.CSub[c], a.CSubV[c], a.CSpend[c], a.CFlow[c], a.CPW[c], a.CCNow[c] }) sb.Append('\t').Append(FR(v / 3));
                    sk.C.WriteLine(sb.ToString());
                }
            }
            System.Array.Clear(a.CPop); System.Array.Clear(a.CSub); System.Array.Clear(a.CSubV); System.Array.Clear(a.CFlow); System.Array.Clear(a.CPW); System.Array.Clear(a.CCNow); System.Array.Clear(a.CSpend); System.Array.Clear(a.CQty);   // (1935)
            a.AllPopK = a.MarketNeed = a.DblN = a.DblExc = a.DblRelMax = a.DblRealN = a.SelfN = a.SelfExc = a.OverBud = a.BelowCheap = a.BelowMin = a.PopBought = a.Got2 = 0; System.Array.Clear(a.Got2Good);
            a.Unmet = a.UnmetAboveMin = a.RegionMonths = a.CheapSwitches = a.DlnPref2 = a.DlnCheap3 = 0;
            a.CMinOld = a.CMinStock = a.UnmetAboveMinStock = 0; System.Array.Clear(a.Rest2Good);   // (1718)
            a.RegLeftUnmetN = a.RegLeftQty = a.RegUnmetQty = 0; System.Array.Clear(a.CapDem); System.Array.Clear(a.Dem1Good);   // (1734)
            a.BpN = a.BpUnmet = a.BpLeft = 0;   // (1769)
            System.Array.Clear(a.Ff);   // (2313)
            a.Z0RegN = a.Z0PopN = a.Z0Bud = a.Z0Old = a.Z0New = a.Z0Eng = a.Z0Old1 = a.Z0New1 = a.Z0Eng1 = a.Z0Old2 = a.Z0Eng2 = a.Z0OldMax = a.Z0EngMax = a.EbBindN = a.EbBindMoney = 0;
            a.SwRegN = a.SwPopN = a.SwBud = a.SwOld = a.SwNew = a.SwEng = a.SwOld1 = a.SwNew1 = a.SwEng1 = a.SwPartRegN = a.SwPartOld1 = a.SwPartEng1 = a.SwTinyRegN = a.SwEngMax = a.SwTakeN = a.SwTakeMove = a.SwTakeGain = 0;   // (1909)   // (1785)
        }
    }

    static void F2Close(MultiNationSim sim) { if (F2Sinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; sk.C?.Dispose(); sk.C = null; } }
}
