using System.Runtime.CompilerServices;

namespace PriceOfBread.SimCore;

// (2054) 人口の年ごとの表（popyear_s）＝国×年に 1 行：年末の人口・飢えの層×月と人×月・出生・飢えの死・越境と国内の移り・人口 0 の州の数。
// 力学の値を 1 つも書かない・乱数を引かない・シミュの状態を足さない（蓄えは World と Region を鍵の弱い表＝セーブに載らない）・呼んだ行を鍵に持たない。
// 蓄えは自分の hook で積む（pop_s・popclose_s の蓄えは窓ごとに空になるので読まない＝どの表が選ばれても同じ列が出る）。
public static partial class Instruments
{
    internal const string PopYearHeaderText = "year\tnation\tquarters\tpopulationK\thungerLayerMonths\thungerPersonMonthsK\tbirthsK\tdeathsFamineK"
        + "\tcrossBorderInK\tcrossBorderOutK\tdomesticMoveInK\tdomesticMoveOutK\temptyRegions";

    internal sealed class PopYearAcc
    {
        public int Quarters;
        public double HungerLayerMonths, HungerPersonMonths, Births, DeathsFamine;
        public void Clear() { Quarters = 0; HungerLayerMonths = HungerPersonMonths = Births = DeathsFamine = 0; }
    }
    static readonly ConditionalWeakTable<World, PopYearAcc> PopYearAccs = new();
    static PopYearAcc PyOf(World w) => PopYearAccs.GetValue(w, _ => new PopYearAcc());
    /// <summary>番人（テスト）が蓄えを読むための口。</summary>
    internal static PopYearAcc PopYearAccOf(World w) => PyOf(w);

    /// <summary>州ごとの移りの蓄え：[0]＝越境の入り・[1]＝越境の出・[2]＝国内の入り・[3]＝国内の出（千人）。</summary>
    static readonly ConditionalWeakTable<Region, double[]> PopYearMoves = new();

    /// <summary>番人（テスト）が州の移りの蓄えを読むための口：[0]＝越境の入り・[1]＝越境の出・[2]＝国内の入り・[3]＝国内の出（無ければ 0 の配列）。</summary>
    internal static double[] PopYearMovesOf(Region r) => PopYearMoves.TryGetValue(r, out var m) ? (double[])m.Clone() : new double[4];

    /// <summary>州の人口の移し 1 件（読むだけ）。<paramref name="cross"/>＝越境。</summary>
    static void PyMove(Region src, Region dst, double k, bool cross)
    {
        if (!Tg.PopYear) return;
        if (!(k > 0)) return;   // 否定形＝NaN も弾く
        PopYearMoves.GetValue(src, _ => new double[4])[cross ? 1 : 3] += k;
        PopYearMoves.GetValue(dst, _ => new double[4])[cross ? 0 : 2] += k;
    }

    static void PyBirths(World w, double births) { if (Tg.PopYear) PyOf(w).Births += births; }
    static void PyFamine(World w, double d) { if (Tg.PopYear) PyOf(w).DeathsFamine += d; }

    /// <summary>月の決算の終わり（<see cref="MonthClose"/> の頭）：食の充足が 1 未満の層の数（層×月）とその人数（人×月）。</summary>
    static void PyMonth(World w)
    {
        if (!Tg.PopYear) return;
        var a = PyOf(w);
        foreach (var r in w.Regions) foreach (var p in r.Pops)
            if (p.FoodFill < 1.0) { a.HungerLayerMonths += 1; a.HungerPersonMonths += p.Size; }
    }

    /// <summary>助走の直後：蓄えを空にする。</summary>
    static void PopYearPhase(MultiNationSim sim, string time)
    {
        if (!Tg.PopYear || time != "warm") return;
        foreach (var n in sim.Nations)
        {
            PyOf(n.World).Clear();
            foreach (var r in n.World.Regions) if (PopYearMoves.TryGetValue(r, out var m)) Array.Clear(m);
        }
    }

    sealed class PopYearSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly ConditionalWeakTable<MultiNationSim, PopYearSink> PopYearSinks = new();

    /// <summary>四半期の末（World.Quarter が 1 に戻った国＝年が明けた国だけ 1 行・行の year は明ける前の年）。</summary>
    static void PopYearTable(MultiNationSim sim, ulong seed)
    {
        if (!Tg.PopYear) return;
        var sk = PopYearSinks.GetValue(sim, _ => new PopYearSink());
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var n in sim.Nations)
        {
            var w = n.World; var a = PyOf(w);
            a.Quarters++;
            if (w.Quarter != 1) continue;
            sk.W ??= Open("popyear", seed);
            if (!sk.Header) { sk.W.WriteLine(PopYearHeaderText); sk.Header = true; }
            double pop = 0, cbIn = 0, cbOut = 0, dIn = 0, dOut = 0; int empty = 0;
            foreach (var r in w.Regions)
            {
                double rp = 0; foreach (var p in r.Pops) rp += p.Size;
                pop += rp; if (!(rp >= 1e-9)) empty++;
                if (PopYearMoves.TryGetValue(r, out var m)) { cbIn += m[0]; cbOut += m[1]; dIn += m[2]; dOut += m[3]; Array.Clear(m); }
            }
            sk.W.WriteLine(string.Join('\t', (w.Year - 1).ToString(inv), NameOf(w), a.Quarters.ToString(inv), F(pop), F(a.HungerLayerMonths), F(a.HungerPersonMonths),
                F(a.Births), F(a.DeathsFamine), F(cbIn), F(cbOut), F(dIn), F(dOut), empty.ToString(inv)));
            a.Clear();
        }
    }

    /// <summary>試合の終わり：書き出しを閉じる。</summary>
    static void PopYearClose(MultiNationSim sim)
    {
        if (!Tg.PopYear) return;
        if (PopYearSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
