using System.Globalization;
using System.Reflection;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>(2191) 画面の束の線甲：今は通らない法も目標に置ける（作者 A138）・画面なしの命令の門を画面とそろえる。事前登録 measurements/m2191_20261222_prereg_lw.txt。
/// 置けるか（<see cref="StageGate.CanPlace"/>）＝前提法の連なりと後退不能だけで止まる。賛成不足と政治資本の不足の段は置けて、施行の門（Government.Step）が開くまで動かず、開けば AI と同じ道で 1 段進む。
/// 期待は手の値と、別の道（AI の GateAllLawTargets・画面の釦）を並べて作る。突然変異＝事前登録の甲 1〜甲 9。
/// 差が残る所（設計 §0 の 1）：移民制限・国教・穀物法・農奴解放・土地改革の 5 法は AI が通らない四半期に目標を置かない＝試験 1 の走査に入れない（挙動の線を別に 1 本）。</summary>
public class PlaceBlockedLawTests
{
    private static World NewWorld(Func<NationConfig> nation) => new Simulation(nation().ToScenario(1789), new NullAgent()).World;

    private static readonly Func<NationConfig>[] Nations = [NationConfig.Britain, NationConfig.France, NationConfig.Prussia, NationConfig.Russia];

    /// <summary>AI が GateAllLawTargets で目標を置く法（5 法と、目標を好みで置き直す参政権の範囲の 2 法と官僚制度の走査は除く）。</summary>
    private static readonly HashSet<PolicyAxis> AiGated =
    [
        PolicyAxis.EducationLaw, PolicyAxis.Suffrage, PolicyAxis.WomenRights, PolicyAxis.Censorship, PolicyAxis.LaborUnion, PolicyAxis.ShorterHours,
        PolicyAxis.ConscriptionLaw, PolicyAxis.SecretBallot, PolicyAxis.Antitrust, PolicyAxis.Inheritance, PolicyAxis.MinimumWage,
    ];

    private static void Capital(World w, double spent) { w.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(w); w.MandateSpent = spent; }

    /// <summary>政治資本を使い切らせた盤で、次の段の理由が〈政治資本の残りが不足〉になり（0 に戻せば通る）、AI の門を通る法を 1 つずつ返す（0 本なら呼び手の対照が赤）。</summary>
    private static List<(Func<NationConfig> Nation, LawDef Def, int Cur)> CapitalBlockedLaws()
    {
        var found = new List<(Func<NationConfig>, LawDef, int)>();
        foreach (var nation in Nations)
        {
            var w = NewWorld(nation);
            foreach (var def in LawCatalog.In(LawSlot.Law))
            {
                int cur = def.Current(w);
                if (!AiGated.Contains(def.Axis) || cur >= def.LevelBase + def.Stages.Length - 1) continue;
                Capital(w, 1000);
                var blocked = Government.GateInfo(w, def.Axis, true, cur + 1);
                Capital(w, 0);
                var open = Government.GateInfo(w, def.Axis, true, cur + 1);
                if (blocked.Reason == Government.ReasonNoCapitalStock && open.Ok) { found.Add((nation, def, cur)); break; }
            }
        }
        return found;
    }

