using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1676) c201cd：A058 束 5 徴兵の深さの倍率を消した（深さの重み 3 本・床・皆兵の法の倍率を Military.Step の式から外した）。事前登録 measurements/m1676_20261207_prereg_cd.txt [7]。
/// 戦時の州の目標＝max(席, min(器, 割合×母数))・割合＝ConscriptionFraction（総動員なら MobilizationConscriptFrac との大きい方）＝戦線の数・敵の陸軍の比・厭戦・法の段で変わらない。
/// 盤面は試験の中で置く（仏英〔①は仏英普墺〕の MultiNationSim に戦争を足す）。期待は試験が自分で組む（EstablishmentOf と WarSeat を呼ばない）。
/// 兵を州の母数に比例して置く（前＝0.01×母数）＝州の席との差が全ての州で同じ符号＝MoveToVacantSeats が兵を動かさない盤面。
/// 突然変異の表＝事前登録 [10]（μ0 旧の形→①②③④・μ1 法の倍率→②③④・μ2 戦線の項→①・μ3 器の min を外す→③・μ4 厭戦の項→① と WarExitFromCapacityTests の徴兵の深さの試験）。</summary>
public class ConscriptDepthRemovalTests
{
    private sealed record Board(MultiNationSim Sim, World W, Coefficients C);

