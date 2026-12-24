using System.Collections.Generic;
using System.Runtime.CompilerServices;
namespace PriceOfBread.SimCore;

// (2250) c348ag 計器 artfam_s：職人の月初めの手持ち b・安い食の費用 cMin・その月の稼ぎ（赤字は負のまま）・月末の貯金・充足・飢えの死を、州×月×職人の 1 行に並べる（読むだけ）。
// b と cMin はエンジンの値（StapleTwoTierHead の層のループ）を受け取るだけで、式を写さない。稼ぎと貯金は精算（SettleMonth）の後の層の値。飢えの死は既にある受け口 DemoFamine から。
// 力学の値を書かない・乱数を引かない・エンジンの欄を足さない（置き場は ConditionalWeakTable だけ）。助走の月は開かない。計器を切った走りでは呼ばれない（呼び口は Instruments.On の内）。
// 行は月の頭で前の月を閉じて貯め、四半期の末（ArtfamFold）に書く。行の月は World.Tick（経済と人口動態は同じ Tick の内）で見分ける。
public static partial class Instruments
{
    internal const string ArtfamHeaderText = "year\tquarter\ttick\tnation\tregion\ttier\tartisanK\tb\tcMin\tcheapUnit\tmNeed\tearned\tpaid\tsavingsEnd\tfoodFill\tneedFill\tfamineDeaths";

    internal struct ArtfamRow
    {
        public long Tick; public int Year; public double Size, B, CMin, CheapUnit, MNeed, Earned, Paid, SavingsEnd, FoodFill, NeedFill, Famine;
    }

    sealed class ArtfamAcc { public readonly List<ArtfamRow> Rows = new(); public ArtfamRow Cur; public bool Open, Headed, Settled; public Pop? Artisan; }
    static readonly ConditionalWeakTable<Region, ArtfamAcc> ArtfamAccs = new();
    static readonly ConditionalWeakTable<Pop, ArtfamAcc> ArtfamByPop = new();

    static void ArtfamClose(ArtfamAcc a) { if (a.Open && a.Settled) a.Rows.Add(a.Cur); a.Open = false; a.Settled = false; a.Headed = false; }

    /// <summary>州の月の頭（主食の頭の後）：前の月の行を閉じ、この月の行を開く。職人の層が無い州・人の居ない層・助走の月は開かない。</summary>
    internal static void ArtfamMonth(World w, Region r)
    {
        if (!Wants("artfam_s")) return;
        int k = r.ArtisanPopIndex;
        var a = ArtfamAccs.GetValue(r, static _ => new ArtfamAcc());
        ArtfamClose(a);
        if (w.WarmupFrozen || (uint)k >= (uint)r.Pops.Count) return;
        var p = r.Pops[k];
        if (!(p.Size > 0)) return;   // 人の居ない層（開幕の植民地格の州の職人）は行にしない
        if (!ReferenceEquals(a.Artisan, p)) { a.Artisan = p; ArtfamByPop.AddOrUpdate(p, a); }
        a.Open = true; a.Cur = new ArtfamRow { Tick = w.Tick, Year = w.Year };
    }

    /// <summary>主食の頭の層のループから：エンジンの月初の手持ち b と安い食の費用 cMin（と単価・必要）を受け取る。</summary>
    internal static void ArtfamHead(Region r, Pop p, double mNeed, double b, double cMin, double cUnit)
    {
        if (!ArtfamAccs.TryGetValue(r, out var a) || !a.Open || !ReferenceEquals(a.Artisan, p)) return;
        a.Cur.B = b; a.Cur.CMin = cMin; a.Cur.CheapUnit = cUnit; a.Cur.MNeed = mNeed; a.Headed = true;
    }

    /// <summary>精算（SettleMonth）の後：その月の稼ぎ（負のまま）・払い・月末の貯金・充足。</summary>
    internal static void ArtfamSettle(Region r)
    {
        if (!ArtfamAccs.TryGetValue(r, out var a) || !a.Open || !a.Headed || a.Artisan is not { } p) return;
        a.Cur.Size = p.Size; a.Cur.Earned = p.EarnedPerMonth.Value; a.Cur.Paid = p.PaidPerMonth.Value; a.Cur.SavingsEnd = p.Savings.Value;
        a.Cur.FoodFill = p.FoodFill; a.Cur.NeedFill = p.NeedFill; a.Settled = true;
    }

    /// <summary>飢えの死（DemoFamine の中から）：その月の行の職人の層だけ。</summary>
    internal static void ArtfamFamine(World w, Pop p, double d)
    {
        if (!ArtfamByPop.TryGetValue(p, out var a) || !a.Open || !a.Settled || a.Cur.Tick != w.Tick) return;
        a.Cur.Famine += d;
    }

    /// <summary>試験の口：州の閉じた行（月の頭で閉じた物）＋開いている今の月の行。</summary>
    internal static List<ArtfamRow>? ArtfamRaw(Region r)
    {
        if (!ArtfamAccs.TryGetValue(r, out var a)) return null;
        var l = new List<ArtfamRow>(a.Rows); if (a.Open && a.Settled) l.Add(a.Cur); return l;
    }

    static void ArtfamFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Wants("artfam_s")) return;
        string I(long x) => x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var r in w.Regions)
        {
            if (!ArtfamAccs.TryGetValue(r, out var a)) continue;
            ArtfamClose(a);
            if (a.Rows.Count == 0) continue;
            sk.Artfam ??= Open("artfam", seed);
            if (!sk.ArtfamHeader) { sk.Artfam.WriteLine(ArtfamHeaderText); sk.ArtfamHeader = true; }
            string nation = NameOf(w), tier = r.Tier.ToString();
            foreach (var x in a.Rows)
                sk.Artfam.WriteLine(string.Join('\t', I(x.Year), I(q), I(x.Tick), nation, r.Name, tier, F(x.Size), F(x.B), F(x.CMin), F(x.CheapUnit), F(x.MNeed),
                    F(x.Earned), F(x.Paid), F(x.SavingsEnd), F(x.FoodFill), F(x.NeedFill), F(x.Famine)));
            a.Rows.Clear();
        }
    }
}
