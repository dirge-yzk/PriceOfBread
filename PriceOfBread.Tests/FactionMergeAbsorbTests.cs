using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1727) c216mg 大衆運動の合流のくり返しを閉じる（旗 <see cref="Coefficients.FactionMergeAbsorb"/>・形 A′）。
/// 範囲内に既にある運動（同じ組と思想・別の州・国の州の内・合流の距離の内）が残る塊は別の勢力として作らず、合流で小さい側は外す。
/// 盤面は試験の中で置く（仏 1789 を 8 か月進めた世界の POP を書き換える：全ての POP が自由主義・闘争度 0.5・意識 0・不満度 0、置いた州だけ大衆の不満度を置く）。
/// 期待値は試験が盤面から自分で数える（年表の文の〈に合流した〉を数える・結束は g＝成長率×0.5 から手で足す）。旗 0 の対照（今の形）を各試験の中に持つ。
/// 事前登録 measurements/m1727_20261209_prereg_mg.txt の [4]・突然変異の表は measurements/m1727_20261209_mut_mg.txt。</summary>
[Collection("Instruments")]
public class FactionMergeAbsorbTests
{
    private const int Lib = (int)Ideology.Liberalism;
    private const int Trad = (int)Ideology.Traditionalism;

    private static World Board(double absorb, INationAgent? agent = null)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1789), agent ?? new NullAgent());
        sim.Run(8);
        var w = sim.World; var c = w.Coef;
        c.FactionMergeAbsorb = absorb;
        c.ConsciousnessSpeed = 0;
        Assert.True(w.ParliamentEnabled, "前提：Factions.Step が走る世界");
        Assert.True(c.FactionMergeRangeKm > 0, "前提：合流が休眠していない");
        Assert.Equal(1.0, c.FactionMergeOnce);   // 旗 0 の対照は今の木の形（(1704) の控えあり）
        w.Suffrage = Suffrage.None;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
            {
                p.Militancy = 0.5; p.Consciousness = 0; p.Literacy = 0.9; p.Satisfaction = 0.5; p.LivingRef = 0.5; p.CoreEthnicShare = new Share(1);
                Array.Clear(p.IdeologyShares); p.IdeologyShares[Lib] = 1.0;
            }
        w.Factions.Clear(); w.PendingLog.Clear();
        return w;
    }

    private static List<Pop> Mass(Region r) => r.Pops.Where(p => p.Size > 1e-9 && !p.Closed && PolicyPreferences.BlocOf(p) == 2).ToList();

    private static double RegionPop(Region r) { double s = 0; foreach (var p in r.Pops) s += p.Size; return s; }

    private static bool HasCoord(Region r) { var x = Climate.CityCoord(r.Name); return !(x.Lat == 0 && x.Lon == 0); }

    private static double Km(Region a, Region b)
    {
        var x = Climate.CityCoord(a.Name); var y = Climate.CityCoord(b.Name);
        return Geo.DistanceKm(x.Lat, x.Lon, y.Lat, y.Lon);
    }

    /// <summary>州 r の大衆の組の参加の頭数を s に置く（D＝0.8×落差）。s＝0 なら不満度 0＝組は見えない。</summary>
    private static void SetCell(Region r, double s)
    {
        var ps = Mass(r);
        double n = ps.Sum(p => p.Size);
        double drop = s / (0.8 * n);
        Assert.InRange(drop, 0.0, 1.25);
        foreach (var p in ps) p.LivingRef = p.Satisfaction + drop;
    }

    /// <summary>大衆の頭数が最大の州 a と、a から 0.9×合流の距離の内にある州を大衆の頭数の順に k 個。</summary>
    private static List<Region> Near(World w, int k)
    {
        double range = w.Coef.FactionMergeRangeKm;
        var ordered = w.Regions.Where(HasCoord).OrderByDescending(r => Mass(r).Sum(p => p.Size)).ThenBy(r => r.Id).ToList();
        var a = ordered[0];
        var got = new List<Region> { a };
        foreach (var b in ordered.Skip(1))
        {
            double km = Km(a, b);
            if (km > 1.0 && km <= 0.9 * range) got.Add(b);
            if (got.Count == k + 1) return got;
        }
        Assert.Fail($"前提：合流の距離の内に {k + 1} 州が無い");
        throw new InvalidOperationException();
    }

    /// <summary>a の組が b の組より大きい（a＝0.03×a の人口・b＝0.02×b の人口）。</summary>
    private static (double Sa, double Sb) Cells(Region a, Region b)
    {
        double sa = 0.03 * RegionPop(a), sb = 0.02 * RegionPop(b);
        Assert.True(sa > 1.2 * sb, "前提：a の組が b の組より大きい");
        SetCell(a, sa); SetCell(b, sb);
        return (sa, sb);
    }

    private static FactionState? Find(World w, Region r, int ideo = Lib) => w.Factions.FirstOrDefault(f => ReferenceEquals(f.Region, r) && f.Bloc == 2 && f.Ideo == ideo);

    private static string Name(Region r, int ideo = Lib) => Factions.DisplayName(new FactionState { Region = r, Bloc = 2, Ideo = ideo });

    private static int MergeLines(World w) => w.PendingLog.Count(l => l.Contains("に合流した"));

    private static int MergeLines(World w, Region small, Region big, int ideo = Lib) => w.PendingLog.Count(l => l.Contains($"{Name(small, ideo)}が{Name(big, ideo)}に合流した"));

    /// <summary>州 r の（大衆・自由主義）の塊が勢力の足切り（0.01×州の人口）を越えて見えている（対照：吸われた塊が消えたのではなく、見えていて勢力にならない）。</summary>
    private static bool Seen(World w, Region r)
        => FactionSnapshot.ComputeClusters(w, false, null).Any(o => ReferenceEquals(o.Region, r) && o.Bloc == 2 && o.Ideo == Lib && o.Size >= 0.01 * RegionPop(r));

    [Fact]
    public void T1_吸われた塊は消えてまた現れても勢力にならず行は増えない_旗0は作り直しで増える()
    {
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            var w = Board(flag);
            var rs = Near(w, 1); var a = rs[0]; var b = rs[1];
            var (_, sb) = Cells(a, b);
            for (int k = 0; k < 3; k++) Factions.Step(w, w.Coef);
            SetCell(b, 0.0);
            Factions.Step(w, w.Coef);
            Assert.Null(Find(w, b));
            SetCell(b, sb);
            for (int k = 0; k < 2; k++) Factions.Step(w, w.Coef);
            Assert.True(Seen(w, b), "対照：b の塊は見えている");
            Assert.NotNull(Find(w, a));
            Assert.Equal(MergeLines(w), MergeLines(w, b, a));   // 合流の行は b→a だけ
            if (flag > 0)
            {
                Assert.Null(Find(w, b));                 // b の塊は a の運動の一部（勢力にならない）
                Assert.InRange(MergeLines(w), 0, 1);
            }
            else Assert.True(MergeLines(w) >= 2, $"旗 0：作り直しで行が増える（{MergeLines(w)}）");
        }
    }

    [Fact]
    public void T2_範囲内の3つの塊は1つの運動になり_組ごとの行は1回まで()
    {
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            var w = Board(flag);
            var rs = Near(w, 2); var a = rs[0];
            SetCell(a, 0.03 * RegionPop(a));
            SetCell(rs[1], 0.02 * RegionPop(rs[1]));
            SetCell(rs[2], 0.015 * RegionPop(rs[2]));
            Assert.True(0.03 * RegionPop(a) > 0.02 * RegionPop(rs[1]) && 0.02 * RegionPop(rs[1]) > 0.015 * RegionPop(rs[2]), "前提：a の組が最も大きい（a が先に勢力になる）");
            for (int k = 0; k < 6; k++) Factions.Step(w, w.Coef);
            Assert.True(rs.All(r => Seen(w, r)), "対照：3 つの塊は見えている");
            int alive = rs.Count(r => Find(w, r) is not null);
            if (flag > 0)
            {
                Assert.Equal(1, alive);
                foreach (var r in rs) foreach (var s in rs) Assert.InRange(MergeLines(w, r, s), 0, 1);
            }
            else Assert.True(alive >= 2, $"旗 0：吸われた側が勢力として残る（{alive}）");
        }
    }

    [Fact]
    public void T3_吸われた塊が主より大きくなっても関係は入れ替わらない_旗0は逆向きの行()
    {
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            var w = Board(flag);
            var rs = Near(w, 1); var a = rs[0]; var b = rs[1];
            Cells(a, b);
            for (int k = 0; k < 2; k++) Factions.Step(w, w.Coef);
            double popA = RegionPop(a);
            SetCell(a, 0.012 * popA); SetCell(b, 0.024 * popA);   // b の組が a の 2 倍（どちらも州の人口の 1% 以上）
            for (int k = 0; k < 2; k++) Factions.Step(w, w.Coef);
            Assert.True(Seen(w, a) && Seen(w, b), "対照：2 つの塊は見えている");
            if (flag > 0)
            {
                Assert.Equal(0, MergeLines(w, a, b));
                Assert.NotNull(Find(w, a)); Assert.Null(Find(w, b));
            }
            else Assert.True(MergeLines(w, a, b) >= 1, "旗 0：大小が入れ替わると逆向きの行が出る");
        }
    }

    [Fact]
    public void T4_継ぎ足しは関係ごとに1回_その後の主は自分の育ちだけ()
    {
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            var w = Board(flag); var c = w.Coef;
            var rs = Near(w, 1); var a = rs[0]; var b = rs[1];
            Cells(a, b);
            var big = new FactionState { Region = a, Bloc = 2, Ideo = Lib, Cohesion = 0.6 };
            var small = new FactionState { Region = b, Bloc = 2, Ideo = Lib, Cohesion = 0.5 };
            w.Factions.Add(big); w.Factions.Add(small);
            double g = c.FactionCohesionGrowth * 0.5;   // 意識 0
            double gain = c.FactionMergeCohesionGain.Value;
            Factions.Step(w, c);
            double bigGrown = 0.6 + g * (1.0 - 0.6), smallGrown = 0.5 + g * (1.0 - 0.5);
            Assert.Equal(Math.Min(1.0, bigGrown + gain * smallGrown), big.Cohesion, 12);   // 継ぎ足しは 1 回目（両方の旗）
            Assert.Equal(1, MergeLines(w, b, a));
            bool added = false;
            for (int k = 0; k < 3; k++)
            {
                double before = big.Cohesion;
                Factions.Step(w, c);
                Assert.Same(big, Find(w, a));
                double grown = before + g * (1.0 - before);
                if (Math.Abs(big.Cohesion - grown) > 1e-12) added = true;
            }
            if (flag > 0) { Assert.False(added, "旗 1：2 四半期目からの継ぎ足しは無い"); Assert.Null(Find(w, b)); }
            else Assert.True(added, "旗 0：吸われた側が毎四半期育った分を移す");
        }
    }

    [Fact]
    public void T5_関係の無い2つの合流はどちらも1行ずつ書く()
    {
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            var w = Board(flag);
            var rs = Near(w, 1); var a = rs[0]; var b = rs[1];
            foreach (int ideo in new[] { Lib, Trad })
            {
                w.Factions.Add(new FactionState { Region = a, Bloc = 2, Ideo = ideo, Size = 1000, FightHeads = 1000, AvgMilitancy = 0.5, Cohesion = 0.6 });
                w.Factions.Add(new FactionState { Region = b, Bloc = 2, Ideo = ideo, Size = 10, FightHeads = 10, AvgMilitancy = 0.5, Cohesion = 0.5 });
            }
            Factions.Step(w, w.Coef);
            Assert.Equal(1, MergeLines(w, b, a, Lib));
            Assert.Equal(1, MergeLines(w, b, a, Trad));
            Assert.Equal(2, MergeLines(w));
        }
    }

    [Fact]
    public void T6_蜂起で結束0にされた運動も吸われたら行を書く_旗0は書かない()
    {
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            var w = Board(flag);
            var rs = Near(w, 1); var a = rs[0]; var b = rs[1];
            Cells(a, b);   // 主 a も見えている運動（(1727) 形の変え直し：見えない運動は大きい側にならない）・b の使い切った運動が観測で育つ
            var big = new FactionState { Region = a, Bloc = 2, Ideo = Lib, Size = 1e9, FightHeads = 1e9, AvgMilitancy = 0.5, Cohesion = 0.6 };
            var spent = new FactionState { Region = b, Bloc = 2, Ideo = Lib, Size = 10, FightHeads = 10, AvgMilitancy = 0.5, Cohesion = 0.0 };   // 蜂起の使い切り（Politics.SpendRevolt）と同じ 0
            w.Factions.Add(big); w.Factions.Add(spent);
            Factions.Step(w, w.Coef);
            Assert.Equal(flag > 0 ? 1 : 0, MergeLines(w, b, a));
        }
    }

    [Fact]
    public void T7_プレイヤーとAIの国で同じ式_人口とお金は動かない()
    {
        string Run(bool player)
        {
            var w = Board(1.0);
            if (w.SelfPower is { } sp) sp.IsPlayer = player;
            var rs = Near(w, 2);
            SetCell(rs[0], 0.03 * RegionPop(rs[0])); SetCell(rs[1], 0.02 * RegionPop(rs[1])); SetCell(rs[2], 0.015 * RegionPop(rs[2]));
            w.Factions.Add(new FactionState { Region = rs[2], Bloc = 2, Ideo = Lib, Cohesion = 0.4 });
            double pop0 = w.Regions.Sum(r => RegionPop(r)); var money0 = w.TotalMoney; var tre0 = w.Treasury;
            for (int k = 0; k < 3; k++) Factions.Step(w, w.Coef);
            Assert.Equal(BitConverter.DoubleToInt64Bits(pop0), BitConverter.DoubleToInt64Bits(w.Regions.Sum(r => RegionPop(r))));
            Assert.Equal(money0, w.TotalMoney); Assert.Equal(tre0, w.Treasury);
            Assert.True(w.Factions.Count >= 1, "対照：勢力がある");
            return string.Join("|", w.Factions.Select(f => $"{f.Region.Name},{f.Bloc},{f.Ideo},{BitConverter.DoubleToInt64Bits(f.Cohesion):X},{BitConverter.DoubleToInt64Bits(f.Size):X}"))
                + "#" + string.Join("|", w.PendingLog.Where(l => l.Contains("合流")));
        }
        Assert.Equal(Run(false), Run(true));
    }

    [Fact]
    public void T9_範囲の外と思想の違う塊は勢力になる()
    {
        foreach (var kind in new[] { "距離", "思想" })
        {
            var w = Board(1.0);
            var rs = Near(w, 1); var a = rs[0]; var b = rs[1];
            if (kind == "距離") w.Coef.FactionMergeRangeKm = 0.5 * Km(a, b);
            int ideo = kind == "思想" ? Trad : Lib;
            w.Factions.Add(new FactionState { Region = a, Bloc = 2, Ideo = Lib, Size = 1e9, FightHeads = 1e9, AvgMilitancy = 0.5, Cohesion = 0.6 });
            foreach (var p in Mass(b)) { Array.Clear(p.IdeologyShares); p.IdeologyShares[ideo] = 1.0; }
            SetCell(a, 0.03 * RegionPop(a));   // 主 a は見えている運動（見えない運動はそもそも束ねない＝距離と思想の判定を確かめるため）
            SetCell(b, 0.02 * RegionPop(b));
            Factions.Step(w, w.Coef);
            Assert.NotNull(Find(w, b, ideo));   // 主の運動は範囲の外か思想が違う＝b の塊は自分の勢力になる
            Assert.Equal(0, MergeLines(w));
        }
    }

    [Fact]
    public void T10_主の塊が見えなくなると近くの塊が1四半期で勢力になり_主を1回だけ吸う_旗0は古い大きさの主が吸い続ける()
    {
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            var w = Board(flag);
            var rs = Near(w, 1); var a = rs[0]; var b = rs[1];
            Cells(a, b);
            var head = new FactionState { Region = a, Bloc = 2, Ideo = Lib, Cohesion = 0.6 };
            w.Factions.Add(head);
            Factions.Step(w, w.Coef);   // a が主（b の塊は旗 1 で主の一部・旗 0 で吸われる勢力）
            double staleA = head.Size;
            Assert.True(staleA > 0.02 * RegionPop(b), "前提：主の古い大きさは b の塊より大きい");
            w.PendingLog.Clear();
            SetCell(a, 0.0);   // 主の州の塊が足切りの下へ（主は見えない運動として結束が減る）
            Factions.Step(w, w.Coef);
            Assert.False(Seen(w, a), "対照：a の塊は見えない");
            Assert.True(Seen(w, b), "対照：b の塊は見えている");
            if (flag > 0)
            {
                var fb = Find(w, b);
                Assert.NotNull(fb);                      // 1 四半期の内に b が勢力になる
                Assert.Null(Find(w, a));                 // 見えない主は見えた b に 1 回吸われる
                Assert.Equal(1, MergeLines(w, a, b));
                double g = w.Coef.FactionCohesionGrowth * 0.5;
                double h1 = 0.6 + g * (1.0 - 0.6);       // 1 四半期目に主が育った結束
                Assert.Equal(g + w.Coef.FactionMergeCohesionGain.Value * (h1 * (1.0 - w.Coef.FactionCohesionDecay)), fb!.Cohesion, 12);   // 継ぎ足しは主の減った結束の gain 倍を 1 回
                for (int k = 0; k < 4; k++) Factions.Step(w, w.Coef);
                Assert.Equal(1, MergeLines(w));          // その後は行が出ない（古い大きさの主が吸い返さない）
                Assert.Same(fb, Find(w, b));
            }
            else
            {
                Assert.Same(head, Find(w, a));           // 旗 0：古い大きさの見えない主が残り
                Assert.Equal(0, MergeLines(w, a, b));    // b は主を吸わない
            }
        }
    }

    [Fact]
    public void T8_計器は吸われた塊と同じ組のくり返しを数える()
    {
        foreach (double flag in new[] { 1.0, 0.0 })
        {
            var w = Board(flag);
            var rs = Near(w, 1); var a = rs[0]; var b = rs[1];
            Cells(a, b);
            if (flag == 0) w.Coef.FactionMergeOnce = 0;   // 旗 0 の対照は毎四半期の行（同じ組のくり返しを数える側）
            var led = new Instruments.Facfloor2PairLedger();
            int repeat = 0;
            for (int k = 0; k < 4; k++)
            {
                Factions.Step(w, w.Coef);
                repeat += Instruments.Facfloor2PairCount(w, led).Repeat;
                w.PendingLog.Clear();   // 日の末に流される（計器はその四半期の行だけを読む）
            }
            var x = Instruments.Facfloor2Count(w);
            var last = Instruments.Facfloor2PairCount(w, led);
            if (flag > 0)
            {
                Assert.Equal(1, x.FacAbsorbed);                     // b の塊は見えていて勢力が無く、範囲内に a の運動がある
                Assert.Equal((0, 0, 0, 0), (repeat, last.Pairs, last.Pairs2, last.PairMax));   // 同じ四半期に生まれた b は勢力にならない＝行 0
            }
            else
            {
                Assert.Equal(0, x.FacAbsorbed);                     // 旗 0：見えた塊は全て勢力
                Assert.Equal((3, 1, 1, 4), (repeat, last.Pairs, last.Pairs2, last.PairMax));   // b→a を 4 四半期＝くり返し 3・組 1・最大 4
            }
        }
    }
}
