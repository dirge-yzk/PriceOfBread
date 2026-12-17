using System.Collections.Generic;
using PriceOfBread.App.ViewModels;
using PriceOfBread.Runner;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1923) c270sm 5-17：画面の釦と PlayHarness の補助の動詞は AI と同じ口 World.SetSubsidy(on)（率＝max(0, 1−値段÷mc)）を通る。
/// 事前登録 measurements/m1923_20261215_prereg_sm.txt（G4・G5）。盤面は試験の中で置き、期待は値段を mc の 0.5 倍・2 倍に置いた手の数（0.5 と 0）。</summary>
public class SubsidyVerbTests
{
    private static World Board() => new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789).Nations[0].World;

    private static double Mc(Producer p, Region r, World w) => EconomyStep.MineralSelfCost(p, r, w.Coef, w) + EconomyStep.InputCostPerUnit(p, r, r, w.Coef);

    /// <summary>補助の掛かる工場（民間の持分がある・mc が正で有限・値段を動かしても mc が変わらない）。</summary>
    private static bool Usable(World w, int ri, int gi, out Producer p, out double mc)
    {
        var r = w.Regions[ri]; p = World.FindFactory(r, gi)!; mc = 0;
        if (p is null || p.IsRgo || World.StateProfitShare(p) >= 1.0 || !w.CanSubsidize(ri, gi).Ok) return false;
        if (!(p.BuiltScale > 1e-9 || p.StateTarget > 0 || p.ConstructionLeft > 0 || p.Scale - p.BuiltScale > 1e-9)) return false;
        mc = Mc(p, r, w);
        if (!(mc > 1e-6) || !double.IsFinite(mc)) return false;
        double keep = r.Markets[gi].Price;
        r.Markets[gi].Price = 0.5 * mc; double m2 = Mc(p, r, w);
        r.Markets[gi].Price = keep;
        return m2 == mc;
    }

    [Fact]
    public void G4_動詞の入は値段とmcから率を書き黒字なら0で率の数は拒む()
    {
        var w = Board();
        int ri = -1, gi = -1; Producer? p = null; double mc = 0;
        for (int i = 0; i < w.Regions.Count && p is null; i++)
            foreach (var g in Catalog.Goods)
                if (Usable(w, i, g.Id, out var q, out var m)) { ri = i; gi = g.Id; p = q; mc = m; break; }
        Assert.True(p is not null, "対照：補助の掛かる工場が盤面に無い");
        var r = w.Regions[ri];
        string rn = r.Name, gn = Catalog.Goods[gi].Name;
        r.Markets[gi].Price = 0.5 * mc;   // 赤字：率＝1−0.5＝0.5
        string on = PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} 入");
        Assert.StartsWith("補助金", on);
        Assert.Equal(0.5, p!.SubsidyRate.Value, 12);
        string off = PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} 切");
        Assert.StartsWith("補助金", off);
        Assert.Equal(0.0, p.SubsidyRate.Value);
        r.Markets[gi].Price = 2.0 * mc;   // 黒字：入でも率 0（旧の形は率 1.0 を書いた）
        PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} 入");
        Assert.Equal(0.0, p.SubsidyRate.Value);
        r.Markets[gi].Price = 0.5 * mc;
        foreach (string bad in new[] { "0.5", "1.0", "NaN" })
        {
            string res = PlayHarness.RunVerb(w, $"!subsidy {rn} {gn} {bad}");
            Assert.StartsWith("⚠", res); Assert.Contains("読めない", res);
        }
        Assert.Equal(0.0, p.SubsidyRate.Value);   // 拒んだ語は率を書かない
    }

    [Fact]
    public void G5_画面の釦の口は全ての州で同じ口を通り入切はboolで渡る()
    {
        var w = Board();
        int gi = -1; var sites = new List<(int Ri, Producer P, double Mc)>();
        foreach (var g in Catalog.Goods)
        {
            sites.Clear();
            for (int i = 0; i < w.Regions.Count; i++)
                if (Usable(w, i, g.Id, out var q, out var m)) sites.Add((i, q, m));
            if (sites.Count >= 2) { gi = g.Id; break; }
        }
        Assert.True(gi >= 0, "対照：補助の掛かる工場が 2 つの州にある財が無い");
        var (r0, p0, mc0) = sites[0]; var (r1, p1, mc1) = sites[1];
        w.Regions[r0].Markets[gi].Price = 0.5 * mc0;   // 赤字の州：0.5
        w.Regions[r1].Markets[gi].Price = 2.0 * mc1;   // 黒字の州：0
        GameViewModel.SetSubsidyAllRegions(w, gi, true);
        Assert.Equal(0.5, p0.SubsidyRate.Value, 12);
        Assert.Equal(0.0, p1.SubsidyRate.Value);
        GameViewModel.SetSubsidyAllRegions(w, gi, false);
        Assert.Equal(0.0, p0.SubsidyRate.Value);
        // 釦：入切は bool で渡る（率の数を書く口でない）・率が 0.5 未満でも入と読む
        var got = new List<bool>();
        var d = new ProdDetail(w, gi, () => { }, 0.2, b => got.Add(b));
        Assert.True(d.SubsidyOn, "率 0.2 の補助が切に見える（旧の読み〈率≧0.5〉）");
        d.SubsidyOn = false; d.SubsidyOn = true;
        Assert.Equal(new[] { false, true }, got);
    }
}
