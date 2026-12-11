using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(1785) c234sb 食の 2 段の 2 回目の予算の縛り（2 の㊱ (f)）の機構の試験 G1〜G4。事前登録 measurements/m1785_20261211_prereg_sb.txt。
/// 形 (b)（追記 1）：2 回目の空の棚の財（在庫 0）の欲しい量（StapleWant2）の縛りを、残りの予算から〈前の財までに記して払われなかった金額〉を引いた残り÷買い値にする（積みは在庫 0 の財で記した金額の全て・配り率 1 の財は 0）。在庫のある財は今の残りの予算で縛る（旧と同じ）。
/// G1・G2・G4 は英国の開幕の首都の州の POP と主食 5 財の市場を借り、2 回目の作業欄（残りの必要 R・買い値・順・市場の必要の和）と POP の残りの予算 B・市場の在庫と値を試験が置いて、
/// StapleWant2 を財の順に反射で呼ぶ（j＝0 で StapleShare2 も 1 回）。期待はエンジンの関数を呼ばず、試験の中に書いた式（上限＝min(F2Q×F2W, R)・旧の形の縛り B÷買い値）から書き下す。
/// G3 は StapleSpreadTests の 1 か月の道（EconomyStep.Run・反射）を回し、計器 f2_s の z0*（計器が自分で在庫を読み旧と新の形を数える・エンジンの記した値は POP の GoodDemand）を読む。</summary>
[Collection("Instruments")]
public class StapleBudgetBindTests
{
    readonly ITestOutputHelper _out;
    public StapleBudgetBindTests(ITestOutputHelper o) => _out = o;

    static readonly int[] Staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly Type ScratchT = typeof(EconomyStep).GetNestedType("Scratch", BindingFlags.NonPublic)!;
    static readonly MethodInfo Want = typeof(EconomyStep).GetMethod("StapleWant2", BindingFlags.NonPublic | BindingFlags.Static)!;

    static World? Cached;

    static T F<T>(object sc, string name) => (T)ScratchT.GetField(name)!.GetValue(sc)!;
    static void SetF(object sc, string name, object v) => ScratchT.GetField(name)!.SetValue(sc, v);

    /// <summary>盤面：POP ごとの R と B（POP の数より短ければ残りの POP は R＝0）・籠の財ごと（安い順）の買い値 Bp・在庫 S・市場の値 Px（売り値）。</summary>
    sealed record Board(double[] R, double[] B, double[] Bp, double[] S, double[] Px);

