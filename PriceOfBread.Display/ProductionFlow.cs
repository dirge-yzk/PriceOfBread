namespace PriceOfBread.SimCore.Display;

/// <summary>生産のページの選択財の欄の部品（試作「財の流れ」2026-12-05 から・材料と用途の表は 12-15 に外した）：工場の定員の棒・一番足りない投入。
/// 盤面は読むだけ（書かない・貯めない）。</summary>
public static class ProductionFlow
{
    /// <summary>選んだ財の投入のうち、配給率の一番低い物（労働も含む＝材料の表は素材だけなので、労働の不足はここでしか名指せない）。
    /// 配給率は州ごとの <c>LastRation</c> を、作り手の能力×投入の係数で重みを付けて均す。投入が無い・作り手が居ない時は Good −1。
    /// 読み手＝生産のページの稼働率の内訳（「投入充足」の行の元）。</summary>
    public static (int Good, double Fill) Bottleneck(World w, int good)
    {
        if (good < 0 || good >= Catalog.Goods.Length) return (-1, double.NaN);
        var acc = new Dictionary<int, (double W, double WF)>();
        foreach (var rg in w.Regions)
            foreach (var p in rg.Producers)
            {
                if (p.GoodId != good || p.Bankrupt) continue;
                foreach (var inp in p.Inputs)
                {
                    if (inp.GoodId < 0 || inp.GoodId >= rg.Markets.Length) continue;
                    double wt = p.Capacity * inp.QtyPerOutput;
                    if (!(wt > 0)) continue;
                    var f = acc.GetValueOrDefault(inp.GoodId);
                    acc[inp.GoodId] = (f.W + wt, f.WF + wt * rg.Markets[inp.GoodId].LastRation.Value);
                }
            }
        int best = -1; double low = double.NaN;
        foreach (var (g, (wsum, wf)) in acc.OrderBy(e => e.Key))
        {
            double fill = wf / wsum;
            if (best < 0 || fill < low) { best = g; low = fill; }
        }
        return (best, low);
    }

    /// <summary>工場の席の内訳（作者の指示 2026-12-06「工場の席(分母)に対する、労働者(赤)・機械(青)・空き(灰色)」）。量は席の単位（千人の頭数と同じ）。
    /// 席＝器に入った工場の Scale（旗 FactorySlots・席を置いた州だけ）・労働者＝注入された人数（席×稼働・FactoryEquipment.InjectedHeads）。
    /// 機械は本体の 2 段目（機械を席へ）が入るまで 0（本体に機械の席の量がまだ無い）。</summary>
    public readonly record struct SeatLine(double Seats, double Workers, double Machines)
    {
        public double Vacant => Seats - Workers - Machines > 0 ? Seats - Workers - Machines : 0;
        public bool Valid => Seats > 0;
    }

    /// <summary>自国の工場の席（<paramref name="good"/>＝財の番号・−1＝全ての財）。集合は本体の州の埋まり（FactoryEquipment.Occupancy）と同じ
    /// ＝Eligible・席が正・倒産していない・門が開いた工場。席を置いていない州（旗 0・置きの前）は数えない。</summary>
    public static SeatLine Seats(World w, int good)
    {
        var by = SeatsByGood(w);
        if (good >= 0) return good < by.Length ? by[good] : default;
        double seats = 0, workers = 0, machines = 0;
        foreach (var l in by) { seats += l.Seats; workers += l.Workers; machines += l.Machines; }
        return new SeatLine(seats, workers, machines);
    }

    /// <summary>財ごとの工場の席（添字＝財の番号）。財の表の「工場の定員」の列と <see cref="Seats"/> が読む 1 本（作者の指示 2026-12-09「工場の席は財ごとに表示」）。</summary>
    public static SeatLine[] SeatsByGood(World w)
    {
        int n = Catalog.Goods.Length;
        var seats = new double[n];
        var workers = new double[n];
        var c = w.Coef;
        foreach (var r in w.Regions)
        {
            if (!FactoryEquipment.SlotsActive(c, r)) continue;
            foreach (var s in r.Producers)
            {
                if (s.GoodId < 0 || s.GoodId >= n || !FactoryEquipment.Eligible(s)) continue;
                double sc = s.Scale;
                if (!(sc > 0) || s.Bankrupt || !(Discovery.Gate(r, s) > 0)) continue;
                seats[s.GoodId] += sc; workers[s.GoodId] += FactoryEquipment.InjectedHeads(s);
            }
        }
        var o = new SeatLine[n];
        for (int g = 0; g < n; g++) o[g] = new SeatLine(seats[g], workers[g], 0);
        return o;
    }

