namespace PriceOfBread.SimCore;

public sealed partial class InternationalMarket
{
    private readonly double[] _price;
    private readonly double[] _volume;

    /// <summary>財ごとの世界の値段（金建て）＝道のつながる州の値段を、その州の需要＋産出で重くした平均。清算は読まない（国営の着工の門・銀の値段の予備・画面が読む）。</summary>
    public IReadOnlyList<double> Price => _price;
    public IReadOnlyList<double> Volume => _volume;

    public InternationalMarket(int goodCount)
    {
        _price = new double[goodCount];
        _volume = new double[goodCount];
        for (int i = 0; i < goodCount; i++)
            _price[i] = i < Catalog.RefPrices.Length ? Catalog.RefPrices[i] : 1.0;
    }


    /// <summary><paramref name="clearingQuarter"/>＝この清算が属する四半期の通し番号（年×4＋四半期−1）。四半期の末の清算は暦が進んだ後に走るので、呼び手が控えた番号を渡す。<paramref name="clearingOfQuarter"/>＝四半期の何回目の清算か（1〜3・海の荷の平均が読む。渡さなければ、最初でない清算は 2 回目）。</summary>
    public void Step(IReadOnlyList<Simulation> nations, Coefficients c, int clearingQuarter, bool firstClearingOfQuarter = true, int clearingOfQuarter = 2)
    {
        StepBilateral(nations, c, clearingQuarter, firstClearingOfQuarter, firstClearingOfQuarter ? 1 : clearingOfQuarter);
    }


    /// <summary>(1575) S11-051 州の財ごとの売り手の候補（GoodId が同じ生産者・Producers の並び）。生産者の数か四半期が変われば作り直す（州の欄・セーブに載らない）。
    /// 財の番号が表の外なら全ての生産者を返す（旧の走査のまま）。</summary>
    internal static List<Producer> SellerCandidates(Region rr, int goodId, World w)
    {
        var ps = rr.Producers;
        int ng = Catalog.Goods.Length;
        if (goodId < 0 || goodId >= ng) return ps;
        int stamp = w.Year * 4 + w.Quarter;
        var idx = rr.SellerIdx;
        if (idx is null || idx.Length != ng || rr.SellerIdxCount != ps.Count || rr.SellerIdxStamp != stamp)
        {
            idx = new List<Producer>?[ng];
            foreach (var pr in ps) if (pr.GoodId >= 0 && pr.GoodId < ng) (idx[pr.GoodId] ??= []).Add(pr);
            rr.SellerIdx = idx; rr.SellerIdxCount = ps.Count; rr.SellerIdxStamp = stamp;
        }
        return idx[goodId] ?? NoProducers;
    }
    private static readonly List<Producer> NoProducers = [];

    /// <summary>売る条件：作り手がその財を作り、持ち主と働き手の層が州に居る。</summary>
    private static bool Sells(Producer pr, Region rr, int g) => pr.GoodId == g && pr.OwnerPopIndex >= 0 && pr.OwnerPopIndex < rr.Pops.Count && pr.LaborPopIndex >= 0 && pr.LaborPopIndex < rr.Pops.Count;

    /// <summary>(2194) c337cn 売り手の作った量の和（州 r・null なら国の全ての州）。0 なら売り手が居ない＝国の全体への <see cref="PaySales"/> は 1 円も動かさない。
    /// PaySales の代金の分けの分母と、運河へ出す国の選び（MultiNationSim.StepCanals）が同じ和を読む。</summary>
    internal static double SalesOutput(Region? r, int goodId, World w)
    {
        int nr = r is null ? w.Regions.Count : 1;
        double totalOut = 0;
        for (int ri = 0; ri < nr; ri++)
        {
            var rr = r ?? w.Regions[ri];
            foreach (var pr in SellerCandidates(rr, goodId, w))   // (1575) S11-051 州×財の売り手の候補の一覧から引く（売る条件は毎回確かめる）
                if (Sells(pr, rr, goodId)) totalOut += Math.Max(0, pr.MadeOutput);   // (b1219 board2 L1) 売上は作った量の比で分ける
        }
        return totalOut;
    }

