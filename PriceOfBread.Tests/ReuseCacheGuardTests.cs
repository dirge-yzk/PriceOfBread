using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1575) c178hs 順の変わる高速化の束の使い回しの番人（事前登録 measurements/m1575_20261203_prereg_hs.txt §4 の T1〜T6）。
/// 盤面は試験の中で置く。使い回した値＝直に求めた値（同じ段・歩・列の中で状態が動かない盤面）／段・歩・列をまたいで状態を動かすと作り直す。
/// 期待は使い回しの器を通らない呼び（器の外の呼び・試験の中で自分で足した値）から作る。突然変異 μ1〜μ5 の赤は measurements/m1575_20261203/mutation.txt。</summary>
public class ReuseCacheGuardTests
{
    private static MultiNationSim GbFr() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };

    /// <summary>T1（μ1）：Projection は外交の歩の中だけ国の組ごとに 1 回求めて使い回す。歩をまたいで艦を動かすと、次の歩は新しい盤面の値。</summary>
    [Fact]
    public void T1_Projectionは歩の中で使い回し歩をまたぐと作り直す()
    {
        var sim = GbFr();
        var dip = sim.Diplomacy;
        var c = sim.Nations[0].World.Coef;
        var gb = sim.Nations[0].World.SelfPower!; var fr = sim.Nations[1].World.SelfPower!;
        Assert.True(dip.IsSeaCrossing(gb, fr), "前提が崩れた：英→仏が海越えでない（艦が投射に効かない）");
        foreach (var p in new[] { gb, fr }) { p.FleetGauge = 10; p.Military = 10; p.NavalShare = new Share(0.5); }   // 盤面：両国に同じ艦（制海は半々）
        double d0 = dip.Projection(gb, fr, c);   // 歩の外＝毎回求める
        using (new Diplomacy.ProjectionStep(dip))
        {
            Assert.Equal(d0, dip.Projection(gb, fr, c));   // 使い回しの 1 回目＝直の値
            gb.FleetGauge = 1000; gb.Military = 1000; fr.FleetGauge = 0.1; fr.Military = 0.1;   // 歩の中で艦が動く（英の制海がほぼ 1 へ）
            Assert.Equal(d0, dip.Projection(gb, fr, c));   // 歩の中は作り直さない（設計どおり）
        }
        double d1 = dip.Projection(gb, fr, c);   // 歩の外＝新しい盤面の直の値
        Assert.NotEqual(d0, d1);   // 前提：艦の変化が投射を動かす
        using (new Diplomacy.ProjectionStep(dip))
            Assert.Equal(d1, dip.Projection(gb, fr, c));   // 次の歩の頭で作り直す
    }

    /// <summary>T2（μ5）：Government の Move の列が共有する PolicyPreferences の表は、列の器（PrefShare）ごとに 1 回作る。新しい器（次の Step）は新しい盤面の表。</summary>
    [Fact]
    public void T2_政策の好みの表は列の中で使い回し次の列で作り直す()
    {
        var sim = GbFr();
        var w = sim.Nations[1].World;
        var share = new Government.PrefShare();
        var p1 = Government.PrefFor(w, share);
        var direct0 = PolicyPreferences.Build(w);
        Assert.Equal(direct0.Wealth, p1.Wealth);
        foreach (var p in w.AllPops()) if (!p.IsSoldier) p.IsModernElite = !p.IsModernElite;   // 盤面を動かす（組の財産の割合が入れ替わる）
        var direct1 = PolicyPreferences.Build(w);
        Assert.NotEqual(direct0.Wealth, direct1.Wealth);   // 前提：盤面の変化が表を動かす
        Assert.Equal(p1.Wealth, Government.PrefFor(w, share).Wealth);   // 同じ列の中は作り直さない（設計どおり）
        var p2 = Government.PrefFor(w, new Government.PrefShare());   // 次の Step の新しい器
        Assert.Equal(direct1.Wealth, p2.Wealth);
        Assert.Equal(direct1.StateRevenue, p2.StateRevenue);
    }

    private static List<Pop> DirectInvestors(World w)
    {
        var l = new List<Pop>();
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (!p.IsSoldier && p.IsModernElite) l.Add(p);
        return l;
    }

    /// <summary>T3（μ2）：資本市場の段の頭で作る投資家の一覧＝直の一覧。段の中で投資家が増えても一覧は動かず、次の段の頭で作り直す（受け取りが新しい投資家に届く）。</summary>
    [Fact]
    public void T3_投資家の一覧は段の頭で作り次の段で作り直す()
    {
        var sim = GbFr();
        var gb = sim.Nations[0].World; var fr = sim.Nations[1].World;
        var newcomer = fr.AllPops().First(p => !p.IsSoldier && !p.IsModernElite && p.Size > 0 && p.Savings.Value > 1);
        using (new CapitalMarket.InvestorStage([gb, fr]))
        {
            var direct = DirectInvestors(fr);
            Assert.True(direct.Count >= 1, "前提が崩れた：仏に投資家がいない");
            Assert.Equal(direct, CapitalMarket.Investors(fr));
            double sav = 0; foreach (var p in direct) sav += Math.Max(0, p.Savings.Value);
            Assert.Equal(sav, CapitalMarket.InvestorSavings(fr));   // 同じ順に足す＝同じビット
            newcomer.IsModernElite = true;   // 段の中で投資家が増える
            Assert.DoesNotContain(newcomer, CapitalMarket.Investors(fr));   // 段の中は作り直さない（設計どおり）
            double s0 = newcomer.Savings.Value;
            CapitalMarket.GiveGold(fr, 1000);
            Assert.Equal(s0, newcomer.Savings.Value);
        }
        using (new CapitalMarket.InvestorStage([gb, fr]))
        {
            Assert.Contains(newcomer, CapitalMarket.Investors(fr));   // 次の段の頭で作り直す
            Assert.Equal(DirectInvestors(fr), CapitalMarket.Investors(fr));
            double s1 = newcomer.Savings.Value;
            CapitalMarket.GiveGold(fr, 1000);
            Assert.True(newcomer.Savings.Value > s1, "次の段の受け取りが新しい投資家に届かない");
        }
        Assert.Equal(DirectInvestors(fr), CapitalMarket.Investors(fr));   // 段の外＝毎回数える
    }

    /// <summary>T4：EstablishmentOf が 1 回数える州ごとの兵役の母数＝州ごとに直に数えた値・正の物の和＝natManpower。盤面を動かして呼び直すと新しい値。</summary>
    [Fact]
    public void T4_州ごとの兵役の母数は一回数えた値が直の値と同じ()
    {
        var sim = GbFr();
        var w = sim.Nations[1].World; var c = w.Coef;
        void Check()
        {
            var arr = new double[w.Regions.Count];
            Military.EstablishmentOf(w, c, out double nat, arr);
            double sum = 0; int pos = 0;
            for (int i = 0; i < w.Regions.Count; i++)
            {
                double m = Military.RegionManpower(w.Regions[i], c);
                Assert.Equal(m, arr[i]);
                if (m > 0) { sum += m; pos++; }
            }
            Assert.True(pos >= 2, "前提が崩れた：兵役の母数のある州が 2 つ未満");
            Assert.Equal(sum, nat);
        }
        Check();
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.IsSoldier) p.Size *= 3;   // 兵が動く
        Check();
    }

    private static double[] ExpectedBasinKm(double lat1, double lon1, double lat2, double lon2, bool suez, bool panama)
    {
        var names = SeaGraph.RoutePath(lat1, lon1, lat2, lon2, suez, panama);
        var idx = new int[names.Count];
        for (int i = 0; i < names.Count; i++)
        {
            int k = Array.FindIndex(SeaGraph.Nodes, n => n.Name == names[i]);
            Assert.True(k >= 0 && Array.FindLastIndex(SeaGraph.Nodes, n => n.Name == names[i]) == k, $"海の節の名 {names[i]} が一意でない");
            idx[i] = k;
        }
        var by = new double[Basins.Count];
        for (int i = idx.Length - 1; i >= 1; i--)   // 行き先から出発点へ（RouteBasinKm と同じ足す順）
        {
            var cur = SeaGraph.Nodes[idx[i]]; var pu = SeaGraph.Nodes[idx[i - 1]];
            double km = Geo.DistanceKm(cur.Lat, cur.Lon, pu.Lat, pu.Lon);
            if (cur.Basin == pu.Basin) by[(int)cur.Basin] += km;
            else { by[(int)cur.Basin] += km / 2; by[(int)pu.Basin] += km / 2; }
        }
        return by;
    }

    /// <summary>T5（μ3）：RouteBasinKm（出発点の木から引く）＝RoutePath の道を試験の中で足した km。スエズを開くと開いた側の道（木は運河の組ごと）。</summary>
    [Fact]
    public void T5_海盆の距離は出発点の木から引き運河の組で別の木()
    {
        const double lat1 = 51.5, lon1 = -0.1, lat2 = 19.0, lon2 = 72.8;   // ロンドン→ボンベイ
        int s = SeaGraph.NearestSeaNode(lat1, lon1), t = SeaGraph.NearestSeaNode(lat2, lon2);
        var closedExp = ExpectedBasinKm(lat1, lon1, lat2, lon2, false, false);
        var openExp = ExpectedBasinKm(lat1, lon1, lat2, lon2, true, false);
        Assert.NotEqual(closedExp, openExp);   // 前提：スエズが道を変える
        Assert.Equal(closedExp, SeaGraph.RouteBasinKm(s, t, false, false));
        Assert.Equal(openExp, SeaGraph.RouteBasinKm(s, t, true, false));
        // 同じ出発点の別の行き先も同じ木から（行き先ごとに回さない）
        const double lat3 = 1.3, lon3 = 103.8;   // シンガポール
        int t3 = SeaGraph.NearestSeaNode(lat3, lon3);
        Assert.Equal(ExpectedBasinKm(lat1, lon1, lat3, lon3, true, false), SeaGraph.RouteBasinKm(s, t3, true, false));
        Assert.Equal(ExpectedBasinKm(lat1, lon1, lat3, lon3, false, false), SeaGraph.RouteBasinKm(s, t3, false, false));
    }

    /// <summary>T6（μ4）：国ごとの州の距離の表＝Geo.DistanceKm の直の値。州の並びが変わると作り直す。</summary>
    [Fact]
    public void T6_州の距離の表は直の値と同じで州の並びが変われば作り直す()
    {
        var sim = GbFr();
        var w = sim.Nations[1].World;
        void Check(List<Region> active)
        {
            int k = active.Count;
            var lat = new double[k]; var lon = new double[k];
            for (int i = 0; i < k; i++) (lat[i], lon[i]) = Places.Coord(active[i].Name);
            var t = Territory.KmTableFor(w, active);
            int differ = 0;
            for (int s = 0; s < k; s++)
                for (int d = 0; d < k; d++)
                {
                    if (s == d) continue;
                    double exp = Geo.DistanceKm(lat[s], lon[s], lat[d], lon[d]);
                    Assert.Equal(exp, Territory.PairKm(t, s, d, lat, lon));
                    Assert.Equal(exp, Territory.PairKm(t, s, d, lat, lon));   // 2 回目は表から
                    if (exp > 1) differ++;
                }
            Assert.True(differ >= 2, "前提が崩れた：距離が 0 でない州の組が 2 未満");
        }
        var a = new List<Region>(w.Regions);
        Assert.True(a.Count >= 3, "前提が崩れた：州が 3 未満");
        Check(a);
        var b = new List<Region>(w.Regions); b.Reverse();   // 州の並びが変わる
        Check(b);
        var c3 = new List<Region>(w.Regions); c3.RemoveAt(0);   // 州が 1 つ減る
        Check(c3);
    }

    /// <summary>T7（μ6）：宗主の表（S05-074）は従属の付け外しで作り直す。付け替えでは従属の件数が変わらない＝件数の見張りでは拾えず、付け替えの時の作り直しだけが頼り。
    /// 期待はリンクの素の有無（<see cref="Diplomacy.IsDependentOf"/>）。</summary>
    [Fact]
    public void T7_宗主の表は付け替えで作り直す()
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(new[] { "フランス", "イギリス", "スペイン" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var d = sim.Diplomacy;
        foreach (var p in d.Powers.ToList()) foreach (var q in d.Powers.ToList()) if (p != q) d.RemoveDependency(p, q);   // 白紙の盤面
        var fr = sim.Nations[0].World.SelfPower!; var gb = sim.Nations[1].World.SelfPower!; var es = sim.Nations[2].World.SelfPower!;
        d.SetDependency(fr, es);
        Assert.True(d.IsDependentOf(fr, es));
        Assert.Same(fr, d.Suzerain(es));   // 表を作る
        d.SetDependency(gb, es);   // 付け替え（従属の件数は 1 のまま）
        Assert.True(d.IsDependentOf(gb, es), "前提が崩れた：付け替えのリンクが無い");
        Assert.False(d.IsDependentOf(fr, es), "前提が崩れた：前の宗主のリンクが残った");
        Assert.Same(gb, d.Suzerain(es));
        Assert.Null(d.Suzerain(fr));
        d.RemoveDependency(gb, es);
        Assert.Null(d.Suzerain(es));
    }

    private static readonly string[] ProjectionReaders = ["Projection", "FrontPush", "WarScale", "WarGateOpen", "ThreatReach", "ThreatTension", "ColonizeForce", "ColonizeWillCost", "InterventionWillCost", "WarOutlook", "CanOfferPeace", "Engagement"];

    private static string InstrumentsDir([System.Runtime.CompilerServices.CallerFilePath] string self = "")
        => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(self))!, "PriceOfBread.SimCore", "Instruments");

    /// <summary>T8（μ7・μ8）：計器が Projection を引いても歩の表を埋めない（計器の開閉で世界が変わらない）。
    /// (a) 器：計器の器の中の呼びは表を埋めず、後のエンジンの呼びは後の盤面の直の値。(b) 計器のファイルで Projection を読む関数（Diplomacy の読み手の名）は全て器を開く。</summary>
    [Fact]
    public void T8_計器の呼びは歩の表を埋めない()
    {
        var sim = GbFr();
        var dip = sim.Diplomacy;
        var c = sim.Nations[0].World.Coef;
        var gb = sim.Nations[0].World.SelfPower!; var fr = sim.Nations[1].World.SelfPower!;
        foreach (var p in new[] { gb, fr }) { p.FleetGauge = 10; p.Military = 10; p.NavalShare = new Share(0.5); }
        double d0 = dip.Projection(gb, fr, c);
        double engine;
        using (new Diplomacy.ProjectionStep(dip))
        {
            using (new Diplomacy.ProjectionBypass(dip)) Assert.Equal(d0, dip.Projection(gb, fr, c));   // 計器の呼び（歩の頭の盤面）
            gb.FleetGauge = 1000; gb.Military = 1000; fr.FleetGauge = 0.1; fr.Military = 0.1;   // 計器の後に歩の中で艦が動く
            engine = dip.Projection(gb, fr, c);   // エンジンの最初の呼び
        }
        double d1 = dip.Projection(gb, fr, c);   // 歩の外＝今の盤面の直の値
        Assert.NotEqual(d0, d1);   // 前提：艦の変化が投射を動かす
        Assert.Equal(d1, engine);

        var names = string.Join("|", ProjectionReaders);
        var call = new System.Text.RegularExpressions.Regex(@"\.(" + names + @")\(");
        var head = new System.Text.RegularExpressions.Regex(@"^    (internal |private |public )?static [^=;]*\(");
        int seen = 0;
        var missing = new List<string>();
        foreach (var f in Directory.GetFiles(InstrumentsDir(), "*.cs"))
        {
            var lines = File.ReadAllLines(f);
            int start = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (head.IsMatch(lines[i])) start = i;
                if (!call.IsMatch(lines[i]) || start < 0) continue;
                seen++;
                bool opened = false;
                for (int k = start; k <= i; k++) if (lines[k].Contains("new Diplomacy.ProjectionBypass(")) { opened = true; break; }
                if (!opened) missing.Add(Path.GetFileName(f) + ":" + (i + 1));
            }
        }
        Assert.True(seen >= 5, $"前提が崩れた：計器の中の Projection の読み手の呼びが {seen} 本（5 本以上のはず）");
        Assert.True(missing.Count == 0, "計器の器を開かずに Projection を読む行：" + string.Join(", ", missing));
    }

    /// <summary>T9（μ9）：州の人口の和の表（S05-070）は外交の歩の中だけ。歩の後に人口が動けば、歩の外の読みは今の盤面の和。期待は試験が自分で足した和。</summary>
    [Fact]
    public void T9_州の人口の和の表は歩の外では毎回数える()
    {
        var sim = GbFr();
        var dip = sim.Diplomacy;
        var w = sim.Nations[1].World;
        double[] Direct()
        {
            var a = new double[w.Regions.Count];
            for (int i = 0; i < a.Length; i++) foreach (var p in w.Regions[i].Pops) a[i] += p.Size;
            return a;
        }
        Assert.Equal(Direct(), dip.RegionPopsThisStep(w));
        dip.Step(sim.Coef, month: 61);   // 歩（主流の札が表を埋める）
        var before = Direct();
        foreach (var r in w.Regions) foreach (var p in r.Pops) p.Size *= 2;   // 歩の外で人口が動く
        var after = Direct();
        Assert.NotEqual(before, after);   // 前提
        Assert.Equal(after, dip.RegionPopsThisStep(w));
    }

    /// <summary>T10（μ11）：PaySales の売り手の候補（S11-051・州の欄）は、財の番号が同じ生産者を Producers の並びで返す。生産者が増えれば作り直す。期待は試験が自分で選んだ一覧。</summary>
    [Fact]
    public void T10_売り手の候補は直の選びと同じで生産者が増えれば作り直す()
    {
        var sim = GbFr();
        var w = sim.Nations[0].World;
        var rr = w.Regions.First(r => r.Producers.Count >= 2);
        int g = rr.Producers[0].GoodId;
        List<Producer> Direct() => rr.Producers.Where(pr => pr.GoodId == g).ToList();
        Assert.Equal(Direct(), InternationalMarket.SellerCandidates(rr, g, w));
        var extra = new Producer { GoodId = g, Productivity = 0.85, Output = 1, MarginalCost = 1.0 };
        rr.Producers.Add(extra);   // 同じ四半期の中で生産者が増える
        var after = Direct();
        Assert.Contains(extra, after);   // 前提
        Assert.Equal(after, InternationalMarket.SellerCandidates(rr, g, w));
    }
}