    /// <summary>選択財の欄の棒（作者の指示 2026-12-15「工場のバー（農場や鉱石にも出す）」）。工場の席がある財は <see cref="Seats"/>。
    /// 席の無い財（農場・鉱山などの採取）は、労働を投入に持つ作り手の能力いっぱいの時の人数を定員、今の産出の人数を労働者とする
    /// （人数への換算＝その州のその労働の担い手の層の人数÷その労働の今月の供給＝州別の工場の「従業員」と同じ率）。上の行の全国の棒と財の表の列は工場だけのまま。</summary>
    public static SeatLine SeatsOfSelected(World w, int good)
    {
        var f = Seats(w, good);
        if (f.Valid || good < 0) return f;
        double seats = 0, workers = 0, eps = w.Coef.TargetStockFloor;
        foreach (var rg in w.Regions)
        {
            double perW = HeadsPerLabor(rg, Catalog.LaborId, PopClass.Worker, eps), perF = HeadsPerLabor(rg, Catalog.FarmLaborId, PopClass.Peasant, eps), perA = HeadsPerLabor(rg, Catalog.AdvLaborId, PopClass.Engineer, eps);
            foreach (var p in rg.Producers)
            {
                if (p.GoodId != good || p.Bankrupt) continue;
                foreach (var inp in p.Inputs)
                {
                    double per = inp.GoodId == Catalog.LaborId ? perW : inp.GoodId == Catalog.FarmLaborId ? perF : inp.GoodId == Catalog.AdvLaborId ? perA : 0;
                    if (!(per > 0)) continue;
                    seats += p.Capacity * inp.QtyPerOutput * per;
                    workers += p.MadeOutput * inp.QtyPerOutput * per;   // (2102) c314lb 雇った労働＝作った量×投入の量（使わなかった労働は売り手へ戻る）
                }
            }
        }
        return new SeatLine(seats, workers, 0);
    }

    /// <summary>労働の財の担い手の階級（工場労働＝労働者・農業労働＝農民・高度労働＝技師）。労働の財でなければ −1。</summary>
    public static int LaborClass(int labId) => labId == Catalog.LaborId ? PopClass.Worker : labId == Catalog.FarmLaborId ? PopClass.Peasant : labId == Catalog.AdvLaborId ? PopClass.Engineer : -1;

    /// <summary>労働 1 単位あたりの人数（その州の担い手の層の人数÷その労働の今月の供給）。供給が事実上無い州は 0。</summary>
    private static double HeadsPerLabor(Region rg, int labId, int classId, double eps)
    {
        if (labId < 0 || labId >= rg.Markets.Length) return 0;
        double lp = rg.Markets[labId].LastProduced;
        if (!(lp > eps)) return 0;   // 生産のページの量の足切り（TargetStockFloor）と同じ
        double size = 0;
        foreach (var p in rg.Pops) if (p.ClassId == classId) size += p.Size;
        return size / lp;
    }

    /// <summary>席の棒＝労働者（赤＝手工業の側）・機械（青＝工業化の側）・空き（灰）。満ちれば席いっぱい。</summary>
    public static BarCell SeatBar(SeatLine l) => new([(l.Workers, BarInk.Bad), (l.Machines, BarInk.Good), (l.Vacant, BarInk.Empty)], l.Seats);

