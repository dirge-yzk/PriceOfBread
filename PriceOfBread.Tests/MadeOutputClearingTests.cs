using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2109) c316mo 作った量の口 MadeOutput＝Output×LastInputFill を、清算で作った時の比 FillP で書く形の番人と、計器 salesplit_s（2 の 90＝売上の分けの頭数の道と塵の道）の単体の試験。
/// (a) 月の後に、作った量が正の作り手の全てで MadeOutput＝その月の作った量（計器の口 MadeOf＝清算の act を別の道で積んだ値）。MadeOf は ProduceAtClearing が act を計器へ渡した値で、LastInputFill の書きとは別の道。
/// (b) 投入の無い作り手の LastInputFill は 1.0・全ての作り手の LastInputFill は有限で 0〜1。
/// (c) 計器の盤を試験の中で置く：ActSum＝0 で売上が正の財は頭数の道（作っていない作り手へ売上が行く）・ActSum＝5e-7 は桁の区分 le1e-6 で 1 人が全てを受ける。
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

    private static (World w, Region r, int g, int np, int cnt) Board()
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_ss_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Make(NationConfig.France());
        var w = sim.Nations[0].World;
        var r = w.Regions.First(x => x.Producers.Count(p => p.Inputs.Count == 0) >= 3);
        int g = r.Producers.First(p => p.Inputs.Count == 0).GoodId;
        int cnt = r.Producers.Count(p => p.GoodId == g);
        return (w, r, g, r.Producers.Count, cnt);
    }

    [Fact]
    public void C_計器_頭数の道は作っていない作り手へ売上が行く_塵の道は1人が全てを受ける()
    {
        var (w, r, g, np, cnt) = Board();
        try
        {
            int ng = Catalog.Goods.Length;
            var dormant = new byte[np];
            var actOut = new double[np]; var actSum = new double[ng]; var pc = new int[ng]; var rev = new double[ng];
            for (int i = 0; i < np; i++) pc[r.Producers[i].GoodId]++;
            rev[g] = 10.0;
            Assert.True(cnt >= 3);
            // 頭数の道：ActSum＝0・売上 10
            Instruments.Salesplit(w, r, np, dormant, actOut, actSum, pc, rev, false);
            var rows = Instruments.SalesplitRows(w);
            Assert.Single(rows);
            var c = rows[0].Split('\t');
            string gname = Catalog.Goods[g].Name;
            Assert.Equal(gname, c[5]);
            Assert.Equal("le1e-9", c[10]); Assert.Equal("1", c[11]);   // band・headsPath
            Assert.Equal("0", c[7]);   // makers
            Assert.Equal(10.0, double.Parse(c[13], System.Globalization.CultureInfo.InvariantCulture), 9);   // 作っていない作り手へ行った額＝売上の全て
            // 塵の道：1 人が 5e-7 を作る
            Instruments.SalesplitClear(w);
            int first = Enumerable.Range(0, np).First(i => r.Producers[i].GoodId == g);
            actOut[first] = 5e-7; actSum[g] = 5e-7;
            Instruments.Salesplit(w, r, np, dormant, actOut, actSum, pc, rev, true);
            c = Instruments.SalesplitRows(w).Single().Split('\t');
            Assert.Equal("le1e-6", c[10]); Assert.Equal("0", c[11]); Assert.Equal("1", c[12]);
            Assert.Equal("1", c[7]);   // makers
            Assert.Equal(0.0, double.Parse(c[13], System.Globalization.CultureInfo.InvariantCulture), 12);
            Assert.Equal(1.0, double.Parse(c[14], System.Globalization.CultureInfo.InvariantCulture), 12);   // 最大の分けの比
            Assert.Equal(5e-7, double.Parse(c[15], System.Globalization.CultureInfo.InvariantCulture), 15);   // その作り手の作った量
            // 普通の量（1）は行を書かない
            Instruments.SalesplitClear(w);
            actOut[first] = 1.0; actSum[g] = 1.0;
            Instruments.Salesplit(w, r, np, dormant, actOut, actSum, pc, rev, false);
            Assert.Empty(Instruments.SalesplitRows(w));
        }
        finally { Instruments.Configure(null, null); }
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
