using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(823) 線 c65sv：計器 silverst_s（銀の平価の注入の州の表・読むだけ）の番人（silverwt_s は (1554) で消した）。
/// 機構の試験＝薄い側の額の純関数の手の値／実盤面の上位の並び／手で組んだ盤面で入った・出た州と上位の並びと造幣の取り込み。
/// ⚠突然変異＝min を max に→U1 が赤／自走査が金鉱を銀の市場から読む・前の州の市場を読む→U2 が赤／入った・出たの取り違え・上位を昇順・前の集合を更新しない→U3 が赤／取り込みを 0 に戻さない・金属の取り違え→U4 が赤。</summary>
public class SilverstInstrumentTests
{
    [Fact]
    public void 薄い側の額の票は2辺の小さい方で_非有限と非正の辺は票なし()
    {
        Assert.Equal(3.0, Instruments.SilverMinWeight(3.0, 5.0));
        Assert.Equal(3.0, Instruments.SilverMinWeight(5.0, 3.0));
        Assert.Equal(4.0, Instruments.SilverMinWeight(4.0, 4.0));
        Assert.Equal(0.0, Instruments.SilverMinWeight(0.0, 5.0));
        Assert.Equal(0.0, Instruments.SilverMinWeight(-1.0, 5.0));
        Assert.Equal(0.0, Instruments.SilverMinWeight(double.NaN, 5.0));
        Assert.Equal(0.0, Instruments.SilverMinWeight(5.0, double.PositiveInfinity));
        Assert.Equal(0.0, Instruments.SilverMinWeight(double.NegativeInfinity, double.NaN));
    }

