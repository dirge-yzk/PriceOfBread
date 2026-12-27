using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2341) 報道の法の効きは〈届いた新聞のうち、州の取り締まりを逃れて読める分〉から出る。法の段は禁じる範囲だけを決める（台帳 A149・作者「ほとんどの法は、即座に完全な効力を発揮しないので、目標を変更するものにしたい。」）。
/// 盤面＝フランスの単国。便乗の重み 0・全ての層の意識 0・識字 0.5・学んだ中身 1・新聞の届き 0.8・中央の支配 0.6・充足 0.5（州の届き 0.3）。
/// 目標の倍率＝0.75＋0.5×0.8×(1−0.3×禁じる割合)＝国営のみ 1.03・自由報道 1.15。期待は手計算のリテラル。突然変異の表は measurements/m2341_20261227_mut_pr.txt。</summary>
public class PressReachTests
{
    private const int Trad = (int)Ideology.Traditionalism, Lib = (int)Ideology.Liberalism;
    private const double Speed = 0.015, Eps = 1e-12;
    private static readonly CensorshipLaw[] Laws = [CensorshipLaw.StatePressOnly, CensorshipLaw.Censorship, CensorshipLaw.FreePress];

    /// <summary>party＝与党の族。trad・lib＝全ての層の思想の重み（和は 1 でなくてよい）。</summary>
    private static World Board(CensorshipLaw law, int party = 1, double trad = 0.25, double lib = 0.75, double fill = 0.8, double rule = 0.6, double admin = 0.5)
    {
        var w = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()).World;
        Assert.True(w.PoliticsEnabled); Assert.Equal(Speed, w.Coef.ConsciousnessSpeed); Assert.Equal(1.5, w.Coef.UrbanConsciousnessBoost);   // 前提
        w.Coef.BandwagonWeight = 0;
        w.Censorship = law; w.Policy.Censorship = law; w.GoverningParty = party;
        foreach (var r in w.Regions)
        {
            r.Rule = [rule, 1.0 - rule, 0.0, 0.0]; r.AdminFill = admin;
            foreach (var p in r.Pops)
            {
                p.Consciousness = 0; p.Literacy = 0.5; p.SchoolingConvStock = 1; p.NewsFill = fill;
                Array.Clear(p.IdeologyShares); p.IdeologyShares[Trad] = trad; p.IdeologyShares[Lib] = lib;
            }
        }
        return w;
    }

    private static World Stepped(World w) { Politics.Step(w, w.Coef); return w; }
    private static Pop Rural(World w, int region = 0) => w.Regions[region].Pops.First(p => p.IsCommoner && !p.IsUrban);
    private static Pop Town(World w) => w.AllPops().First(p => p.IsUrban);
    private static long[] Bits(World w) => [.. w.AllPops().Select(p => BitConverter.DoubleToInt64Bits(p.Consciousness))];

    [Fact]
    public void T1_国営のみは届いた新聞のうち州の届きの分だけを消す()
    {
        var state = Stepped(Board(CensorshipLaw.StatePressOnly)); var free = Stepped(Board(CensorshipLaw.FreePress));
        Assert.Equal(0.007725, Rural(state).Consciousness, Eps);     // 0.015×0.5×1.03
        Assert.Equal(0.008625, Rural(free).Consciousness, Eps);      // 0.015×0.5×1.15
        Assert.Equal(0.0115875, Town(state).Consciousness, Eps);     // 町は 1.5 倍
        int n = 0;
        foreach (var (a, b) in state.AllPops().Zip(free.AllPops())) { n++; Assert.Equal(0.895652173913, a.Consciousness / b.Consciousness, 1e-9); }   // 1.03÷1.15
        Assert.True(n > 50, $"前提：層の数 {n}");
    }

    [Theory]
    [InlineData(1, 0.25, 0.75, 0.0084)]      // 与党は自由：反対は 0.25＝0.75＋0.4×(1−0.3×0.25)＝1.12
    [InlineData(1, 0.5, 1.5, 0.0084)]        // 思想の和が 2 でも割合で読む
    [InlineData(0, 0.25, 0.75, 0.00795)]     // 与党は保守：反対は 0.75＝1.06
    [InlineData(2, 0.25, 0.75, 0.007725)]    // 与党は社会：全て反対＝国営のみと同じ 1.03
    public void T2_検閲は与党の族でない思想の割合だけを消す(int party, double trad, double lib, double want)
        => Assert.All(Stepped(Board(CensorshipLaw.Censorship, party, trad, lib)).AllPops().Where(p => !p.IsUrban), p => Assert.Equal(want, p.Consciousness, Eps));

    [Theory]
    [InlineData(1, 0.0, 1.0, CensorshipLaw.FreePress)]        // 与党の族だけの層
    [InlineData(1, 1.0, 0.0, CensorshipLaw.StatePressOnly)]   // 反対の族だけの層
    [InlineData(0, 1.0, 0.0, CensorshipLaw.FreePress)]
    [InlineData(0, 0.0, 1.0, CensorshipLaw.StatePressOnly)]
    [InlineData(0, 0.0, 0.0, CensorshipLaw.FreePress)]        // 思想がまだ無い層は保守とみなす
    [InlineData(1, 0.0, 0.0, CensorshipLaw.StatePressOnly)]
    public void T3_検閲の端は自由報道と国営のみに全ビットで合う(int party, double trad, double lib, CensorshipLaw same)
        => Assert.Equal(Bits(Stepped(Board(same, party, trad, lib))), Bits(Stepped(Board(CensorshipLaw.Censorship, party, trad, lib))));

    [Theory]
    [InlineData(0.0, 0.6, 0.5, 0.005625)]    // 新聞が 1 部も届かない＝0.015×0.5×0.75
    [InlineData(0.8, 0.0, 0.5, 0.008625)]    // 中央の支配が 0＝取り締まれない
    [InlineData(0.8, 0.6, 0.0, 0.008625)]    // 役人の役務が 0＝取り締まれない
    public void T4_新聞か支配か充足のどれかが0なら3つの段は同じ(double fill, double rule, double admin, double want)
    {
        var all = Laws.Select(l => Stepped(Board(l, fill: fill, rule: rule, admin: admin))).ToArray();
        Assert.Equal(want, Rural(all[0]).Consciousness, Eps);
        Assert.Equal(Bits(all[0]), Bits(all[1])); Assert.Equal(Bits(all[0]), Bits(all[2]));
    }

    [Fact]
    public void T5_取り締まりは州ごと_届きの違う2州で国営のみの意識が違う()
    {
        var w = Board(CensorshipLaw.StatePressOnly);
        w.Regions[1].AdminFill = 0; w.Regions[2].AdminFill = 1.0;
        Stepped(w);
        Assert.Equal(0.007725, Rural(w, 0).Consciousness, Eps);   // 届き 0.3＝1.03
        Assert.Equal(0.008625, Rural(w, 1).Consciousness, Eps);   // 届き 0＝1.15
        Assert.Equal(0.006825, Rural(w, 2).Consciousness, Eps);   // 届き 0.6＝0.91
    }

    [Fact]
    public void T6_段を替えた四半期に意識は寄りの速さの分だけ動き_新聞は変わらない()
    {
        var w = Board(CensorshipLaw.StatePressOnly);
        foreach (var p in w.AllPops()) p.Consciousness = 0.575;       // 町でない層の自由報道の釣り合い＝0.5×1.15
        Stepped(w);
        Assert.Equal(0.5741, Rural(w).Consciousness, Eps);            // 0.575＋0.015×(0.515−0.575)
        Assert.All(w.AllPops(), p => Assert.Equal(0.8, p.NewsFill));
        w.Censorship = CensorshipLaw.FreePress; w.Policy.Censorship = CensorshipLaw.FreePress;
        Stepped(w);
        Assert.Equal(0.5741135, Rural(w).Consciousness, Eps);         // 戻る側も同じ速さ：0.5741＋0.015×(0.575−0.5741)
    }

    [Fact]
    public void T7_州の届きは支配と充足の積で_法の浸透と同じ物を読む()
    {
        var w = Board(CensorshipLaw.StatePressOnly);
        Assert.Equal(0.3, Politics.RegionStateReach(w.Regions[0]), Eps);
        Assert.Equal(0.3, Politics.StateReach(w, w.Coef), Eps);
        w.Regions[0].AdminFill = double.NaN; Assert.Equal(0.0, Politics.RegionStateReach(w.Regions[0]));    // 数でない充足は 0（取り締まれない）
        w.Regions[0].AdminFill = 1.0; w.Regions[0].Rule = []; Assert.Equal(1.0, Politics.RegionStateReach(w.Regions[0]));   // 区分の無い州は支配 1
    }

    /// <summary>開幕の置き（寄り切った所）も四半期の歩と同じ式で、州ごとの届きを読む。開幕は議会がまだ開いておらず、与党は初期値の保守・思想の和は 0＝検閲の国は禁じる分 0 から始まる。</summary>
    [Theory]
    [InlineData(CensorshipLaw.StatePressOnly, 0.515, 0.575)]
    [InlineData(CensorshipLaw.Censorship, 0.575, 0.575)]
    [InlineData(CensorshipLaw.FreePress, 0.575, 0.575)]
    public void T8_開幕の置きも州の届きを読む(CensorshipLaw law, double policed, double unpoliced)
    {
        Assert.Equal(0, new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()).World.GoverningParty);   // 前提：初期値は保守
        var w = Board(law, party: 0, trad: 0, lib: 0);
        w.Regions[1].AdminFill = 0;
        Politics.OpenConsciousness(new List<World> { w });
        Assert.Equal(policed, Rural(w, 0).Consciousness, Eps);
        Assert.Equal(unpoliced, Rural(w, 1).Consciousness, Eps);
    }
}
