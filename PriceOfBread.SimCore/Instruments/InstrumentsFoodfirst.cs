namespace PriceOfBread.SimCore;

// (2313) 食の代金と再開の注文の順の計器（f2_s の右端の列・国×四半期・読むだけ・助走の月は数えない）。
//   注文の前の層ごとの予算と注文の額は、エンジンがその場で書き換えるので、計器の側に控える。食の代金はエンジンの値（StapleBill の M×単価）を受け取る。
//   ordWant／ordHeld／ordPaid＝在地の持ち主の注文の、頼みたい額／予算から取った額／実際に払った額（不在地主の分は absrent_s）。ordFoodCut＝食の代金を残さなければ取れた額−取った額（食べられた額ではない＝州の主食が必要に足りない月は、棚に無い分の代金も残す）。
//   ordHeldShort＝注文の前は予算が食の代金以上だった層の、食の頭で代金に足りない額（額で数える＝丸めの許容が要らない）。unmetOrdHeld＝その層の食べ足りない量（量は層の全部が入るので、丸めの分だけ許す）。
//   unmetBillMet＝食の頭で代金に届いた層の食べ足りない量（Stock＝うち締めの後の州に主食が残った分）。headAskShort＝その層が 1 回目に頼んだ量の、市場の必要に足りない分（食の混ざりの解き方の残り）。
//   inputZero＝作る気が在り、届いた投入の比が 0 の作り手×月（NoOrd＝うち、その月の再開の注文が 0）。restart＝その比が 0 から正へ戻った作り手×月（NoOrd＝うち注文なし）。
public static partial class Instruments
{
    internal const string FoodFirstHeaderText = "\tordWantMoney\tordHeldMoney\tordPaidMoney\tordFoodCutMoney\tfoodBillMoney\tordHeldShortMoney\tunmetOrdHeldQty\tunmetBillMetQty\tunmetBillMetStockQty\theadAskShortQty"
        + "\tunmetFarmerQty\tunmetWorkerQty\tunmetServantQty\tinputZeroN\tinputZeroNoOrdN\trestartN\trestartNoOrdN";
    internal enum Ff { OrdWant, OrdHeld, OrdPaid, OrdFoodCut, FoodBill, OrdHeldShort, UnmetOrdHeld, UnmetBillMet, UnmetBillMetStock, HeadAskShort, UnmetFarmer, UnmetWorker, UnmetServant, InputZeroN, InputZeroNoOrdN, RestartN, RestartNoOrdN, Count }
    const double FfRound = 1e-9;    // 量どうしの比べの丸めの許し（必要に対する比）
    const double FfBudget = 1e-12;  // 代金に届いたかの丸めの許し（注文の前の予算に対する比＝残りは予算から引いて出すので、丸めは代金でなく予算の桁で出る）

    /// <summary>月の中の控え（国ごと・州を 1 つずつ回す間だけ使う）。Bill＝層の食の代金・Before＝注文の前の予算・Want＝注文の額・Short＝食の頭で代金に届かないか。</summary>
    internal sealed class FoodFirstBuf { public Region? Region; public double[] Bill = [], Before = [], Want = []; public bool[] Met = [], Held = []; }

    /// <summary>再開の注文が予算を取る直前：層ごとの食の代金・予算・注文の額を控える。</summary>
    internal static void FoodFirstOrder(World w, Region r, double[] want, double[] needM, double unit)
    {
        if (!Tg.F2 || w.WarmupFrozen) return;
        var b = F2Accs.GetValue(w, _ => new F2Acc()).FfBuf;
        int np = r.Pops.Count;
        if (b.Bill.Length < np) { b.Bill = new double[np]; b.Before = new double[np]; b.Want = new double[np]; b.Met = new bool[np]; b.Held = new bool[np]; }
        for (int i = 0; i < np; i++) { b.Bill[i] = needM[i] * unit; b.Before[i] = System.Math.Max(0, r.Pops[i].RemainingBudget); b.Want[i] = want[i]; b.Met[i] = b.Held[i] = false; }
        b.Region = r;
    }

