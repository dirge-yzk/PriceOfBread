using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// ★(649) PopDecision の駆動の表（<c>urxpd_s</c>）の番人（読むだけの計器・恒等）。
/// ①駆動の写し：<see cref="Instruments.UrxPdDrive"/> の flow が、同じ盤面で本物の <see cref="PopDecision.Run"/> を走らせた前後の農村・都市の規模の差と一致する（期待値は本物の Run の前後の差から作る＝計器の式を再利用しない）。
///   農村→都市・都市→農村・所得の差が大きい・町の稼ぎが足りない・農奴の門の 5 通りの盤面。
/// ③軌道が計器で変わらないことは InstrumentsTests の全ビット一致の番人が見る（挙げる国は *）。
/// </summary>
[Collection("Instruments")]
public class UrxInstrumentTests
{
    private static Scenario Famine(ulong s) => new() { Seed = s, Kind = ScenarioKind.RegionalFamine, Coef = new Coefficients() };

    private static (Region r, Pop rural, Pop urban, Coefficients c) Board(double incRural, double incUrban, double fillRural, double fillUrban, bool capital)
    {
        var (_, r, rural, urban, c) = BoardW(incRural, incUrban, fillRural, fillUrban, capital);
        return (r, rural, urban, c);
    }

    private static (World w, Region r, Pop rural, Pop urban, Coefficients c) BoardW(double incRural, double incUrban, double fillRural, double fillUrban, bool capital)
    {
        var sim = new Simulation(Famine(1), new NullAgent());
        var w = sim.World; var r = w.Regions[0];
        Pop Of(int cls) { foreach (var p in r.Pops) if (p.ClassId == cls) return p; throw new System.InvalidOperationException(); }
        var rural = Of(0); var urban = Of(1);
        rural.FoodNeed = 0.8 * rural.Size; rural.FoodMet = fillRural * rural.FoodNeed; rural.EarnedPerMonth = new MoneyPerMonth(incRural * rural.Size);
        urban.FoodNeed = 0.8 * urban.Size; urban.FoodMet = fillUrban * urban.FoodNeed; urban.EarnedPerMonth = new MoneyPerMonth(incUrban * urban.Size);
        r.CapitalEnabled = capital;
        return (w, r, rural, urban, w.Coef);
    }

    private static void Match(string what, double incRural, double incUrban, double fillRural, double fillUrban, bool capital, double serfFree = 1.0, double food = 0.1)
    {
        var (r, rural, urban, c) = Board(incRural, incUrban, fillRural, fillUrban, capital);
        Assert.True(Instruments.UrxPdDrive(c, r, new MoneyPerMonth(food), serfFree, out var d), what + "：対が取れない");
        double u0 = urban.Size, r0 = rural.Size;
        PopDecision.Run(r, c, new MoneyPerMonth(food), serfFree);
        double actual = urban.Size - u0;   // 農村→都市が正
        Assert.True(Math.Abs(actual - d.Flow) <= 1e-9 * Math.Max(1, Math.Abs(actual)), $"{what}：計器の flow {d.Flow} と本物の Run の都市の増分 {actual} が違う");
        Assert.True(Math.Abs((r0 - rural.Size) - actual) <= 1e-9 * Math.Max(1, Math.Abs(actual)), $"{what}：農村の減りと都市の増えが合わない（前提）");
        Assert.True(Math.Abs(actual) > 1e-9, $"{what}：flow が 0＝この盤面は何も検査していない");
    }

    [Fact]
    public void 駆動の写しは本物のPopDecisionの前後の差と一致する()
    {
        Match("農村→都市", 0.1, 0.3, 0.9, 0.9, capital: false);
        Match("都市→農村", 0.3, 0.1, 0.9, 0.9, capital: false);
        Match("所得の差が大きい", 0.1, 0.5, 0.9, 0.9, capital: true);
        Match("町の稼ぎが足りない", 0.1, 0.3, 0.9, 0.2, capital: false, food: 1.0);
        Match("農奴の門が絞る", 0.1, 0.3, 0.9, 0.9, capital: false, serfFree: 0.25);
    }

    [Fact]
    public void 駆動の行は養える人数と農奴の法の印を正しく立てる()
    {
        var (r2, _, _, c2) = Board(0.1, 0.3, 0.9, 0.2, capital: false);
        Assert.True(Instruments.UrxPdDrive(c2, r2, new MoneyPerMonth(1.0), 1.0, out var d2));
        Assert.True(d2.FedBound && !d2.SerfGated && d2.Flow < 0, "養える人数で決まった印が立たない");
        var (r3, _, _, c3) = Board(0.1, 0.3, 0.9, 0.9, capital: false);
        Assert.True(Instruments.UrxPdDrive(c3, r3, new MoneyPerMonth(0.02), 0.25, out var d3));
        Assert.True(d3.SerfGated, "農奴の門の印が立たない");
        var (r4, _, _, c4) = Board(0.1, 0.3, 0.9, 0.9, capital: false);
        Assert.True(Instruments.UrxPdDrive(c4, r4, new MoneyPerMonth(0.02), 1.0, out var d4));
        Assert.False(d4.SerfGated || d4.FedBound, "門の印が立ちすぎ（対照）");
    }

