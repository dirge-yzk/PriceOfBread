using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>州が国を替える時（<see cref="Territory.TransferRegion"/>）と、人が別の層へ移る時（国内＝<see cref="Pop.Blend"/>・越境＝<see cref="MultiNationSim.MoveMigrants"/>）の、欄の漏れの番人。
/// 欄は反射でたどる＝新しい欄を足して書き忘れると、どこにも登録しなくても赤。今ある漏れは名簿に欄の名で固定し、直した欄の行が残っていても赤＝名簿は減るだけ。
/// 穴：新しく足した裸の小数（double）のお金の欄は、盤①では止まらない（お金の型を付ければ止まる・1 単位あたりと 1 日あたりのお金の型はまだ無い）。</summary>
public class MoneyFieldCarryTests
{
    /// <summary>盤①の今の漏れ＝換算されず、前の国の通貨の数のまま受け手の国へ入る欄。</summary>
    private static readonly string[] KnownNotConverted =
    [
        "Producer.ConstructionPayPerDay", "Region.CumEducationCost", "Region.CumStateMonopolyRevenue",
    ];

    /// <summary>盤①で 0 になるのが正しい欄（ほかの欄の 0 はお金が消える誤り）：国債の保有は発行国の対外債へ振り替え・凍結した地代は消す・
    /// 累計の 2 つは画面が〈今の持ち主の州の和〉の四半期の差を読む＝前の国の過去の分を持ち込まない。</summary>
    private static readonly string[] ZeroWhenCeded =
        ["Pop.BondHoldings", "Producer.FrozenLandRentPerMonth", "Region.CumEducationCost", "Region.CumStateMonopolyRevenue"];

    /// <summary>盤②③の今の漏れ＝移った人の分が送り手に残り、受け手へ届かない欄（お金の流れ 7 つ・月をまたいで残る記憶と基準・
    /// 人が移った後、書き直す前に読まれる充足と失業の 9 つ＝受け手の値のまま読まれ、空だった層は必要 0＝充足 1 と読まれる）。</summary>
    private static readonly string[] KnownNotCarried =
    [
        "Pop.LastEarnedPerMonth", "Pop.EarnedPerMonth", "Pop.PaidPerMonth", "Pop.LandRentPerMonth", "Pop.LandTaxBasisAdjPerMonth",
        "Pop.IndustrialRentPerMonth", "Pop.SubsistenceValuePerMonth",
        "Pop.LivingRef", "Pop.FoodRef", "Pop.UnemploymentEma", "Pop.MilitiaShare",
        "Pop.EducationFill", "Pop.HealthFill", "Pop.NewsFill", "Pop.RadioFill", "Pop.UnemploymentRate",
        "Pop.NeedMet", "Pop.NeedTotal", "Pop.FoodMet", "Pop.FoodNeed",
    ];

    /// <summary>字の読める人 1 人あたりの欄＝人が移る時に混ぜる重みは、人数でなく人数×識字（受けた教育の中身）。</summary>
    private static readonly string[] PerReader = ["Pop.SchoolingConvStock"];

    /// <summary>盤②③で運ばなくてよい欄＝人が移った後、力学が読む前に必ず書き直す作業の欄と、力学が読まない表示の欄。</summary>
    private static readonly string[] Rewritten =
    [
        "Pop.SubsistenceShare", "Pop.ChildLaborRate", "Pop.MilLoss", "Pop.MilFamine",
        "Pop.RemainingBudget", "Pop.GoodDemand", "Pop.GoodNeed",
    ];

    /// <summary>型の付いていないお金の欄（名で挙げる）。州の予算（軍・海軍・行政・インフラ）と人の層の残りの予算は、月の頭に書き直してから読むので載せない（兵の給与だけは、書き直す前に先月の陸の支出から引く＝Fiscal.EquipPaid）。</summary>
    private static readonly (Type Owner, string Field)[] BareMoney =
    [
        (typeof(Market), nameof(Market.Price)), (typeof(Market), nameof(Market.ReservationWage)),
        (typeof(Producer), nameof(Producer.LastRevenue)), (typeof(Producer), nameof(Producer.LastCost)),
        (typeof(Producer), nameof(Producer.ConstructionPayPerDay)), (typeof(Region), nameof(Region.StateSpent)), (typeof(Region), nameof(Region.SoldierPayBudget)),
        (typeof(Region), nameof(Region.CumEducationCost)), (typeof(Region), nameof(Region.CumStateMonopolyRevenue)),
    ];

