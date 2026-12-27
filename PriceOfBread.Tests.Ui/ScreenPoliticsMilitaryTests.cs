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
}