    /// <summary>先頭の国（仏）を法 law に置き、戦争 1 本（仏×英）を足す。cheap＝1 人の費用を 1e-4 倍（器が割合の項を押さえない）・spending≥0＝軍事費の割合を置く。</summary>
    private static Board Make(ConscriptionLaw law, bool cheap, double spending, bool atWar = true, bool four = false)
    {
        NationConfig[] cfg = four
            ? [NationConfig.France(), NationConfig.Britain(), NationConfig.Prussia(), NationConfig.Austria()]
            : [NationConfig.France(), NationConfig.Britain()];
        var sim = new MultiNationSim(cfg, seed: 1789);
        sim.StepQuarter();   // 開幕の直後は歳入が無い＝器 0（1 四半期を進めて器と賃金を立てる）
        sim.Diplomacy.Wars.Clear();
        var w = sim.Nations[0].World; var c = w.Coef;
        w.ConscriptionLaw = law;
        w.Mobilized = false;
        if (cheap) { c.MilitaryEnvelopeShare = new Share(c.MilitaryEnvelopeShare.Value * 1e4); }   // 器の割合を 1e4 倍＝1 人の費用を 1e-4 倍にした時と同じ席の数（装備の単価は触らない・(1933)）
        if (spending >= 0) w.SetMilitarySpending(new Share(spending), w.NavalSpendShare);
        if (atWar) sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower!, Score = 0 });
        w.SelfPower!.WarExhaustion = 0;
        sim.Nations[1].World.SelfPower!.ArmySkillMul = 0.01;   // 敵の陸軍を弱く（旧の形の敵の比の項 0）
        return new Board(sim, w, c);
    }

    private static Pop? SoldierOf(Region r) { foreach (var p in r.Pops) if (p.IsSoldier) return p; return null; }

    private static double[] Sizes(World w)
    {
        var s = new double[w.Regions.Count];
        for (int i = 0; i < s.Length; i++) s[i] = SoldierOf(w.Regions[i])?.Size ?? double.NaN;
        return s;
    }

    /// <summary>州ごとの母数（Military.RegionManpower）と器（軍事費の器÷試験が組む 1 人の費用を母数の比で按分）。</summary>
    private static (double[] Man, double[] Econ, double NatMan, double EconNat) Shares(World w, Coefficients c)
    {
        int n = w.Regions.Count;
        var man = new double[n]; double nat = 0, earn = 0, size = 0, heads = 0, food = 0;
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        for (int i = 0; i < n; i++)
        {
            var r = w.Regions[i];
            double m = Military.RegionManpower(r, c);
            man[i] = m > 0 ? m : 0; nat += man[i];
            if (!(m > 0)) continue;
            earn += RecruitWageLaborPriceTests.HandBill(r, c);   // (1826) c246rw 新しい規則の手の和（人力の労働の売れた量×州の値段）
            var pool = RecruitWageLaborPriceTests.HandPool(r, c); size += keep ? pool.Heads : pool.Adults; heads += pool.Heads; food += RecruitWageLaborPriceTests.HandFoodSum(r, c);   // (2199) 食の分
        }
        double equip = 0;
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
            if (c.MilitaryGoods[b] < Catalog.RefPrices.Length) equip += c.MilitaryUpkeepScale * c.MilitaryRates[b] * Catalog.RefPrices[c.MilitaryGoods[b]];
        double per = (size > 1e-9 ? earn / size : 0) + (heads > 1e-9 ? food / heads : 0) + equip * w.CostPriceLevel;
        double econNat = per > 1e-9 ? Military.EnvelopeOf(w, c) / per : 0;
        var econ = new double[n];
        for (int i = 0; i < n; i++) econ[i] = nat > 1e-9 ? econNat * man[i] / nat : 0;
        return (man, econ, nat, econNat);
    }

    /// <summary>兵を母数に比例して置く（前＝k×母数）。母数は兵の POP の男も数える（RegionManpower）＝置き直しを 8 回くり返して不動点へ寄せ、最後の母数と器を返す。</summary>
    private static (double[] Man, double[] Econ, double NatMan, double EconNat) Proportional(World w, Coefficients c, double k)
    {
        var sh = Shares(w, c);
        for (int it = 0; it < 8; it++)
        {
            for (int i = 0; i < w.Regions.Count; i++) if (SoldierOf(w.Regions[i]) is { } s) s.Size = k * sh.Man[i];
            sh = Shares(w, c);
        }
        return sh;
    }

    /// <summary>州 i の徴募の期待（目標 desired・率 rate）＝前＋池の大きさで按分した引き。引きの上限（池の半分・年齢の端）が効く州は NaN（期待を組まない）。</summary>
    private static double Expect(World w, Coefficients c, int i, double before, double desired, double rate)
    {
        var r = w.Regions[i];
        Pop? a = null, b = null;
        foreach (var p in r.Pops)
        {
            if (p.IsSoldier) continue;
            if (p.ClassId == c.SoldierRecruitClassA) a ??= p;
            else if (p.ClassId == c.SoldierRecruitClassB) b ??= p;
        }
        double delta = rate * (desired - before);
        if (!(delta > 0)) return before;
        double sa = a?.Size ?? 0, sb = b?.Size ?? 0, pool = sa + sb;
        if (pool < 1e-9 || delta > pool * 0.5) return double.NaN;
        double hi = Military.DraftAgeHi(w);
        double da = delta * (sa / pool), db = delta * (sb / pool);
        if (a is not null && da > a.Size * a.AgeShare(20, hi, 0)) return double.NaN;
        if (b is not null && db > b.Size * b.AgeShare(20, hi, 0)) return double.NaN;
        double s = before;
        if (a is not null && da >= 1e-12) s += da;
        if (b is not null && db >= 1e-12) s += db;
        return s;
    }

    private static void Near(double want, double got, string what) =>
        Assert.True(System.Math.Abs(want - got) <= 1e-9 * System.Math.Max(1e-6, System.Math.Abs(want)), $"{what}：期待 {want:G17}・実 {got:G17}");

    /// <summary>① 戦線の数（1→3 本）・敵の陸軍の比（敵の熟練 0.01→100）・厭戦（0→0.95）を変えても、Step の後の州ごとの兵がビットで同じ。旧の形（深さの 3 項）で赤。</summary>
    [Fact]
    public void T1_戦線の数と敵の陸軍の比と厭戦を変えても徴募の目標は変わらない()
    {
        double[] Run(bool deep)
        {
            var b = Make(ConscriptionLaw.Universal, cheap: true, spending: -1, four: true);
            var sh = Proportional(b.W, b.C, 0.01);
            if (deep)
            {
                for (int k = 2; k < 4; k++) b.Sim.Diplomacy.Wars.Add(new War { A = b.W.SelfPower!, B = b.Sim.Nations[k].World.SelfPower!, Score = 0 });
                for (int k = 1; k < 4; k++) b.Sim.Nations[k].World.SelfPower!.ArmySkillMul = 100;
                b.W.SelfPower!.WarExhaustion = 0.95;
            }
            Assert.Equal(deep ? 3 : 1, b.Sim.Diplomacy.Wars.Count);
            Assert.True(sh.EconNat > b.C.ConscriptionFraction.Value * sh.NatMan * 1.01, $"前提が崩れた：器 {sh.EconNat:G6} が割合の項 {b.C.ConscriptionFraction.Value * sh.NatMan:G6} を押さえる");
            Military.Step(b.W, b.C, atWar: true);
            return Sizes(b.W);
        }
        var shallow = Run(false); var deep = Run(true);
        int grew = 0;
        for (int i = 0; i < shallow.Length; i++)
        {
            Assert.Equal(shallow[i], deep[i]);
            if (!double.IsNaN(shallow[i]) && shallow[i] > 0) grew++;
        }
        Assert.True(grew > 0, "前提が崩れた：兵のいる州が無い");
    }

    /// <summary>② 皆兵と選抜で Step の後の州ごとの兵が同じ（割合の項が同じ）。残る差は引く年齢の端（DraftAgeHi 50 と 40）＝皆兵は 40〜50 歳の層も引く。旧の形（皆兵 2.5 倍）で赤。</summary>
    [Fact]
    public void T2_皆兵と選抜は割合の項が同じで違いは引く年齢の端だけ()
    {
        (double[] Size, double[] Old) Run(ConscriptionLaw law)
        {
            var b = Make(law, cheap: true, spending: -1);
            var sh = Proportional(b.W, b.C, 0.01);
            Military.Step(b.W, b.C, atWar: true);
            var old = new double[b.W.Regions.Count];
            for (int i = 0; i < old.Length; i++) old[i] = SoldierOf(b.W.Regions[i]) is { } s ? s.AgeShare(40, 50, 0) : double.NaN;
            return (Sizes(b.W), old);
        }
        var sel = Run(ConscriptionLaw.Selective); var uni = Run(ConscriptionLaw.Universal);
        var w = Make(ConscriptionLaw.Universal, cheap: true, spending: -1).W;
        Assert.Equal(50.0, Military.DraftAgeHi(w));
        w.ConscriptionLaw = ConscriptionLaw.Selective;
        Assert.Equal(40.0, Military.DraftAgeHi(w));
        int n = 0, older = 0;
        for (int i = 0; i < sel.Size.Length; i++)
        {
            if (double.IsNaN(sel.Size[i])) continue;
            Near(sel.Size[i], uni.Size[i], $"州 {i} の兵（選抜と皆兵）");
            if (sel.Size[i] > 0) n++;
            if (uni.Old[i] > sel.Old[i] + 1e-9) older++;
        }
        Assert.True(n > 0, "前提が崩れた：兵のいる州が無い");
        Assert.True(older > 0, "皆兵の兵の 40〜50 歳の割合が選抜より大きい州が無い（年齢の端の差が残っていない）");
    }

    /// <summary>③ 器が割合の項より大きい盤面：州の兵＝前＋率×(割合×母数−前)。器が小さい盤面：器＜割合の項の州で 兵＝前＋率×(器−前)。旧の形・法の倍率・器の min を外す形で赤。</summary>
    [Theory]
    [InlineData(ConscriptionLaw.Selective)]
    [InlineData(ConscriptionLaw.Universal)]
    public void T3_目標は器が大きい国で割合かける母数_器が小さい国で器(ConscriptionLaw law)
    {
        foreach (bool cheap in new[] { true, false })
        {
            var b = Make(law, cheap, cheap ? -1 : 0.2);
            var sh = Proportional(b.W, b.C, 0.01);
            double frac = b.C.ConscriptionFraction.Value, rate = b.C.ConscriptionRatePerMonth.Value;
            var before = Sizes(b.W);
            var want = new double[before.Length];
            int bound = 0, free = 0;
            for (int i = 0; i < before.Length; i++)
            {
                want[i] = double.NaN;
                if (double.IsNaN(before[i]) || !(sh.Man[i] > 0)) continue;
                double warMan = frac * sh.Man[i];
                bool econBinds = sh.Econ[i] < warMan;
                if (cheap == econBinds) continue;   // 大きい盤面は割合の項の州・小さい盤面は器の州だけ
                want[i] = Expect(b.W, b.C, i, before[i], econBinds ? sh.Econ[i] : warMan, rate);
                if (double.IsNaN(want[i])) continue;
                if (econBinds) bound++; else free++;
            }
            Assert.True(cheap ? free >= 3 : bound >= 3, $"前提が崩れた：{law} 盤面 cheap={cheap} で期待を組めた州 割合 {free}・器 {bound}（器の国の和 {sh.EconNat:G6}・母数 {sh.NatMan:G6}）");
            Military.Step(b.W, b.C, atWar: true);
            var after = Sizes(b.W);
            for (int i = 0; i < after.Length; i++)
                if (!double.IsNaN(want[i])) Near(want[i], after[i], $"{law} cheap={cheap} 州 {b.W.Regions[i].Name}");
        }
    }

    /// <summary>④ 総動員の戦時は 兵＝前＋率×(0.22×母数−前)（器が大きい盤面）。平和は目標が席（前＋平時の率×(席−前)・席＝min(器, MaxSoldierFraction×母数) の按分）へ戻る。</summary>
    [Theory]
    [InlineData(ConscriptionLaw.Selective)]
    [InlineData(ConscriptionLaw.Universal)]
    public void T4_総動員で割合が022へ上がり平和で目標は席へ戻る(ConscriptionLaw law)
    {
        foreach (bool war in new[] { true, false })
        {
            var b = Make(law, cheap: true, spending: -1, atWar: war);
            b.W.Mobilized = war;
            var sh = Proportional(b.W, b.C, 0.01);
            Assert.True(b.C.MobilizationConscriptFrac.Value > b.C.ConscriptionFraction.Value, "前提が崩れた：総動員の割合が戦時の割合を超えない");
            double seatsNat = System.Math.Min(sh.EconNat, b.C.MaxSoldierFraction.Value * sh.NatMan);
            double rate = war ? b.C.ConscriptionRatePerMonth.Value : b.C.SoldierMigrationRatePerMonth.Value;
            var before = Sizes(b.W);
            var want = new double[before.Length];
            int n = 0;
            for (int i = 0; i < before.Length; i++)
            {
                want[i] = double.NaN;
                if (double.IsNaN(before[i]) || !(sh.Man[i] > 0)) continue;
                double desired = war ? b.C.MobilizationConscriptFrac.Value * sh.Man[i] : seatsNat * (sh.Man[i] / sh.NatMan);
                if (war) Assert.True(sh.Econ[i] > desired * 1.01, $"前提が崩れた：州 {i} の器 {sh.Econ[i]:G6} が総動員の割合の項 {desired:G6} を押さえる");
                want[i] = Expect(b.W, b.C, i, before[i], desired, rate);
                if (!double.IsNaN(want[i])) n++;
            }
            Assert.True(n >= 3, $"前提が崩れた：{law} war={war} で期待を組めた州 {n}");
            Military.Step(b.W, b.C, atWar: war);
            var after = Sizes(b.W);
            for (int i = 0; i < after.Length; i++)
                if (!double.IsNaN(want[i])) Near(want[i], after[i], $"{law} war={war} 州 {b.W.Regions[i].Name}");
        }
    }
}
