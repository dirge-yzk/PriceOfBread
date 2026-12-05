using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// (1588) c180hb 旗 CapitalHeadroomFromReturn の焼き込みで列 flag を消した（旧と新の列は残す）。
// (1581) c179hr 計器 hdroom_s（国×CapitalMarket.Step の呼び＝四半期に 1 回）：同じ盤面で外資の余地の旧の式 max(0, 目標−国の平均の工業化度) と
// 新の式 目標×（州の設備の収益の持ち分の重みつき平均）を並べる。力学の値を 1 つも書かない・乱数を引かない・新しいシミュの状態を作らない。
// 旧と新は計器が自分で数える（事前登録 measurements/m1581_20261204_prereg_hr.txt の文から書いた＝CapitalMarket.Headroom・World.MeanIndustrialization・
// World.ModernizeReturnShare・EconomyStep.ReturnShare は呼ばない）。依存として名乗る物：World.TechProductivity と World.StateInvestWeight（エンジンの純関数）。
// エンジンから受けるのは呼びの点の値（吸収・信用の門・政策金利の項・エンジンが使った余地×吸収・ret）だけ。
public static partial class Instruments
{
    internal const string HdroomHeaderText = "quarter\tyear\tnation\ttarget\tmeanTotInd\theadroomOld\tshareW\teligibleCount\tweightSum\theadroomNew"
        + "\tabsorb\tgate\tpolicyTerm\theadroomUsedAbs\tret";

    [System.ThreadStatic] static System.Text.StringBuilder? _hdroomBuf;
    [System.ThreadStatic] static object? _hdroomKey;
    sealed class HdroomSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, HdroomSink> HdroomSinks = new();

    internal readonly record struct HdroomRow(double MeanTotInd, double Old, double ShareW, int Eligible, double WeightSum, double New);

    static string HdroomR(double v) => v.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>同じ盤面の旧の余地と新の余地を数える（試験からも呼ぶ）。<paramref name="cfg"/>＝CapitalMarket.Step に渡る係数（旗と目標を読む）・州の収益の係数は国の係数 w.Coef（エンジンと同じ分け方）。</summary>
    internal static HdroomRow HdroomCount(World w, Coefficients cfg)
    {
        var c = w.Coef;
        double target = cfg.CapitalIndTarget;
        double popSum = 0, indPop = 0, capitalTot = 0, num = 0, wsum = 0, eq = 0; int n = 0;
        foreach (var r in w.Regions)
        {
            double pop = 0;
            foreach (var p in r.Pops) pop += p.Size;
            double tot = r.Industrialization + r.OldVintageCapital, prod = tot - r.StrandedVintage;   // 総量（国の平均が読む）と稼働の量（設備の収益が読む）
            popSum += pop; indPop += pop * tot;
            if (ReferenceEquals(r, w.Region)) capitalTot = tot;
            if (!(r.CapitalEnabled && r.InvestorPopIndex >= 0)) continue;
            // 設備の収益の持ち分＝1−ハードル÷粗の収益（粗の収益が正でないときは 0・0〜1 に収める）
            double techLev = System.Math.Max(0, w.TechProductivity(r) - 1.0);
            double sat = 1.0 + prod / c.IndProductivityScale;
            double gross = c.IndProductivityGain / (sat * sat) * (1.0 + c.IndTechLeverage * techLev);
            double hurdle = c.IndCapitalCost + c.CrowdingOutWeight * r.CrowdingPremium - c.EquityHeatEuphoria * r.FinancialHeat;
            double share = 0;
            if (gross > 0) { share = 1.0 - hurdle / gross; share = share < 0 ? 0 : share > 1 ? 1 : share; }
            double wt = w.StateInvestWeight(r);
            n++; eq += share; num += wt * share; wsum += wt;
        }
        double mean = popSum > 1e-9 ? indPop / popSum : capitalTot;
        double old = System.Math.Max(0, target - mean);
        double shareW = n == 0 ? 0 : wsum > 1e-9 ? num / wsum : eq / n;
        return new HdroomRow(mean, old, shareW, n, wsum, target * shareW);
    }

    /// <summary>CapitalMarket.Step の ret の行の直後：1 国 1 回。<paramref name="usedAbs"/>＝エンジンが使った余地（吸収を掛けた後）。</summary>
    internal static void HdroomRecord(IReadOnlyList<Simulation> nations, Coefficients cfg, int i, double absorb, double gate, double policyTerm, double usedAbs, double ret)
    {
        if (!Tg.Hdroom) return;
        if (!On) return;
        var w = nations[i].World;
        var key = nations[0].World.Diplomacy;
        if (!ReferenceEquals(key, _hdroomKey)) { _hdroomBuf = new(); _hdroomKey = key; }
        _hdroomBuf ??= new();
        var h = HdroomCount(w, cfg);
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        _hdroomBuf.Append(w.Year.ToString(ci)).Append('\t').Append(NameOf(w))
            .Append('\t').Append(HdroomR(cfg.CapitalIndTarget)).Append('\t').Append(HdroomR(h.MeanTotInd)).Append('\t').Append(HdroomR(h.Old))
            .Append('\t').Append(HdroomR(h.ShareW)).Append('\t').Append(h.Eligible.ToString(ci)).Append('\t').Append(HdroomR(h.WeightSum)).Append('\t').Append(HdroomR(h.New))
            .Append('\t').Append(HdroomR(absorb)).Append('\t').Append(HdroomR(gate)).Append('\t').Append(HdroomR(policyTerm))
            .Append('\t').Append(HdroomR(usedAbs)).Append('\t').Append(HdroomR(ret)).Append('\n');
    }

    /// <summary>四半期の末（<see cref="Quarter"/>）：溜めた行を追記する。</summary>
    static void HdroomTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.Hdroom) return;
        if (_hdroomBuf is null || _hdroomBuf.Length == 0) return;
        if (!ReferenceEquals(sim.Nations.Count > 0 ? sim.Nations[0].World.Diplomacy : null, _hdroomKey)) { _hdroomBuf.Clear(); return; }
        var sk = HdroomSinks.GetValue(sim, _ => new HdroomSink());
        sk.W ??= Open("hdroom", seed);
        if (!sk.Header) { sk.W.WriteLine(HdroomHeaderText); sk.Header = true; }
        var qs = q.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var line in _hdroomBuf.ToString().Split('\n', System.StringSplitOptions.RemoveEmptyEntries)) sk.W.WriteLine(qs + "\t" + line);
        _hdroomBuf.Clear();
    }

    /// <summary>試合の終わり（<see cref="Close"/>）：書き出しを閉じる。</summary>
    static void HdroomClose(MultiNationSim sim)
    {
        if (!Tg.Hdroom) return;
        if (HdroomSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
