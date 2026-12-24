using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(848) 線 c69eh：人の居ない POP の口座のお金の相続 R1（<see cref="EmptyPopEstate"/>・旗 EmptyPopEstate は (1517) で焼き込み）の機構の番人。
/// 事前登録 measurements/m848_20261105_prereg_eh.txt §3〜§5。期待は試験が自分で数える：払い手＝試験が置いた人数 0 の POP と、盤面の〈人数 ≦1e-12 で在庫が正〉の POP（試験が自分で選ぶ）・
/// 受け手の比＝試験が読む人数・州の和＝試験が移しの前に数えた和。突然変異の表は measurements/m848_20261105/mutation.txt。</summary>
[Collection("Instruments")]
public class EmptyPopEstateTests
{
    private static MultiNationSim Two(ulong seed)
        => new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: seed) { DiplomacyFrozen = true };

    /// <summary>国庫から 1 人の POP へ置く（重み 1＝人数 0 の POP でも受け取る）。</summary>
    private static void Put(World w, Pop p, double x) => Assert.Equal(x, World.Transfer((w, null), (w, [p], [1.0]), x));

    private static bool Empty(Pop p) => !(p.Size > 1e-12);

    private static long[] Bits(World w)
    {
        var l = new List<long>();
        foreach (var r in w.Regions) foreach (var p in r.Pops) l.Add(BitConverter.DoubleToInt64Bits(p.Savings.Value));
        return l.ToArray();
    }

    /// <summary>州 <paramref name="r"/> の人の居る POP を 2 つ空にして在庫を置く（州に人の居る POP が 2 つ以上残るように選ぶ）。</summary>
    private static (Pop A, Pop B) MakeEmpty(World w, Region r, double xa, double xb)
    {
        var live = r.Pops.Where(p => p.Size > 1e-12).ToList();
        Assert.True(live.Count >= 4, $"州 {r.Name} の人の居る POP が少ない（{live.Count}）");
        var a = live[^1]; var b = live[^2];
        a.Size = 0; b.Size = 0;
        Put(w, a, xa); Put(w, b, xb);
        return (a, b);
    }

    private static Region Pick(World w, int skip = 0) => w.Regions.Where(r => r.Pops.Count(p => p.Size > 1e-12) >= 6).Skip(skip).First();

    [Fact]
    public void 人の居ないPOPの在庫は同じ州の人の居るPOPへ人数の比で移り和は保たれる()
    {
        var sim = Two(1849UL); var w = sim.Nations[0].World;
        var r = Pick(w);
        var (a, b) = MakeEmpty(w, r, 500, 200);
        // 試験が自分で数える：払い手の和（人数 ≦1e-12 で在庫が正）と受け手（人数 ＞1e-12）
        double due = r.Pops.Where(p => Empty(p) && p.Savings.Value > 0).Sum(p => p.Savings.Value);
        Assert.True(due >= 700 - 1e-9);
        var heirs = r.Pops.Where(p => p.Size > 1e-12).ToList();
        var s0 = heirs.Select(p => p.Savings.Value).ToArray();
        double total0 = r.Pops.Sum(p => p.Savings.Value);
        EmptyPopEstate.Step(w);
        foreach (var p in r.Pops.Where(Empty)) Assert.True(Math.Abs(p.Savings.Value) <= 1e-12 || p.Savings.Value < 0, $"人の居ない POP に在庫が残る {p.ClassName} {p.Savings.Value}");
        double got = 0, sizeSum = heirs.Sum(p => p.Size);
        for (int i = 0; i < heirs.Count; i++)
        {
            double d = heirs[i].Savings.Value - s0[i];
            got += d;
            double want = due * heirs[i].Size / sizeSum;   // 人数の比（試験が自分で組む）
            Assert.True(Math.Abs(d - want) <= 1e-9 * Math.Max(1, want), $"人数の比でない {heirs[i].ClassName}：受けた {d}・人数の比 {want}");
        }
        Assert.True(Math.Abs(got - due) <= 1e-9 * due, $"受けた和 {got} ≠ 払い手の和 {due}");
        Assert.True(Math.Abs(r.Pops.Sum(p => p.Savings.Value) - total0) <= 1e-9 * Math.Max(1, Math.Abs(total0)), "州の在庫の和が変わった");
    }

    /// <summary>(848) 事前登録 §11 を (1543) で新しい規則へ書き換え：人数のごく小さい受け手も、受け取りは人数の比から配った額の刻み（数 ulp）の内で、負にならない。
    /// Pop.Distribute は取り分を重みの累計の割合の差で出す＝取り分の誤差は額の数 ulp（途中の小さい受け手の 1 人あたりの比の精度は保たない・measurements/m1543_20261202_prereg_pd.txt 追記その2）。
    /// 受けた額は〈後の貯蓄−前の貯蓄〉で読む＝読みの丸め（貯蓄の桁の ulp）を許しに足す。</summary>
    [Fact]
    public void 人数のごく小さい受け手も受け取りは人数の比から額の刻みの内で負にならない()
    {
        var sim = Two(1855UL); var w = sim.Nations[0].World;
        var r = Pick(w);
        var live = r.Pops.Where(p => p.Size > 1e-12).ToList();
        var e = live[0]; e.Size = 0; Put(w, e, 1234.5678);
        var tiny = live[^1];
        tiny.Size = 1e-10;   // 人数をごく小さく（EmptyPopEstate が最大の受け手を末尾へ入れ替えるので、並びの途中に来る）
        if (tiny.Savings.Value > 0) World.Transfer((w, [tiny]), (w, null, null), tiny.Savings.Value);   // 在庫を 0 の近くへ（受けた額を引き算で読むときの桁落ちを避ける）
        Assert.True(Math.Abs(tiny.Savings.Value) < 1e-9);
        // 試験が自分で数える：払い手の和（人数 ≦1e-12 で在庫が正）と受け手（人数 ＞1e-12）
        double due = r.Pops.Where(p => Empty(p) && p.Savings.Value > 0).Sum(p => p.Savings.Value);
        Assert.True(due >= 1234.5678 - 1e-9);
        var heirs = r.Pops.Where(p => p.Size > 1e-12).ToList();
        Assert.True(heirs.Count >= 5 && heirs.Contains(tiny));   // 対照＝調べる受け手の数
        double sizeSum = heirs.Sum(p => p.Size);
        var s0 = heirs.Select(p => p.Savings.Value).ToArray();
        EmptyPopEstate.Step(w);
        static double Ulp(double x) { x = Math.Abs(x); return Math.BitIncrement(x) - x; }
        double got = 0, tolSum = 0;
        for (int i = 0; i < heirs.Count; i++)
        {
            double s1 = heirs[i].Savings.Value, d = s1 - s0[i];
            double want = due * heirs[i].Size / sizeSum;   // 人数の比（試験が自分で組む）
            double tol = 8 * Ulp(due) + 2 * Ulp(Math.Max(Math.Abs(s0[i]), Math.Abs(s1)));
            Assert.True(d >= 0, $"受け取りが負 {heirs[i].ClassName}：{d:R}");
            Assert.True(Math.Abs(d - want) <= tol, $"受け取りが人数の比から額の刻みの外 {heirs[i].ClassName}：受けた {d:R}・人数の比 {want:R}・許し {tol:R}");
            got += d; tolSum += tol;
        }
        Assert.True(tiny.Savings.Value - s0[heirs.IndexOf(tiny)] > 0, "人数のごく小さい受け手が受けていない");   // 対照＝重みの正の受け手は受ける
        Assert.True(Math.Abs(got - due) <= tolSum, $"受けた和 {got:R} と払い手の和 {due:R} の差が許し {tolSum:R} の外");
    }

    [Fact]
    public void 人の居るPOPからは出ない()
    {
        var sim = Two(1850UL); var w = sim.Nations[0].World;
        MakeEmpty(w, Pick(w), 800, 100);
        MakeEmpty(w, Pick(w, 1), 300, 50);
        var live = new List<(Pop P, double S)>();
        foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.Size > 1e-12) live.Add((p, p.Savings.Value));
        EmptyPopEstate.Step(w);
        foreach (var (p, s) in live) Assert.True(p.Savings.Value >= s, $"人の居る POP から出た {p.ClassName}：{s}→{p.Savings.Value}");
    }

    [Fact]
    public void 州に人の居るPOPが無ければ動かない()
    {
        var sim = Two(1851UL); var w = sim.Nations[0].World;
        var r = Pick(w);
        foreach (var p in r.Pops) p.Size = 0;
        Put(w, r.Pops[0], 400); Put(w, r.Pops[3], 90);
        var before = r.Pops.Select(p => BitConverter.DoubleToInt64Bits(p.Savings.Value)).ToArray();
        EmptyPopEstate.Step(w);
        Assert.Equal(before, r.Pops.Select(p => BitConverter.DoubleToInt64Bits(p.Savings.Value)).ToArray());
    }

    [Fact]
    public void 人数0のPOPが在庫を持たない州は旗1でも1ビットも変わらない()
    {
        var sim = Two(1852UL); var w = sim.Nations[0].World;
        MakeEmpty(w, Pick(w), 500, 200);
        var quiet = w.Regions.Where(r => !r.Pops.Any(p => Empty(p) && p.Savings.Value > 0)).ToList();
        Assert.NotEmpty(quiet);
        var before = quiet.Select(r => r.Pops.Select(p => BitConverter.DoubleToInt64Bits(p.Savings.Value)).ToArray()).ToList();
        EmptyPopEstate.Step(w);
        for (int i = 0; i < quiet.Count; i++)
            Assert.Equal(before[i], quiet[i].Pops.Select(p => BitConverter.DoubleToInt64Bits(p.Savings.Value)).ToArray());
    }

    [Fact]
    public void 別の州へは移らない_州ごとの在庫の和は保たれる()
    {
        var sim = Two(1853UL); var w = sim.Nations[0].World;
        MakeEmpty(w, Pick(w), 600, 0.5);
        MakeEmpty(w, Pick(w, 1), 250, 75);
        MakeEmpty(w, Pick(w, 2), 40, 10);
        var sums = w.Regions.Select(r => r.Pops.Sum(p => p.Savings.Value)).ToArray();
        EmptyPopEstate.Step(w);
        for (int i = 0; i < w.Regions.Count; i++)
        {
            double s = w.Regions[i].Pops.Sum(p => p.Savings.Value);
            Assert.True(Math.Abs(s - sums[i]) <= 1e-9 * Math.Max(1, Math.Abs(sums[i])), $"州 {w.Regions[i].Name} の在庫の和が変わった {sums[i]}→{s}");
        }
    }

    [Fact]
    public void 計器の列は移った額を読み_出と入りが州の中で閉じる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_estate_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Two(1854UL);
        var w = sim.Nations[0].World;
        var r0 = Pick(w);
        try
        {
            sim.StepQuarter(); Instruments.Quarter(sim, 1854UL, 0);   // 四半期 0（台帳を始める）
            MakeEmpty(w, r0, 900, 300);
            foreach (var n in sim.Nations) Instruments.Begin(n.World);   // 月初の登録
            foreach (var n in sim.Nations) EmptyPopEstate.Step(n.World);
            Instruments.Quarter(sim, 1854UL, 1);
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        try
        {
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "cearn_s1854.tsv"));
            Assert.Equal(Instruments.CearnHeaderText, lines[0]);
            var h = lines[0].Split('\t');
            int Ix(string c) => Array.IndexOf(h, c);
            double V(string[] c, string col) => double.Parse(c[Ix(col)], System.Globalization.CultureInfo.InvariantCulture);
            string nation0 = Instruments.NameOf(sim.Nations[0].World);
            double movedAll = 0; bool sawR0 = false;
            foreach (var l in lines.Skip(1))
            {
                var c = l.Split('\t');
                Assert.Equal(h.Length, c.Length);
                if (c[Ix("quarter")] != "1") continue;
                double moved = V(c, "estateMovedPerQuarter"), inn = V(c, "estateInPerQuarter"), due = V(c, "estateDuePerQuarter");
                Assert.True(Math.Abs(inn - moved) <= 1e-9 * Math.Max(1, moved), $"出と入りが州の中で閉じない {c[Ix("region")]}：{moved}・{inn}");
                Assert.True(V(c, "estateOutFromLivePerQuarter") <= 1e-12, "人の居る POP から出た");
                Assert.True(V(c, "estateInToEmptyPerQuarter") <= 1e-12, "人の居ない POP へ入った");
                Assert.True(V(c, "estateRecvPerCapitaSpread") <= 1e-9, $"受けた額÷人数が州の中で 1 本でない {c[Ix("region")]}");
                Assert.True(moved <= due * (1 + 1e-9) + 1e-12, $"移した額がその月の人の居ない在庫を超える {c[Ix("region")]}：{moved}＞{due}");
                movedAll += moved;
                if (c[Ix("region")] == r0.Name && c[Ix("nation")] == nation0) { sawR0 = true; Assert.True(moved >= 1200 - 1e-6, $"置いた在庫が移っていない {moved}"); }
            }
            Assert.True(sawR0);
            Assert.True(movedAll > 0);
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    // ---- 荷の代金の取り置き（人の居ない口座は、相続の前に今月返す荷の代金を残す） ----
    /// <summary>盤：売り手の港 1 つ・買い手の州 1 つ。買い手の州の口座 1 つ（商人か、ほかの層）に貯蓄と借りを置き、相続の段→清算を 1 回通す。</summary>
    private sealed class BillBoard : IDisposable
    {
        private readonly string _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_bill_" + Guid.NewGuid().ToString("N"));
        public readonly MultiNationSim Sim; public readonly Region R; public readonly World W; public readonly Pop P; private readonly Action _fill;
        public Instruments.CearnAcc A => Instruments.CearnAccOf(R)!;
        public BillBoard(bool merchant, bool empty)
        {
            Instruments.Configure(_dir, "*");
            (Sim, R, _fill) = BillBlockedColumnsTests.ImportBoard();
            W = Sim.Nations.First(n => n.World.Regions.Contains(R)).World;
            foreach (var n in Sim.Nations) foreach (var r in n.World.Regions) foreach (var p in r.Pops) { p.Debt = new MoneyStock(0); p.SetSavings(p.Size > 1e-6 ? 1e4 : 0); }
            P = merchant ? R.Pops[R.MerchantPopIndex] : R.Pops.First(p => p.Size > 1e-6 && !ReferenceEquals(p, R.MerchantPop));
            if (empty) P.Size = 0;
        }
        /// <summary>相続の段。返り値＝人の居る層が受けた和。</summary>
        public double Estate()
        {
            double Live() => R.Pops.Where(p => p.Size > 1e-12).Sum(p => p.Savings.Value);
            double before = Live(), money = W.BaseMoney.Value, loans = W.Bank!.HouseholdLoans.Value, debt = P.Debt.Value;
            A.Clear();
            EmptyPopEstate.Step(W);
            Assert.True(Math.Abs(W.BaseMoney.Value - money) <= 1e-9 * Math.Max(1, Math.Abs(money)), $"相続の段で基礎貨幣が動いた {money}→{W.BaseMoney.Value}");
            Assert.Equal(loans, W.Bank.HouseholdLoans.Value); Assert.Equal(debt, P.Debt.Value);   // 相続の段は貸し借りに触れない
            return Live() - before;
        }
        /// <summary>清算 1 回。基礎貨幣は国の外との出入りの分だけ動き、家計の貸しは借りの和と同じだけ動く。</summary>
        public void Clear()
        {
            double Debts() => W.AllPops().Sum(p => p.Debt.Value);
            double Money() => (W.BaseMoney - W.CumulativeTradeFlow - W.CumulativeGoldMinted - W.CumulativeFiatIssued).Value;
            double gap = W.Bank!.HouseholdLoans.Value - Debts(), money = Money();
            _fill(); Sim.Market.Step(Sim.Nations, Sim.Coef);
            Assert.True(Math.Abs(W.Bank.HouseholdLoans.Value - Debts() - gap) <= 1e-7, "家計の貸しと借りの和がずれた");
            Assert.True(Math.Abs(Money() - money) <= 1e-7 * Math.Max(1, Math.Abs(money)), $"清算で基礎貨幣が湧くか消えた {money}→{Money()}");
        }
        public void Dispose() { Instruments.Configure(null, null); try { System.IO.Directory.Delete(_dir, true); } catch { } }
    }

    /// <summary>設計 §4 の盤。貯蓄・借り → 相続で渡る額・口座に残る額・清算の頭で返す額・荷の枠（−1＝上限なし）。期待は手で計算した数。</summary>
    [Theory]
    [InlineData(10, 0, 10, 0, 0, -1)]
    [InlineData(10, 6, 4, 6, 6, -1)]
    [InlineData(4, 10, 0, 4, 4, 4)]
    [InlineData(0, 10, 0, 0, 0, 0)]
    [InlineData(-2, 10, 0, -2, 0, 0)]
    public void 人の居ない商人の口座は荷の代金を取り置き_次の清算の頭で返す(double savings, double debt, double heirs, double kept, double repaid, double frame)
    {
        using var b = new BillBoard(merchant: true, empty: true);
        b.P.Debt = new MoneyStock(debt); b.P.SetSavings(savings);
        Assert.Equal(heirs, b.Estate(), 6);
        Assert.Equal(kept, b.P.Savings.Value);
        Assert.Equal(heirs, b.A.EstDue, 9); Assert.Equal(heirs, b.A.EstMoved, 9);   // 計器が自分で数えた〈移るはずの額〉も同じ
        b.Clear();
        Assert.Equal(repaid, b.A.EstDebtSettled, 9);
        Assert.Equal(frame < 0 ? double.PositiveInfinity : frame, b.A.ImpBudget);
        double bill = b.P.Debt.Value - (debt - repaid);   // この清算で新しく切った手形
        if (frame < 0) Assert.True(bill > 10, $"枠が上限なしなのに荷が入らない（手形 {bill}）");
        else Assert.InRange(bill, 0, frame + 1e-9);
        if (frame > 0) Assert.True(bill > 0, "枠が在るのに荷が入らない");
    }

    [Fact]
    public void 貯蓄の無い月の次に稼ぎが入れば返し_その額だけ荷の枠が開く()
    {
        using var b = new BillBoard(merchant: true, empty: true);
        b.P.Debt = new MoneyStock(10); b.P.SetSavings(0);
        b.Estate(); b.Clear();
        Assert.Equal(10, b.P.Debt.Value); Assert.Equal(0, b.A.ImpBudget);   // 返せない月は荷 0
        b.P.SetSavings(3);   // 次の月の稼ぎ
        Assert.Equal(0, b.Estate(), 9);
        b.Clear();
        Assert.Equal(3, b.A.EstDebtSettled, 9); Assert.Equal(3, b.A.ImpBudget);
        Assert.InRange(b.P.Debt.Value, 7 + 1e-9, 10 + 1e-9);   // 7 残り、新しい手形は枠の 3 まで＝借りは増えない
    }

    [Fact]
    public void 人の居る商人の口座には相続の段が触れない()
    {
        using var b = new BillBoard(merchant: true, empty: false);
        b.P.Debt = new MoneyStock(6); b.P.SetSavings(10);
        Assert.Equal(0, b.Estate()); Assert.Equal(10, b.P.Savings.Value); Assert.Equal(6, b.P.Debt.Value);
        b.Clear();
        Assert.Equal(0, b.A.EstDebtSettled); Assert.True(double.IsPositiveInfinity(b.A.ImpBudget));
    }

    [Fact]
    public void 商人でない人の居ない層も同じ式で借りを取り置く()
    {
        using var b = new BillBoard(merchant: false, empty: true);
        b.P.Debt = new MoneyStock(6); b.P.SetSavings(10);
        Assert.Equal(4, b.Estate(), 6); Assert.Equal(6, b.P.Savings.Value);
        b.Clear();
        Assert.Equal(6, b.A.EstDebtSettled, 9); Assert.Equal(0, b.P.Debt.Value);
    }

    /// <summary>借りが貯蓄より多い口座は 0 を配る（負の額を配らない）＝同じ州のほかの空の口座が配る額を削らない（借りの全額を引いて負の額も足すと、和が負になって誰も受け取らない）。</summary>
    [Fact]
    public void 借りの多い空の口座は同じ州のほかの空の口座の配る額を削らない()
    {
        using var b = new BillBoard(merchant: true, empty: true);
        var other = b.R.Pops.First(p => p.Size > 1e-6 && !ReferenceEquals(p, b.P)); other.Size = 0;
        b.P.Debt = new MoneyStock(30); b.P.SetSavings(4); other.Debt = new MoneyStock(0); other.SetSavings(10);
        Assert.Equal(10, b.Estate(), 6);
        Assert.Equal(4, b.P.Savings.Value); Assert.Equal(0, other.Savings.Value);
    }

    /// <summary>貯蓄−(貯蓄−借り) は端数で借りを 1 目盛り下回りうる。下回ると、返し切ったはずの口座に塵の借りが残り、次の荷の枠が〈上限なし〉でなく〈今返した額〉になる。</summary>
    [Fact]
    public void 取り置きは端数でも借りを下回らず_返し切った口座の枠は上限なし()
    {
        using var b = new BillBoard(merchant: true, empty: true);
        int low = 0, i = 0; double s0 = 0, d0 = 0;
        for (double s = 1.1; i < 400; i++, s *= 1.013)
        {
            double d = s * (0.013 + 0.0011 * (i % 97));
            if (s - (s - d) < d) { low++; (s0, d0) = (s, d); }
            b.P.Debt = new MoneyStock(d); b.P.SetSavings(s);
            EmptyPopEstate.Step(b.W);
            Assert.True(b.P.Savings.Value >= d && b.P.Savings.Value <= d + 2 * (Math.BitIncrement(s) - s), $"貯蓄 {s:R} 借り {d:R}：残り {b.P.Savings.Value:R}");
        }
        Assert.True(low > 50, $"引き算の端数で下回る組が {low}＝盤が問いを立てていない");
        b.P.Debt = new MoneyStock(d0); b.P.SetSavings(s0);
        b.Estate(); b.Clear();
        Assert.True(double.IsPositiveInfinity(b.A.ImpBudget), $"返し切ったのに枠が {b.A.ImpBudget}");
        Assert.Equal(0, b.A.BillBlocked);
    }

    /// <summary>月の順：相続の段 → 清算。荷の動き始める 5 か月目まで本体の月を通すと、清算が取り置きを使い切っている＝人の居ない商人の口座は、借り（この月の清算で切った手形）だけを持ち、貯蓄は残らない。
    /// 相続の段を清算の後へ動かすと、その手形の分が取り置かれて貯蓄に残る。</summary>
    [Fact]
    public void 月の中では相続の段が清算の前に来て_取り置きはその月の清算が使う()
    {
        var sim = Two(1856UL);
        var picks = new List<(Region R, Pop M)>();
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
            if (r.MerchantPop is { } m && r.Pops.Count(p => p.Size > 1e-6) >= 4) { r.Pops.First(p => p.Size > 1e-6 && !ReferenceEquals(p, m)).Size += m.Size; m.Size = 0; picks.Add((r, m)); }   // 人は同じ州のほかの層へ（人口の保存）
        for (int d = 0; d < 5 * Calendar.DaysPerMonth; d++) sim.StepDay();
        var seen = picks.Where(x => Empty(x.M) && x.M.Debt.Value > 1e-6).ToList();
        Assert.True(seen.Count >= 3, $"手形を切った人の居ない商人の州が {seen.Count}");
        foreach (var (r, m) in seen) Assert.True(m.Savings.Value <= 1e-9 * m.Debt.Value, $"{r.Name}：貯蓄 {m.Savings.Value}・手形 {m.Debt.Value}");
    }
}
