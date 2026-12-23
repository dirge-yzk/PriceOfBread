using System.Runtime.CompilerServices;

namespace PriceOfBread.SimCore;

// (2224) 農場の土地の表（farmslot_s）＝州×作物×年に 1 行（12 か月の平均の産出）。設計 root1222_farmslot.md 版 4 §4〈線 1〉。
// 書くのは、州の耕地（places.json の arable＝HYDE 3.3・窓 1950 年・州ごとの年の和の最大）・農村の人・産出・行の表（名・取れ高・手間・印）と、産出を行の取れ高で割っただけの面積まで。
// 配りの式に依る列（自給の面積・換金の面積・集約の割合・スロット・地主の受け取りなど）は入れない（線 2 の時に足す）。
// 力学の値を 1 つも書かない・乱数を引かない・シミュの状態を足さない（蓄えは Region を鍵の弱い表＝セーブに載らない）・呼んだ行を鍵に持たない。エンジンは読まない。
// 産出は Producer.MadeOutput（千単位/月＝人口の K と同じ刻み）。要る面積（千 ha）＝月の産出×12÷1 ha の年の取れ高（行の表）。
public static partial class Instruments
{
    /// <summary>行の表の 1 行。Yield＝1 ha の年の取れ高（単位）・Labor＝1 ha の手間（人月/月＝設計 §2-2 の手間）・Src＝取れ高の出どころ（史料／仮）。麦集約の手間は置き（仮）。</summary>
    internal sealed record FarmslotRow(string Name, double Yield, double Labor, string Src);

    static readonly FarmslotRow[] FsWheat = [new("麦 粗放", 40, 0.75, "史料"), new("麦 集約", 80, 1.25, "仮")];
    static readonly FarmslotRow[] FsRice = [new("米 粗放", 65, 1.75, "史料"), new("米 集約", 150, 2.75, "史料")];
    static readonly FarmslotRow[] FsVeg = [new("野菜", 90, 0.75, "史料")];
    static readonly FarmslotRow[] FsPotato = [new("ジャガイモ", 100, 0.75, "史料")];
    static readonly FarmslotRow[] FsMaize = [new("トウモロコシ", 90, 0.75, "史料")];
    static readonly FarmslotRow[] FsCash = [new("換金作物", 40, 0.75, "仮")];

    /// <summary>作物の名から行の表（1〜2 行）。麦・米・野菜・じゃがいも・とうもろこし以外の作物は換金作物の 1 行。</summary>
    internal static FarmslotRow[] FarmslotRowsOf(string goodName) => goodName switch
    {
        "麦" => FsWheat,
        "米" => FsRice,
        "野菜" => FsVeg,
        "ジャガイモ" => FsPotato,
        "トウモロコシ" => FsMaize,
        _ => FsCash,
    };

    /// <summary>産出（千単位/月）を行の取れ高で割っただけの面積（千 ha）＝月の産出×12÷取れ高。取れ高が 0 以下なら 0。</summary>
    internal static double FarmslotAreaKha(double outputKPerMonth, double yield) => yield > 0 ? outputKPerMonth * 12.0 / yield : 0.0;

    internal const string FarmslotHeaderText = "year\tnation\tprovince\tcrop\tmonths\truralPopAvgK\toutputKPerMonth\tarableKha\tarableGameLand"
        + "\trow1\tyield1\tlabor1\tsrc1\tarea1Kha\trow2\tyield2\tlabor2\tsrc2\tarea2Kha";

    internal sealed class FarmslotCell
    {
        public int Months;
        public double Rural;
        public double[] Out = new double[FarmslotCrops.Length];
        public bool Any => Months > 0;
        public void Clear() { Months = 0; Rural = 0; System.Array.Clear(Out); }
    }

    /// <summary>作物の財の番号（昇順）。</summary>
    internal static readonly int[] FarmslotCrops = BuildFarmslotCrops();
    static int[] BuildFarmslotCrops()
    {
        var l = new List<int>();
        for (int i = 0; i < Catalog.Goods.Length; i++) if (Catalog.IsCrop(i)) l.Add(i);
        return l.ToArray();
    }

