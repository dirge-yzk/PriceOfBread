namespace PriceOfBread.SimCore;

// 力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を足さない（蓄えは ConditionalWeakTable の側）。〔履歴 InstrumentsAiBuild.cs#1〕
public static partial class Instruments
{
    internal const string AibHeaderText = "quarter\tyear\tnation\tcalls\treturnFundingCount\treturnRoomCount\troomEntryPerMonthMean\tbufferEntryMean\ttreasuryEntryStock\t"
        + "overCostCapCandidateCount\tstartedCount\tstartedOverCapCount\trefusedCount\tskipRoomCount\tstartedOutlayPerMonth\tstartedByCategory\tstartedGoods\toverCapGoods\tskippedGoods\t"
        + "warshipScaleSum\tsailingShipScaleSum\tartilleryScaleSum\trifleScaleSum\tsteelScaleSum\twarshipBuiltSum\tsailingShipBuiltSum\tartilleryBuiltSum\trifleBuiltSum\twarshipBuildingCount\tsailingShipBuildingCount\tartilleryBuildingCount\trifleBuildingCount	bestRegionCount	bestRootDeadCount	rootDroppedCount	bestRootDeadGoods	rootDroppedGoods	rootDroppedBlockers	builtUnits	builtIdleUnits	builtIdleGoods	pickRegions	pickDiff	oldOutside	newOutside\tpendRegionSum\tpendBuildingCount\tpendGateClosedCount\tbuildingSlowCount\tpendTreasuryLowCount\tpendIdleOtherCount\tpendIdleOutlayPerMonth\tbuildingOutlayPerMonth\tpendRegionPickCount\tpendRegionStartedCount\tpendRegionPickGoods\tstateUnitsMaxNG\tnonSeatDoneRgo\tnonSeatDonePre\traiseInBuildCount\tstateProdCount\tstateProdBuildingCount\trebuildProfitRefCost\trebuildLossRefCost\tnewProfitRefCost\tnewLossRefCost\tstartWantRefCost\tthinStartCount\tborrowStartRefCost\ttargetFoldSum\tbuildingFoldCount\tthinFoldCount\tthinMissingFoldRefCost\ttreasuryFoldStock\tbufferFoldStock\tlockedFoldCount"; sealed class RbMem { public double Share = 1, Peak = double.NaN; } static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Producer, RbMem> RbMems = new(); static void AibRebuild(World w, Region r, Producer p) { if (!Tg.AiBuild) return; var a = AibAccs.GetOrCreateValue(w); var m = RbMems.GetOrCreateValue(p); double u = FactoryEquipment.UnitSeats(p, w.Coef, r.SlotsPlaced), g = p.StateTarget * u - p.BuiltScale; double ratio = World.ConstructionRatio(p, w.Coef), k = ratio * u, cost = p.ConstructionLeft * p.ConstructionPayPerDay / (1.0 - w.Coef.FactoryMaterialFrac.Value); m.Share = ratio / World.BuildRatio(p, w.Coef, r.SlotsPlaced); if (double.IsNaN(m.Peak)) m.Peak = g > 0 ? p.StateTarget * u - Math.Floor(g / u + 1e-9) * u : p.BuiltScale; double re = k > 0 ? Math.Min(k, Math.Max(0, m.Peak - p.BuiltScale)) / k : 0; if (re > 1 - 1e-6) re = 1; m.Peak = Math.Max(m.Peak, p.BuiltScale + k); int loss = p.LastRevenue > p.LastCost ? 0 : 1; a.RbCost[loss] += re * cost; a.RbCost[2 + loss] += (1 - re) * cost; a.RbCost[4] += cost / m.Share; if (m.Share < 0.5) a.RbThin++; if (S(w).Borrowed > 0) a.RbCost[5] += cost; }

