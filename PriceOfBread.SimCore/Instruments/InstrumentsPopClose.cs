using System.Runtime.CompilerServices;

namespace PriceOfBread.SimCore;

// (1261) 州の人口の閉じ＝州×四半期で ΔP＝記帳した流入出＋出生−死亡 を並べ、残差を読む計器（popclose_s）。
// 力学の値を 1 つも書かない・乱数を引かない・シミュの状態を足さない（蓄えは Region を鍵の弱い表＝セーブに載らない）。
// 流れの量は自分の hook で積む（region_s の FlowOf は読まない＝region_s が選ばれなくても同じ列が出る）。
public static partial class Instruments
{
    /// <summary>州の人口を動かす口の種類（popclose_s の列）。兵の移し（Garrison）は <see cref="PopMove"/> を Military 側からも呼べる（gs の前提＝波130）。</summary>
    internal enum PopMoveKind { Migration = 0, CrossBorder = 1, Specialist = 2, Garrison = 3, ColonyMerge = 4 }

    internal const string PopCloseHeaderText = "quarter\tyear\tnation\tregion\ttier\tfresh\tprevPopulationK\tpopulationK\tdeltaPopulationK"
        + "\tmigrationInK\tmigrationOutK\tcrossBorderInK\tcrossBorderOutK\tspecialistInK\tspecialistOutK\tgarrisonInK\tgarrisonOutK\tcolonyMergeInK"
        + "\tbirthsK\tdeathsNormalK\tdeathsFamineK\tresidualK\tresidualPerPrev"
        + "\tkilledViolentK\tkilledOtherK\tresidualClosedK"   // (1316) 末尾の 3 列：死の記帳 KillPops（戦死・粛清＝暴力／疫病ほか）の量と、それも引いた残差
        + "\tshBaseDeathK\tshFamineDeathK\tshCouplesK\tshBirthsK\tshL";   // (1790) 末尾の 5 列：9-2 の影（K を残したまま、線 4 の死と線 2 の出生を盤面から計算して書くだけ）

    internal sealed class PopCloseAcc
    {
        public double Prev = double.NaN;
        public readonly double[] In = new double[5];
        public readonly double[] Out = new double[5];
        public double Births, DeathsNormal, DeathsFamine;
        public void Clear() { Array.Clear(In); Array.Clear(Out); Births = DeathsNormal = DeathsFamine = 0; }
    }
    static readonly ConditionalWeakTable<Region, PopCloseAcc> PopCloseAccs = new();
    static PopCloseAcc PopCloseOf(Region r) => PopCloseAccs.GetValue(r, _ => new PopCloseAcc());
    /// <summary>番人（テスト）が蓄えを読むための口。</summary>
    internal static PopCloseAcc PopCloseAccOf(Region r) => PopCloseOf(r);

    /// <summary>州の人口の移し 1 件（読むだけ）：src の州から dst の州へ k（千人）。片方が州でない（器から入る・州の外へ出る）ときは null。</summary>
    internal static void PopMove(PopMoveKind kind, Region? src, Region? dst, double k)
    {
        if (!Tg.PopClose) return;
        if (!(k > 0)) return;   // 否定形＝NaN も弾く
        if (src is not null) PopCloseOf(src).Out[(int)kind] += k;
        if (dst is not null) PopCloseOf(dst).In[(int)kind] += k;
    }

    /// <summary>DemographicStep の州のループの今の州（同じスレッドの中だけ＝国の月は別のスレッドで回りうる）。null＝州の外。</summary>
    [ThreadStatic] static Region? PopCloseCurRegion;

    /// <summary>DemographicStep の州のループの頭と終わり（読むだけ）：出生と死の hook（<see cref="DemoPop"/>・<see cref="DemoFamine"/>）を足す州。</summary>
    internal static void PopCloseRegion(Region? r) { if (Tg.PopClose) PopCloseCurRegion = r; MarryinRegion(r); }

    static void PopCloseDemoHere(double births, double deathsNormal, double deathsFamine)
    {
        if (Tg.PopClose && PopCloseCurRegion is { } pcr) PopCloseDemo(pcr, births, deathsNormal, deathsFamine);   // (1261) popclose_s
    }

    /// <summary>出生と死亡（<see cref="PopCloseDemoHere"/> の頭から・DemographicStep の州のループの中）。</summary>
    static void PopCloseDemo(Region r, double births, double deathsNormal, double deathsFamine)
    {
        var a = PopCloseOf(r); a.Births += births; a.DeathsNormal += deathsNormal; a.DeathsFamine += deathsFamine;
    }

