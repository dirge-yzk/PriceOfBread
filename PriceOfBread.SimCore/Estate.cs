using System.Collections.Generic;
namespace PriceOfBread.SimCore;

/// <summary>死者の遺産（台帳 A179・設計 root1225_soldierestate.md 版 2・形は〈AI の推奨・確認待ち〉）：先に相続税、次に、産まない層（兵）の残りを同じ州の募集元へ。
/// 民の層の残りは同じ層に残る（子が同じ層に生まれる＝遺族の物）。呼び手は人口の段・疫病・遠征の 3 つ。戦死・戦災・鎮圧は通らない（台帳 A178）。人の居ない層の在庫は EmptyPopEstate。</summary>
internal static class Estate
{
    /// <summary>死んだ層 1 つ：<paramref name="S0"/>＝死ぬ前の人数・<paramref name="N"/>＝死者。</summary>
    internal readonly record struct Dead(Region R, Pop P, double S0, double N);

    /// <summary>請求は全て移す前の貯蓄で組み、走査の後に 1 回で国庫へ。兵の残り（貯蓄・債務・国債）はその後に渡す＝渡った遺産には、この決済の中で同じ月の税が掛からず、生き残った兵の 1 人の分は変わらない。</summary>
    internal static void Settle(World w, List<Dead>? dead)
    {
        if (dead is null) return;
        bool ins = Instruments.On; if (ins) Instruments.ClsEstBegin(dead);
        double rate = Government.InheritanceRate(w.Inheritance), sum = 0;
        var left = new MoneyStock[dead.Count];   // 死者の貯蓄の分（税を払った後は残り）
        List<Pop>? payers = null; List<double>? claims = null, taken = null; List<int>? who = null;
        for (int i = 0; i < dead.Count; i++)
        {
            var (r, p, s0, n) = dead[i]; var sv = p.Savings;
            left[i] = AllGone(dead[i]) ? sv : n * (sv / s0);
            if (!(rate > 0 && sv > default(MoneyStock))) continue;   // 段なし・負の貯蓄は請求なし
            double claim = (left[i] * rate * Politics.RuleDelivery(r, w.Coef)).Value;
            if (claim > 0) { (payers ??= new()).Add(p); (claims ??= new()).Add(claim); (who ??= new()).Add(i); sum += claim; }
        }
        if (sum > 0)
        {
            w.LastEstateDutyPerMonth += World.Transfer((w, payers), (w, null, null), sum, TreasuryCat.OtherIn, fromWeights: claims, taken: taken = new(claims!.Count));
            for (int k = 0; k < taken.Count; k++) left[who![k]] -= new MoneyStock(taken[k]);
        }
        if (ins) Instruments.ClsEstTaxed(dead);
        for (int i = 0; i < dead.Count; i++)
            if (dead[i].P.IsSoldier)
            {
                var d = dead[i]; double part = AllGone(d) ? 1.0 : d.N / d.S0;
                PassOn(d.R, w.Coef, d.P, left[i], d.P.Debt * part, d.P.BondHoldings * part);
            }
        if (ins) Instruments.ClsEstEnd(w, dead);
    }

    /// <summary>死の記帳（World.KillPops）の前に控えた人数 <paramref name="s0"/> と今の人数の差から、死んだ層の一覧を作る。</summary>
    internal static List<Dead> Since(List<Region> homes, List<Pop> pops, List<double> s0)
    {
        var l = new List<Dead>(pops.Count);
        for (int i = 0; i < pops.Count; i++) if (s0[i] - pops[i].Size > 0) l.Add(new(homes[i], pops[i], s0[i], s0[i] - pops[i].Size));
        return l;
    }

    /// <summary>兵の層が丸ごと死んだ（残りの割り算をせず全部を渡す）。民の層は常に割合の式。</summary>
    private static bool AllGone(in Dead d) => d.P.IsSoldier && !(d.P.Size > 0 && d.N < d.S0);

    /// <summary>募集元（給与の単価の母集合と同じ 2 階級）へ、死んだ後の人数の比で渡す。居なければ同じ州の兵でない生きた層へ、それも居なければ動かさない。
    /// 一番大きい層を最後に置いて残りの全部を渡す（EmptyPopEstate と同じ）＝引き算の丸めが小さい層を負にしない。</summary>
    private static void PassOn(Region r, Coefficients c, Pop from, MoneyStock savings, MoneyStock debt, MoneyStock bond)
    {
        if (savings == default && debt == default && bond == default) return;
        var heirs = Living(true); if (heirs.Count == 0) heirs = Living(false);
        if (heirs.Count == 0) return;
        int big = 0; double all = 0;
        for (int i = 0; i < heirs.Count; i++) { all += heirs[i].Size; if (heirs[i].Size > heirs[big].Size) big = i; }
        (heirs[big], heirs[^1]) = (heirs[^1], heirs[big]);
        if (Instruments.On) Instruments.Route("Estate.cs", 0, 'P', 'P');
        MoneyStock s = savings, d = debt, b = bond;
        for (int i = 0; i < heirs.Count; i++)
        {
            bool last = i == heirs.Count - 1; double f = heirs[i].Size / all;
            MoneyStock si = last ? s : savings * f, di = last ? d : debt * f, bi = last ? b : bond * f;
            Pop.Carry(from, heirs[i], si, di, bi);
            s -= si; d -= di; b -= bi;
        }

        List<Pop> Living(bool pool)
        {
            var l = new List<Pop>();
            foreach (var p in r.Pops)
                if (!p.IsSoldier && p.Size > 1e-12 && (!pool || p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB)) l.Add(p);
            return l;
        }
    }
}
