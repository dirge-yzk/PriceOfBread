using System.Collections.Generic;

namespace PriceOfBread.SimCore;

public static class CapitalMarket
{
    private static readonly RatioToGdpYear NoGdpDistressDebtRatio = new(9);

    internal static double Headroom(Coefficients c, World w)
        => c.CapitalIndTarget * w.ModernizeReturnShare();

    public static void Step(IReadOnlyList<Simulation> nations, Coefficients c)
    {
        if (nations.Count < 2) return;
        var ws = new World[nations.Count];
        for (int i = 0; i < ws.Length; i++) ws[i] = nations[i].World;
        using var stage = new InvestorStage(ws);   // (1575) S11-050 段の頭で国ごとの投資家の一覧を 1 回作る（段の中の TakeGold・GiveGold・InvestorSavings が引く）
        StepCore(nations, c);
    }

    private static void StepCore(IReadOnlyList<Simulation> nations, Coefficients c)
    {
        int n = nations.Count;
        var w = new World[n];
        double[]? probeD = null;
        void ProbeSnap()
        {
            if (!Simulation.ConservationProbe) return;
            probeD ??= new double[n];
            for (int i = 0; i < n; i++) probeD[i] = (w[i].BaseMoney - w[i].CumulativeTradeFlow - w[i].CumulativeGoldMinted - w[i].CumulativeFiatIssued).Value;
        }
        void ProbeDiff(string label)
        {
            if (!Simulation.ConservationProbe || probeD is null) return;
            for (int i = 0; i < n; i++)
            {
                double now = (w[i].BaseMoney - w[i].CumulativeTradeFlow - w[i].CumulativeGoldMinted - w[i].CumulativeFiatIssued).Value;
                if (System.Math.Abs(now - probeD[i]) > 1e-4)
                    System.Console.Error.WriteLine($"[PROBE金融] {label} {w[i].Region.Name} {w[i].Year}年 ΔD={now - probeD[i]:F6}");
                probeD[i] = now;
            }
        }
        var ret = new double[n];
        var cred = new double[n];
        var ngdp = new double[n];
        var e = new double[n];
        double fx = 0;
        for (int i = 0; i < n; i++)
        {
            w[i] = nations[i].World;
            e[i] = w[i].FxRate;
            ngdp[i] = w[i].NominalGdpPerMonth.Value;
            RatioToGdpYear debtR = ngdp[i] > 1e-9 ? Calendar.ToGdpYear(w[i].GovDebt, Calendar.PerMonthToPerYear(new MoneyPerMonth(ngdp[i]))) : (w[i].GovDebt.Value > 0 ? NoGdpDistressDebtRatio : default);
            if (!(debtR <= NoGdpDistressDebtRatio)) debtR = NoGdpDistressDebtRatio;
            double bondSpread = System.Math.Max(0, (w[i].GovBondRatePerYear - c.BondBaseRatePerYear).Value);
            double bondConf = PoliticalQuantities.Clamp01(1.0 - c.BondYieldFlightWeight * bondSpread);   // 値域の守り〔例外 ⑧ A133〕
            double fxCredit = System.Math.Min(1.0, w[i].ExchangeRate);
            double debtTerm = PoliticalQuantities.Clamp01(1.0 - debtR / c.DebtDistressRatio);
            double goldTerm = c.OffGoldCapitalPenalty + (1.0 - c.OffGoldCapitalPenalty) * w[i].Convertibility;
            double cr = debtTerm * goldTerm * fxCredit * bondConf;
            cred[i] = cr;
            w[i].CreditRating = cr;
            w[i].CreditDebtTerm = debtTerm;
            w[i].CreditGoldTerm = goldTerm;
            w[i].CreditFxTerm = fxCredit;
            w[i].CreditBondTerm = bondConf;
            double headroom = Headroom(c, w[i]);
            double abs = c.CapitalCreditFloor + (1.0 - c.CapitalCreditFloor) * TechEducation.AbsorptionOf(w[i], c);
            headroom *= 1.0 + (abs - 1.0);
            ret[i] = headroom * (c.CapitalCreditFloor + (1.0 - c.CapitalCreditFloor) * cr) + c.PolicyRateCapitalDraw * w[i].InterestRate * cr; Instruments.HdroomRecord(nations, c, i, abs, c.CapitalCreditFloor + (1.0 - c.CapitalCreditFloor) * cr, c.PolicyRateCapitalDraw * w[i].InterestRate * cr, headroom, ret[i]);
            if (w[i].Explain is { } exCap)
            {
                exCap.Reset("CapitalReturn");
                exCap.Add("CapitalReturn", "設備の収益の持ち分（信用でゲート）", headroom * (c.CapitalCreditFloor + (1.0 - c.CapitalCreditFloor) * cr));
                exCap.Add("CapitalReturn", "政策金利（高金利通貨への資本移動）", c.PolicyRateCapitalDraw * w[i].InterestRate * cr);
            }
        }
        double worldRate = 0, worldCred = 0; for (int i = 0; i < n; i++) { worldRate += ret[i]; worldCred += cred[i]; } worldRate /= n; worldCred /= n;
        double riskAppetite = PoliticalQuantities.Clamp01(1.0 - c.CapitalContagion * (1.0 - worldCred));

        double flightTotal = 0;
        var taken = new double[n];
        var domGot = new double[n]; var domCredSum = new double[n];
        ProbeSnap();
        for (int i = 0; i < n; i++)
        {
            if (c.CapitalDomesticFlightRatePerQuarter.Value > 0 && ngdp[i] > 1e-9)
            {
                double distrust = PoliticalQuantities.Clamp01(w[i].CumulativeDevaluation / ngdp[i] - c.CapitalFlightDistrustThreshold);
                if (Instruments.On) Instruments.InvfinDistrust(nations, i, distrust);
                double credSum = 0;
                if (distrust > 0)
                    for (int h = 0; h < n; h++) if (h != i) credSum += cred[h] * System.Math.Max(0, ngdp[h]) * e[h];
                if (credSum > 1e-9)
                {
                    double want = c.CapitalDomesticFlightRatePerQuarter.Value * distrust * InvestorSavings(w[i]);
                    if (Instruments.On) Instruments.InvfinWant(nations, i, want);
                    double got = TakeGold(w[i], want);
                    w[i].CapitalAbroad += new MoneyStock(got);
                    fx -= got;
                    domGot[i] = got; domCredSum[i] = credSum;
                }
            }
            if (Instruments.On) Instruments.InvfinMark(nations, i, 1);
            double flight = System.Math.Min(w[i].ForeignCapitalIn.Value, (w[i].ForeignCapitalIn * c.CapitalFlightRatePerQuarter.Value * (1.0 - cred[i])).Value);
            double fciPreFlight = w[i].ForeignCapitalIn.Value, ftPreFlight = flightTotal;
            if (flight > 1e-9) { taken[i] += TakeGold(w[i], flight); w[i].ForeignCapitalIn -= new MoneyStock(flight); }
            if (flight > 1e-9) flightTotal = ftPreFlight + (fciPreFlight - w[i].ForeignCapitalIn.Value) * e[i];
            if (Instruments.On) Instruments.InvfinMark(nations, i, 2);
            double divFci0 = w[i].ForeignCapitalIn.Value, divSav0 = Instruments.On ? InvestorSavings(w[i]) : 0; double div = c.CapitalDividendFromHostRent > 0 ? HostRentDividend(w[i]) : (w[i].ForeignCapitalIn * c.CapitalDividendRatePerQuarter.Value).Value;
            double divPaid0 = 0; if (div > 1e-9) { divPaid0 = TakeGold(w[i], div); taken[i] += divPaid0; } if (Instruments.On) Instruments.DivhostRecord(nations, i, e[i], divFci0, divSav0, div, divPaid0);
            { double divWo = System.Math.Min(div - divPaid0, w[i].ForeignCapitalIn.Value); if (divWo > 1e-9) { double fciPreWo = w[i].ForeignCapitalIn.Value; w[i].ForeignCapitalIn -= new MoneyStock(divWo); flightTotal += (fciPreWo - w[i].ForeignCapitalIn.Value) * e[i]; } }
            if (Instruments.On) Instruments.InvfinMark(nations, i, 3);
        }
        // 逃げた金は全ての国の番が済んでから配る＝逃避・引き揚げ・配当は自分の四半期の頭の値だけで決まり、国の並びに依らない
        for (int i = 0; i < n; i++)
        {
            if (!(domGot[i] > 0)) continue;
            for (int h = 0; h < n; h++)
            {
                if (h == i) continue;
                double k = domGot[i] * e[i] * (cred[h] * System.Math.Max(0, ngdp[h]) * e[h] / domCredSum[i]) / e[h];
                GiveGold(w[h], k);
                w[h].ForeignCapitalIn += new MoneyStock(k);
                fx += k;
            }
        }
        ProbeDiff("逃避配当");
        if (Instruments.On) Instruments.InvfinStage(nations, 0);
        double abroadSum = 0, backTotal = 0, takenSum = 0; for (int i = 0; i < n; i++) { abroadSum += (w[i].CapitalAbroad * e[i]).Value; backTotal += taken[i] * e[i]; takenSum += taken[i]; }
        if (abroadSum > 1e-9 && backTotal + flightTotal > 1e-9)
        {
            fx -= takenSum;
            for (int i = 0; i < n; i++)
            {
                double share = (w[i].CapitalAbroad * e[i]).Value / abroadSum;
                w[i].CapitalAbroad = new MoneyStock(System.Math.Max(0, w[i].CapitalAbroad.Value - flightTotal * share / e[i]));
                double k = backTotal * share / e[i];
                GiveGold(w[i], k);
                fx += k;
            }
        }
        else if (takenSum > 1e-9)
            for (int i = 0; i < n; i++)
                if (taken[i] > 0) GiveGold(w[i], taken[i]);
        if (Instruments.On) Instruments.InvfinStage(nations, 1);
        ProbeDiff("還流");

        var demand = new double[n]; var supply = new double[n];
        double totalDemand = 0, totalSupply = 0;
        for (int i = 0; i < n; i++)
        {
            if (ret[i] > worldRate)
            {
                demand[i] = (ret[i] - worldRate) * System.Math.Max(0, ngdp[i]) * e[i] * c.CapitalDemandScale;
                totalDemand += demand[i];
            }
            else
            {
                double exportable = InvestorSavings(w[i]) * c.CapitalExportFrac.Value;
                supply[i] = (worldRate - ret[i]) * exportable * e[i];
                totalSupply += supply[i];
            }
        }
        double traded = System.Math.Min(totalDemand, totalSupply) * riskAppetite;
        if (traded > 1e-9)
        {
            double sFill = traded / totalSupply, sent = 0;
            for (int i = 0; i < n; i++)
                if (!(demand[i] > 0) && supply[i] > 0)
                {
                    double k = TakeGold(w[i], supply[i] * sFill / e[i]);
                    w[i].CapitalAbroad += new MoneyStock(k); sent += k * e[i]; fx -= k;
                }
            int lastD = -1; for (int i = 0; i < n; i++) if (demand[i] > 0) lastD = i;
            double given = 0;
            for (int i = 0; i < n; i++)
                if (demand[i] > 0)
                {
                    double kg = i == lastD ? sent - given : sent * (demand[i] / totalDemand);
                    given += kg;
                    double k = kg / e[i];
                    w[i].ForeignCapitalIn += new MoneyStock(k); GiveGold(w[i], k); fx += k;
                }
        }
        ProbeDiff("新規フロー");
        if (Instruments.On) Instruments.InvfinStage(nations, 2);

        double intPool = 0, intPaid = 0;
        for (int i = 0; i < n; i++) { intPool += w[i].ForeignIntPaidThisQuarter * e[i]; intPaid += w[i].ForeignIntPaidThisQuarter; }
        AlignClaims(nations);   // (1970) 線 B：債権を世界の外債の束へ一括で合わせる（利払いの配りの前＝新しい債権の比で配る）
        if (intPool > 0)   // (1967) 塵も配る＝溜まりは配れると決まってから 0 へ戻す（名簿 367）
        {
            double claims = 0; for (int i = 0; i < n; i++) claims += (w[i].ForeignBondClaims * e[i]).Value;
            double basis = claims;
            if (basis <= 1e-9) { for (int i = 0; i < n; i++) basis += InvestorSavings(w[i]) * e[i]; }
            if (basis > 1e-9)
            {
                fx -= intPaid;
                for (int i = 0; i < n; i++)
                {
                    double share = claims > 1e-9 ? (w[i].ForeignBondClaims * e[i]).Value / claims : InvestorSavings(w[i]) * e[i] / basis;
                    double k = intPool * share / e[i];
                    if (k > 0) { GiveGold(w[i], k); fx += k; }
                }
            }
            else
            {   // 配る先が無い＝払った国の国庫へ返す（fx には載せない）
                for (int i = 0; i < n; i++) World.Transfer((null, null), (w[i], null, null), w[i].ForeignIntPaidThisQuarter, TreasuryCat.OtherIn);
            }
        }
        for (int i = 0; i < n; i++) w[i].ForeignIntPaidThisQuarter = 0;
        if (w[0].Diplomacy is { } dip) dip.CumulativeFxResidual += fx;
        if (Instruments.On) Instruments.InvfinStage(nations, 3);
        ProbeDiff("外債利払い");
    }


