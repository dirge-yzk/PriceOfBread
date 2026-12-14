namespace PriceOfBread.SimCore.Display;

/// <summary>生産のページの「選んだ財」の欄の表（試作「財の流れ」2026-12-05 から・形は 12-15 に廃止）：選んだ 1 つの財の材料と用途・工場の定員・一番足りない投入。詰まり（どの材料が足りないか・どの用途が待っているか）を見つけやすくする。
/// 盤面は読むだけ（書かない・貯めない）。行は呼ぶ側が選んだ財で作る＝<see cref="TableCatalog"/> には載せない（支出・収入の表と同じ扱い）。
/// 財ごとの量・稼働率・材料の充足は財の表と同じ 1 周（<see cref="ProductionTables.AllLines"/>）から引く＝式を 2 つ置かない。</summary>
public static class ProductionFlow
{
    /// <summary>材料の 1 行。<paramref name="Need"/>＝選んだ財の今の産出に要る量（月）。<paramref name="Fill"/>＝その材料の配給率（選んだ財の作り手が買えた割合・必要量で重み付けた全国の値・産出が無い間は能力で重み付け・買い手が無ければ NaN）。
    /// <paramref name="RecipeNo"/>＝何本目のレシピか（0 から）・<paramref name="Recipe"/>＝レシピの名（材料の財名を「＋」でつなぐ・レシピが 1 本なら空）。他は材料その物の財の表の値（無い財は NaN）。</summary>
    public sealed record MaterialLine(int Good, string Name, int RecipeNo, string Recipe, double Need, double Fill, double Prod, double Util, double InpFill, double Imp);

    /// <summary>加工先の 1 行。<paramref name="IsPop"/>＝国民がそのまま買う分（財ではない＝選べない）。<paramref name="Use"/>＝選んだ財を使った量（月）。
    /// <paramref name="Fill"/>＝その加工先が選んだ財を買えた割合（使う量で重み付けた全国の値）。他は加工先の財の表の値。</summary>
    public sealed record UseLine(int Good, string Name, bool IsPop, double Use, double Fill, double Prod, double Util, double InpFill);

    private static GoodLine? LineOf(IReadOnlyList<GoodLine> all, int gid)
    {
        foreach (var l in all) if (l.Good == gid) return l;
        return null;
    }

    /// <summary>選んだ財の材料（素材だけ・労働と役務は除く）。レシピは自国の作り手が持つ物（無ければ既定のレシピ）。同じ材料の並びのレシピは 1 つにまとめる。
    /// 並びはレシピの順・レシピの中は配給率の低い順（詰まりが先頭）。</summary>
    public static IReadOnlyList<MaterialLine> Materials(World w, int good, IReadOnlyList<GoodLine> all)
    {
        if (good < 0 || good >= Catalog.Goods.Length) return [];
        var recipes = new List<int[]>();
        int RecipeOf(List<Input> inputs)
        {
            var mats = inputs.Where(i => ProductionStats.IsMaterial(i.GoodId)).Select(i => i.GoodId).ToArray();
            for (int k = 0; k < recipes.Count; k++) if (recipes[k].SequenceEqual(mats)) return k;
            recipes.Add(mats);
            return recipes.Count - 1;
        }
        // (レシピ, 材料) ごとの必要量・配給率の重み（産出）・能力の重み
        var need = new Dictionary<(int R, int M), double>();
        var fillW = new Dictionary<(int R, int M), (double W, double WF, double C, double CF)>();
        foreach (var rg in w.Regions)
            foreach (var p in rg.Producers)
            {
                if (p.GoodId != good) continue;
                int r = RecipeOf(p.Inputs);
                foreach (var inp in p.Inputs)
                {
                    if (!ProductionStats.IsMaterial(inp.GoodId) || inp.GoodId >= rg.Markets.Length) continue;
                    var key = (r, inp.GoodId);
                    double ration = rg.Markets[inp.GoodId].LastRation.Value;
                    double q = p.Bankrupt ? 0 : p.Output * inp.QtyPerOutput;
                    double c = p.Bankrupt ? 0 : p.Capacity * inp.QtyPerOutput;
                    need[key] = need.GetValueOrDefault(key) + q;
                    var f = fillW.GetValueOrDefault(key);
                    fillW[key] = (f.W + q, f.WF + q * ration, f.C + c, f.CF + c * ration);
                }
            }
        if (recipes.Count == 0) RecipeOf(Catalog.Goods[good].Inputs.ToList());
        bool many = recipes.Count(r => r.Length > 0) > 1;
        var list = new List<MaterialLine>();
        for (int r = 0; r < recipes.Count; r++)
        {
            string recipe = many ? string.Join("＋", recipes[r].Distinct().Select(m => Catalog.Goods[m].Name)) : "";
            var rows = new List<MaterialLine>();
            foreach (int m in recipes[r].Distinct())
            {
                var f = fillW.GetValueOrDefault((r, m));
                double fill = f.W > 0 ? f.WF / f.W : f.C > 0 ? f.CF / f.C : double.NaN;
                var ml = LineOf(all, m);
                rows.Add(new MaterialLine(m, Catalog.Goods[m].Name, r, recipe, need.GetValueOrDefault((r, m)), fill,
                    ml?.Prod ?? double.NaN, ml is null || ml.None ? double.NaN : ml.Util, ml is null || !ml.IsFactory ? double.NaN : ml.InpFill, ml?.Imp ?? double.NaN));
            }
            list.AddRange(rows.OrderBy(x => double.IsNaN(x.Fill) ? 2.0 : x.Fill).ThenBy(x => x.Good));
        }
        return list;
    }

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

