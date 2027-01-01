using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1902) c265pr 州の値段の往復の直し（推奨 2）の単体の機構の試験（事前登録 measurements/m1902_20261215_prereg_pr.txt の新1・追記 1 で推奨 3 を外した）。
/// 推奨 2：値の式（MarketFlow.StepDay）の供給の〈流れ〉は産出だけ＝届いた輸入（LastImport）は Stock に入っている分として備蓄の側で 1 度だけ読む。
/// 盤面は試験の中で置く（英の 1 州・役務でない最初の財・他の財は死んだ財）。
/// 突然変異（measurements/m1902_20261215_mut/）：M1 流れに輸入を戻す→新1 赤。</summary>
public class PriceRoundTripTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _out;
    public PriceRoundTripTests(Xunit.Abstractions.ITestOutputHelper output) { _out = output; }

    private static (Simulation sim, Good g, Market m) Make(double p, double i, double s, double d, double mult)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var r = sim.World.Region;
        var g = r.Goods.First(x => x.Tier != GoodTier.Service && x.RefPrice > 0);
        foreach (var x in r.Goods) { var m0 = r.Markets[x.Id]; m0.LastDemand = 0; m0.LastProduced = 0; }   // 他の財は死んだ財
        var m = r.Markets[g.Id];
        m.LastProduced = p; m.LastImport = i; m.Stock = s; m.LastDemand = d; m.LastExport = 0;
        m.Price = mult == 1.0 ? g.RefPrice * r.PriceLevel : mult * g.RefPrice * r.PriceLevel;
        return (sim, g, m);
    }

    private static long Bits(double x) => System.BitConverter.DoubleToInt64Bits(x);

    /// <summary>新1：在庫に入った輸入 q（50）を LastImport に持つ盤面と持たない盤面で、次の値の月の値がビットで同じ（産出 0・在庫 50・需要 20・値は参照の 4 倍）。
    /// 旧の規則（流れ＝産出＋輸入）では供給が 50 と 20 に割れて値が違う。</summary>
    [Fact]
    public void 新1_在庫に入った輸入は流れで2度読まない()
    {
        var (a, _, ma) = Make(p: 0, i: 50, s: 50, d: 20, mult: 4);
        var (b, _, mb) = Make(p: 0, i: 0, s: 50, d: 20, mult: 4);
        Assert.Equal(Bits(ma.Price), Bits(mb.Price));   // 前提：同じ値から
        MarketFlow.StepGoods(a.World.Region, a.World.Coef, 30);
        MarketFlow.StepGoods(b.World.Region, b.World.Coef, 30);
        Assert.True(double.IsFinite(ma.Price) && ma.Price > 0, $"値 {ma.Price:R}");
        Assert.Equal(Bits(mb.Price), Bits(ma.Price));
    }

    /// <summary>(1907) c266tq・(1911) 名と注を絞った＝往復そのものの試験ではなく、在庫を毎月 200 に固定した盤面で新 1 を 24 か月くり返す（在庫が輸入と消費で動く往復は 新6）。偶数の月に輸入 200（需要 80 を超える）・奇数の月は 0 の盤面を 24 か月回し、値の向きが変わった回数の上限を手で書く。
    /// 在庫は毎月 200 に置く（届いた輸入は在庫に入っている）＝供給は毎月 min(在庫 200，需要 80)＝80 で、輸入を流れで読まなければ入力は毎月同じ＝値は 1 次元の写像の単調な収束＝向きの変わる回数は 4 以下（紙の式・突然変異の前の実測から合わせない）。
    /// 旧の規則（流れ＝産出＋輸入）では偶数の月の供給が 200・奇数の月が 80 に割れ、値の向きが毎月変わる（約 22 回）。突然変異 M1（measurements/m1907_20261215_mut_tq.txt）で赤。</summary>
    [Fact]
    public void 新5_在庫を固定した盤面で届いた輸入を流れで読まない()
    {
        var (sim, _, m) = Make(p: 0, i: 0, s: 200, d: 80, mult: 1.5);
        double prev = m.Price, prevDiff = 0;
        int flips = 0, moves = 0;
        for (int month = 0; month < 24; month++)
        {
            m.LastImport = month % 2 == 0 ? 200 : 0;
            m.Stock = 200; m.LastDemand = 80; m.LastProduced = 0; m.LastExport = 0;
            MarketFlow.StepGoods(sim.World.Region, sim.World.Coef, 30);
            Assert.True(double.IsFinite(m.Price) && m.Price > 0, $"値 {m.Price:R}（{month} か月目）");
            double diff = m.Price - prev;
            if (System.Math.Abs(diff) > 1e-12 * prev)
            {
                moves++;
                if (prevDiff != 0 && System.Math.Sign(diff) != System.Math.Sign(prevDiff)) flips++;
                prevDiff = diff;
            }
            prev = m.Price;
        }
        Assert.True(moves >= 2, $"前提：値が動く盤面（動いた月 {moves}）");
        Assert.True(flips <= 4, $"値の向きが往復している（向きの変わった回数 {flips}）＝届いた輸入を流れで読んでいる");
    }

    /// <summary>(1911) c267tq 新6（在庫が需要と目標を下回らない盤面）往復そのもの：在庫が輸入と消費で動く盤面（在庫＝前の月の在庫−前の月の消費＋その月に届いた輸入・開始 0・消費＝min(在庫, 需要 80)・偶数の月に輸入 200・奇数の月は 0・産出 0）を 24 か月。
    /// 紙の式：輸入後の在庫は 200・120・240・160・280…で常に 80 以上＝供給 min(在庫, 需要)＝80＝流れの項は 0・在庫の差 1−√(在庫÷目標 80) は常に負＝値は一方へ動く（参照への戻りで向きが 1 回変わる余地）＝向きの変わる回数の上限は 2。
    /// 旧の規則（流れ＝産出＋輸入）では偶数の月の供給が 200・奇数の月が 80 に割れて向きが毎月変わる。</summary>
    [Fact]
    public void 新6_在庫が輸入と消費で動く盤面で値の向きは往復しない()
    {
        var (sim, _, m) = Make(p: 0, i: 0, s: 0, d: 80, mult: 1.5);
        double prev = m.Price, prevDiff = 0, stock = 0;
        int flips = 0, moves = 0;
        for (int month = 0; month < 24; month++)
        {
            double import = month % 2 == 0 ? 200 : 0;
            stock += import;
            m.LastImport = import; m.Stock = stock; m.LastDemand = 80; m.LastProduced = 0; m.LastExport = 0;
            MarketFlow.StepGoods(sim.World.Region, sim.World.Coef, 30);
            stock -= System.Math.Min(stock, 80);   // 消費
            Assert.True(double.IsFinite(m.Price) && m.Price > 0, $"値 {m.Price:R}（{month} か月目）");
            double diff = m.Price - prev;
            if (System.Math.Abs(diff) > 1e-12 * prev)
            {
                moves++;
                if (prevDiff != 0 && System.Math.Sign(diff) != System.Math.Sign(prevDiff)) flips++;
                prevDiff = diff;
            }
            prev = m.Price;
        }
        Assert.True(moves >= 2, $"前提：値が動く盤面（動いた月 {moves}）");
        Assert.True(flips <= 2, $"値の向きが往復している（向きの変わった回数 {flips}）＝届いた輸入を流れで読んでいる");
    }

    /// <summary>(1914) c268tq 新7：在庫が需要を割る月のある往復（偶数の月に輸入 120・奇数の月は 0・毎月の需要 80・産出 0・消費＝min(在庫, 80)）を 24 か月。
    /// 紙の式：輸入後の在庫は 120・40・120・40…（奇数の月は 40＜需要 80）＝供給 min(在庫, 需要) は 80 と 40 に割れ、在庫の差 1−√(在庫÷80) の符号は毎月変わる（正負の交代 23 回）。
    /// したがって (a) 流れが輸入を読まないなら、値の道は LastImport を 0 に置いた同じ盤面の道とビットで同じ（輸入は在庫の側で 1 度だけ読む）。
    /// (b) 値の向きの変わる回数は、在庫の差の符号の変わる回数（試験の中の手の式）を超えない＝在庫の差以外が向きを変えていない。
    /// 〈記録〉(1929)：24 か月の盤面では向きの変わる回数は最大 22 で、上の 23 を超えられない＝(b) は何をしても通る（突然変異では赤にならない）。働きを見張るのは (a) のビット一致で、(b) は向きの回数を出力に残す記録。
    /// 向きの変わった実際の回数は出力に残す（在庫が需要を割る盤面では在庫の差そのものが毎月符号を変える＝往復は残りうる・上限は合わせない・2 の 66〔在庫の目標〕の材料）。</summary>
    [Fact]
    public void 新7_在庫が需要を割る月のある往復で輸入は流れで読まれず向きは在庫の差の符号を超えて変わらない()
    {
        double[] Run(bool withImportFlag, out int flips, out int gapSignChanges)
        {
            var (sim, _, m) = Make(p: 0, i: 0, s: 0, d: 80, mult: 1.5);
            var path = new double[24];
            double prev = m.Price, prevDiff = 0, stock = 0, prevGap = 0;
            flips = 0; gapSignChanges = 0;
            for (int month = 0; month < 24; month++)
            {
                double import = month % 2 == 0 ? 120 : 0;
                stock += import;
                m.LastImport = withImportFlag ? import : 0; m.Stock = stock; m.LastDemand = 80; m.LastProduced = 0; m.LastExport = 0;
                double gap = 1 - System.Math.Sqrt(stock / 80);   // 手の式（紙）：在庫の差の符号
                if (month > 0 && System.Math.Sign(gap) != System.Math.Sign(prevGap)) gapSignChanges++;
                prevGap = gap;
                MarketFlow.StepGoods(sim.World.Region, sim.World.Coef, 30);
                stock -= System.Math.Min(stock, 80);
                Assert.True(double.IsFinite(m.Price) && m.Price > 0, $"値 {m.Price:R}（{month} か月目）");
                path[month] = m.Price;
                double diff = m.Price - prev;
                if (System.Math.Abs(diff) > 1e-12 * prev)
                {
                    if (prevDiff != 0 && System.Math.Sign(diff) != System.Math.Sign(prevDiff)) flips++;
                    prevDiff = diff;
                }
                prev = m.Price;
            }
            return path;
        }
        var a = Run(true, out int flipsA, out int gapChanges);
        var b0 = Run(false, out int flipsB, out _);
        _out.WriteLine($"新7 値の向きの変わった回数 {flipsA}（輸入の欄なし {flipsB}）・在庫の差の符号の変わった回数 {gapChanges}");
        Assert.Equal(23, gapChanges);   // 前提：紙の式どおり毎月交代（120・40…）
        for (int k = 0; k < 24; k++) Assert.Equal(Bits(b0[k]), Bits(a[k]));   // (a) 届いた輸入を流れで読んでいない
        Assert.True(flipsA <= gapChanges, $"値の向きの変わった回数 {flipsA} が在庫の差の符号の変わった回数 {gapChanges} を超えた");   // (b)
    }
}
