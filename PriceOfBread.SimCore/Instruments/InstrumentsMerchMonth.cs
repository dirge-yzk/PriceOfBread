using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 計器 merchm_s・craftm_s（測りの枝 probe/merch-month だけ・本番の枝には入れない）：商人と職人の先月の手取りが、何の足し引きで出たかを、州×月の 1 行に並べる。設計 root1228_learnentry.md §15。
// 力学の値を書かない・乱数を引かない。荷の仕入れ値は計器が財ごとに持つ（本体には無い）。仕入れ値の帳は助走の始めから付け、行は助走の後だけ書く。
// 1 か月の窓＝州の月の経済の頭（稼ぎの欄を 0 に戻した所）から、次の月の頭（先月の稼ぎへ写した所）まで。中の順：傷み→自州の売り→造幣と国内の買い上げ→清算の頭の返し（1 つ前の清算で着いた荷の代金）→輸出と新しい荷。
// 手取り＝流通の取り分＋荷の売り上げ＋…−返した代金。行の resid は、手取り（本体の欄）から、別々の場所で拾った部分の和を引いた残り＝計器が見落とした書き手が在れば 0 でなくなる。
public static partial class Instruments
{
    internal enum MmTag { Other, Commission, ExportPay, Freight, Mint, RailFreight, Purchase }
    static readonly string[] MmHead0 = ["quarter", "year", "month", "nation", "region", "tier"];
    static readonly string[] MmCols = ["merchK", "readK", "savHead", "debtHead", "priceLevel",
        "net", "margin", "cutLot", "cutWindfall", "runOther", "otherInc", "comm", "exportPay", "freight", "mint", "purchase", "railFreight", "back", "resid", "marginCalc",
        "costB", "cargoPrev", "refB", "refCargoPrev", "valB", "valBNow", "spoilCost", "soldCost", "soldAtP0", "soldAtNow", "soldRef", "aftCost", "exportCost", "otherCost", "reserveCost", "cargoNew", "refCargoNew", "billNew", "costEnd", "valEnd", "ledgerGap", "unknownRef",
        "rows", "restThin", "restThinHeld", "restFail", "restIdle", "budget0", "deals", "handsEng", "handsTea", "handsBur", "handsDoc", "planK", "moved", "topLoss", "topCargoPrev"];
    static readonly string[] MmTail = ["topLossGood", "topCargoPrevGood"];   // 値下がりの額が一番大きい財・1 つ前の清算で代金が一番大きい財（無ければ -）
    static readonly string[] CmCols = ["craftK", "readK", "savHead", "debtHead", "priceLevel",
        "net", "wageHome", "runOther", "otherInc", "wageExport", "back", "resid", "salesHome", "salesExport", "inputs", "rentPaid", "madeValue", "stockChange",
        "handsEng", "handsTea", "handsBur", "handsDoc", "planK", "moved"];
    enum Mc { MerchK, ReadK, SavHead, DebtHead, PriceLevel, Net, Margin, CutLot, CutWindfall, RunOther, OtherInc, Comm, ExportPay, Freight, Mint, Purchase, RailFreight, Back, Resid, MarginCalc,
        CostB, CargoPrev, RefB, RefCargoPrev, ValB, ValBNow, SpoilCost, SoldCost, SoldAtP0, SoldAtNow, SoldRef, AftCost, ExportCost, OtherCost, ReserveCost, CargoNew, RefCargoNew, BillNew, CostEnd, ValEnd, LedgerGap, UnknownRef,
        Rows, RestThin, RestThinHeld, RestFail, RestIdle, Budget0, Deals, HandsEng, HandsTea, HandsBur, HandsDoc, PlanK, Moved, TopLoss, TopCargoPrev, N }
    enum Cc { CraftK, ReadK, SavHead, DebtHead, PriceLevel, Net, WageHome, RunOther, OtherInc, WageExport, Back, Resid, SalesHome, SalesExport, Inputs, RentPaid, MadeValue, StockChange, HandsEng, HandsTea, HandsBur, HandsDoc, PlanK, Moved, N }

    /// <summary>1 州の 1 か月（商人 M・職人 C）。</summary>
    sealed class MmRow { public int Q, Year, Month; public string Nation = "", Tier = ""; public bool HasM, HasC; public int LossG = -1, CargoG = -1; public readonly double[] M = new double[(int)Mc.N], C = new double[(int)Cc.N]; }

