using System;
using System.Collections.Generic;
namespace PriceOfBread.SimCore;

/// <summary>人の居ない層（人数 1e-12 以下）に立った物を、同じ州の人の居る層へ人数の比で渡す 1 か所（(2288) c356ep・形は〈AI の推奨・確認待ち〉）。
/// 月の決済の直前＝その月の稼ぎと地代（<see cref="PassIncome"/>）・州の月の後の払い＝受け手の選び（<see cref="AddReceiver"/>）・人口の段の頭＝貯蓄と国債（<see cref="Step"/>）。州に人が居なければ動かさない。借りは動かさない。</summary>
internal static class EmptyPopEstate
{
    internal static bool Lives(Pop p) => p.Size > 1e-12;

    private static double Living(Region r) { double live = 0; foreach (var p in r.Pops) if (Lives(p)) live += p.Size; return live; }

    internal static void Step(World w) { Core(w); if (Instruments.On) Instruments.EstateAfter(w); } private static void Core(World w)
    {
        if (Instruments.On) Instruments.EstateDue(w);
        // 人の居ない POP の在庫は常に相続へ回す（旗は焼き込み）
        foreach (var r in w.Regions)
        {
            List<Pop>? payers = null; List<double>? held = null;
            double sum = 0; MoneyStock bonds = default;
            foreach (var p in r.Pops)
            {
                if (Lives(p)) continue;
                double s = p.Savings.Value;
                if (s > 0) { (payers ??= new List<Pop>()).Add(p); (held ??= new List<double>()).Add(s); sum += s; }
                bonds += p.BondHoldings;
            }
            if (payers is null && !(bonds > default(MoneyStock))) continue;
            double live = Living(r);
            if (!(live > 1e-9)) continue;
            if (bonds > default(MoneyStock))
            {
                foreach (var p in r.Pops) if (!Lives(p)) p.BondHoldings = default;
                double cum = 0; MoneyStock prev = default;
                foreach (var p in r.Pops)
                {
                    if (!Lives(p)) continue;
                    cum += p.Size; MoneyStock upTo = bonds * (cum / live);
                    p.BondHoldings += upTo - prev; prev = upTo;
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
        MoneyPerMonth earned = default, land = default, basis = default, industrial = default;
        for (int k = 0; k < r.Pops.Count; k++)
        {
            var p = r.Pops[k];
            double net = absNet is not null && k < absNet.Length ? absNet[k] : 0, keep = net;
            if (net < 0) { keep = -Math.Min(-net, cover); cover += keep; }
            if (Lives(p)) continue;
            if (absNet is not null && k < absNet.Length) absNet[k] = keep;
            MoneyPerMonth stay = new(keep), stayLand = new(absLand is not null && k < absLand.Length ? absLand[k] : 0);
            if (stayLand > p.LandRentPerMonth) stayLand = p.LandRentPerMonth;
            earned += p.EarnedPerMonth - stay; p.EarnedPerMonth = stay;
            land += p.LandRentPerMonth - stayLand; p.LandRentPerMonth = stayLand;
            basis += p.LandTaxBasisAdjPerMonth; p.LandTaxBasisAdjPerMonth = default;
            industrial += p.IndustrialRentPerMonth; p.IndustrialRentPerMonth = default;
        }
        if (earned == default && land == default && basis == default && industrial == default) return;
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