    static readonly ConditionalWeakTable<Region, FarmslotCell> FarmslotCells = new();
    static FarmslotCell FsCellOf(Region r) => FarmslotCells.GetValue(r, _ => new FarmslotCell());
    /// <summary>番人（テスト）が蓄えを読むための口。</summary>
    internal static FarmslotCell FarmslotCellOf(Region r) => FsCellOf(r);
    [ThreadStatic] static int[]? FsIdx;   // 財の番号→作物の並びの位置（−1＝作物でない）

    static int[] FsIndex()
    {
        if (FsIdx is { } a) return a;
        a = new int[Catalog.Goods.Length]; System.Array.Fill(a, -1);
        for (int k = 0; k < FarmslotCrops.Length; k++) a[FarmslotCrops[k]] = k;
        return FsIdx = a;
    }

    /// <summary>月の決算の終わり（<see cref="MonthClose"/> の頭）：州ごとに月数・農村の人・作物ごとの作った量を足す。</summary>
    internal static void FarmslotMonth(World w)
    {
        if (!Tg.Farmslot) return;
        var idx = FsIndex();
        foreach (var r in w.Regions)
        {
            var c = FsCellOf(r);
            c.Months++; c.Rural += r.SumRuralPopulation();
            foreach (var p in r.Producers)
            {
                if ((uint)p.GoodId >= (uint)idx.Length) continue;
                int k = idx[p.GoodId];
                if (k >= 0) c.Out[k] += p.MadeOutput;
            }
        }
    }

    /// <summary>助走の直後：蓄えを空にする。</summary>
    static void FarmslotPhase(MultiNationSim sim, string time)
    {
        if (!Tg.Farmslot || time != "warm") return;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) if (FarmslotCells.TryGetValue(r, out var c)) c.Clear();
    }

    sealed class FarmslotSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly ConditionalWeakTable<MultiNationSim, FarmslotSink> FarmslotSinks = new();

    /// <summary>四半期の末（World.Quarter が 1 に戻った国＝年が明けた国だけ・行の year は明ける前の年）。産出が 0 の作物の行は書かない。</summary>
    static void FarmslotTable(MultiNationSim sim, ulong seed)
    {
        if (!Tg.Farmslot) return;
        var sk = FarmslotSinks.GetValue(sim, _ => new FarmslotSink());
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (w.Quarter != 1) continue;
            string year = (w.Year - 1).ToString(inv), nation = NameOf(w);
            foreach (var r in w.Regions)
            {
                if (!FarmslotCells.TryGetValue(r, out var c)) continue;
                if (c.Any)
                {
                    double arable = Places.ArableHaOf(r.Name) / 1000.0;
                    for (int k = 0; k < FarmslotCrops.Length; k++)
                    {
                        if (!(c.Out[k] > 0)) continue;
                        var good = Catalog.Goods[FarmslotCrops[k]];
                        double outM = c.Out[k] / c.Months;
                        var rows = FarmslotRowsOf(good.Name);
                        sk.W ??= Open("farmslot", seed);
                        if (!sk.Header) { sk.W.WriteLine(FarmslotHeaderText); sk.Header = true; }
                        string Row(int i) => i < rows.Length
                            ? string.Join('\t', rows[i].Name, F(rows[i].Yield), F(rows[i].Labor), rows[i].Src, F(FarmslotAreaKha(outM, rows[i].Yield)))
                            : "\t\t\t\t";
                        sk.W.WriteLine(string.Join('\t', year, nation, r.Name, good.Name, c.Months.ToString(inv), F(c.Rural / c.Months), F(outM), F(arable), F(r.ArableLand), Row(0), Row(1)));
                    }
                }
                c.Clear();
            }
        }
    }

    /// <summary>試合の終わり：書き出しを閉じる。</summary>
    static void FarmslotClose(MultiNationSim sim)
    {
        if (!Tg.Farmslot) return;
        if (FarmslotSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