    /// <summary>選んだ財の加工先。先頭が国民がそのまま買う分、残りは選んだ財を材料に使った自国の作り手の財。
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
                    double q = p.Bankrupt ? 0 : p.Output * inp.QtyPerOutput;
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

    /// <summary>席の棒＝労働者（赤＝手工業の側）・機械（青＝工業化の側）・空き（灰）。満ちれば席いっぱい。</summary>
    public static BarCell SeatBar(SeatLine l) => new([(l.Workers, BarInk.Bad), (l.Machines, BarInk.Good), (l.Vacant, BarInk.Empty)], l.Seats);

    /// <summary>配給率がこれ未満＝詰まりとして赤で書く（盤の稼働率の赤と同じ線）。</summary>
    public const double ShortFill = 0.95;
    private const string ShortInk = BarInk.Bad;
    private static string? FillInk(double fill) => fill < ShortFill ? ShortInk : null;   // NaN は比較が偽＝墨のまま

    /// <summary>材料の行の鍵＝財の番号（同じ材料が 2 本のレシピに出る時は「財の番号-レシピの番号」）。<see cref="GoodOfKey"/> で財の番号へ戻す。</summary>
    public static string RowKeyOf(MaterialLine l) => l.RecipeNo == 0 ? l.Good.ToString() : $"{l.Good}-{l.RecipeNo}";

    /// <summary>表の行の鍵から財の番号を読む（財でない行は −1）。</summary>
    public static int GoodOfKey(string key)
    {
        int dash = key.IndexOf('-');
        return int.TryParse(dash > 0 ? key[..dash] : key, out int g) ? g : -1;
    }

    /// <summary>材料の表（行は呼ぶ側が <c>with { Rows = … }</c> で渡す。既定は空）。群＝レシピ（2 本以上のときだけ）。</summary>
    public static Table<MaterialLine> MaterialTable { get; } = new("production.flow.materials", "材料", Page.Production,
        (_, _) => [], RowKeyOf, l => l.Name,
    [
        Col.Text<MaterialLine>("name", "財名", l => l.Name),
        Col.Number<MaterialLine>("need", "必要量", Unit.Quantity, l => l.Need),
        Col.Number<MaterialLine>("fill", "充足率", Unit.Share, l => l.Fill, ink: l => FillInk(l.Fill)),
        Col.Number<MaterialLine>("prod", "生産量", Unit.Quantity, l => l.Prod),
        Col.Number<MaterialLine>("util", "稼働率", Unit.Share, l => l.Util),
        Col.Number<MaterialLine>("mat", "材料", Unit.Share, l => l.InpFill, ink: l => FillInk(l.InpFill)),
        Col.Number<MaterialLine>("imp", "移入量", Unit.Quantity, l => l.Imp),
    ], Group: l => l.Recipe);   // 空＝群の見出しを出さない（レシピが 1 本）

    /// <summary>加工先の表（行は呼ぶ側が渡す。既定は空）。</summary>
    public static Table<UseLine> UseTable { get; } = new("production.flow.uses", "加工先", Page.Production,
        (_, _) => [], l => l.IsPop ? "pop" : l.Good.ToString(), l => l.Name,
    [
        Col.Text<UseLine>("name", "財名", l => l.Name),
        Col.Number<UseLine>("use", "使用量", Unit.Quantity, l => l.Use),
        Col.Number<UseLine>("fill", "充足率", Unit.Share, l => l.Fill, ink: l => FillInk(l.Fill)),
        Col.Number<UseLine>("prod", "生産量", Unit.Quantity, l => l.Prod),
        Col.Number<UseLine>("util", "稼働率", Unit.Share, l => l.Util),
        Col.Number<UseLine>("mat", "材料", Unit.Share, l => l.InpFill, ink: l => FillInk(l.InpFill)),
    ]);
}
