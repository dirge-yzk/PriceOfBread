using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2189) c336dr 中流の出（台帳 A101）の単体の機構の試験。
/// 出の人数（四半期）＝0.03×人数×(1−x)（x＜1 の時だけ）・x＝その層の 1 人あたりの稼ぎ÷点 P・P＝工場労働者の 1 人あたりの稼ぎ×1.5。持ち金は読まない。商人だけは入りと出が 1 本の式（MerchantFlowTests）。
/// 盤面は試験の中で置く：英国の種 41 を 8 四半期回し、社会移動の他の率を全て 0 にし、稼ぎと持ち金を手で置く。期待は手の数（エンジンの関数を呼ばない）。
/// 事前登録 measurements/m2189_20261222_prereg_dr.txt・突然変異の表 measurements/m2189_20261222_mutants.txt。
/// </summary>
public class MiddleExitTests
{
    private const double Rate = 0.03, Premium = 1.5;   // MiddleExitRatePerQuarter・PromotionPremium の既定を手で書く

    private static Simulation Board(bool entry = false)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(8);
        var c = sim.World.Coef;
        Assert.Equal(Premium, c.PromotionPremium);
        Assert.Equal(Rate, c.MiddleExitRatePerQuarter.Value);
        c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.JobSearchRatePerQuarter = new RatePerQuarter(0);
        c.CapitalRiseRatePerQuarter = new RatePerQuarter(0);
        c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0);
        c.UpperFallRatePerQuarter = new RatePerQuarter(0);
        var r = sim.World.Region;
        Assert.True(r.MeritFromIndex >= 0 && Middle(r).Length >= 6 && r.InvestorPopIndex >= 0, "盤面に出し手・中流・資本家の席が無い");
        var from = r.Pops[r.MeritFromIndex];
        Assert.True(from.Size > 1e-3, "盤面の労働者が空");
        from.Literacy = entry ? 0.5 : 0;                                   // 専門職の入りの条件は読み書きだけ＝0 なら入りは閉じる
        foreach (int i in SocialBoards.Pros(r)) SocialBoards.Open(r, i, 0);
        foreach (int i in new[] { r.ArtisanPopIndex, r.MerchantPopIndex }) if (i >= 0) r.Pops[i].Literacy = 0;   // 専門職の出し手は工場労働者だけに
        SetIncome(from, 1.0);                                              // 点 P＝1.5
        foreach (int i in Middle(r))
        {
            Assert.True(r.Pops[i].Size > 1e-3, $"盤面の {r.Pops[i].ClassName} が空");
            SetIncome(r.Pops[i], Premium);                                 // 中流の全ての層を x＝1 に置く（試す層だけ動かす）
        }
        return sim;
    }

    private static int[] Middle(Region r)
        => new[] { r.MeritToIndex, r.TeacherPopIndex, r.BureaucratPopIndex, r.DoctorPopIndex, r.MerchantPopIndex, r.ArtisanPopIndex }
           .Where(i => i >= 0 && r.Pops[i].Size > 1e-9).ToArray();

    private static void SetIncome(Pop p, double perCap)
    {
        p.EarnedPerMonth = new MoneyPerMonth(perCap * p.Size);
        p.LastEarnedPerMonth = new MoneyPerMonth(perCap * p.Size);
    }

    /// <summary>1 回の社会移動で層 idx から減った人数÷人数。</summary>
    private static double Drop(Simulation sim, int idx)
    {
        var p = sim.World.Region.Pops[idx];
        double n0 = p.Size;
        SocialBoards.Quarter(sim.World);
        return (n0 - p.Size) / n0;
    }

    private static double DoctorDrop(double x)
    {
        var sim = Board(); var r = sim.World.Region;
        SetIncome(r.Pops[r.DoctorPopIndex], x * Premium);
        return Drop(sim, r.DoctorPopIndex);
    }

    /// <summary>官僚を x に置き、1 回の社会移動の前と後の官僚の人数と、手の式の 1 か月の入り (1−0.97^(1÷3))×A×V÷(A＋V)（A＝工場労働者の人数×識字 0.5×(1−1÷x)・V＝x×(今の人数＋<paramref name="open"/>)−今の人数）。<paramref name="size"/> は官僚の人数を置き直す（千人）。</summary>
    private static (double N0, double N1, double Hand) Bureaucrats(double x, bool entry, double open = 0, double size = double.NaN)
    {
        var sim = Board(entry); var r = sim.World.Region;
        var b = r.Pops[r.BureaucratPopIndex]; if (!double.IsNaN(size)) b.Size = size;
        SetIncome(b, x * Premium); SocialBoards.Open(r, r.BureaucratPopIndex, open);
        double n0 = b.Size, A = 0.5 * r.Pops[r.MeritFromIndex].Size * (1 - 1 / x), V = x * (n0 + open) - n0;
        SocialBoards.Quarter(sim.World);
        return (n0, b.Size, entry && x > 1 ? (1 - System.Math.Pow(1 - Rate, 1.0 / 3)) * A * V / (A + V) : 0);
    }
    private static double Entry(double x) { var (a, b, _) = Bureaucrats(x, entry: true); return b - a; }

    [Fact]
    public void T1_稼ぎが点の上なら持ち金が0でも医者は出ない()
    {
        var sim = Board(); var r = sim.World.Region;
        SetIncome(r.Pops[r.DoctorPopIndex], 2 * Premium);
        r.Pops[r.DoctorPopIndex].SetSavings(0);
        var cap = r.Pops[r.InvestorPopIndex]; cap.SetSavings(3000 * cap.Size);
        double d = Drop(sim, r.DoctorPopIndex);
        Assert.True(System.Math.Abs(d) <= 1e-12, $"稼ぎが点の 2 倍の医者が出た（人数の {d:E3}）＝持ち金を読んでいる");
    }

    [Fact]
    public void T2_出は率かける1マイナスxに比例する()
    {
        foreach (var (x, want) in new[] { (0.5, 0.015), (0.25, 0.0225), (0.0, 0.03) })
        {
            double d = DoctorDrop(x);
            Assert.True(System.Math.Abs(d - want) <= 1e-9, $"x＝{x} の出 {d:R} ≠ 手の {want}");
        }
    }

    [Fact]
    public void T3_点のすぐ上と下で出も入りも跳ばない()
    {
        const double h = 1e-6;
        static double Out(double x) { var (a, b, _) = Bureaucrats(x, entry: false); return (a - b) / a; }
        double below = Out(1 - h), above = Out(1 + h);
        Assert.True(System.Math.Abs(below - 3e-8) <= 1e-10, $"点のすぐ下の出 {below:E4} ≠ 0.03×1e-6");
        Assert.True(System.Math.Abs(above) <= 1e-12, $"点のすぐ上で出た（{above:E4}）");
        double half = Entry(1.5), inAbove = Entry(1 + h), inBelow = Entry(1 - h);
        Assert.True(half > 1e-6, $"前提：x＝1.5 で官僚へ入らない（{half:E3}）");
        Assert.True(inAbove >= 0 && inAbove <= 1e-5 * half && inBelow <= 0 && inBelow >= -1e-5 * half, $"点の近くで入りが跳んだ（上 {inAbove:E3}・下 {inBelow:E3}・x＝1.5 で {half:E3}）");
    }

    [Fact]
    public void T4_資本家の持ち金を10倍にしても出は変わらない()
    {
        foreach (bool rich in new[] { false, true })
        {
            var sim = Board(); var r = sim.World.Region;
            foreach (var p in r.Pops) p.SetSavings(1.0 * p.Size);
            var cap = r.Pops[r.InvestorPopIndex];
            double openK = r.Pops.Where(p => !p.Closed).Sum(p => p.Size);
            cap.SetSavings(20 * openK);                                    // 平民の 1 人あたりの持ち金の 20 が資本家の分
            var doc = r.Pops[r.DoctorPopIndex];
            SetIncome(doc, 0.5 * Premium);
            // 旧の線＝0.4×(0.7×平民の平均の持ち金＋0.3×自分の年の稼ぎ)。医者の持ち金を、資本家が 10 倍になる前は線の上・後は線の下に置く
            double Line() => 0.4 * (0.7 * r.Pops.Where(p => !p.Closed).Sum(p => p.Savings.Value) / openK + 0.3 * 12 * 0.5 * Premium);
            doc.SetSavings(20 * doc.Size);
            Assert.True(20 > Line(), $"前提：資本家が 10 倍になる前に医者の持ち金が旧の線 {Line():F2} の下");
            if (rich) { cap.SetSavings(200 * openK); Assert.True(20 < Line(), $"前提：資本家が 10 倍になった後も医者の持ち金が旧の線 {Line():F2} の上"); }
            double d = Drop(sim, r.DoctorPopIndex);
            Assert.True(System.Math.Abs(d - 0.015) <= 1e-9, $"資本家の持ち金 {(rich ? "10 倍" : "もと")}：出 {d:R} ≠ 0.015");
        }
    }

    [Fact]
    public void T5_労働者の稼ぎが0の州では出ない()
    {
        foreach (double y in new[] { 1.0, 0.0 })
        {
            var sim = Board(); var r = sim.World.Region;
            SetIncome(r.Pops[r.MeritFromIndex], 0);
            foreach (int i in Middle(r)) { SetIncome(r.Pops[i], y); r.Pops[i].SetSavings(0); }
            var n0 = Middle(r).Select(i => (i, r.Pops[i].Size)).ToArray();
            double f0 = r.Pops[r.MeritFromIndex].Size;
            SocialBoards.Quarter(sim.World);
            foreach (var (i, n) in n0)
                if (i == r.MerchantPopIndex && y > 0) Assert.True(r.Pops[i].Size > n, "労働者の稼ぎが 0 で商人に手取りが在るのに、商人へ入らない（行き来は両向き＝MerchantFlowTests の盤）");
                else if (i == r.ArtisanPopIndex && y > 0)   // 職人へは、商人へ移った後の稼ぎの無い工場労働者がその 3% だけ入る（職人の条件は なし＝台帳 A155・x はほぼ無限大）。出は 0
                {
                    double left = f0 - (r.Pops[r.MerchantPopIndex].Size - n0.First(z => z.i == r.MerchantPopIndex).Size);
                    Assert.True(left < f0 && System.Math.Abs(r.Pops[i].Size - n - Rate * left) <= 1e-6 * f0, $"点 0・稼ぎ {y}：職人の増え {r.Pops[i].Size - n:R} ≠ 残りの工場労働者 {left:R} の 3%");
                }
                else Assert.True(System.Math.Abs(r.Pops[i].Size - n) <= 1e-12 * n, $"点 0・稼ぎ {y}：{r.Pops[i].ClassName} が動いた（{n:R}→{r.Pops[i].Size:R}）");
            Assert.All(r.Pops, p => Assert.True(double.IsFinite(p.Size) && double.IsFinite(p.Savings.Value), $"{p.ClassName} が非有限"));
        }
    }

    [Fact]
    public void T6_中流の全ての層が手の式で出て人数と持ち金の和が保たれる()
    {
        var idx = Middle(Board().World.Region);
        Assert.True(idx.Length >= 6, $"前提：試す層が {idx.Length}");
        foreach (int i in idx)
        {
            var sim = Board(); var r = sim.World.Region;
            Assert.Contains(r.MerchantPopIndex, idx); Assert.Contains(r.ArtisanPopIndex, idx);
            SetIncome(r.Pops[i], 0.5 * Premium);
            double n0 = r.Pops.Sum(p => p.Size), s0 = r.Pops.Sum(p => p.Savings.Value);
            // 商人は工場労働者との割りへ寄る式：行き先の人数＝(商人＋労働者)×手取り÷(手取り＋1.5×労働者の稼ぎ)。出の大きさはほかの層の (1−x) に 労働者×1.5÷(手取り＋労働者×1.5) が掛かる
            double M = r.Pops[i].Size, N = r.Pops[r.MeritFromIndex].Size, want = i == r.MerchantPopIndex ? 0.03 * 0.5 * (N * 1.5) / (0.75 * M + N * 1.5) : 0.015;
            double d = Drop(sim, i);
            Assert.True(System.Math.Abs(d - want) <= 1e-9, $"{r.Pops[i].ClassName} の x＝0.5 の出 {d:R} ≠ {want:R}");
            double n1 = r.Pops.Sum(p => p.Size), s1 = r.Pops.Sum(p => p.Savings.Value);
            Assert.True(System.Math.Abs(n1 - n0) <= 1e-9 * n0, $"人数の和が変わった（{n0:R}→{n1:R}）");
            Assert.True(System.Math.Abs(s1 - s0) <= 1e-9 * System.Math.Abs(s0), $"持ち金の和が変わった（{s0:R}→{s1:R}）");
        }
    }

    [Fact]
    public void T7_点をわずかに越える層は同じ四半期に入った人を出さない()
    {
        const double x = 1.001;
        var (n0, n1, hand) = Bureaucrats(x, entry: true, open: 1000, size: 0.01);   // 官僚 10 人に空いている席 100 万人＝入った分が 1 人あたりの稼ぎを点の下へ薄める
        Assert.True(x * n0 / (n0 + hand) < 0.99, $"前提：入り {hand:E3} が官僚 {n0:E3} の x を 1 の下へ薄めない");
        Assert.True(System.Math.Abs(n1 - n0 - hand) <= 1e-9 * n0, $"官僚の増え {n1 - n0:R} ≠ 手の入り {hand:R}＝入った人を同じ四半期に出した");
    }

    [Fact]
    public void T8_労働者の稼ぎが戻れば出も戻る()
    {
        var sim = Board(); var r = sim.World.Region; var worker = r.Pops[r.MeritFromIndex]; var doc = r.Pops[r.DoctorPopIndex];
        SetIncome(doc, 0.5 * Premium); SetIncome(worker, 0);
        Assert.True(System.Math.Abs(Drop(sim, r.DoctorPopIndex)) <= 1e-12, "前提：点 0 で医者が出た");
        SetIncome(worker, 1.0); SetIncome(doc, 0.5 * Premium);
        double d = Drop(sim, r.DoctorPopIndex);
        Assert.True(System.Math.Abs(d - 0.015) <= 1e-9, $"労働者の稼ぎを戻した後の出 {d:R} ≠ 0.015");
    }

    /// <summary>入りに稼ぎの比の頭打ちは無い：x＝3 の入りは x＝2 より多く、どれだけ大きくても読める工場労働者の 3%（四半期）まで（出し手の人数で決まる）。突然変異：min(x−1, 1) を戻す→赤。</summary>
    [Fact]
    public void T9_入りは手の式どおりで稼ぎの比の頭打ちが無い()
    {
        double last = 0;
        foreach (double x in new[] { 1.5, 2.0, 3.0, 50.0 })
        {
            var (n0, n1, hand) = Bureaucrats(x, entry: true, open: 2);
            Assert.True(hand > 1e-6 && System.Math.Abs((n1 - n0) / hand - 1) <= 1e-9, $"x＝{x} の入り {n1 - n0:R} ≠ 手の {hand:R}");
            Assert.True(n1 - n0 > last, $"x＝{x} の入りが前の x より増えない"); last = n1 - n0;
        }
    }
}

