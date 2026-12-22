using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2168) c332we 戦争の入口の 1 本の門（貯めない陸の余り）の機構の試験。事前登録 measurements/m2168_20261222_prereg_we.txt の T1〜T7。
/// 盤面は試験の中で置く。期待は試験の側の式（陸の余り÷(戦線の数＋1)×投射 と 標的の LandPower×(1−τ²)）で置き、エンジンの門の関数（LandSurplusGate）は呼ばない。</summary>
public class WarEntryLandSurplusTests
{
    private static MultiNationSim Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        w.FiscalFundingRatio = new Share(1.0);
        foreach (int g in new[] { Catalog.SailingShipId, Catalog.SteamshipId, Catalog.CannedFoodId, Catalog.QuinineId }) w.Region.Markets[g].Stock = 1e6;
        return sim;
    }

    private static void Ally(Diplomacy d, Power a, Power b)
    {
        var set = (HashSet<long>)typeof(Diplomacy).GetField("_alliance", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(d)!;
        set.Add((long)typeof(Diplomacy).GetMethod("Key", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [a, b])!);
    }

    private static int CountFronts(Diplomacy d, Power p) => d.Wars.Count(w => w.A == p || w.B == p);

    /// <summary>門を通るのに要る陸の余り（試験の側の式）。</summary>
    private static double Need(Diplomacy d, Coefficients c, Power self, Power t)
    {
        double tau = d.Tension(self, t) / c.WarDeclareTension;
        return t.LandPower * (1 - tau * tau) / d.Projection(self, t, c) * (CountFronts(d, self) + 1);
    }

    /// <summary>陸の余りを十分に置けば力の門の他も全て通る弱小の抽象の標的（標的の兵 1・海軍の割合 0・緊張 0 にそろえる）。</summary>
    private static List<Power> OpenTargets(MultiNationSim sim)
    {
        var d = sim.Diplomacy; var w = sim.Nations[0].World; var me = w.SelfPower!;
        var res = new List<Power>();
        foreach (var t in d.Powers.Where(p => p.Nation is null && p.ColonyList.Count > 0 && d.RankOf(p) == PowerRank.Minor && d.Suzerain(p) is null).ToList())
        {
            t.Military = 1.0; t.NavalShare = new Share(0.0);
            d.SeedTension(me, t, 0);
            me.LandSurplus = 1e12;
            if (w.CanInvade(t, out _) && d.Projection(me, t, sim.Coef) > 0) res.Add(t);
        }
        return res;
    }

    [Fact]
    public void T1_戦線が1つ増えると門が締まる()
    {
        var sim = Board(); var d = sim.Diplomacy; var c = sim.Coef; var w = sim.Nations[0].World; var me = w.SelfPower!; var fr = sim.Nations[1].World.SelfPower!;
        var t = OpenTargets(sim).First();
        Assert.Equal(0, CountFronts(d, me));   // 前提：戦争なし
        me.LandSurplus = 1.5 * Need(d, c, me, t);   // 戦線 0＋1 で割って 1.5 倍＝開く・戦線 1＋1 で割ると 0.75 倍＝閉じる
        Assert.True(w.CanInvade(t, out string why0), $"戦線 0 で開かない（{why0}）");
        d.Wars.Add(new War { A = me, B = fr, Months = 1 });   // 標的とは別の戦争を 1 つ足す
        Assert.False(w.CanInvade(t, out string why1));
        Assert.Equal("陸の余りが不足", why1);
    }

    [Fact]
    public void T2_遠い標的ほど閉じる()
    {
        var sim = Board(); var d = sim.Diplomacy; var c = sim.Coef; var w = sim.Nations[0].World; var me = w.SelfPower!;
        var ts = OpenTargets(sim);
        Assert.True(ts.Count >= 2, $"対照：開く標的が 2 つ無い（{ts.Count}）");
        var near = ts.OrderByDescending(t => d.Projection(me, t, c)).First();
        var far = ts.OrderBy(t => d.Projection(me, t, c)).First();
        double pn = d.Projection(me, near, c), pf = d.Projection(me, far, c);
        Assert.True(pn > 1.1 * pf, $"前提：投射の差が小さい（近 {pn}・遠 {pf}）");
        Assert.Equal(near.LandPower, far.LandPower);   // 前提：標的の陸の力は同じ（兵 1・海軍 0）＝違いは投射だけ
        me.LandSurplus = Math.Sqrt(Need(d, c, me, near) * Need(d, c, me, far));
        Assert.True(w.CanInvade(near, out string whyN), $"近い標的で開かない（{whyN}）");
        Assert.False(w.CanInvade(far, out string whyF));
        Assert.Equal("陸の余りが不足", whyF);
    }

    [Fact]
    public void T3_同盟国は陸の余りが十分でも攻めない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("スウェーデン")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var d = sim.Diplomacy; var w = sim.Nations[0].World; var me = w.SelfPower!;
        var swe = d.Powers.Find(p => p.Name == "スウェーデン")!;
        Assert.True(swe.Nation is not null && d.RankOf(swe) == PowerRank.Minor, "前提が崩れた：標的が実在の弱小国でない");
        me.LandSurplus = 1e12;
        Ally(d, me, swe);
        Assert.False(w.CanInvade(swe, out string why));
        Assert.Equal("同盟国", why);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    public void T4_陸の余りが負かNaNなら閉じる(double ls)
    {
        var sim = Board(); var w = sim.Nations[0].World; var me = w.SelfPower!;
        var t = OpenTargets(sim).First();
        me.LandSurplus = ls;
        Assert.False(w.CanInvade(t, out string why));
        Assert.Equal("陸の余りが不足", why);
        me.LandSurplus = 1e12;
        Assert.True(w.CanInvade(t, out _), "対照：十分な余りでは開く");
    }

    [Fact]
    public void T5_プレイヤーとAIが同じ盤面で同じ答えを返す()
    {
        var sim = Board(); var d = sim.Diplomacy; var c = sim.Coef; var w = sim.Nations[0].World; var me = w.SelfPower!;
        var ts = OpenTargets(sim);
        int n = 0;
        foreach (double k in new[] { 0.5, 2.0 })
            foreach (var t in ts)
            {
                me.LandSurplus = k * Need(d, c, me, t);
                me.IsPlayer = false; bool ai = w.CanInvade(t, out string ra);
                me.IsPlayer = true; bool pl = w.CanInvade(t, out string rp);
                Assert.Equal(ai, pl); Assert.Equal(ra, rp);
                Assert.Equal(k > 1, ai);   // 式の側の期待：2 倍なら開き、半分なら閉じる
                n++;
            }
        Assert.True(n >= 2, $"対照：比べた件数が少ない（{n}）");
    }

    [Fact]
    public void T6_調停は陸の余りが当事国の陸の力の大きい方を投射で越えると開く()
    {
        var sim = new MultiNationSim(Array.ConvertAll(new[] { "フランス", "スペイン", "イギリス" }, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var d = sim.Diplomacy; var c = sim.Coef;
        var g = sim.Nations[0].World.SelfPower!; var a = sim.Nations[1].World.SelfPower!; var b = sim.Nations[2].World.SelfPower!;
        a.Military = 1000; b.Military = 500;
        var war = new War { A = a, B = b, Score = 0, Months = 24 };
        d.Wars.Add(war);
        double reach = Math.Min(d.Projection(g, a, c), d.Projection(g, b, c));
        double need = Math.Max(a.LandPower, b.LandPower) / reach * (CountFronts(d, g) + 1);
        Assert.True(need > 0 && double.IsFinite(need), $"前提：要る余り {need}");
        g.LandSurplus = 1.25 * need;
        Assert.True(d.CanOfferPeace(g, war, c, out string why), $"余りが足りるのに調停できない（{why}）");
        g.LandSurplus = 0.8 * need;
        Assert.False(d.CanOfferPeace(g, war, c, out why));
        Assert.Equal("陸の余りが不足", why);
    }

    [Fact]
    public void T7_陸の余りは相手の陸の力を敵意で配った分と内的秩序を引く()
    {
        // 観測できる量だけで確かめる：相手（仏）の陸の練度を 2 倍にすると相手の LandPower が 2 倍になり、敵意の重み（練度を読まない）は変わらない。
        // ⇒ 英の余りは〈重み×仏の LandPower の増え〉だけ減り（0＜減り≦増え）、仏の余りは自分の LandPower の増えだけ増える。
        var sim = Board(); var d = sim.Diplomacy; var c = sim.Coef;
        var gb = sim.Nations[0].World.SelfPower!; var fr = sim.Nations[1].World.SelfPower!;
        fr.ArmySkillMul = 1.0;
        ArmyShape.Compute(d, c);
        double gb0 = gb.LandSurplus, fr0 = fr.LandSurplus, lp0 = fr.LandPower;
        Assert.True(lp0 > 0, $"前提：仏の陸の力が正（{lp0}）");
        Assert.True(double.IsFinite(gb0) && double.IsFinite(fr0), "前提：余りが有限");
        fr.ArmySkillMul = 2.0;
        ArmyShape.Compute(d, c);
        double drop = gb0 - gb.LandSurplus, rise = fr.LandSurplus - fr0, dlp = fr.LandPower - lp0;
        Assert.True(Math.Abs(dlp - lp0) <= 1e-9 * lp0, $"前提：仏の陸の力が 2 倍にならない（{lp0}→{fr.LandPower}）");
        Assert.True(drop > 0 && drop <= dlp * (1 + 1e-9), $"英の余りの減り {drop} が (0, 仏の増え {dlp}] にない");
        Assert.True(Math.Abs(rise - dlp) <= 1e-9 * dlp + 1e-12, $"仏の余りの増え {rise} が自分の陸の力の増え {dlp} と違う");
    }
}