    sealed class AibAcc
    {
        public int Calls, ReturnFunding, ReturnRoom, OverCap, Started, StartedOverCap, Refused, SkipRoom, BestN, BestDead, RootDropped, PickRegions, PickDiff, OldOutside, NewOutside;   // Pick*＝旧の選び（埋まりを掛けない点数の最大）と新の選び（今の bestGr）の州ごとの比べ。RootDropped〔履歴 InstrumentsAiBuild.cs#2〕
        public double RoomSum, BufferSum, TreasuryEntry, StartedOutlay;
        public int PendRegions, PendBuilding, PendGate, BuildSlow, PendTreasury, PendOther, PendPick, PendStarted;   // (1634) c191fd 国営の待ち（目標＞棟）の入口の断面と、待ちのある州の選びと着工。(2203) c339sb BuildSlow＝工事中（StateProdBuilding と同じ母集合）のうち進みの率が 0.15 未満の数（列 buildingSlowCount）
        public double PendIdleOutlay, BuildingOutlay;
        public readonly double[] RbCost = new double[6]; public int RbThin; public int RaiseInBuild, StateProd, StateProdBuilding;   // (1957) c279fb 工事中の作り手の目標を上げた回・入口の国営の作り手（目標か持分が正）と、そのうち工事中（計器が世界から自分で数える）
        public int NonSeatDoneRgo, NonSeatDonePre;   // (1953) c278fb 四半期に完成した国営の建設のうち席の道でない作り手の件数（Eligible でない＝RGO ほか・置く前の州の Eligible な工場）
        public readonly SortedDictionary<string, int> PendPickGoods = new(StringComparer.Ordinal);
        public readonly SortedDictionary<string, int> ByCategory = new(StringComparer.Ordinal), StartedGoods = new(StringComparer.Ordinal), OverCapGoods = new(StringComparer.Ordinal), SkippedGoods = new(StringComparer.Ordinal),
            BestDeadGoods = new(StringComparer.Ordinal), DroppedGoods = new(StringComparer.Ordinal), DroppedBlockers = new(StringComparer.Ordinal);   // BestDeadGoods〔履歴 InstrumentsAiBuild.cs#3〕
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, AibAcc> AibAccs = new();

