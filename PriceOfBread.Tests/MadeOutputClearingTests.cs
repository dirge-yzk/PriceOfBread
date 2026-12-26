using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2109) c316mo 作った量の口 MadeOutput＝Output×LastInputFill を、清算で作った時の比 FillP で書く形の番人と。(2133) c322sd 売上の分け（2 の 90）＝作った量が 0 より大きい作り手だけに分け、和が 0 より大でない月の売上は商人へ（計器 salesplit_s と試験 C は消した）の門 E〜H。
/// (a) 月の後に、作った量が正の作り手の全てで MadeOutput＝その月の作った量（計器の口 MadeOf＝清算の act を別の道で積んだ値）。MadeOf は ProduceAtClearing が act を計器へ渡した値で、LastInputFill の書きとは別の道。
/// (b) 投入の無い作り手の LastInputFill は 1.0・全ての作り手の LastInputFill は有限で 0〜1。
/// (c) (2133) 門 E 比の関数・F 保存の盤（作り手＋余り＋商人＝売上）・G 見張り（呼び元の字）・H 世界の月（作った量が 0 より大でない作り手は売上を受けない）。
/// </summary>
[Collection("Instruments")]
public class MadeOutputClearingTests
{
    private const ulong Seed = 1789UL;

    private static MultiNationSim Make(params NationConfig[] cs) => new(cs, Seed, _ => new UtilityAgent(), null);