    private static (string[] H, List<string[]> Rows) Table(string path)
    {
        var lines = System.IO.File.ReadAllLines(path);
        return (lines[0].Split('\t'), lines.Skip(1).Select(l => l.Split('\t')).ToList());
    }
    private static double D(string s) => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void 駆動の表は本国の州の月次の行を書く()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_urx_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], 1789UL, _ => new UtilityAgent());
            foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
            Instruments.Phase(sim, 1789UL, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, 1789UL, "warm");
            const int Q = 16;
            try { for (int q = 0; q < Q; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
            finally { Instruments.Close(sim); }
            // urxpd_s：本国の州の月次の行があり、regionMonths が正
            var (ph, prow) = Table(System.IO.Path.Combine(dir, "urxpd_s1789.tsv"));
            Assert.Equal(43, ph.Length);   // 移りの駆動 22 列＋(1312) c136ur の U0 の 21 列
            Assert.All(prow, x => Assert.Equal(ph.Length, x.Length));
            int fb = Array.IndexOf(ph, "fedBound"), fc = Array.IndexOf(ph, "wFoodCost"), st = Array.IndexOf(ph, "sumTotal"), wf = Array.IndexOf(ph, "wFed");
            Assert.True(prow.All(x => D(x[fc]) > 0 && double.IsFinite(D(x[wf])) && D(x[st]) > 0) && prow.Any(x => D(x[fb]) > 0), "食の代金の列が 0 か、養える人数の列が数でないか、養える人数で決まった月が 1 つも無い");
            Assert.True(prow.Count > 0 && prow.Any(r => D(r[3]) > 0), "urxpd の行が無い");
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    // ---------------------------------------------------------------- (697) 往復の表 urxrt_s と州の生産の列（region_s の末尾 6 列）----------------------------------------------------------------

    /// <summary>★(697) 往復の表の口（Pop.Blend の末尾）が PopDecision の流れに合う：期待値は本物の Run の前後の都市の規模の差（計器の外の読み）から作る。農村→都市は入り・都市→農村は出・反対側は 0。</summary>
    [Theory]
    [InlineData(0.1, 0.3, true)]
    [InlineData(5.0, 0.01, false)]
    public void 往復の表の口はPopDecisionの流れに合う(double incRural, double incUrban, bool toUrban)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_urxrt_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var (w, r, _, urban, c) = BoardW(incRural, incUrban, 0.9, 0.9, capital: false);
            Instruments.Begin(w);   // 月初の写し：POP を台帳の持ち主へ登録し Active を立てる
            double u0 = urban.Size;
            PopDecision.Run(r, c, new MoneyPerMonth(0.1), 1.0);
            double actual = urban.Size - u0;   // 計器の外の読み＝農村→都市が正
            Assert.True(Math.Abs(actual) > 1e-9, "前提：この盤面で人が動いていない");
            var peek = Instruments.UrxRtPeek(w);
            Assert.True(peek.TryGetValue("PopDecision", out var pd), "PopDecision の路が積まれていない：" + string.Join(",", peek.Keys));
            Assert.True((actual > 0) == toUrban, $"前提：この盤面の向きが違う（都市の増分 {actual}）");
            double expIn = actual > 0 ? actual : 0, expOut = actual < 0 ? -actual : 0;
            Assert.True(Math.Abs(pd.In - expIn) <= 1e-9 * Math.Max(1, Math.Abs(actual)), $"入り {pd.In} と期待 {expIn}");
            Assert.True(Math.Abs(pd.Out - expOut) <= 1e-9 * Math.Max(1, Math.Abs(actual)), $"出 {pd.Out} と期待 {expOut}");
            Assert.Equal(1.0, pd.Calls);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }


    /// <summary>★(697) 社会移動の全ての人の移し（Meritocracy.Step）の前後で、往復の表の積みの純（入−出の全ての路の和）が国の都市の規模の差に一致する（期待値は計器の外の世界の POP の数え直し）。
    /// 動きが全く無い盤面で通らない（非空）こと。州の生産の列は factory_s の元（CapRow）と別の経路で数えた値に一致する。</summary>
    [Fact]
    public void 往復の積みの純は都市の規模の差に合い_州の生産の列は工場の表と合う()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_urxrt2_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], 1789UL, _ => new UtilityAgent());
            Instruments.Phase(sim, 1789UL, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, 1789UL, "warm");
            const int Q = 12;
            for (int q = 0; q < Q; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); }
            var caps = sim.Nations.Select(n => Instruments.CapRow(n.World)).ToList();   // 最後の四半期の断面（下の社会移動の前に取る＝生産者は動かない）
            double moved = 0;
            foreach (var n in sim.Nations)
            {
                var w = n.World;
                double U() { double u = 0; foreach (var rg in w.Regions) u += rg.SumUrbanPopulation(); return u; }
                Instruments.Begin(w);   // 新しい POP を登録して Active を立て直す
                var before = Instruments.UrxRtPeek(w);
                double u0 = U();
                Meritocracy.Step(w, w.Coef);
                double u1 = U();
                var after = Instruments.UrxRtPeek(w);
                double net = 0, gross = 0;
                foreach (var kv in after)
                {
                    before.TryGetValue(kv.Key, out var b);
                    net += (kv.Value.In - b.In) - (kv.Value.Out - b.Out); gross += (kv.Value.In - b.In) + (kv.Value.Out - b.Out);
                }
                Assert.True(Math.Abs(net - (u1 - u0)) <= 1e-6 * Math.Max(1, Math.Abs(u1 - u0)), $"{Instruments.NameOf(w)}：積みの純 {net} と都市の規模の差 {u1 - u0}");
                moved += gross;
            }
            Assert.True(moved > 1e-6, "前提：社会移動で都市の POP に出入りが 1 件も無い＝この番人は何も検査していない");
            Instruments.Close(sim);
            // 州の生産の列：region_s の最後の四半期の行の和＝CapRow（factory_s の元）の工場の列
            var (h, rows) = Table(System.IO.Path.Combine(dir, "region_s1789.tsv"));
            foreach (var hn in (Instruments.RegionProdHeaderText + "	" + Instruments.RegionExtraHeaderText).Split('	')) Assert.True(Array.IndexOf(h, hn) >= 0, "列が無い " + hn);   // (1392) 列は位置でなく列名で引く
            Assert.All(rows, x => Assert.Equal(h.Length, x.Length));
            int ci(string c2) { int i = Array.IndexOf(h, c2); Assert.True(i >= 0, "列が無い " + c2); return i; }
            int lastQ = rows.Max(x => int.Parse(x[ci("quarter")]));
            var capHead = Instruments.CapHeaderLine.Split('\t');
            for (int ni = 0; ni < sim.Nations.Count; ni++)
            {
                var cap = caps[ni];
                var mine = rows.Where(x => int.Parse(x[ci("quarter")]) == lastQ && x[ci("nationIndex")] == ni.ToString()).ToList();
                Assert.NotEmpty(mine);
                double Sum(string col) => mine.Sum(x => D(x[ci(col)]));
                int at(string col) => Array.IndexOf(capHead, col) - 4;   // CapRow は quarter・year・nationUid・nation の 4 列を持たない
                Assert.Equal(cap[at("factoryActiveCount")], Sum("factoryActiveCount"));
                Assert.Equal(cap[at("factoryBankruptCount")], Sum("factoryBankruptCount"));
                Assert.True(Math.Abs(cap[at("outputRefValuePerMonth")] - Sum("factoryOutputRefValuePerMonth")) <= 1e-6 * Math.Max(1, Math.Abs(cap[at("outputRefValuePerMonth")])), "工場の産出が factory_s の元と合わない");
                Assert.True(Sum("factoryOutputRefValuePerMonth") > 0 && Sum("extractionOutputRefValuePerMonth") > 0 && Sum("extractionActiveCount") > 0, "前提：工場か採取の産出が 0＝この番人は何も検査していない");
                // 採取の列は factory_s に対の列が無い＝別の書き方（全生産者の絞り込み）で数え直す：労働を買わず・労働財でなく・倒産でなく・操業か産出が正
                var ext = sim.Nations[ni].World.Regions.SelectMany(rg => rg.Producers).Where(s => !s.BuysLabor && !Catalog.IsLaborGood(s.GoodId)).ToList();
                Assert.Equal(ext.Count(s => !s.Bankrupt && (s.Scale != 0 || s.Output != 0)), Sum("extractionActiveCount"));
                Assert.Equal(ext.Count(s => s.Bankrupt), Sum("extractionBankruptCount"));
                double extOut = ext.Where(s => !s.Bankrupt && (s.Scale != 0 || s.Output != 0)).Sum(s => s.Output * Catalog.RefPrices[s.GoodId]);
                Assert.True(Math.Abs(extOut - Sum("extractionOutputRefValuePerMonth")) <= 1e-6 * Math.Max(1, extOut), $"採取の産出 {Sum("extractionOutputRefValuePerMonth")} と数え直し {extOut}");
                Assert.All(mine, x => { foreach (var col in new[] { "factoryOutputRefValuePerMonth", "extractionOutputRefValuePerMonth", "factoryActiveCount", "factoryBankruptCount", "extractionActiveCount", "extractionBankruptCount" }) Assert.True(D(x[ci(col)]) >= 0); });
            }
            // urxrt_s の表：行があり、列が揃い、PopDecision の路が出ている
            var (rh, rrows) = Table(System.IO.Path.Combine(dir, "urxrt_s1789.tsv"));
            Assert.Equal(Instruments.UrxRtHeaderText, string.Join('\t', rh));
            Assert.All(rrows, x => Assert.Equal(rh.Length, x.Length));
            Assert.Contains(rrows, x => x[3] == "PopDecision" && (D(x[4]) > 0 || D(x[5]) > 0));
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
