using System.Runtime.CompilerServices;

namespace PriceOfBread.SimCore;

// (2196) 結婚の入りの材料の表（marryin_s）＝州×階級×年に 1 行（12 か月の和）。助走の後から。設計 root1222_popcore.md §5〈線 0〉。
// 力学の値を 1 つも書かない・乱数を引かない・シミュの状態を足さない（蓄えは Region と World を鍵の弱い表＝セーブに載らない）・呼んだ行を鍵に持たない。エンジンは読まない。
// 3c の 3 は解きの足場（線 3 の時に本体の m へ替える）。人数 0 で出生も 0 の行は書かない。
// 行の欄は層（Pop）ごとの月の値を足す＝同じ階級の層が州に 2 つ以上あれば和（人数の和・稼ぎの和・農村の人・耕地・充足の和も層ごとに足す）。
public static partial class Instruments
{
    internal const double MarryinFootingB = 3.0;   // 解きの足場の b（線 3 で本体の m に替える）

    internal const string MarryinHeaderText = "year\tnation\tprovince\ttier\tclass\tmonths\tpopSumK\tmen15to50SumK\twomen15to50SumK\tbirthsK\tdeathsNormalK"
        + "\tearnedSum\tsubsistenceValueSum\tcSum\tmFootingFertileSumK\truralPopSumK\tarableSum\tfoodFillSum\trecoveringMonths";

    internal sealed class MarryinCell
    {
        public int Months;
        public double PopSum, Men, Women, Births, DeathsNormal, Earned, Subsistence, C, MFertile, Rural, Arable, Fill;
        public bool Any => Months > 0 || Births != 0 || DeathsNormal != 0;
        public void Clear() { Months = 0; PopSum = Men = Women = Births = DeathsNormal = Earned = Subsistence = C = MFertile = Rural = Arable = Fill = 0; }
    }

    internal sealed class MarryinNat { public int Quarters, RecoveringMonths; }

    static readonly ConditionalWeakTable<Region, MarryinCell[]> MarryinCells = new();
    static readonly ConditionalWeakTable<World, MarryinNat> MarryinNats = new();
    [ThreadStatic] static Region? MarryinCurRegion;

    static MarryinCell[] MyCellsOf(Region r) => MarryinCells.GetValue(r, _ => { var a = new MarryinCell[NC]; for (int i = 0; i < a.Length; i++) a[i] = new MarryinCell(); return a; });
    static MarryinNat MyNatOf(World w) => MarryinNats.GetValue(w, _ => new MarryinNat());
    /// <summary>番人（テスト）が蓄えを読むための口。</summary>
    internal static MarryinCell[] MarryinCellsOf(Region r) => MyCellsOf(r);
    internal static MarryinNat MarryinNatOf(World w) => MyNatOf(w);

    /// <summary>州の主食 1 人 1 か月の費用 c＝（主食の BaseNeed×Nutrition の和＝データから取る・約 1.1）×min(値段÷Nutrition)。除き方は <see cref="MinimumWageFloor.BasketPerPerson"/> と同じ（主食・BaseNeed＞0・LastDemand＞0・値段＞0）にさらに Nutrition＞0。1 つも無ければ 0。
    /// 読み手はこの表だけ（線 3 で本体の m へ移す）。</summary>
    internal static double MarryinStapleCost(Region r)
    {
        double need = 0, minUnit = double.PositiveInfinity;
        foreach (var g in r.Goods)
        {
            if (!MinimumWageFloor.InBasket(MinimumWageLaw.Subsistence, g.Tier)) continue;
            if (!(g.BaseNeed > 0) || !(g.Nutrition > 0) || g.Id < 0 || g.Id >= r.Markets.Length) continue;
            var m = r.Markets[g.Id];
            if (!(m.LastDemand > 0)) continue;
            double px = m.Price;
            if (!(px > 0)) continue;
            need += g.BaseNeed * g.Nutrition;
            double unit = px / g.Nutrition;
            if (unit < minUnit) minUnit = unit;
        }
        return need > 0 && !double.IsPositiveInfinity(minUnit) ? need * minUnit : 0.0;
    }

    /// <summary>DemographicStep の州のループの今の州（<see cref="PopCloseRegion"/> から）。</summary>
    static void MarryinRegion(Region? r) { if (Tg.Marryin) MarryinCurRegion = r; }