    /// <summary>出力先の 1 行（財詳細の「出力」・12-15 に外した加工先の表を作者 2026-12-17「出力側には出力先のリスト（以前使っていたものと同じでよい）」で戻した）。
    /// <paramref name="IsPop"/>＝国民がそのまま買う分（財ではない＝選べない）。<paramref name="Use"/>＝選んだ財を使った量（月）。
    /// <paramref name="Fill"/>＝その出力先が選んだ財を買えた割合（使う量で重み付けた全国の値）。他は出力先の財の表の値。</summary>
    public sealed record UseLine(int Good, string Name, bool IsPop, double Use, double Fill, double Prod, double Util, double InpFill);

    private static GoodLine? LineOf(IReadOnlyList<GoodLine> all, int gid)
    {
        foreach (var l in all) if (l.Good == gid) return l;
        return null;
    }

    /// <summary>選んだ財の出力先。先頭が国民がそのまま買う分、残りは選んだ財を材料に使った自国の作り手の財。
    /// 使った量が量として意味を持たない（在庫目標の下限 TargetStockFloor 未満）行は出さない（作者の指示 2026-12-15「用途のうち 0 のものは非表示」）。並びは使った量の多い順。</summary>
    public static IReadOnlyList<UseLine> Uses(World w, int good, IReadOnlyList<GoodLine> all)
    {
        if (good < 0 || good >= Catalog.Goods.Length) return [];
        double floor = w.Coef.TargetStockFloor;
        var use = new Dictionary<int, (double Q, double QF)>();
        foreach (var rg in w.Regions)
        {
            if (good >= rg.Markets.Length) continue;
            double ration = rg.Markets[good].LastRation.Value;
            foreach (var p in rg.Producers)
            {
                if (p.GoodId == good) continue;
                foreach (var inp in p.Inputs)
                {
                    if (inp.GoodId != good) continue;
                    double q = p.Bankrupt ? 0 : p.MadeOutput * inp.QtyPerOutput;   // (2102) c314lb 下流が使う量＝作った量×投入の量（使わなかった投入は売り手へ戻る）
                    var u = use.GetValueOrDefault(p.GoodId);
                    use[p.GoodId] = (u.Q + q, u.QF + q * ration);
                }
            }
        }
        var list = new List<UseLine>();
        var d0 = Catalog.Goods[good];
        var pop = ProductionDiag.ExplainPopConsumption(w, good);
        if (pop.Total >= floor)
            list.Add(new UseLine(-1, d0.Tier == GoodTier.Staple ? "食料" : ProductionTables.TierName(d0.Tier), true, pop.Total, double.NaN, double.NaN, double.NaN, double.NaN));
        var kept = new List<(int G, double Q, double QF)>();
        foreach (var (g0, (q0, qf0)) in use) if (q0 >= floor) kept.Add((g0, q0, qf0));
        foreach (var (g, q, qf) in kept.OrderByDescending(e => e.Q).ThenBy(e => e.G))
        {
            var dl = LineOf(all, g);
            list.Add(new UseLine(g, Catalog.Goods[g].Name, false, q, qf / q,
                dl?.Prod ?? double.NaN, dl is null || dl.None ? double.NaN : dl.Util, dl is null || !dl.IsFactory ? double.NaN : dl.InpFill));
        }
        return list;
    }

    /// <summary>出力先の表（行は呼ぶ側が <c>with { Rows = … }</c> で渡す。既定は空）。割合の色は 1 つの定義（<see cref="ShareInk.Util"/>）。</summary>
    public static Table<UseLine> UseTable { get; } = new("production.flow.uses", "出力先", Page.Production,
        (_, _) => [], l => l.IsPop ? "pop" : l.Good.ToString(System.Globalization.CultureInfo.InvariantCulture), l => l.Name,
    [
        Col.Text<UseLine>("name", "財名", l => l.Name),
        Col.Number<UseLine>("use", "使用量", Unit.Quantity, l => l.Use),
        Col.Number<UseLine>("fill", "充足率", Unit.Share, l => l.Fill, ink: l => ShareInk.Util(l.Fill)),
        Col.Number<UseLine>("prod", "生産量", Unit.Quantity, l => l.Prod),
        Col.Number<UseLine>("util", "稼働率", Unit.Share, l => l.Util, ink: l => ShareInk.Util(l.Util)),
    ]);
}