    /// <summary>(1316) 死の記帳 <see cref="World.KillPops"/> の 1 件（読むだけ）：POP ごとに積む（州は四半期の末に州の POP の和で読む）。[0]＝暴力（戦死・粛清）・[1]＝それ以外（疫病ほか）。</summary>
    static readonly ConditionalWeakTable<Pop, double[]> PopKills = new();
    internal static void PopKilled(Pop p, double d, bool violent)
    {
        if (!Tg.PopClose) return;
        if (!(d > 0)) return;   // 否定形＝NaN も弾く
        PopKills.GetValue(p, _ => new double[2])[violent ? 0 : 1] += d;
    }

    static double PopCloseSize(Region r) { double s = 0; foreach (var p in r.Pops) s += p.Size; return s; }

    sealed class PopCloseSink { public System.IO.StreamWriter? W; public bool Header; public double L = double.NaN; }

    // (1790) 9-2 の影（出どころ＝k92_1211 design §2-5・§3 線 1・line0 §4-3 §5-3）。エンジンは読まない（定数は計器の中だけ）。
    // 都市の影は書かない・衛生の列は無い（el が衛生を動かす）・主食の充足の平滑 FoodFill（名簿 52）は読まず、層の Pop.FoodFill だけを読む。
    /// <summary>飢えの死の月の率の頭 h1（／月）：食 0 の生存が 1〜3 か月（design §2-5 の 2 点の①）。</summary>
    internal const double ShadowFamineH1 = 0.35;
    /// <summary>飢えの死の指数 k：アイルランド 1846〜51 年の超過の死から解いた 4.9（design §2-5）。</summary>
    internal const double ShadowFamineK = 4.9;
    /// <summary>開幕の影の基礎の死の的（年・人口あたり）＝線 4 の後の出生 35‰ − 年 5‰（line0 §5-3）。</summary>
    internal const double ShadowBaseDeathTarget = 0.030;
    const double ShadowMonthsPerQuarter = 3.0;
    /// <summary>年齢の重み（形だけが要る＝L が全体の水準を解く）。Pop.MortalityWeights は層の配置だけを読む純関数。</summary>
    static double[]? shadowAgeW;
    static double[] ShadowAgeWeights() => shadowAgeW ??= Pop.MortalityWeights(0.035);

    /// <summary>1 つの POP の「年齢の重み×割合」の和（基礎の死は L×この値×規模／年）。</summary>
    static double ShadowAgeLoad(Pop p)
    {
        var w = ShadowAgeWeights(); var ages = p.Ages; double s = 0;
        int n = Math.Min(w.Length, ages.Length);
        for (int k = 0; k < n; k++) s += w[k] * ages[k];
        return s;
    }

    /// <summary>影の飢えの死（千人・1 つの層の 1 四半期＝3 か月）＝規模×(1−exp(−h1×(1−充足)^k))。規模を越えない・門なし。</summary>
    internal static double ShadowFamineDeath(double size, double fill)
    {
        double def = 1.0 - fill;
        if (!(def > 0) || !(size > 0)) return 0;
        return size * (1.0 - DetMath.Exp(-ShadowFamineH1 * DetMath.Pow(def, ShadowFamineK))) * ShadowMonthsPerQuarter;
    }

    /// <summary>L の解：全ての州の開幕の影の基礎の死が人口×30‰ になる L（年率の係数）。</summary>
    internal static double ShadowSolveL(IEnumerable<Region> regions)
    {
        double pop = 0, load = 0;
        foreach (var r in regions) foreach (var p in r.Pops) { pop += p.Size; load += p.Size * ShadowAgeLoad(p); }
        return load > 0 ? ShadowBaseDeathTarget * pop / load : 0.0;
    }

    /// <summary>州の影（基礎の死・飢えの死・夫婦の鍵＝千人）。兵士の層の男は夫婦の鍵に入れない。</summary>
    internal static (double Base, double Famine, double Couples) ShadowOf(Region r, double L)
    {
        double load = 0, famine = 0, men = 0, women = 0;
        foreach (var p in r.Pops)
        {
            load += p.Size * ShadowAgeLoad(p);
            famine += ShadowFamineDeath(p.Size, p.FoodFill);
            if (!p.IsSoldier) men += p.Size * p.AgeShare(16, 50, 0);
            women += p.Size * p.AgeShare(16, 50, 1);
        }
        return (L * load * ShadowMonthsPerQuarter / 12.0, famine, 2.0 * Math.Min(women, men));
    }
    static readonly ConditionalWeakTable<MultiNationSim, PopCloseSink> PopCloseSinks = new();

