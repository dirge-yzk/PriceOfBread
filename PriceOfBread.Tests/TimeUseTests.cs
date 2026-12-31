using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2414) c384led 時間の帳（台帳 A184・設計 D:/PoB_work/spare_1205/root1230_paidunpaid.md の §1-2・§4 の線 3）の門。狙いの量＝1 週 112 時間の 6 つの使い道（雇われ・自営・家事と自給・学校・仕事なし・休み）。
/// 期待は手の数か設計の式（エンジンの関数を呼ばない）。盤面は試験の中で置く。突然変異＝measurements/m2414_20261230_prereg_c384led.txt の [3]。</summary>
public class TimeUseTests
{
    private const double Tol = 1e-9;
    private static readonly LaborSupply.TimeShares Farm = new(0.10, 0.40, 0.50);   // 鉱山の割合 0.2・自給 0.10・売れた 0.40・仕事なし 0.50
    private static readonly LaborSupply.TimeShares AllSold = new(0.0, 1.0, 0.0);

    private static void Hours(LaborSupply.WeekTime t, double emp, double self, double unpaid, double idle, double school, double rest)
    {
        Assert.Equal(emp, t.Employed, 6); Assert.Equal(self, t.SelfEmployed, 6); Assert.Equal(unpaid, t.Unpaid, 6);
        Assert.Equal(idle, t.Idle, 6); Assert.Equal(school, t.School, 6); Assert.Equal(rest, t.Rest, 6);
    }

    // 設計 §4 線 3 の手の盤 6 行
    [Fact]
    public void T1_農民の男は雇われ5_04_自営20_16_家事と自給14_3_仕事なし31_5_休み41()
        => Hours(LaborSupply.TimeOf(LaborSupply.Person.Man, false, 63.0, 0.40, 0, 0, 0.75, Farm, 0.2), 5.04, 20.16, 8.0 + 6.3, 31.5, 0, 41.0);

    [Fact]
    public void T2_農民の女は参加の割合で家事と枠が動く_参加0_40と0_65()
    {
        Hours(LaborSupply.TimeOf(LaborSupply.Person.Woman, false, 63.0, 0.40, 0, 0, 0.75, Farm, 0.2), 2.016, 8.064, 37.8 + 2.52, 12.6, 0, 49.0);
        Hours(LaborSupply.TimeOf(LaborSupply.Person.Woman, false, 63.0, 0.65, 0, 0, 0.75, Farm, 0.2), 3.276, 13.104, 22.05 + 4.095, 20.475, 0, 49.0);
    }

    [Fact]
    public void T3_工場の男は法の時間が枠で_8時間なら48時間が雇われ_縮んだ分は休みへ()
        => Hours(LaborSupply.TimeOf(LaborSupply.Person.Man, false, 48.0, 0.40, 0, 0, 0.75, AllSold, 1.0), 48.0, 0, 8.0, 0, 0, 56.0);

    [Fact]
    public void T4_65歳以上は稼ぐ枠が老いの割引の倍で家事は同じ()
        => Hours(LaborSupply.TimeOf(LaborSupply.Person.Man, true, 63.0, 0.40, 0, 0, 0.75, AllSold, 1.0), 47.25, 0, 8.0, 0, 0, 56.75);

    [Fact]
    public void T5_工場の子は児童労働の率が枠で学校は36時間掛ける就学の割合_家事は無い()
        => Hours(LaborSupply.TimeOf(LaborSupply.Person.Child, false, 63.0, 0.40, 0.6, 0.4, 0.75, AllSold, 1.0), 37.8, 0, 0, 0, 14.4, 59.8);

    [Theory]
    [InlineData(0.0, 0.0, 1.0)]
    [InlineData(0.1, 0.4, 0.5)]
    [InlineData(0.3, 0.7, 0.0)]
    [InlineData(0.0, 1.0, 0.0)]
    public void T6_休みを除いた和は女で63以下_男で71以下_法が縛らない15から64歳の女はちょうど63(double self, double sold, double idle)
    {
        var sh = new LaborSupply.TimeShares(self, sold, idle);
        foreach (double part in new[] { 0.0, 0.4, 0.563, 1.0 })
            foreach (double earn in new[] { 63.0, 60.0, 48.0 })
                foreach (bool old in new[] { false, true })
                {
                    var w = LaborSupply.TimeOf(LaborSupply.Person.Woman, old, earn, part, 0, 0, 0.75, sh, 0.2);
                    var m = LaborSupply.TimeOf(LaborSupply.Person.Man, old, earn, part, 0, 0, 0.75, sh, 0.2);
                    Assert.True(w.Busy <= 63.0 + Tol, $"女の和 {w.Busy}");
                    Assert.True(m.Busy <= 71.0 + Tol, $"男の和 {m.Busy}");
                    if (!old && earn == 63.0) Assert.Equal(63.0, w.Busy, 9);
                    Assert.Equal(LaborSupply.AwakeWeekHours, w.Busy + w.Rest, 9);
                }
    }

