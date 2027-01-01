namespace PriceOfBread.SimCore;

// (1650) c195vc 計器 equipden_s：戦時の国の装備の充足を、同じ盤面で旧の分母（戦時の必要＝MilitaryScale）と新の分母（平時の必要＝MilitaryScalePeace）の両方で数える（読むだけ）。
// 事前登録 measurements/m1650_20261206_prereg_vc.txt [6]。行＝首都州の MilitaryWarMultLast＞1 の国×四半期（全ての国）。
// 耐久品の持ち分は計器が武器庫と目標から自分で数える。消耗品の got は月の決済の局所の値で状態に残らない＝エンジンの充足と今の旗の規則から引き出す
// （充足が 1 で止まった行は引き出しが下へずれる＝fillClampedFlag 1）。四半期の末の断面＝月の中で軍の規模が変わる四半期は月の値とずれる。
// (2328) 列 consumedGotQty・equipFillOldShare・readinessOldShare の意味：消耗品（弾薬・馬）の納入は〈その財の必要の量まで〉の寄与で数える（(2323) の c363af）。
//   必要を超えた余りは数えない＝(2323) から後の生の値は m2321 までの生と直に比べない（古い生は余りが銃や大砲の不足を埋めて見せていた）。見出しの字と計算の行は触らない。
public static partial class Instruments
{
    sealed class EquipDenSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, EquipDenSink> EquipDenSinks = new();

    internal const string EquipDenHeaderText = "quarter\tyear\tnation\twarMultRatio\tsoldierK\twantOldQty\twantPeaceQty\tdurableHeldOldQty\tdurableHeldPeaceQty\tconsumedGotQty"
        + "\tengineEquipFillShare\tequipFillOldShare\tequipFillPeaceShare\tfillClampedFlag\tsoldierWelfareShare\treadinessShare\treadinessOldShare\treadinessPeaceShare\tpeaceNeedFlag";

    static void EquipDenFold(MultiNationSim sim, ulong seed, World w, int q)
    {
        if (!Wants("equipden_s")) return;
        string? row = EquipDenRow(w, q);
        if (row is null) return;
        var sk = EquipDenSinks.GetValue(sim, _ => new EquipDenSink());
        sk.W ??= Open("equipden", seed);
        if (!sk.Header) { sk.W.WriteLine(EquipDenHeaderText); sk.Header = true; }
        sk.W.WriteLine(row);
    }

    static void EquipDenClose(MultiNationSim sim)
    {
        if (EquipDenSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }

    /// <summary>1 行（戦時の調達でない・武器庫が開いていない・助走中は null）。quarter は引数 q をそのまま書く（他の表の選びに依らない）。</summary>
    internal static string? EquipDenRow(World w, int q)
    {
        if (w.Regions.Count == 0 || w.WarmupFrozen) return null;
        var cap = w.Regions[0]; var c = w.Coef;
        if (cap.ArmsStock is null || !(cap.MilitaryWarMultLast > 1.0)) return null;
        const double eps = 1e-12;
        int ng = cap.Markets.Length;
        double wantOld = 0, wantPeace = 0, durOld = 0, durPeace = 0;
        double motorRun = ArmsPlanOf(w, cap).MotorRun;   // (2453) 自動車は、武器庫の車両と届いた燃料の少ない方だけが働く（本体の (2449) と同じ・armsfill_s と同じ式の写し）
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
        {
            int gid = c.MilitaryGoods[b];
            if (gid < 0 || gid >= ng || System.Array.IndexOf(c.FleetGoodIds, gid) >= 0) continue;   // 艦は陸の装備の段に入らない
            double rate = b < c.MilitaryRates.Length ? c.MilitaryRates[b] * Discovery.GoodGate(cap, gid) : 0.0;
            double wo = cap.MilitaryScale * rate, wp = cap.MilitaryScalePeace * rate;
            wantOld += wo; wantPeace += wp;
            double wear = b < c.MilitaryWearRatesPerMonth.Length ? c.MilitaryWearRatesPerMonth[b] : 1.0;
            if (!(wear < 1.0)) continue;   // 消耗品＝下で got から
            double target = cap.MilitaryScalePeace * rate / System.Math.Max(1e-6, wear);
            double held = cap.ArmsStock.TryGetValue(gid, out double hv) ? hv : 0.0;
            double share = target > eps ? System.Math.Min(1.0, System.Math.Max(0.0, held / target)) : 1.0;
            if (gid == Catalog.AutomobileId) share = System.Math.Min(share, motorRun);
            durOld += wo * share; durPeace += wp * share;
        }
        double fill = cap.MilitaryEquipFill;
        double got = fill * wantPeace - durPeace;
        static double Fill(double want, double sum) => want > eps ? System.Math.Min(1.0, System.Math.Max(0.0, sum / want)) : 1.0;
        double fOld = Fill(wantOld, durOld + got), fPeace = Fill(wantPeace, durPeace + got);
        double welfare = PowerShares.SoldierWelfare(w);
        string I(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return string.Join('\t', new string[] { "q" + I(q), F(w.Year), NameOf(w), F(cap.MilitaryWarMultLast), F(w.SoldierSizeK()), F(wantOld), F(wantPeace), F(durOld), F(durPeace), F(got),
            F(fill), F(fOld), F(fPeace), fill >= 1.0 ? "1" : "0", F(welfare), F(w.MilitaryReadiness), F(welfare * fOld), F(welfare * fPeace), "1" });
    }
}
