namespace PriceOfBread.SimCore;

// 首都の装備の充足が何で律速されるか（値段の門・配給・投入・需要の側）を、同じ盤面の断面で分ける。〔履歴 InstrumentsArms.cs#1〕
// 限界：四半期の末の断面＝発見の四半期（汽船・自動車の解禁）と軍の規模が月の中で変わる四半期は stock_s の値とずれる（行を厳密値として使わない）。
public static partial class Instruments
{
    sealed class ArmsSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, ArmsSink> ArmsSinks = new();

    /// <summary>(2449) 首都の、月の決算の頭の武器庫の自動車（輜重の燃料の注文が読む値・武器庫が一度も開いていない軍は非数＝目標どおりと読む）。計器だけ・セーブに載らない。</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, System.Runtime.CompilerServices.StrongBox<double>> ArmsCars = new();

    /// <summary>(2438) 首都の軍需の財の、月の決算が使った値段（財の番号ごと・写していない財は非数）。四半期の末の値段は清算の後に 1 か月歩いた物＝決算の発注の写しには使えない。計器だけ・セーブに載らない。</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, double[]> ArmsPxs = new();

    /// <summary>EconomyStep.Run の頭（<see cref="MbillHead"/> の中から）：首都の軍需の財の値段を控える（月の決算の間、財の値段は動かない）。</summary>
    static void ArmsHead(World w, Region r)
    {
        if (!Tg.ArmsCopy || w.Regions.Count == 0 || !ReferenceEquals(w.Regions[0], r)) return;
        var px = ArmsPxs.GetValue(r, static x => { var a = new double[x.Markets.Length]; System.Array.Fill(a, double.NaN); return a; });
        foreach (int g in w.Coef.MilitaryGoods) if (g >= 0 && g < px.Length) px[g] = r.Markets[g].Price;
        if (Catalog.CrudeOilId < px.Length) px[Catalog.CrudeOilId] = r.Markets[Catalog.CrudeOilId].Price;
        ArmsCars.GetOrCreateValue(r).Value = r.ArmsStock is { } held ? held.GetValueOrDefault(Catalog.AutomobileId) : double.NaN;
    }

    /// <summary>最後の月の決算が使った値段（控えが無ければ今の値段）。</summary>
    internal static double ArmsPx(Region r, int g) => ArmsPxs.TryGetValue(r, out var px) && g < px.Length && !double.IsNaN(px[g]) ? px[g] : r.Markets[g].Price;

    /// <summary>財の配り率（型の値の取り出しはここ 1 か所）。</summary>
    static double RationOf(Market m) => m.LastRation.Value;

    static readonly (string Name, int Id)[] ArmsNamed = [("rifle", Catalog.RifleId), ("ammo", Catalog.AmmunitionId), ("artillery", Catalog.ArtilleryId), ("horse", Catalog.HorseId)];
    static readonly string[] ArmsGoodCols =
    [
        "WeightRate", "WantQty", "ArmoryHeldQty", "ArmoryTargetQty", "OrderQty", "AffordShare", "PriceGateShare", "RationShare", "GotQty",
        "CapitalPriceOverRefLevelRatio", "CapitalStockQty", "NationOutputQty", "NationNonCapitalStockQty", "FillContribShare",
    ];
    static readonly string[] ArmsNationCols =
    [
        "budgetQty", "budgetCeilingQty", "soldierWelfareShare", "navalShare", "armySkillMul", "armySkill", "qualityMul", "cohesionMul", "militaryIndex", "landPowerIndex",
        "otherWantQty", "otherFillContribQty", "engineEquipFillShare", "soldierK", "readinessShare", "wantQtyTotal", "fillContribQtyTotal",
    ];

    internal static string ArmsHeaderText
    {
        get
        {
            var h = new List<string> { "quarter", "year", "nation" };
            foreach (var (n, _) in ArmsNamed) foreach (var c in ArmsGoodCols) h.Add(n + c);
            h.AddRange(ArmsNationCols);
            return string.Join('\t', h);
        }
    }