    [Fact]
    public void T7_割合は時間の単位だけで出る_能力が超える月は分母を作った量と読む_能力0と数でない値は仕事なし1()
    {
        var a = LaborSupply.TimeSharesOf([new LaborSupply.LaborRow(90, 60, 0.5)], 10.0);   // 分母 100
        Assert.Equal(0.1, a.Self, 12); Assert.Equal(0.3, a.Sold, 12); Assert.Equal(0.6, a.Idle, 12);
        var b = LaborSupply.TimeSharesOf([new LaborSupply.LaborRow(50, 60, 1.0)], 0.0);   // M が K を超える月は分母 60
        Assert.Equal(1.0, b.Sold, 12); Assert.Equal(0.0, b.Idle, 12);
        foreach (var z in new[] { LaborSupply.TimeSharesOf([], 0.0), LaborSupply.TimeSharesOf([new LaborSupply.LaborRow(0, 0, 0)], 0.0),
                                  LaborSupply.TimeSharesOf([new LaborSupply.LaborRow(double.NaN, double.NaN, double.NaN)], double.NaN) })
        {
            Assert.Equal(0.0, z.Self); Assert.Equal(0.0, z.Sold); Assert.Equal(1.0, z.Idle);
            var t = LaborSupply.TimeOf(LaborSupply.Person.Woman, false, 63.0, 0.4, 0, 0, 0.75, z, 0.0);
            Assert.True(double.IsFinite(t.Employed + t.SelfEmployed + t.Unpaid + t.Idle + t.School + t.Rest));
        }
    }

    [Fact]
    public void T8_従業員の換算は1席7単位で丸ごと働く1人_旧の層の人数割りでない()
    {
        Assert.Equal(7.0, Simulation.SlotLaborPerHead, 12);
        Assert.Equal(1.0, LaborSupply.FullTimeHeads(7.0), 12);
    }

    // ---- 盤（フランス・四半期 3 つ）に置いた層の読み口 ----
    private static (MultiNationSim Sim, World W) Board()
    {
        var sim = new MultiNationSim([NationConfig.France()], seed: 71);
        for (int q = 0; q < 3; q++) sim.StepQuarter();
        return (sim, sim.Nations[0].World);
    }