    internal static bool IsInvestor(Pop p)
        => !p.IsSoldier && p.IsModernElite;

    /// <summary>(1575) S11-050 資本市場の段（<see cref="Step"/> の 1 回）の投資家の一覧＝段の頭で国ごとに 1 回作る。段の外は null（毎回数える）。
    /// スレッドごと（並列の国の歩から呼ばれる GiveGold は段の一覧を見ない）。セーブに載らない。</summary>
    [System.ThreadStatic] private static Dictionary<World, List<Pop>>? _stageInvestors;

    /// <summary>(1575) 段の一覧の器（using で閉じると前の値へ戻す）。段をまたいで一覧を持ち越さない＝次の段の頭で作り直す。</summary>
    internal readonly struct InvestorStage : System.IDisposable
    {
        private readonly Dictionary<World, List<Pop>>? _prev;
        internal InvestorStage(World[] worlds)
        {
            _prev = _stageInvestors;
            var d = new Dictionary<World, List<Pop>>(worlds.Length, ReferenceEqualityComparer.Instance);
            foreach (var w in worlds) d[w] = BuildInvestors(w);
            _stageInvestors = d;
        }
        public void Dispose() => _stageInvestors = _prev;
    }

    internal static List<Pop> Investors(World w)
        => _stageInvestors is { } st && st.TryGetValue(w, out var l) ? l : BuildInvestors(w);