    /// <summary>(2453) 首都の陸の装備の段の発注の式の写し（重み・値段の門・支払える割合・届いた燃料で動く車両の割合）。armsfill_s と equipden_s が同じこの 1 本を読む。</summary>
    static (double PriceLevel, int Nb, double[] Rate, bool[] Land, double[] Gates, double NeedShare, double WarShare, double MotorRun) ArmsPlanOf(World w, Region cap)
    {
        var c = w.Coef;
        const double eps = 1e-9;
        int ng = cap.Markets.Length;
        double scale = cap.MilitaryScale, scalePeace = cap.MilitaryScalePeace;
        double priceLevel = System.Math.Max(!double.IsNaN(S(w).ArmsPriceAtClose) ? S(w).ArmsPriceAtClose : cap.PriceLevel, eps);   // (1672) c200pl 写しは機関が使った締めの前の物価を読む（W2 の後の州の欄は締めの後の物価）

        // 陸の装備の段に入る財（艦は 0）の、発見の解禁度を通した重み付きの原単位
        int nb = c.MilitaryGoods.Length;
        var rate = new double[nb]; var land = new bool[nb];
        for (int b = 0; b < nb; b++)
        {
            int gid = c.MilitaryGoods[b];
            land[b] = System.Array.IndexOf(c.FleetGoodIds, gid) < 0 && gid >= 0 && gid < ng;
            rate[b] = land[b] ? c.MilitaryRates[b] * Discovery.GoodGate(cap, gid) : 0.0;
        }
        // 支払能力（(2347)(2367) 平時の必要のうち値段の門を通した望む量の費用を先に賄い、武器庫の財の戦時の上乗せの望む量は残りで買う＝式の写し）
        double needCost = 0, warCost = 0;
        var gates = new double[nb];
        double GateOf(int gid, double p)   // 値段の門（式の写し）
        {
            double rp = gid < Catalog.RefPrices.Length ? Catalog.RefPrices[gid] * priceLevel : 0.0;
            if (!(rp > eps)) return 1.0;
            double a = c.FactoryBuildAfford(System.Math.Max(p, eps), rp);
            return a > 0 && a <= 1 ? 1.0 - 1.0 * (1.0 - a) : 1.0;
        }
        for (int b = 0; b < nb; b++)
        {
            if (!land[b]) continue;
            int gid = c.MilitaryGoods[b];
            double p = ArmsPx(cap, gid);
            gates[b] = GateOf(gid, p);
            needCost += scalePeace * rate[b] * p * gates[b];
            if (b < c.MilitaryWearRatesPerMonth.Length && c.MilitaryWearRatesPerMonth[b] < 1.0) warCost += (scale - scalePeace) * rate[b] * p * gates[b];
        }
        // (2445)(2449) 輜重の燃料も同じ割りの分母に入る（自動車の解禁度と、決算の頭の武器庫の自動車÷目標を掛ける・式の写し）
        int ib = System.Array.IndexOf(c.MilitaryGoods, Catalog.AutomobileId);
        double motorFull = c.MotorFuelRate * Discovery.GoodGate(cap, Catalog.AutomobileId), motorRate = 0.0, motorGate = 1.0;
        double carTarget = ib >= 0 && land[ib] ? scalePeace * rate[ib] / System.Math.Max(1e-6, ib < c.MilitaryWearRatesPerMonth.Length ? c.MilitaryWearRatesPerMonth[ib] : 1.0) : 0.0;
        if (motorFull > 0 && carTarget > eps)
        {
            double cars = ArmsCars.TryGetValue(cap, out var box) ? box.Value : cap.ArmsStock!.GetValueOrDefault(Catalog.AutomobileId);
            motorRate = motorFull * (double.IsNaN(cars) ? 1.0 : System.Math.Min(1.0, System.Math.Max(0.0, cars / carTarget)));
            double p = ArmsPx(cap, Catalog.CrudeOilId), fuel = motorRate * p * (motorGate = GateOf(Catalog.CrudeOilId, p));
            needCost += scalePeace * fuel; warCost += (scale - scalePeace) * fuel;
        }
        double needShare = needCost > eps ? System.Math.Min(1.0, cap.MilitaryBudgetCeiling / needCost) : 0.0;
        double warShare = warCost > eps ? System.Math.Min(1.0, System.Math.Max(0.0, cap.MilitaryBudgetCeiling - needCost) / warCost) : 0.0;
        // (2449) 届いた燃料で動く車両の割合＝届いた量÷(今の規模×率)（式の写し）
        double motorRun = scale * motorFull > eps ? System.Math.Min(1.0, (scalePeace * needShare + (scale - scalePeace) * warShare) * motorRate * motorGate * RationOf(cap.Markets[Catalog.CrudeOilId]) / (scale * motorFull)) : 1.0;
        return (priceLevel, nb, rate, land, gates, needShare, warShare, motorRun);
    }