    /// <summary>層ごとの出生と平常の死（<see cref="DemoPop"/> の中から）。</summary>
    static void MarryinDemo(Pop p, double births, double deaths)
    {
        if (!Tg.Marryin || MarryinCurRegion is not { } r) return;
        var c = MyCellsOf(r)[ClsId(p)]; c.Births += births; c.DeathsNormal += deaths;
    }

    /// <summary>国×月（<see cref="DemoMonth"/> の中から）：回復期の月。</summary>
    static void MarryinNatMonth(World w, bool recovering) { if (Tg.Marryin && recovering) MyNatOf(w).RecoveringMonths++; }

    /// <summary>月の決算の終わり（<see cref="MonthClose"/> の頭）：層ごとに人数・15〜50 歳の男女・締めた先月の稼ぎ（m の足場が読む LivingIncomePerHead と同じ欄）・自給の値打ち・c・m の足場・農村の人・耕地・充足を足す。</summary>
    internal static void MarryinMonth(World w)
    {
        if (!Tg.Marryin) return;
        foreach (var r in w.Regions)
        {
            double c = MarryinStapleCost(r), rural = r.SumRuralPopulation();
            var cells = MyCellsOf(r);
            foreach (var p in r.Pops)
            {
                var cell = cells[ClsId(p)];
                double men = p.Size > 0 ? p.Size * p.AgeShare(15, 50, 0) : 0, women = p.Size > 0 ? p.Size * p.AgeShare(15, 50, 1) : 0;
                double inc = Meritocracy.LivingIncomePerHead(p), den = inc + MarryinFootingB * c;
                cell.Months++; cell.PopSum += p.Size; cell.Men += men; cell.Women += women;
                cell.Earned += Meritocracy.SettledEarned(p); cell.Subsistence += p.SubsistenceValuePerMonth.Value;
                cell.C += c; cell.MFertile += den > 0 ? inc / den * (men + women) : 0.0;
                cell.Rural += rural; cell.Arable += r.ArableLand; cell.Fill += p.FoodFill;
            }
        }
    }

    /// <summary>助走の直後：蓄えを空にする。</summary>
    static void MarryinPhase(MultiNationSim sim, string time)
    {
        if (!Tg.Marryin || time != "warm") return;
        foreach (var n in sim.Nations)
        {
            var nat = MyNatOf(n.World); nat.Quarters = 0; nat.RecoveringMonths = 0;
            foreach (var r in n.World.Regions) if (MarryinCells.TryGetValue(r, out var a)) foreach (var c in a) c.Clear();
        }
    }

    sealed class MarryinSink { public System.IO.StreamWriter? W; public bool Header; }
    static readonly ConditionalWeakTable<MultiNationSim, MarryinSink> MarryinSinks = new();

    /// <summary>四半期の末（World.Quarter が 1 に戻った国＝年が明けた国だけ・行の year は明ける前の年）。</summary>
    static void MarryinTable(MultiNationSim sim, ulong seed)
    {
        if (!Tg.Marryin) return;
        var sk = MarryinSinks.GetValue(sim, _ => new MarryinSink());
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var n in sim.Nations)
        {
            var w = n.World; var nat = MyNatOf(w);
            nat.Quarters++;
            if (w.Quarter != 1) continue;
            string year = (w.Year - 1).ToString(inv), nation = NameOf(w), rec = nat.RecoveringMonths.ToString(inv);
            foreach (var r in w.Regions)
            {
                if (!MarryinCells.TryGetValue(r, out var cells)) continue;
                for (int k = 0; k < cells.Length; k++)
                {
                    var c = cells[k];
                    if (c.Any)
                    {
                        sk.W ??= Open("marryin", seed);
                        if (!sk.Header) { sk.W.WriteLine(MarryinHeaderText); sk.Header = true; }
                        sk.W.WriteLine(string.Join('\t', year, nation, r.Name, r.Tier.ToString(), k.ToString(inv), c.Months.ToString(inv), F(c.PopSum), F(c.Men), F(c.Women), F(c.Births), F(c.DeathsNormal),
                            F(c.Earned), F(c.Subsistence), F(c.C), F(c.MFertile), F(c.Rural), F(c.Arable), F(c.Fill), rec));
                    }
                    c.Clear();
                }
            }
            nat.RecoveringMonths = 0;
        }
    }

    /// <summary>試合の終わり：書き出しを閉じる。</summary>
    static void MarryinClose(MultiNationSim sim)
    {
        if (!Tg.Marryin) return;
        if (MarryinSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