    internal static double PaySales((World? W, List<Pop>? Pops) from, Region? r, int goodId, double amount, World w, TreasuryCat cat = TreasuryCat.OtherIn, bool minted = false, [System.Runtime.CompilerServices.CallerFilePath] string routeFile = "", [System.Runtime.CompilerServices.CallerLineNumber] int routeLine = 0)
    {
        if (!(amount > 0)) return 0;
        var coef = w.Coef;
        int nr = r is null ? w.Regions.Count : 1;
        double totalOut = SalesOutput(r, goodId, w);
        bool insOn = Instruments.On; if (r is not null && insOn) Instruments.ProdGuardSales(w, r, totalOut, amount);   // (2102) c314lb 版 5 の 4-2：商人の道と塵の桁の作った量の和の数え（計器だけ）・計器の旗は関数で 1 回読む（下の割りの輪と同じ値＝走りの中で変わらない・OnDoubleReadScan の表の 4 回のまま）
        var to = new List<Pop>(); List<double>? wt = null;
        double stateCut = 0;
        if (totalOut > 0)   // 割り算 Output÷totalOut の 0 避け（数でない値は商人の道へ）・(2098) 旧の 1e-9 の崖を消した
        {
            wt = [];
            for (int ri = 0; ri < nr; ri++)
            {
                var rr = r ?? w.Regions[ri];
                    foreach (var pr in SellerCandidates(rr, goodId, w))   // (1575) S11-051
                {
                    if (!Sells(pr, rr, goodId)) continue;
                    double amt = amount * (Math.Max(0, pr.MadeOutput) / totalOut);
                    if (!(amt > 0)) continue;
                    // (2102) c314lb 計器の旗 insOn は上（売り手の和の後）で 1 回読む
                    if (insOn) Instruments.SbExport(w, amt, pr.BuysLabor && !pr.IsRgo);
                    double rent = EconomyStep.RentShareOf(pr, rr, coef) * amt;
                    double wages = amt - rent;
                    // 記帳：代金を生産者の帳へ（売上に amt・費用に賃金の分＝損益の増えは地代〔国の取り分を含む〕）。お金の移しは下のまま。
                    double revBefore = pr.LastRevenue, costBefore = pr.LastCost;
                    if (wages >= 0) { pr.LastRevenue += amt; pr.LastCost += wages; }
                    if (insOn) Instruments.PaysaleAlloc(w, pr, amt, wages, revBefore, costBefore, minted, from.W is null && from.Pops is null);
                    double sc =rent * World.StateProfitShare(pr);
                    if (sc > 0) { stateCut += sc; rent -= sc; }
                    if (rent > 0)
                    {
                        if (Instruments.On) Instruments.LandshareExp(w, rr, pr, rent, sc);
                        EconomyStep.AddRentRecipients(to, wt, w, rr, pr, rent);
                    }
                    if (wages > 0) EmptyPopEstate.AddReceiver(to, wt, rr, rr.Pops[pr.LaborPopIndex], wages);
                }
            }
        }
        if (to.Count == 0)
        {
            if (r is null && !(stateCut > 0)) return 0;   // 州を指さない払い（運河）で人の受け手が居ない＝国の取り分だけを下で国庫へ送る（残りは 0）
            wt = null;   // (2248) 人の受け手が居ない（売り手が国営だけ・売り手なし）＝国の取り分 stateCut は国庫へ、残りだけを商人へ
            if (r is not null && r.MerchantPopIndex >= 0 && r.MerchantPopIndex < r.Pops.Count)
            {
                bool merchantEmpty = !EmptyPopEstate.Lives(r.Pops[r.MerchantPopIndex]);
                bool clearing = from.W is null && from.Pops is null;
                if (Instruments.On && merchantEmpty) PayDiag.CountEmptyMerchant(w, clearing, from.Pops is not null, minted, amount - stateCut);
                if (!merchantEmpty || minted) to.Add(r.Pops[r.MerchantPopIndex]);
                else to.AddRange(r.Pops);   // 商人が居なければ、払い手が誰でも州の人へ（荷の代金を手形で払ったのが州の人）
            }
            else if (r is not null) to.AddRange(r.Pops);
        }
        double moved = 0;
        if (stateCut > 0)
            moved += World.Transfer(from, (w, null, null), stateCut, from.Pops is null && ReferenceEquals(from.W, w) ? cat : TreasuryCat.StateFactory, toCat: TreasuryCat.StateFactory, outside: minted ? World.Outside.Mint : World.Outside.Border, routeFile: routeFile, routeLine: routeLine);
        moved += World.Transfer(from, (w, to, wt), amount - stateCut, cat, income: true, outside: minted ? World.Outside.Mint : World.Outside.Border, routeFile: routeFile, routeLine: routeLine);
        if (Instruments.On && from.W is null && from.Pops is null && amount - moved > 1e-9) PayDiag.CountUnmoved(w, minted, amount - moved);
        return moved;
    }