    /// <summary>助走の直後（<see cref="Phase"/> の warm）：全ての州の前の人口を今の値にし、助走の間の積みを空にする。</summary>
    static void PopClosePhase(MultiNationSim sim, string time)
    {
        if (!Tg.PopClose || time != "warm") return;
        PopCloseSinks.GetValue(sim, _ => new PopCloseSink()).L = ShadowSolveL(sim.Nations.SelectMany(n => n.World.Regions));   // (1790) 助走の直後の盤面で L を 1 度解く
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) { var a = PopCloseOf(r); a.Prev = PopCloseSize(r); a.Clear(); foreach (var p in r.Pops) if (PopKills.TryGetValue(p, out var kk)) { kk[0] = 0; kk[1] = 0; } }
    }

    /// <summary>四半期の末：州ごとの行（前の四半期の末が無い州＝fresh は ΔP と残差が nan）。</summary>
    static void PopCloseTable(MultiNationSim sim, ulong seed, int q)
    {
        if (!Tg.PopClose) return;
        var sk = PopCloseSinks.GetValue(sim, _ => new PopCloseSink());
        sk.W ??= Open("popclose", seed);
        if (!sk.Header) { sk.W.WriteLine(PopCloseHeaderText); sk.Header = true; }
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        string I(int v) => v.ToString(inv);
        foreach (var n in sim.Nations)
        {
            var w = n.World; string nation = NameOf(w);
            if (double.IsNaN(sk.L)) sk.L = ShadowSolveL(sim.Nations.SelectMany(m => m.World.Regions));   // 助走の断面が無い時は最初の四半期の末で解く
            double natBirths = 0, natCouples = 0;   // (1790) 国の出生（hook が積んだ州の和）を夫婦の鍵の比で州へ配る
            foreach (var r0 in w.Regions) { natBirths += PopCloseOf(r0).Births; natCouples += ShadowOf(r0, sk.L).Couples; }
            foreach (var r in w.Regions)
            {
                var a = PopCloseOf(r);
                double pop = PopCloseSize(r);
                bool fresh = double.IsNaN(a.Prev);
                double inSum = 0, outSum = 0;
                for (int k = 0; k < a.In.Length; k++) { inSum += a.In[k]; outSum += a.Out[k]; }
                double delta = fresh ? double.NaN : pop - a.Prev;
                double resid = fresh ? double.NaN : delta - (inSum - outSum + a.Births - a.DeathsNormal - a.DeathsFamine);
                double killV = 0, killO = 0;
                foreach (var p in r.Pops) if (PopKills.TryGetValue(p, out var kk)) { killV += kk[0]; killO += kk[1]; kk[0] = 0; kk[1] = 0; }
                var sh = ShadowOf(r, sk.L);
                double shBirths = natCouples > 0 ? natBirths * sh.Couples / natCouples : 0.0;
                double rate = fresh || !(a.Prev > 1e-9) ? double.NaN : Math.Abs(resid) / a.Prev;
                sk.W.WriteLine(string.Join('\t', I(q), I(w.Year), nation, r.Name, r.Tier.ToString(), fresh ? "1" : "0", F(a.Prev), F(pop), F(delta),
                    F(a.In[0]), F(a.Out[0]), F(a.In[1]), F(a.Out[1]), F(a.In[2]), F(a.Out[2]), F(a.In[3]), F(a.Out[3]), F(a.In[4]),
                    F(a.Births), F(a.DeathsNormal), F(a.DeathsFamine), F(resid), F(rate), F(killV), F(killO), F(fresh ? double.NaN : resid + killV + killO),
                    F(sh.Base), F(sh.Famine), F(sh.Couples), F(shBirths), F(sk.L)));
                a.Prev = pop; a.Clear();
            }
        }
    }

    /// <summary>試合の終わり（<see cref="Close"/>）：書き出しを閉じる。</summary>
    static void PopCloseClose(MultiNationSim sim)
    {
        if (!Tg.PopClose) return;
        if (PopCloseSinks.TryGetValue(sim, out var sk)) { sk.W?.Dispose(); sk.W = null; }
    }
}
