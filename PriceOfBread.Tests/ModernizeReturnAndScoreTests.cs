using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (416) 線 sc の番人（事前登録 measurements/sc_20261019_prereg.txt [6]）。
/// 国力＝世界の総量に対する本国の割合の 6 項（旗 <c>ScoreFromWorldShare</c> は (456) で焼き込んだ）。
/// 期待値は手計算の数値のリテラルで書く（実装の関数から作らない＝同語反復にしない）。
/// </summary>
public class ModernizeReturnAndScoreTests
{
    private static MultiNationSim Four()
        => new([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);

    /// <summary>生産性の乗数を 1.0 に（労働時間の疲労なし・労働組合なし）、州の資本をそろえる。</summary>
    private static World Neutral(MultiNationSim sim, int idx, double industrialization)
    {
        var w = sim.Nations[idx].World;
        var c = w.Coef;
        c.LaborFatigueExp = 1.0; c.LaborFatiguePenalty = 0;
        w.LaborUnion = LaborUnionLaw.Illegal;
        foreach (var r in w.Regions) { r.Industrialization = industrialization; r.OldVintageCapital = 0; r.StrandedVintage = 0; }
        return w;
    }

    // M1〜M3（AI の近代化の信号・AI と既定の対称・安売りの関税・方針の点）は、信号が工業化度の式から工場の儲けへ替わったので FactorySignalTests へ移した（線 fx/investsignal）。

    // ================= S1〜S3 国力の物差し =================

    private static NationalScore.ScoreTerms T(double a, double b, double c, double d, double e, double f) => new(a, b, c, d, e, f);

    [Fact]
    public void 国力の和は100で_全ての量を同じ倍率にしても割合は変わらず_総量0の項は外れる()
    {
        var t = new[] { T(1, 2, 3, 4, 5, 6), T(3, 2, 1, 0, 5, 14), T(6, 6, 6, 0, 10, 0) };
        var s = NationalScore.SharesFromTerms(t);
        Assert.Equal(100.0, s.Sum(), 9);
        // 国 0：兵 1/10・軍事費 2/10・鉄 3/10・動力 4/4・都市 5/20・総人口 6/20 → 平均 (0.1＋0.2＋0.3＋1.0＋0.25＋0.3)/6
        Assert.Equal(100.0 * (0.1 + 0.2 + 0.3 + 1.0 + 0.25 + 0.3) / 6.0, s[0], 9);
        var big = t.Select(x => T(x.Soldiers * 7, x.MilitarySpend * 7, x.Iron * 7, x.Energy * 7, x.UrbanPop * 7, x.TotalPop * 7)).ToArray();
        var sb = NationalScore.SharesFromTerms(big);
        for (int i = 0; i < 3; i++) Assert.Equal(s[i], sb[i], 9);
        // 動力の総量が 0 なら 5 項の平均（国 0：(0.1＋0.2＋0.3＋0.25＋0.3)/5）
        var z = t.Select(x => T(x.Soldiers, x.MilitarySpend, x.Iron, 0, x.UrbanPop, x.TotalPop)).ToArray();
        var sz = NationalScore.SharesFromTerms(z);
        Assert.Equal(100.0 * (0.1 + 0.2 + 0.3 + 0.25 + 0.3) / 5.0, sz[0], 9);
        Assert.Equal(100.0, sz.Sum(), 9);
        // 全ての項が 0 なら 0 点（NaN にしない）
        Assert.Equal(new[] { 0.0, 0.0 }, NationalScore.SharesFromTerms([T(0, 0, 0, 0, 0, 0), T(0, 0, 0, 0, 0, 0)]));
    }

    [Fact]
    public void 国力の素の量は本国の州だけで_鉄は数え鋼は数えず_軍事費は物価水準で割る()
    {
        var w = Neutral(Four(), 0, 0);
        var regs = w.Regions.Where(x => x.Tier != RegionTier.Colonial).ToList();
        Assert.True(regs.Count >= 1);
        foreach (var r in w.Regions) { r.Markets[Catalog.IronId].LastProduced = 0; r.Markets[Catalog.SteelId].LastProduced = 0; r.Markets[Catalog.CoalId].LastSold = 0; r.Markets[Catalog.CrudeOilId].LastSold = 0; r.Markets[Catalog.CoalId].LastDemand = 0; r.Markets[Catalog.CrudeOilId].LastDemand = 0; }
        var home = regs[0];
        home.Markets[Catalog.IronId].LastProduced = 40;
        home.Markets[Catalog.SteelId].LastProduced = 999;        // 鋼は数えない（鉄を 1.0 投入する＝二重計上）
        home.Markets[Catalog.CoalId].LastSold = 10; home.Markets[Catalog.CoalId].LastDemand = 40;   // 満たされた量だけ数える（需要と売れた量の差＝不足は数えない）
        home.Markets[Catalog.CrudeOilId].LastSold = 6; home.Markets[Catalog.CrudeOilId].LastDemand = 60;           // 石炭換算＝6×ColonyFuelOilEnergyRatio（1.5）＝9
        w.Coef.ColonyFuelOilEnergyRatio = 1.5;
        w.LastMilitaryClaimPerMonth = new MoneyPerMonth(30); w.LastSoldierPayPerMonth = new MoneyPerMonth(10); w.PriceLevel = 2.0;
        var t = NationalScore.TermsOf(w);
        Assert.Equal(40.0, t.Iron, 9);
        Assert.Equal(19.0, t.Energy, 9);
        home.Markets[Catalog.CoalId].LastDemand = 4000;   // 不足を増やしても動力の項は増えない
        Assert.Equal(19.0, NationalScore.TermsOf(w).Energy, 9);
        Assert.Equal(20.0, t.MilitarySpend, 9);   // (30＋10)÷2
        double pop = regs.Sum(x => x.Pops.Sum(p => p.Size));
        Assert.Equal(pop, t.TotalPop, 6);
        // 植民地の州は人口も産出も数えない
        var other = regs.Count > 1 ? regs[1] : null;
        if (other is not null)
        {
            double popOther = other.Pops.Sum(p => p.Size);
            other.Markets[Catalog.IronId].LastProduced = 5;
            Assert.Equal(45.0, NationalScore.TermsOf(w).Iron, 9);
            other.Tier = RegionTier.Colonial;
            Assert.Equal(40.0, NationalScore.TermsOf(w).Iron, 9);
            Assert.Equal(pop - popOther, NationalScore.TermsOf(w).TotalPop, 6);
        }
        // NaN は総量に混ぜない
        home.Markets[Catalog.IronId].LastProduced = double.NaN;
        Assert.Equal(0.0, NationalScore.TermsOf(w).Iron);
    }

    [Fact]
    public void 国力は割合で_全国の合計は100で_単独の世界は100か0である()
    {
        // ★(456) 旗 ScoreFromWorldShare は焼き込んだ（旧の腕の対照は消えた＝割合の国力が唯一の物差し）
        var sim = Four();
        sim.Run(2);
        var ws = sim.Nations.ConvertAll(n => n.World);
        var sc = NationalScore.Scores(ws);
        Assert.Equal(100.0, sc.Sum(), 6);
        for (int i = 0; i < ws.Count; i++) Assert.Equal(sc[i], NationalScore.Of(ws[i]), 9);   // Of（世界の総量を自分で求める道）と Scores（呼び手が求める道）が同じ値
        // 外交盤の無い単独の世界＝総量は自分だけ＝正の項の割合は全て 1 → 100
        var solo = new Simulation(NationConfig.France().ToScenario(7), new NullAgent());
        Assert.Equal(100.0, NationalScore.Of(solo.World), 9);
    }

    [Fact]
    public void 外国の持分の風化は同じ持ち主に対し強い受け手ほど速い()
    {
        // (1740) c220tp：旧＝条約港の風化は列強との比（最強に近いほど速い）。新＝持ち主ごとの比＝受け手÷(受け手＋持ち主)×RuleRelaxSpeed。向きは同じ（強い受け手ほど速く戻る・㉜）。
        var sim = Four();
        sim.Run(1);
        var d = sim.Diplomacy;
        var c = sim.Nations[0].World.Coef;
        c.RuleRelaxSpeed = FractionPerQuarter.FromQuarter(0.5);
        var ws = sim.Nations.ConvertAll(n => n.World);
        var sc = NationalScore.Scores(ws);
        int top = Array.IndexOf(sc, sc.Max());
        int low = Array.IndexOf(sc, sc.Min());
        Assert.NotEqual(top, low);
        var ownerP = ws[top].SelfPower!;
        string owner = ownerP.BaseName.Length > 0 ? ownerP.BaseName : ownerP.Name;
        // 最強の国を持ち主にして、他の国の州に外国持分を積む
        for (int i = 0; i < ws.Count; i++)
            if (i != top)
                foreach (var r in ws[i].Regions) { r.ForeignRulers = [owner]; r.ForeignShares = [0.4]; }
        d.ForeignShareFade(c, 3);
        double Share(int i) => ws[i].Regions.Where(r => r.ForeignShares.Length > 0).Average(r => r.ForeignShares[0]);
        int mid = Enumerable.Range(0, ws.Count).Where(i => i != top && i != low).OrderByDescending(i => sc[i]).First();
        Assert.True(sc[mid] > sc[low], "前提：持ち主でない 2 国の国力が違う");
        Assert.True(Share(mid) < Share(low) - 1e-12, "強い受け手のほうが外国持分が残っている（風化の向きが逆）");
    }

}