    [Fact]
    public void 州が国を替えるとお金の欄は全て受け手の通貨へ換算される()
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
            var after = Read(o, f, before.Length); double rate = ZeroWhenCeded.Contains(name) ? 0 : 2;
            for (int i = 0; i < before.Length; i++)
                if (!Near(after[i], rate * before[i])) { bad.TryAdd(name, $"{name}：前 {before[i]:R} → 後 {after[i]:R}（正しいのは {rate * before[i]:R}）"); break; }
        }
        CheckRoster("盤①（州が国を替える）", "Pop.Rebase か Territory.TransferRegion で換算する", bad, KnownNotConverted);
        Assert.Equal(mc, r.Producers.Select(p => p.MarginalCost));   // 自己費用は参照価格の単位（読む所で国の物価水準を掛ける＝EconomyStep.MineralSelfCost）＝換算すると二重になる
    }

    [Fact]
    public void 国内で人が移ると全ての数の欄は量なら人数の割合で動き1人あたりなら人数で混ざる()
        => CheckMove("盤②（国内で人が移る）", new Pop(), new Pop(), (from, to, n) => Territory.MoveBetweenRegions(from, to, n, new Coefficients()), 1, []);

    [Fact]
    public void 国境を越えて人が移ると同じ決まりでお金は受け手の通貨になる()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        uk.ExchangeRate = 1.0; fr.ExchangeRate = 0.5;
        Assert.True(fr.EthnicEnabled, "前提が崩れた：移民を少数派に数えない盤");
        var sr = uk.Regions[0]; var dr = fr.Regions[0];
        CheckMove("盤③（国境を越えて人が移る）", sr.PopOf(PopClass.Worker)!, dr.PopOf(PopClass.Worker)!,
            (_, _, n) => sim.MoveMigrants(uk, fr, sr, dr, PopClass.Worker, n), 2,
            ["Pop.CoreEthnicShare", "Pop.BondHoldings"]);   // 着いた先では少数派・国債の保有は発行国の対外債へ振り替える
    }

    /// <summary>40 人の層から 90 人の層へ 10 人を移す（送り手・受け手・移る人・残る人の数が全て違う＝重みの取り違えも、受け手の上書きも、別の値になる）。
    /// <paramref name="fx"/>＝お金の換算の率・<paramref name="arriveZero"/>＝移った人の分が 0 で着く欄。</summary>
    private static void CheckMove(string board, Pop from, Pop to, Action<Pop, Pop, double> move, double fx, string[] arriveZero)
    {
        const double S = 40, T = 90, N = 10;
        var fields = Fields(typeof(Pop)).Where(IsNumber).ToArray();
        int k = 0;
        double[] Put(Pop p, FieldInfo f)
        {
            if (f.Name == nameof(Pop.Size)) return Fill(p, f, () => ReferenceEquals(p, from) ? S : T);
            var v = Fill(p, f, () => 0.1 + 0.0037 * ++k);   // 0〜1 の内（割合の欄の値域）
            if (f.Name != nameof(Pop.Ages) && f.Name != nameof(Pop.IdeologyShares)) return v;
            double sum = v.Sum(); int i = 0;   // 和が 1 の構成
            return Fill(p, f, () => v[i++] / sum);
        }
        var from0 = fields.Select(f => Put(from, f)).ToArray(); var to0 = fields.Select(f => Put(to, f)).ToArray();
        Assert.True(k < 240, "盤の値が 1 を超えた");
        int lit = Array.FindIndex(fields, f => f.Name == nameof(Pop.Literacy)); double litA = from0[lit][0], litB = to0[lit][0];

        move(from, to, N);

        var bad = new Dictionary<string, string>();
        for (int j = 0; j < fields.Length; j++)
        {
            var f = fields[j]; bool money = IsMoney(f); string name = NameOf(f);
            double[] a0 = from0[j], b0 = to0[j], a = Read(from, f, a0.Length), b = Read(to, f, b0.Length);
            double[] came = [.. a0.Select(x => arriveZero.Contains(name) ? 0 : money ? fx * x : x)];
            double[] amountA = [.. a0.Select(x => x * (S - N) / S)], amountB = [.. b0.Select((y, i) => y + came[i] * N / S)];
            double wA = PerReader.Contains(name) ? N * litA : N, wB = PerReader.Contains(name) ? T * litB : T;
            double[] headB = [.. b0.Select((y, i) => (y * wB + came[i] * wA) / (wB + wA))];
            if ((Same(a, amountA) && Same(b, amountB)) || (!money && Same(a, a0) && Same(b, headB))) continue;
            bad[name] = $"{name}：送り手 {Show(a0)}→{Show(a)}・受け手 {Show(b0)}→{Show(b)}（正しいのは、量なら {Show(amountA)} と {Show(amountB)}{(money ? "" : $"・1 人あたりなら {Show(a0)} と {Show(headB)}")}）";
        }
        CheckRoster(board, "Pop.Blend（越境は MultiNationSim.MoveAbroad も）で運ぶ。力学が読む前に必ず書き直す欄だけ、この試験の Rewritten に足す", bad, [.. KnownNotCarried, .. Rewritten]);
    }

    /// <summary>未設定の印（初期値が負の欄）は、人が移っても重みに入らない：片方だけが未設定なら、設定のある側の値か未設定のまま。</summary>
    [Fact]
    public void 未設定の印は人が移っても値に混ざらない()
    {
        var fields = Fields(typeof(Pop)).Where(f => IsNumber(f) && !f.FieldType.IsArray && Read(new Pop(), f, 1)[0] < 0).ToArray();
        Assert.NotEmpty(fields);
        var bad = new List<string>();
        foreach (bool unsetTo in new[] { true, false })
        {
            Pop from = new() { Size = 40 }, to = new() { Size = 90 };
            foreach (var f in fields) Fill(unsetTo ? from : to, f, () => 0.7);
            Territory.MoveBetweenRegions(from, to, 10, new Coefficients());
            foreach (var f in fields)
            {
                double a = Read(from, f, 1)[0], b = Read(to, f, 1)[0], unset = Read(new Pop(), f, 1)[0];
                bool ok = unsetTo ? Near(a, 0.7) && (b == unset || Near(b, 0.7)) : a == unset && Near(b, 0.7);
                if (!ok) bad.Add($"  {NameOf(f)}：{(unsetTo ? "受け手" : "送り手")}が未設定 → 移った後 送り手 {a:R}・受け手 {b:R}（設定のある側は 0.7）");
            }
        }
        Assert.True(bad.Count == 0, "未設定の印が重みに入った\n" + string.Join("\n", bad));
    }

    /// <summary>単位の型は全て〈お金〉か〈お金でない〉のどちらかに入る＝新しいお金の型が盤を素通りしない。</summary>
    [Fact]
    public void 単位の型は全てお金かお金でないかに分けてある()
    {
        var all = typeof(IUnitValue).Assembly.GetTypes().Where(UnitValues.IsUnit).Select(t => t.Name).Order();
        Assert.Equal(all, MoneyTypes.Concat(OtherTypes).Select(t => t.Name).Order());
    }

    private static void CheckRoster(string board, string remedy, Dictionary<string, string> bad, string[] known)
    {
        var fresh = bad.Where(x => !known.Contains(x.Key)).Select(x => "  新しい漏れ " + x.Value).ToList();
        var fixedRows = known.Where(x => !bad.ContainsKey(x)).Select(x => "  直ったのに名簿に残る行（消す） " + x).ToList();
        Assert.True(fresh.Count + fixedRows.Count == 0, board + (fresh.Count > 0 ? "　直し方：" + remedy : "") + "\n" + string.Join("\n", fresh.Concat(fixedRows)));
    }

    private static FieldInfo[] Fields(Type t) => t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static string NameOf(FieldInfo f) => f.DeclaringType!.Name + "." + (f.Name == "_savings" ? nameof(Pop.Savings) : f.Name);
    private static bool Near(double a, double b) => Math.Abs(a - b) <= 1e-9 * Math.Max(1, Math.Abs(b));
    private static bool Same(double[] a, double[] b) => a.Zip(b).All(x => Near(x.First, x.Second));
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
    private static readonly Type[] OtherTypes = [typeof(RatePerYear), typeof(RatePerMonth), typeof(RatePerQuarter), typeof(RealGdpPerMonth), typeof(Share), typeof(RatioToGdpYear), typeof(FractionPerQuarter), typeof(FractionPerMonth)];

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
