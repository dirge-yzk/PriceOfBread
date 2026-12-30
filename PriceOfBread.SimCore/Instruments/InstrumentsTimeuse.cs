namespace PriceOfBread.SimCore;

// (2414) c384led 時間の帳の表（timeuse_s）＝国×年×（本国・植民地）に 1 行：年末（月の決算の後）の農民・工場労働者・技師の、男・女・子・老の 1 週の時間
// （雇われ・自営・家事と自給・学校・仕事なし・休み）と、農民の行に州の地代のうち農民へ渡る割合。読むだけ（LaborSupply.TimeUseOf＝エンジンは読まない）・乱数を引かない・状態を足さない・呼んだ行を鍵に持たない。
// 層の平均は層の人数×その人の割合で重みを付ける（本国＝RegionTier が Colonial でない州・植民地＝Colonial の州）。
public static partial class Instruments
{
    static readonly string[] TuClasses = ["peasant", "worker", "engineer"];
    static readonly int[] TuClassIds = [PopClass.Peasant, PopClass.Worker, PopClass.Engineer];
    static readonly string[] TuWho = ["man", "woman", "child", "old"];
    static readonly string[] TuHours = ["employed", "self", "unpaid", "idle", "school", "rest"];

    internal static string TimeuseHeaderText { get; } = "year\tnation\tscope\tpeasantRentShare\t" + string.Join('\t',
        TuClasses.SelectMany(c => TuWho.SelectMany(w => TuHours.Select(h => c + "_" + w + "_" + h))));

    sealed class TimeuseSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MultiNationSim, TimeuseSink> TimeuseSinks = new();

    /// <summary>その人の 1 つの時間の表（男・女・子・老の順）。</summary>
    static LaborSupply.WeekTime TuPick(LaborSupply.TimeUse t, int who) => who switch { 0 => t.ManWork, 1 => t.WomanWork, 2 => t.Child, _ => t.Old };
    static double TuShare(LaborSupply.TimeUse t, int who) => who switch { 0 => t.ManWorkShare, 1 => t.WomanWorkShare, 2 => t.ChildShare, _ => t.ManOldShare + t.WomanOldShare };

    /// <summary>1 つの世界・1 つの範囲（植民地か本国）の行の文。人が居ない範囲は null。</summary>
    internal static string? TimeuseRow(World w, bool colonial)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var sum = new LaborSupply.WeekTime[3, 4]; var wt = new double[3, 4];
        MoneyPerMonth rentPeasant = default, rentAll = default; bool any = false;
        foreach (var r in w.Regions)
        {
            if ((r.Tier == RegionTier.Colonial) != colonial) continue;
            foreach (var p in r.Pops)
            {
                rentAll += p.LandRentPerMonth;
                if (p.ClassId == PopClass.Peasant) rentPeasant += p.LandRentPerMonth;
                int ci = Array.IndexOf(TuClassIds, p.ClassId);
                if (ci < 0 || !(p.Size > 0)) continue;
                var t = LaborSupply.TimeUseOf(w, r, p);
                if (t is null) continue;
                any = true;
                for (int k = 0; k < 4; k++) { double h = p.Size * TuShare(t, k); if (!(h > 0)) continue; sum[ci, k] += TuPick(t, k) * h; wt[ci, k] += h; }
            }
        }
        if (!any) return null;
        var cells = new List<string>
        {
            (w.Year - 1).ToString(inv), NameOf(w), colonial ? "colony" : "core", rentAll > default(MoneyPerMonth) ? F(rentPeasant / rentAll) : "nan"
        };
        for (int c = 0; c < 3; c++)
            for (int k = 0; k < 4; k++)
            {
                var m = wt[c, k] > 0 ? sum[c, k] * (1.0 / wt[c, k]) : default;
                bool has = wt[c, k] > 0;
                foreach (double v in new[] { m.Employed, m.SelfEmployed, m.Unpaid, m.Idle, m.School, m.Rest }) cells.Add(has ? F(v) : "nan");
            }
        return string.Join('\t', cells);
    }

    /// <summary>四半期の末（World.Quarter が 1 に戻った国＝年が明けた国だけ・行の year は明ける前の年）。</summary>
    static void TimeuseTable(MultiNationSim sim, ulong seed)
    {
        if (!Tg.Timeuse) return;
        var sk = TimeuseSinks.GetValue(sim, _ => new TimeuseSink());
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (w.Quarter != 1) continue;
            foreach (bool colonial in new[] { false, true })
            {
                string? row = TimeuseRow(w, colonial);
                if (row is null) continue;
                sk.W ??= Open("timeuse", seed);
                if (!sk.Header) { sk.W.WriteLine(TimeuseHeaderText); sk.Header = true; }
                sk.W.WriteLine(row);
            }
        }
    }

    /// <summary>試合の終わり：書き出しを閉じる。</summary>
    static void TimeuseClose(MultiNationSim sim)
    {
        if (!Tg.Timeuse) return;
        if (TimeuseSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