    private static (Region R, Pop P) Peasants(World w)
    {
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.ClassId == PopClass.Peasant && p.Size > 1 && p.SubsistenceUnits > 0) return (r, p);
        throw new Xunit.Sdk.XunitException("盤面の前提：自給の時間が正の農民の層が無い");
    }

    [Fact]
    public void T9_自給の割合は作り手の行の単位から出る_層の人数を読まず_人口だけ1割増やしても動かない()
    {
        var (_, w) = Board();
        var (r, p) = Peasants(w);
        var t0 = LaborSupply.TimeUseOf(w, r, p);
        Assert.NotNull(t0);
        // 手の式：自給の割合＝T÷(Σmax(K,M)＋T)＝家事を除いた農民の男の〈家事と自給〉÷稼ぐ枠の 63 時間（男の家事 8 時間）
        int idx = r.Pops.IndexOf(p);
        double den = p.SubsistenceUnits;
        foreach (var s in r.Producers)
            if (s.LaborPopIndex == idx && !s.Bankrupt && s.GoodId == Catalog.FarmLaborId && EconomyStep.IsHumanLaborSupply(s)) den += System.Math.Max(s.Capacity, s.MadeOutput);
        double self = p.SubsistenceUnits / den;
        Assert.True(self > 0 && self < 1);
        Assert.Equal(8.0 + 63.0 * self, t0!.ManWork.Unpaid, 6);
        double size0 = p.Size;
        p.Size = size0 * 1.1;   // 生産の後に人口だけ増やす
        var t1 = LaborSupply.TimeUseOf(w, r, p);
        Assert.Equal(t0.ManWork.Unpaid, t1!.ManWork.Unpaid, 12);
        Assert.Equal(t0.Child.Unpaid, t1.Child.Unpaid, 12);
    }

    [Fact]
    public void T10_層の時間は和が合い_労働を売らない層は帯が無い_農民の雇われは鉱山の分だけ()
    {
        var (_, w) = Board();
        int withBand = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                var t = LaborSupply.TimeUseOf(w, r, p);
                if (p.ClassId is PopClass.Capitalist or PopClass.Noble or PopClass.Clergy) { Assert.Null(t); continue; }
                if (t is null) continue;
                withBand++;
                foreach (var x in new[] { t.ManWork, t.ManOld, t.WomanWork, t.WomanOld, t.Child, t.Mean })
                {
                    Assert.True(double.IsFinite(x.Employed + x.SelfEmployed + x.Unpaid + x.Idle + x.School + x.Rest));
                    Assert.Equal(LaborSupply.AwakeWeekHours, x.Busy + x.Rest, 6);
                    Assert.True(x.Employed >= 0 && x.SelfEmployed >= 0 && x.Unpaid >= 0 && x.Idle >= -1e-9 && x.School >= 0);
                }
                Assert.True(t.WomanWork.Busy <= 63.0 + 1e-6 && t.ManWork.Busy <= 71.0 + 1e-6);
                if (p.ClassId == PopClass.Peasant && t.ManWork.Employed + t.ManWork.SelfEmployed > 0)
                {   // 売れた分の雇われの割合＝農業労働を投入に持つ作り手の（作った量×投入）のうち鉱物の財の分
                    double all = 0, mineral = 0;
                    foreach (var s in r.Producers)
                        foreach (var inp in s.Inputs)
                            if (!s.Bankrupt && inp.GoodId == Catalog.FarmLaborId) { double u = s.MadeOutput * inp.QtyPerOutput; all += u; if (Catalog.IsMineral(s.GoodId)) mineral += u; }
                    double mine = all > 0 ? mineral / all : 0.0;
                    Assert.Equal(mine, t.ManWork.Employed / (t.ManWork.Employed + t.ManWork.SelfEmployed), 9);
                }
                if (p.ClassId == PopClass.Worker || p.ClassId == PopClass.Engineer) Assert.Equal(0.0, t.ManWork.SelfEmployed, 12);   // 工場と技師の売れた分は全て雇われ
            }
        Assert.True(withBand >= 3);
    }

    [Fact]
    public void T14_労働時間の法は工場労働者の稼ぐ枠だけを縮める_農民と技師には掛からない()
    {
        var (_, w) = Board();
        w.WorkHours = WorkHours.Eight;   // 週 48 時間
        int worker = 0, other = 0;
        foreach (var r in w.Regions)
        {
            double reach = Politics.RegionStateReach(r);
            foreach (var p in r.Pops)
            {
                var t = LaborSupply.TimeUseOf(w, r, p);
                if (t is null) continue;
                // 割合の和は 1＝家事と枠の和（休みを除く）は 8＋稼ぐ枠
                if (p.ClassId == PopClass.Worker) { Assert.Equal(8.0 + 63.0 - reach * 15.0, t.ManWork.Busy, 9); if (reach > 0.05) worker++; }
                else if (p.ClassId is PopClass.Peasant or PopClass.Engineer) { Assert.Equal(8.0 + 63.0, t.ManWork.Busy, 9); other++; }
            }
        }
        Assert.True(worker >= 1 && other >= 1, $"盤面の前提：届きが正の工場労働者の層 {worker}・農民か技師の層 {other}");
    }

    [Fact]
    public void T11_失業者は働きに出る人掛ける率_標準の人口で0_4412905掛ける率()
    {
        var (_, w) = Board();
        var r = w.Regions[0];
        var p = new Pop { Size = 100.0 };
        p.Ages = Pop.StdAges();
        Assert.Equal(100.0 * 0.4412905 * 0.1, LaborSupply.JobSeekers(r, p, w.Coef, 0.1), 4);   // 15〜64 歳の男 0.29648＋女 0.29648×0.4＋0.75×(0.02497＋0.02497×0.4)（LaborBaseTests の Even）
        Assert.Equal(0.0, LaborSupply.JobSeekers(r, p, w.Coef, 0.0));
        Assert.Equal(100.0 * 0.4412905, LaborSupply.JobSeekers(r, p, w.Coef, 7.0), 4);   // 率は 1 で切る（割合の値域）
    }

    // ---- エンジンは控えを読まない（読み手の番人）----
    private static string SimCoreDir([CallerFilePath] string self = "")
        => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(self))!, "PriceOfBread.SimCore");

    [Fact]
    public void T12_エンジンは時間の帳の控えと読み口を読まない()
    {
        string root = SimCoreDir();
        foreach (var f in ValueScan.EngineFiles(root))
        {
            string name = Path.GetRelativePath(root, f).Replace('\\', '/');
            string text = ValueScan.Strip(File.ReadAllText(f));
            if (name is "LaborSupply.cs" or "Model.cs") continue;
            int n = 0;
            foreach (var line in text.Split('\n'))
            {
                if (line.Contains("TimeUseOf") || line.Contains("TimeSharesOf") || line.Contains("LaborSupply.TimeOf(")) Assert.Fail($"{name} が時間の帳の読み口を呼ぶ（画面と計器だけが読む）: {line.Trim()}");
                // (2419) 1 行の最初の出現だけでなく全ての出現を見る（書いた後に読む形を同じ行で並べても見のがさない）
                foreach (var bad in SubsistenceTouches(name, line, ref n)) Assert.Fail(bad);
            }
            if (name == "EconomyStep.cs") Assert.Equal(2, n);   // 月の頭の 0 埋めと自給の割合を書く行の隣だけ
        }
        string lab = File.ReadAllText(Path.Combine(root, "LaborSupply.cs"));
        Assert.Equal(1, lab.Split("p.SubsistenceUnits").Length - 1);   // 読むのは TimeUseOf の 1 か所だけ
    }

    /// <summary>(2419) T12 の読み：1 行の中の SubsistenceUnits の全ての出現を数え（n へ足す）、書く形（EconomyStep.cs の 〈= 〉）でない出現ごとに文を返す。</summary>
    internal static List<string> SubsistenceTouches(string name, string line, ref int n)
    {
        var bad = new List<string>();
        const string Key = "SubsistenceUnits";
        for (int at = line.IndexOf(Key, System.StringComparison.Ordinal); at >= 0; at = line.IndexOf(Key, at + Key.Length, System.StringComparison.Ordinal))
        {
            n++;
            string after = line[(at + Key.Length)..].TrimStart();
            if (!(name == "EconomyStep.cs" && after.StartsWith("= ") && !after.StartsWith("=="))) bad.Add($"{name} が SubsistenceUnits を書く以外に触る: {line.Trim()}");
        }
        return bad;
    }

    [Fact]
    public void T12b_読みの番人は1行の全ての出現を見る()
    {
        int n = 0;
        Assert.Empty(SubsistenceTouches("EconomyStep.cs", "p.SubsistenceUnits = 0;", ref n)); Assert.Equal(1, n);
        Assert.Empty(SubsistenceTouches("EconomyStep.cs", "a.SubsistenceUnits = 0; b.SubsistenceUnits = 1;", ref n)); Assert.Equal(3, n);   // 書く所が 1 行に 2 つ＝2 と数える
        n = 0; Assert.Single(SubsistenceTouches("EconomyStep.cs", "p.SubsistenceUnits = 0; x = p.SubsistenceUnits + 1;", ref n)); Assert.Equal(2, n);   // 書いた後に同じ行で読む＝最初の出現だけでは見のがす
        n = 0; Assert.Single(SubsistenceTouches("EconomyStep.cs", "x = p.SubsistenceUnits; p.SubsistenceUnits = 1;", ref n));
        n = 0; Assert.Single(SubsistenceTouches("EconomyStep.cs", "if (p.SubsistenceUnits == 0) p.SubsistenceUnits = 1;", ref n));
        n = 0; Assert.Single(SubsistenceTouches("Other.cs", "p.SubsistenceUnits = 0;", ref n));
        n = 0; Assert.Empty(SubsistenceTouches("EconomyStep.cs", "int y = 1;", ref n)); Assert.Equal(0, n);
    }

    // ---- 計器 timeuse_s ----
    [Fact]
    public void T13_計器の行は見出しと列が合い_農民の男の時間の和は112()
    {
        var (_, w) = Board();
        string? row = Instruments.TimeuseRow(w, colonial: false);
        Assert.NotNull(row);
        var head = Instruments.TimeuseHeaderText.Split('\t'); var cells = row!.Split('\t');
        Assert.Equal(4 + 3 * 4 * 6, head.Length);
        Assert.Equal(head.Length, cells.Length);
        Assert.Equal("core", cells[2]);
        double rent = double.Parse(cells[3], System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(rent, 0.0, 1.0);
        double sum = 0; for (int i = 0; i < 6; i++) sum += double.Parse(cells[4 + i], System.Globalization.CultureInfo.InvariantCulture);   // peasant_man_*
        Assert.Equal(112.0, sum, 6);
        Assert.Equal("peasant_man_employed", head[4]); Assert.Equal("engineer_old_rest", head[^1]);
        string? colony = Instruments.TimeuseRow(w, colonial: true);
        if (colony is not null) Assert.Equal(head.Length, colony.Split('\t').Length);
    }
}