    /// <summary>TryBuildFacility が（国家の支払い率 r の門を通って）入った：その回の余地（上限−数えた出費）とバッファ・国庫。</summary>
    internal static void AiBuildEnter(World w, double room, double buffer)
    {
        if (!Tg.AiBuild) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var a = AibAccs.GetOrCreateValue(w);
        a.Calls++; a.RoomSum += room; a.BufferSum += buffer; a.TreasuryEntry = w.Treasury.Value;
        // (1634) c191fd 入口の国営の待ちを世界から自分で数える（エンジンの局所変数を受け取らない）。待ち＝StateTarget＞棟（州の置き済みで数える）。
        // 工事中でない待ちは着工できない理由を BuildFactory の門の順（Discovery.Gate・初日の工賃）で 1 つに分ける。読むだけ。
        foreach (var r in w.Regions)
        {
            bool any = false, slow = BuildRateBelow(r, w.Coef, 0.15);
            foreach (var p in r.Producers)
            {
                if (p.StateTarget > 0 || p.BuiltScale > 0) { a.StateProd++; if (p.ConstructionLeft > 0) { a.StateProdBuilding++; if (slow) a.BuildSlow++; } }   // (1957) 入口の国営の作り手と工事中の印
                if (p.ConstructionLeft > 0) a.BuildingOutlay += Calendar.PerDayToPerMonth(p.ConstructionPayPerDay) + World.ConstructionMaterialPerMonth(r, p, w.Coef);
                double n = FactoryEquipment.UnitSeats(p, w.Coef, r.SlotsPlaced), gap = p.StateTarget * n - p.BuiltScale;   // (1953) 待ち＝不足（目標×1 棟の u−国営の持分）が正（計器が自分で数える・丸めの守りは相対 1e-9）
                if (!(gap > 1e-9 * n)) continue;
                any = true;
                if (p.ConstructionLeft > 0) { a.PendBuilding++; continue; }
                double e0 = UtilityAgent.NewFacilityOutlayPerMonth(w, r, p);
                if (e0 > 0) a.PendIdleOutlay += e0;
                if (!(Discovery.Gate(r, p) > 0)) a.PendGate++;
                else if (p.GoodId >= 0 && w.Treasury.Value < World.FactoryPayPerDay(p.GoodId, w.Coef, out _) * (Math.Min(gap, n) / n)) a.PendTreasury++;   // (1953) 初日の工賃×ρ（ρ＝min(不足, N)÷u）
                else a.PendOther++;
            }
            if (any) a.PendRegions++;
        }
    }
    /// <summary>(2203) c339sb 州の工事の進みの率が線 below を下回るか（計器の中だけの数・エンジンの採算の関数を呼ばず、市場の値段と係数から 1÷(1＋(束の費用÷参照÷半減点) の急さ乗) を自分で組む）。建造物か機械の市場が無い州は偽。</summary>
    static bool BuildRateBelow(Region r, Coefficients c, double below)
    {
        int b = Catalog.BuildingId, m = c.MachineGoodId;
        if (b >= r.Markets.Length || m >= r.Markets.Length) return false;
        double x = (c.ConsBuilding * r.Markets[b].Price + c.ConsMachine * r.Markets[m].Price) / (c.ConsBuilding * Catalog.RefPrices[b] + c.ConsMachine * Catalog.RefPrices[m]);
        return 1.0 / (1.0 + DetMath.Pow(x / c.FactoryBuildPriceCeil, c.FactoryBuildAffordSteep)) < below;
    }
    /// <summary>門で戻った回（funding＝支払い率 r＜1・そうでなければ月の出費の余地が無い）。funding の回は Enter の前に戻る＝ここで calls に足す。</summary>
    internal static void AiBuildReturn(World w, bool funding)
    {
        if (!Tg.AiBuild) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var a = AibAccs.GetOrCreateValue(w);
        if (funding) { a.Calls++; a.ReturnFunding++; } else a.ReturnRoom++;
    }
    internal static void AiBuildOverCap(World w, int goodId)
    {
        if (!Tg.AiBuild) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var a = AibAccs.GetOrCreateValue(w);
        a.OverCap++; string n = Catalog.Goods[goodId].Name; a.OverCapGoods.TryGetValue(n, out var c); a.OverCapGoods[n] = c + 1;
    }
    internal static void AiBuildSkipRoom(World w, int goodId)
    {
        if (!Tg.AiBuild) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var a = AibAccs.GetOrCreateValue(w);
        a.SkipRoom++; string n = Catalog.Goods[goodId].Name; a.SkippedGoods.TryGetValue(n, out var c); a.SkippedGoods[n] = c + 1;
    }
    /// <summary>
    /// 〔履歴 InstrumentsAiBuild.cs#4〕
    /// </summary>
    internal static void AiBuildBest(World w, int goodId, bool rootDead)
    {
        if (!Tg.AiBuild) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var a = AibAccs.GetOrCreateValue(w);
        a.BestN++;
        if (!rootDead) return;
        a.BestDead++; string n = Catalog.Goods[goodId].Name; a.BestDeadGoods.TryGetValue(n, out var c); a.BestDeadGoods[n] = c + 1;
    }
    /// <summary>州ごとの +1 棟の選び：旧（(1985) c285fo 正の点数と上流の口に埋まり FillOf を掛けた (1614)(1621) の旧の規則の最大の財）と新（今の選び＝埋まりを掛けない）。-1＝選びなし。器の外＝棟の載る個体（FindFactory）が無いか Eligible でない。置く前の州では旧＝新（違いは 0）。</summary>
    internal static void AiBuildPick(World w, Region r, int oldGid, int newGid, bool pendingRegion)
    {
        if (!Tg.AiBuild) return;
        var a = AibAccs.GetOrCreateValue(w);
        a.PickRegions++;
        if (pendingRegion && newGid >= 0) { a.PendPick++; string pn = Catalog.Goods[newGid].Name; a.PendPickGoods.TryGetValue(pn, out var pc); a.PendPickGoods[pn] = pc + 1; }   // (1634) 待ちのある州の選び（旗 0 は州ごと飛ばす＝0）
        if (oldGid != newGid) a.PickDiff++;
        bool Out(int g) { var p = World.FindFactory(r, g); return p is null || !FactoryEquipment.Eligible(p); }
        if (oldGid >= 0 && Out(oldGid)) a.OldOutside++;
        if (newGid >= 0 && Out(newGid)) a.NewOutside++;
    }
    /// <summary>(1634) 試験用：今積まれている国営の待ちの断面（pendRegionSum・pendRegionPickCount・pendRegionStartedCount・pendIdleOutlayPerMonth）。</summary>
    internal static (int Regions, int Pick, int Started, double IdleOutlay) AibPendOf(World w)
    {
        var a = AibAccs.GetOrCreateValue(w);
        return (a.PendRegions, a.PendPick, a.PendStarted, a.PendIdleOutlay);
    }
    /// <summary>試験用：今積まれている旧と新の選びの比べ（pickRegions・pickDiff・oldOutside・newOutside）。</summary>
    internal static (int Regions, int Diff, int OldOutside, int NewOutside) AibPickOf(World w)
    {
        var a = AibAccs.GetOrCreateValue(w);
        return (a.PickRegions, a.PickDiff, a.OldOutside, a.NewOutside);
    }
    /// <summary>
    /// 〔履歴 InstrumentsAiBuild.cs#5〕
    /// </summary>
    internal static void AiBuildRootDropped(World w, int goodId, int blockerGood)
    {
        if (!Tg.AiBuild) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var a = AibAccs.GetOrCreateValue(w);
        a.RootDropped++; string n = Catalog.Goods[goodId].Name; a.DroppedGoods.TryGetValue(n, out var c); a.DroppedGoods[n] = c + 1;
        string b = blockerGood >= 0 && blockerGood < Catalog.Goods.Length ? Catalog.Goods[blockerGood].Name : "-"; a.DroppedBlockers.TryGetValue(b, out var c2); a.DroppedBlockers[b] = c2 + 1;   // 行き止まりの財（根が無い原因）
    }
    /// <summary>州の最良を SetStateTarget で押した結果：<paramref name="started"/>＝着工した（ConstructionLeft ＞ 0）・そうでなければ拒まれて意志が残った。</summary>
    internal static void AiBuildTried(World w, int goodId, double est, bool started, bool overCostCap, bool pendingRegion)
    {
        if (!Tg.AiBuild) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        var a = AibAccs.GetOrCreateValue(w);
        if (!started) { a.Refused++; return; }
        if (pendingRegion) a.PendStarted++;   // (1634) 待ちのある州の着工
        a.Started++; if (overCostCap) a.StartedOverCap++; a.StartedOutlay += est > 0 ? est : 0;
        string n = Catalog.Goods[goodId].Name; a.StartedGoods.TryGetValue(n, out var c); a.StartedGoods[n] = c + 1;
        string cat = Catalog.FactorySpec(goodId).Category; a.ByCategory.TryGetValue(cat, out var k); a.ByCategory[cat] = k + 1;
    }

