using System.Collections.Generic;
namespace PriceOfBread.SimCore;

// 計器 hdroom_s（国×CapitalMarket.Step の呼び＝四半期に 1 回）：AI と外国の資本が読む〈工場の儲けの信号〉の中身。読むだけ＝力学の値を 1 つも書かない・乱数を引かない・新しい状態を作らない。
// 線 fx/investsignal で列を作り替えた（旧の列＝工業化度の目標との差と、工業化度の飽和とハードルの式の写し）。
// 列：gains・losses・est・value＝民間の取り分の儲けの和・損の和・まだ無い工場の見込み（自国の通貨の月の額）・スロットの値打ち（自国の通貨）／holdMonth・wearMonth＝国債の利回りと傷みの月の率／
//   credit＝儲けのうち受け取れると見る割合・facRate＝工場の手取りの率（1 年）・policyTerm＝政策金利の分・ret＝外国の資本が比べる率（facRate＋policyTerm）／
//   allGains・allLosses・allNet・allEst・allValue＝国の分も合わせた工場の全部・pull＝AI の信号（0〜1）・inviteFrac＝今の技師の招聘の率・stance と uMod〜uMil＝同じ盤面で AI の方針の選び（UtilityAgent.ChooseStance・読むだけ）が返す方針と 5 つの点・doctrine＝その点に掛かる倍を決める教義（点のうち信号の分を割り出すのに要る）。
public static partial class Instruments
{
    internal const string HdroomHeaderText = "quarter\tyear\tnation\tgains\tlosses\test\tvalue\tholdMonth\twearMonth\tcredit\tfacRate\tpolicyTerm\tret"
        + "\tallGains\tallLosses\tallNet\tallEst\tallValue\tpull\tinviteFrac\tstance\tdoctrine\tuMod\tuInd\tuWel\tuFis\tuMil";

    [System.ThreadStatic] static System.Text.StringBuilder? _hdroomBuf;
    [System.ThreadStatic] static object? _hdroomKey;
    sealed class HdroomSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, HdroomSink> HdroomSinks = new();

    static string HdroomR(double v) => v.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>CapitalMarket.Step の ret の行の直後：1 国 1 回。<paramref name="fac"/>・<paramref name="credit"/>・<paramref name="facRate"/>・<paramref name="draw"/>・<paramref name="ret"/>＝エンジンが使った値。</summary>
    internal static void HdroomRecord(IReadOnlyList<Simulation> nations, int i, in World.FactoryReturn fac, double credit, double facRate, double draw, double ret)
    {
        if (!Tg.Hdroom) return;
        if (!On) return;
        var w = nations[i].World;
        var key = nations[0].World.Diplomacy;
        if (!ReferenceEquals(key, _hdroomKey)) { _hdroomBuf = new(); _hdroomKey = key; }
        _hdroomBuf ??= new();
        var all = w.FactoryReturns(false);
        _hdroomBuf.Append(w.Year.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(NameOf(w));
        foreach (double v in (System.ReadOnlySpan<double>)[fac.Gains, fac.Losses, fac.Est, fac.Worth, fac.Hold, fac.Wear, credit, facRate, draw, ret, all.Gains, all.Losses, all.NetGain, all.Est, all.Worth, all.Pull, w.EngineerInviteFrac])
            _hdroomBuf.Append('\t').Append(HdroomR(v));
        var stance = UtilityAgent.ChooseStance(w, out var u);
        _hdroomBuf.Append('\t').Append(stance.ToString()).Append('\t').Append(UtilityAgent.DoctrineFrom(w).ToString());
        foreach (double v in (System.ReadOnlySpan<double>)[u.UMod, u.UInd, u.UWel, u.UFis, u.UMil]) _hdroomBuf.Append('\t').Append(HdroomR(v));
        _hdroomBuf.Append('\n');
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