    /// <summary>1 つの 2 回目：財の順に StapleWant2 を呼び、POP×財の記した需要 D[j][i] を返す。buy＝真なら財ごとに在庫で配り（配り率＝min(S, Σd)÷Σd）、
    /// 買えた量×買い値を残りの予算から引く（月の道の払いの写し・在庫のある月の G4 だけ）。Cap は試験の中の上限 min(F2Q×F2W, R)（呼ぶ前の作業欄を読む）。</summary>
    static (double[][] D, double[][] Cap, double[][] Bnow, double[][] Rnow, Region R) Round(Board bd, bool buy, object? scIn = null)
    {
        bool saved = Instruments.On;
        Instruments.On = false;
        try
        {
            var w = Cached ??= new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
            w.Coef.StapleTwoTier = 1; w.Coef.StapleTwoTierStock = 1; w.Coef.StapleTwoTierSpread = 1;
            var r = w.Region;
            int np = r.Pops.Count, ng = r.Markets.Length, n = bd.Bp.Length;
            Assert.True(bd.R.Length <= np, $"盤面の POP {bd.R.Length} が州の POP {np} より多い");
            var sc = scIn ?? Activator.CreateInstance(ScratchT, nonPublic: true)!;
            var fr = new double[np]; var fm = new double[np];
            for (int i = 0; i < np; i++)
            {
                fr[i] = i < bd.R.Length ? bd.R[i] : 0;
                fm[i] = fr[i];
                r.Pops[i].RemainingBudget = i < bd.B.Length ? bd.B[i] : 0;
            }
            var bp = new double[ng]; var mn = new double[ng]; var order = new Good[n];
            for (int j = 0; j < n; j++)
            {
                int id = Staples[j];
                order[j] = r.Goods.First(g => g.Id == id);
                bp[id] = bd.Bp[j]; mn[id] = 1.0 / n;
                r.Markets[id].Stock = bd.S[j];
                r.Markets[id].Price = bd.Px[j];
            }
            SetF(sc, "F2R", fr); SetF(sc, "F2M", fm); SetF(sc, "F2Q", new double[np]); SetF(sc, "F2W", new double[Math.Max(n, 5)]);
            SetF(sc, "F2Bp", bp); SetF(sc, "F2Mn", mn); SetF(sc, "F2Order", order);
            var D = new double[n][]; var Cap = new double[n][]; var Bn = new double[n][]; var Rn = new double[n][]; var sums = new double[n];
            for (int j = 0; j < n; j++)
            {
                if (j > 0) { Cap[j] = new double[np]; var q = F<double[]>(sc, "F2Q"); var ww = F<double[]>(sc, "F2W"); for (int i = 0; i < np; i++) Cap[j][i] = Math.Min(q[i] * ww[j], fr[i]); }
                Bn[j] = r.Pops.Select(p => p.RemainingBudget).ToArray(); Rn[j] = (double[])fr.Clone();
                double sum = (double)Want.Invoke(null, [r, w.Coef, sc, bd.Bp[j], j, n, null])!;
                if (j == 0) { Cap[0] = new double[np]; var q = F<double[]>(sc, "F2Q"); var ww = F<double[]>(sc, "F2W"); for (int i = 0; i < np; i++) Cap[0][i] = Math.Min(q[i] * ww[0], fr[i]); }
                D[j] = r.Pops.Select(p => p.GoodDemand).ToArray();
                sums[j] = sum;
                double rr = sum > 1e-12 ? Math.Min(bd.S[j], sum) / sum : 0;
                for (int i = 0; i < np; i++)
                {
                    double got = D[j][i] * rr;
                    fr[i] -= got;
                    if (buy) r.Pops[i].RemainingBudget -= got * bd.Bp[j];
                }
            }
            // (1798) A1：返り値 sum（呼び手の popDemand＝配り率と LastDemand の出所）は POP の記した需要 D[j][i] を POP の順に足した値にビットで等しい（期待は試験が D から足す）
            for (int j = 0; j < n; j++)
            {
                double e = 0; for (int i = 0; i < np; i++) e += D[j][i];
                Assert.True(sums[j] == e, $"返り値 sum {sums[j]:R}≠POP の記した需要の和 {e:R}（財 {j}）");
            }
            return (D, Cap, Bn, Rn, r);
        }
        finally { Instruments.On = saved; }
    }

    static IEnumerable<Board> ZeroBoards(int count, int seed)
    {
        var rnd = new Random(seed);
        for (int k = 0; k < count; k++)
        {
            int np = 4 + rnd.Next(9), n = 2 + rnd.Next(4);   // 籠 2〜5 財
            var R = new double[np]; var B = new double[np];
            for (int i = 0; i < np; i++) { R[i] = 0.2 + 2 * rnd.NextDouble(); B[i] = rnd.Next(8) == 0 ? 0 : R[i] * 1.6 * rnd.NextDouble(); }
            var bp = new double[n]; var px = new double[n];
            double v = 0.2 + 0.4 * rnd.NextDouble();
            for (int j = 0; j < n; j++) { bp[j] = v; px[j] = v * (0.4 + 0.3 * rnd.NextDouble()); v += 0.05 + 0.4 * rnd.NextDouble(); }   // 売り値は買い値の 4〜7 割（μ3 を見分ける）
            yield return new Board(R, B, bp, new double[n], px);
        }
    }