    static List<Dictionary<string, string>> Rows(string path)
    {
        var lines = System.IO.File.ReadAllLines(path);
        var h = lines[0].Split('\t');
        return lines.Skip(1).Select(l => { var p = l.Split('\t'); Assert.Equal(h.Length, p.Length); var d = new Dictionary<string, string>(); for (int i = 0; i < h.Length; i++) d[h[i]] = p[i]; return d; }).ToList();
    }
    static double D(Dictionary<string, string> r, string k) => r[k] == "nan" ? double.NaN : double.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture);

    static bool Live(Region r)
    {
        if (Catalog.SilverId >= r.Markets.Length || Catalog.GoldOreId >= r.Markets.Length) return false;
        var a = r.Markets[Catalog.SilverId]; var u = r.Markets[Catalog.GoldOreId];
        return (a.LastDemand > 1e-9 || a.LastProduced > 1e-9) && (u.LastDemand > 1e-9 || u.LastProduced > 1e-9) && a.Price > 1e-9 && u.Price > 1e-9;
    }

    [Collection("Instruments")]
    public class OnTheBoard
    {
        static List<Dictionary<string, string>> Quarters(double flag, int quarters)
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sst_" + Guid.NewGuid().ToString("N"));
            Instruments.Configure(dir, "*");
            try
            {
                var sim = new MultiNationSim(MultiNationShared.FourNations(), seed: 1789, coef: new Coefficients { SilverParityDemandWeighted = flag });
                try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
                finally { Instruments.Close(sim); }
                return Rows(System.IO.Path.Combine(dir, "silverst_s1789.tsv"));
            }
            finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
        }

        /// <summary>(1560) 銀の平価の注入（<c>World.SilverGoldRatio</c>）を、計器の自走査の返す A′（<c>SilverstEnd</c> の <c>RelRef</c>・薄い側の額の票）と、試験が自分で組んだ等しい重みの値で確かめる。
        /// 四半期を回した直後の市場は注入の時点から動かない前提（実測で一致を確かめている＝食い違えば赤）。旗 0＝等しい重み・旗 1＝旗 2＝A′。
        /// （旧の silverwt_s の突き合わせ〔(1554) で表ごと消した〕の独立な部分＝エンジンの票と自走査の突き合わせの書き直し）。</summary>
        static List<(double Ratio, double RelRef, double RelW1, double Equal)> Injections(double flag, int quarters = 3)
        {
            var sim = new MultiNationSim(MultiNationShared.FourNations(), seed: 1789, coef: new Coefficients { SilverParityDemandWeighted = flag });
            var list = new List<(double, double, double, double)>();
            double refAg = Catalog.RefPrices[Catalog.SilverId], refAu = Catalog.RefPrices[Catalog.GoldOreId];
            for (int q = 0; q < quarters; q++)
            {
                sim.StepQuarter();
                double ratio = sim.Nations[0].World.SilverGoldRatio;
                Assert.All(sim.Nations, n => Assert.Equal(ratio, n.World.SilverGoldRatio));   // 全ての国が同じ比を受ける
                var agg = Instruments.SilverstEnd(sim, false, 900 + q);
                double lnSum = 0; int cnt = 0;   // 等しい重み＝live な州の価格比の対数の平均（試験が自分で選ぶ）
                foreach (var r in sim.Nations.SelectMany(n => n.World.Regions).Where(Live))
                { lnSum += Math.Log(r.Markets[Catalog.SilverId].Price / r.Markets[Catalog.GoldOreId].Price); cnt++; }
                Assert.True(cnt >= 3, "前提が崩れた：生きた州が 3 つ無い");
                list.Add((ratio, agg.RelRef, agg.RelW1, Math.Exp(lnSum / cnt) / (refAg / refAu)));
            }
            return list;
        }
        static bool Close(double a, double b, double tol = 1e-12) => Math.Abs(a / b - 1) <= tol;

        [Fact]
        public void 旗2の注入は計器の自走査のAプライムと一致し_w1とも等しい重みとも違う()
        {
            var on = Injections(2.0);
            bool differs = false;
            foreach (var (ratio, relRef, relW1, equal) in on)
            {
                Assert.True(Close(ratio, relRef), $"旗 2：注入 {ratio:R} と自走査の A′ {relRef:R}");
                if (Math.Abs(ratio / relW1 - 1) > 1e-6 && Math.Abs(ratio / equal - 1) > 1e-6) differs = true;
            }
            Assert.True(differs, "前提が崩れた：この盤面では A′ が w1 か等しい重みと同じで、試験が値 2 とほかを区別しない");
        }

        [Fact]
        public void 旗0は等しい重みの値と一致し_値1は値2と同じAプライムになる()
        {
            var off = Injections(0.0); var one = Injections(1.0); var two = Injections(2.0);
            bool aDiffersFromEqual = false, notW1 = false;
            for (int i = 0; i < off.Count; i++)
            {
                Assert.True(Close(off[i].Ratio, off[i].Equal), $"旗 0：注入 {off[i].Ratio:R} と等しい重み {off[i].Equal:R}");
                Assert.Equal(two[i].Ratio, one[i].Ratio);                          // 値 1 と値 2 は全ビット同じ（w1 の枝は無い）
                Assert.True(Close(one[i].Ratio, one[i].RelRef), $"値 1：注入 {one[i].Ratio:R} と A′ {one[i].RelRef:R}");
                if (Math.Abs(one[i].Ratio / off[i].Ratio - 1) > 1e-6) aDiffersFromEqual = true;
                if (Math.Abs(one[i].Ratio / one[i].RelW1 - 1) > 1e-6) notW1 = true;
            }
            Assert.True(aDiffersFromEqual, "前提が崩れた：旗 0 と値 1 の注入が同じで、旗の効きを区別していない");
            Assert.True(notW1, "前提が崩れた：値 1 の注入が w1 の rel と同じで、w1 の枝が消えたことを確かめていない");
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(1.0)]
        public void 上位の票の並びと最初の注入の行が別の道の値と合う(double flag)
        {
            var st = Quarters(flag, 3);
            Assert.Contains(st, x => D(x, "seq") == 3 && x["kind"] == "T1" && x["rank"] == "1");
            Assert.True(st.Select(x => D(x, "seq")).Distinct().Count() == 3, "前提が崩れた：3 回の注入の行が揃わない");
            Assert.DoesNotContain(st, x => D(x, "seq") == 1 && (x["kind"] == "E" || x["kind"] == "L"));   // 最初の注入は前の集合が無い
            foreach (var x in st.Where(x => x["kind"] == "T1" && x["rank"] == "1"))
            {
                double share = D(x, "w1Share");
                Assert.True(share > 0 && share <= 1, "T1 の 1 位の票の割合が (0,1] の外");
            }
            foreach (var g in st.Where(s => s["kind"] == "T1" || s["kind"] == "TR" || s["kind"] == "TV").GroupBy(s => (seq: s["seq"], kind: s["kind"])))
            {
                string col = g.Key.kind == "T1" ? "w1" : g.Key.kind == "TR" ? "wMinRef" : "wMinVal";
                var ws = g.Select(y => D(y, col)).ToList();
                Assert.True(ws.Count <= 5);
                for (int i = 1; i < ws.Count; i++) Assert.True(ws[i] <= ws[i - 1], "上位の並びが票の降順でない");
            }
        }

        [Fact]
        public void 手で組んだ盤面で入った州と出た州と上位の並びと造幣の取り込みが数えられる()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_sst_" + Guid.NewGuid().ToString("N"));
            Instruments.Configure(dir, "*");
            try
            {
                var sim = new MultiNationSim(MultiNationShared.FourNations(), seed: 1789, coef: new Coefficients());
                Region target, other;
                Instruments.SilverstAgg a0, a1, a2, a3, a4;
                try
                {
                    for (int q = 0; q < 2; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); }
                    var live = sim.Nations.SelectMany(n => n.World.Regions).Where(Live).ToList();
                    Assert.True(live.Count >= 3, "前提が崩れた：生きた州が 3 つ無い");
                    target = live[0]; other = live.First(r => r.Name != target.Name);
                    var tAg = target.Markets[Catalog.SilverId];
                    double d0 = tAg.LastDemand, p0 = tAg.LastProduced;
                    a0 = Instruments.SilverstEnd(sim, false, 900);
                    // ① 出た：銀の市場を死なせる
                    tAg.LastDemand = 0; tAg.LastProduced = 0;
                    a1 = Instruments.SilverstEnd(sim, false, 901);
                    // ② 入った：戻す＋造幣の取り込み（銀 5 を 1 回・金鉱 3 と 2 の 2 回）
                    tAg.LastDemand = d0; tAg.LastProduced = p0;
                    Instruments.SilverMintCapture(target, Catalog.SilverId, 5.0);
                    Instruments.SilverMintCapture(target, Catalog.GoldOreId, 3.0);
                    Instruments.SilverMintCapture(target, Catalog.GoldOreId, 2.0);
                    a2 = Instruments.SilverstEnd(sim, false, 902);
                    // ③ 取り込みは注入ごとに 0 へ戻る：もう一度出す
                    tAg.LastDemand = 0; tAg.LastProduced = 0;
                    a3 = Instruments.SilverstEnd(sim, false, 903);
                    // ④ 別の州の金鉱の需要を桁違いに上げる＋戻して入れる
                    tAg.LastDemand = d0; tAg.LastProduced = p0;
                    other.Markets[Catalog.GoldOreId].LastDemand = 1e9;
                    a4 = Instruments.SilverstEnd(sim, false, 904);
                }
                finally { Instruments.Close(sim); }
                Assert.Equal(0, a0.EnterCount + a0.LeaveCount);
                Assert.Equal(1, a1.LeaveCount); Assert.Equal(0, a1.EnterCount);
                Assert.Equal(1, a2.EnterCount); Assert.Equal(0, a2.LeaveCount);
                Assert.Equal(1, a3.LeaveCount);
                Assert.Equal(1, a4.EnterCount);
                var st = Rows(System.IO.Path.Combine(dir, "silverst_s1789.tsv"));
                List<Dictionary<string, string>> Pick(int seq, string kind) => st.Where(x => D(x, "seq") == seq && x["kind"] == kind && x["region"] == target.Name).ToList();
                Assert.Single(Pick(901, "L")); Assert.Equal("0", Pick(901, "L")[0]["inScan"]);
                var e = Pick(902, "E"); Assert.Single(e);
                var tAgEnd = target.Markets[Catalog.SilverId];   // ④ で戻した後＝②の時と同じ需要・産出・値段（四半期は回していない）
                Assert.True(tAgEnd.LastDemand > 0 || tAgEnd.LastProduced > 0);
                Assert.Equal(tAgEnd.LastDemand, D(e[0], "dAg")); Assert.Equal(tAgEnd.LastProduced, D(e[0], "prodAg")); Assert.Equal(tAgEnd.Price, D(e[0], "pAg"));   // (827) 入口：計器が読んだ銀の需要・産出・値段が市場のまま
                Assert.Equal(5.0, D(e[0], "mintQtyAg")); Assert.Equal(5.0, D(e[0], "mintQtyAu"));
                Assert.Equal(1.0, D(e[0], "mintMonthsAg")); Assert.Equal(2.0, D(e[0], "mintMonthsAu"));
                var l = Pick(903, "L"); Assert.Single(l);
                Assert.Equal(0.0, D(l[0], "mintQtyAg")); Assert.Equal(0.0, D(l[0], "mintQtyAu")); Assert.Equal(0.0, D(l[0], "mintMonthsAu"));
                Assert.Single(Pick(904, "E"));
                var t1 = st.Where(x => D(x, "seq") == 904 && x["kind"] == "T1").OrderBy(x => D(x, "rank")).ToList();
                Assert.True(t1.Count >= 2);
                Assert.Equal(other.Name, t1[0]["region"]); Assert.Equal(1e9, D(t1[0], "w1"));
                for (int i = 1; i < t1.Count; i++) Assert.True(D(t1[i], "w1") <= D(t1[i - 1], "w1"));
                Assert.True(t1.Count <= 5);
            }
            finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
        }
    }
}