    /// <summary>1 州の帳：財ごとの商人の荷の 1 個の仕入れ値・最後に見た量・最後の清算の後の値段・作り手の在庫の量。</summary>
    sealed class MmAcc
    {
        public double[] Unit = [], Seen = [], P0 = [], Maker = [], CargoOf = [];
        public MmRow? Cur, Last; public bool InRun;
        public double Cost, Val, Ref, Cargo, RefCargo;   // 最後の清算の後：荷の仕入れ値の和・その時の値段の和・量（基準の値段で足した量）・その清算で着いた荷の代金と量
        public double CostStart, Reserve;
        public readonly List<MmRow> Done = [];
        public void Fit(int n) { if (Unit.Length < n) { System.Array.Resize(ref Unit, n); System.Array.Resize(ref Seen, n); System.Array.Resize(ref P0, n); System.Array.Resize(ref Maker, n); System.Array.Resize(ref CargoOf, n); } }
    }
    sealed class MmRole { public MmAcc A = null!; public bool Craft; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, MmAcc> MmAccs = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Pop, MmRole> MmRoles = new();
    sealed class MmSink { public System.IO.StreamWriter? M, C; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, MmSink> MmSinks = new();
    [System.ThreadStatic] static MmTag _mmTag;
    static bool MmOn => Wants("merchm_s") || Wants("craftm_s");
    static double MmRef(int g) => g < Catalog.RefPrices.Length ? Catalog.RefPrices[g] : 0;
    static MmAcc? Mm(Region? r) => r is not null && MmAccs.TryGetValue(r, out var a) ? a : null;

    /// <summary>この後の稼ぎへの払いの名札（呼び手が置き、払いの後に Other へ戻す）。</summary>
    internal static void MmTagIfOn(MmTag t) { if (On) _mmTag = t; }

    /// <summary>在庫のうち商人の荷の量の動きを、仕入れ値で数えて返す（減りは負）。</summary>
    static double MmMove(MmAcc a, int g, double now)
    {
        double d = now - a.Seen[g]; a.Seen[g] = now;
        return d * a.Unit[g];
    }