    /// <summary>四半期の末（<see cref="Quarter"/> の国ごとの段）：挙げた国の首都の州の行を 1 本書く。</summary>
    static void ArmsFold(MultiNationSim sim, ulong seed, World w, int q, bool picked)
    {
        if (!Tg.Arms) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (!picked || !Wants("armsfill_s") || w.Regions.Count == 0 || w.WarmupFrozen || w.SelfPower is not { } sp) return;
        var cap = w.Regions[0]; var c = w.Coef;
        if (cap.ArmsStock is null) return;   // 武器庫が一度も開いていない＝軍需の段が走っていない（書かない行を 0 と数えない）
        var sk = ArmsSinks.GetValue(sim, _ => new ArmsSink());
        sk.W ??= Open("armsfill", seed);
        if (!sk.Header) { sk.W.WriteLine(ArmsHeaderText); sk.Header = true; }
        string I(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        const double eps = 1e-9;
        int ng = cap.Markets.Length;
        double scale = cap.MilitaryScale, scalePeace = cap.MilitaryScalePeace;
        var (priceLevel, nb, rate, land, gates, needShare, warShare, motorRun) = ArmsPlanOf(w, cap);

        var row = new List<string> { "q" + I(q), F(w.Year), NameOf(w) };
        double wantTot = 0, fillTot = 0, otherWant = 0, otherFill = 0;
        for (int b = 0; b < nb; b++)
        {
            if (!land[b]) continue;
            int gid = c.MilitaryGoods[b];
            var mk = cap.Markets[gid];
            double want = scale * rate[b];
            double wantPeace = scalePeace * rate[b];   // (2284) 必要×寄与は平時の行だけ＝戦時（MilitaryScale が平時と違う）の行の FillContribShare・fillContribQtyTotal・wantQtyTotal は平時の必要で数える（WantQty だけ戦時）。(2275) B5 充足の分母と寄与の和はエンジン（EconomyStep の EquipFill）と同じ平時の必要。(2347) OrderQty はエンジンの発注（消耗品は平時の必要まで）・AffordShare は発注÷(WantQty×値段の門)＝財ごとの数
            double wear = b < c.MilitaryWearRatesPerMonth.Length ? c.MilitaryWearRatesPerMonth[b] : 1.0;
            double target = scalePeace * rate[b] / System.Math.Max(1e-6, wear);
            bool durable = wear < 1.0;
            double held = cap.ArmsStock.TryGetValue(gid, out double hv) ? hv : double.NaN;
            double rp = gid < Catalog.RefPrices.Length ? Catalog.RefPrices[gid] * priceLevel : 0.0, gate = gates[b];
            double plan = wantPeace * needShare + (durable ? (scale - scalePeace) * rate[b] * warShare : 0.0);
            double afford = want > eps ? plan / want : needShare;
            double order = plan * gate, ration = RationOf(mk), got = order * ration;
            double contrib = durable ? wantPeace * (target > eps ? System.Math.Min(1.0, System.Math.Max(0.0, held / target)) : 1.0) : System.Math.Min(wantPeace, got);   // (2323) 消耗品もエンジンと同じく必要の量まで（GotQty は買えた量のまま）
            if (gid == Catalog.AutomobileId) contrib = System.Math.Min(contrib, wantPeace * motorRun);   // (2449) 自動車は届いた燃料の分だけ
            wantTot += wantPeace; fillTot += contrib;
            int ni = System.Array.FindIndex(ArmsNamed, n => n.Id == gid);
            if (ni < 0) { otherWant += wantPeace; otherFill += contrib; continue; }
            double outAll = 0, stockOther = 0;
            foreach (var rg in w.Regions)
            {
                if (gid >= rg.Markets.Length) continue;
                outAll += rg.Markets[gid].LastProduced;
                if (!ReferenceEquals(rg, cap)) stockOther += rg.Markets[gid].Stock;
            }
            row.AddRange([F(rate[b]), F(want), F(held), F(target), F(order), F(afford), F(gate), F(ration), F(got),
                F(rp > eps ? ArmsPx(cap, gid) / rp : double.NaN), F(mk.Stock), F(outAll), F(stockOther), F(wantPeace > 0 ? contrib / wantPeace : double.NaN)]);
        }
        // 四つの財のどれかが陸の段に無い盤面（小シナリオ）は行を出さない（列の数がずれた行を書かない）
        if (row.Count != 3 + ArmsNamed.Length * ArmsGoodCols.Length) return;

        // 国ごと：戦力の合成の各項（Diplomacy.SyncPowers の式の写し）
        double cohesion = w.EthnicEnabled ? 1 + c.UnityMilitaryQuality * (w.EthnicUnity - 0.5) : 1.0;
        double qualityMul = 1 + c.MilitaryQualityBonus * w.Region.MilitaryQualityFill + c.MilitaryTier3Bonus * w.Region.MilitaryTier3Fill;
        row.AddRange([F(cap.MilitaryBudget), F(cap.MilitaryBudgetCeiling), F(PowerShares.SoldierWelfare(w)), F(sp.NavalShare.Value), F(sp.ArmySkillMul), F(w.ArmySkill),
            F(qualityMul), F(cohesion), F(sp.Military), F(sp.LandPower),
            F(otherWant), F(otherFill), F(cap.MilitaryEquipFill), F(w.SoldierSizeK()), F(w.MilitaryReadiness), F(wantTot), F(fillTot)]);
        sk.W.WriteLine(string.Join('\t', row));
    }

    /// <summary>試合の終わり（<see cref="Close"/>）：書き出しを閉じる。</summary>
    static void ArmsClose(MultiNationSim sim)
    {
        if (!Tg.Arms) return;   // (1256) 書く表がどれも選ばれていなければ積算ごと飛ぶ
        if (ArmsSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
