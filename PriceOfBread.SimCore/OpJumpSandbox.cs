using System;
using System.Collections.Generic;

namespace PriceOfBread.SimCore;

/// <summary>(lx 2026-12-16 opjump・砂場・main に入れない) 開幕の跳ねの調査の旗。どれも未設定なら今の道のまま（1 命令も変わらない）。
/// POB_OPJ_FREEZE=1：助走中（WarmupFrozen の間）だけ、農村と都市の移り（PopDecision.Run）と社会移動（Meritocracy.Step）を飛ばし、
///   工場は助走中も席の道を通す（FactoryEquipment.On の warmFrozen を外す＝最初の EconomyStep で PlaceSlots が今の頭数＝world.json の頭数から席を置く）。
/// POB_OPJ_HANDCRAFT=1：構築の時に、綿布・小麦粉・パン・製材・帆布・帆船・紙を職人の行（自営・労働を買わない）でも作れるようにする。
///   投入は同じ財の今の工場の行の投入から労働（労働力・高度労働力・農家の時間）を除いた物を写す。生産性と自己費用は既存の職人の行と同じ。</summary>
public static class OpJump
{
    public static readonly bool Freeze = Environment.GetEnvironmentVariable("POB_OPJ_FREEZE") == "1";
    public static readonly bool Handcraft = Environment.GetEnvironmentVariable("POB_OPJ_HANDCRAFT") == "1";

    internal static readonly int[] HandcraftGoods =
    [
        Catalog.CottonClothId, Catalog.FlourId, Catalog.BreadId, Catalog.LumberId, Catalog.CanvasId, Catalog.SailingShipId, Catalog.PaperId,
    ];

    /// <summary>助走中に移りと社会移動を飛ばすか。</summary>
    internal static bool SkipWarmMoves(World w) => Freeze && w.WarmupFrozen;

    /// <summary>工場の席の道の判定に渡す warmFrozen（旗の時は助走中も席の道）。</summary>
    internal static bool EquipWarmFrozen(bool warmFrozen) => warmFrozen && !Freeze;

    /// <summary>職人の行を足す（職人の行が既にある構築だけ・その財の工場の行がある財だけ）。</summary>
    internal static void AddHandcraft(List<Producer> producers)
    {
        if (!Handcraft) return;
        int artisanIdx = -1; double scale = 0;   // scale＝既存の職人の行の生産性÷財の素の生産性（＝FullChainProductivityScale×HandcraftProductivityRatio をそのまま写す）
        foreach (var p in producers) if (p.RecipeName == Improvement.ArtisanRecipeName) { artisanIdx = p.LaborPopIndex; scale = p.Productivity / Catalog.Goods[p.GoodId].Productivity; break; }
        if (artisanIdx < 0 || !(scale > 0)) return;
        foreach (int gid in HandcraftGoods)
        {
            Producer? fac = null;
            foreach (var p in producers) if (p.GoodId == gid && p.BuysLabor) { fac = p; break; }
            if (fac is null) continue;
            if (producers.Exists(p => p.GoodId == gid && p.RecipeName == Improvement.ArtisanRecipeName)) continue;
            var inputs = new List<Input>();
            foreach (var inp in fac.Inputs)
                if (inp.GoodId != Catalog.LaborId && inp.GoodId != Catalog.AdvLaborId && inp.GoodId != Catalog.FarmLaborId) inputs.Add(inp);
            var d = Catalog.Goods[gid];
            producers.Add(new Producer
            {
                GoodId = gid, RecipeName = Improvement.ArtisanRecipeName,
                Productivity = d.Productivity * scale,
                Output = 30, Scale = 1.0, MarginalCost = Simulation.HandcraftSelfCost,
                LaborPopIndex = artisanIdx, OwnerPopIndex = artisanIdx, RentShare = default,
                Inputs = [.. inputs],
            });
        }
    }
    // ---------------- (lx 1216 opjump 追加) 移りの記録：POB_OPJ_FLOWLOG＝出力のフォルダ。計器（POB_INSTRUMENTS）が立っている時だけ呼ばれる口から読む。助走中も数える。
    // 社会移動（Meritocracy.Step の Move ごと）は出し手の階級→受け手の階級の組で、出し手の減り（千人）を足す。
    // 農村と都市の移り（PopDecision.Run）は州ごとの前後の差の符号で向きを決め、農村→都市（ru）・都市→農村（ur）を分けて足す。
    // 時の札：開いた後は年（World.Year）、助走中は w＋助走の四半期の番号（0 から）。終わりにプロセスの終わりで flows.tsv へ書く。
    static readonly string? FlowDir = Environment.GetEnvironmentVariable("POB_OPJ_FLOWLOG") is { Length: > 0 } d ? d : null;
    sealed class FlowAcc { public string Nation = ""; public int WarmQ, GameQ; public readonly Dictionary<string, double> D = new(); public readonly List<string> Mkt = new(); }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, FlowAcc> FlowAccs = new();
    static readonly List<FlowAcc> FlowAll = new();
    static bool _flowHooked;
    [ThreadStatic] static World? _mw;
    [ThreadStatic] static double _f0, _t0;
    [ThreadStatic] static Pop? _ur, _uu;
    [ThreadStatic] static double _ur0, _uu0;

