using System;
using System.Collections.Generic;
namespace PriceOfBread.SimCore;

/// <summary>人の居ない層（人数 1e-12 以下）に立った物を、同じ州の人の居る層へ人数の比で渡す 1 か所（(2288) c356ep・形は〈AI の推奨・確認待ち〉）。
/// 月の決済の直前＝その月の稼ぎと地代（<see cref="PassIncome"/>）・州の月の後の払い＝受け手の選び（<see cref="AddReceiver"/>）・人口の段の頭＝貯蓄と国債と借り（<see cref="Step"/>）。州に人が居なければ動かさない。
/// 商人の居ない州の荷を誰が買うか（<see cref="CargoPayers"/>・<see cref="SplitCargo"/>）もここ＝代金を払う人と、荷の売り上げを受ける人（<see cref="PassIncome"/>）が同じ。</summary>
internal static class EmptyPopEstate
{
    internal static bool Lives(Pop p) => p.Size > 1e-12;

    private static double Living(Region r) { double live = 0; foreach (var p in r.Pops) if (Lives(p)) live += p.Size; return live; }

    /// <summary>荷の代金を手形で払う人：人の居る商人。居なければ州の人の居る層の全部（並びは州の層の順）。誰も居なければ空＝荷は引けない。</summary>
    internal static List<Pop> CargoPayers(Region r)
    {
        if (r.MerchantPop is { } m && Lives(m)) return [m];
        var who = new List<Pop>(); foreach (var p in r.Pops) if (Lives(p)) who.Add(p);
        return who;
    }

    /// <summary>荷の代金 <paramref name="due"/> の割り：人数の比で、ただし層の〈貯蓄−借り〉（<see cref="Pop.CargoRoom"/>）まで。足りない分は残りの層が人数の比で持つ。1 人だけなら全額。
    /// 1 人あたりの〈貯蓄−借り〉の小さい層から決める＝残りの層の比だけで決まる。</summary>
    internal static double[] SplitCargo(List<Pop> who, double due)
    {
        int n = who.Count; var pay = new double[n]; var order = new int[n]; var rest = new double[n];
        for (int i = 0; i < n; i++) order[i] = i;
        Array.Sort(order, (a, b) => { int k = (who[a].CargoRoom / who[a].Size).CompareTo(who[b].CargoRoom / who[b].Size); return k != 0 ? k : a - b; });
        double size = 0; for (int i = n - 1; i >= 0; i--) { size += who[order[i]].Size; rest[i] = size; }
        for (int i = 0; i < n; i++)
        {
            var p = who[order[i]]; double x = i == n - 1 ? due : Math.Min(p.CargoRoom, due * (p.Size / rest[i]));
            pay[order[i]] = x; due -= x;
        }
        return pay;
    }

    internal static void Step(World w) { Core(w); if (Instruments.On) Instruments.EstateAfter(w); } private static void Core(World w)
    {
        if (Instruments.On) Instruments.EstateDue(w);
        // 人の居ない POP の在庫は常に相続へ回す（旗は焼き込み）
        foreach (var r in w.Regions)
        {
            List<Pop>? payers = null; List<double>? held = null;
            double sum = 0; MoneyStock bonds = default, debts = default;
            foreach (var p in r.Pops)
            {
                if (Lives(p)) continue;
                double s = p.Savings.Value;
                if (s > 0) { (payers ??= new List<Pop>()).Add(p); (held ??= new List<double>()).Add(s); sum += s; }
                bonds += p.BondHoldings; debts += p.Debt;
            }
            if (payers is null && !(bonds > default(MoneyStock)) && !(debts > default(MoneyStock))) continue;
            double live = Living(r);
            if (!(live > 1e-9)) continue;
            if (bonds > default(MoneyStock) || debts > default(MoneyStock))   // 借りも国債と同じ人数の比で継ぐ＝州の借りの和と銀行の家計の与信は動かない
            {
                foreach (var p in r.Pops) if (!Lives(p)) { p.BondHoldings = default; p.Debt = default; }
                double cum = 0; MoneyStock prev = default, prevD = default;
                foreach (var p in r.Pops)
                {
                    if (!Lives(p)) continue;
                    cum += p.Size; MoneyStock upTo = bonds * (cum / live), upToD = debts * (cum / live);
                    p.BondHoldings += upTo - prev; prev = upTo;
                    p.Debt += upToD - prevD; prevD = upToD;
                }
            }
            if (payers is null) continue;
            var heirs = new List<Pop>();
            foreach (var p in r.Pops) if (Lives(p)) heirs.Add(p);
            int big = 0;
            for (int i = 1; i < heirs.Count; i++) if (heirs[i].Size > heirs[big].Size) big = i;
            (heirs[big], heirs[^1]) = (heirs[^1], heirs[big]);
            World.Transfer((w, payers), (w, heirs, null), sum, fromWeights: held);
        }
    }