    [Fact]
    public void A_MadeOutputは清算で作った量と合う_B_投入なしは1()
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_mo_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Make(NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria());
        foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
        sim.DiplomacyFrozen = true;
        int compared = 0, inputBearing = 0, bad = 0;
        double worst = 0;
        try
        {
            Instruments.Phase(sim, Seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, Seed, "warm");
            for (int q = 0; q < 3; q++)
            {
                sim.StepQuarter();
                foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Producers)
                {
                    double fill = p.LastInputFill;
                    Assert.True(double.IsFinite(fill) && fill >= 0 && fill <= 1.0 + 1e-12, "LastInputFill が有限で 0〜1");   // (b)
                    if (p.Inputs.Count == 0) { Assert.Equal(1.0, fill); continue; }   // (b)
                    double made = Instruments.MadeOf(r, p);
                    if (!(made > 0)) continue;   // 眠り・作らなかった月は対象外
                    inputBearing++;
                    double mo = p.MadeOutput;
                    double rel = Math.Abs(mo - made) / Math.Max(Math.Abs(made), 1e-300);
                    if (rel > 1e-12) bad++;
                    worst = Math.Max(worst, rel); compared++;
                }
                Instruments.Quarter(sim, Seed, q);
            }
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); try { Directory.Delete(dir, true); } catch { } }
        Assert.True(compared >= 50, $"対照の件数（投入を持ち作った作り手）＝{compared}");
        Assert.True(bad == 0, $"MadeOutput が清算で作った量と合わない作り手 {bad}/{inputBearing}・最大の相対差 {worst:E3}");
    }

    /// <summary>(2133) 盤：France の州で、投入の無い作り手が 3 つ以上ある州の、投入の無い財 g（その財の作り手の数 cnt）。</summary>
    private static (Region r, int g, int np, int cnt) Board()
    {
        var sim = Make(NationConfig.France());
        var w = sim.Nations[0].World;
        var r = w.Regions.First(x => x.Producers.Count(p => p.Inputs.Count == 0) >= 3);
        int g = r.Producers.First(p => p.Inputs.Count == 0).GoodId;
        int cnt = r.Producers.Count(p => p.GoodId == g);
        return (r, g, r.Producers.Count, cnt);
    }

    /// <summary>(2133) c322sd 門 E：比の関数（和が正なら作った量÷和・0 と数でない値は 0）と、全額を商人へ回す判定（作り手が居ない、または分けの重みの和が 0 より大でない）。</summary>
    [Fact]
    public void E_比の関数_和が正で比_0と数でない値で0_商人の判定()
    {
        Assert.Equal(0.4, EconomyStep.SalesShare(2.0, 5.0));
        Assert.Equal(0.0, EconomyStep.SalesShare(0.0, 0.0));
        Assert.Equal(0.0, EconomyStep.SalesShare(1.0, double.NaN));
        Assert.Equal(1.0, EconomyStep.SalesShare(5e-7, 5e-7));   // 旧の 1e-9 の崖の上の塵
        Assert.Equal(0.6, EconomyStep.SalesShare(3e-10, 5e-10), 15);   // 旧の崖の下（旧＝1÷作り手の数）
        Assert.True(EconomyStep.SalesToMerchant(0, 3.0));
        Assert.True(EconomyStep.SalesToMerchant(2, 0.0));
        Assert.True(EconomyStep.SalesToMerchant(2, double.NaN));
        Assert.False(EconomyStep.SalesToMerchant(2, 5e-7));
        Assert.False(EconomyStep.SalesToMerchant(2, 5e-10));
    }

    /// <summary>(2133) c322sd 門 F 保存の盤：州の財 g の売上 10 を、エンジンの道と同じ条件（作り手の行は作った量の比・余り F は F が正で作り手が居る時・商人は SalesToMerchant の時）で積み、
    /// 作り手の受け＋余りの受け＋商人の受け＝売上（湧かず消えない）。期待の分けは手の算術（盤の入力から）。</summary>
    [Fact]
    public void F_保存の盤_作り手と余りと商人の受けの和は売上()
    {
        var (r, g, np, cnt) = Board();
        Assert.True(cnt >= 2, $"前提：財 g の作り手が 2 人以上（{cnt}）");
        int[] makers = Enumerable.Range(0, np).Where(i => r.Producers[i].GoodId == g).ToArray();
        const double Rev = 10.0;
        (double toMakers, double toSurplus, double toMerchant, double maxOne) Split(double[] act, double f)
        {
            double sum = f; foreach (int i in makers) sum += act[i];
            double m = 0, mx = 0;
            foreach (int i in makers) { double x = Rev * EconomyStep.SalesShare(act[i], sum); m += x; mx = Math.Max(mx, x); }
            double s = f > 0 && cnt != 0 ? Rev * EconomyStep.SalesShare(f, sum) : 0.0;
            double c = EconomyStep.SalesToMerchant(cnt, sum) ? Rev : 0.0;
            return (m, s, c, mx);
        }
        void Rel(double want, double got, string what) => Assert.True(Math.Abs(got - want) <= 1e-12 * Rev, $"{what}：{got:R}（{want:R}）");
        // 盤 1：重みの和 0（作った量も規模も 0）→ 商人が全額
        var a1 = Split(new double[np], 0.0);
        Rel(0.0, a1.toMakers, "盤 1 作り手"); Rel(0.0, a1.toSurplus, "盤 1 余り"); Rel(Rev, a1.toMerchant, "盤 1 商人");
        // 盤 2：和 5e-7・塵の 1 人 → その 1 人が全額（崖が無い）
        var act2 = new double[np]; act2[makers[0]] = 5e-7;
        var a2 = Split(act2, 0.0);
        Rel(Rev, a2.maxOne, "盤 2 塵の 1 人"); Rel(0.0, a2.toMerchant, "盤 2 商人");
        Rel(Rev, a2.toMakers + a2.toSurplus + a2.toMerchant, "盤 2 和");
        // 盤 3：F 3・作り手 1 人が 7 → 作り手 7・余り 3
        var act3 = new double[np]; act3[makers[0]] = 7.0;
        var a3 = Split(act3, 3.0);
        Rel(7.0, a3.toMakers, "盤 3 作り手"); Rel(3.0, a3.toSurplus, "盤 3 余り"); Rel(0.0, a3.toMerchant, "盤 3 商人");
        // 盤 4：F 2e-10・作り手 1 人が 3e-10（和 5e-10＝旧の 1e-9 の下）→ 作り手 6・余り 4
        var act4 = new double[np]; act4[makers[0]] = 3e-10;
        var a4 = Split(act4, 2e-10);
        Rel(6.0, a4.toMakers, "盤 4 作り手"); Rel(4.0, a4.toSurplus, "盤 4 余り"); Rel(0.0, a4.toMerchant, "盤 4 商人");
        foreach (var (a, k) in new[] { (a1, 1), (a3, 3), (a4, 4) }) Rel(Rev, a.toMakers + a.toSurplus + a.toMerchant, $"盤 {k} 和");
    }

    /// <summary>(2133) c322sd 門 G 見張り：エンジンの呼び元が 1 つの比の関数と商人の判定を読む（1÷作り手の数の枝と、和を 1e-9 と比べる判定が残っていない）。非コメント行を数える。</summary>
    [Fact]
    public void G_見張り_分けの呼び元は1つの関数を読み_1割る作り手の数の枝は無い()
    {
        string root = GoodIdGuardTests.RepoRoot();
        static string Code(string path) => string.Join("\n", File.ReadAllLines(path).Select(l => { int c = l.IndexOf("//", StringComparison.Ordinal); return c >= 0 ? l[..c] : l; }));
        static int Count(string s, string pat) { int n = 0, i = 0; while ((i = s.IndexOf(pat, i, StringComparison.Ordinal)) >= 0) { n++; i += pat.Length; } return n; }
        string es = Code(Path.Combine(root, "PriceOfBread.SimCore", "EconomyStep.cs"));
        string ub = Code(Path.Combine(root, "PriceOfBread.SimCore", "UnionBargaining.cs"));
        Assert.True(es.Length > 10000 && ub.Length > 1000, "ソースを読めていない");
        Assert.Equal(0, Count(es, "/ producerCount"));
        Assert.Equal(0, Count(ub, "/ producerCount"));
        Assert.Equal(0, Count(es, "ActSum[gi] > Eps"));
        Assert.Equal(0, Count(ub, "madeSum[gi] > Eps"));
        Assert.Equal(1, Count(es, "SalesShare(scratch.ActOut[pi], scratch.ActSum[gi])"));
        Assert.Equal(1, Count(es, "SalesShare(f, scratch.ActSum[gi])"));
        Assert.Equal(1, Count(es, "SalesToMerchant(producerCount[gi], scratch.ActSum[gi])"));
        Assert.Equal(1, Count(ub, "EconomyStep.SalesShare(madeOut[pi], madeSum[gi])"));
    }

    /// <summary>(2133) c322sd 門 H：世界の月を回し、その財をほかの作り手が作った月に、作った量 MadeOutput が 0 より大でない作り手の売上の帳 LastRevenue は 0（国内の分けは作った量の比）。誰も作らなかった月は、売れ残りの代金を作り手の規模の比で受け取る＝規模 0 なら 0。
    /// 旧の形（和が 1e-9 以下なら 1÷作り手の数）では、誰も作らなかった財の作り手が売上を受けて赤。眠りの作り手はエンジンが 0 を書き、輸出の代金 PaySales は作った量が正の作り手にだけ払う。</summary>
    [Fact]
    public void H_世界の月_ほかの作り手が作った月に作らなかった作り手は売上を受けない()
    {
        var sim = Make(NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria());
        foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
        sim.DiplomacyFrozen = true;
        int zeroMade = 0, paid = 0, bad = 0, idlePaid = 0;
        double worst = 0; string? first = null;
        sim.StartWarmup();
        for (int q = 0; q < 3; q++)
        {
            sim.StepQuarter();
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Producers)
            {
                if (p.MadeOutput > 0) { if (p.LastRevenue > 0) paid++; continue; }
                zeroMade++;
                if (!(r.Markets[p.GoodId].LastProduced > 0) && p.Scale > 0) { if (p.LastRevenue > 0) idlePaid++; continue; }   // 誰も作らなかった財の売れ残りの代金
                if (p.LastRevenue != 0)
                {
                    bad++; worst = Math.Max(worst, Math.Abs(p.LastRevenue));
                    first ??= $"{r.Name}・{Catalog.Goods[p.GoodId].Name}・{p.RecipeName}：LastRevenue {p.LastRevenue:R}";
                }
            }
        }
        Assert.True(zeroMade >= 50, $"対照：作った量が 0 より大でない作り手の件数＝{zeroMade}");
        Assert.True(paid >= 50, $"対照：作った量が正で売上を受けた作り手の件数＝{paid}");
        Assert.True(idlePaid > 0, "対照：誰も作らなかった月に売れ残りの代金を受けた作り手が居ない");
        Assert.True(bad == 0, $"作った量が 0 より大でないのに売上を受けた作り手 {bad}/{zeroMade}・最大 {worst:E3}・例 {first}");
    }

    [Fact]
    public void D_清算の順の後に来る投入の作り手の充足は清算で読んだ前の月の比で書かれる_その月の配り率の最小ではない()
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_mo_lag_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Make(NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria());
        foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
        sim.DiplomacyFrozen = true;
        int lagBoards = 0, checkedN = 0, bad = 0;
        double minGap = double.MaxValue;
        try
        {
            Instruments.Phase(sim, Seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, Seed, "warm");
            // 盤を置く：州ごとに投入を持つ 2 つの財 X・Y の作り手を 1 人ずつ選び、互いの財を投入に足して輪を作る（清算の順でどちらかの作り手が、まだ清算していない投入を前の月の配り率で読む）
            // 投入の量は大きく置いて、足す財を不足させる＝月ごとの配り率が 1 でなく動く。Inputs の表は製法で共有されうるので新しい表に置き換える
            bool Ok(Producer x) => x.Inputs.Count > 0 && x.Output > 0 && x.Inputs.All(i => i.GoodId != Catalog.LaborId && Catalog.Goods[i.GoodId].Nutrition <= 0) && Catalog.Goods[x.GoodId].Nutrition <= 0;
            int wired = 0;
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
            {
                var a = r.Producers.FirstOrDefault(Ok);
                if (a is null) continue;
                var b = r.Producers.FirstOrDefault(x => Ok(x) && x.GoodId != a.GoodId);
                if (b is null) continue;
                a.Inputs = new List<Input>(a.Inputs) { new Input(b.GoodId, 3.0) };
                b.Inputs = new List<Input>(b.Inputs) { new Input(a.GoodId, 3.0) };
                wired++;
            }
            Assert.True(wired >= 5, $"盤：輪を置いた州の数＝{wired}");
            for (int q = 0; q < 4; q++)
            {
                sim.StepQuarter();
                foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Producers)
                {
                    if (p.Inputs.Count == 0 || !(p.Output > 0)) continue;
                    double made = Instruments.MadeOf(r, p);
                    if (!(made > 0)) continue;
                    // 盤の前提：労働力と食の 2 段の財（LastRation が別の式で書かれる）を投入に持たない作り手だけ。この月の配り率の最小は市場の LastRation の最小に等しい
                    bool plain = true; double oldMin = 1.0;
                    foreach (var inp in p.Inputs)
                    {
                        var gd = Catalog.Goods[inp.GoodId];
                        if (inp.GoodId == Catalog.LaborId || gd.Nutrition > 0) { plain = false; break; }
                        oldMin = Math.Min(oldMin, r.Markets[inp.GoodId].LastRation.Value);
                    }
                    if (!plain) continue;
                    // (2127) c320mt 母集合は作った量÷計画（MadeOf÷Output）とその月の配り率の最小の差で選ぶ。確かめる値 LastInputFill では選ばない（結果の値で母集合を選ぶと、旧の最小を読む壊れた実装は母集合から外れて緑のままになる＝(2115) mc の反証役 v 中）
                    double madeRatio = made / p.Output;
                    double fillNow = p.LastInputFill;
                    double gap = Math.Abs(madeRatio - oldMin);
                    if (gap > 1e-6) { lagBoards++; minGap = Math.Min(minGap, gap); }   // 前の月の比を読む母集合（前提の Assert は下で件数を見る）
                    // 項 1：made が正で plain な全ての作り手（母集合の外も含む）で LastInputFill＝作った量÷計画（清算で作った時の比 FillP）
                    double rel = Math.Abs(fillNow - madeRatio) / Math.Max(fillNow, 1e-300);
                    if (rel > 1e-12) bad++;
                    checkedN++;
                }
                Instruments.Quarter(sim, Seed, q);
            }
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); try { Directory.Delete(dir, true); } catch { } }
        Assert.True(lagBoards >= 1, $"前提：清算の時に前の月の比を読み、その月の配り率の最小と 1e-6 より違う作り手の件数＝{lagBoards}");
        // (2130) c321mu 旧の checkedN>=lagBoards は作りから常に真（母集合は調べた全件の部分集合）。母集合の外で本体が確かめた件数 checkedN−lagBoards≥1 に直す＝本体の確かめを母集合だけに絞る変異で赤になる
        Assert.True(checkedN - lagBoards >= 1, $"対照：母集合の外で本体が確かめた件数＝{checkedN - lagBoards}（調べた全件 {checkedN}・母集合 {lagBoards}）");
        Assert.True(bad == 0, $"LastInputFill が作った量÷計画（相対 1e-12）と合わない作り手 {bad}/{checkedN}・旧の最小との最小の差 {minGap:E3}");
    }
}
