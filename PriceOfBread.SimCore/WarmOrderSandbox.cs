using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace PriceOfBread.SimCore;

/// <summary>(lx 2026-12-15 warmorder・砂場・main に入れない) 助走を消した後の開幕の順の調査。
/// POB_WARMORDER＝1/2/3 の時だけ MultiNationSim.StartWarmup が WarmupOrder を通る（未設定＝今の道のまま・1 命令も走らない）。
///   腕 1：止めた 1 か月 → 在庫・貸し・海運の解き → 開く
///   腕 2：止めた 1 か月 → 在庫の解き → 日の番号を 0 に → 止めた 1 か月 → 貸しと海運の解き → 開く
///   腕 3：止めた 1 四半期 → 在庫・貸しの解き → 次の四半期の最初の清算（1 か月）→ 海運の解き → 開く
/// 開く時は日の番号を 0 に戻す（POB_WARMORDER_KEEPDAY=1 で戻さない＝案 B）。
/// POB_WARMORDER_LOG＝出力のフォルダ：四半期の最初の清算ごとと解きの前後に、国の行（wo_nation.tsv）と財の行（wo_good.tsv）を書く。
/// 腕を選ばなくても LOG だけ立てれば今の道（助走 20）でも同じ行を書く（比べの腕）。</summary>
public static class WarmOrder
{
    public static readonly int Arm = int.TryParse(Environment.GetEnvironmentVariable("POB_WARMORDER"), out var a) ? a : 0;
    public static readonly bool KeepDay = Environment.GetEnvironmentVariable("POB_WARMORDER_KEEPDAY") == "1";
    static readonly string? LogDir = Environment.GetEnvironmentVariable("POB_WARMORDER_LOG") is { Length: > 0 } d ? d : null;
    public static bool LogOn => LogDir is not null;
    /// <summary>記録の期間：開いてから何四半期まで書くか（既定 8）。</summary>
    static readonly int LogQuarters = int.TryParse(Environment.GetEnvironmentVariable("POB_WARMORDER_LOGQ"), out var q) ? q : 8;

    static StreamWriter? _wn, _wg;
    static int _clear;          // 記録した清算の通し番号
    public static string Phase = "warm";   // warm＝開く前・game＝開いた後
    public static int GameQuarter;          // 開いた後の四半期（0 から）

    static string F(double v) => double.IsNaN(v) ? "nan" : v.ToString("G6", CultureInfo.InvariantCulture);

    static void Open()
    {
        if (_wn is not null || LogDir is null) return;
        Directory.CreateDirectory(LogDir);
        _wn = new StreamWriter(Path.Combine(LogDir, "wo_nation.tsv")) { NewLine = "\n" };
        _wn.WriteLine("clear\tevent\tphase\tgameQ\tdayInQ\tnation\tlatentSum\tlatentPosRegions\tregions\tshipCapacity\tportRegions\tportFrozen\tinvestorRegions\tcapInvestorLastEarnedPerMonth\tcreditTarget\tcreditRepayable\tcreditMaxLoans\tbankLoans\tstockValue\tstockSum");
        _wg = new StreamWriter(Path.Combine(LogDir, "wo_good.tsv")) { NewLine = "\n" };
        _wg.WriteLine("clear\tphase\tgameQ\tscope\tgood\tsellersListed\tgoodNoSellers\trows\tidle\tnoNeed\tbudget0\tscan\tdealtCross\tdealtDomOnly\tnoDeal\txSoldOut\txCap\txWedge\txPass\tsellerUnlinked\tsellerNoStock\tsogStockLeTarget\tsogSellAcc0\tendPriceHigh\tendXPriceSmall\tendXNeedSmall\tendYZero\tendBudget\tendCapMid\tendDealt\tendGuard");
    }

    /// <summary>国ごとの 1 行（清算の直後か解きの前後）。</summary>
    public static void NationRows(MultiNationSim sim, string ev, int dayInQ)
    {
        if (!LogOn || (Phase == "game" && GameQuarter >= LogQuarters)) return;
        Open();
        foreach (var n in sim.Nations)
        {
            var w = n.World; var c = w.Coef;
            double lat = 0; int pos = 0, ports = 0, frozen = 0, inv = 0;
            double stockV = 0, stockQ = 0;
            foreach (var r in w.Regions)
            {
                double p = Math.Max(0, r.LastTradePotential); lat += p; if (p > 1e-9) pos++;
                if (r.LastPortFrozen) frozen++;
                if (r.PortCapacity > 0) ports++;
                if (r.InvestorPopIndex >= 0) inv++;
                foreach (var m in r.Markets) { stockQ += m.Stock; stockV += m.Stock * m.Price; }
            }
            var home = w.Region;
            double earned = home.InvestorPopIndex >= 0 && home.InvestorPopIndex < home.Pops.Count ? home.Pops[home.InvestorPopIndex].LastEarnedPerMonth.Value : double.NaN;
            double tgt = double.NaN, rep = double.NaN, mx = double.NaN, loans = double.NaN;
            if (w.Bank is { } bank)
            {
                var t = Credit.TargetLoans(w, c, bank, Credit.GoldOf(w, c, bank), bank.Confidence);
                tgt = t.Target; rep = t.Repayable; mx = t.MaxLoans; loans = bank.Loans.Value;
            }
            _wn!.WriteLine(string.Join('\t', _clear.ToString(CultureInfo.InvariantCulture), ev, Phase, GameQuarter.ToString(CultureInfo.InvariantCulture), dayInQ.ToString(CultureInfo.InvariantCulture),
                Instruments.NameOf(w), F(lat), pos.ToString(CultureInfo.InvariantCulture), w.Regions.Count.ToString(CultureInfo.InvariantCulture), F(w.ShipCapacity),
                ports.ToString(CultureInfo.InvariantCulture), frozen.ToString(CultureInfo.InvariantCulture), inv.ToString(CultureInfo.InvariantCulture), F(earned), F(tgt), F(rep), F(mx), F(loans), F(stockV), F(stockQ)));
        }
        _wn!.Flush();
    }