    /// <summary>月の頭（先月の稼ぎを写し、今月の欄を 0 に戻した直後）：先月の行を手取りで閉じ、今月の行を開く。</summary>
    internal static void MmHead(World w, Region r)
    {
        if (!MmOn) return;
        var a = MmAccs.GetValue(r, _ => new MmAcc()); a.Fit(r.Markets.Length);
        Pop? m = r.MerchantPop, c = r.ArtisanPopIndex >= 0 ? r.Pops[r.ArtisanPopIndex] : null;
        Bind(m, false); Bind(c, true);
        a.Last = null;
        if (a.Cur is { } old)
        {
            var o = old.M; var k = old.C;
            if (old.HasM && m is not null)
            {
                o[(int)Mc.Net] = m.LastEarnedPerMonth.Value;
                o[(int)Mc.Resid] = o[(int)Mc.Net] - (o[(int)Mc.Margin] + o[(int)Mc.CutLot] + o[(int)Mc.CutWindfall] + o[(int)Mc.RunOther] + o[(int)Mc.OtherInc] + o[(int)Mc.Comm] + o[(int)Mc.ExportPay] + o[(int)Mc.Freight] + o[(int)Mc.Mint] + o[(int)Mc.Purchase] + o[(int)Mc.RailFreight] - o[(int)Mc.Back]);
            }
            if (old.HasC && c is not null)
            {
                k[(int)Cc.Net] = c.LastEarnedPerMonth.Value;
                k[(int)Cc.Resid] = k[(int)Cc.Net] - (k[(int)Cc.WageHome] + k[(int)Cc.RunOther] + k[(int)Cc.OtherInc] + k[(int)Cc.WageExport] - k[(int)Cc.Back]);
            }
            if (old.Q >= 0) { a.Done.Add(old); a.Last = old; }
        }
        // 清算の後から月の頭まで（日ごとの段）に動いた商人の荷。普通は 0
        double other = 0; for (int g = 0; g < r.Markets.Length; g++) if (a.Seen[g] != 0 || r.Markets[g].MerchantShare.Value > 0) other += MmMove(a, g, r.Markets[g].MerchantShare.Value * r.Markets[g].Stock);
        var row = a.Cur = new MmRow { Q = w.WarmupFrozen ? -1 : (w.Year - 1783) * 4 + w.Quarter - 1, Year = w.Year, Month = Calendar.MonthIndexOfTick(System.Math.Max(0, w.Tick - 1)) % 3 + 1, Nation = NameOf(w), Tier = r.Tier.ToString() };
        a.InRun = true; a.CostStart = a.Cost; a.Reserve = 0;
        for (int g = 0; g < r.Markets.Length; g++) if (a.CargoOf[g] > row.M[(int)Mc.TopCargoPrev]) { row.M[(int)Mc.TopCargoPrev] = a.CargoOf[g]; row.CargoG = g; }
        if (m is not null && EmptyPopEstate.Lives(m))
        {
            row.HasM = true; var v = row.M;
            v[(int)Mc.MerchK] = m.Size; v[(int)Mc.ReadK] = m.Size * PoliticalQuantities.Clamp01(m.Literacy); v[(int)Mc.SavHead] = m.Savings.Value; v[(int)Mc.DebtHead] = m.Debt.Value; v[(int)Mc.PriceLevel] = r.PriceLevel;
        }
        row.M[(int)Mc.CostB] = a.Cost; row.M[(int)Mc.CargoPrev] = a.Cargo; row.M[(int)Mc.RefB] = a.Ref; row.M[(int)Mc.RefCargoPrev] = a.RefCargo; row.M[(int)Mc.ValB] = a.Val; row.M[(int)Mc.OtherCost] = -other;
        if (c is not null && EmptyPopEstate.Lives(c))
        {
            row.HasC = true; var v = row.C;
            v[(int)Cc.CraftK] = c.Size; v[(int)Cc.ReadK] = c.Size * PoliticalQuantities.Clamp01(c.Literacy); v[(int)Cc.SavHead] = c.Savings.Value; v[(int)Cc.DebtHead] = c.Debt.Value; v[(int)Cc.PriceLevel] = r.PriceLevel;
        }
        void Bind(Pop? p, bool craft) { if (p is not null && !(MmRoles.TryGetValue(p, out var x) && ReferenceEquals(x.A, a))) MmRoles.AddOrUpdate(p, new MmRole { A = a, Craft = craft }); }
    }

    /// <summary>専門職 k へ手を挙げた人数と、移る予定の人数（閉じた先月の行へ＝その手取りを読んだ結果）。</summary>
    internal static void MmHands(Region r, int s, int k, double hands, double plan)
    {
        if (s == 0 || Mm(r)?.Last is not { } o) return;
        if (s == 2) { o.M[(int)Mc.HandsEng + k] = hands; o.M[(int)Mc.PlanK] += plan; } else { o.C[(int)Cc.HandsEng + k] = hands; o.C[(int)Cc.PlanK] += plan; }
    }

    /// <summary>国内の売り上げの分けの輪の、財ごとの頭（作った量を混ぜた直後）：傷みと、自州で出た商人の荷。財 0 では、ここまでに入った流通の取り分も控える。</summary>
    internal static void MmSettle(Region r, int g, Market m)
    {
        if (Mm(r) is not { Cur: { } row } a) return;
        var v = row.M;
        if (g == 0) { if (r.MerchantPop is { } p) v[(int)Mc.Margin] = p.EarnedPerMonth.Value; }
        if (m.PopBought is { } b && r.GoodOf(g) is { } gd && gd.Tier != GoodTier.Service) { double q = 0; foreach (double x in b) q += x; v[(int)Mc.MarginCalc] += q * m.Price; }
        double share = m.MerchantShare.Value;
        if (!(share > 0) && a.Seen[g] == 0) return;
        double pre = share * (m.PrevStock + m.LastProduced), post = share * m.Stock, sold = pre - post, p0 = a.P0[g] > 0 ? a.P0[g] : m.Price;
        v[(int)Mc.ValBNow] += a.Seen[g] * m.Price;
        v[(int)Mc.SpoilCost] -= MmMove(a, g, pre);
        v[(int)Mc.SoldCost] -= MmMove(a, g, post); v[(int)Mc.SoldAtP0] += sold * p0; v[(int)Mc.SoldAtNow] += sold * m.Price; if (sold * (p0 - m.Price) > v[(int)Mc.TopLoss]) { v[(int)Mc.TopLoss] = sold * (p0 - m.Price); row.LossG = g; } v[(int)Mc.SoldRef] += sold * MmRef(g);
    }

