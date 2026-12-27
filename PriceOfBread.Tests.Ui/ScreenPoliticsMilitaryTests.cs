using System.Reflection;
using PriceOfBread.App;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.Tests;

/// <summary>(2280) c354pm 画面の政治と軍が本体と同じ式を読む（B125・B199・B127・B128・B126・王権の圧力）。実際の GameViewModel を作って確かめる（タイマーは動かさず Shutdown で止める・画面は出さない）。
/// 期待は試験が自分で組む（手の走査・手の和・手の式）。画面は未確認（起動していない）。
/// 突然変異：M1 器の頭打ちを外す→S3・S4 が赤／M2 2.5 倍を戻す→S3 が赤／M3 離反の移しを外す→S1 が赤／M4 実績の倍を外す→S2 が赤／M5 今の政体の座標の寄せを外す→S2 が赤／
/// M6 国全体の保持で割る→S5 が赤／M7 議会統制力を掛けない→S6 が赤。</summary>
public class ScreenPoliticsMilitaryTests
{
    private const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;
    private const int Trad = 0, Nat = 4;

    private static (MultiNationSim Sim, World W, GameViewModel Vm) Make()
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス"), WorldData.ByName("スペイン")], seed: 2280UL) { DiplomacyFrozen = true };
        sim.StepQuarter();   // 歳入と賃金を立てる
        var w = sim.Nations[0].World;
        return (sim, w, new GameViewModel(sim, 0));
    }

    private static void Ideo(World w, int civ, int sol)
    {
        foreach (var p in w.AllPops())
        {
            p.Consciousness = 0.5; p.Militancy = 0.3;
            System.Array.Clear(p.IdeologyShares);
            p.IdeologyShares[p.IsSoldier ? sol : civ] = 1.0;
        }
    }

    private static object Call(object o, string name) => o.GetType().GetMethod(name, NP)!.Invoke(o, [])!;

    /// <summary>手で組む国の目標の和（平時の席の州按分と器の州按分から。WarSeat と SeatsTotal を呼ばない）。</summary>
    private static double HandTarget(World w, double frac, bool wartime, out double man)
    {
        double seatNat = Military.EstablishmentOf(w, w.Coef, out double natMan, null, out double econNat);
        double total = 0; man = 0;
        foreach (var r in w.Regions)
        {
            double m = Military.RegionManpower(r, w.Coef);
            if (!(m > 0)) continue;
            man += m;
            double seat = natMan > 1e-9 ? seatNat * (m / natMan) : 0;
            double econ = natMan > 1e-9 ? econNat * (m / natMan) : 0;
            double want = frac * m;
            total += wartime ? System.Math.Max(seat, econ < want ? econ : want) : seat;
        }
        return total;
    }

    [Fact]
    public void S1_政変圧力は離反を移した後の比_離反0では前と同じ()
    {
        var (sim, w, vm) = Make();
        try
        {
            w.Coef.IdeologyAffinitySlope = 4.0; w.Coef.BourgeoisCoupWeight = 0;
            Assert.Equal(Polity.Absolutist, w.Polity);
            Ideo(w, Nat, Nat);
            double coerce = PoliticalQuantities.EffectiveCoerce(w, w.Coef);
            Assert.True(coerce > 10, "前提：保持が 1 を十分に超える（" + coerce + "）");
            w.ReformistPower = 0; w.RadicalPower = coerce * 0.2;
            const double a = 0.57349;   // 兵が全員ナショ・傾き 4.0・現政体 絶対君主制→軍事独裁の手計算（SoldierHoldSplitTests と同じ）
            string shifted = ((coerce * 0.2 + coerce * (1 - a)) / System.Math.Max(1.0, coerce * a)).ToString("P0");
            string before = (coerce * 0.2 / System.Math.Max(1.0, coerce)).ToString("P0");
            Assert.NotEqual(before, shifted);
            Assert.Equal(shifted, vm.ChallengeText);
            var calm = vm.ChallengeBrush;
            Ideo(w, Nat, Trad);   // 兵が現政体を支える＝離反 0
            Assert.Equal(before, vm.ChallengeText);
            Assert.NotSame(calm, vm.ChallengeBrush);   // 100% 超（警告色）→ 100% 未満（平常色）
        }
        finally { vm.Shutdown(); }
    }

    [Fact]
    public void S2_望まれている政体は本体の行き先と同じ_今の政体の座標の寄せと実績の倍を入れる()
    {
        var (sim, w, vm) = Make();
        try
        {
            w.Coef.IdeologyAffinitySlope = 2.0; w.Coef.BourgeoisCoupWeight = 0; w.Coef.RegimeTrackRecordWeight = 1.0;
            double[][] records = [[0, 0, 0, 0], [1, -1, 1, -1], [-1, 1, -1, 1], [-1, -1, 1, 1], [1, 1, -1, -1]];
            int cases = 0, differs = 0;
            for (int ideo = 0; ideo < 6; ideo++)
                foreach (var pol in new[] { Polity.Republic, Polity.ConstitutionalMonarchy, Polity.Absolutist })
                    foreach (var suf in new[] { Suffrage.Census, Suffrage.AdultMale, Suffrage.Universal })
                        foreach (var rec in records)
                        {
                            Ideo(w, ideo, ideo);
                            w.Polity = pol; w.Suffrage = suf;
                            for (int k = 0; k < 4; k++) w.RegimeTrackRecord[k] = rec[k];
                            var agg = Ideologies.National(w); var c = w.Coef;
                            var cur = PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c);
                            Polity att = pol, naive = pol; double best = double.NegativeInfinity, nb = double.NegativeInfinity;
                            foreach (var q in Ideologies.Polities)
                            {
                                double s = Ideologies.SupportAt(agg, q == pol ? cur : Ideologies.BasePolityCoord(q), c.IdeologyAffinitySlope)
                                         * System.Math.Max(0.05, 1.0 + c.RegimeTrackRecordWeight * w.RegimeTrackRecord[CrownParliament.RegimeFamily(q)]);
                                if (s > best) { best = s; att = q; }
                                double u = Ideologies.SupportAt(agg, Ideologies.BasePolityCoord(q), c.IdeologyAffinitySlope);
                                if (u > nb) { nb = u; naive = q; }
                            }
                            Assert.Equal(PlayText.PolityRegimeJa(att), vm.PolityAttractorText);
                            cases++; if (naive != att) differs++;
                        }
            Assert.True(cases > 100 && differs > 0, "対照：旧の画面の式（素の座標の最大）と本体の行き先が別になる盤がある（" + differs + "/" + cases + "）");
        }
        finally { vm.Shutdown(); }
    }

    [Theory]
    [InlineData(ConscriptionLaw.Selective)]
    [InlineData(ConscriptionLaw.Universal)]
    public void S3_総動員時の兵数は器で押さえた州の目標の和_皆兵と選抜で倍率の差が無い(ConscriptionLaw law)
    {
        var (sim, w, vm) = Make();
        try
        {
            w.ConscriptionLaw = law;
            w.Coef.MilitaryEnvelopeShare = new Share(w.Coef.MilitaryEnvelopeShare.Value * 1e-4);   // 器を小さく＝割合×母数が器を超える盤
            double frac = System.Math.Max(w.Coef.ConscriptionFraction.Value, w.Coef.MobilizationConscriptFrac.Value);
            double hand = HandTarget(w, frac, true, out double man);
            double soldiers = 0; foreach (var p in w.AllPops()) if (p.IsSoldier) soldiers += p.Size;
            Assert.True(hand < frac * man * 0.99, "前提：器が割合×母数より小さい（頭打ちが効く）");
            string expected = hand > soldiers ? Fmt.Men(hand) : "増員なし";
            Assert.Equal(expected, vm.PolityMobilizationText);
            Assert.NotEqual(Fmt.Men(frac * man * (law == ConscriptionLaw.Universal ? 2.5 : 1.0)), vm.PolityMobilizationText);   // 旧の式（器を読まず皆兵は 2.5 倍）とは別
        }
        finally { vm.Shutdown(); }
    }

    [Fact]
    public void S4_戦時の兵の目標は手で組んだ州の目標の和_器が大きい国では割合かける母数の和()
    {
        foreach (double scale in new[] { 1e-4, 1e4 })
        {
            var (sim, w, vm) = Make();
            try
            {
                w.ConscriptionLaw = ConscriptionLaw.Universal; w.Mobilized = true;
                w.Coef.MilitaryEnvelopeShare = new Share(w.Coef.MilitaryEnvelopeShare.Value * scale);
                sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower! });
                double frac = Military.ConscriptFracOf(w, w.Coef, true);
                double hand = HandTarget(w, frac, true, out double man);
                var t = ((double Target, double Now, double Sustain, double Manpower))typeof(GameViewModel).GetMethod("SoldierTargetNow", NP)!.Invoke(vm, [])!;
                Assert.Equal(hand, t.Target, hand * 1e-9);
                Assert.Equal(man, t.Manpower, man * 1e-9);
                if (scale > 1) Assert.Equal(frac * man, t.Target, frac * man * 1e-9);
                else Assert.True(t.Target < frac * man * 0.99);
            }
            finally { vm.Shutdown(); }
        }
    }

    private static FactionState Faction(World w, Region region, double wantStrength)
    {
        var f = new FactionState { Region = region, Bloc = 1, Ideo = 0, Size = 1000, AvgMilitancy = 0.5, FightHeads = 1, Cohesion = 1.0 };
        w.Factions.Add(f);
        double s1 = Politics.FactionStrength(w, w.Coef, f);
        Assert.True(s1 > 0, "前提：勢力の強さが正（参政権を絞った盤）");
        f.FightHeads = wantStrength / s1;
        return f;
    }

    [Fact]
    public void S5_反乱勢力の戦力比は州に届く保持で割る_州が1つの国では前と同じ()
    {
        var (sim, w, vm) = Make();
        try
        {
            w.Suffrage = Suffrage.None;
            var small = w.Regions.OrderBy(r => r.SumPopulation()).First(r => r.SumPopulation() > 0);
            double coerce = PoliticalQuantities.EffectiveCoerce(w, w.Coef);
            Assert.True(coerce > 10);
            double blend = PoliticalQuantities.Clamp01(w.Coef.FactionRevoltLocalCoerce);
            double share = small.SumPopulation() / System.Math.Max(1.0, w.TotalPopulation);
            Assert.True(share < 0.3, "前提：人口の小さい州（" + share + "）");
            double hold = coerce * ((1.0 - blend) + blend * share);
            var f = Faction(w, small, hold * 1.0);
            double militia = Politics.LoyalistMilitia(w, w.Coef, f);
            double strength = Politics.FactionStrength(w, w.Coef, f);
            Call(vm, "RefreshFactions");
            var row = vm.DomesticFactions.Single();
            Assert.Equal(Fmt.Share(strength / System.Math.Max(1.0, hold + militia)), row.Strength);
            Assert.NotEqual(Fmt.Share(strength / System.Math.Max(1.0, coerce + militia)), row.Strength);   // 旧（国全体の保持で割る）とは別
            Assert.Contains($"治安維持力 {hold:F1}", row.StrengthTip);
            // 州が 1 つの国：分母の差が無い
            w.Factions.Clear();
            var cap = w.Regions[0];
            w.Regions.RemoveAll(r => !ReferenceEquals(r, cap));
            double coerce1 = PoliticalQuantities.EffectiveCoerce(w, w.Coef);
            var f1 = Faction(w, cap, coerce1 * 0.7);
            double militia1 = Politics.LoyalistMilitia(w, w.Coef, f1);
            double strength1 = Politics.FactionStrength(w, w.Coef, f1);
            Call(vm, "RefreshFactions");
            Assert.Equal(Fmt.Share(strength1 / System.Math.Max(1.0, coerce1 + militia1)), vm.DomesticFactions.Single().Strength);
        }
        finally { vm.Shutdown(); }
    }

    [Theory]
    [InlineData(0.2)]
    [InlineData(0.8)]
    public void S6_王権の圧力の行は議会統制力に比例し_本体の実際の動きと同じ(double pc)
    {
        var (sim, w, vm) = Make();
        try
        {
            var c = w.Coef;
            c.IdeologyAffinitySlope = 2.0; c.SummonParliamentRate = 0; c.ArmyPcPressure = 0;
            c.ParliamentPressureRate = 0.05;
            Ideo(w, Trad, Trad);
            w.Crown = CrownForm.Absolutist; w.Polity = Polity.Absolutist; w.Seizure = SeizureForm.None;
            w.ReformistPower = 0; w.RadicalPower = 0;
            w.ParliamentControl = pc; w.Legitimacy = 0.6;
            Call(vm, "BuildPowerStruggle");
            var row = vm.PowerShifts.Single(r => r.Name == "王権の圧力");
            double before = w.ParliamentControl;
            CrownParliament.Step(w, c);
            double actual = w.ParliamentControl - before;
            Assert.True(actual < 0, "前提：王権の圧力が実際に議会統制力を削る");
            Assert.Equal(-actual, row.Magnitude, 1e-12);
        }
        finally { vm.Shutdown(); }
    }

    /// <summary>(2329) c364cp：〈破産による議会の召集〉の行の大きさ＝本体の Step が実際に動かした量（本体の関数を画面も読む）。巻き返し・議会の圧力・王権と軍の圧力は閉じる。
    /// 手の数＝率×s×(握り−統制力)。盤 2 つは率・利払い・握りが違う。突然変異（画面だけ率を 2 倍で写す）→赤。</summary>
    [Theory]
    [InlineData(0.02, 0.2, 0.6, 33.5, 0.004)]
    [InlineData(0.05, 0.5, 0.8, 90, 0.015)]
    public void S7_破産による議会の召集の行は本体のStepが動かした量と同じ(double rate, double pc, double dg, double interest, double expected)
    {
        var (sim, w, vm) = Make();
        try
        {
            var c = w.Coef;
            Assert.Equal(0.67, c.MaxInterestShareOfRevenue.Value);   // 手の数の前提
            c.SummonParliamentRate = rate; c.ParliamentPressureRate = 0; c.ArmyPcPressure = 0;
            w.CoopParliamentCrown = 0;   // 巻き返しの門を閉じる
            double gy = Calendar.PerMonthToPerYear(w.NominalGdpPerMonth).Value;
            Assert.True(gy > 0, "前提：名目GDP が正");
            w.GovDebt = new MoneyStock(dg * gy);
            w.LastRevenuePerMonth = new MoneyPerMonth(60); w.SetTreasuryRaw(480);   // 分母＝歳入 60＋国庫 480÷12＝100（線 fx/taxchoice の③）
            w.LastInterestPerMonth = new MoneyPerMonth(interest);
            w.ParliamentControl = pc;
            Call(vm, "BuildPowerStruggle");
            var row = vm.PowerShifts.Single(r => r.Name == "破産による議会の召集");
            Assert.Empty(vm.PowerShifts.Where(r => r.Name != "破産による議会の召集"));
            double before = w.ParliamentControl;
            CrownParliament.Step(w, c);
            double actual = w.ParliamentControl - before;
            Assert.Equal(expected, actual, 1e-12);
            Assert.Equal(actual, row.Magnitude, 1e-12);
        }
        finally { vm.Shutdown(); }
    }
    /// <summary>(2352) c369sm 手で組む思想の支持（本体の関数 PolitySupportOf を呼ばず、素の関数 SupportAt と座標から組む）。</summary>
    private static (double Cur, double Rep, double Crown) HandSupport(World w)
    {
        var c = w.Coef; var agg = Ideologies.National(w);
        double S(Polity p) => Ideologies.SupportAt(agg, Ideologies.BasePolityCoord(p), c.IdeologyAffinitySlope);
        double cur = Ideologies.SupportAt(agg, PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c), c.IdeologyAffinitySlope);
        return (cur, System.Math.Max(S(Polity.ConstitutionalMonarchy), S(Polity.Republic)),
                System.Math.Max(S(Polity.Absolutist), System.Math.Max(S(Polity.Despotic), S(Polity.Shogunate))));
    }

    private static void Isolate(Coefficients c, double summon, double pressure, double army)
    { c.SummonParliamentRate = summon; c.ParliamentPressureRate = pressure; c.ArmyPcPressure = army; c.IdeologyAffinitySlope = 2.0; }

    /// <summary>(2352) 王権の巻き返しの行：門が開いた盤は行の大きさ＝率＝Step が動かした量・閉じた盤（協力度・正統性・軍の忠誠・王権の有無のどれか 1 つ）は行も動きも無い。突然変異（本体の門の 1 項を外す／画面の符号を逆にする）→赤。</summary>
    [Theory]
    [InlineData(-1.0, 0.8, 0.5, false, true)]
    [InlineData(0.0, 0.8, 0.5, false, false)]
    [InlineData(-1.0, 0.6, 0.5, false, false)]
    [InlineData(-1.0, 0.8, 0.2, false, false)]
    [InlineData(-1.0, 0.8, 0.5, true, false)]
    public void S8_王権の巻き返しの行は門が開いた時だけ_率と同じ量だけStepが削る(double coop, double legit, double allegiance, bool noCrown, bool open)
    {
        var (sim, w, vm) = Make();
        try
        {
            var c = w.Coef; Isolate(c, 0.03, 0, 0);
            w.LastInterestPerMonth = new MoneyPerMonth(0);   // 破産の召集の項を 0 に
            w.Seizure = SeizureForm.None;
            w.Crown = noCrown ? CrownForm.None : CrownForm.Absolutist;
            w.CoopParliamentCrown = coop; w.Legitimacy = legit; w.ArmyAllegiance = allegiance;
            w.ParliamentControl = 0.5;
            Call(vm, "BuildPowerStruggle");
            double before = w.ParliamentControl;
            CrownParliament.Step(w, c);
            double actual = w.ParliamentControl - before;
            var rows = vm.PowerShifts.Where(r => r.Name == "王権の巻き返し").ToList();
            if (open)
            {
                Assert.Equal(-0.03, actual, 1e-12);
                var row = Assert.Single(rows);
                Assert.Equal(0.03, row.Magnitude, 1e-12);
                Assert.StartsWith("\u2212", row.Value);   // 議会統制力を削る向き
            }
            else { Assert.Empty(rows); Assert.Equal(0, actual, 1e-12); }
        }
        finally { vm.Shutdown(); }
    }

    /// <summary>(2352) 議会の圧力の行：思想の組を 6 通り置き、手で組んだ門（代議制の支持−現政体の支持が慣性を超える）と動員が治安維持力を超えるかで、行の有無と大きさ（率×差）が Step の動きと合う。動員を封じた盤は閉じる。</summary>
    [Fact]
    public void S9_議会の圧力の行は手の門と同じ_Stepの動きと合う()
    {
        int open = 0, shut = 0;
        for (int ideo = 0; ideo < 6; ideo++)
            foreach (bool mobilized in new[] { true, false })
            {
                var (sim, w, vm) = Make();
                try
                {
                    var c = w.Coef; Isolate(c, 0, 0.05, 0); c.PolityInertia = 0.1;
                    Ideo(w, ideo, ideo);
                    w.Crown = CrownForm.None; w.Polity = Polity.Absolutist; w.Seizure = SeizureForm.None;
                    w.Legitimacy = 0.5; w.ParliamentControl = 0.3;
                    w.ReformistPower = mobilized ? 10 : 0; w.RadicalPower = 0; w.Coercion = mobilized ? 0 : 1e9;
                    var (cur, rep, _) = HandSupport(w);
                    bool gate = rep - cur > 0.1 * 0.5 && mobilized;
                    Call(vm, "BuildPowerStruggle");
                    double before = w.ParliamentControl;
                    CrownParliament.Step(w, c);
                    double actual = w.ParliamentControl - before;
                    var rows = vm.PowerShifts.Where(r => r.Name == "議会の圧力").ToList();
                    if (gate)
                    {
                        open++;
                        Assert.Equal(0.05 * (rep - cur), actual, 1e-12);
                        Assert.Equal(actual, Assert.Single(rows).Magnitude, 1e-12);
                    }
                    else { if (mobilized) shut++; Assert.Empty(rows); Assert.Equal(0, actual, 1e-12); }
                }
                finally { vm.Shutdown(); }
            }
        // (2356) 対照は動員の在る盤だけで数える（動員の無い盤は思想に関わらず閉じる＝閉の数に混ぜると、思想の差の門が全て開いても緑になる）
        Assert.True(open > 0 && shut > 0, $"対照：動員の在る盤で、門が開く盤と閉じる盤の両方が在る（開 {open}・閉 {shut}）");
    }

    /// <summary>(2352) 王権の圧力の門：思想の組 6 通りと王権の有無で、手の門（王権の形の支持が代議制の支持を超える・王権が在る）と行の有無が合い、開いた盤は統制力×率×差×正統性だけ削れる。</summary>
    [Fact]
    public void S10_王権の圧力の門は手の門と同じ_開いた盤は統制力に比例して削れる()
    {
        int open = 0, shut = 0;
        for (int ideo = 0; ideo < 6; ideo++)
            foreach (bool hasCrown in new[] { true, false })
            {
                var (sim, w, vm) = Make();
                try
                {
                    var c = w.Coef; Isolate(c, 0, 0.05, 0);
                    Ideo(w, ideo, ideo);
                    w.Crown = hasCrown ? CrownForm.Absolutist : CrownForm.None; w.Polity = Polity.Absolutist; w.Seizure = SeizureForm.None;
                    w.ReformistPower = 0; w.RadicalPower = 0; w.Legitimacy = 0.6; w.ParliamentControl = 0.7;
                    var (_, rep, crown) = HandSupport(w);
                    bool gate = hasCrown && crown > rep;
                    Call(vm, "BuildPowerStruggle");
                    double before = w.ParliamentControl;
                    CrownParliament.Step(w, c);
                    double actual = w.ParliamentControl - before;
                    var rows = vm.PowerShifts.Where(r => r.Name == "王権の圧力").ToList();
                    if (gate)
                    {
                        open++;
                        Assert.Equal(-0.7 * 0.05 * (crown - rep) * 0.6, actual, 1e-12);
                        Assert.Equal(-actual, Assert.Single(rows).Magnitude, 1e-12);
                        Assert.StartsWith("\u2212", rows[0].Value);
                    }
                    else { if (hasCrown) shut++; Assert.Empty(rows); Assert.Equal(0, actual, 1e-12); }
                }
                finally { vm.Shutdown(); }
            }
        // (2356) 対照は王権の在る盤だけで数える（王権の無い盤は思想に関わらず閉じる）
        Assert.True(open > 0 && shut > 0, $"対照：王権の在る盤で、門が開く盤と閉じる盤の両方が在る（開 {open}・閉 {shut}）");
    }

    /// <summary>(2352) 軍の圧力：兵士が王権の側（傾き＋1）の盤は行の大きさ＝率×傾き×軍の政治力（手の式 重み×兵の人口比×(1−統制力)）＝Step が削った量。兵士が議会の側（傾き−1）の盤は行も動きも無い。</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(3, false)]
    public void S11_軍の圧力の行は兵士の傾きが正の時だけ_手の式の量だけStepが削る(int soldierIdeo, bool open)
    {
        var (sim, w, vm) = Make();
        try
        {
            var c = w.Coef; Isolate(c, 0, 0, 0.02);
            Ideo(w, 0, soldierIdeo);
            w.Crown = CrownForm.Absolutist; w.Polity = Polity.Absolutist; w.Seizure = SeizureForm.None;
            w.ParliamentControl = 0.9;
            double power = c.ArmyPoliticalWeight * (w.SoldierSizeK() / System.Math.Max(1.0, w.TotalPopulation)) * (1.0 - 0.9);
            Assert.True(power > 0, "前提：軍の政治力が正");
            Call(vm, "BuildPowerStruggle");
            double before = w.ParliamentControl;
            CrownParliament.Step(w, c);
            double actual = w.ParliamentControl - before;
            var rows = vm.PowerShifts.Where(r => r.Name == "軍の圧力").ToList();
            if (open)
            {
                Assert.Equal(-0.02 * 1.0 * power, actual, 1e-12);
                Assert.Equal(-actual, Assert.Single(rows).Magnitude, 1e-12);
                Assert.StartsWith("\u2212", rows[0].Value);
            }
            else { Assert.Empty(rows); Assert.Equal(0, actual, 1e-12); }
        }
        finally { vm.Shutdown(); }
    }
}
