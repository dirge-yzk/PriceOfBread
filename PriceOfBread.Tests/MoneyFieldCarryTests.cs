using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>州が国を替える時（<see cref="Territory.TransferRegion"/>）と人の層を分ける時（<see cref="Pop.Blend"/>）の、欄の漏れの番人。
/// 欄は反射でたどる＝新しい欄を足して書き忘れると、どこにも登録しなくても赤。今ある漏れは名簿に欄の名で固定し、直した欄の行が残っていても赤＝名簿は減るだけ。
/// 穴：新しく足した裸の小数（double）のお金の欄は、盤①では止まらない（型を付ければ止まる）。</summary>
public class MoneyFieldCarryTests
{
    /// <summary>盤①の今の漏れ＝換算されず、前の国の通貨の数のまま受け手の国へ入る欄。</summary>
    private static readonly string[] KnownNotConverted =
    [
        "Pop.LastEarnedPerMonth", "Pop.EarnedPerMonth", "Pop.PaidPerMonth", "Pop.LandRentPerMonth", "Pop.LandTaxBasisAdjPerMonth",
        "Pop.IndustrialRentPerMonth", "Pop.SubsistenceValuePerMonth",
        "Market.Price", "Market.ReservationWage", "Producer.LastRevenue", "Producer.LastCost", "Producer.ConstructionPayPerDay", "Region.StateSpent",
    ];

    /// <summary>盤②の今の漏れ＝移った人の分が送り手に残り、受け手へ届かない欄（お金の流れ 7 つと、月をまたいで残る記憶と基準）。</summary>
    private static readonly string[] KnownNotCarried =
    [
        "Pop.LastEarnedPerMonth", "Pop.EarnedPerMonth", "Pop.PaidPerMonth", "Pop.LandRentPerMonth", "Pop.LandTaxBasisAdjPerMonth",
        "Pop.IndustrialRentPerMonth", "Pop.SubsistenceValuePerMonth",
        "Pop.LivingRef", "Pop.FoodRef", "Pop.SchoolingConvStock", "Pop.UnemploymentEma", "Pop.InitialFertileShare", "Pop.MilitiaShare",
    ];

    /// <summary>盤②で運ばなくてよい欄＝月ごとに書き直す作業の欄（月をまたぐ記憶をここへ入れない）。</summary>
    private static readonly string[] MonthlyWork =
    [
        "Pop.SubsistenceShare", "Pop.EducationFill", "Pop.LastEducationFill", "Pop.HealthFill", "Pop.NewsFill", "Pop.RadioFill",
        "Pop.UnemploymentRate", "Pop.ChildLaborRate", "Pop.MilLoss", "Pop.MilFamine", "Pop.RemainingBudget",
        "Pop.GoodDemand", "Pop.GoodNeed", "Pop.NeedMet", "Pop.NeedTotal", "Pop.FoodMet", "Pop.FoodNeed",
    ];

    /// <summary>型の付いていないお金の欄（名で挙げる）。</summary>
    private static readonly (Type Owner, string Field)[] BareMoney =
    [
        (typeof(Market), nameof(Market.Price)), (typeof(Market), nameof(Market.ReservationWage)),
        (typeof(Producer), nameof(Producer.LastRevenue)), (typeof(Producer), nameof(Producer.LastCost)),
        (typeof(Producer), nameof(Producer.ConstructionPayPerDay)), (typeof(Region), nameof(Region.StateSpent)),
    ];