    /// <summary>(1957) c279fb AI の +1 棟が工事中の作り手を選び、目標だけを上げた（次の工事は今の工事の完成の後）。</summary>
    internal static void AiBuildRaisedInBuild(World w)
    {
        if (!Tg.AiBuild) return;
        AibAccs.GetOrCreateValue(w).RaiseInBuild++;
    }

    /// <summary>(1953) c278fb 国営の建設の完成（Instruments.FacilityCompleted から）。席の道でない作り手（Eligible でない＝RGO ほか・置く前の州の Eligible な工場）を分けて数える。</summary>
    internal static void AibCompleted(World w, Region r, Producer p)
    {
        if (!Tg.AiBuild) return;
        if (!FactoryEquipment.Eligible(p)) AibAccs.GetOrCreateValue(w).NonSeatDoneRgo++;
        else if (!r.SlotsPlaced) AibAccs.GetOrCreateValue(w).NonSeatDonePre++;
    }
    /// <summary>助走の分は数えない（Phase の warm が呼ぶ）。助走は 20 四半期の AI の判断が最初の行に積まれ、G0 の分母が偏る。</summary>
    static void AibClear(MultiNationSim sim)
    {
        if (!Tg.AiBuild) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        foreach (var n in sim.Nations)
        {
            var a = AibAccs.GetOrCreateValue(n.World);
            a.Calls = a.ReturnFunding = a.ReturnRoom = a.OverCap = a.Started = a.StartedOverCap = a.Refused = a.SkipRoom = a.BestN = a.BestDead = a.RootDropped = a.PickRegions = a.PickDiff = a.OldOutside = a.NewOutside = 0;
            a.RoomSum = a.BufferSum = a.TreasuryEntry = a.StartedOutlay = 0;
            a.PendRegions = a.PendBuilding = a.PendGate = a.BuildSlow = a.PendTreasury = a.PendOther = a.PendPick = a.PendStarted = 0; a.PendIdleOutlay = a.BuildingOutlay = 0; a.PendPickGoods.Clear(); a.NonSeatDoneRgo = a.NonSeatDonePre = 0; a.RaiseInBuild = a.StateProd = a.StateProdBuilding = 0; a.RbThin = 0; Array.Clear(a.RbCost);
            a.ByCategory.Clear(); a.StartedGoods.Clear(); a.OverCapGoods.Clear(); a.SkippedGoods.Clear(); a.BestDeadGoods.Clear(); a.DroppedGoods.Clear(); a.DroppedBlockers.Clear();
        }
    }