    static StreamWriter? _wneed;
    /// <summary>四半期の最初の清算の直前：財ごとに、買い手の行の門（BilateralMarket の A-1 の上界）の 4 つの項の和と、値段の項を 1 とした時に上界が正の行の数。</summary>
    public static void BeforeFirstClearing(MultiNationSim sim, int dayInQ)
    {
        if (!LogOn || (Phase == "game" && GameQuarter >= LogQuarters)) return;
        if (_wneed is null) { Directory.CreateDirectory(LogDir!); _wneed = new StreamWriter(Path.Combine(LogDir!, "wo_need.tsv")) { NewLine = "\n" }; _wneed.WriteLine("clearNext\tphase\tgameQ\tgood\trows\trowsNeedPos\tsumTargetStock\tsumLastDemand\tsumLastProduced\tsumStock\trowsStockGeTarget\trowsProducedGeDemand"); }
        int gc = Catalog.Goods.Length;
        var rowsN = new int[gc]; var pos = new int[gc]; var sgt = new int[gc]; var spd = new int[gc];
        var tS = new double[gc]; var dS = new double[gc]; var pS = new double[gc]; var sS = new double[gc];
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
                for (int g = 0; g < gc && g < r.Markets.Length; g++)
                {
                    var m = r.Markets[g];
                    rowsN[g]++; tS[g] += m.TargetStock; dS[g] += m.LastDemand; pS[g] += m.LastProduced; sS[g] += m.Stock;
                    if (m.TargetStock + m.LastDemand - m.LastProduced - m.Stock > 0) pos[g]++;
                    if (m.Stock >= m.TargetStock) sgt[g]++;
                    if (m.LastProduced >= m.LastDemand) spd[g]++;
                }
        for (int g = 0; g < gc; g++)
            _wneed.WriteLine(string.Join('\t', (_clear + 1).ToString(CultureInfo.InvariantCulture), Phase, GameQuarter.ToString(CultureInfo.InvariantCulture), Catalog.Goods[g].Name, rowsN[g].ToString(CultureInfo.InvariantCulture), pos[g].ToString(CultureInfo.InvariantCulture), F(tS[g]), F(dS[g]), F(pS[g]), F(sS[g]), sgt[g].ToString(CultureInfo.InvariantCulture), spd[g].ToString(CultureInfo.InvariantCulture)));
        _wneed.Flush();
    }

    /// <summary>四半期の最初の清算の直後：国の行と、財ごとの売り手・買い手の行の終わり方（tradeskip の積算をこの清算だけで取った物）。</summary>
    public static void AfterFirstClearing(MultiNationSim sim, int dayInQ)
    {
        if (!LogOn || (Phase == "game" && GameQuarter >= LogQuarters)) return;
        _clear++;
        NationRows(sim, "clear1", dayInQ);
        var a = Instruments.TsSnapshot(sim.Market);
        if (a is null) return;
        int nc = (int)Instruments.TsCol.Count;
        int qing = Array.IndexOf(a.Names, "清");
        foreach (var (scope, nIdx) in new[] { ("ALL", -1), ("清", qing) })
        {
            if (scope == "清" && qing < 0) continue;
            for (int g = 0; g < a.Gc && g < Catalog.Goods.Length; g++)
            {
                long Sum(Instruments.TsCol col)
                {
                    long s = 0;
                    for (int i = 0; i < a.Nn; i++) { if (nIdx >= 0 && i != nIdx) continue; s += a.C[(i * a.Gc + g) * nc + (int)col]; }
                    return s;
                }
                var cols = new List<string> { _clear.ToString(CultureInfo.InvariantCulture), Phase, GameQuarter.ToString(CultureInfo.InvariantCulture), scope, Catalog.Goods[g].Name,
                    Sum(Instruments.TsCol.SListed).ToString(CultureInfo.InvariantCulture), (scope == "ALL" ? a.NoSell[g] : 0).ToString(CultureInfo.InvariantCulture) };
                foreach (var col in new[] { Instruments.TsCol.Rows, Instruments.TsCol.Idle, Instruments.TsCol.NoNeed, Instruments.TsCol.Budget0, Instruments.TsCol.Scan, Instruments.TsCol.DealtCross, Instruments.TsCol.DealtDom, Instruments.TsCol.NoDeal,
                    Instruments.TsCol.XSold, Instruments.TsCol.XCap, Instruments.TsCol.XWedge, Instruments.TsCol.XPass, Instruments.TsCol.SUnlinked, Instruments.TsCol.SNoStock, Instruments.TsCol.OgStock, Instruments.TsCol.OgAcc0,
                    Instruments.TsCol.XeHigh, Instruments.TsCol.XeXPrice, Instruments.TsCol.XeXNeed, Instruments.TsCol.XeY, Instruments.TsCol.XeBudget, Instruments.TsCol.XeCap, Instruments.TsCol.XeDeal, Instruments.TsCol.XeGuard })
                    cols.Add(Sum(col).ToString(CultureInfo.InvariantCulture));
                _wg!.WriteLine(string.Join('\t', cols));
            }
        }
        _wg!.Flush();
    }
}