    private static List<Pop> BuildInvestors(World w)
    {
        var pops = new List<Pop>();
        foreach (var (_, p) in w.AllPopsWithRegion()) if (IsInvestor(p)) pops.Add(p);
        return pops;
    }

    internal static double InvestorSavings(World w)
    {
        double s = 0;
        if (_stageInvestors is { } st && st.TryGetValue(w, out var l)) { foreach (var p in l) s += System.Math.Max(0, p.Savings.Value); return s; }   // (1575) 貯蓄の和は毎回足し直す（一覧だけ使い回す・同じ順）
        foreach (var (_, p) in w.AllPopsWithRegion()) if (IsInvestor(p)) s += System.Math.Max(0, p.Savings.Value);
        return s;
    }

    private static double TakeGold(World w, double amount, [System.Runtime.CompilerServices.CallerFilePath] string routeFile = "", [System.Runtime.CompilerServices.CallerLineNumber] int routeLine = 0) => World.Transfer((w, Investors(w)), (null, null, null), amount, routeFile: routeFile, routeLine: routeLine);

    internal static double GiveGold(World w, double amount, (World? W, List<Pop>? Pops) from = default, TreasuryCat cat = TreasuryCat.OtherIn, [System.Runtime.CompilerServices.CallerFilePath] string routeFile = "", [System.Runtime.CompilerServices.CallerLineNumber] int routeLine = 0)
    {
        var pops = Investors(w);
        var held = new List<double>(pops.Count); double heldSum = 0;
        foreach (var p in pops) { double h = System.Math.Max(0, p.Savings.Value); held.Add(h); heldSum += h; }
        double moved = World.Transfer(from, (w, pops, heldSum > 1e-9 ? held : null), amount, cat, routeFile: routeFile, routeLine: routeLine);
        if (moved < amount) moved += World.Transfer(from, (w, null, null), amount - moved, cat, toCat: TreasuryCat.OtherIn, routeFile: routeFile, routeLine: routeLine);
        return moved;
    }