    internal static double Procure(World w, Region r, int g, double want, Pop? buyer, TreasuryCat cat = TreasuryCat.OtherIn, [System.Runtime.CompilerServices.CallerFilePath] string routeFile = "", [System.Runtime.CompilerServices.CallerLineNumber] int routeLine = 0)
    {
        var m = r.Markets[g];
        m.LastDemand += buyer is null || m.Price <= 0 ? want : Math.Min(want, Math.Max(0, buyer.Savings.Value) / m.Price);   // (2188) c336dm 買い手の払える量まで＝品切れの需要は残し、金の無い需要は記さない（国庫の買いは呼び手が払える割合を掛け済み）
        if (m.Price <= 0) return 0;
        double buy = Math.Min(m.Stock, want);
        double pay = buy * m.Price;
        if (buyer is not null && pay > buyer.Savings.Value) { pay = Math.Max(0, buyer.Savings.Value); buy = pay / m.Price; }
        if (buy <= 0) return 0;
        if (buyer is null) Instruments.StProcIfOn(w, want, buy, m.Price);   // stproc_s の受け口（中で Instruments.On を読む）
        Take(w, r, g, buy, pay, buyer is null ? (w, null) : (w, [buyer]), cat, routeFile, routeLine);
        return buy;
    }

    /// <summary>州の在庫 buy 単位を、代金 pay で渡す：在庫を引き、売れた量に足し、代金を作り手へ払う。需要は記さない（呼び手が 1 度だけ記す）。戻り値＝動いたお金。</summary>
    internal static double Take(World w, Region r, int g, double buy, double pay, (World? W, List<Pop>? Pops) from, TreasuryCat cat = TreasuryCat.OtherIn, [System.Runtime.CompilerServices.CallerFilePath] string routeFile = "", [System.Runtime.CompilerServices.CallerLineNumber] int routeLine = 0)
    {
        var m = r.Markets[g];
        m.Stock -= buy;
        m.LastSold += buy;   // 国家の購入（buyer null）も国内の買い手と同じく LastSold へ（値段の式の需要を 2 回数えない）
        return PaySales(from, r, g, pay, w, cat, routeFile: routeFile, routeLine: routeLine);
    }

    internal static double ForeignPortTariffScale(World w)
        => 1.0 - Politics.ForeignPortShare(w);

    internal static double CornFactor(ReformLevel lv) => lv switch { ReformLevel.Full => 1.0, ReformLevel.Limited => 0.5, _ => 0.0 };

    internal static double TariffRate(World w, Coefficients c) => Math.Clamp(w.Tariff * ForeignPortTariffScale(w), c.TariffFloor, 1);

    /// <summary>負の関税の輸出補助の、今月の請求の見込み（直近の清算の越境の輸出額×率・自国通貨）。</summary>
    internal static double ExportSubsidyClaim(World w) { double tar = TariffRate(w, w.Coef); return tar < 0 ? w.LastExportValue / w.FxRate * -tar : 0; }

}
