using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(1785) c234sb 食の 2 段の 2 回目の予算の縛り（2 の㊱ (f)）の機構の試験 G1〜G4。事前登録 measurements/m1785_20261211_prereg_sb.txt。
/// 形 (b)（追記 1）：2 回目の空の棚の財（在庫 0）の欲しい量（StapleWant2）の縛りを、残りの予算から〈前の財までに記して払われなかった金額〉を引いた残り÷買い値にする（積みは在庫 0 の財で記した金額の全て・配り率 1 の財は 0）。在庫のある財は今の残りの予算で縛る（旧と同じ）。
/// (1909) c267sw：空の棚の段差と積み U を、配り率の見込み ρ̂ と POP ごとの届かない分の縛り τ に置き換えた（事前登録 measurements/m1909_20261215_prereg_sw.txt）。G4 の (c) を書き換え、新 1・新 2（新 4 を含む）を足した。追記 2：呼び手の 2 回目の配り StapleTake2 の門 新 5 を足した。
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
            SetF(sc, "F2Bp", bp); SetF(sc, "F2Rj", mn);   /* (1935) c273ff 届かない残りの重みの作業欄の名の追従（F2Mn→財ごとの 1 回目の残り F2Rj・同じ値）*/ SetF(sc, "F2Order", order);
            var D = new double[n][]; var Cap = new double[n][]; var Bn = new double[n][]; var Rn = new double[n][]; var sums = new double[n];
            for (int j = 0; j < n; j++)
            {
                if (j > 0) { Cap[j] = new double[np]; var q = F<double[]>(sc, "F2Q"); var ww = F<double[]>(sc, "F2W"); for (int i = 0; i < np; i++) Cap[j][i] = Math.Min(q[i] * ww[j], fr[i]); }
                Bn[j] = r.Pops.Select(p => p.RemainingBudget).ToArray(); Rn[j] = (double[])fr.Clone();
                double sum = (double)Want.Invoke(null, [r, sc, bd.Bp[j], j, n, null])!;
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

    /// <summary>G4（門・端）：(a) 予算 0 と負の POP・R＝0 の POP は全ての財で 0。(b) 在庫のある月（籠の全ての財の在庫が記した需要の和以上＝配り率 1・買いで予算が減る）の
    /// 財ごとの記した需要が旧の形 min(上限, 今の残りの予算÷買い値) にビットで等しい（盤面 100・試験が払いを写して予算を減らす）。対照：(b) で今の予算が縛る行が 20 以上。
    /// (c)（(1909) c267sw で新しい規則へ書き換えた・旧の (c)(d) は (1785) の空の棚の段差と積み U を固定していた）：空の棚と在庫のある財が混ざる月で、記した需要は試験の式
    /// min(min(F2Q×F2W×(ρ'＋(1−ρ')τ'), 今の残りの必要), 今の予算÷買い値)（相対 1e-9）・負でない・上限以下・届く見込みの分 min(ρ'×上限, 今の予算÷買い値) 以上（新 4）。</summary>
    [Fact]
    public void G4_予算0とR0と在庫のある月は今の値のまま()
    {
        var ends = new Board([1, 0, 2, 1.5], [0, 3, -1, 0.4], [0.5, 0.8, 1.2], [0, 0, 0], [0.3, 0.5, 0.7]);
        var (D0, _, _, _, _) = Round(ends, false);
        for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) Assert.True(D0[j][i] == 0, $"端 POP {i} 財 {j}：{D0[j][i]:R}");
        int rows = 0, bind = 0, rhoN = 0;
        int bi = 0;
        foreach (var z in ZeroBoards(100, 17851))
        {
            double sFull = bi++ % 2 == 0 ? 1e9 : 0.6 * z.R.Sum();   // (1909) 奇数の盤面は各財の在庫が必要の和の 6 割（籠の全体は足り、詰めが 2 財にまたがる＝ρ̂＝1 ちょうどが割り算の丸めに当たる）
            var bd = z with { S = z.Bp.Select(_ => sFull).ToArray(), B = z.B.Select(x => 0.3 * x).ToArray() };   // 予算を 3 割に（今の予算が縛る行を増やす）
            var scb = Activator.CreateInstance(ScratchT, nonPublic: true)!;
            var (D, Cap, Bn, Rn, _) = Round(bd, true, scb);
            var rhoB = F<double[]>(scb, "F2Rho");   // (1909) 新 3 の機構：届かない残りの無い月は在庫から届く見込みの割合が 1 ちょうど（係数 1 ちょうど＝上限とビットで同じ）
            for (int k = 0; k < bd.Bp.Length; k++) { rhoN++; Assert.True(rhoB[k] == 1.0, $"在庫のある月 財 {k}：ρ̂ {rhoB[k]:R}≠1"); }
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
        Assert.True(rhoN >= 200, $"対照：ρ̂ を見た財 {rhoN}");
        // (c)（(1909) で新しい規則へ書き換えた・㉜ の改め）空の棚と在庫のある財が混ざる月（偶数の番の財は在庫 0・奇数の番は必要の和の 3 割÷財の数）：
        //   POP×財の記した需要は試験の式 min(min(F2Q×F2W×(ρ'＋(1−ρ')τ'), 今の残りの必要), 今の予算÷買い値)（相対 1e-9・ρ' と τ' は NewForm＝エンジンと別の出所）。
        //   旧の番人の性質のうち新しい規則でも成り立つ物（負でない・上限以下・今の予算÷買い値以下）と、(1785) の (c) の〈買いを塞がない〉（新 4＝届く見込みの分は削らない）を残す。
        int mixed = 0, mixedAfter = 0, part = 0, cut = 0;
        foreach (var z in ZeroBoards(100, 17852))
        {
            var bd = z with { S = z.Bp.Select((_, j) => j % 2 == 0 ? 0.0 : 0.3 * z.R.Sum() / z.Bp.Length).ToArray() };   // 在庫のある財も必要の和に届かない＝届かない残りが籠の財に記される
            var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
            var (D, Cap, Bn, Rn, _) = Round(bd, true, sc);
            var (rho, tau, q, w) = NewForm(sc, bd);
            for (int j = 0; j < bd.Bp.Length; j++)
                for (int i = 0; i < bd.R.Length; i++)
                {
                    if (!(bd.R[i] > 0)) continue;
                    double exp = Expect(q[i], w[j], rho[j], tau[i], Rn[j][i], bd.R[i], Bn[j][i], bd.Bp[j]);
                    mixed++; if (j > 0 && D[j - 1][i] > 0) mixedAfter++;
                    if (rho[j] > 0 && rho[j] < 1) part++;
                    if (D[j][i] < Cap[j][i] * (1 - 1e-9)) cut++;
                    Assert.True(D[j][i] >= 0 && D[j][i] <= Cap[j][i] && D[j][i] <= Math.Max(Bn[j][i], 0) / bd.Bp[j], $"混ざる月 POP {i} 財 {j}：{D[j][i]:R}（上限 {Cap[j][i]:R}・予算 {Bn[j][i]:R}）");
                    Assert.True(Math.Abs(D[j][i] - exp) <= 1e-9 * (q[i] * w[j] + 1e-300), $"混ざる月 POP {i} 財 {j}：{D[j][i]:R}≠新しい規則の式 {exp:R}（ρ' {rho[j]:R}・τ' {tau[i]:R}）");
                    double keep = Math.Min(rho[j] * Cap[j][i], Math.Max(Bn[j][i], 0) / bd.Bp[j]);
                    Assert.True(D[j][i] >= keep * (1 - 1e-9), $"混ざる月 POP {i} 財 {j}：{D[j][i]:R}＜届く見込みの分 {keep:R}（買いを塞ぐ）");
                }
        }
        _out.WriteLine($"混ざる月の行 {mixed}・前の財で記した行 {mixedAfter}・0＜ρ'＜1 の行 {part}・上限より削った行 {cut}");
        Assert.True(mixedAfter >= 50, $"対照：前の財で記した行 {mixedAfter}");
        Assert.True(part >= 50 && cut >= 20, $"対照 (c)：0＜ρ'＜1 の行 {part}・上限より削った行 {cut}");
    }

    /// <summary>(1909) 試験の中の新しい規則の式：ρ'_j＝min(1, 在庫÷Σ_i F2Q_i×F2W[j])（在庫 0 は 0・和 0 は 1）・P'＝Σ_j F2W×ρ'×買い値・Q'＝Σ_j F2W×(1−ρ')×買い値・
    /// τ'_i＝(F2Q_i×Q'＞0 ? (B_i＞F2Q_i×P' ? min(1, (B_i−F2Q_i×P')÷(F2Q_i×Q')) : 0) : 1)（B_i＝2 回目の初めの予算＝盤面の B）。エンジンの (q÷rc)÷F2W と別の出所。</summary>
    static (double[] Rho, double[] Tau, double[] Q, double[] W) NewForm(object sc, Board bd)
    {
        var q = F<double[]>(sc, "F2Q"); var w = F<double[]>(sc, "F2W");
        int n = bd.Bp.Length;
        var rho = new double[n]; double pw = 0, qw = 0;
        for (int k = 0; k < n; k++)
        {
            double cs = 0; for (int i = 0; i < q.Length; i++) cs += q[i] * w[k];
            rho[k] = cs > 0 ? (bd.S[k] > 0 ? Math.Min(1.0, bd.S[k] / cs) : 0) : 1;
            pw += w[k] * rho[k] * bd.Bp[k]; qw += w[k] * (1 - rho[k]) * bd.Bp[k];
        }
        var tau = new double[q.Length];
        for (int i = 0; i < q.Length; i++)
        {
            double b = i < bd.B.Length ? bd.B[i] : 0, pp = q[i] * pw, qq = q[i] * qw;
            tau[i] = qq > 0 ? (b > pp ? Math.Min(1.0, (b - pp) / qq) : 0) : 1;
        }
        return (rho, tau, (double[])q.Clone(), (double[])w.Clone());
    }

    static double Expect(double q, double w, double rho, double tau, double rNow, double m, double bNow, double bp)
    {
        double a = bNow / bp;
        return rNow > 1e-9 * m && a > 0 ? Math.Min(Math.Min(q * w * (rho + (1 - rho) * tau), rNow), a) : 0;
    }

    /// <summary>(1909) 新 1（門・在庫に連続）：籠 2〜5 財の盤面 100（種 19091）で、前の財は全て在庫 0・最後の財の在庫を 0・1e-12・1e-6 に置く。
    /// POP×財の記した需要の差 |D(δ)−D(0)| ≦ 1e4×δ＋1e-12×(F2Q×F2W)。(1785) の空の棚の段差（在庫 0 ちょうどだけ前の財の記した金額を引く）は δ＝1e-12 で O(U÷買い値) 跳ねる＝赤。
    /// 対照：最後の財の前に記した行があり τ'＜1 の POP（段差が当たる行）50 以上。</summary>
    [Fact]
    public void N1_在庫0と極小の正の間で記した需要が連続する()
    {
        int rows = 0, hit = 0; double maxD = 0;
        foreach (var z in ZeroBoards(100, 19091))
        {
            int n = z.Bp.Length;
            var sc0 = Activator.CreateInstance(ScratchT, nonPublic: true)!;
            var (D0, _, _, _, _) = Round(z, true, sc0);
            var (_, tau0, q0, w0) = NewForm(sc0, z);
            foreach (double dl in new[] { 1e-12, 1e-6 })
            {
                var bd = z with { S = z.Bp.Select((_, j) => j == n - 1 ? dl : 0.0).ToArray() };
                var (D, _, _, _, _) = Round(bd, true);
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < z.R.Length; i++)
                    {
                        if (!(z.R[i] > 0)) continue;
                        double d = Math.Abs(D[j][i] - D0[j][i]);
                        rows++; if (d > maxD) maxD = d;
                        if (dl == 1e-12 && j == n - 1 && tau0[i] < 1) { double before = 0; for (int k = 0; k < j; k++) before += D0[k][i]; if (before > 0) hit++; }
                        Assert.True(d <= 1e4 * dl + 1e-12 * (q0[i] * w0[j] + 1e-300), $"在庫 {dl:R}：POP {i} 財 {j}：{D[j][i]:R}−{D0[j][i]:R}＝{d:R}");
                    }
            }
        }
        _out.WriteLine($"行 {rows}・段差が当たる行 {hit}・差の最大 {maxD:R}");
        Assert.True(hit >= 50, $"対照：段差が当たる行 {hit}");
    }

    /// <summary>(1909) 新 2（門・二重なし）：籠 2〜5 財の盤面 100（種 19092）で、最初の財の在庫は必要の和の 1 割（半分の盤面は 0.5 割）÷財の数・後の財は 3 割（半分は 5 割）÷財の数（籠の全体が足りない＝全ての財の配り率 0〜1）。
    /// 予算のある POP の Σ_j 記した需要×買い値 ≦ 2 回目の初めの予算×(1＋1e-9)。(1785) の形（在庫のある財は今の予算で縛る）は配り率 0〜1 の財の届かない分を後の財の買いと同じ予算で 2 度数える＝赤。
    /// 新 4（買いを塞がない）：同じ盤面で D_j ≧ min(ρ'_j×上限_j, 今の予算÷買い値)×(1−1e-9)。対照：上限の金額の和が予算を超える POP 20 以上・0＜ρ'＜1 の行 50 以上。</summary>
    [Fact]
    public void N2_配り率が0から1の財の後の財でも記した需要の金額の和は予算を超えず届く見込みの分は削らない()
    {
        int over = 0, part = 0, pops = 0; double maxR = 0;
        int b = 0;
        foreach (var z in ZeroBoards(100, 19092))
        {
            double f0 = b % 2 == 0 ? 0.1 : 0.05, f1 = b % 2 == 0 ? 0.3 : 0.5; b++;
            double sr = z.R.Sum(); int n = z.Bp.Length;
            var bd = z with { S = z.Bp.Select((_, j) => (j == 0 ? f0 : f1) * sr / n).ToArray() };
            var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
            var (D, Cap, Bn, _, _) = Round(bd, true, sc);
            var (rho, _, _, _) = NewForm(sc, bd);
            for (int i = 0; i < bd.R.Length; i++)
            {
                if (!(bd.B[i] > 0) || !(bd.R[i] > 0)) continue;
                double s = 0, sc2 = 0;
                for (int j = 0; j < n; j++)
                {
                    s += D[j][i] * bd.Bp[j]; sc2 += Cap[j][i] * bd.Bp[j];
                    if (rho[j] > 0 && rho[j] < 1) part++;
                    double keep = Math.Min(rho[j] * Cap[j][i], Math.Max(Bn[j][i], 0) / bd.Bp[j]);
                    Assert.True(D[j][i] >= keep * (1 - 1e-9), $"新 4：POP {i} 財 {j}：{D[j][i]:R}＜届く見込みの分 {keep:R}");
                }
                pops++; if (sc2 > bd.B[i] * (1 + 1e-6)) over++;
                if (s / bd.B[i] > maxR) maxR = s / bd.B[i];
                Assert.True(s <= bd.B[i] * (1 + 1e-9), $"新 2：POP {i}：記した金額の和 {s:R}＞予算 {bd.B[i]:R}");
            }
        }
        _out.WriteLine($"POP {pops}・上限の金額の和が予算を超える POP {over}・0＜ρ'＜1 の行 {part}・比の最大 {maxR:R}");
        Assert.True(over >= 20 && part >= 50, $"対照：上限の和が予算を超える POP {over}・0＜ρ'＜1 の行 {part}");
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
        var bp = F<double[]>(sc, "F2Bp"); var sold1 = F<double[]>(sc, "F2CoreSold1"); var order = F<Good[]>(sc, "F2Order");
        // (1935) c273ff ㉜ の改め（旧：増え分＝LastDemand−F2CoreDem1＝1 回目の中核の需要を全て記していた）：食の財の 1 回目は家計の届かない分を記さない（2 回目に R_j の比で記す）。
        //   この盤面（主食の在庫 0・作り手を外す＝1 回目に売れた量 0・配給率 0）の 1 回目に記すのは家計の外の需要（工場の投入・投資・軍需・反乱・トリクル・効率化）だけ＝増え分は LastDemand−その和。
        string[] nonPop = ["InputNeed", "InvestDemand", "MilitaryDemand", "RebelDemand", "InputTrickle", "EffDemand"];
        var np1 = nonPop.Select(nm => F<double[]>(sc, nm)).ToArray();
        double fromLast = 0, incr = 0;
        foreach (var g in order.Where(x => x is not null).DistinctBy(x => x.Id)) { Assert.True(sold1[g.Id] == 0, $"盤面の前提が崩れた：{g.Name} の 1 回目に売れた量 {sold1[g.Id]:R}"); double d2 = r.Markets[g.Id].LastDemand - np1.Sum(a => g.Id < a.Length ? a[g.Id] : 0); incr += d2; fromLast += bp[g.Id] * d2; }
        _out.WriteLine($"A2：LastDemand の増え分（買い値付き）{fromLast:R}・POP の記した金額の和 {fromPops:R}・増え分の量の和 {incr:R}");
        Assert.True(incr > 0 && fromPops > 0, $"対照：増え分 {incr:R}・記した金額 {fromPops:R}");
        Assert.True(Math.Abs(fromLast - fromPops) <= 1e-12 * fromPops, $"LastDemand の 2 回目の増え分の金額 {fromLast:R}≠POP の記した金額の和 {fromPops:R}");
    }

    static readonly MethodInfo Take = typeof(EconomyStep).GetMethod("StapleTake2", BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>(1909) 新 5（門・配り・腕の前の反証役の高）：N2 の盤面 100（種 19093）の偶数の POP を縛られない層（予算 1e12）に替え、籠の財ごとに StapleWant2 を呼んだ後、
    /// エンジンの配り StapleTake2 で POP ごとの買えた量を出す。縛られる POP（予算＜1e6）の買えた量 ≧ min(ρ'×F2Q×F2W, 今の残りの必要, 今の予算÷買い値)×(1−1e-9)（ρ' は試験の中の式）。
    /// 財ごとに買えた量の和は min(在庫, 記した需要の和)（相対 1e-9）・在庫を超えない。記帳だけを縛り配りを w×配り率のまま残す形（突然変異 M6）は、縛られない層の届かない分が分母に残り縛られる層が 2 度削られる＝赤。
    /// 対照：w×配り率（試験の中の式）が下限の (1−1e-6) 倍を割る縛られる行が 20 以上。</summary>
    [Fact]
    public void N5_縛られない層が混ざり在庫が足りない財でも縛られる層は届く見込みの分を受け取る()
    {
        int rows = 0, bite = 0;
        double minRatio = double.PositiveInfinity;
        int bdN = 0;
        foreach (var z in ZeroBoards(100, 19093))
        {
            double f0 = bdN % 2 == 0 ? 0.1 : 0.05, f1 = bdN % 2 == 0 ? 0.3 : 0.5; bdN++;
            var B = z.B.Select((v, i) => i % 2 == 0 ? 1e12 : v).ToArray();
            double sr = z.R.Sum(); int n = z.Bp.Length;
            var bd = z with { B = B, S = z.Bp.Select((_, j) => (j == 0 ? f0 : f1) * sr / n).ToArray() };
            bool saved = Instruments.On; Instruments.On = false;
            try
            {
                var w = Cached ??= new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
                var r = w.Region; int np = r.Pops.Count, ng = r.Markets.Length;
                var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
                var fr = new double[np]; var fm = new double[np];
                for (int i = 0; i < np; i++) { fr[i] = i < bd.R.Length ? bd.R[i] : 0; fm[i] = fr[i]; r.Pops[i].RemainingBudget = i < bd.B.Length ? bd.B[i] : 0; }
                var bp = new double[ng]; var mn = new double[ng]; var order = new Good[n];
                for (int j = 0; j < n; j++) { int id = Staples[j]; order[j] = r.Goods.First(g => g.Id == id); bp[id] = bd.Bp[j]; mn[id] = 1.0 / n; r.Markets[id].Stock = bd.S[j]; r.Markets[id].Price = bd.Px[j]; }
                SetF(sc, "F2R", fr); SetF(sc, "F2M", fm); SetF(sc, "F2Q", new double[np]); SetF(sc, "F2W", new double[Math.Max(n, 5)]);
                SetF(sc, "F2Bp", bp); SetF(sc, "F2Rj", mn);   /* (1935) c273ff 届かない残りの重みの作業欄の名の追従（F2Mn→財ごとの 1 回目の残り F2Rj・同じ値）*/ SetF(sc, "F2Order", order);
                double[]? rho = null;
                for (int j = 0; j < n; j++)
                {
                    var bnow = r.Pops.Select(p => p.RemainingBudget).ToArray(); var rnow = (double[])fr.Clone();
                    double sum = (double)Want.Invoke(null, [r, sc, bd.Bp[j], j, n, null])!;
                    if (j == 0) rho = NewForm(sc, bd).Rho;
                    var q = F<double[]>(sc, "F2Q"); var ww = F<double[]>(sc, "F2W");
                    double rr = sum > 1e-12 ? Math.Min(bd.S[j], sum) / sum : 0, gotSum = 0;
                    var got = new double[np];
                    for (int i = 0; i < np; i++)
                    {
                        double d = r.Pops[i].GoodDemand;
                        got[i] = (double)Take.Invoke(null, [sc, i, d, bd.S[j], sum, rr])!;
                        gotSum += got[i];
                        if (i < bd.R.Length && i % 2 == 1 && bnow[i] > 0 && rnow[i] > 1e-9 * fm[i] && rho![j] > 0 && rho[j] < 1)
                        {
                            double floor = Math.Min(Math.Min(rho[j] * q[i] * ww[j], rnow[i]), bnow[i] / bd.Bp[j]);
                            if (!(floor > 1e-12)) continue;
                            rows++; if (d * rr < floor * (1 - 1e-6)) bite++;
                            minRatio = Math.Min(minRatio, got[i] / floor);
                            Assert.True(got[i] >= floor * (1 - 1e-9), $"新 5：盤面 {bdN} POP {i} 財 {j}：買えた {got[i]:R}＜届く見込みの分 {floor:R}（ρ' {rho[j]:R}）");
                        }
                    }
                    double expect = Math.Min(bd.S[j], sum);
                    Assert.True(Math.Abs(gotSum - expect) <= 1e-9 * Math.Max(expect, 1e-12) && gotSum <= bd.S[j] * (1 + 1e-12) + 1e-15, $"新 5：盤面 {bdN} 財 {j}：買えた量の和 {gotSum:R}≠min(在庫, 記した和) {expect:R}");
                    for (int i = 0; i < np; i++) { fr[i] -= got[i]; r.Pops[i].RemainingBudget -= got[i] * bd.Bp[j]; }
                }
            }
            finally { Instruments.On = saved; }
        }
        _out.WriteLine($"縛られる行 {rows}・w×配り率が下限を割る行 {bite}・買えた÷下限の最小 {minRatio:R}");
        Assert.True(rows >= 50 && bite >= 20, $"対照：縛られる行 {rows}・w×配り率が下限を割る行 {bite}");
    }

    /// <summary>(1909) 新 7（門・配りの枝・事前登録の追記 3）：StapleTake2 の 4 つの枝を手で書いた数で確かめる（作業欄 F2D と F2DSum を試験が置く）。
    /// (a) 在庫が足りる（Σw≦在庫）＝w×配り率。(b) 全ての POP で d＝w＝w×配り率。(c) Σd＜在庫＜Σw＝d＋(w−d)×(在庫−Σd)÷(Σw−Σd)（d＝[0.2, 0.5]・w＝[0.2, 1.0]・在庫 0.9＝0.2 と 0.7）。
    /// (d) Σd≧在庫＝d×在庫÷Σd（d＝[0.4, 0.6]・在庫 0.5＝0.2 と 0.3）・Σd＝0 かつ在庫 0＝0。残りの在庫を届かない見込みの分へ配らない形（突然変異 M7）は (c) が赤。</summary>
    [Fact]
    public void N7_配りの枝は手で書いた数のとおり()
    {
        var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
        double T(int i, double w, double avail, double sumW, double rn) => (double)Take.Invoke(null, [sc, i, w, avail, sumW, rn])!;
        SetF(sc, "F2D", new[] { 0.2, 0.5 }); SetF(sc, "F2DSum", 0.7);
        Assert.Equal(1.0 * 0.75, T(1, 1.0, 1.5, 1.2, 0.75));   // (a) Σw 1.2≦在庫 1.5（配り率は呼び手の値をそのまま）
        double c0 = T(0, 0.2, 0.9, 1.2, 0.75), c1 = T(1, 1.0, 0.9, 1.2, 0.75);
        Assert.True(Math.Abs(c0 - 0.2) <= 1e-15 && Math.Abs(c1 - 0.7) <= 1e-15, $"(c) {c0:R}・{c1:R}≠0.2・0.7");
        SetF(sc, "F2D", new[] { 0.4, 0.6 }); SetF(sc, "F2DSum", 1.0);
        Assert.Equal(0.6 * 0.5, T(1, 0.6, 0.5, 1.0, 0.5));   // (b) Σd＝Σw＝w×配り率
        double d0 = T(0, 0.4, 0.5, 1.5, 0.5 / 1.5), d1 = T(1, 1.1, 0.5, 1.5, 0.5 / 1.5);
        Assert.True(Math.Abs(d0 - 0.2) <= 1e-15 && Math.Abs(d1 - 0.3) <= 1e-15, $"(d) {d0:R}・{d1:R}≠0.2・0.3");
        SetF(sc, "F2D", new[] { 0.0, 0.0 }); SetF(sc, "F2DSum", 0.0);
        Assert.Equal(0.0, T(1, 1.0, 0.0, 1.2, 0.0));   // (d) 在庫 0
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
            var (w, r) = ((World, Region))month.Invoke(null, [zero, b, noDebt, null, null, true, px, b, null, true])!;
            acc = Instruments.F2Of(w)!;
            if (a2) A2LastDemand(r);
            return Staples.Select(g => r.Markets[g].LastDemand).ToArray();
        }
        var a = Run(0.05, out var z, true);
        Run(0.2, out _);
        var b2 = Run(0.05, out _);
        _out.WriteLine($"州×月 {z.Z0RegN}・POP の行 {z.Z0PopN}・予算の和 {z.Z0Bud:G6}・金額÷予算 旧 {z.Z0Old / z.Z0Bud:G6}・新 {z.Z0New / z.Z0Bud:G6}・エンジン {z.Z0Eng / z.Z0Bud:G6}・旧で 1 超 {z.Z0Old1}・エンジンで 1 超 {z.Z0Eng1}・比の最大 旧 {z.Z0OldMax:G6}・エンジン {z.Z0EngMax:G6}");
        // (1935) c273ff ㉜ の改め：対照〈(1785) の旧の形〔財ごとに B÷買い値で縛る〕が予算を超える行 1 以上〉は記録へ移した＝新しい規則は頭で 1 回目の欲しい量を手元の額で縛り（κ・最も安い籠に届かない層は最も安い財だけ）、
        //   届かない残りの上限の金額も予算の内に収まる＝旧の形も予算を超えない（貯蓄 0.05・0.6 の盤面で 0 行・比の最大 0.87）。機構の Assert（エンジンの記した金額≦予算・計器の新の形と一致・持ち越しなし）は残す。
        _out.WriteLine($"記録：旧の形で予算を超える行 {z.Z0Old1}");
        Assert.True(z.Z0RegN == 1 && z.Z0PopN >= 3, $"対照：州×月 {z.Z0RegN}・POP の行 {z.Z0PopN}");
        Assert.True(z.Z0Eng1 == 0, $"エンジンの記した金額が予算を超える行 {z.Z0Eng1}（比の最大 {z.Z0EngMax:R}）");
        _out.WriteLine($"空の棚で縛りが効いた行 {z.EbBindN}・金額 {z.EbBindMoney:G6}");
        Assert.True(z.EbBindN >= 1 && z.EbBindMoney > 0, $"計器 ebBind（追記 2）：行 {z.EbBindN}・金額 {z.EbBindMoney:R}");
        Assert.True(Math.Abs(z.Z0Eng - z.Z0New) <= 1e-12 * z.Z0Bud, $"エンジンの和 {z.Z0Eng:R}≠計器の新の形の和 {z.Z0New:R}");
        for (int k = 0; k < 5; k++) Assert.True(a[k] == b2[k], $"財 {k}：1 度目 {a[k]:R}≠2 度目 {b2[k]:R}（前の月の積みの持ち越し）");
    }
    /// <summary>(1913) c268sw 新 8（門・予算・小さい τ）：籠 2〜5 財の全てが在庫 0（ρ＝0）の盤面で、予算 B を上限の金額の和の 1e-18〜1e-6 倍に置く（τ＝B÷(F2Q×Q') が 1 の丸めの幅 2^-53 の前後）。
    /// 予算のある POP の Σ_j 記した需要×買い値 は min(上限の金額の和, B) に相対 1e-12 で等しい（両側）。係数 ρ̂＋(1−ρ̂)τ を 1−(1−ρ̂)(1−τ) と書くと、τ が 2^-53 の近くで 1−τ が丸まり
    /// 記した金額が B の 2 倍近くまで膨らむか 0 に潰れる＝赤（(1912) の世界の行 M 517・S11 564 の型）。期待は試験の中の式（上限の和と B）から書き、エンジンの関数を呼ばない。
    /// 対照：τ が 1e-15 未満の POP の行 100 以上・そのうち旧の形の係数 1−(1−τ) が τ と相対 1e-9 より違う行 20 以上（試験の中で書く）。</summary>
    [Fact]
    public void N8_在庫0の籠で予算が小さい層の記した金額の和は予算に等しく丸めで膨らまない()
    {
        int rows = 0, tiny = 0, form = 0; double worst = 0;
        var rnd = new Random(19131);
        double[] scales = [1e-18, 3e-17, 7e-17, 1e-16, 1.5e-16, 3e-16, 1e-15, 1e-12, 1e-9, 1e-6];
        foreach (var z in ZeroBoards(60, 19131))
        {
            int n = z.Bp.Length;
            double capMoney = 0; for (int j = 0; j < n; j++) capMoney += z.Bp[j];
            var B = z.R.Select((r, i) => r * capMoney / n * scales[(i + rnd.Next(scales.Length)) % scales.Length]).ToArray();
            var bd = z with { B = B };
            var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
            var (D, Cap, _, _, _) = Round(bd, false, sc);
            var (_, tau, _, _) = NewForm(sc, bd);
            for (int i = 0; i < bd.R.Length; i++)
            {
                if (!(bd.B[i] > 0)) continue;
                double s = 0, sCap = 0;
                for (int j = 0; j < n; j++) { s += D[j][i] * bd.Bp[j]; sCap += Cap[j][i] * bd.Bp[j]; }
                rows++;
                if (tau[i] < 1e-15) { tiny++; double k = 1 - (1 - tau[i]); if (Math.Abs(k - tau[i]) > 1e-9 * tau[i]) form++; }
                double want = Math.Min(sCap, bd.B[i]);
                worst = Math.Max(worst, s / bd.B[i]);
                Assert.True(Math.Abs(s - want) <= 1e-12 * want, $"POP {i}：記した金額の和 {s:R}≠min(上限の和 {sCap:R}, 予算 {bd.B[i]:R})（比 {s / bd.B[i]:R}・τ' {tau[i]:R}）");
            }
        }
        _out.WriteLine($"POP の行 {rows}・τ＜1e-15 の行 {tiny}・旧の形の係数が τ と違う行 {form}・比の最大 {worst:R}");
        Assert.True(tiny >= 100 && form >= 20, $"対照：τ＜1e-15 の行 {tiny}・旧の形の係数が違う行 {form}");
    }

    /// <summary>(1913) c268sw 新 9（門・予算・小さい ρ̂）：最初の財の在庫を上限の和の 1e-18〜1e-15 倍（届く見込みの割合 ρ̂ が 2^-53 の前後）・後の財を在庫 0 に置き、
    /// 予算を上限の金額の和の 1e-18〜1e-15 倍にする（τ＝0 か小さい）。財の順に在庫で配って払う（月の道の写し）。予算のある POP の Σ_j 記した需要×買い値 ≦ B×(1＋1e-12)。
    /// 1−(1−ρ̂)(1−τ) の形は ρ̂ と τ の小さい側で 1−ρ̂ が丸まり、配り率 0〜1 の財が最後でない州×月で予算を超える（(1912) の swPartEngOver1N M 2・S11 1 の型）＝赤。
    /// 対照：0＜ρ̂＜1e-15 の財×盤面 40 以上（試験の中の ρ'）。</summary>
    [Fact]
    public void N9_極小の在庫の財の後でも予算が小さい層の記した金額の和は予算を超えない()
    {
        int rows = 0, part = 0; double worst = 0;
        var rnd = new Random(19132);
        double[] sScale = [1e-18, 4e-17, 8e-17, 1.2e-16, 5e-16], bScale = [1e-18, 5e-17, 1e-16, 2e-16, 1e-15];
        foreach (var z in ZeroBoards(60, 19132))
        {
            int n = z.Bp.Length;
            double sr = z.R.Sum(), capMoney = 0; for (int j = 0; j < n; j++) capMoney += z.Bp[j];
            var S = new double[n]; S[0] = sr / n * sScale[rnd.Next(sScale.Length)];
            var B = z.R.Select(r => r * capMoney / n * bScale[rnd.Next(bScale.Length)]).ToArray();
            var bd = z with { S = S, B = B };
            var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
            var (D, _, _, _, _) = Round(bd, true, sc);
            var (rho, _, _, _) = NewForm(sc, bd);
            if (rho[0] > 0 && rho[0] < 1e-15) part++;
            for (int i = 0; i < bd.R.Length; i++)
            {
                if (!(bd.B[i] > 0)) continue;
                double s = 0;
                for (int j = 0; j < n; j++) s += D[j][i] * bd.Bp[j];
                rows++;
                worst = Math.Max(worst, s / bd.B[i]);
                Assert.True(s <= bd.B[i] * (1 + 1e-12), $"POP {i}：記した金額の和 {s:R}＞予算 {bd.B[i]:R}（比 {s / bd.B[i]:R}・ρ' {rho[0]:R}）");
            }
        }
        _out.WriteLine($"POP の行 {rows}・0＜ρ'＜1e-15 の盤面 {part}・比の最大 {worst:R}");
        Assert.True(part >= 40, $"対照：0＜ρ'＜1e-15 の盤面 {part}");
    }
}
