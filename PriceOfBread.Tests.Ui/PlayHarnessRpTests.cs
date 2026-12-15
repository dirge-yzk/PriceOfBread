using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1731) c218rp Runner の報告と口の直し（tp19・tp20・tp21 の〈報告と口〉1〜4）の機構の試験。盤面は試験の中で置き、期待は手計算で作る（直す側の関数から写さない）。</summary>
public class PlayHarnessRpTests
{
    private static (MultiNationSim sim, World w) Board(bool step = false)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
        if (step) sim.StepQuarter();
        return (sim, sim.Nations[0].World);
    }

    private static string Report(MultiNationSim sim, double[]? ledBefore = null)
    {
        var sb = new StringBuilder();
        PlayHarness.WriteReport(sb, sim, 0, new List<string>(), 0, ledBefore, null);
        return sb.ToString();
    }

    // ---- (1) 食の行 ----
    [Fact]
    public void T1_食の行は人口で重みづけた主食と日用品の充足を出す()
    {
        var (sim, w) = Board();
        int nA = 0, nB = 0, k = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                bool a = (k++ & 1) == 0;                       // 偶数番は小さく不足・奇数番は大きく満ちる＝重みが違うので単純平均と区別がつく
                p.Size = a ? 1 : 3;
                p.FoodNeed = 10; p.FoodMet = a ? 4 : 8;         // 主食の充足 0.4／0.8
                p.NeedTotal = 5; p.NeedMet = a ? 1 : 3;          // 日用品 0.2／0.6
                if (a) nA++; else nB++;
            }
        Assert.True(nA > 3 && nB > 3, "前提が崩れた：層が少ない");
        double den = nA * 1.0 + nB * 3.0;
        string food = $"{(nA * 1.0 * 0.4 + nB * 3.0 * 0.8) / den:F3}", daily = $"{(nA * 1.0 * 0.2 + nB * 3.0 * 0.6) / den:F3}";
        string line = Report(sim).Split('\n').First(l => l.StartsWith("食：", StringComparison.Ordinal));
        Assert.Contains($"主食の充足 {food}", line);
        Assert.Contains($"日用品の充足 {daily}", line);
        Assert.Contains("飢えの死者 測れない", line);
        Assert.DoesNotContain("暴動", line);
    }

    // ---- (2) 通貨の行 ----
    [Fact]
    public void T2_切り下げの行は台帳の差で立ち_記憶が薄れた四半期の小さな切り下げでも出る()
    {
        var (sim, w) = Board(true);
        var before = (double[])w.TreasuryLedger.Clone();
        w.CumulativeDevaluation = 0;                            // 記憶は薄れて 0＝記憶の差では〈増えていない〉盤面
        w.TreasuryLedger[(int)TreasuryCat.Devalue] = before[(int)TreasuryCat.Devalue] + 1234;
        Assert.Contains("通貨の切り下げ： 直近の四半期に国庫の不足を切り下げで埋めた 1,234", Report(sim, before));
        Assert.DoesNotContain("通貨の切り下げ：", Report(sim, (double[])w.TreasuryLedger.Clone()));   // 差 0 の四半期は出ない
        Assert.DoesNotContain("通貨の切り下げ：", Report(sim, null));                                 // 前の台帳が無い再生は出さない
    }

    [Fact]
    public void T2b_年代記の切り下げは台帳の差で立ち_記憶が薄れても小さな切り下げを落とさない()
    {
        Assert.True(PlayFacts.DevalueStep(1000.0, 1000.5));      // 小さな切り下げ（記憶の比べの +1 では落ちる大きさ）
        Assert.True(PlayFacts.DevalueStep(0.0, 1234.0));
        Assert.False(PlayFacts.DevalueStep(1000.0, 1000.0));     // 差 0＝その四半期は切り下げが無い
        Assert.False(PlayFacts.DevalueStep(1000.0, 900.0));      // 台帳が減る（記録の取り直し）では立てない
        // 配線：年代記（Program.cs）が記憶の差ではなく台帳の差の関数を読む
        string src = System.IO.File.ReadAllText(System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.Runner", "Program.cs"));
        Assert.Contains("PlayFacts.DevalueStep(pDeval[i], devLed)", src);
        Assert.Contains("TreasuryLedger[(int)TreasuryCat.Devalue]", src);
        Assert.DoesNotContain("CumulativeDevaluation", src);
    }

    [Fact]
    public void T3_兌換に戻れない理由は記憶が線を超えているかで切り替わる()
    {
        var (sim, w) = Board(true);
        w.MonetaryEnabled = true; w.OnGoldStandard = false;
        double gdpYear = w.NominalGdpPerMonth.Value * 12;
        Assert.True(gdpYear > 1e-6, "前提が崩れた：名目 GDP が 0");
        w.CumulativeDevaluation = 0;
        Assert.Contains("線の下", Report(sim));
        w.CumulativeDevaluation = gdpYear * 1000;               // 年の GDP の千倍＝どんな線も超える
        Assert.Contains("戻れない理由： 切り下げの記憶", Report(sim));
        w.OnGoldStandard = true;
        Assert.DoesNotContain("戻れない理由", Report(sim));       // 加入中は理由を出さない
    }

    // ---- (3) 口の拒み ----
    private static (int ri, int gi, Producer p) NoFactorySite(World w)
    {
        for (int ri = 0; ri < w.Regions.Count; ri++)
            foreach (var g in w.Regions[ri].Goods)
                if (World.FindFactory(w.Regions[ri], g.Id) is { } p && p.BuiltScale <= 1e-9 && p.StateTarget == 0 && p.ConstructionLeft <= 0 && w.PrivateUnitsOf(p) == 0)
                    return (ri, g.Id, p);
        throw new InvalidOperationException("前提が崩れた：工場の無い（州，財）が無い");
    }

    /// <summary>(1923) c270sm：州の値段を限界費用 mc（MineralSelfCost＋InputCostPerUnit）の半分に置く＝入の率は 1−0.5＝0.5（手の数）。</summary>
    private static void HalfMc(World w, int ri, int gi, Producer p)
    {
        var r = w.Regions[ri];
        double mc = EconomyStep.MineralSelfCost(p, r, w.Coef, w) + EconomyStep.InputCostPerUnit(p, r, r, w.Coef);
        Assert.True(mc > 1e-6 && double.IsFinite(mc), $"前提：mc {mc:R}");
        r.Markets[gi].Price = 0.5 * mc;
        Assert.Equal(mc, EconomyStep.MineralSelfCost(p, r, w.Coef, w) + EconomyStep.InputCostPerUnit(p, r, r, w.Coef));   // 前提：値段を動かしても mc は同じ
    }

    [Fact]
    public void T4_補助金は工場の無い所と有限でない率を拒み_工場のある所は通る()
    {
        var (_, w) = Board();
        var (ri, gi, p) = NoFactorySite(w);
        p.Scale = 0;                                             // (1863) 民営の席の生の量も 0＝本当に工場が無い盤面（整数の棟が 0 でも生の量が正の席は T4c）
        string rn = w.Regions[ri].Name, gn = Catalog.Goods[gi].Name;
        string none = PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} 入");
        Assert.StartsWith("⚠補助金", none); Assert.Contains("工場が無い", none);
        Assert.Equal(0.0, p.SubsidyRate.Value);
        p.StateTarget = 1;                                       // 工場を置く（国営の目標）
        foreach (string bad in new[] { "NaN", "Infinity", "-Infinity" })
        {
            string r = PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} {bad}");
            Assert.StartsWith("⚠", r); Assert.Contains("読めない", r);   // (1923) c270sm 5-17：有限でない率の拒み → 入切の語でない拒み（動詞は入|切だけ）
        }
        Assert.Equal(0.0, p.SubsidyRate.Value);
        HalfMc(w, ri, gi, p);                                    // (1923) c270sm 5-17：値段＝0.5×mc＝入の率 0.5（1−0.5）の盤面
        string ok = PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} 入");
        Assert.StartsWith("補助金", ok);
        Assert.Equal(0.5, p.SubsidyRate.Value, 9);
    }

    [Fact]
    public void T4b_補助金の拒みは半棟に満たない国営の持分でも本体のCanSubsidizeと同じ答え()
    {
        var (_, w) = Board();
        var (ri, gi, p) = NoFactorySite(w);
        string rn = w.Regions[ri].Name, gn = Catalog.Goods[gi].Name;
        p.BuiltScale = 1e-3;                                     // 半棟に満たない国営の持分（四捨五入の棟では 0）
        Assert.Equal(0, w.StateUnitsOf(p)); Assert.Equal(0, w.PrivateUnitsOf(p));   // 前提＝整数の棟では工場が無く見える盤面
        Assert.True(p.StateTarget == 0 && p.ConstructionLeft <= 0, "前提が崩れた");
        Assert.True(w.CanSubsidize(ri, gi).Ok, "前提＝本体は可とする");
        HalfMc(w, ri, gi, p);                                    // (1923) c270sm 5-17：値段＝0.5×mc＝入の率 0.5（1−0.5）の盤面
        string r = PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} 入");
        Assert.StartsWith("補助金", r);                          // 本体と同じ答え（通る）
        Assert.Equal(0.5, p.SubsidyRate.Value, 9);
        p.BuiltScale = 0; p.Scale = 0;                           // (1863) 民営の席の生の量も 0 に戻す
        p.SubsidyRate = new Share(0);
        Assert.StartsWith("⚠補助金", PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} 入"));   // 何も無い盤面は拒む（対照）
        Assert.Equal(0.0, p.SubsidyRate.Value);
    }

    [Fact]
    public void T4c_補助金の拒みは半棟に満たない民営の席でも本体のCanSubsidizeと同じ答え()
    {
        var (_, w) = Board();
        var (ri, gi, p) = NoFactorySite(w);
        string rn = w.Regions[ri].Name, gn = Catalog.Goods[gi].Name;
        p.BuiltScale = 0; p.Scale = 1e-3;                        // 半棟に満たない民営の席（生の量は正・四捨五入の棟では 0）
        Assert.Equal(0, w.StateUnitsOf(p)); Assert.Equal(0, w.PrivateUnitsOf(p));   // 前提＝整数の棟では工場が無く見える盤面
        Assert.True(p.StateTarget == 0 && p.ConstructionLeft <= 0 && p.BuiltScale <= 1e-9, "前提が崩れた");
        Assert.True(w.CanSubsidize(ri, gi).Ok, "前提＝本体は可とする");
        HalfMc(w, ri, gi, p);                                    // (1923) c270sm 5-17：値段＝0.5×mc＝入の率 0.5（1−0.5）の盤面
        string r = PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} 入");
        Assert.StartsWith("補助金", r);                          // 本体と同じ答え（通る）
        Assert.Equal(0.5, p.SubsidyRate.Value, 9);
        p.Scale = 0; p.SubsidyRate = new Share(0);
        Assert.StartsWith("⚠補助金", PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} 入"));   // 民営の席も無い盤面は拒む（対照）
        Assert.Equal(0.0, p.SubsidyRate.Value);
    }

    [Fact]
    public void T5_通貨制度の目標は段の外を拒む()
    {
        var (_, w) = Board();
        int before = w.Policy.MonetaryTarget;
        foreach (string bad in new[] { "99", "-1", "3" })
        {
            string r = PlayHarness.ApplyKeyValue(w, $"MonetaryTarget={bad}");
            Assert.StartsWith("⚠", r);
            Assert.Equal(before, w.Policy.MonetaryTarget);
        }
        Assert.StartsWith("MonetaryTarget: ", PlayHarness.ApplyKeyValue(w, "MonetaryTarget=2"));
        Assert.Equal(2, w.Policy.MonetaryTarget);
    }

    [Fact]
    public void T6_欄名で段を間違えたら例外の名でなく段の名の一覧を返す()
    {
        var (_, w) = Board();
        string r = PlayHarness.ApplyKeyValue(w, "LaborUnion=容認");   // 欄名には enum の字を書く（段の名は法の名の側）
        Assert.StartsWith("⚠段が読めない", r);
        Assert.DoesNotContain("ArgumentException", r);
        Assert.Contains("非合法／官許／容認", r);
    }

    [Fact]
    public void T7_目標の0が建っている数の下で効かない時は理由を返す()
    {
        var (_, w) = Board();
        int built = -1, empty = -1;
        for (int g = 0; g < Catalog.Goods.Length; g++)
        {
            if (Catalog.Goods[g].Tier == GoodTier.Service) continue;
            var c = w.FactoryCounter(g);
            if (built < 0 && c.State + c.Private + c.Pending > 0) built = g;
            if (empty < 0 && c.State + c.Private + c.Pending == 0 && w.Region.Goods.Any(x => x.Id == g)) empty = g;
        }
        Assert.True(built >= 0 && empty >= 0, "前提が崩れた：建っている財か空の財が無い");
        string r = PlayHarness.RunVerb(w, $"!target {Catalog.Goods[built].Name} =0");
        Assert.Contains("下へは下がらない", r);
        string r2 = PlayHarness.RunVerb(w, $"!target {Catalog.Goods[empty].Name} =0");
        Assert.DoesNotContain("下へは下がらない", r2);
    }

    // ---- (4) 二重と小物 ----
    [Fact]
    public void T8_自国の行は世界の最後の行に二度出ない()
    {
        var log = new List<string> { "1800年 甲が乙に宣戦した", "1800年 丙が丁と交渉", "1801年 甲が戊と同盟した", "1801年 己が庚と交渉" };
        var lines = PlayFacts.RecentEvents(log, 0, "甲");
        Assert.Single(lines, x => x.Contains("甲が乙に宣戦"));
        Assert.Single(lines, x => x.Contains("甲が戊と同盟"));
        Assert.Single(lines, x => x.Contains("己が庚と交渉"));
        Assert.Single(lines, x => x.Contains("丙が丁と交渉"));
    }

    [Fact]
    public void T9_state_binは一時の名へ書いてから置き換える_同じ手順でバイトが同じ()
    {
        string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_rp_" + Guid.NewGuid().ToString("N"));
        var so = Console.Out; Console.SetOut(System.IO.TextWriter.Null);
        try
        {
            var bytes = new List<byte[]>();
            foreach (string name in new[] { "a", "b" })
            {
                string dir = System.IO.Path.Combine(root, name);
                System.IO.Directory.CreateDirectory(dir);
                string tmp = System.IO.Path.Combine(dir, "state.bin.tmp");
                System.IO.File.WriteAllBytes(tmp, [1, 2, 3]);      // 前の呼び出しが落ちて残した一時の名＝使われて消える
                Assert.Equal(0, PlayHarness.Run(["play", dir, "日本", "1", "1789"]));
                Assert.False(System.IO.File.Exists(tmp), "一時の名が使われていない（直に書いている）");
                bytes.Add(System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir, "state.bin")));
            }
            Assert.True(bytes[0].SequenceEqual(bytes[1]), "同じ手順で書いた state.bin がバイトで違う");
        }
        finally { Console.SetOut(so); try { System.IO.Directory.Delete(root, true); } catch { } }
    }

    [Fact]
    public void T10_負のゼロと人数0の階級の行を出さない()
    {
        var (sim, w) = Board(true);
        var before = (double[])w.TreasuryLedger.Clone();
        before[(int)TreasuryCat.Tax] = w.TreasuryLedger[(int)TreasuryCat.Tax] = 0;
        before[(int)TreasuryCat.Tax] = -0.9; w.TreasuryLedger[(int)TreasuryCat.Tax] = -0.3;   // 差 +0.6 で行は出る・累計 -0.3 は N0 で -0 になる値
        string rep = Report(sim, before);
        Assert.Contains("Tax:0（直近の四半期", rep);
        Assert.DoesNotContain("Tax:-0", rep);

        // 人数 0 の階級：いちばん大きい階級の POP を全て 0 人にする（前提：前は行が出る）
        var sizes = new Dictionary<int, double>();
        foreach (var r in w.Regions) foreach (var p in r.Pops) sizes[p.ClassId] = sizes.GetValueOrDefault(p.ClassId) + p.Size;
        int big = sizes.OrderByDescending(x => x.Value).First().Key;
        string tag = $"  階級{big,2} ";
        Assert.Contains(tag, Report(sim));
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.ClassId == big) p.Size = 0;
        Assert.DoesNotContain(tag, Report(sim));
    }
}