    [Fact]
    public void 州が国を替えるとお金の欄は全て受け手の通貨へ換算されるか0になる()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        uk.ExchangeRate = 1.0; fr.ExchangeRate = 0.5;   // 受け手の名目は 2 倍
        var r = uk.Regions[1];
        var rows = new List<(string Name, object Owner, FieldInfo F, double[] Before)>();
        int k = 0;
        void Put(object o)
        {
            foreach (var f in Fields(o.GetType()))
                if (IsMoney(f) || BareMoney.Contains((o.GetType(), f.Name)))
                    rows.Add((NameOf(f), o, f, Fill(o, f, () => 1.0 + 0.37 * ++k)));
        }
        Put(r);
        foreach (var p in r.Pops) Put(p);
        foreach (var p in r.Producers) Put(p);
        foreach (var m in r.Markets) Put(m);
        var mc = r.Producers.Select(p => p.MarginalCost).ToArray();

        Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);

        var bad = new Dictionary<string, string>();
        foreach (var (name, o, f, before) in rows)
        {
            var after = Read(o, f, before.Length);
            for (int i = 0; i < before.Length; i++)
                if (!Near(after[i], 2 * before[i]) && after[i] != 0) { bad.TryAdd(name, $"{name}：前 {before[i]:R} → 後 {after[i]:R}（正しいのは {2 * before[i]:R} か 0）"); break; }
        }
        CheckRoster("盤①（州が国を替える）", bad, KnownNotConverted);
        Assert.Equal(mc, r.Producers.Select(p => p.MarginalCost));   // 自己費用は参照価格の単位（読む所で国の物価水準を掛ける＝EconomyStep.MineralSelfCost）＝換算すると二重になる
    }

    [Fact]
    public void 人の層を半分移すと全ての数の欄は両方とも半分か両方とも元の値になる()
    {
        var from = new Pop(); var to = new Pop();
        var rows = new List<(FieldInfo F, double[] Before)>();
        int k = 0;
        foreach (var f in Fields(typeof(Pop)))
        {
            if (!IsNumber(f)) continue;
            var before = Fill(from, f, () => 0.1 + 0.0037 * ++k);   // 0〜1 の内（割合の欄の値域）
            if (f.Name == nameof(Pop.Ages) || f.Name == nameof(Pop.IdeologyShares))   // 和が 1 の構成
            {
                double sum = before.Sum(); int i = 0;
                before = Fill(from, f, () => before[i++] / sum);
            }
            rows.Add((f, before));
        }
        Assert.True(k < 240, "盤の値が 1 を超えた");
        to.Size = 0;

        Assert.Equal(from.Size / 2, Pop.Blend(from, to, from.Size / 2));

        var bad = new Dictionary<string, string>();
        foreach (var (f, before) in rows)
        {
            double[] a = Read(from, f, before.Length), b = Read(to, f, before.Length);
            bool All(double share) => before.Select((x, i) => Near(a[i], share * x) && Near(b[i], share * x)).All(ok => ok);
            if (All(0.5) || (!IsMoney(f) && All(1.0))) continue;
            bad[NameOf(f)] = $"{NameOf(f)}：前 {Show(before)} → 送り手 {Show(a)}・受け手 {Show(b)}（正しいのは両方とも半分{(IsMoney(f) ? "" : "か、両方とも元の値")}）";
        }
        CheckRoster("盤②（人の層を半分移す）", bad, [.. KnownNotCarried, .. MonthlyWork]);
    }

    private static void CheckRoster(string board, Dictionary<string, string> bad, string[] known)
    {
        var fresh = bad.Where(x => !known.Contains(x.Key)).Select(x => "  新しい漏れ " + x.Value).ToList();
        var fixedRows = known.Where(x => !bad.ContainsKey(x)).Select(x => "  直ったのに名簿に残る行（消す） " + x).ToList();
        Assert.True(fresh.Count + fixedRows.Count == 0, board + "\n" + string.Join("\n", fresh.Concat(fixedRows)));
    }

    private static FieldInfo[] Fields(Type t) => t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static string NameOf(FieldInfo f) => f.DeclaringType!.Name + "." + (f.Name == "_savings" ? nameof(Pop.Savings) : f.Name);
    private static bool Near(double a, double b) => Math.Abs(a - b) <= 1e-9 * Math.Max(1, Math.Abs(b));
    private static string Show(double[] v) => string.Join(",", v.Take(3).Select(x => x.ToString("0.####"))) + (v.Length > 3 ? "…" : "");

    /// <summary>欄の数の型（配列と null を許す型は中身の型）。数の欄でなければ null。</summary>
    private static Type? Leaf(FieldInfo f)
    {
        var t = f.FieldType.IsArray ? f.FieldType.GetElementType()! : f.FieldType;
        t = Nullable.GetUnderlyingType(t) ?? t;
        return t == typeof(double) || UnitValues.IsUnit(t) ? t : null;
    }
    private static bool IsNumber(FieldInfo f) => Leaf(f) is not null;
    private static bool IsMoney(FieldInfo f)
    {
        if (Leaf(f) is { } t) return MoneyTypes.Contains(t);
        Assert.False(f.FieldType.IsGenericType && f.FieldType.GetGenericArguments().Any(MoneyTypes.Contains), $"{NameOf(f)}：お金の型の入れ物の形をこの番人が測れない（Leaf・Fill・Read に足す）");
        return false;
    }
    private static readonly Type[] MoneyTypes = [typeof(MoneyStock), typeof(MoneyPerMonth), typeof(MoneyPerYear)];

    private static double[] Fill(object o, FieldInfo f, Func<double> next)
    {
        var leaf = Leaf(f)!;
        object Box(double v) => UnitValues.FromDouble(leaf, v);
        if (!f.FieldType.IsArray) { double v = next(); f.SetValue(o, Box(v)); return [v]; }
        int n = f.GetValue(o) is Array { Length: > 0 } old ? old.Length : 3;
        var arr = Array.CreateInstance(f.FieldType.GetElementType()!, n); var vals = new double[n];
        for (int i = 0; i < n; i++) arr.SetValue(Box(vals[i] = next()), i);
        f.SetValue(o, arr);
        return vals;
    }

    private static double[] Read(object o, FieldInfo f, int n)
    {
        static double Num(object? v) => UnitValues.TryToDouble(v, out double d) ? d : 0;   // null（値なし）は 0
        return f.GetValue(o) is Array a ? [.. a.Cast<object?>().Select(Num)] : [.. Enumerable.Repeat(f.FieldType.IsArray ? 0.0 : Num(f.GetValue(o)), n)];
    }
}