    static FlowAcc Acc(World w) => FlowAccs.GetValue(w, ww =>
    {
        var a = new FlowAcc { Nation = Instruments.NameOf(ww) };
        lock (FlowAll)
        {
            FlowAll.Add(a);
            if (!_flowHooked) { _flowHooked = true; AppDomain.CurrentDomain.ProcessExit += (_, _) => FlowDump(); }
        }
        return a;
    });
    static string Label(World w, FlowAcc a) => w.WarmupFrozen ? "w" + a.WarmQ.ToString(System.Globalization.CultureInfo.InvariantCulture) : w.Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
    static void Add(World w, string kind, int from, int to, double v)
    {
        if (v == 0 || !double.IsFinite(v)) return;
        var a = Acc(w);
        string k = kind + "\t" + Label(w, a) + "\t" + from + "\t" + to;
        lock (a) a.D[k] = a.D.TryGetValue(k, out var o) ? o + v : v;
    }
    static int Cls(Pop p) => (uint)p.ClassId < (uint)PopClass.Count ? p.ClassId : PopClass.Count - 1;

    /// <summary>四半期末の社会移動の位置の後（飛ばしても呼ぶ）：助走中の四半期の番号を進める。</summary>
    internal static void QuarterMark(World w)
    {
        if (FlowDir is null && MktDir is null) return;
        var a = Acc(w);
        if (MktDir is not null && (w.WarmupFrozen || a.GameQ < MktQ) && MktNations.Contains(a.Nation)) MktRows(w, a);
        if (w.WarmupFrozen) a.WarmQ++; else a.GameQ++;
    }

