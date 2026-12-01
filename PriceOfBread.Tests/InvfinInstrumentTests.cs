using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1472) c159fin 計器 invfin_s・invfinr_s の番人（事前登録 measurements/m1472_20261130_prereg_fin.txt [3]）。
/// 盤面は試験の中で置く。期待値は盤面に置いた数と、試験が World から自分で読んだ Step の前後の差から作る（計器の関数を呼ばない・計器の足し算を写さない）。
/// 計器の静的な切り替え（<see cref="Instruments.On"/>）を触るので Instruments の収集で直列に回す。
/// 突然変異（measurements/m1472_20261130/mutation.txt）：μ1 配当の列を 0・μ2 逃避の受けの符号・μ3 呼びを On の外へ・μ4 予算の呼びに 0・μ5 貸しと縮めの取り違え。</summary>
[Collection("Instruments")]
public class InvfinInstrumentTests
{
    private static readonly string[] H = Instruments.InvfinHeaderText.Split('\t');

    private static double Num(string s) => s == "na" ? double.NaN : double.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    /// <summary>溜めた行（quarter の列が無い）から国の行を 1 本取り、列の名で引けるようにする。</summary>
    private static Dictionary<string, double> PeekRow(string nation)
    {
        var rows = Instruments.InvfinPeek().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('\t')).Where(r => r[2] == nation).ToList();
        Assert.True(rows.Count == 1, $"{nation} の行が {rows.Count} 本（1 本のはず）");
        var r = rows[0];
        Assert.Equal(H.Length - 1, r.Length);
        var d = new Dictionary<string, double>();
        for (int i = 3; i < r.Length; i++) d[H[i + 1]] = Num(r[i]);
        return d;
    }
    private static void Near(double expect, double actual, double scale, string what)
        => Assert.True(Math.Abs(expect - actual) <= 1e-9 * Math.Max(1.0, Math.Abs(scale)), $"{what}：期待 {expect:R}・実際 {actual:R}");

    /// <summary>試験の側の読み：国の投資家の貯蓄（符号つき・資本家と他）と max(0, 貯蓄) の和。州と POP を直接なめる。</summary>
    private static (double Cap, double Oth, double Pos) Sav(World w)
    {
        double c = 0, o = 0, p = 0;
        foreach (var r in w.Regions) foreach (var pop in r.Pops)
        {
            if (pop.IsSoldier || !pop.IsModernElite) continue;
            if (pop.ClassId == PopClass.Capitalist) c += pop.Savings.Value; else o += pop.Savings.Value;
            p += Math.Max(0, pop.Savings.Value);
        }
        return (c, o, p);
    }

    private static (MultiNationSim Sim, World[] All) Board(Coefficients coef, bool bondInterest = true)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], 1789, _ => new NullAgent(), coef) { DiplomacyFrozen = true };
        var all = sim.Nations.Select(n => n.World).ToArray();
        foreach (var w in all)
        {
            w.ExchangeRate = 1.0;
            Assert.True(w.NominalGdpPerMonth.Value > 0, "前提が崩れた：名目 GDP が立っていない");
            Assert.True(Sav(w).Pos > 0, "前提が崩れた：投資家の貯蓄が 0");
        }
        var br = all[0]; var fr = all[1]; var pr = all[2];
        fr.CumulativeDevaluation = fr.NominalGdpPerMonth.Value * 10.0;   // 不信＝clamp01(10−閾値)＝1
        double fFr = 0.5 * Sav(fr).Pos, fPr = 0.3 * Sav(pr).Pos;
        fr.ForeignCapitalIn = new MoneyStock(fFr); pr.ForeignCapitalIn = new MoneyStock(fPr); br.CapitalAbroad = new MoneyStock(fFr + fPr);
        if (bondInterest) { pr.ForeignIntPaidThisQuarter = 0.01 * Sav(pr).Pos; br.ForeignBondClaims = new MoneyStock(1000.0); }   // 外債の利子の受け（英だけが債権国）。通しの走りでは置かない（払い手の無い利子は貨幣保存の番人が止める）
        return (sim, all);
    }

    private static readonly string[] Names = ["イギリス", "フランス", "プロイセン"];

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void T1_吸い口の列は試験が読んだ貯蓄の前後の差と閉じる(double hostRentFlag)
    {
        var coef = new Coefficients { CapitalDividendFromHostRent = hostRentFlag };
        var (sim, all) = Board(coef);
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_invfin_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.InvfinReset();
        try
        {
            var pre = all.Select(Sav).ToArray();
            CapitalMarket.Step(sim.Nations, coef);
            var end = all.Select(Sav).ToArray();
            var rows = Names.Select(PeekRow).ToArray();
            double scale = pre.Sum(p => p.Pos);
            double domSum = 0, inSum = 0, takeSum = 0, backSum = 0, divSum = 0;
            for (int i = 0; i < 3; i++)
            {
                var r = rows[i];
                // (a) Step の前と末の貯蓄＝試験の読み
                Near(pre[i].Cap, r["capSavPreStock"], scale, Names[i] + " capSavPreStock"); Near(pre[i].Oth, r["othSavPreStock"], scale, Names[i] + " othSavPreStock");
                Near(pre[i].Pos, r["invSavPosPreStock"], scale, Names[i] + " invSavPosPreStock");
                Near(end[i].Cap, r["capSavEndStock"], scale, Names[i] + " capSavEndStock"); Near(end[i].Oth, r["othSavEndStock"], scale, Names[i] + " othSavEndStock");
                Near(end[i].Pos, r["invSavPosEndStock"], scale, Names[i] + " invSavPosEndStock");
                // (b) 末−前＝−取り＋受け（資本家と他を別々に）
                foreach (var k in new[] { "cap", "oth" })
                {
                    double net = -r[k + "DomFlightGotInCall"] - r[k + "FlightGotInCall"] - r[k + "DivPaidInCall"] + r[k + "InFlightInCall"] + r[k + "BackInCall"] + r[k + "NewFlowNetInCall"] + r[k + "BondIntInCall"];
                    double d = k == "cap" ? end[i].Cap - pre[i].Cap : end[i].Oth - pre[i].Oth;
                    Near(d, net, scale, $"{Names[i]} {k} 末−前");
                }
                double dom = r["capDomFlightGotInCall"] + r["othDomFlightGotInCall"], inn = r["capInFlightInCall"] + r["othInFlightInCall"];
                double fl = r["capFlightGotInCall"] + r["othFlightGotInCall"], dv = r["capDivPaidInCall"] + r["othDivPaidInCall"], bk = r["capBackInCall"] + r["othBackInCall"];
                Assert.True(dom >= 0 && fl >= 0 && dv >= 0 && inn >= -1e-9 * scale && bk >= -1e-9 * scale, $"{Names[i]}：取りと受けの符号（国内 {dom}・外資 {fl}・配当 {dv}・受け {inn}・戻り {bk}）");
                domSum += dom; inSum += inn; takeSum += fl + dv; backSum += bk; divSum += dv;
            }
            // (c) 不信の国（仏）：distrust＝1・請求＝率×max(0, 貯蓄) の和・取られた額＝対外資産の増え。他の 2 国は不信 0
            var f = rows[1];
            Assert.Equal(1.0, f["distrust"]);
            double want = coef.CapitalDomesticFlightRatePerQuarter.Value * pre[1].Pos;
            Near(want, f["domFlightWant"], scale, "仏 domFlightWant");
            Assert.True(want > 0, "前提が崩れた：仏の請求が 0");
            Near(want, f["capDomFlightGotInCall"] + f["othDomFlightGotInCall"], scale, "仏：貯蓄が足りる盤面では請求の全額が取れる");
            Near(want, f["abroadDomFlightStockDelta"], scale, "仏 abroadDomFlightStockDelta＝取れた額");
            Assert.Equal(0.0, rows[0]["distrust"]); Assert.Equal(0.0, rows[2]["distrust"]);
            Assert.True(double.IsNaN(rows[0]["domFlightWant"]), "英は不信 0＝請求の行に入らない（na）");
            // (d) 国をまたぐ保存（為替 1）：国内の逃避の和＝受けの和・（外資の逃避＋配当）の和＝戻りの和
            Near(domSum, inSum, scale, "国内の逃避の和＝逃避の受けの和");
            Near(takeSum, backSum, scale, "外資の逃避＋配当の和＝戻りの和");
            Near(want, rows[0]["fciInFlightStockDelta"] + rows[2]["fciInFlightStockDelta"], scale, "受け皿の外資の残高の増えの和＝逃げた額");
            Assert.Equal(0.0, f["fciInFlightStockDelta"]);   // 逃げた国の外資の残高は逃避の受けで増えない
            if (hostRentFlag == 0) Assert.True(divSum > 0, "対照：旗 0 の盤面で配当が 1 つも払われていない");
            Assert.True(rows[0]["capBondIntInCall"] + rows[0]["othBondIntInCall"] > 0, "対照：英が外債の利子を受けていない");
        }
        finally { Instruments.InvfinReset(); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>World の値のビットの写し（全ての POP の貯蓄・外資の残高・対外資産・与信残高）。</summary>
    private static List<long> Bits(World[] all)
    {
        var b = new List<long>();
        foreach (var w in all)
        {
            foreach (var r in w.Regions) foreach (var p in r.Pops) b.Add(BitConverter.DoubleToInt64Bits(p.Savings.Value));
            b.Add(BitConverter.DoubleToInt64Bits(w.ForeignCapitalIn.Value)); b.Add(BitConverter.DoubleToInt64Bits(w.CapitalAbroad.Value));
            b.Add(BitConverter.DoubleToInt64Bits(w.Bank!.Loans.Value)); b.Add(BitConverter.DoubleToInt64Bits(w.BaseMoney.Value));
        }
        return b;
    }

    private static List<long> RunOnce(bool on)
    {
        var coef = new Coefficients();
        var (sim, all) = Board(coef);
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_invfin_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(on ? dir : null, on ? "*" : null); Instruments.InvfinReset();
        try
        {
            foreach (var n in sim.Nations) { Credit.Step(n.World, coef); n.BackstopNegativeSavings(); }
            CapitalMarket.Step(sim.Nations, coef);
            if (on) Assert.True(Instruments.InvfinPeek().Length > 0 && Instruments.InvfinEntries > 0, "対照：On の時に行が溜まっていない");
            else Assert.True(Instruments.InvfinPeek().Length == 0 && Instruments.InvfinEntries == 0, $"On が切れているのに計器の受け口に {Instruments.InvfinEntries} 回入った（呼びが Instruments.On の外にある）");
            return Bits(all);
        }
        finally { Instruments.InvfinReset(); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void T2_切れている時は行が無くWorldのビットはOnの時と同じ()
    {
        var off = RunOnce(false); var on = RunOnce(true);
        Assert.True(off.Count > 100, "対照：比べる値が少ない");
        Assert.True(off.SequenceEqual(on), "計器の On と Off で World の値のビットが違う");
    }

    [Fact]
    public void T4_与信の貸しと縮めと穴埋めは試験が読んだ残高の差と置いた額のとおり()
    {
        var coef = new Coefficients();
        var (sim, all) = Board(coef);
        var br = all[0]; var bank = br.Bank!;
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_invfin_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.InvfinReset();
        try
        {
            Assert.False(br.WarmupFrozen);
            // 貸す向き：残高 0 から
            br.Region.Pops[br.Region.InvestorPopIndex].LastEarnedPerMonth = new MoneyPerMonth(1e4);   // 返せる額の上限を正にする（構築の直後は所得が 0）
            bank.Loans = default;
            Credit.Step(br, coef);
            double lent = bank.Loans.Value;
            Assert.True(lent > 0, "前提が崩れた：残高 0 から貸しが立たない");
            // 縮める向き：残高を目標のずっと上へ置く
            bank.Loans = new MoneyStock(lent * 1000.0 + 1e6);
            double l0 = bank.Loans.Value;
            Credit.Step(br, coef);
            double repaid = l0 - bank.Loans.Value;
            Assert.True(repaid > 0, "前提が崩れた：縮めが立たない");
            Assert.True(Math.Abs(repaid - lent) > 1e-6 * lent, "前提が崩れた：貸しと縮めが同じ額（取り違えを見分けられない）");
            // 穴埋め：資本家 1 人と資本家でない 1 人の貯蓄を負に置く（他に負の POP が無いこと）
            foreach (var r in br.Regions) foreach (var p in r.Pops) Assert.False(p.Savings.Value < 0, "前提が崩れた：盤面に負の貯蓄がある");
            var capPop = br.Region.Pops.First(p => p.ClassId == PopClass.Capitalist);
            var othPop = br.Region.Pops.First(p => p.ClassId == PopClass.Peasant);
            capPop.SetSavingsForTest(-77.25); othPop.SetSavingsForTest(-123.5);
            sim.Nations[0].BackstopNegativeSavings();
            Assert.True(capPop.Savings.Value >= 0 && othPop.Savings.Value >= 0, "前提が崩れた：穴埋めが立たない");
            CapitalMarket.Step(sim.Nations, coef);
            var row = PeekRow(Names[0]);
            Near(lent, row["creditLentSincePrevCall"], lent, "creditLentSincePrevCall");
            Near(repaid, row["creditRepaidSincePrevCall"], repaid, "creditRepaidSincePrevCall");
            Assert.Equal(77.25, row["capBackstopSincePrevCall"]); Assert.Equal(123.5, row["nonCapBackstopSincePrevCall"]);
            Assert.Equal(br.LoanRatePerYear.Value, row["loanRatePerYearAtCall"]);
            Assert.Equal(0.0, row["creditInterestPaidSincePrevCall"]);   // 既定の貸出の率は 0＝利息の段に入らない
            // 次の呼びでは積算が戻っている
            Instruments.InvfinReset();
            CapitalMarket.Step(sim.Nations, coef);
            var row2 = PeekRow(Names[0]);
            Assert.Equal(0.0, row2["creditLentSincePrevCall"]); Assert.Equal(0.0, row2["capBackstopSincePrevCall"]);
        }
        finally { Instruments.InvfinReset(); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>(1478) c160lw T4′：利息の列を生かす盤面。既定の貸出の率は 0 で利息の段に入らない（T4 の利息の列は 0 のまま）＝盤面で貸出のスプレッドを正に置く。
    /// 期待値は盤面に置いた数（借り手の月の儲け）と、試験が Credit.Step の前後で自分で読んだ貯蓄と与信残高の差から作る（計器の関数を呼ばない）。
    /// 借り手の儲けを利息の請求より小さく置く＝払いは儲けの 1 日分で決まる。突然変異 μ2（Credit.cs の InvfinInterest の呼びに払い 0 を渡す）で赤。</summary>
    [Fact]
    public void T4b_貸出の率が正なら利息の払いは盤面に置いた儲けの1日分で貯蓄の和の増えは与信の増えと閉じる()
    {
        const double Spread = 0.06, ProfitPerMonth = 0.3;
        var coef = new Coefficients();
        var (sim, all) = Board(coef);
        var br = all[0]; var bank = br.Bank!;
        br.Coef.LoanSpreadPerYear = new RatePerYear(Spread);   // 係数は国ごとの写し（World.Coef）＝英の写しに置く
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_invfin_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.InvfinReset();
        try
        {
            Assert.False(br.WarmupFrozen);
            Assert.True(br.LoanRatePerYear.Value >= Spread, $"前提が崩れた：盤面の貸出の率が正でない（{br.LoanRatePerYear.Value}）");
            Assert.Equal(0.0, br.Coef.InterestCapitalization.Value);   // 繰り入れは既定で 0＝この盤面では払いだけ
            var inv = br.Region.Pops[br.Region.InvestorPopIndex];
            inv.LastEarnedPerMonth = new MoneyPerMonth(1e4);              // 返せる額の上限を正にする（T4 と同じ）
            inv.EarnedPerMonth = new MoneyPerMonth(ProfitPerMonth); inv.PaidPerMonth = default;   // 借り手の儲け＝払いの上限
            bank.Loans = default;
            double SumAll() { double s = 0; foreach (var r in br.Regions) foreach (var p in r.Pops) s += p.Savings.Value; return s; }
            double SumOthers() { double s = 0; foreach (var r in br.Regions) foreach (var p in r.Pops) if (!ReferenceEquals(p, inv)) s += p.Savings.Value; return s; }
            double all0 = SumAll(), oth0 = SumOthers();
            Credit.Step(br, br.Coef);
            double loans1 = bank.Loans.Value, dAll = SumAll() - all0, dOth = SumOthers() - oth0;
            double expectPaid = Calendar.PerMonthToPerDay(ProfitPerMonth);   // 儲けの 1 日分（days＝1）
            Assert.True(loans1 > 0, "前提が崩れた：残高 0 から貸しが立たない");
            Assert.True(Calendar.PerYearToPerDay(loans1 * br.LoanRatePerYear.Value) > 2 * expectPaid, $"前提が崩れた：利息の請求が儲けの 1 日分に届かない（残高 {loans1:R}）＝払いが儲けで決まる盤面でない");
            Assert.True(inv.Savings.Value > 2 * expectPaid, "前提が崩れた：借り手の貯蓄が払いに足りない");
            // 利息は国内の移し：借り手の他の POP の貯蓄は利息の受けだけで増える（貸しは借り手だけに入る）
            Assert.True(dOth > 0 && dOth <= expectPaid * (1 + 1e-9), $"借り手の他の POP の貯蓄の増え {dOth:R} が (0, 払い {expectPaid:R}] の外＝利息が移っていない");
            CapitalMarket.Step(sim.Nations, br.Coef);
            var row = PeekRow(Names[0]);
            Assert.True(row["creditInterestPaidSincePrevCall"] > 0, "creditInterestPaidSincePrevCall が 0＝率が正の盤面でも利息の列が死んでいる");
            Near(expectPaid, row["creditInterestPaidSincePrevCall"], expectPaid, "creditInterestPaidSincePrevCall");
            Assert.Equal(0.0, row["creditInterestCapitalizedSincePrevCall"]);
            Assert.Equal(br.LoanRatePerYear.Value, row["loanRatePerYearAtCall"]);
            // 保存の式：全ての POP の貯蓄の和の増え＝貸し−縮め＋繰り入れ＝与信残高の増え（払いは国内の移しで和を動かさない）
            double net = row["creditLentSincePrevCall"] - row["creditRepaidSincePrevCall"] + row["creditInterestCapitalizedSincePrevCall"];
            Near(dAll, net, loans1, "貯蓄の和の増えと 貸し−縮め＋繰り入れ");
            Near(loans1, net, loans1, "与信残高の増えと 貸し−縮め＋繰り入れ");
        }
        finally { Instruments.InvfinReset(); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    private static (string[] Header, List<string[]> Rows) Table(string path)
    {
        var lines = System.IO.File.ReadAllLines(path);
        return (lines[0].Split('\t'), lines.Skip(1).Select(l => l.Split('\t')).ToList());
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void T3T5_通しで2表が出て配当の払いはdivhostの行と同じ(double hostRentFlag)
    {
        const int Quarters = 3;
        var coef = new Coefficients { CapitalDividendFromHostRent = hostRentFlag };
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_invfin_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.InvfinReset();
        try
        {
            var (sim, all) = Board(coef, bondInterest: false);
            var br = all[0]; var fr = all[1];
            Assert.True(br.Region.InvestorPopIndex >= 0 && fr.Region.InvestorPopIndex >= 0, "前提が崩れた：首都の州に投資家の POP が無い");
            // 英の首都：最初の月の予算の時点で貯蓄が負。国の貨幣の和は変えない（抜いた分を同じ州の農民へ移す）
            var brCap = br.Region.Pops[br.Region.InvestorPopIndex]; var brPeasant = br.Region.Pops.First(p => p.ClassId == PopClass.Peasant);
            double moved = brCap.Savings.Value + 1e7;
            brCap.SetSavingsForTest(-1e7); brPeasant.SetSavingsForTest(brPeasant.Savings.Value + moved);
            Assert.True(fr.Region.Pops[fr.Region.InvestorPopIndex].Savings.Value > 0, "前提が崩れた：仏の首都の投資家の貯蓄が正でない");
            try { for (int q = 0; q < Quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
            finally { Instruments.Close(sim); }

            var (h, rows) = Table(System.IO.Path.Combine(dir, "invfin_s1789.tsv"));
            Assert.Equal(Instruments.InvfinHeaderText, string.Join('\t', h));
            Assert.Equal(40, h.Length);
            Assert.Equal(3 * Quarters, rows.Count);   // 3 国×四半期に 1 回の呼び
            int C(string n) { int i = Array.IndexOf(h, n); Assert.True(i >= 0, "列が無い " + n); return i; }
            // T3：配当の払い（資本家＋他）＝divhost_s の paidIndex（同じ quarter・call・nation）
            var (dh, drows) = Table(System.IO.Path.Combine(dir, "divhost_s1789.tsv"));
            int dq = Array.IndexOf(dh, "quarter"), dc = Array.IndexOf(dh, "call"), dn = Array.IndexOf(dh, "nation"), dp = Array.IndexOf(dh, "paidIndex");
            var paid = drows.ToDictionary(r => (r[dq], r[dc], r[dn]), r => Num(r[dp]));
            int joined = 0; double paidSum = 0;
            foreach (var r in rows)
            {
                Assert.True(paid.TryGetValue((r[C("quarter")], r[C("call")], r[C("nation")]), out double p), $"divhost_s に同じ呼びの行が無い {r[0]} {r[1]} {r[3]}");
                double mine = Num(r[C("capDivPaidInCall")]) + Num(r[C("othDivPaidInCall")]);
                Assert.True(Math.Abs(mine - p) <= 1e-9 * Math.Max(1.0, Num(r[C("invSavPosPreStock")])), $"配当の払い {mine:R} ≠ divhost_s の paidIndex {p:R}（{r[0]} {r[3]}）");
                joined++; paidSum += p;
            }
            Assert.Equal(3 * Quarters, joined);
            Assert.True(paidSum > 0, "対照：払われた配当が 1 つも無い（突き合わせが 0＝0 だけ）");
            // 穴埋め：英の首都の資本家に置いた負の貯蓄（1e7）が最初の四半期の行に出る
            var br0 = rows.First(r => r[C("quarter")] == "0" && r[C("nation")] == Names[0]);
            Assert.True(Num(br0[C("capBackstopSincePrevCall")]) > 0.5e7, $"英の資本家の穴埋め {br0[C("capBackstopSincePrevCall")]}（置いた負の貯蓄 1e7 の半分に届かない）");
            Assert.True(Num(br0[C("homeCapSavMinAtBudget")]) < 0, "英の首都の資本家の予算の時点の貯蓄の最小が負でない");
            Assert.Equal(3.0, Num(br0[C("homeBudgetCallsSincePrevCall")]));

            // T5：invfinr_s（州×四半期）
            var (rh, rrows) = Table(System.IO.Path.Combine(dir, "invfinr_s1789.tsv"));
            Assert.Equal(Instruments.InvfinrHeaderText, string.Join('\t', rh));
            int R(string n) { int i = Array.IndexOf(rh, n); Assert.True(i >= 0, "列が無い " + n); return i; }
            Assert.True(rrows.Count >= 2 * Quarters, $"invfinr_s の行が少ない（{rrows.Count}）");
            foreach (var r in rrows)
            {
                Assert.Equal("3", r[R("budgetCalls")]);   // 四半期の月の数
                int nonPos = int.Parse(r[R("capSavNonPositiveCalls")]), zero = int.Parse(r[R("budgetZeroCalls")]);
                Assert.Equal(nonPos, zero);   // 予算＝率×max(0, 貯蓄)＝貯蓄が 0 以下の月だけ 0
                Assert.Equal(nonPos > 0, !(Num(r[R("capSavAtBudgetMin")]) > 0));
            }
            var brHome = rrows.First(r => r[R("quarter")] == "0" && r[R("nation")] == Names[0] && r[R("region")] == br.Region.Name);
            Assert.True(int.Parse(brHome[R("capSavNonPositiveCalls")]) >= 1, "英の首都：貯蓄を負に置いたのに 0 以下の月が無い");
            var frHome = rrows.First(r => r[R("quarter")] == "0" && r[R("nation")] == Names[1] && r[R("region")] == fr.Region.Name);
            Assert.True(Num(frHome[R("budgetPreChillSum")]) > 0, "仏の首都（対照）：予算の和が 0");
        }
        finally { Instruments.InvfinReset(); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void T6_計器の呼びは全てInstrumentsOnのifの中()
    {
        string dir = System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore");
        int calls = 0;
        foreach (var f in new[] { "CapitalMarket.cs", "Credit.cs", "EconomyStep.cs", "Simulation.cs" })
            foreach (var line in System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, f)))
            {
                int at = line.IndexOf("Instruments.Invfin", StringComparison.Ordinal);
                if (at < 0) continue;
                calls++;
                int guard = line.IndexOf("if (Instruments.On", StringComparison.Ordinal);
                Assert.True(guard >= 0 && guard < at, $"{f}：Instruments.On の if の外の呼び：{line.Trim()}");
            }
        Assert.Equal(14, calls);   // CapitalMarket 9・Credit 3・EconomyStep 1・Simulation 1
    }
}