    /// <summary>国内の売り上げのうち商人へ渡った額。<paramref name="left"/>＝作り手に残った額。荷の割合を超えて渡った分（作り手の居ない財・誰も作らなかった財）は別に数える。</summary>
    internal static void MmCut(Region r, Market m, double cut, double left)
    {
        if (Mm(r)?.Cur is not { } row) return;
        double lot = (cut + left) * m.MerchantShare.Value; if (lot > cut) lot = cut;
        row.M[(int)Mc.CutLot] += lot; row.M[(int)Mc.CutWindfall] += cut - lot;
    }

    /// <summary>作り手 1 つの月の締め（職人が作る作り手だけ）。</summary>
    internal static void MmCraft(Region r, Producer s, double sales, double inputs, double wages)
    {
        if (s.LaborPopIndex != r.ArtisanPopIndex || Mm(r)?.Cur is not { } row) return;
        var v = row.C; v[(int)Cc.SalesHome] += sales; v[(int)Cc.Inputs] += inputs; v[(int)Cc.WageHome] += wages; v[(int)Cc.RentPaid] += sales - inputs - wages; v[(int)Cc.MadeValue] += s.MadeOutput * r.Markets[s.GoodId].Price;
    }

    /// <summary>州の外（輸出・造幣・国内の買い上げ）の代金のうち、職人が作る作り手の分。</summary>
    internal static void MmCraftSale(Region r, Producer s, double amt, double wages)
    {
        if (s.LaborPopIndex != r.ArtisanPopIndex || Mm(r)?.Cur is not { } row) return;
        row.C[(int)Cc.SalesExport] += amt; row.C[(int)Cc.RentPaid] += amt - wages;
    }

    /// <summary>州の月の経済の終わり：名の付いていない入り（地代・空の層の稼ぎの引き継ぎなど）＝稼ぎの欄−拾った部分。</summary>
    internal static void MmRunEnd(Region r)
    {
        if (Mm(r) is not { Cur: { } row } a) return;
        a.InRun = false;
        if (r.MerchantPop is { } m) { var v = row.M; v[(int)Mc.RunOther] = m.EarnedPerMonth.Value - v[(int)Mc.Margin] - v[(int)Mc.CutLot] - v[(int)Mc.CutWindfall]; }
        if (r.ArtisanPopIndex >= 0) row.C[(int)Cc.RunOther] = r.Pops[r.ArtisanPopIndex].EarnedPerMonth.Value - row.C[(int)Cc.WageHome];
    }

    /// <summary>貯蓄の書き手の 1 本（Sav）から：州の月の経済の外で、稼ぎの欄にも入る払いを名札ごとに。通貨の置き直しと州の移し替えの月は印を付ける。</summary>
    static void MmSav(Pop p, SavKind kind, double delta)
    {
        if (kind is not (SavKind.GiveIncome or SavKind.Rebase or SavKind.RegionIn or SavKind.RegionOut) || !MmRoles.TryGetValue(p, out var x) || x.A.Cur is not { } row) return;
        if (kind != SavKind.GiveIncome) { row.M[(int)Mc.Moved] = row.C[(int)Cc.Moved] = 1; return; }
        if (x.A.InRun) return;   // 月の経済の中の入りは、欄の差で拾う
        if (x.Craft) { row.C[_mmTag is MmTag.ExportPay or MmTag.Mint or MmTag.Purchase ? (int)Cc.WageExport : (int)Cc.OtherInc] += delta; return; }
        row.M[_mmTag switch { MmTag.Commission => (int)Mc.Comm, MmTag.ExportPay => (int)Mc.ExportPay, MmTag.Freight => (int)Mc.Freight, MmTag.Mint => (int)Mc.Mint, MmTag.RailFreight => (int)Mc.RailFreight, MmTag.Purchase => (int)Mc.Purchase, _ => (int)Mc.OtherInc }] += delta;
    }

