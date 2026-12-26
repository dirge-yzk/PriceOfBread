using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 出生と平常の死を州と層へ配る鍵の番人。（開幕に凍らせた分母〔古い設計の一覧 H25〕は 〈番号は合流が付ける〉 で消した＝出生は州の夫婦の数・番人は CoupleBirthTests。）
/// </summary>
public class DemographyBirthWeightTests
{
    [Fact]
    public void 標準のピラミッドの出産可能プールは15から49歳の割合に合う()
    {
        var c = new Coefficients();
        // ★2026-09-30 段4e 後半：標準の分母＝標準のピラミッドの出産可能プール（15〜49歳の女×カップル律速＝男女半々なら15〜49歳の割合 0.4925・旧 FertileShareStd 0.35×2 の置き換え）
        Assert.Equal(Pop.StdShare(15, 50), Simulation.FertilePool(new Pop(), c), 12);
    }

    [Fact]
    public void 州への出生の取り分は今の構成で決まる_凍結の分母で州へ配らない()
    {
        // 国の出生を州へ配る鍵は州の夫婦の数＝今の構成だけで決まり、過去の構成を覚えない（州の中の層へも同じ・〈番号は合流が付ける〉）。
        //   ★2026-10-01 (143)：旧＝POP ごとの t=0 の凍結の分母の鍵で州へも配った＝構成が t=0 から動いた POP の多い州ほど出生が膨らみ、そうでない州が痩せた
        //   （ペルシャのタブリーズは国の平均より年 7‰ 少なく産んで百六十年でピークの1/10 未満へ＝(143) 腕E2）。
        //   盤面＝2つの州（どちらも農民と工場労働者）。1か月目だけ不足州の農民の大人の女の 8 割を男へ、工場労働者の大人の男の 8 割を女へ替えて人口動態を1回（州の男女は釣り合ったまま・層の中だけが偏る）、
        //   2か月目は不足州の2つの POP を本国の州の同じ階級と全く同じ構成・同じ規模に戻して1回＝同じ階級の1人あたりの増減は2つの州で一致する。
        var sim = new Simulation(new Scenario { Seed = 1, Kind = ScenarioKind.RegionalFamine }, new NullAgent());
        var w = sim.World;
        Pop Of(int region, int cls) { foreach (var p in w.Regions[region].Pops) if (p.ClassId == cls) return p; throw new System.InvalidOperationException(); }
        void Fed() { foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; } }
        double[] manly = (double[])Of(1, 0).Ages.Clone(), womanly = (double[])Of(1, 1).Ages.Clone();
        for (int b = 3; b < 8; b++)   // 11〜50 歳の層（15〜49 歳を含む）
        {
            manly[2 * b] += 0.8 * manly[2 * b + 1]; manly[2 * b + 1] *= 0.2;
            womanly[2 * b + 1] += 0.8 * womanly[2 * b]; womanly[2 * b] *= 0.2;
        }
        Of(1, 0).Ages = manly; Of(1, 1).Ages = womanly;
        Fed(); sim.DemographicStep();
        for (int cls = 0; cls < 2; cls++) { Of(1, cls).Ages = (double[])Of(0, cls).Ages.Clone(); Of(1, cls).Size = Of(0, cls).Size; }
        Fed();
        double f0 = Of(0, 0).Size, f1 = Of(1, 0).Size, u0 = Of(0, 1).Size, u1 = Of(1, 1).Size, d0 = w.DiagDeaths;
        sim.DemographicStep();
        Assert.True(w.DiagDeaths > d0, "前提：回復期（平常の死0）の月になった");
        double gf0 = (Of(0, 0).Size - f0) / f0, gf1 = (Of(1, 0).Size - f1) / f1, gu0 = (Of(0, 1).Size - u0) / u0, gu1 = (Of(1, 1).Size - u1) / u1;
        Assert.True(System.Math.Abs(gf0 - gf1) < 1e-12 && System.Math.Abs(gu0 - gu1) < 1e-12,
            $"同じ構成・同じ規模の州の1人あたりの増減が違う（農民 {gf0:E6}・{gf1:E6}／工場労働者 {gu0:E6}・{gu1:E6}）＝州への出生の取り分が過去の構成を覚えている");
    }

    [Fact]
    public void 平常の死は年齢の構成で配る_年寄りの多いPOPほど多く死ぬ()
    {
        // ★2026-10-01 (143)：平常の死＝国の平常の死の率×年齢の指数（その POP の年齢の構成で平常の死の年齢の重みを平均した値）×規模。
        //   盤面＝同じ階級の対（本国の州と不足州の農民・同じ構成）。1か月目は同じ構成で回し、2か月目の前に片方の 51〜60 の男の8割を 71歳以上の男へ移す
        //   （夫婦になれる 15〜49 歳は動かない＝出生の取り分は同じ）＝2か月目の1人あたりの増減は年寄りの多い方が小さい（旧＝POP の間は規模に比例＝同じ率）。
        //   ★〈番号は合流が付ける〉 盤面だけ直した（主張は同じ）：移す層の番号が年齢 8 層の時のまま（11 層では 21〜30 歳→41〜50 歳）で、「出生の取り分は同じ」の前提が崩れていた。
        var sim = new Simulation(new Scenario { Seed = 1, Kind = ScenarioKind.RegionalFamine }, new NullAgent());
        var w = sim.World;
        Pop Of(int region) { foreach (var p in w.Regions[region].Pops) if (p.ClassId == 0) return p; throw new System.InvalidOperationException(); }
        void Fed() { foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; } }
        var young = Of(0); var old = Of(1);
        Fed(); sim.DemographicStep();   // 同じ構成で 1 か月
        old.Ages = (double[])young.Ages.Clone();
        Assert.Equal(11, Pop.Layout.Bands);   // 前提：年齢の層の番号（8＝51〜60 歳・10＝71 歳以上）
        double move = 0.8 * old.Ages[16];
        old.Ages[16] -= move; old.Ages[20] += move;   // 男の 51〜60 → 71歳以上（15〜49歳の外どうし＝出生の取り分は同じ）
        var mw = Pop.MortalityWeights(w.Coef.CrudeBirthRatePerYear.Value);
        double gapYear = move * (mw[20] - mw[16]);   // 年齢の重みの差（1人あたり・年）
        Fed();
        double y0 = young.Size, o0 = old.Size, d0 = w.DiagDeaths;
        sim.DemographicStep();
        Assert.True(w.DiagDeaths > d0, "前提：回復期（平常の死0）の月になった");
        double gy = (young.Size - y0) / y0, go = (old.Size - o0) / o0;
        Assert.True(gy - go > Calendar.PerYearToPerMonth(0.2 * gapYear), $"年寄りの多い POP が多く死なない（1人あたりの増減 若 {gy:E4}・老 {go:E4}・年齢の重みの差の月 {Calendar.PerYearToPerMonth(gapYear):E4}）");
    }
}