/// <summary>(2189) merch_s の末尾の 35 列（本国の州の技師・教師・官僚・医者・職人の人数・稼ぎ・x・入り・出・中流の出・上流からの押し込み）。期待は手の数と前後の人数の差。</summary>
[Collection("Instruments")]
public class MiddleExitInstrumentTests
{
    private static string NewDir()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_midx_" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        return dir;
    }
    private static MultiNationSim Two() => new([WorldData.ByName("フランス"), WorldData.ByName("イギリス")], seed: 1789UL);
    private static int[] Layers(Region r) => [r.MeritToIndex, r.TeacherPopIndex, r.BureaucratPopIndex, r.DoctorPopIndex, r.ArtisanPopIndex];

    [Fact]
    public void T10_手で置いた盤の列は手の数と前後の人数の差に合う()
    {
        Assert.Equal(35, Instruments.MidHeader.Split('\t').Length - 1);
        Instruments.Configure(NewDir(), "*");
        try
        {
            var sim = Two(); sim.StepQuarter();
            var w = sim.Nations[0].World; var c = w.Coef; var r = w.Region;
            Assert.NotEqual(RegionTier.Colonial, r.Tier);
            c.SoldierMigrationRatePerMonth = new RatePerMonth(0); c.JobSearchRatePerQuarter = new RatePerQuarter(0); c.CapitalRiseRatePerQuarter = new RatePerQuarter(0);
            c.ClergyJoinRatePerQuarter = new RatePerQuarter(0); c.ClergyExitRatePerQuarter = new RatePerQuarter(0);
            var worker = r.Pops[r.MeritFromIndex];
            worker.EarnedPerMonth = worker.LastEarnedPerMonth = new MoneyPerMonth(worker.Size); worker.Literacy = 0.5;
            var ids = Layers(r);
            // 技師 x＝1.4（学費を払って入る）・教師 1.2・官僚 0.8・医者 0.5・職人 0.2
            double[] x = [1.4, 1.2, 0.8, 0.5, 0.2];
            for (int k = 0; k < 5; k++) { Assert.True(ids[k] >= 0 && r.Pops[ids[k]].Size > 1e-3); r.Pops[ids[k]].EarnedPerMonth = r.Pops[ids[k]].LastEarnedPerMonth = new MoneyPerMonth(1.5 * x[k] * r.Pops[ids[k]].Size); }
            foreach (var p in r.Pops) p.UnemploymentRate = new Share(1.0);   // 空き 0＝全て押し込み
            r.Pops[r.InvestorPopIndex].SetSavings(0);                      // 資本家は落ちる（線の下）
            var n0 = ids.Select(i => r.Pops[i].Size).ToArray();
            foreach (int i in new[] { r.ArtisanPopIndex, r.MerchantPopIndex }) r.Pops[i].Literacy = 0;
            SocialBoards.MonthEnd(w); var n1 = ids.Select(i => r.Pops[i].Size).ToArray(); Assert.True(n1[0] > n0[0] && n1[1] > n0[1], "前提：月の終わりの入りが無い");
            Meritocracy.Step(w, c);
            double[] m = Instruments.MidGet(r)!;
            double At(int k, int col) => m[k * Instruments.MidCols + col];
            double forced = 0;
            for (int k = 0; k < 5; k++)
            {
                Assert.Equal(n1[k], At(k, Instruments.MidK), 12);   // 人数・稼ぎ・x は社会移動の頭＝その月に入った人を含む
                Assert.Equal(1.5 * x[k] * n0[k] / n1[k], At(k, Instruments.MidEarn), 9);
                if (k < 4) Assert.Equal(x[k], At(k, Instruments.MidX), 9);
                Assert.Equal(r.Pops[ids[k]].Size - n0[k], At(k, Instruments.MidIn) - At(k, Instruments.MidOut), 9);
                Assert.True(x[k] < 1 ? At(k, Instruments.MidExit) > 0 : At(k, Instruments.MidExit) == 0, $"層 {k}：x＝{x[k]} の出 {At(k, Instruments.MidExit):R}");
                forced += At(k, Instruments.MidForced);
            }
            // 医者は入り 0 の後に出る＝人数×0.03×(1−x)
            Assert.Equal(0.03 * 0.5 * n0[3], At(3, Instruments.MidExit), 9);
            // 押し込みは職人だけへ（専門職へは学識が要る）・学費の入りは押し込みに数えない
            Assert.True(forced > 1e-6 && At(4, Instruments.MidForced) == forced, $"押し込みの行き先が職人でない（{At(4, Instruments.MidForced):R}／{forced:R}）");
            Assert.Equal(n1[0] - n0[0], At(0, Instruments.MidIn), 9); Assert.Equal(n1[1] - n0[1], At(1, Instruments.MidIn), 9);
        }
        finally { Instruments.Configure(null, null); }
    }

    [Fact]
    public void T10b_実走の行は見出しと合い出た行はxが1の下()
    {
        string dir = NewDir();
        Instruments.Configure(dir, "*"); Instruments.SelectTables("merch_s");   // clsflow_s を選ばなくても数える
        var sim = Two();
        try { for (int q = 0; q < 4; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "merch_s1789.tsv"), Instruments.MerchHeaderText);
        int exits = 0, colonial = 0;
        foreach (var r in rows)
            foreach (string k in new[] { "eng", "tea", "bur", "doc", "art" })
            {
                double K = SubstInstrumentTests.D(r, k + "K"), ex = SubstInstrumentTests.D(r, k + "ExitK"), o = SubstInstrumentTests.D(r, k + "OutK");
                if (r["tier"] == "Colonial") { Assert.True(double.IsNaN(K) && double.IsNaN(ex)); colonial++; continue; }
                Assert.True(ex >= -1e-9 && o >= ex - 1e-9, $"{k}：出の全部 {o} が中流の出 {ex} より小さい");
                if (ex > 1e-6) { exits++; Assert.True(SubstInstrumentTests.D(r, k + "X") < 1.0, $"{k}：x が 1 以上で出た"); }
            }
        Assert.True(exits > 0 && colonial > 0, $"対照：出た行 {exits}・植民地格の行 {colonial}");
    }
}