    /// <summary>州の持ち主が替わり通貨の刻みが変わった（層ごとに呼ばれる・商人の時だけ 1 度）：仕入れ値の帳を同じ率で直す。</summary>
    internal static void MmRebase(Pop p, double k)
    {
        if (!MmRoles.TryGetValue(p, out var x) || x.Craft) return;
        var a = x.A; for (int g = 0; g < a.Unit.Length; g++) { a.Unit[g] *= k; a.P0[g] *= k; }
        a.Cost *= k; a.Val *= k; a.Cargo *= k; a.CostStart *= k; a.Reserve *= k;
    }

    /// <summary>清算の頭：返した荷の代金。</summary>
    internal static void MmBack(Pop p, double back)
    {
        if (!MmRoles.TryGetValue(p, out var x) || x.A.Cur is not { } row) return;
        if (x.Craft) row.C[(int)Cc.Back] += back; else row.M[(int)Mc.Back] += back;
    }

    /// <summary>清算の頭：州の月の経済の後に出た商人の荷（造幣・鉄道の買い上げなど）を締める。</summary>
    internal static void MmClearStart(Region r)
    {
        if (Mm(r) is not { } a) return;
        a.Cargo = a.RefCargo = 0; System.Array.Clear(a.CargoOf); double d = 0;
        for (int g = 0; g < r.Markets.Length; g++) if (a.Seen[g] != 0 || r.Markets[g].MerchantShare.Value > 0) d += MmMove(a, g, r.Markets[g].MerchantShare.Value * r.Markets[g].Stock);
        if (a.Cur is { } row) row.M[(int)Mc.AftCost] -= d;
    }

    /// <summary>清算の 1 つの成約の後：売り手の州から商人の荷の割りが出て（代金は作り手へ行く）、買い手の州へ荷が着く。<paramref name="pay"/>＝関税・運賃・港の料金込みの代金（買い手の通貨）。</summary>
    internal static void MmDeal(Region from, Region to, int g, double q, double pay)
    {
        if (Mm(from) is { } s && (s.Seen[g] != 0 || from.Markets[g].MerchantShare.Value > 0)) { double d = MmMove(s, g, from.Markets[g].MerchantShare.Value * from.Markets[g].Stock); if (s.Cur is { } o) o.M[(int)Mc.ExportCost] -= d; }
        if (Mm(to) is not { } a) return;
        MmArrive(a, to.Markets[g], g, q, pay); a.Cargo += pay; a.CargoOf[g] += pay; a.RefCargo += q * MmRef(g);
        if (a.Cur is { } row) row.M[(int)Mc.Deals]++;
    }

    static void MmArrive(MmAcc a, Market m, int g, double q, double pay)
    {
        double now = m.MerchantShare.Value * m.Stock, before = System.Math.Max(0, now - q);
        a.Unit[g] = now > 0 ? (a.Unit[g] * before + pay) / now : 0; a.Seen[g] = now;
    }

    /// <summary>国の準備の金属を貯蓄から直に払って買った荷（手形にならない）。</summary>
    internal static void MmReserveIfOn(Region r, int g, double q, double pay)
    {
        if (!On || Mm(r) is not { } a) return;
        double d = MmMove(a, g, System.Math.Max(0, r.Markets[g].MerchantShare.Value * r.Markets[g].Stock - q)); if (a.Cur is { } c) c.M[(int)Mc.AftCost] -= d;
        MmArrive(a, r.Markets[g], g, q, pay); a.Reserve += pay; if (a.Cur is { } row) row.M[(int)Mc.ReserveCost] += pay;
    }

    /// <summary>清算の行（州×財）の行き先：0＝全部の行・1＝前の清算で輸入が無く不足も無いので休ませた・2＝値段が前に外れた時から上がっていない・3＝四半期の順番待ち・4＝手形の枠が 0。</summary>
    internal static void MmRestIfOn(Region r, Market m, int kind)
    {
        if (!On || Mm(r)?.Cur is not { } row) return;
        var v = row.M; v[(int)(kind switch { 0 => Mc.Rows, 1 => Mc.RestThin, 2 => Mc.RestFail, 3 => Mc.RestIdle, _ => Mc.Budget0 })]++;
        if (kind == 1 && m.MerchantShare.Value * m.Stock > 1e-9) v[(int)Mc.RestThinHeld]++;
    }

    /// <summary>その清算で切った手形の額。</summary>
    internal static void MmBillNew(Region r, double due) { if (Mm(r)?.Cur is { } row) row.M[(int)Mc.BillNew] += due; }