    static void AibFold(Sink sk, ulong seed, World w, int q, bool picked, bool yearEnd)
    {
        if (!Tg.AiBuild) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!(picked || yearEnd) || !(w.TotalPopulation > 0)) return;
        var a = AibAccs.GetOrCreateValue(w);
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string Join<T>(SortedDictionary<string, T> d) => string.Join(';', d.Select(kv => kv.Key + ":" + kv.Value));
        int enters = a.Calls - a.ReturnFunding;   // 余地を測った回（支払い率 r の門を通った回）
        double wsS = 0, shS = 0, arS = 0, rfS = 0, stS = 0, wsB = 0, shB = 0, arB = 0, rfB = 0; int wsN = 0, shN = 0, arN = 0, rfN = 0;   // 鎖の中間の断面（Scale と BuiltScale は読むだけ）
        long rbTarget = 0; int rbBuild = 0, rbThin = 0; double rbMiss = 0; var stUnits = new int[Catalog.Goods.Length];   // (1953) 国×財の国営の棟（州ごとの 国営の持分÷1 棟の u の四捨五入を足す）＝最大が stateUnitsMaxNG
        int builtU = 0, builtIdleU = 0; var builtIdleGoods = new SortedDictionary<string, int>(StringComparer.Ordinal);   // builtU〔履歴 InstrumentsAiBuild.cs#6〕
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
            {
                int g = p.GoodId;
                rbTarget += p.StateTarget; if (p.ConstructionLeft > 0) { rbBuild++; if (RbMems.TryGetValue(p, out var rm) && rm.Share < 0.5) { rbThin++; rbMiss += (1 / rm.Share - 1) * World.ConstructionRatio(p, w.Coef) * Catalog.FactorySpec(p.GoodId).Cost; } } if (g >= 0 && g < stUnits.Length && p.BuiltScale > 0) stUnits[g] += (int)Math.Round(p.BuiltScale / FactoryEquipment.UnitSeats(p, w.Coef, r.SlotsPlaced), MidpointRounding.AwayFromZero);
                if (p.ConstructionLeft <= 0 && !p.Bankrupt && g >= 0 && g < Catalog.Goods.Length && w.StateUnitsOf(p) is var su and > 0)
                {
                    builtU += su;
                    if (!(p.Output > 1e-9)) { builtIdleU += su; string gn = Catalog.Goods[g].Name; builtIdleGoods.TryGetValue(gn, out var bc); builtIdleGoods[gn] = bc + su; }
                }
                if (g == Catalog.WarshipId) { wsS += p.Scale; wsB += p.BuiltScale; if (p.ConstructionLeft > 0) wsN++; }
                else if (g == Catalog.SailingShipId) { shS += p.Scale; shB += p.BuiltScale; if (p.ConstructionLeft > 0) shN++; }
                else if (g == Catalog.ArtilleryId) { arS += p.Scale; arB += p.BuiltScale; if (p.ConstructionLeft > 0) arN++; }
                else if (g == Catalog.RifleId) { rfS += p.Scale; rfB += p.BuiltScale; if (p.ConstructionLeft > 0) rfN++; }
                else if (g == Catalog.SteelId) stS += p.Scale;
            }
        sk.Aib ??= Open("aib", seed);
        if (!sk.AibHeader) { sk.Aib.WriteLine(AibHeaderText); sk.AibHeader = true; }
        sk.Aib.WriteLine(string.Join('\t', I(q), I(w.Year), NameOf(w), I(a.Calls), I(a.ReturnFunding), I(a.ReturnRoom),
            F(enters > 0 ? a.RoomSum / enters : double.NaN), F(enters > 0 ? a.BufferSum / enters : double.NaN), F(a.TreasuryEntry),
            I(a.OverCap), I(a.Started), I(a.StartedOverCap), I(a.Refused), I(a.SkipRoom), F(a.StartedOutlay), Join(a.ByCategory), Join(a.StartedGoods), Join(a.OverCapGoods), Join(a.SkippedGoods),
            F(wsS), F(shS), F(arS), F(rfS), F(stS), F(wsB), F(shB), F(arB), F(rfB), I(wsN), I(shN), I(arN), I(rfN),
            I(a.BestN), I(a.BestDead), I(a.RootDropped), Join(a.BestDeadGoods), Join(a.DroppedGoods), Join(a.DroppedBlockers),
            I(builtU), I(builtIdleU), Join(builtIdleGoods), I(a.PickRegions), I(a.PickDiff), I(a.OldOutside), I(a.NewOutside),
            I(a.PendRegions), I(a.PendBuilding), I(a.PendGate), I(a.BuildSlow), I(a.PendTreasury), I(a.PendOther), F(a.PendIdleOutlay), F(a.BuildingOutlay),
            I(a.PendPick), I(a.PendStarted), Join(a.PendPickGoods), I(stUnits.Max()), I(a.NonSeatDoneRgo), I(a.NonSeatDonePre), I(a.RaiseInBuild), I(a.StateProd), I(a.StateProdBuilding), F(a.RbCost[0]), F(a.RbCost[1]), F(a.RbCost[2]), F(a.RbCost[3]), F(a.RbCost[4]), I(a.RbThin), F(a.RbCost[5]), I((int)rbTarget), I(rbBuild), I(rbThin), F(rbMiss), F(w.Treasury.Value), F(UtilityAgent.FiscalBufferOf(w)), I(rbThin > 0 && w.Treasury.Value - UtilityAgent.FiscalBufferOf(w) > rbMiss ? rbThin : 0)));
        a.Calls = a.ReturnFunding = a.ReturnRoom = a.OverCap = a.Started = a.StartedOverCap = a.Refused = a.SkipRoom = a.BestN = a.BestDead = a.RootDropped = a.PickRegions = a.PickDiff = a.OldOutside = a.NewOutside = 0;
        a.RoomSum = a.BufferSum = a.TreasuryEntry = a.StartedOutlay = 0;
        a.PendRegions = a.PendBuilding = a.PendGate = a.BuildSlow = a.PendTreasury = a.PendOther = a.PendPick = a.PendStarted = 0; a.PendIdleOutlay = a.BuildingOutlay = 0; a.PendPickGoods.Clear(); a.NonSeatDoneRgo = a.NonSeatDonePre = 0; a.RaiseInBuild = a.StateProd = a.StateProdBuilding = 0; a.RbThin = 0; Array.Clear(a.RbCost);
        a.ByCategory.Clear(); a.StartedGoods.Clear(); a.OverCapGoods.Clear(); a.SkippedGoods.Clear(); a.BestDeadGoods.Clear(); a.DroppedGoods.Clear(); a.DroppedBlockers.Clear();
    }
}
