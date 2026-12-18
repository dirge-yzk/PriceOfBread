using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(2036) c296pg 計器 prodguard_s（根の 1 の番人）の試験（事前登録 measurements/m2036_20261218_prereg_pg.txt の [3]）。
/// 盤面は試験の中で置く（t1_probe2 の Board1＝製材→家具・Board2＝石炭→電力→家具）。期待は市場の公の欄（LastProduced・LastSold・Price）と作り手の公の欄から手で組む＝計器の式を呼ばない。
/// 探りの 0.5104 などの数は固定しない（1−√r0 は盤から試験の中で出す）。値段は固定（EconomyStep.Run だけを回し値段の歩は回さない）。
/// 突然変異 M1〜M6 で赤（台本 scripts/instruments/c298pg/mut.sh）。M6（ProdGuardMarket を p2 でも呼ぶ）は盤に食の財が要る＝Board3（米→家具）の G8 が捕まえる（(2044) c298pg）。</summary>
[Collection("Instruments")]
public class ProdGuardInstrumentTests
{
    private readonly ITestOutputHelper _out;
    public ProdGuardInstrumentTests(ITestOutputHelper o) { _out = o; }

    private const int X = Catalog.LumberId, Y = Catalog.FurnitureId, L = Catalog.LaborId, COAL = Catalog.CoalId, E = Catalog.ElectricityId;
    // 計器の積みの列（ProdGuardRaw の並び＝表の見出しの months 以降）
    private const int cMonths = 0, cMade = 1, cOver = 2, cUnder = 3, cUse = 4, cGot = 5, cShort = 6, cUnused = 7, cRet = 8, cNegRet = 9, cRetTie = 10, cTrickle = 11, cOrderDiff = 12, cBookDiff = 13, cBookQ = 14, cW1Sold = 15, cW1Prev = 16, cW1Over = 17;

    private sealed class Board
    {
        public Region R = null!;
        public World W = null!;
        public Producer PL = null!, PX = null!, PY = null!, PZ = null!;
        public double Qx, Ql, Qz;
        double[] _prev = new double[18];
        /// <summary>1 か月回し、その月の計器の増分（18 列）を返す。</summary>
        public double[] Step()
        {
            EconomyStep.Run(R, W.Coef, 1.0, null, W);
            var cur = Instruments.ProdGuardRaw(W, R);
            var d = new double[18];
            for (int i = 0; i < 18; i++) d[i] = cur[i] - _prev[i];
            _prev = cur;
            return d;
        }
    }

    private static Good Gd(int id)
    {
        var d = Catalog.Goods[id];
        return new Good { Id = id, Name = d.Name, Tier = d.Tier, BaseNeed = d.BaseNeed, RefPrice = 1.0, Elasticity = d.Elasticity, WearRatePerMonth = d.WearRatePerMonth, NonTradeable = d.NonTradeable, Nutrition = d.Nutrition > 0 ? d.Nutrition : 0, GrainChain = d.GrainChain };
    }

    private static Market[] Markets()
    {
        int n = Catalog.Goods.Length;
        var m = new Market[n];
        for (int i = 0; i < n; i++) m[i] = new Market { Price = 1.0, Stock = 0, TargetStock = 1 };
        return m;
    }