    /// <summary>清算の終わり：残った荷の仕入れ値と今の値打ちを控え、帳のずれ（前の残り＋着いた荷−出た荷−傷み と、財ごとに数え直した和の差）を書く。</summary>
    internal static void MmClearEndIfOn(IReadOnlyList<Simulation> nations)
    {
        if (!On || !MmOn) return;
        foreach (var n in nations)
            foreach (var r in n.World.Regions)
            {
                if (Mm(r) is not { } a) continue;
                double cost = 0, val = 0, rf = 0, unknown = 0;
                var makers = a.Cur is { HasC: true } ? new Dictionary<int, (double Craft, double All)>() : null;
                if (makers is not null) foreach (var s in r.Producers) { bool c = s.LaborPopIndex == r.ArtisanPopIndex; if (!makers.TryGetValue(s.GoodId, out var x)) x = default; makers[s.GoodId] = (x.Craft + (c ? s.MadeOutput : 0), x.All + s.MadeOutput); }
                for (int g = 0; g < r.Markets.Length; g++)
                {
                    var m = r.Markets[g]; double share = m.MerchantShare.Value, q = a.Seen[g], maker = (1 - share) * m.Stock;
                    if (q != 0 || share > 0) { if (q > 0 && !(a.Unit[g] > 0)) unknown += q * MmRef(g); cost += a.Unit[g] * q; val += m.Price * q; rf += MmRef(g) * q; }
                    a.P0[g] = m.Price;
                    if (makers is not null && makers.TryGetValue(g, out var x) && x.All > 0 && x.Craft > 0) a.Cur!.C[(int)Cc.StockChange] += x.Craft / x.All * (maker - a.Maker[g]) * m.Price;
                    a.Maker[g] = maker;
                }
                if (a.Cur is { } row)
                {
                    var v = row.M; v[(int)Mc.CargoNew] = a.Cargo; v[(int)Mc.RefCargoNew] = a.RefCargo; v[(int)Mc.CostEnd] = cost; v[(int)Mc.ValEnd] = val; v[(int)Mc.UnknownRef] = unknown;
                    v[(int)Mc.LedgerGap] = cost - (a.CostStart + a.Cargo + a.Reserve - v[(int)Mc.SpoilCost] - v[(int)Mc.SoldCost] - v[(int)Mc.AftCost] - v[(int)Mc.ExportCost] - v[(int)Mc.OtherCost]);
                    v[(int)Mc.MarginCalc] *= n.World.Coef.MerchantMargin;
                }
                a.Cost = cost; a.Val = val; a.Ref = rf;
            }
    }

    internal static string MerchmHeaderText { get; } = string.Join('\t', [.. MmHead0, .. MmCols, .. MmTail]);
    internal static string CraftmHeaderText { get; } = string.Join('\t', [.. MmHead0, .. CmCols]);

    static void MmTable(MultiNationSim sim, ulong seed)
    {
        if (!MmOn || sim.Nations.Count == 0 || sim.Nations[0].World.WarmupFrozen) return;
        var sk = MmSinks.GetValue(sim, _ => new MmSink());
        if (sk.M is null) { sk.M = Open("merchm", seed); sk.M.WriteLine(MerchmHeaderText); sk.C = Open("craftm", seed); sk.C.WriteLine(CraftmHeaderText); }
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                if (Mm(r) is not { } a) continue;
                foreach (var o in a.Done)
                {
                    string head = $"{o.Q}\t{o.Year}\t{o.Month}\t{o.Nation}\t{r.Name}\t{o.Tier}";
                    if (o.HasM) sk.M.WriteLine(head + Text(o.M) + "\t" + Name(o.LossG) + "\t" + Name(o.CargoG)); if (o.HasC) sk.C!.WriteLine(head + Text(o.C));
                }
                a.Done.Clear();
            }
        static string Name(int g) => g < 0 ? "-" : Catalog.Goods[g].Name;
        static string Text(double[] v) { var sb = new System.Text.StringBuilder(); foreach (double x in v) sb.Append('\t').Append(F(x)); return sb.ToString(); }
    }

    static void MmClose(MultiNationSim sim) { if (MmSinks.TryGetValue(sim, out var sk)) { sk.M?.Dispose(); sk.C?.Dispose(); sk.M = sk.C = null; } }
}