    // ---------------- (lx 1216 opjump 追加) 市場の記録：POB_OPJ_MKTLOG＝出力のフォルダ。四半期末（社会移動の位置の後）に、国×財の 1 行。
    // 国は POB_INSTRUMENTS_NATIONS（無ければ全部）。開いた後は POB_OPJ_MKTQ 四半期（既定 60）まで。
    // 値段＝動きのある州（需要か作った量が正）の Price の単純平均（pxgoods の priceMean と同じ作り）。量は州の和。
    // 工場＝BuysLabor の行（倒産を除く）。充足の律速の分け方は計器 factory 表と同じ（人＝労働の配給が充足と一致・原料＝最も低い配給が充足と一致・残り＝買う金ほか）。
    // 職人＝RecipeName が「職人」の行。他＝それ以外（農地・鉱山・家の作り）。
    static readonly string? MktDir = Environment.GetEnvironmentVariable("POB_OPJ_MKTLOG") is { Length: > 0 } md ? md : null;
    static readonly int MktQ = int.TryParse(Environment.GetEnvironmentVariable("POB_OPJ_MKTQ"), out var mq) ? mq : 60;
    static readonly HashSet<string> MktNations = new((Environment.GetEnvironmentVariable("POB_INSTRUMENTS_NATIONS") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries));
    static bool[]? _raw;
    static string TierOf(int g)
    {
        if (Catalog.IsLaborGood(g)) return "労働";
        var t = Catalog.Goods[g].Tier;
        return t switch
        {
            GoodTier.Staple or GoodTier.Daily or GoodTier.Luxury => "最後",
            GoodTier.Service => "役務",
            GoodTier.Producer => "資本財",
            _ => _raw is not null && _raw[g] ? "原料" : "中間",
        };
    }
    static void MktRows(World w, FlowAcc a)
    {
        int ng = Catalog.Goods.Length;
        lock (MktNations)
        {
            _raw ??= new bool[ng];
            foreach (var r in w.Regions) foreach (var s in r.Producers)
            {
                if (s.GoodId < 0 || s.GoodId >= ng || _raw[s.GoodId]) continue;
                bool mat = false; foreach (var inp in s.Inputs) if (!Catalog.IsLaborGood(inp.GoodId)) { mat = true; break; }
                if (!mat) _raw[s.GoodId] = true;
            }
        }
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        string lab = w.WarmupFrozen ? "w" + a.WarmQ.ToString(inv) : "q" + a.GameQ.ToString(inv);
        string head = a.Nation + "\t" + lab + "\t" + w.Year.ToString(inv) + "\t";
        static string F(double v) => double.IsNaN(v) ? "nan" : v.ToString("G6", System.Globalization.CultureInfo.InvariantCulture);
        var px = new double[ng]; var act = new int[ng]; var prod = new double[ng]; var dem = new double[ng]; var stk = new double[ng];
        var fCap = new double[ng]; var fOut = new double[ng]; var fDes = new double[ng]; var fFill = new double[ng]; var fMat = new double[ng];
        var lLab = new double[ng]; var lMat = new double[ng]; var lOth = new double[ng]; var aOut = new double[ng]; var oOut = new double[ng]; var nFac = new int[ng];
        foreach (var r in w.Regions)
        {
            int nm = Math.Min(ng, r.Markets.Length);
            for (int g = 0; g < nm; g++)
            {
                var m = r.Markets[g];
                prod[g] += m.LastProduced; dem[g] += m.LastDemand; stk[g] += m.Stock;
                if (m.LastDemand > 0 || m.LastProduced > 0) { px[g] += m.Price; act[g]++; }
            }
            foreach (var s in r.Producers)
            {
                int g = s.GoodId; if (g < 0 || g >= ng) continue;
                if (s.RecipeName == Improvement.ArtisanRecipeName) { aOut[g] += s.Output; continue; }
                if (!s.BuysLabor) { oOut[g] += s.Output; continue; }
                if (s.Bankrupt) continue;
                nFac[g]++;
                double d = s.DesiredOutput, fill = s.LastInputFill;
                fCap[g] += s.Capacity; fOut[g] += s.Output; fDes[g] += d; fFill[g] += d * fill; fMat[g] += d * s.LastMaterialFill;
                if (!(fill < 1.0 - 1e-9)) continue;
                double minR = 1.0, labR = 1.0; bool hasLab = false;
                foreach (var inp in s.Inputs)
                {
                    double ra = inp.GoodId >= 0 && inp.GoodId < r.Markets.Length ? r.Markets[inp.GoodId].LastRation.Value : 1.0;
                    if (ra < minR) minR = ra;
                    if (Catalog.IsLaborGood(inp.GoodId)) { hasLab = true; if (ra < labR) labR = ra; }
                }
                double loss = d * (1.0 - fill);
                if (hasLab && Math.Abs(labR - fill) <= 1e-12) lLab[g] += loss;
                else if (Math.Abs(minR - fill) <= 1e-12) lMat[g] += loss;
                else lOth[g] += loss;
            }
        }
        lock (a)
        {
            a.Mkt.Add(head + "__ship\t-\t" + F(w.ShipCapacity) + "\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0");
            for (int g = 0; g < ng; g++)
            {
                if (act[g] == 0 && prod[g] == 0 && dem[g] == 0 && stk[g] == 0 && nFac[g] == 0) continue;
                a.Mkt.Add(head + Catalog.Goods[g].Name + "\t" + TierOf(g) + "\t" + F(act[g] > 0 ? px[g] / act[g] : double.NaN) + "\t" + F(g < Catalog.RefPrices.Length ? Catalog.RefPrices[g] : double.NaN) + "\t" + act[g].ToString(inv)
                    + "\t" + F(prod[g]) + "\t" + F(dem[g]) + "\t" + F(stk[g]) + "\t" + nFac[g].ToString(inv) + "\t" + F(fCap[g]) + "\t" + F(fDes[g]) + "\t" + F(fFill[g]) + "\t" + F(fMat[g])
                    + "\t" + F(fOut[g]) + "\t" + F(lLab[g]) + "\t" + F(lMat[g]) + "\t" + F(lOth[g]) + "\t" + F(aOut[g]) + "\t" + F(oOut[g]));
            }
        }
    }
    internal static void MeritBegin(World w) { if (FlowDir is not null) _mw = w; }
    internal static void MeritEnd() { _mw = null; }
    internal static void MoveBegin(Pop from, Pop to) { if (_mw is null) return; _f0 = from.Size; _t0 = to.Size; }
    internal static void MoveEnd(Pop from, Pop to) { if (_mw is { } w) Add(w, "m", Cls(from), Cls(to), _f0 - from.Size); }
    internal static void UrbBegin(Region r)
    {
        _ur = _uu = null;
        if (FlowDir is null) return;
        var (rural, urban) = PopDecision.MigrationPair(r);
        if (rural is null || urban is null) return;
        _ur = rural; _uu = urban; _ur0 = rural.Size; _uu0 = urban.Size;
    }
    internal static void UrbEnd(World w)
    {
        Pop? rural = _ur, urban = _uu; _ur = _uu = null;
        if (rural is null || urban is null) return;
        double dR = rural.Size - _ur0, dU = urban.Size - _uu0;
        if (dU > 0) Add(w, "ru", Cls(rural), Cls(urban), dU);
        else if (dU < 0) Add(w, "ur", Cls(urban), Cls(rural), -dU);
    }
    static void FlowDump()
    {
        if (MktDir is not null)
        {
            System.IO.Directory.CreateDirectory(MktDir);
            using var m = new System.IO.StreamWriter(System.IO.Path.Combine(MktDir, "market.tsv")) { NewLine = "\n" };
            m.WriteLine("nation\tlabel\tyear\tgood\ttier\tpriceMean\trefPrice\tactiveRegions\tproduced\tdemand\tstock\tnFactories\tfacCapacity\tfacDesired\tfacFilled\tfacMatFilled\tfacOutput\tlossLabor\tlossMaterial\tlossOther\tartisanOutput\totherOutput");
            lock (FlowAll) foreach (var a in FlowAll) lock (a) foreach (var line in a.Mkt) m.WriteLine(line);
        }
        if (FlowDir is null) return;
        System.IO.Directory.CreateDirectory(FlowDir);
        using var o = new System.IO.StreamWriter(System.IO.Path.Combine(FlowDir, "flows.tsv")) { NewLine = "\n" };
        o.WriteLine("nation\tkind\tlabel\tfromCls\ttoCls\tK");
        lock (FlowAll)
            foreach (var a in FlowAll)
                lock (a)
                    foreach (var (k, v) in a.D) o.WriteLine(a.Nation + "\t" + k + "\t" + v.ToString("G6", System.Globalization.CultureInfo.InvariantCulture));
    }
}
