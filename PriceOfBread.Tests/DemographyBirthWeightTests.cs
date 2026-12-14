using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 出生配分の分母の番人。（旧＝凍結分母の是正の休眠 FertileAbsoluteBlend の ON 経路の検証〔作者裁定 2026-08-16〕が 3 本あった＝2026-10-25 (551) で旗ごと削除。
/// 凍結分母 init〔popごと t=0〕が残す穴は古い設計の一覧 H25〔9-2 と一緒に直す〕。）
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
        // ★2026-10-01 (143)（線2 後半・飢えで州が痩せる型の残り）：国の出生を州へ配る鍵は**州の出産年齢の女性の実数**（今の出産可能のプール×規模の和）。
        //   旧＝POP ごとの t=0 の凍結の分母の鍵で州へも配った＝構成が t=0 から動いた POP の多い州ほど出生が膨らみ、そうでない州が痩せた
        //   （ペルシャのタブリーズは国の平均より年 7‰ 少なく産んで百六十年でピークの1/10 未満へ＝(143) 腕E2）。州の中の階級へは旧の鍵のまま（9-2）。
        //   盤面＝2つの州（どちらも農民と工場労働者）。1か月目だけ不足州の2つの POP を同じ「出産年齢の女性が少ない」構成にして人口動態を1回（凍結の分母が小さく捕まる）、
        //   2か月目は不足州の2つの POP を本国の州の同じ階級と全く同じ構成・同じ規模に戻して1回＝同じ階級の1人あたりの増減は2つの州で一致する。
        var sim = new Simulation(new Scenario { Seed = 1, Kind = ScenarioKind.RegionalFamine }, new NullAgent());
        var w = sim.World;
        Pop Of(int region, int cls) { foreach (var p in w.Regions[region].Pops) if (p.ClassId == cls) return p; throw new System.InvalidOperationException(); }
        void Fed() { foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; } }
        var skew = (double[])Of(1, 0).Ages.Clone();
        for (int k = 3; k < 10; k += 2) { skew[k - 1] += 0.8 * skew[k]; skew[k] *= 0.2; }   // 10〜49 の女性の8割を男へ
        Of(1, 0).Ages = (double[])skew.Clone(); Of(1, 1).Ages = (double[])skew.Clone();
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

    // (1898) c264bw：州の中の階級への出生の配りを、州どうしの配りと同じ鍵〈規模×今の出産可能のプール〉にそろえた（旧＝今のプール÷開幕に凍らせたプール）。
    //   国の出生の総数は凍結の分母のまま（massBirthWeight×率・H25 の残り）。事前登録 measurements/m1898_20261215_prereg_bw.txt。
    static Pop OfCls(World w, int region, int cls) { foreach (var p in w.Regions[region].Pops) if (p.ClassId == cls) return p; throw new System.InvalidOperationException(); }
    static void FedAll(World w) { foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; } }

    [Fact]
    public void 州の中の出生は規模と今のプールに比例する_開幕の凍結の分母に依らない()
    {
        // 新1：同じ州に、今の構成と規模が同じで開幕の凍結の分母（InitialFertileShare）だけが 2 倍違う 2 つの POP を置く。
        //   新しい配り＝出生は規模×今のプールに比例＝2 つの POP の 1 人あたりの増減は一致する。旧の配り（今÷凍結）では分母の小さい方が 2 倍産む。
        var sim = new Simulation(new Scenario { Seed = 1, Kind = ScenarioKind.RegionalFamine }, new NullAgent());
        var w = sim.World;
        FedAll(w); sim.DemographicStep();   // 凍結の分母を捕まえる
        Pop a = OfCls(w, 0, 0), b = OfCls(w, 0, 1);
        b.Ages = (double[])a.Ages.Clone(); b.Size = a.Size;
        b.InitialFertileShare = new Share(0.5 * a.InitialFertileShare.Value);
        Assert.True(a.InitialFertileShare.Value > 0 && b.InitialFertileShare.Value < a.InitialFertileShare.Value, "前提：凍結の分母が違う");
        FedAll(w);
        double a0 = a.Size, b0 = b.Size, births0 = w.DiagBirths;
        sim.DemographicStep();
        Assert.True(w.DiagBirths > births0, "前提：出生がある月");
        double ga = (a.Size - a0) / a0, gb = (b.Size - b0) / b0;
        double perCapBirth = (w.DiagBirths - births0) / System.Linq.Enumerable.Sum(System.Linq.Enumerable.SelectMany(w.Regions, r => r.Pops), p => p.IsSoldier ? 0 : p.Size);
        Assert.True(System.Math.Abs(ga - gb) < 1e-6 * perCapBirth,
            $"同じ構成・同じ規模の POP の 1 人あたりの増減が凍結の分母で違う（{ga:E8}・{gb:E8}・1 人あたりの出生の目安 {perCapBirth:E4}）");
    }

    [Fact]
    public void 出生の配りは州の取り分と州の中の取り分の積_州ごとと国の和が総数に閉じる()
    {
        // 新2・新3：凍結の分母を捕まえた後、構成と凍結の分母をばらばらに崩して 1 か月回す。
        //   各 POP の出生＝規模の増え＋平常の死（国の平常の死の率×規模×年齢の指数・飢えは Fed で 0）を盤面から組み立て、
        //   ①POP の出生÷総数＝規模×今のプール÷国の和（州の取り分×州の中の取り分）②州ごとの和＝州の取り分×総数 ③国の和＝総数
        //   ④総数＝粗出生（月）×出生率×Σ規模×今のプール÷凍結の分母（国の総数の式は変えない）を確かめる。
        //   ④はこの線（1898）の範囲の確かめ（総数を変えていないこと）。9-2（古い設計の一覧 H25）で総数の側の凍結の分母を直す線が書き換える。
        var sim = new Simulation(new Scenario { Seed = 1, Kind = ScenarioKind.RegionalFamine }, new NullAgent());
        var w = sim.World;
        FedAll(w); sim.DemographicStep();
        var skew = OfCls(w, 1, 0).Ages;
        for (int k = 3; k < 10; k += 2) { skew[k - 1] += 0.6 * skew[k]; skew[k] *= 0.4; }   // 不足州の農民：10〜49 の女の 6 割を男へ（今のプールが減る）
        var pw = OfCls(w, 0, 1); pw.InitialFertileShare = new Share(0.4 * pw.InitialFertileShare.Value);   // 本国の州の工場労働者：凍結の分母だけを小さく
        OfCls(w, 1, 1).Size *= 1.7;   // 不足州の工場労働者：規模だけを変える
        FedAll(w);
        var c = w.Coef;
        var pops = new System.Collections.Generic.List<(int ri, Pop p, double size0, double key, double bw, double idx)>();
        var mw = Pop.MortalityWeights(c.CrudeBirthRatePerYear.Value);
        double sumKey = 0, sumBw = 0, sumDw = 0;
        for (int ri = 0; ri < w.Regions.Count; ri++)
            foreach (var p in w.Regions[ri].Pops) if (!p.IsSoldier)
            {
                double pool = Simulation.FertilePool(p, c), idx = 0;
                for (int k = 0; k < mw.Length; k++) idx += mw[k] * p.Ages[k];
                double key = p.Size * pool, bw = p.Size * pool / p.InitialFertileShare.Value;
                pops.Add((ri, p, p.Size, key, bw, idx)); sumKey += key; sumBw += bw; sumDw += p.Size * idx;
            }
        Assert.True(pops.Count >= 4, $"前提：州 2 つ×階級 2 つ以上（{pops.Count}）");
        double b0 = w.DiagBirths, d0 = w.DiagDeaths;
        sim.DemographicStep();
        double total = w.DiagBirths - b0, deaths = w.DiagDeaths - d0;
        Assert.True(total > 0 && deaths > 0, "前提：平常の月（出生も平常の死もある）");
        double deathRate = deaths / sumDw;
        double expectTotal = Calendar.PerYearToPerMonth(c.CrudeBirthRatePerYear).Value * w.DiagFertility * sumBw;
        Assert.True(System.Math.Abs(total - expectTotal) < 1e-9 * expectTotal, $"国の出生の総数が凍結の分母の式と違う（{total:R}・式 {expectTotal:R}）");
        var regSum = new double[w.Regions.Count]; var regKey = new double[w.Regions.Count];
        double sumBirths = 0;
        foreach (var (ri, p, size0, key, bw, idx) in pops)
        {
            double births = (p.Size - size0) + deathRate * size0 * idx;
            regSum[ri] += births; regKey[ri] += key; sumBirths += births;
            Assert.True(System.Math.Abs(births / total - key / sumKey) < 1e-7,
                $"州 {ri} の階級 {p.ClassId} の出生の取り分 {births / total:E8} が 規模×今のプール÷国の和 {key / sumKey:E8} と違う");
        }
        for (int ri = 0; ri < regSum.Length; ri++)
            Assert.True(System.Math.Abs(regSum[ri] - total * regKey[ri] / sumKey) < 1e-7 * total, $"州 {ri} の出生の和が州の取り分と違う");
        Assert.True(System.Math.Abs(sumBirths - total) < 1e-7 * total, $"POP の出生の和 {sumBirths:R} が総数 {total:R} に閉じない");
    }

    [Fact]
    public void 平常の死は年齢の構成で配る_年寄りの多いPOPほど多く死ぬ()
    {
        // ★2026-10-01 (143)：平常の死＝国の平常の死の率×年齢の指数（その POP の年齢の構成で平常の死の年齢の重みを平均した値）×規模。
        //   盤面＝同じ階級の対（本国の州と不足州の農民・同じ構成）。1か月目は同じ構成で回し、2か月目の前に片方の 50〜59 の男の8割を 70歳以上の男へ移す
        //   （出産可能のプール＝15〜49歳の女×カップル律速は同じ＝出生の取り分は同じ）＝2か月目の1人あたりの増減は年寄りの多い方が小さい（旧＝POP の間は規模に比例＝同じ率）。
        //   ★(144) 合流で盤面だけ直した（主張は同じ）：旧＝20〜29 の男を 50〜59 へ移した＝(142)（4e-2b）で出産可能のプールが 15〜49歳の女×同じ年齢の男とのカップル律速になり、
        //   男が抜けると出生の取り分が減る＝「出生の取り分は同じ」の前提が崩れた（年寄りの多い方が出生でも減る＝突然変異 M4〔死を規模で配る〕でも緑になりうる）。
        var sim = new Simulation(new Scenario { Seed = 1, Kind = ScenarioKind.RegionalFamine }, new NullAgent());
        var w = sim.World;
        Pop Of(int region) { foreach (var p in w.Regions[region].Pops) if (p.ClassId == 0) return p; throw new System.InvalidOperationException(); }
        void Fed() { foreach (var r in w.Regions) foreach (var p in r.Pops) { p.FoodNeed = 0.8 * p.Size; p.FoodMet = p.FoodNeed; } }
        var young = Of(0); var old = Of(1);
        Fed(); sim.DemographicStep();   // 凍結の分母（出生の鍵）を同じ構成で捕まえる
        old.Ages = (double[])young.Ages.Clone();
        double move = 0.8 * old.Ages[10];
        old.Ages[10] -= move; old.Ages[14] += move;   // 男の 50〜59 → 70歳以上（出産可能のプール〔15〜49歳〕の外どうし＝出生の取り分は同じ）
        var mw = Pop.MortalityWeights(w.Coef.CrudeBirthRatePerYear.Value);
        double gapYear = move * (mw[14] - mw[10]);   // 年齢の重みの差（1人あたり・年）
        Fed();
        double y0 = young.Size, o0 = old.Size, d0 = w.DiagDeaths;
        sim.DemographicStep();
        Assert.True(w.DiagDeaths > d0, "前提：回復期（平常の死0）の月になった");
        double gy = (young.Size - y0) / y0, go = (old.Size - o0) / o0;
        Assert.True(gy - go > Calendar.PerYearToPerMonth(0.2 * gapYear), $"年寄りの多い POP が多く死なない（1人あたりの増減 若 {gy:E4}・老 {go:E4}・年齢の重みの差の月 {Calendar.PerYearToPerMonth(gapYear):E4}）");
    }
}