    /// <summary>G1（門・予算）：籠の全ての財の在庫 0（2〜5 財）の盤面 200 で、予算のある POP の財をまたいだ記した需要の金額の和 Σ_j d_j×買い値 が予算 B 以下（1e-12）で、
    /// 試験の中の上限の金額の和 Σ_j 上限_j×買い値 と B の小さい方に等しい（相対 1e-12）。対照：試験の中で書いた旧の形（財ごとに同じ B で縛る）は 1 を超える POP が 3 以上。</summary>
    [Fact]
    public void G1_在庫0の籠では縛られる層の記した需要の金額の和は予算を超えない()
    {
        int rows = 0, bound = 0, oldOver = 0; double worstNew = 0, worstOld = 0;
        foreach (var bd in ZeroBoards(200, 1785))
        {
            var (D, Cap, _, _, _) = Round(bd, false);
            for (int i = 0; i < bd.R.Length; i++)
            {
                if (!(bd.B[i] > 0)) continue;
                double sNew = 0, sCap = 0, sOld = 0;
                for (int j = 0; j < bd.Bp.Length; j++) { sNew += D[j][i] * bd.Bp[j]; sCap += Cap[j][i] * bd.Bp[j]; sOld += Math.Min(Cap[j][i], bd.B[i] / bd.Bp[j]) * bd.Bp[j]; }
                rows++;
                if (sCap > bd.B[i]) bound++;
                if (sOld > bd.B[i] * (1 + 1e-9)) oldOver++;
                worstNew = Math.Max(worstNew, sNew / bd.B[i]); worstOld = Math.Max(worstOld, sOld / bd.B[i]);
                Assert.True(sNew <= bd.B[i] * (1 + 1e-12), $"POP {i}：記した金額の和 {sNew:R}＞予算 {bd.B[i]:R}");
                double want = Math.Min(sCap, bd.B[i]);
                Assert.True(Math.Abs(sNew - want) <= 1e-12 * Math.Max(want, 1e-300), $"POP {i}：記した金額の和 {sNew:R}≠min(上限の和 {sCap:R}, 予算 {bd.B[i]:R})");
            }
        }
        _out.WriteLine($"POP の行 {rows}・縛られる行 {bound}・旧の形で 1 を超える行 {oldOver}・比の最大 新 {worstNew:G6}・旧の形 {worstOld:G6}");
        Assert.True(bound >= 3 && oldOver >= 3, $"対照：縛られる行 {bound}・旧の形で 1 を超える行 {oldOver}");
    }

    /// <summary>G2（門・縛られない POP）：予算が上限の金額の和より多い POP（record_add2 の POP 2・4 の型）の記した需要は、財ごとに試験の中の上限 min(F2Q×F2W, R) にビットで等しい
    /// （在庫 0 の盤面 G1 と同じ 200）。対照：調べた POP×財の行が 100 以上。</summary>
    [Fact]
    public void G2_予算の多い層の記した需要は上限のまま()
    {
        int rows = 0;
        foreach (var bd in ZeroBoards(200, 1785))
        {
            var (D, Cap, _, _, _) = Round(bd, false);
            for (int i = 0; i < bd.R.Length; i++)
            {
                double sCap = 0;
                for (int j = 0; j < bd.Bp.Length; j++) sCap += Cap[j][i] * bd.Bp[j];
                if (!(bd.B[i] > sCap * (1 + 1e-9))) continue;
                for (int j = 0; j < bd.Bp.Length; j++) { rows++; Assert.True(D[j][i] == Cap[j][i], $"POP {i} 財 {j}：記した需要 {D[j][i]:R}≠上限 {Cap[j][i]:R}（予算 {bd.B[i]:R}）"); }
            }
        }
        _out.WriteLine($"縛られない POP×財の行 {rows}");
        Assert.True(rows >= 100, $"対照：行 {rows}");
    }