    /// <summary>月の決済の直前：空の層の稼ぎ（赤字も）・地代・土地税の基の差分・工業レントを、人の居る層へ。払いは移さない＝空の層の払いは自分の貯蓄からだけ出て、残りは <see cref="Step"/> が移す。
    /// <paramref name="absNet"/>・<paramref name="absLand"/>＝口座ごとの不在地主の産地の正味と正の地代（<see cref="Colonial.RemitAbsenteeRent"/> が決済の後に首都へ送る分＝残す）。
    /// 赤字は首都の投資家が払える額だけを残し（<paramref name="absNet"/> をその額へ書き直す）、払えない分は州の人の居る層へ。</summary>
    internal static void PassIncome(World? w, Region r, double[]? absNet, double[]? absLand)
    {
        bool any = false; foreach (var p in r.Pops) if (!Lives(p)) { any = true; break; }
        if (!any) return;
        double live = Living(r);
        if (!(live > 1e-9)) return;
        double cover = w is not null && absNet is not null && Colonial.AbsenteeOwner(w, r) is { } ab ? Math.Max(0, ab.Savings.Value) : 0;
        MoneyPerMonth earned = default, trade = default, land = default, basis = default, industrial = default;
        for (int k = 0; k < r.Pops.Count; k++)
        {
            var p = r.Pops[k];
            double net = absNet is not null && k < absNet.Length ? absNet[k] : 0, keep = net;
            if (net < 0) { keep = -Math.Min(-net, cover); cover += keep; }
            if (Lives(p)) continue;
            if (absNet is not null && k < absNet.Length) absNet[k] = keep;
            MoneyPerMonth stay = new(keep), stayLand = new(absLand is not null && k < absLand.Length ? absLand[k] : 0);
            if (stayLand > p.LandRentPerMonth) stayLand = p.LandRentPerMonth;
            earned += p.EarnedPerMonth - stay; if (ReferenceEquals(p, r.MerchantPop)) trade = p.EarnedPerMonth - stay; p.EarnedPerMonth = stay;
            land += p.LandRentPerMonth - stayLand; p.LandRentPerMonth = stayLand;
            basis += p.LandTaxBasisAdjPerMonth; p.LandTaxBasisAdjPerMonth = default;
            industrial += p.IndustrialRentPerMonth; p.IndustrialRentPerMonth = default;
        }
        if (earned == default && land == default && basis == default && industrial == default) return;
        // 空の商人の稼ぎ（荷の売り上げと流通の取り分）は、まず荷の代金を借りた層へ借りの比で渡す（借りの和まで）。残りと、ほかの空の層の分が人数の比
        double owed = 0; foreach (var p in r.Pops) if (Lives(p)) owed += p.Debt.Value;
        double first = Math.Min(owed, trade.Value);
        if (first > 0)
        {
            earned -= new MoneyPerMonth(first);
            foreach (var p in r.Pops) if (Lives(p) && p.Debt.Value > 0) p.EarnedPerMonth += new MoneyPerMonth(first * (p.Debt.Value / owed));
        }
        double cum = 0, prev = 0;   // 人数の累計の割合の差で配る＝配り切る（Pop.Distribute と同じ形）
        foreach (var p in r.Pops)
        {
            if (!Lives(p)) continue;
            cum += p.Size; double upTo = cum / live, f = upTo - prev; prev = upTo;
            p.EarnedPerMonth += earned * f; p.LandRentPerMonth += land * f;
            p.LandTaxBasisAdjPerMonth += basis * f; p.IndustrialRentPerMonth += industrial * f;
        }
    }

    /// <summary>払いの受け手を 1 人足す：<paramref name="p"/> に人が居ればその層、居なければ同じ州の人の居る層へ <paramref name="amount"/> を人数の比で。</summary>
    internal static void AddReceiver(List<Pop> to, List<double> wt, Region r, Pop p, double amount)
    {
        double live = Lives(p) ? 0 : Living(r);
        if (!(live > 1e-9)) { to.Add(p); wt.Add(amount); return; }
        foreach (var q in r.Pops) if (Lives(q)) { to.Add(q); wt.Add(amount * (q.Size / live)); }
    }
}
