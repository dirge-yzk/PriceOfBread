using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(1780) c232fx 食の 2 段の段 1 の 2 回目の縛る値（StapleShare2）を、下の端も開いた両側の不動点 p＝C(Rc(p))÷Rc(p) にし、区間ごとの厳密な解で求める形の機構の試験 G1〜G3・G5。
/// 事前登録 measurements/m1780_20261211_prereg_fx.txt。盤面は英国の開幕の首都の州の POP と主食 5 財の市場を借り、2 回目の作業欄（残りの必要 R・買い値・順・市場の必要の和）と
/// POP の残りの予算 B・市場の在庫 S を試験が置いて、StapleShare2 を 1 回だけ呼ぶ（反射）。期待はエンジンの関数を呼ばず、試験の中に書いた Rc(p)・C(X) と参照の二分から書き下す。</summary>
[Collection("Instruments")]
public class StapleTwoSidedTests
{
    readonly ITestOutputHelper _out;
    public StapleTwoSidedTests(ITestOutputHelper o) => _out = o;

    static readonly int[] Staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly Type ScratchT = typeof(EconomyStep).GetNestedType("Scratch", BindingFlags.NonPublic)!;
    static readonly MethodInfo Share = typeof(EconomyStep).GetMethod("StapleShare2", BindingFlags.NonPublic | BindingFlags.Static)!;
    static readonly MethodInfo Want = typeof(EconomyStep).GetMethod("StapleWant2", BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>試験の盤面：POP ごとの残りの必要 R と残りの予算 B（POP の数より短ければ残りの POP は R＝0）・籠の財ごと（安い順）の買い値 Bp・在庫 S・市場の必要の和 Mn。</summary>
    sealed record Board(double[] R, double[] B, double[] Bp, double[] S, double[] Mn);

    sealed class Out
    {
        public double[] Q = [], W = [];
        public long Ledger;
        public int Pops;
        public Region Region = null!;
        public Coefficients Coef = null!;
        public object Sc = null!;
    }

    static World? Cached;

    static T F<T>(object sc, string name) => (T)ScratchT.GetField(name)!.GetValue(sc)!;
    static void SetF(object sc, string name, object v) => ScratchT.GetField(name)!.SetValue(sc, v);

    static Out Run(Board bd)
    {
        bool saved = Instruments.On;
        Instruments.On = false;
        try
        {
            var w = Cached ??= new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;   // 盤面ごとに使う欄は全て置き直す（州の POP・主食 5 財の在庫・作業欄）
            w.Coef.StapleTwoTier = 1; w.Coef.StapleTwoTierStock = 1; w.Coef.StapleTwoTierSpread = 1;
            var r = w.Region;
            int np = r.Pops.Count, ng = r.Markets.Length, n = bd.Bp.Length;
            Assert.True(bd.R.Length <= np, $"盤面の POP {bd.R.Length} が州の POP {np} より多い");
            var sc = Activator.CreateInstance(ScratchT, nonPublic: true)!;
            var fr = new double[np]; var fm = new double[np];
            for (int i = 0; i < np; i++)
            {
                fr[i] = i < bd.R.Length ? bd.R[i] : 0;
                fm[i] = fr[i];   // 丸めの許容 Eps×M（R＞0 の POP は全て 2 回目に入る）
                r.Pops[i].RemainingBudget = i < bd.B.Length ? bd.B[i] : 0;
            }
            var bp = new double[ng]; var mn = new double[ng]; var order = new Good[n];
            for (int j = 0; j < n; j++)
            {
                int id = Staples[j];
                order[j] = r.Goods.First(g => g.Id == id);
                bp[id] = bd.Bp[j]; mn[id] = bd.Mn[j];
                r.Markets[id].Stock = bd.S[j];
            }
            SetF(sc, "F2R", fr); SetF(sc, "F2M", fm); SetF(sc, "F2Q", new double[np]); SetF(sc, "F2W", new double[Math.Max(n, 5)]);
            SetF(sc, "F2Bp", bp); SetF(sc, "F2Mn", mn); SetF(sc, "F2Order", order);
            var costL = new long[CostLedger.Count];
            Share.Invoke(null, [r, w.Coef, sc, bd.Bp[0], n, costL]);
            return new Out { Q = (double[])F<double[]>(sc, "F2Q").Clone(), W = F<double[]>(sc, "F2W").Take(n).ToArray(), Ledger = costL[CostLedger.StapleLedgerPops], Pops = np, Region = r, Coef = w.Coef, Sc = sc };
        }
        finally { Instruments.On = saved; }
    }

    // ---- 試験の中に書いた参照（エンジンの関数を呼ばない）
    /// <summary>縛る値 p の配り：q_i＝min(R_i, B_i÷p)（B_i≦0 は 0・p＝0 は極限の R_i）。</summary>
    static double Rc(Board bd, double p)
    {
        double s = 0;
        for (int i = 0; i < bd.R.Length; i++) if (bd.R[i] > 0 && bd.B[i] > 0) s += p > 0 ? Math.Min(bd.R[i], bd.B[i] / p) : bd.R[i];
        return s;
    }

    /// <summary>量 X を籠の在庫へ安い順に詰めた費用（届かない残りの項を除く）。</summary>
    static double Cost(Board bd, double x)
    {
        double rest = x, c = 0;
        for (int j = 0; j < bd.Bp.Length; j++) { double q = Math.Min(bd.S[j], rest); rest -= q; c += q * bd.Bp[j]; }
        return c;
    }

    static double H(Board bd, double p) { double rc = Rc(bd, p); return p * rc - Cost(bd, rc); }

    /// <summary>参照の二分：h(p)＝p×Rc(p)−C(Rc(p)) の [0, 籠の最も高い買い値] の根（h≧0 の側の端）。</summary>
    static double RefRoot(Board bd)
    {
        double lo = 0, hi = bd.Bp.Max();
        Assert.True(H(bd, hi) >= 0, "参照：上の端で h＜0");
        if (H(bd, 0) >= 0) return 0;
        for (int it = 0; it < 4000; it++)
        {
            double mid = 0.5 * (lo + hi);
            if (!(mid > lo && mid < hi)) break;
            if (H(bd, mid) >= 0) hi = mid; else lo = mid;
        }
        return hi;
    }

    static double[] Mn5 => [0.55, 0.20, 0.25, 0.06, 0.04];

    /// <summary>G2 の盤面：種を固定した擬似乱数で、POP の切れ目 t_i＝B_i÷R_i と在庫の切れ目を散らした盤面（決定論）。</summary>
    static IEnumerable<Board> Boards(int count, int seed)
    {
        var rnd = new Random(seed);
        for (int k = 0; k < count; k++)
        {
            int np = 6 + rnd.Next(7);   // 英国の開幕の首都の州の POP は 13
            var R = new double[np]; var B = new double[np];
            double rt = 0;
            for (int i = 0; i < np; i++)
            {
                R[i] = 0.2 + 2 * rnd.NextDouble();
                B[i] = rnd.Next(8) == 0 ? 0 : R[i] * 1.6 * rnd.NextDouble();
                rt += R[i];
            }
            var bp = new double[5];
            double px = 0.2 + 0.4 * rnd.NextDouble();
            for (int j = 0; j < 5; j++) { bp[j] = px; px += 0.05 + 0.4 * rnd.NextDouble(); }
            var s = new double[5];
            double scale = (0.1 + 1.2 * rnd.NextDouble()) * rt;
            for (int j = 0; j < 5; j++) s[j] = rnd.Next(4) == 0 ? 0 : scale * rnd.NextDouble() / 3;
            yield return new Board(R, B, bp, s, Mn5);
        }
    }

    /// <summary>G2 の追いの盤面（腕の前の反証役の指摘 4）：同じ (R, B) の POP を 2〜3 組（t_i の同値）・最も安い財の在庫 0（長さ 0 の詰めの区間）・偶数の番は 2 番目の財の在庫も 0（決定論）。</summary>
    static IEnumerable<Board> TieBoards(int count, int seed)
    {
        var rnd = new Random(seed);
        for (int k = 0; k < count; k++)
        {
            int groups = 2 + rnd.Next(2);
            var R = new List<double>(); var B = new List<double>();
            double rt = 0;
            for (int g = 0; g < groups; g++)
            {
                double r = 0.3 + 1.5 * rnd.NextDouble(), b = r * 1.2 * rnd.NextDouble();
                int copies = 2 + rnd.Next(2);
                for (int c = 0; c < copies; c++) { R.Add(r); B.Add(b); rt += r; }
            }
            R.Add(1); B.Add(10); rt += 1;   // 縛られない層
            var bp = new double[5];
            double px = 0.3 + 0.3 * rnd.NextDouble();
            for (int j = 0; j < 5; j++) { bp[j] = px; px += 0.05 + 0.4 * rnd.NextDouble(); }
            var s = new double[5];
            double scale = (0.1 + 1.0 * rnd.NextDouble()) * rt;
            for (int j = 1; j < 5; j++) s[j] = k % 2 == 0 && j == 1 ? 0 : scale * (0.2 + rnd.NextDouble()) / 3;
            yield return new Board(R.ToArray(), B.ToArray(), bp, s, Mn5);
        }
    }

    /// <summary>G2（門・厳密な解）：POP の切れ目と在庫の切れ目を散らした 300 の盤面で、エンジンの配り F2Q が参照の二分の根 p で書いた min(R, B÷p) と相対 1e-12 で一致し、
    /// 縛られる POP（F2Q＜R）から読んだ p が p×Rc＝C(Rc) を相対 1e-12 で満たす。
    /// 対照：縛られる POP のある盤面・根が最も安い買い値 bp0 より下の盤面・届かない残り U＞0 の盤面・U＝0 の盤面・POP の切れ目と在庫の切れ目が共に 3 つ以上の盤面が、それぞれ 10 以上。
    /// POP の切れ目を数えない形（μ2）・2 次式のもう一方の根を取る形（μ3）・下の端を bp0 に戻す形（μ1）は赤。</summary>
    [Fact]
    public void G2_区間ごとの厳密な解は不動点を満たし参照の二分と一致する()
    {
        int bound = 0, below = 0, uPos = 0, uZero = 0, rich = 0, n = 0;
        int ties = 0;
        foreach (var bd in Boards(300, 1780).Concat(TieBoards(12, 17801)))
        {
            n++;
            if (n > 300) ties++;
            var o = Run(bd);
            double p = RefRoot(bd);
            double rcRef = Rc(bd, p), sTot = bd.S.Sum();
            int popBreaks = 0;
            for (int i = 0; i < bd.R.Length; i++) if (bd.B[i] > 0 && bd.B[i] / bd.R[i] < bd.Bp[^1]) popBreaks++;
            int fillBreaks = bd.S.Count(x => x > 0);
            if (popBreaks >= 3 && fillBreaks >= 3) rich++;
            if (rcRef > sTot * (1 + 1e-9)) uPos++; else uZero++;
            if (p < bd.Bp[0] * (1 - 1e-9)) below++;
            double rc = 0;
            for (int i = 0; i < bd.R.Length; i++)
            {
                double want = !(bd.B[i] > 0) ? 0 : p > 0 ? Math.Min(bd.R[i], bd.B[i] / p) : bd.R[i];
                Assert.True(Math.Abs(o.Q[i] - want) <= 1e-12 * Math.Max(want, 1e-300) || o.Q[i] == want, $"盤面 {n} POP {i}：F2Q {o.Q[i]:R} ≠ 参照 {want:R}（参照の p {p:R}）");
                rc += o.Q[i];
            }
            for (int i = bd.R.Length; i < o.Pops; i++) Assert.True(o.Q[i] == 0, $"盤面 {n}：R＝0 の POP {i} の F2Q {o.Q[i]}");
            double c = Cost(bd, rc);
            bool any = false;
            for (int i = 0; i < bd.R.Length; i++)
            {
                if (!(bd.B[i] > 0) || !(o.Q[i] < bd.R[i] * (1 - 1e-12))) continue;
                any = true;
                double pe = bd.B[i] / o.Q[i];
                Assert.True(Math.Abs(pe * rc - c) <= 1e-12 * c, $"盤面 {n} POP {i}：p×Rc {pe * rc:R} ≠ C {c:R}");
            }
            if (any) bound++;
        }
        _out.WriteLine($"盤面 {n}（同じ t の盤面 {ties}）・縛られる POP のある盤面 {bound}・根が bp0 より下 {below}・U＞0 {uPos}・U＝0 {uZero}・切れ目が共に 3 以上 {rich}");
        Assert.True(bound >= 10 && below >= 10 && uPos >= 10 && uZero >= 10 && rich >= 10 && ties == 12, $"対照：縛られる {bound}・bp0 より下 {below}・U＞0 {uPos}・U＝0 {uZero}・切れ目 {rich}・同じ t {ties}");
    }

    /// <summary>G1（門・下の端）：在庫のある財（野菜・ジャガイモ・トウモロコシ）が最も安い財（パンと米・在庫 0）の倍より高く、在庫が少なく届かない残り U＞0 で、
    /// bp0 で解いた払う単価 p̃0＝C÷Rc が bp0 を下回る盤面。縛られる POP（F2Q＜R）の払う計画 F2Q×払う単価 C(Rc)÷Rc（U の項を除く）が残りの予算 B に等しい（1e-9・門は払う計画＝中間の量・月の払いの割合は G1m の記録）。
    /// 対照：試験の参照で p̃0＜bp0・bp0 で縛られる POP が 3 つ以上・U＞0。旧の形（bp0 で縛る＝払う計画 B×p̃0÷bp0）は予算を余す＝赤（μ1）。</summary>
    [Fact]
    public void G1_届かない残りが大きく払う単価が最も安い財の値より低い州で縛られる層の払う計画は予算に等しい()
    {
        int n = 0;
        foreach (double f in new[] { 0.02, 0.05, 0.1 })
        {
            double[] R = [1, 1, 1, 1, 1, 1, 1, 1];
            double[] B = [0.1, 0.15, 0.2, 0.3, 10, 10, 10, 10];
            double rt = R.Sum();
            var bd = new Board(R, B, [0.45, 0.45, 0.9, 1.0, 1.1], [0, 0, f * rt, f * rt, f * rt], Mn5);
            double rc0 = Rc(bd, 0.45), pt0 = Cost(bd, rc0) / rc0;
            int bound0 = Enumerable.Range(0, R.Length).Count(i => B[i] < R[i] * 0.45);
            Assert.True(pt0 < 0.45 && bound0 >= 3 && rc0 > bd.S.Sum(), $"対照 f {f}：p̃0 {pt0}・bp0 で縛られる POP {bound0}・Rc0 {rc0}・在庫 {bd.S.Sum()}");
            var o = Run(bd);
            double rc = o.Q.Sum(), pt = Cost(bd, rc) / rc;
            Assert.True(rc > bd.S.Sum(), $"対照 f {f}：U＞0 でない（Rc {rc}）");
            for (int i = 0; i < R.Length; i++)
            {
                if (!(o.Q[i] < R[i] * (1 - 1e-12))) continue;
                n++;
                double plan = o.Q[i] * pt;
                _out.WriteLine($"f {f}：POP {i} 予算 {B[i]:G6}・F2Q {o.Q[i]:G6}・払う単価 {pt:G6}・払う計画 {plan:G8}（旧の形の計画 {B[i] * pt0 / 0.45:G8}）");
                Assert.True(Math.Abs(plan - B[i]) <= 1e-9 * B[i], $"f {f} POP {i}：払う計画 {plan:R} が予算 {B[i]:R} に届かない（余す {B[i] - plan:R}）");
            }
        }
        Assert.True(n >= 3, $"対照：縛られる POP が {n}");
    }

    /// <summary>G3（門・在庫 0）：籠の全ての財の在庫 0（C＝0・払う単価 0）。縛る値は p→0 の極限＝予算のある POP の F2Q は残りの必要 R（予算 0 の POP は 0）・
    /// ΣF2W＝1（1e-12）・全て有限。その後の 2 回目の欲しい量（StapleWant2・財ごと）は有限で負でなく、予算÷買い値を超えない。旧の形（bp0 で縛る）は F2Q＜R＝赤。</summary>
    [Fact]
    public void G3_在庫0の州では予算のある層の配りは残りの必要で全てが有限()
    {
        double[] R = [1, 2, 0.5, 1.5, 1, 3];
        double[] B = [0.1, 0, 5, 0.3, 2, 0.05];
        var bd = new Board(R, B, [0.45, 0.45, 0.9, 1.0, 1.1], [0, 0, 0, 0, 0], Mn5);
        var o = Run(bd);
        for (int i = 0; i < R.Length; i++)
        {
            double want = B[i] > 0 ? R[i] : 0;
            Assert.True(double.IsFinite(o.Q[i]) && o.Q[i] == want, $"POP {i}：F2Q {o.Q[i]:R}（予算 {B[i]}・R {R[i]}）");
        }
        Assert.True(o.W.All(double.IsFinite) && Math.Abs(o.W.Sum() - 1) <= 1e-12, $"ΣF2W {o.W.Sum():R}");
        var val = new double[R.Length]; var valOld = new double[R.Length];
        double mnSum = bd.Mn.Sum();
        for (int j = 0; j < bd.Bp.Length; j++)
        {
            Want.Invoke(null, [o.Region, o.Coef, o.Sc, bd.Bp[j], j, bd.Bp.Length, null]);
            for (int i = 0; i < R.Length; i++)
            {
                double d = o.Region.Pops[i].GoodDemand;
                Assert.True(double.IsFinite(d) && d >= 0 && d <= Math.Max(B[i], 0) / bd.Bp[j] * (1 + 1e-12), $"財 {j} POP {i}：記した需要 {d:R}");
                val[i] += d * bd.Bp[j];
                // 記録の対照（試験の中で書く旧の形）：F2Q＝min(R, B÷bp0)・在庫 0 の F2W＝市場の必要の割合・欲しい量＝min(F2Q×F2W, R, B÷買い値)
                double qOld = B[i] > 0 ? Math.Min(R[i], B[i] / bd.Bp[0]) : 0;
                valOld[i] += (B[i] > 0 ? Math.Min(Math.Min(qOld * bd.Mn[j] / mnSum, R[i]), B[i] / bd.Bp[j]) : 0) * bd.Bp[j];
            }
        }
        // 記録だけ（腕の前の反証役の指摘 1）：財をまたいだ記した需要の金額の和 Σ_j d_j×買い値÷予算（在庫 0 では払いが無く、財ごとの縛り StapleWant2 の afford は同じ予算で効く）
        for (int i = 0; i < R.Length; i++)
            if (B[i] > 0) _out.WriteLine($"記録 POP {i}：予算 {B[i]:G4}・R {R[i]:G4}・記した需要の金額の和÷予算 新 {val[i] / B[i]:G6}・旧の形 {valOld[i] / B[i]:G6}");
    }

    /// <summary>G1m（記録だけ・門にしない・腕の前の反証役の指摘 2）：G1 の向きの盤面（パンと米 在庫 0・値 0.45・野菜 0.9・ジャガイモ 1.0・トウモロコシ 1.1・2 回目の初めの在庫は較正の月の 2 回目の野菜 rcb の f 倍）を
    /// StapleSpreadTests の 1 か月（B5 と同じ道・反射）で回し、不足が残る縛られる組の POP の〈主食に払った額÷置いた貯蓄〉を書く。旧のエンジンでも同じ試験を回して並べる。</summary>
    [Fact]
    public void G1m_記録_G1の向きの盤面を月の道で回した縛られる層の払った額の割合()
    {
        var T = typeof(StapleSpreadTests);
        var month = T.GetMethod("Month", BindingFlags.NonPublic | BindingFlags.Static)!;
        var judged = T.GetMethod("Judged", BindingFlags.NonPublic | BindingFlags.Static)!;
        double[] px = [0.45, 0.45, 0.9, 1.0, 1.1];
        Action<Coefficients> noDebt = c => c.PopDebtDriven = 0;
        double[] big = [0, 0, 1e9, 1e9, 1e9];
        int lines = 0;
        foreach (double f in new[] { 0.02, 0.05, 0.1 })
            foreach (double b in new[] { 0.15, 0.3 })
            {
                var (wa, ra) = ((World, Region))month.Invoke(null, [1.0, big, b, noDebt, null, null, true, px, 1e12, null, false])!;
                var aa = Instruments.F2Of(wa)!;
                double rcb = aa.Got2Good[2];
                var st = new double[5];
                for (int k = 2; k < 5; k++) { int g = Staples[k]; st[k] = (ra.Markets[g].LastSold - aa.Got2Good[k] + f * rcb) / (1 - ra.Goods.First(x => x.Id == g).WearRatePerMonth); }
                var (w, r) = ((World, Region))month.Invoke(null, [1.0, st, b, noDebt, null, null, true, px, 1e12, null, false])!;
                for (int i = 0; i < r.Pops.Count; i++)
                {
                    var p = r.Pops[i];
                    if (!(bool)judged.Invoke(null, [r, i])! || !(p.Size > 1e-6) || !(p.FoodNeed - p.FoodMet > 1e-9 * p.FoodNeed) || i == r.InvestorPopIndex) continue;
                    double spent = 0;
                    for (int k = 0; k < 5; k++) if (r.Markets[Staples[k]].PopBought is { } pb && i < pb.Length) spent += pb[i] * px[k];
                    double sav = b * p.Size;
                    Assert.True(double.IsFinite(spent), $"f {f} b {b} POP {i}：払った額 {spent}");
                    lines++;
                    _out.WriteLine($"記録 f {f:G3}・b {b:G3}・rcb {rcb:G6}：{p.ClassName} 不足 {p.FoodNeed - p.FoodMet:G6}・払った÷貯蓄 {spent / sav:G6}");
                }
            }
        _out.WriteLine($"記録の行 {lines}");
    }

    /// <summary>G5（門・周の数）：G2 の盤面の全てで、StapleShare2 の 1 回が計算量の台帳 StapleLedgerPops に足す数が州の POP の数の 4 倍以内（二分の周を回さない）。</summary>
    [Fact]
    public void G5_縛る値の解は州のPOPの数の小さい定数倍の周で終わる()
    {
        long worst = 0; int n = 0;
        foreach (var bd in Boards(300, 1780))
        {
            var o = Run(bd);
            n++;
            worst = Math.Max(worst, o.Ledger);
            Assert.True(o.Ledger <= 4L * o.Pops, $"盤面 {n}：台帳 {o.Ledger}（POP {o.Pops}）");
        }
        _out.WriteLine($"盤面 {n}・台帳の最大 {worst}");
    }
}