    /// <summary>G4（門・端）：(a) 予算 0 と負の POP・R＝0 の POP は全ての財で 0。(b) 在庫のある月（籠の全ての財の在庫が記した需要の和以上＝配り率 1・買いで予算が減る）と (c) 空の棚の財と在庫のある財が混ざる月の在庫のある財は、
    /// 財ごとの記した需要が旧の形 min(上限, 今の残りの予算÷買い値) にビットで等しい（盤面 100 ずつ・試験が払いを写して予算を減らす）。対照：(b) で今の予算が縛る行が 20 以上・(c) で前の空の棚の財で記した行が 50 以上。
    /// (d)（追記 2）：(c) の月の空の棚の財（j≧1）の記した需要が min(上限, (今の残りの予算−U)÷買い値) にビットで等しい（U は試験が書く積み）。対照：前の在庫のある財が一部だけ払われた行 50 以上・U が縛る行 20 以上。</summary>
    [Fact]
    public void G4_予算0とR0と在庫のある月は今の値のまま()
    {
        var ends = new Board([1, 0, 2, 1.5], [0, 3, -1, 0.4], [0.5, 0.8, 1.2], [0, 0, 0], [0.3, 0.5, 0.7]);
        var (D0, _, _, _, _) = Round(ends, false);
        for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) Assert.True(D0[j][i] == 0, $"端 POP {i} 財 {j}：{D0[j][i]:R}");
        int rows = 0, bind = 0;
        foreach (var z in ZeroBoards(100, 17851))
        {
            var bd = z with { S = z.Bp.Select(_ => 1e9).ToArray(), B = z.B.Select(x => 0.3 * x).ToArray() };   // 予算を 3 割に（今の予算が縛る行を増やす）
            var (D, Cap, Bn, Rn, _) = Round(bd, true);
            for (int j = 0; j < bd.Bp.Length; j++)
                for (int i = 0; i < bd.R.Length; i++)
                {
                    if (!(bd.R[i] > 0)) continue;
                    double a = Bn[j][i] / bd.Bp[j];
                    double old = Rn[j][i] > 1e-9 * bd.R[i] && a > 0 ? Math.Min(Cap[j][i], a) : 0;   // エンジンの丸めの許容 Eps×M（M＝R）
                    rows++; if (a > 0 && a < Cap[j][i]) bind++;
                    Assert.True(D[j][i] == old, $"在庫のある月 POP {i} 財 {j}：{D[j][i]:R}≠旧の形 {old:R}");
                }
        }
        _out.WriteLine($"在庫のある月の行 {rows}・今の予算が縛る行 {bind}");
        Assert.True(rows >= 200 && bind >= 20, $"対照：行 {rows}・縛る行 {bind}");
        // (c) 空の棚と在庫のある財が混ざる月（偶数の番の財は在庫 0・奇数の番は必要の和の 3 割÷財の数）：在庫のある財の記した需要は、前の空の棚の財で記した金額があっても旧の形にビットで等しい（買いを塞がない）。
        int mixed = 0, mixedAfter = 0, dRows = 0, dPart = 0, dBind = 0;
        foreach (var z in ZeroBoards(100, 17852))
        {
            var bd = z with { S = z.Bp.Select((_, j) => j % 2 == 0 ? 0.0 : 0.3 * z.R.Sum() / z.Bp.Length).ToArray() };   // 在庫のある財も必要の和に届かない＝届かない残りが空の棚の財に記される
            var (D, Cap, Bn, Rn, _) = Round(bd, true);
            // (d)（追記 2）：空の棚の財（偶数の番・j≧1）の記した需要は min(上限, (今の残りの予算−U)÷買い値)。U は試験が書く＝前の財までの (d−d×ρ)×買い値 の積み（ρ＝min(在庫, Σd)÷Σd・Σd≦1e-12 は 0）
            var U = new double[D[0].Length];
            for (int j = 1; j < bd.Bp.Length; j++)
            {
                double sd = 0; for (int i = 0; i < D[j - 1].Length; i++) sd += D[j - 1][i];
                double rp = sd > 1e-12 ? Math.Min(bd.S[j - 1], sd) / sd : 0;
                for (int i = 0; i < U.Length; i++) U[i] = U[i] + (D[j - 1][i] - D[j - 1][i] * rp) * bd.Bp[j - 1];
                if (j % 2 != 0) continue;
                for (int i = 0; i < bd.R.Length; i++)
                {
                    if (!(bd.R[i] > 0)) continue;
                    bool ok = Rn[j][i] > 1e-9 * bd.R[i];
                    double an = (Bn[j][i] - U[i]) / bd.Bp[j], ao = Bn[j][i] / bd.Bp[j];
                    double exp = ok && an > 0 ? Math.Min(Cap[j][i], an) : 0, old = ok && ao > 0 ? Math.Min(Cap[j][i], ao) : 0;
                    dRows++; if (rp > 0 && rp < 1 && D[j - 1][i] > 0) dPart++; if (exp < old) dBind++;
                    Assert.True(D[j][i] == exp, $"混ざる月の空の棚 POP {i} 財 {j}：{D[j][i]:R}≠試験の式 {exp:R}（U {U[i]:R}）");
                }
            }
            for (int j = 1; j < bd.Bp.Length; j += 2)
                for (int i = 0; i < bd.R.Length; i++)
                {
                    if (!(bd.R[i] > 0)) continue;
                    double a = Bn[j][i] / bd.Bp[j];
                    double old = Rn[j][i] > 1e-9 * bd.R[i] && a > 0 ? Math.Min(Cap[j][i], a) : 0;
                    mixed++; if (D[j - 1][i] > 0) mixedAfter++;
                    Assert.True(D[j][i] == old, $"混ざる月 POP {i} 財 {j}：{D[j][i]:R}≠旧の形 {old:R}");
                }
        }
        _out.WriteLine($"混ざる月の在庫のある財の行 {mixed}・前の空の棚の財で記した行 {mixedAfter}");
        Assert.True(mixedAfter >= 50, $"対照：前の空の棚の財で記した行 {mixedAfter}");
        _out.WriteLine($"(d) 空の棚の行 {dRows}・前の在庫のある財が一部だけ払われた行 {dPart}・U が縛る行 {dBind}");
        Assert.True(dPart >= 50 && dBind >= 20, $"対照 (d)：一部だけ払われた行 {dPart}・U が縛る行 {dBind}");
    }

    /// <summary>(1798) A2：2 回目の LastDemand の増え分（LastDemand − 1 回目の中核の需要 F2CoreDem1＝主食の作り手を外した月は効率化の需要 0）の買い値付きの和 Σ_j 買い値_j×増え分_j が、
    /// 計器 f2_s が POP の GoodDemand から自分で書いた記した金額の和 Σ_i SEng に等しい（相対 1e-12）。sum（popDemand）に GoodDemand と別の量が混ざると LastDemand だけが膨らんで赤。対照：縛りが効いた行と増え分が正。</summary>
    void A2LastDemand(Region r)
    {
        var sc = typeof(EconomyStep).GetField("_scratch", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var f2zs = typeof(Instruments).GetField("F2Zs", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var args = new object?[] { r, null };
        Assert.True((bool)f2zs.GetType().GetMethod("TryGetValue")!.Invoke(f2zs, args)!, "計器の州の作業欄が無い");
        var seng = (double[])args[1]!.GetType().GetField("SEng")!.GetValue(args[1])!;
        double fromPops = 0; for (int i = 0; i < r.Pops.Count; i++) fromPops += seng[i];
        var bp = F<double[]>(sc, "F2Bp"); var dem1 = F<double[]>(sc, "F2CoreDem1"); var order = F<Good[]>(sc, "F2Order");
        double fromLast = 0, incr = 0;
        foreach (var g in order.Where(x => x is not null).DistinctBy(x => x.Id)) { double d2 = r.Markets[g.Id].LastDemand - dem1[g.Id]; incr += d2; fromLast += bp[g.Id] * d2; }
        _out.WriteLine($"A2：LastDemand の増え分（買い値付き）{fromLast:R}・POP の記した金額の和 {fromPops:R}・増え分の量の和 {incr:R}");
        Assert.True(incr > 0 && fromPops > 0, $"対照：増え分 {incr:R}・記した金額 {fromPops:R}");
        Assert.True(Math.Abs(fromLast - fromPops) <= 1e-12 * fromPops, $"LastDemand の 2 回目の増え分の金額 {fromLast:R}≠POP の記した金額の和 {fromPops:R}");
    }

    /// <summary>G3（門・月の道）：StapleSpreadTests の 1 か月（EconomyStep.Run・主食の作り手を外す・在庫 5 財とも 0・全ての POP の 1 人あたりの貯蓄 0.05・借りなし・計器 on）。
    /// 計器 f2_s の z0* で：在庫 0 の州×月が 1・縛られうる POP の行が 3 以上・旧の形で 1 を超える行が 1 以上（盤面が縛りに届く対照）・エンジンの記した金額が 1 を超える行 0・
    /// エンジンの記した金額の和が計器の新の形の和に等しい（相対 1e-12）。同じ盤面を、間に別の盤面（貯蓄 0.2）の月を挟んで 2 度回し（積みを持ち越す形は後の月ほど積みが大きい）、5 財の LastDemand がビットで等しい
    /// （作業欄を月の頭で 0 に戻す＝前の州×月の積みを持ち越さない）。</summary>
    [Fact]
    public void G3_月の道で在庫0の州の縛られる層は予算までしか記さず前の月の積みを持ち越さない()
    {
        var T = typeof(StapleSpreadTests);
        var month = T.GetMethod("Month", BindingFlags.NonPublic | BindingFlags.Static)!;
        double[] px = [0.45, 0.5, 0.9, 1.0, 1.1];
        Action<Coefficients> noDebt = c => c.PopDebtDriven = 0;
        double[] zero = [0, 0, 0, 0, 0];
        double[] Run(double b, out Instruments.F2Acc acc, bool a2 = false)
        {
            var (w, r) = ((World, Region))month.Invoke(null, [1.0, zero, b, noDebt, null, null, true, px, b, null, true])!;
            acc = Instruments.F2Of(w)!;
            if (a2) A2LastDemand(r);
            return Staples.Select(g => r.Markets[g].LastDemand).ToArray();
        }
        var a = Run(0.05, out var z, true);
        Run(0.2, out _);
        var b2 = Run(0.05, out _);
        _out.WriteLine($"州×月 {z.Z0RegN}・POP の行 {z.Z0PopN}・予算の和 {z.Z0Bud:G6}・金額÷予算 旧 {z.Z0Old / z.Z0Bud:G6}・新 {z.Z0New / z.Z0Bud:G6}・エンジン {z.Z0Eng / z.Z0Bud:G6}・旧で 1 超 {z.Z0Old1}・エンジンで 1 超 {z.Z0Eng1}・比の最大 旧 {z.Z0OldMax:G6}・エンジン {z.Z0EngMax:G6}");
        Assert.True(z.Z0RegN == 1 && z.Z0PopN >= 3 && z.Z0Old1 >= 1, $"対照：州×月 {z.Z0RegN}・POP の行 {z.Z0PopN}・旧で 1 超 {z.Z0Old1}");
        Assert.True(z.Z0Eng1 == 0, $"エンジンの記した金額が予算を超える行 {z.Z0Eng1}（比の最大 {z.Z0EngMax:R}）");
        _out.WriteLine($"空の棚で縛りが効いた行 {z.EbBindN}・金額 {z.EbBindMoney:G6}");
        Assert.True(z.EbBindN >= 1 && z.EbBindMoney > 0, $"計器 ebBind（追記 2）：行 {z.EbBindN}・金額 {z.EbBindMoney:R}");
        Assert.True(Math.Abs(z.Z0Eng - z.Z0New) <= 1e-12 * z.Z0Bud, $"エンジンの和 {z.Z0Eng:R}≠計器の新の形の和 {z.Z0New:R}");
        for (int k = 0; k < 5; k++) Assert.True(a[k] == b2[k], $"財 {k}：1 度目 {a[k]:R}≠2 度目 {b2[k]:R}（前の月の積みの持ち越し）");
    }
}
