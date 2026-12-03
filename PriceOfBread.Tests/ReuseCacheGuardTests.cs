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
}