    /// <summary>(1970) 線 B（名簿 338）：債権は〈世界の外債の束への持ち分〉。四半期の末に 1 度、全ての国の債権を同じ倍率で
    /// 〔Σ(外債−未決の借入)×為替〕÷〔Σ債権×為替〕（金建て・自国を外さない）へそろえる。未決の借入は貸し手の口が払った額で付ける＝ここで引く（引かないと二重）。
    /// 目標が 0 以下なら倍率 0（負の債権を作らない）。債権の和が 0 で目標が正の時だけ、各債務国の分をその国を除く投資家の貯蓄（金建て）の比で配る。
    /// 書き手はこの 1 本（反乱国の否認・再併合・建国で動いた外債は次の合わせで写る）。</summary>
    internal static void AlignClaims(IReadOnlyList<Simulation> nations)
    {
        int n = nations.Count;
        double target = 0, held = 0;
        for (int i = 0; i < n; i++)
        {
            var wi = nations[i].World; double fx = wi.FxRate;
            target += (wi.ForeignDebt.Value - wi.PendingForeignBorrow) * fx;
            held += (wi.ForeignBondClaims * fx).Value;
        }
        if (held > 1e-9)
        {
            double f = target > 0 ? target / held : 0;
            for (int i = 0; i < n; i++) { var wi = nations[i].World; wi.ForeignBondClaims = wi.ForeignBondClaims * f; }
            return;
        }
        if (!(target > 1e-9)) return;
        // 債権の和が 0（開幕など）：各債務国の外債（−未決）を、その国を除く国の投資家の貯蓄（金建て）の比で配る＝外債は外国が持つ（旧の配りと同じ比・
        //   全ての債務国を同じ貯蓄の写しから一度に配る＝国の順に依らない）。配る先の貯蓄が 0 の債務国の分は配らない（次の四半期の合わせで倍率に乗る）。
        var sav = new double[n]; double savAll = 0;
        for (int i = 0; i < n; i++) { sav[i] = InvestorSavings(nations[i].World) * nations[i].World.FxRate; savAll += sav[i]; }
        var add = new double[n];
        for (int i = 0; i < n; i++)
        {
            var wi = nations[i].World;
            double ti = (wi.ForeignDebt.Value - wi.PendingForeignBorrow) * wi.FxRate, others = savAll - sav[i];
            if (!(ti > 0) || !(others > 1e-9)) continue;
            for (int j = 0; j < n; j++) if (j != i) add[j] += ti * (sav[j] / others);
        }
        for (int j = 0; j < n; j++)
            if (add[j] > 0) { var wj = nations[j].World; wj.ForeignBondClaims = new MoneyStock(add[j] / wj.FxRate); }
    }

    internal static double HostRentDividend(World w)
    {
        double fci = w.ForeignCapitalIn.Value;
        if (!(fci > 0)) return 0;
        double rent = 0, sav = 0;
        foreach (var (_, p) in w.AllPopsWithRegion())
            if (IsInvestor(p)) { rent += p.IndustrialRentPerMonth.Value; sav += System.Math.Max(0, p.Savings.Value); }
        if (!(rent > 0)) return 0;
        double d = Calendar.PerMonthToPerQuarter(rent) * (fci / (fci + sav));
        return double.IsFinite(d) ? d : 0;
    }
}