    private static string Dump(NationPolicy p)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var f in typeof(NationPolicy).GetFields(BindingFlags.Public | BindingFlags.Instance)) sb.Append(f.Name).Append('=').Append(Convert.ToString(f.GetValue(p), CultureInfo.InvariantCulture)).Append(';');
        foreach (var pr in typeof(NationPolicy).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            if (pr.CanRead && pr.GetIndexParameters().Length == 0) sb.Append(pr.Name).Append('=').Append(Convert.ToString(pr.GetValue(p), CultureInfo.InvariantCulture)).Append(';');
        return sb.ToString();
    }

    private static StageCell Cell(World w, LawDef def) => StageGate.Of(w, def);

    // ---- 1 ----
    [Fact]
    public void 政治資本の不足で置いた目標はAIと同じ道で進む_使った政治資本も一致する()
    {
        var found = CapitalBlockedLaws();
        Assert.NotEmpty(found);   // 対照：0 本なら空洞
        foreach (var (nation, def, cur) in found)
        {
            var a = NewWorld(nation); var b = NewWorld(nation);
            Capital(a, 1000); Capital(b, 1000);
            // 手の代価＝正味の支持が負の段は −正味×MandateSpendRate（代価の式は GateInfo と同じ形を試験の中で書く）
            Assert.True(Cell(a, def).CanSelect(cur + 1), $"{def.Name} は置けるはず");
            Assert.Equal(1, StageGate.BlockKind(Cell(a, def).Why!(cur + 1)));
            Cell(a, def).Select(cur + 1);
            var saved = b.Policy.Clone();
            def.SetTarget(b.Policy, cur + 1);
            UtilityAgent.GateAllLawTargets(b, b.Policy);
            int aiTarget = def.Target(b);
            b.Policy.CopyFrom(saved); def.SetTarget(b.Policy, aiTarget);   // ほかの法の目標が混じらないように
            Assert.Equal(cur + 1, aiTarget);                                 // AI は目標を消さない
            Assert.Equal(def.Target(a), def.Target(b));
            for (int i = 0; i < 3; i++) { Government.Step(a, a.Coef); Government.Step(b, b.Coef); }
            Assert.Equal(cur, def.Current(a)); Assert.Equal(cur, def.Current(b));   // 門が閉じている間は動かない
            Assert.Equal(cur + 1, def.Target(a)); Assert.Equal(cur + 1, def.Target(b));   // 目標は残る
            a.MandateSpent = 0; b.MandateSpent = 0;
            Government.Step(a, a.Coef); Government.Step(b, b.Coef);
            Assert.Equal(cur + 1, def.Current(a)); Assert.Equal(cur + 1, def.Current(b));   // 門が開けば 1 段だけ
            Assert.Equal(b.MandateSpent, a.MandateSpent, 12);                                // 使った政治資本が 2 つの世界で一致
        }
    }

    [Fact]
    public void 政治資本の代価は正味の支持の絶対値の半分()
    {
        foreach (var (nation, def, cur) in CapitalBlockedLaws())
        {
            var w = NewWorld(nation);
            Capital(w, 1000);
            var gi = Government.GateInfo(w, def.Axis, true, cur + 1);
            double net = PolicyPreferences.NetSupport(w, def.Axis, true, PolicyPreferences.Build(w));
            Assert.True(net < 0);
            Assert.Equal(-net * 0.5, gi.Cost, 12);   // 0.5＝MandateSpendRate（試験の中の字）。正味が −0.30 なら 0.15
        }
    }

    // ---- 2 ----
    [Fact]
    public void 賛成不足の段も置ける_門が開くまで動かず_開けば1段進む()
    {
        World? w = null;
        foreach (var nation in Nations)
        {
            var t = NewWorld(nation);
            if (Government.GateInfo(t, PolicyAxis.Suffrage, true, (int)t.Suffrage + 1).Reason == Government.ReasonNoMandate) { w = t; break; }
        }
        Assert.NotNull(w);   // 前提が崩れたら赤＝参政権の次の段が賛成不足の盤
        var def = LawCatalog.ByField(nameof(NationPolicy.Suffrage))!;
        int cur = def.Current(w!);
        var cell = Cell(w!, def);
        Assert.True(cell.CanSelect(cur + 1));
        Assert.Equal(2, StageGate.BlockKind(cell.Why!(cur + 1)));
        cell.Select(cur + 1);
        for (int i = 0; i < 3; i++) Government.Step(w!, w!.Coef);
        Assert.Equal(cur, def.Current(w!));
        w!.PoliticalLockEnabled = false;   // 正味の支持が 1 になる
        Government.Step(w, w.Coef);
        Assert.Equal(cur + 1, def.Current(w));
    }

    // ---- 3 ----
    [Fact]
    public void 置けない段は置けないまま_前提の欠けた段_後退不能_平時の戦時軍事費()
    {
        var w = NewWorld(NationConfig.France);
        w.Bureaucracy = BureaucracyLaw.Spoils; w.Antitrust = AntitrustLaw.None;
        var anti = Cell(w, LawCatalog.ByField(nameof(NationPolicy.Antitrust))!);
        Assert.False(anti.CanSelect((int)AntitrustLaw.CartelBan));
        Assert.Equal(0, StageGate.BlockKind(anti.Why!((int)AntitrustLaw.CartelBan)));
        w.SerfEmancipation = ReformLevel.Full;
        var serf = Cell(w, LawCatalog.ByField(nameof(NationPolicy.SerfEmancipation))!);
        Assert.False(serf.CanSelect((int)ReformLevel.Limited));   // 全面から限定への後退
        Assert.Equal(0, StageGate.BlockKind(serf.Why!((int)ReformLevel.Limited)));
        w.SetMilitarySpending(new Share(0.75), new Share(0.1));
        var mil = StageGate.Of(w, FiscalCatalog.Stages.First(s => s.Key == nameof(NationPolicy.MilitarySpendingTarget)));
        Assert.False(mil.CanSelect(4));                              // 平時の戦時
        Assert.True(mil.CanSelect(2));
    }

    // ---- 4 ----
    [Fact]
    public void 置いた目標は今の段を選べば取り消せる()
    {
        var (nation, def, cur) = CapitalBlockedLaws().First();
        var w = NewWorld(nation); Capital(w, 1000);
        var cell = Cell(w, def);
        cell.Select(cur + 1); Assert.Equal(cur + 1, def.Target(w));
        cell.Select(cur); Assert.Equal(cur, def.Target(w));
        Government.Step(w, w.Coef);
        Assert.Equal(cur, def.Current(w)); Assert.Equal(cur, def.Target(w));
    }

    // ---- 5 ----
    [Fact]
    public void 税_政治資本が足りない盤で2段目を置け_施行の後の率がAIの側と同じ()
    {
        // 土地税（イギリス・開幕の 1 段目）の 2 段目：正味の支持が負で代価がかかり、政治資本が使い切られた盤では理由が〈政治資本の不足〉になる
        // （所得税・累進税は開幕のイギリスでは前提法で止まり、人頭税は代価 0＝どちらも政治資本の不足を試せない）
        var st = FiscalCatalog.Stages.First(s => s.Key == nameof(NationPolicy.LandTaxTarget));
        double one = Government.TaxValue(PolicyAxis.LandTax, 1), two = Government.TaxValue(PolicyAxis.LandTax, 2);
        Assert.Equal(0.4 / 3.0, one, 9);   // 13.3%＝土地税の最上 40% の 3 分の 1（手の値）
        World Make() { var w = NewWorld(NationConfig.Britain); w.LandTax = one; w.Policy.LandTaxTarget = one; Capital(w, 1000); return w; }
        var a = Make(); var b = Make();
        var cell = StageGate.Of(a, st);
        Assert.Equal(1, st.Current(a));
        Assert.True(cell.CanSelect(2));
        Assert.Equal(1, StageGate.BlockKind(cell.Why!(2)));   // 2 段目が今は通らない理由は政治資本の不足（旧の実装＝CanReachAndAfford のままでは CanSelect が偽になり赤）
        cell.Select(2);
        var saved = b.Policy.Clone();
        b.Policy.LandTaxTarget = two;
        UtilityAgent.GateAllLawTargets(b, b.Policy);
        double aiTarget = b.Policy.LandTaxTarget;
        b.Policy.CopyFrom(saved); b.Policy.LandTaxTarget = aiTarget;
        Assert.Equal(two, aiTarget, 12); Assert.Equal(two, a.Policy.LandTaxTarget, 12);
        for (int i = 0; i < 4; i++) { Government.Step(a, a.Coef); Government.Step(b, b.Coef); }
        Assert.Equal(one, a.LandTax, 12);   // 政治資本が足りない間は動かない
        Assert.Equal(b.LandTax, a.LandTax, 12);
        Capital(a, 0); Capital(b, 0);        // 政治資本が空けば、置いた目標へ AI と同じ道で進む
        for (int i = 0; i < 4; i++) { Government.Step(a, a.Coef); Government.Step(b, b.Coef); }
        Assert.True(a.LandTax > one, "政治資本が空いても土地税が動かない");
        Assert.Equal(b.LandTax, a.LandTax, 12);
        Assert.Equal(b.MandateSpent, a.MandateSpent, 12);
    }

    // ---- 6 ----
    [Fact]
    public void 画面なしの命令_前提の足りない段は断り目標は元のまま_政治資本が足りないだけの段は置ける()
    {
        var w = NewWorld(NationConfig.France);
        w.PoliticalLockEnabled = false; w.Bureaucracy = BureaucracyLaw.Spoils; w.Antitrust = AntitrustLaw.None;
        string before = Dump(w.Policy);
        string r = PlayHarness.ApplyKeyValue(w, "独占禁止=談合禁止");
        Assert.StartsWith("⚠", r); Assert.Equal(before, Dump(w.Policy));   // 目標の欄が全て元のまま
        string r2 = PlayHarness.ApplyKeyValue(w, "Antitrust=CartelBan");
        Assert.StartsWith("⚠", r2); Assert.Equal(before, Dump(w.Policy));

        var (nation, def, cur) = CapitalBlockedLaws().First();
        var c = NewWorld(nation); Capital(c, 1000);
        string ok = PlayHarness.ApplyKeyValue(c, $"{def.Name}={def.StageName(cur + 1)}");
        Assert.DoesNotContain("⚠", ok); Assert.Contains("今は通らない", ok); Assert.Equal(cur + 1, def.Target(c));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 画面なしの命令_一致の輪_全ての法と財政の段で断りの有無が画面の置けるかと一致する(bool war)
    {
        var (sim, w) = war ? WarBoard() : (null, NewWorld(NationConfig.Britain));
        w.SetMilitarySpending(new Share(0.75), new Share(0.1));
        w.Policy.MilitarySpendingTarget = 0.75;
        int rows = 0, refused = 0;
        foreach (var l in LawCatalog.All)
            for (int i = 0; i < l.Stages.Length; i++)
            {
                int lv = l.LevelBase + i;
                bool can = StageGate.Of(w, l).CanSelect(lv);
                var saved = w.Policy.Clone(); string before = Dump(saved);
                string r = PlayHarness.ApplyKeyValue(w, $"{l.Name}={l.Stages[i]}");
                Assert.True(!can == r.StartsWith("⚠"), $"{l.Name}={l.Stages[i]} → {r}");
                if (!can) { Assert.Equal(before, Dump(w.Policy)); refused++; }
                w.Policy.CopyFrom(saved); rows++;
            }
        foreach (var s in FiscalCatalog.Stages)
            for (int i = 0; i < s.Stages.Length; i++)
            {
                int lv = s.LevelBase + i;
                bool can = StageGate.Of(w, s).CanSelect(lv);
                var saved = w.Policy.Clone(); string before = Dump(saved);
                var probe = w.Policy.Clone(); s.SetTarget(probe, lv);
                double val = Convert.ToDouble((typeof(NationPolicy).GetField(s.Key)?.GetValue(probe)) ?? typeof(NationPolicy).GetProperty(s.Key)!.GetValue(probe), CultureInfo.InvariantCulture);
                string r = PlayHarness.ApplyKeyValue(w, $"{s.Key}={val.ToString("R", CultureInfo.InvariantCulture)}");
                Assert.True(!can == r.StartsWith("⚠"), $"{s.Key} 段 {lv} 値 {val} → {r}");
                if (!can) { Assert.Equal(before, Dump(w.Policy)); refused++; }
                w.Policy.CopyFrom(saved); rows++;
            }
        Assert.True(rows > 50);
        // 軍事費の最上段（戦時）：平時は断られ・交戦＋総動員では置ける
        string top = PlayHarness.ApplyKeyValue(w, "MilitarySpendingTarget=1");
        Assert.Equal(war, !top.StartsWith("⚠"));
        if (!war) Assert.True(refused > 0);   // 対照：平時の盤で断りが 1 つも無ければ空洞
    }

    private static (MultiNationSim, World) WarBoard()
    {
        var cfgs = new[] { NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France() };
        var sim = new MultiNationSim(cfgs, seed: 1789, cfg => ReferenceEquals(cfg, cfgs[0]) ? new NullAgent() : (INationAgent)new UtilityAgent());
        var w = sim.Nations[0].World; var me = w.SelfPower!; var foe = sim.Nations[1].World.SelfPower!;
        me.Military = 2.0; foe.Military = 1.0; me.LandSurplus = 1e12;   // (2193) 膨張意欲は消え、侵略は陸の余りの門で予定され次の四半期の歩で実行される
        Assert.Contains("次の四半期の歩で実行", PlayHarness.RunVerb(w, $"!invade {foe.Name}"));
        PlayHarnessTests.DiplomacyQuarter(sim, me);
        w.Mobilized = true;
        Assert.True(w.AtWarNow && w.Mobilized, "前提が崩れた：交戦＋総動員の盤でない");
        return (sim, w);
    }

    [Fact]
    public void 画面なしの命令_軍事費は段へ寄せる_平時の最上段は断る()
    {
        var w = NewWorld(NationConfig.Britain);
        w.SetMilitarySpending(new Share(0.75), new Share(0.1)); w.Policy.MilitarySpendingTarget = 0.5;
        foreach (string v in new[] { "1.0", "0.9" })
        {
            Assert.StartsWith("⚠", PlayHarness.ApplyKeyValue(w, $"MilitarySpendingTarget={v}"));
            Assert.Equal(0.5, w.Policy.MilitarySpendingTarget, 9);
        }
        string r = PlayHarness.ApplyKeyValue(w, "MilitarySpendingTarget=0.6");   // 0.5 のほうが近い
        Assert.DoesNotContain("⚠", r); Assert.Contains("丸めた", r); Assert.Equal(0.5, w.Policy.MilitarySpendingTarget, 9);
    }

    [Fact]
    public void 画面なしの命令_教育の無しは断り_宗教学校は置ける()
    {
        var w = NewWorld(NationConfig.Britain);
        w.PoliticalLockEnabled = false;
        string before = Dump(w.Policy);
        Assert.StartsWith("⚠", PlayHarness.ApplyKeyValue(w, "EducationLaw=None"));
        Assert.Equal(before, Dump(w.Policy));
        Assert.DoesNotContain("⚠", PlayHarness.ApplyKeyValue(w, "EducationLaw=Religious"));
        Assert.Equal(EducationLaw.Religious, w.Policy.EducationLaw);
    }

    // ---- 7 ----
    [Theory]
    [InlineData("-0.25", -0.25)]
    [InlineData("-1", -0.25)]
    [InlineData("0.75", 0.75)]
    [InlineData("1.0", 0.75)]
    [InlineData("1e30", 0.75)]
    public void 関税は画面の幅の端まで置ける(string raw, double expect)
    {
        var w = NewWorld(NationConfig.Britain);
        string r = PlayHarness.ApplyKeyValue(w, $"TariffTarget={raw}");
        Assert.DoesNotContain("⚠", r);
        Assert.Equal(expect, w.Policy.TariffTarget, 12);   // 手の値（画面の幅は TariffFloor −0.25〜TariffCeil 0.75）
    }

    [Theory]
    [InlineData("0.5", 0.5)]
    [InlineData("1.0", 1.0)]
    [InlineData("1e30", 1.0)]
    public void 政策金利は画面の最上まで置ける(string raw, double expect)
    {
        var w = NewWorld(NationConfig.Britain);
        w.OnGoldStandard = false;
        Assert.DoesNotContain("⚠", PlayHarness.ApplyKeyValue(w, $"InterestRateTarget={raw}"));
        Assert.Equal(expect, w.Policy.InterestRateTarget, 12);
    }

    [Fact]
    public void 政策金利は兌換維持中なら断り目標は元のまま()
    {
        var w = NewWorld(NationConfig.Britain);
        w.MonetaryLaw = MonetaryStandardLaw.Gold; w.OnGoldStandard = true; w.CapitalControlLaw = false;
        w.Policy.InterestRateTarget = 0.25;
        string r = PlayHarness.ApplyKeyValue(w, "InterestRateTarget=0.4");
        Assert.StartsWith("⚠", r); Assert.Contains("兌換維持中", r);
        Assert.Equal(0.25, w.Policy.InterestRateTarget, 12);
    }
}