    private static Board Board1(double xProd, double yProd = 1.0, double qx = 1.0, double ql = 0.5)
    {
        var mk = Markets();
        mk[Y].Price = 10.0;
        var worker = new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 1000, Savings = new MoneyStock(1e6) };
        var capi = new Pop { ClassId = 3, ClassName = "資本家", IsUrban = true, Size = 20, Savings = new MoneyStock(1e6) };
        var peas = new Pop { ClassId = 1, ClassName = "農民", IsUrban = false, Size = 100, Savings = new MoneyStock(1e5) };
        var pl = new Producer { GoodId = L, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 0 };
        var px = new Producer { GoodId = X, Productivity = xProd, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 100 * xProd };
        var py = new Producer { GoodId = Y, Productivity = yProd, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 20 * yProd * 0.5, Inputs = [new Input(X, qx), new Input(L, ql)] };
        var r = new Region { Id = 0, Name = "盤1", Goods = [Gd(X), Gd(Y), Gd(L)], Pops = [worker, capi, peas], Producers = [pl, px, py], Markets = mk };
        return new Board { R = r, W = new World([r], new Coefficients()), PL = pl, PX = px, PY = py, Qx = qx, Ql = ql };
    }

    private static Board Board2(double cProd, double eProd, double zProd)
    {
        var mk = Markets();
        mk[Y].Price = 10.0; mk[E].Price = 3.0;
        var worker = new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 1000, Savings = new MoneyStock(1e6) };
        var capi = new Pop { ClassId = 3, ClassName = "資本家", IsUrban = true, Size = 20, Savings = new MoneyStock(1e6) };
        var peas = new Pop { ClassId = 1, ClassName = "農民", IsUrban = false, Size = 100, Savings = new MoneyStock(1e5) };
        var capi2 = new Pop { ClassId = 3, ClassName = "資本家2", IsUrban = true, Size = 20, Savings = new MoneyStock(1e6) };
        var pl = new Producer { GoodId = L, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default };
        var pc = new Producer { GoodId = COAL, Productivity = cProd, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 100 * cProd };
        var pe = new Producer { GoodId = E, Productivity = eProd, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 20 * eProd * 0.5, Inputs = [new Input(COAL, 0.42), new Input(L, 0.5)] };
        var pz = new Producer { GoodId = Y, Productivity = zProd, MarginalCost = 0.1, LaborPopIndex = 3, OwnerPopIndex = 3, RentShare = default, Output = 20 * zProd * 0.5, Inputs = [new Input(E, 0.5)] };
        var r = new Region { Discovered = Enumerable.Repeat(true, 4096).ToArray(), Id = 0, Name = "盤2", Goods = [Gd(COAL), Gd(E), Gd(Y), Gd(L)], Pops = [worker, capi, peas, capi2], Producers = [pl, pc, pe, pz], Markets = mk };
        return new Board { R = r, W = new World([r], new Coefficients()), PL = pl, PX = pc, PY = pe, PZ = pz, Qx = 0.42, Ql = 0.5, Qz = 0.5 };
    }

    private const int RICE = Catalog.RiceId;
    /// <summary>(2044) 食の財を投入に持つ盤：米（主食・籠に入る）を作る PX と、米だけを投入（量 qx）に持つ家具の PY。家計が米を買うので 1 回目の後に 2 回目の p2 が米を訪れる。労働を投入に持たせない＝PY.LastInputFill＝米の 1 回目の配り率。</summary>
    private static Board Board3(double xProd, double qx = 0.5)
    {
        var mk = Markets();
        mk[Y].Price = 10.0;
        var worker = new Pop { ClassId = 2, ClassName = "労働者", IsUrban = true, Size = 1000, Savings = new MoneyStock(1e6) };
        var capi = new Pop { ClassId = 3, ClassName = "資本家", IsUrban = true, Size = 20, Savings = new MoneyStock(1e6) };
        var peas = new Pop { ClassId = 1, ClassName = "農民", IsUrban = false, Size = 100, Savings = new MoneyStock(1e5) };
        var pl = new Producer { GoodId = L, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 0 };
        var px = new Producer { GoodId = RICE, Productivity = xProd, MarginalCost = 0.1, LaborPopIndex = 2, OwnerPopIndex = 2, RentShare = default, Output = 100 * xProd };
        var py = new Producer { GoodId = Y, Productivity = 1.0, MarginalCost = 0.1, LaborPopIndex = 1, OwnerPopIndex = 1, RentShare = default, Output = 10.0, Inputs = [new Input(RICE, qx)] };
        var r = new Region { Discovered = Enumerable.Repeat(true, 4096).ToArray(), Id = 0, Name = "盤3", Goods = [Gd(RICE), Gd(Y), Gd(L)], Pops = [worker, capi, peas], Producers = [pl, px, py], Markets = mk };
        return new Board { R = r, W = new World([r], new Coefficients()), PL = pl, PX = px, PY = py, Qx = qx, Ql = 0 };
    }

    private static void WithInstruments(Action body)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_pg_" + Guid.NewGuid().ToString("N"));
        try { Instruments.Configure(dir, "*"); Instruments.SelectTables("prodguard_s"); body(); }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    private static double Cover(Board b)   // 家具の賄える量＝min(製材の LastSold÷量, 労働力の LastSold÷量)（市場の公の欄から）
        => Math.Min(b.R.Markets[X].LastSold / b.Qx, b.R.Markets[L].LastSold / b.Ql);

    [Fact]
    public void G1_Board1_SteadyShort_OverEqualsOneMinusSqrtR0()
    {
        WithInstruments(() =>
        {
            foreach (double xProd in new[] { 0.05, 0.1, 0.16 })
            {
                var b = Board1(xProd);
                double sOver = 0, sMadeY = 0, sOverExp = 0, sMade = 0, sMadeExp = 0, sShort = 0, sShortExp = 0, sUnder = 0, sUnused = 0, sRet = 0, sNeg = 0, sTie = 0;
                for (int t = 0; t < 300; t++)
                {
                    var d = b.Step();
                    if (t < 240) continue;
                    var mk = b.R.Markets;
                    Assert.True(mk[X].LastRation.Value < 1.0, "前提が崩れた：製材の配り率が 1 未満でない");
                    double lpY = mk[Y].LastProduced, pY = mk[Y].Price;
                    sOver += d[cOver]; sOverExp += pY * Math.Max(0, lpY - Cover(b)); sMadeY += pY * lpY;
                    sMade += d[cMade]; sMadeExp += mk[X].Price * mk[X].LastProduced + pY * lpY + mk[L].Price * mk[L].LastProduced;
                    sShort += d[cShort]; sShortExp += mk[X].Price * (lpY * b.Qx - mk[X].LastSold);
                    sUnder += d[cUnder]; sUnused += d[cUnused]; sRet += d[cRet]; sNeg += d[cNegRet]; sTie += d[cRetTie];
                }
                double r0 = b.PX.Output / (b.PY.Capacity * EconomyStep.InventoryAdjust(b.R, Y, b.W.Coef) * b.Qx);
                double want = 1 - Math.Sqrt(r0);
                _out.WriteLine($"x{xProd}: over/madeY={sOver / sMadeY:F5} 1-sqrt(r0)={want:F5} madeV={sMade:G8} short={sShort:G8}");
                Assert.True(sOverExp > 0);
                Assert.True(Math.Abs(sOver - sOverExp) <= 1e-9 * sOverExp, "overV が公の欄の手の計算と合わない");
                Assert.Equal(want, sOver / sMadeY, 4);
                Assert.True(Math.Abs(sMade - sMadeExp) <= 1e-12 * sMadeExp, "madeV が 値段×LastProduced の和と合わない");
                Assert.True(sShortExp > 0 && Math.Abs(sShort - sShortExp) <= 1e-9 * sShortExp, "inShortV が手の計算と合わない");
                Assert.Equal(0.0, sUnder); Assert.Equal(0.0, sUnused); Assert.Equal(0.0, sRet); Assert.Equal(0.0, sNeg);
                // 戻しの帳が空の今の基線：retTieV＝Σ p×|届いた−使った−戻し|＝足りない投入そのもの（戻しが無いので）。線 B の後に戻しが入れば 0 になる。
                Assert.True(Math.Abs(sTie - sShort) <= 1e-9 * sShort, $"retTieV {sTie:G8} は inShortV {sShort:G8} と同じのはず");
            }
        });
    }

    [Fact]
    public void G2_Board1_MadeBookTiesLastProduced()
    {
        WithInstruments(() =>
        {
            var b = Board1(0.1);
            for (int t = 0; t < 120; t++) b.Step();
            var q = Instruments.ProdGuardRaw(b.W, b.R);
            Assert.True(q[cBookQ] > 0 && q[cMonths] == 120);
            Assert.True(q[cBookDiff] / q[cBookQ] <= 1e-12, $"帳の合い {q[cBookDiff] / q[cBookQ]:G3}");
            // 盤の産出が 0 でないこと（何も作らずに緑になる形を避ける）
            Assert.True(b.R.Markets[Y].LastProduced > 0 && b.R.Markets[X].LastProduced > 0);
        });
    }

    [Fact]
    public void G3_Board2_Wear1_SoldWithoutCarriedStock()
    {
        WithInstruments(() =>
        {
            var b = Board2(0.1, 0.5, 0.5);
            int soldMonths = 0; double prevSum = 0;
            var w1 = b.R.Goods.Where(g => g.WearRatePerMonth >= 1).Select(g => g.Id).ToArray();
            Assert.Contains(E, w1); Assert.Contains(L, w1);
            for (int t = 0; t < 120; t++)
            {
                b.Step();
                foreach (int g in w1) { var m = b.R.Markets[g]; prevSum += m.PrevStock; if (m.LastSold > 1e-9) soldMonths++; }
            }
            var q = Instruments.ProdGuardRaw(b.W, b.R);
            Assert.Equal(0.0, prevSum);
            Assert.Equal(0.0, q[cW1Prev]);
            Assert.True(q[cW1Sold] > 0 && soldMonths > 0, "前提が崩れた：傷み 1 の財が売れていない");
            Assert.Equal((double)soldMonths, q[cW1Over]);
        });
    }

    [Fact]
    public void G4_Guard_DoesNotChangeWorld()
    {
        long[] Run(bool on)
        {
            var o = new List<long>();
            Action body = () =>
            {
                var b = Board1(0.1);
                for (int t = 0; t < 24; t++) b.Step();
                foreach (var m in b.R.Markets) { o.Add(BitConverter.DoubleToInt64Bits(m.Stock)); o.Add(BitConverter.DoubleToInt64Bits(m.Price)); }
                foreach (var p in b.R.Pops) o.Add(BitConverter.DoubleToInt64Bits(p.Savings.Value));
                foreach (var p in b.R.Producers) o.Add(BitConverter.DoubleToInt64Bits(p.Output));
                o.Add((long)Instruments.ProdGuardRaw(b.W, b.R)[cMonths]);
            };
            if (on) WithInstruments(body); else { Instruments.SelectTables(null); Instruments.Configure(null, null); body(); }
            return o.ToArray();
        }
        var a = Run(true); var c = Run(false);
        Assert.Equal(24, a[^1]); Assert.Equal(0, c[^1]);
        Assert.Equal(a[..^1], c[..^1]);
    }

    [Fact]
    public void G5_Guard_OrderReadMatchesInputNeed()
    {
        WithInstruments(() =>
        {
            foreach (var b in new[] { Board1(0.1), Board2(0.1, 0.5, 0.5) })
            {
                double orders = 0;
                for (int t = 0; t < 60; t++)
                {
                    b.Step();
                    foreach (var s in b.R.Producers) foreach (var inp in s.Inputs) orders += s.Output * inp.QtyPerOutput;
                }
                var q = Instruments.ProdGuardRaw(b.W, b.R);
                Assert.True(orders > 0);
                Assert.True(q[cOrderDiff] / orders <= 1e-12, $"注文の読みのずれ {q[cOrderDiff] / orders:G3}");
            }
        });
    }

    [Fact]
    public void G6_Board1_StepFallAndRise()
    {
        WithInstruments(() =>
        {
            var b = Board1(0.1);
            int t = 0; int fall = 150, rise = 180, end = 240;
            for (; t < end; t++)
            {
                if (t == fall) b.PX.Productivity = 0.05;
                if (t == rise) b.PX.Productivity = 0.16;
                var d = b.Step();
                var mk = b.R.Markets;
                double lpY = mk[Y].LastProduced, pY = mk[Y].Price, scale = pY * lpY + 1e-9;
                double expOver = pY * Math.Max(0, lpY - Cover(b)), expShort = mk[X].Price * (lpY * b.Qx - mk[X].LastSold);
                Assert.Equal(0.0, d[cUnder]);
                Assert.True(Math.Abs(d[cOver] - expOver) <= 1e-9 * scale, $"t={t} overV {d[cOver]:G6} 手 {expOver:G6}");
                Assert.True(Math.Abs(d[cShort] - expShort) <= 1e-9 * scale + 1e-9 * Math.Abs(expShort), $"t={t} inShortV {d[cShort]:G6} 手 {expShort:G6}");
                if ((t >= fall - 3 && t < fall + 3) || (t >= rise - 3 && t < rise + 3))
                    _out.WriteLine($"t={t}: overV={d[cOver]:G6} underV={d[cUnder]:G6} inShortV={d[cShort]:G6} 作った={lpY:G6} 賄える={Cover(b):G6}");
            }
        });
    }

    [Fact]
    public void G7_Guard_SyntheticHigh2()
    {
        // 1 州・作り手 1 つ（計画 10・投入 X 量 1.0 と L 量 0.5）に番人の口を合成の値で呼ぶ。配る比は X が 0.6・L が 1.0。値段は 産出 10・X 2・L 1。
        const double plan = 10, qx = 1.0, ql = 0.5, rx = 0.6, rl = 1.0, pY = 10, pX = 2, pL = 1;
        (double[] q, double[] raw) Case(double made, Func<double, double, (double, double)> ret)
        {
            double[] result = [];
            WithInstruments(() =>
            {
                var mk = Markets(); mk[Y].Price = pY; mk[X].Price = pX; mk[L].Price = pL;
                var s = new Producer { GoodId = Y, Productivity = 1.0, MarginalCost = 0.1, Output = plan, Inputs = [new Input(X, qx), new Input(L, ql)] };
                var r = new Region { Id = 0, Name = "合成", Goods = [Gd(X), Gd(Y), Gd(L)], Pops = [], Producers = [s], Markets = mk };
                var w = new World([r], new Coefficients());
                Instruments.ProdGuardMade(w, r, s, made);
                Instruments.ProdGuardMarket(w, r, X, plan * qx, 0, rx);
                Instruments.ProdGuardMarket(w, r, L, plan * ql, 0, rl);
                double gotX = plan * qx * rx, gotL = plan * ql * rl;
                var (bx, bl) = ret(gotX - made * qx, gotL - made * ql);
                if (bx != 0) Instruments.ProdGuardBack(w, r, s, X, bx);
                if (bl != 0) Instruments.ProdGuardBack(w, r, s, L, bl);
                Instruments.ProdGuardClose(w, r);
                result = Instruments.ProdGuardRaw(w, r);
            });
            return (result, result);
        }
        // (1) 作った＝計画×0.6・戻し＝届いた−作った×量
        var c1 = Case(plan * 0.6, (x, l) => (x, l)).q;
        Assert.Equal(0.0, c1[cOver]); Assert.Equal(0.0, c1[cUnder]); Assert.Equal(0.0, c1[cShort]); Assert.Equal(0.0, c1[cNegRet]); Assert.Equal(0.0, c1[cRetTie], 9);
        Assert.True(c1[cUnused] > 0); Assert.Equal(c1[cUnused], c1[cRet], 9);
        // (2) 作った＝計画×0.8（落ちる月）
        var c2 = Case(plan * 0.8, (x, l) => (x, l)).q;
        Assert.True(c2[cOver] > 0 && c2[cShort] > 0 && c2[cNegRet] > 0); Assert.Equal(0.0, c2[cRetTie], 9);
        // (3) 作った＝計画×0.4（上がる月）
        var c3 = Case(plan * 0.4, (x, l) => (x, l)).q;
        Assert.True(c3[cUnder] > 0); Assert.Equal(0.0, c3[cOver]);
        // (4) 作った＝計画のまま・戻し＝届いた−計画×0.6×量
        var c4 = Case(plan, (x, l) => (plan * qx * rx - plan * 0.6 * qx, plan * ql * rl - plan * 0.6 * ql)).q;
        Assert.True(c4[cOver] > 0 && c4[cRetTie] > 0);
        // (5) 作った＝計画×0.6・戻し 0（戻し忘れ）
        var c5 = Case(plan * 0.6, (x, l) => (0, 0)).q;
        Assert.True(c5[cRetTie] > 0); Assert.Equal(0.0, c5[cOver]);
        // 値の確かめ（手の計算）：(2) 作り過ぎ＝pY×(8−6)・足りない投入 X＝pX×(8×1.0−6)
        Assert.Equal(pY * 2.0, c2[cOver], 9); Assert.Equal(pX * 2.0, c2[cShort], 9);
        Assert.Equal(pY * 2.0, c3[cUnder], 9);
    }

    /// <summary>(2044) 食の財を投入に持つ作り手：足りない投入 inShortV は 1 回目の配り率（PY.LastInputFill）で組んだ手の値と一致し、2 回目（p2）の配り率を混ぜない。M6（ProdGuardMarket を p2 でも呼ぶ）で赤。</summary>
    [Fact]
    public void G8_Board3_FoodInput_ShortUsesFirstPassRatio()
    {
        WithInstruments(() =>
        {
            foreach (double xProd in new[] { 0.05, 0.1 })
            {
                var b = Board3(xProd);
                double sShort = 0, sExp = 0, sExpWrong = 0; int n = 0;
                for (int t = 0; t < 240; t++)
                {
                    var d = b.Step();
                    if (t < 200) continue;
                    var mk = b.R.Markets;
                    double rho1 = b.PY.LastInputFill, rhoAll = mk[RICE].LastRation.Value;
                    Assert.True(rho1 > 0 && rho1 < 1.0, $"前提が崩れた：米の 1 回目の配り率 {rho1} が (0,1) でない");
                    Assert.True(Math.Abs(rhoAll - rho1) > 1e-6, $"前提が崩れた：米の合算の配り率 {rhoAll} が 1 回目 {rho1} と同じ＝p2 が米を訪れていない");
                    double pR = mk[RICE].Price, lpY = mk[Y].LastProduced;
                    double exp = pR * Math.Max(0, lpY * b.Qx - b.PY.Output * b.Qx * rho1);
                    double wrong = pR * Math.Max(0, lpY * b.Qx - b.PY.Output * b.Qx * rhoAll);
                    Assert.True(Math.Abs(d[cShort] - exp) <= 1e-9 * (1 + exp), $"月 {t}：inShortV {d[cShort]:G10} が 1 回目の配り率の手の値 {exp:G10} と合わない");
                    sShort += d[cShort]; sExp += exp; sExpWrong += wrong; n++;
                }
                _out.WriteLine($"x{xProd}: short={sShort:G8} exp={sExp:G8} wrong(合算)={sExpWrong:G8} months={n}");
                Assert.Equal(40, n);
                Assert.True(sExp > 0);
                Assert.True(Math.Abs(sExp - sExpWrong) > 1e-3 * sExp, "対照が効かない：合算の配り率で組んだ値が 1 回目の値と同じ");
            }
            // 世界を変えない（G4 の Board3 版）：計器あり・なしで 24 か月のビットが一致する
        });
        long[] Run(bool on)
        {
            var o = new List<long>();
            Action body = () =>
            {
                var b = Board3(0.1);
                for (int t = 0; t < 24; t++) b.Step();
                foreach (var m in b.R.Markets) { o.Add(BitConverter.DoubleToInt64Bits(m.Stock)); o.Add(BitConverter.DoubleToInt64Bits(m.Price)); }
                foreach (var p in b.R.Pops) o.Add(BitConverter.DoubleToInt64Bits(p.Savings.Value));
                foreach (var p in b.R.Producers) o.Add(BitConverter.DoubleToInt64Bits(p.Output));
                o.Add((long)Instruments.ProdGuardRaw(b.W, b.R)[cMonths]);
            };
            if (on) WithInstruments(body); else { Instruments.SelectTables(null); Instruments.Configure(null, null); body(); }
            return o.ToArray();
        }
        var a = Run(true); var c = Run(false);
        Assert.Equal(24, a[^1]); Assert.Equal(0, c[^1]);
        Assert.Equal(a[..^1], c[..^1]);
    }
}