    /// <summary>食の頭（主食を 1 つも買う前）：取った額（注文×持ち主の充足 fill）と、代金に届いたか。ask＝層×籠の財の 1 回目の量（n 財ずつ）。</summary>
    internal static void FoodFirstHead(World w, Region r, double[] fill, double[] needM, double[] ask, int n)
    {
        if (!Tg.F2 || w.WarmupFrozen || !F2Accs.TryGetValue(w, out var a) || !ReferenceEquals(a.FfBuf.Region, r)) return;
        var b = a.FfBuf; var v = a.Ff;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            double held = b.Want[i] > 0 ? b.Want[i] * fill[i] : 0, now = r.Pops[i].RemainingBudget, bill = b.Bill[i];
            v[(int)Ff.OrdWant] += b.Want[i]; v[(int)Ff.OrdHeld] += held; v[(int)Ff.OrdFoodCut] += System.Math.Min(b.Want[i], b.Before[i]) - held; v[(int)Ff.FoodBill] += bill;
            if (!(bill > 0)) continue;
            b.Met[i] = bill - now <= FfBudget * System.Math.Max(bill, b.Before[i]);
            if (held > 0 && b.Before[i] >= bill)
            {
                v[(int)Ff.OrdHeldShort] += System.Math.Max(0, bill - now);
                b.Held[i] = !b.Met[i];
            }
            if (!b.Met[i]) continue;
            double q = 0; for (int j = 0; j < n; j++) q += ask[i * n + j];
            if (q < needM[i] * (1 - FfRound)) v[(int)Ff.HeadAskShort] += needM[i] - q;
        }
    }

    /// <summary>消費の後（F2Tail の中）：層ごとの食べ足りない量を、取られて足りない・代金に届いたのに足りない・階級へ分ける。left＝締めの後に州に残った主食。</summary>
    static void FoodFirstTail(F2Acc a, Region r, double left)
    {
        var b = a.FfBuf; var v = a.Ff;
        if (!ReferenceEquals(b.Region, r)) return;
        b.Region = null;
        double need = 0; foreach (var p in r.Pops) need += p.FoodNeed;
        for (int i = 0; i < r.Pops.Count; i++)
        {
            var p = r.Pops[i]; double u = p.FoodNeed - p.FoodMet;
            if (!(u > 0)) continue;
            if (b.Held[i]) v[(int)Ff.UnmetOrdHeld] += u;
            if (b.Met[i]) { v[(int)Ff.UnmetBillMet] += u; if (left > FfRound * need) v[(int)Ff.UnmetBillMetStock] += u; }
            if (p.ClassName == "農民") v[(int)Ff.UnmetFarmer] += u; else if (p.ClassName == "工場労働者") v[(int)Ff.UnmetWorker] += u; else if (p.ClassName == "使用人") v[(int)Ff.UnmetServant] += u;
        }
    }

    /// <summary>決済：在地の持ち主が再開の注文に払った額。</summary>
    internal static void FoodFirstPaid(World w, double paid)
    {
        if (Tg.F2 && !w.WarmupFrozen) F2Accs.GetValue(w, _ => new F2Acc()).Ff[(int)Ff.OrdPaid] += paid;
    }

    /// <summary>作る気の在る作り手の、届いた投入の比（先月 was → 今月 now）と、その月の再開の注文の充足 order。</summary>
    internal static void FoodFirstFill(World w, double was, double now, double order)
    {
        if (!Tg.F2 || w.WarmupFrozen) return;
        var v = F2Accs.GetValue(w, _ => new F2Acc()).Ff; bool none = !(order > 0);
        if (!(now > 0)) { v[(int)Ff.InputZeroN] += 1; if (none) v[(int)Ff.InputZeroNoOrdN] += 1; }
        else if (!(was > 0)) { v[(int)Ff.RestartN] += 1; if (none) v[(int)Ff.RestartNoOrdN] += 1; }
    }
}
