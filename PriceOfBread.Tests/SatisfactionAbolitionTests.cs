using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>試験の盤面で充足の比（Pop.NeedFill＝NeedMet÷NeedTotal）を置く足場。(1746) 満足度の欄を消した＝比は需要の台帳の 2 欄から読む。
/// 分母は 2 の冪の小さな値（2^-20）＝比は v と全ビットで同じ・食と合わせた充足（SupplyFill）への影響を 1e-6 の桁に抑える（旧＝欄を置いても SupplyFill は動かなかった）。</summary>
internal static class FillBoard
{
    internal const double Den = 1.0 / 1048576;
    internal static void SetFill(this Pop p, double v) { p.NeedTotal = Den; p.NeedMet = v * Den; }
}

/// <summary>
/// (1746) c222sa：満足度の値 Pop.Satisfaction を消して不満度へ一本化した（台帳 B018・作者 11-25「はい。不満度はあくまで政治アクションの値です。
/// そもそも、不満度が高い状態が長いのであれば、闘争度も高まっている筈です」）。充足の比は不満度の材料（R−s の s と生活の参照点）としてだけ残る。
/// 犯罪の母体は大衆の規模×闘争度・協力度は −符号つきの不満度 − 大衆の闘争度・天命は符号つきの不満度と飢えの項・一党支配の侵食とブルジョア独裁の引力は満足度の門なし
/// （符号つきの不満度＝WantWeight×大衆の平均 R−s＝中立点は参照点・事前登録の追記 1）。
/// 盤面は試験の中で置く。期待値は試験の中のリテラルと規則の式（係数は盤面の値）で書き、本体の関数の返り値から作らない。
/// 突然変異（measurements/m1746_20261209/mut_sa.txt）：μ1 犯罪に (1−比) を戻す→T2・μ2 一党支配の門に満足度の平均を戻す→T3a・
/// μ3 不満度の材料の s を 1.0 に固定→T1・μ4 World に MeanSatisfactionPol を戻す→名簿の番人・
/// μ5 天命に満足度の水準を戻す→T3b・μ6 協力度に満足度の水準を戻す→T3c・μ7 犯罪の母体を全ての POP へ戻す→T2・μ8 協力度を Clamp(−闘争度) へ戻す→T5。
/// </summary>
[Collection("Instruments")]
public class SatisfactionAbolitionTests
{
    [Fact]
    public void T1_不満度のRマイナスsのsは充足の比()
    {
        var w = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()).World;
        var c = new Coefficients();
        Assert.Equal(0.8, c.WantWeight);   // 手計算のリテラルの前提
        var coord = PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c);
        var a = new Pop { ClassId = 2, ClassName = "甲", Size = 10, NeedMet = 3, NeedTotal = 4, LivingRef = 0.9 };
        var b = new Pop { ClassId = 2, ClassName = "乙", Size = 10, NeedMet = 0, NeedTotal = 0, LivingRef = -1 };
        Assert.Equal(0.75, a.NeedFill);
        Assert.Equal(1.0, b.NeedFill);                 // 分母 0＝旧の書き手と同じく 1
        Assert.Equal(a.NeedFill, a.Satisfaction);      // 読み口は比そのもの
        Assert.Equal(0.15, Politics.LivingWant(a), 12);
        Assert.Equal(0.8 * 0.15, Politics.Discontent(w, c, a, coord, 0), 12);
        Assert.Equal(0.0, Politics.LivingWant(b));     // 参照点が未設定なら今の比＝失望 0
        a.NeedMet = 4.5;                               // 比が 1 を超える台帳でも s は 1 で切れる
        Assert.Equal(1.0, a.NeedFill);
        Assert.Equal(0.0, Politics.Discontent(w, c, a, coord, 0));
    }

    private static World CrimeBoard(double fill, double milBase)
    {
        var w = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()).World;
        w.Coef.CrimeOrderPerPop = 1e12;   // 秩序をほぼ 0 へ（犯罪率が立つ盤面）
        int i = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops) { p.Militancy = milBase + 0.1 * (i++ % 3); p.SetFill(fill); p.LastEarnedPerMonth = new MoneyPerMonth(1000); }
        return w;
    }

    private static (double[] Rate, double[] Sav) RunCrime(World w)
    {
        Crime.Step(w, w.Coef);
        return ([.. w.Regions.Select(r => r.CrimeRate)], [.. w.AllPops().Select(p => p.Savings.Value)]);
    }

    [Fact]
    public void T2_犯罪の率と移しは規模と闘争度だけで充足の比に依らない()
    {
        var lo = CrimeBoard(0.2, 0.3); var hi = CrimeBoard(0.9, 0.3);
        var (rLo, sLo) = RunCrime(lo); var (rHi, sHi) = RunCrime(hi);
        Assert.True(rLo.Count(x => x > 0) >= 3, $"前提：犯罪率の立つ州が少ない（{rLo.Count(x => x > 0)}）");
        Assert.Equal(rLo, rHi);   // 比だけが違う 2 盤面で率は全ビット同じ
        Assert.Equal(sLo, sHi);   // 盗みの移しも同じ
        // 規則の式（犯罪率＝基礎×(1−秩序)×Clamp01(重み×Σ規模×闘争度÷州の人口)×(1＋都市の重み×都市の割合)）
        var c = lo.Coef; int checkedRegions = 0;
        foreach (var r in lo.Regions)
        {
            double pop = r.SumPopulation(); if (pop < 1e-9) continue;
            double crim = 0; foreach (var p in r.Pops) if (p.IsCommoner && !p.IsModernElite) crim += p.Size * p.Militancy;   // 母体は大衆だけ
            double v = c.CrimeMilitancyWeight * crim / pop; v = v > 1 ? 1 : v < 0 ? 0 : v;
            double expect = c.CrimeBase * (1.0 - lo.PublicOrder) * v * (1.0 + c.CrimeUrbanWeight * r.SumUrbanPopulation() / pop);
            Assert.Equal(expect, r.CrimeRate, 12);
            checkedRegions++;
        }
        Assert.True(checkedRegions >= 3);
        Assert.True(lo.AllPops().Any(p => !(p.IsCommoner && !p.IsModernElite) && p.Militancy > 0 && p.Size > 0), "前提：闘争度を持つ上層が盤面に無い");
        // 上層は盗みを受け取らない（貯えが増えない）
        var all0 = CrimeBoard(0.2, 0.3); var before = all0.AllPops().Select(p => p.Savings.Value).ToArray(); RunCrime(all0);
        var pops0 = all0.AllPops().ToArray(); int upper = 0;
        for (int k = 0; k < pops0.Length; k++)
            if (!(pops0[k].IsCommoner && !pops0[k].IsModernElite)) { Assert.True(pops0[k].Savings.Value <= before[k], $"上層 {pops0[k].ClassName} が盗みを受け取った"); upper++; }
        Assert.True(upper >= 3, $"前提：上層の POP が少ない（{upper}）");
        // 陽性の対照：闘争度を上げると率が上がる
        var (rMil, _) = RunCrime(CrimeBoard(0.2, 0.6));
        Assert.True(rMil.Sum() > rLo.Sum() * 1.2, $"闘争度で率が動かない（{rLo.Sum()} → {rMil.Sum()}）");
    }

    private static World ParlBoard(double fill, double refOffset = 0, double mil = 0.2)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(3);
        var w = sim.World;
        w.Polity = Polity.ConstitutionalMonarchy; w.ParliamentEnabled = true;
        foreach (var p in w.AllPops()) { p.SetFill(fill); p.LivingRef = fill + refOffset; p.Militancy = mil; }   // 既定は参照点＝比＝R−s が 0（比だけが違う 2 盤面で R−s も同じ）
        return w;
    }

    private static (double Dom, double Mandate, bool SatTerm, double Coop) PoliticsOnce(double fill, double refOffset = 0)
    {
        var w = ParlBoard(fill, refOffset);
        w.PartySeats[0] = 0.9; w.PartySeats[1] = 0.05; w.PartySeats[2] = 0.05;
        w.Explain = new ExplainLedger();
        Politics.Step(w, w.Coef);
        double dom = w.Explain.Get("Legitimacy").Where(t => t.Reason.StartsWith("一党支配")).Sum(t => t.Delta);
        bool satTerm = w.Explain.Get("DynasticMandate").Any(t => t.Reason.Contains("満足"));
        CrownParliament.Step(w, w.Coef);
        return (dom, w.DynasticMandate, satTerm, w.CoopPublicRegime);
    }

    [Fact]
    public void T3_一党支配の侵食と天命と協力度は充足の比の水準でなく参照点との差で動く()
    {
        var lo = PoliticsOnce(0.2); var hi = PoliticsOnce(0.9);   // 旧の門（大衆の満足度 0.43 未満）なら lo だけが侵食した盤面
        Assert.True(lo.Dom < 0, $"前提：一党支配の侵食が立っていない（{lo.Dom}）");
        Assert.Equal(lo.Dom, hi.Dom);            // T3a：比が門の上でも下でも同じ侵食
        Assert.Equal(lo.Mandate, hi.Mandate);    // T3b：天命は満足度の水準を読まない（R−s が同じなら同じ）
        Assert.False(lo.SatTerm); Assert.False(hi.SatTerm);
        Assert.Equal(lo.Coop, hi.Coop);          // T3c：協力度は満足度の水準を読まない
        // 天命の陽性の対照：暮らしが参照点より悪い（R−s＞0）と下がり、良い（R−s＜0）と上がる
        double mWorse = PoliticsOnce(0.5, +0.2).Mandate, mSame = PoliticsOnce(0.5).Mandate, mBetter = PoliticsOnce(0.5, -0.2).Mandate;
        Assert.True(mWorse < mSame && mSame < mBetter, $"天命が R−s の向きに動かない（{mWorse} {mSame} {mBetter}）");
        // 協力度の主張＝Clamp(−0.8×(R−s) − 大衆の闘争度, −1, 1)（WantWeight 0.8・手計算のリテラル）
        Assert.Equal(0.8, new Coefficients().WantWeight);
        var w = ParlBoard(0.5);
        CrownParliament.Step(w, w.Coef);
        Assert.Equal(-0.2, w.CoopPublicRegime, 12);
        foreach (var p in w.AllPops()) p.Militancy = 0.7;
        CrownParliament.Step(w, w.Coef);
        Assert.Equal(-0.7, w.CoopPublicRegime, 12);
        var worse = ParlBoard(0.5, +0.25); CrownParliament.Step(worse, worse.Coef);
        Assert.Equal(-0.4, worse.CoopPublicRegime, 12);   // −0.8×0.25 − 0.2
        var better = ParlBoard(0.5, -0.25, 0.0); CrownParliament.Step(better, better.Coef);
        Assert.Equal(0.2, better.CoopPublicRegime, 12);   // 正の側（−0.8×(−0.25) − 0）
    }

    /// <summary>T5：協力度が正なら政体の実績は負から戻る（反証の高〈実績が負に張り付く片方向の錠〉の番人）。毎四半期の式＝実績×(1−減衰)＋積む率×協力度×Clamp01(在任÷(4×年数))。</summary>
    [Fact]
    public void T5_協力度が正なら政体の実績は負から正へ戻る()
    {
        var w = ParlBoard(0.5, -0.25, 0.0);   // 協力度＋0.2 の盤面
        var c = w.Coef;
        for (int i = 0; i < 4; i++) w.RegimeTrackRecord[i] = -0.01;
        w.RegimeTenureQuarters = 400;
        int steps = 0, gained = 0;
        for (; steps < 40; steps++)
        {
            var before = (double[])w.RegimeTrackRecord.Clone();
            CrownParliament.Step(w, c);
            int fam = w.Polity switch { Polity.Absolutist or Polity.Despotic or Polity.Shogunate => 0, Polity.ConstitutionalMonarchy or Polity.Republic => 1, Polity.MilitaryDictatorship or Polity.BourgeoisDictatorship => 2, _ => 3 };
            Assert.True(w.CoopPublicRegime > 0, $"前提：協力度が正でない（{w.CoopPublicRegime}）");
            double gate = Math.Clamp(w.RegimeTenureQuarters / (4.0 * c.RegimeRecordSuccessTenureGate), 0, 1);
            double expect = Math.Clamp(before[fam] * (1.0 - c.RegimeRecordDecay) + c.RegimeRecordAccumRate * w.CoopPublicRegime * gate, -1, 1);
            Assert.Equal(expect, w.RegimeTrackRecord[fam], 12);
            if (w.RegimeTrackRecord[fam] > before[fam]) gained++;
        }
        Assert.True(gained >= 30, $"実績が積み上がらない（{gained}/{steps}）");
        Assert.True(w.RegimeTrackRecord.Max() > 0, $"実績が負に張り付いた（{string.Join(",", w.RegimeTrackRecord)}）");
    }

    [Fact]
    public void T4_2国で犯罪の移しはお金と人口を保存し非有限が出ない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.Run(6);
        int moved = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            w.Coef.CrimeOrderPerPop = 1e12;
            int i = 0;
            foreach (var p in w.AllPops()) { p.Militancy = 0.3 + 0.1 * (i++ % 3); p.LastEarnedPerMonth = new MoneyPerMonth(1000); }
            double sav0 = w.AllPops().Sum(p => p.Savings.Value), size0 = w.AllPops().Sum(p => p.Size);
            var before = w.AllPops().Select(p => p.Savings.Value).ToArray();
            Crime.Step(w, w.Coef);
            var after = w.AllPops().Select(p => p.Savings.Value).ToArray();
            moved += before.Zip(after).Count(t => t.First != t.Second);
            Assert.Equal(sav0, w.AllPops().Sum(p => p.Savings.Value), sav0 * 1e-12);
            Assert.Equal(size0, w.AllPops().Sum(p => p.Size));
            var coord = PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, w.Coef);
            foreach (var p in w.AllPops())
            {
                Assert.True(double.IsFinite(p.NeedFill) && double.IsFinite(p.Savings.Value));
                Assert.True(double.IsFinite(Politics.Discontent(w, w.Coef, p, coord, 0)));
            }
            Assert.True(double.IsFinite(w.CrimeRate) && double.IsFinite(Politics.AvgMassDiscontent(w)));
        }
        Assert.True(moved > 0, "前提：盗みの移しが 1 件も無い");
    }
}
