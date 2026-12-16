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
    sealed class FlowAcc { public string Nation = ""; public int WarmQ; public readonly Dictionary<string, double> D = new(); }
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
    internal static void QuarterMark(World w) { if (FlowDir is not null && w.WarmupFrozen) Acc(w).WarmQ++; }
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
