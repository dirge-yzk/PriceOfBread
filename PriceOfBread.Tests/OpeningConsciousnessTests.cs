using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>開幕の政治意識：助走は政治を止めるので、助走の終わりに意識と思想の取り分を盤面から置く（置かないと全員が 0 で始まり、四半期 0 の政治資本の上限がどの国でも同じになる）。
/// 期待値は試験の中で式と係数から作る（Politics の目標の関数は呼ばない）。</summary>
public class OpeningConsciousnessTests
{
    private static MultiNationSim Warm()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new UtilityAgent());
        foreach (var n in sim.Nations) foreach (var p in n.World.AllPops()) Assert.Equal(0.0, p.Consciousness);   // 前提：構築の値は 0
        sim.WarmupEconomy(2);
        return sim;
    }

    private static double Median(double[] v) { Array.Sort(v); return v[v.Length / 2]; }

    /// <summary>設計の式：識字×受けた教育の中身×都市の倍、に読める新聞の分を掛ける（便乗は 0・(2341) 読める分＝新聞の届き×(1−州の中央の支配×行政の充足×禁じる割合)。開幕は与党が初期値の保守・思想がまだ無い＝検閲の国は何も禁じない）。受けた教育の中身は、本国の州なら開幕の教育の法の値。植民地を持つ国では、助走の間に駐屯の移りで兵が州をまたぎ、辞めた兵が移った先の民の層へ入る＝現地住民（教育の法なしの 0.1）の分が本国の層にもわずかに混ざるので、層の欄の値を読み、本国の民の層は法の値から 0.01 の内と確かめる（2 つの値の間にある事を確かめる）。</summary>
    private static double Expected(World w, Region r, Pop p)
    {
        var c = w.Coef;
        double school = w.EducationLaw is EducationLaw.Public or EducationLaw.Compulsory ? 1.0 : w.EducationLaw == EducationLaw.Religious ? 0.15 : 0.1;
        if (w.Regions.Any(x => x.Tier == RegionTier.Colonial))
        {
            Assert.InRange(p.SchoolingConvStock, 0.1 - 1e-9, school + 1e-9);
            if (r.Tier != RegionTier.Colonial && !p.IsSoldier) Assert.True(school - p.SchoolingConvStock <= 0.01, $"{r.Name} 階級 {p.ClassId}：本国の層の中身 {p.SchoolingConvStock:R} が法の値 {school} から離れた");
            school = p.SchoolingConvStock;
        }
        Assert.Equal(4, r.Rule.Length); Assert.Equal(0, w.GoverningParty);   // 前提：州の支配は置いてある・議会はまだ開いていない
        double banned = w.Censorship == CensorshipLaw.StatePressOnly ? 1.0 : 0.0;
        double x = p.Literacy * school * (p.IsUrban ? c.UrbanConsciousnessBoost : 1.0) * (0.75 + 0.5 * p.NewsFill * (1 - r.Rule[0] * r.AdminFill * banned));
        return Math.Min(1.0, x);
    }

    [Fact]
    public void 助走の直後の意識は目標の式の値で_思想の取り分も有る()
    {
        var sim = Warm();
        int n = 0, positive = 0, colonial = 0;
        foreach (var nation in sim.Nations)
        {
            var w = nation.World;
            Assert.True(w.PoliticsEnabled, "前提：政治の旗は助走の前の値へ戻っている");
            foreach (var r in w.Regions) foreach (var p in r.Pops)
            {
                Assert.Equal(1.0, p.IdeologyShares.Sum(), 9);
                if (!(p.Size > 0)) continue;   // 人の居ない層は受けた教育の中身を持たない（重み 0＝どこにも数えない）
                n++; if (r.Tier == RegionTier.Colonial) colonial++;
                double want = Expected(w, r, p);
                Assert.True(Math.Abs(want - p.Consciousness) <= 1e-12, $"{r.Name}（{r.Tier}）階級 {p.ClassId}・{p.Size:R} 千人：意識 {p.Consciousness:R} ≠ 式 {want:R}（受けた教育の中身 {p.SchoolingConvStock:R}）");
                if (p.Consciousness > 0) positive++;
            }
            Assert.True(double.IsNaN(Ideologies.CultureSplitOf(w, w.Regions[0].Culture)), "文化の分断の表は使い終わったら消える");
        }
        Assert.True(positive > n / 2 && colonial > 50, $"対照：意識が正の層が半分より多い（{positive}/{n}）・植民地の層も見た（{colonial}）");
    }

    /// <summary>(2341) 上の盤（助走 2 四半期）では新聞がまだほとんど届かず、報道の項が見えない。本物の開幕（StartWarmup）で、読める新聞の分と州の取り締まりが開幕の意識に入っている事を見る。</summary>
    [Fact]
    public void 本物の開幕の意識は読める新聞の分だけ高く_国営のみの国では州の取り締まりの分だけ低い()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new UtilityAgent());
        sim.StartWarmup();
        int policed = 0, read = 0; var laws = new System.Collections.Generic.HashSet<CensorshipLaw>();
        foreach (var w in sim.Nations.Select(x => x.World))
        {
            Assert.Equal(0, w.GoverningParty); laws.Add(w.Censorship);
            foreach (var r in w.Regions) foreach (var p in r.Pops)
            {
                if (!(p.Size > 0)) continue;
                Assert.Equal(4, r.Rule.Length);
                double cut = w.Censorship == CensorshipLaw.StatePressOnly ? r.Rule[0] * r.AdminFill : 0;
                double x = p.Literacy * p.SchoolingConvStock * (p.IsUrban ? 1.5 : 1.0);
                Assert.Equal(Math.Min(1.0, x * (0.75 + 0.5 * p.NewsFill * (1 - cut))), p.Consciousness, 1e-12);
                if (x * p.NewsFill > 1e-3) { read++; if (cut > 0.01) policed++; }
            }
        }
        Assert.Equal(3, laws.Count);   // 対照：3 つの段の国が全て居る
        Assert.True(policed > 50 && read > policed, $"対照：新聞を読む層 {read}・そのうち取り締まりで減る層 {policed}");
    }

    /// <summary>政治資本の上限＝重み×（正統性＋支持）から、設計の式で支持の分だけを取り出す。正統性は四半期 0 の押し切りで大きく動くので、上限そのものの差では思想の有無が読めない。</summary>
    private static double SupportPart(World w, double legitimacyAtHead) => w.PoliticalCapitalMax / (w.Coef.MandateWeight * w.Coef.MandateSpendRate) - legitimacyAtHead;

    [Fact]
    public void 四半期0の政治資本の上限は国の思想から出て国ごとに違い_支持の分は次の四半期に近い()
    {
        var sim = Warm();
        var worlds = sim.Nations.Select(x => x.World).ToArray();
        double[] Head() => worlds.Select(w => w.Legitimacy).ToArray();
        var l0 = Head();
        sim.StepQuarter();
        var cap0 = worlds.Select(w => w.PoliticalCapitalMax).ToArray();
        var s0 = worlds.Select((w, i) => SupportPart(w, l0[i])).ToArray();
        var l1 = Head();
        sim.StepQuarter();
        var s1 = worlds.Select((w, i) => SupportPart(w, l1[i])).ToArray();
        int distinct = cap0.Select(v => Math.Round(v, 6)).Distinct().Count();
        Assert.True(distinct > worlds.Length / 2, $"国ごとに違う（{distinct}/{worlds.Length}）");
        double gap = Median(s0.Zip(s1, (a, b) => Math.Abs(a - b)).ToArray());
        double spread = s1.Max() - s1.Min();
        Assert.True(gap < 0.02 * spread, $"四半期 0 と 1 の支持の差の中央 {gap}・国の間の幅 {spread}");
    }

    /// <summary>設計の式：重み×（正統性＋支持）。支持＝思想の取り分を〈人数×意識〉の重みで平均し、今の政体の座標との近さ（-1〜2）を 0〜1 へ直した値。欄を書く関数と国の思想の集計は呼ばない。</summary>
    private static double ExpectedCap(World w)
    {
        var c = w.Coef;
        var agg = new double[Ideologies.Count]; double total = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops)
        {
            double x = p.Size * p.Consciousness; total += x;
            for (int k = 0; k < agg.Length; k++) agg[k] += x * p.IdeologyShares[k];
        }
        Assert.True(total > 0, "前提：意識のある層が居る");
        for (int k = 0; k < agg.Length; k++) agg[k] /= total;
        double near = Ideologies.SupportAt(agg, PoliticalQuantities.DriftedPolityCoord(w.Polity, w.Suffrage, c), c.IdeologyAffinitySlope);
        return c.MandateWeight * c.MandateSpendRate * (w.Legitimacy + (near + 1.0) / 3.0);
    }

    /// <summary>最初の画面と、施行より前に決める AI の門は、1 日も進めない盤面の欄をそのまま読む。</summary>
    [Fact]
    public void 助走の直後の政治資本の上限の欄は置いた思想の式の値で_国ごとに違う()
    {
        var worlds = Warm().Nations.Select(x => x.World).ToArray();
        foreach (var w in worlds) Assert.Equal(ExpectedCap(w), w.PoliticalCapitalMax, 12);
        int distinct = worlds.Select(w => Math.Round(w.PoliticalCapitalMax, 6)).Distinct().Count();
        Assert.True(distinct > worlds.Length / 2, $"国ごとに違う（{distinct}/{worlds.Length}）");
    }

    /// <summary>(2304) 0 の 383 ①：開幕の置き（Politics.OpenConsciousness）は、四半期の末の締めと同じ文化の分断の表を作ってから思想の取り分を出す。
    /// 助走なしの同じ種の双子の盤を 2 つ作る。A＝本物の開幕の置き。B＝A が置いた意識をそのまま写し、思想の取り分だけ（表を試験の中で作る／作らない）で出し直す。
    /// 表を作る行を抜くと A は表なしの B と同じになり、表ありの B と食い違う（国民主義の取り分が、複数の国にまたがる文化の層だけ増える）。</summary>
    [Fact]
    public void 開幕の置きは文化の分断の表を作ってから思想の取り分を出す()
    {
        var nations = WorldData.Nations();
        var a = new MultiNationSim(nations, 1789UL, _ => new NullAgent());
        var withTable = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent());
        var noTable = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent());
        var wa = a.Nations.Select(n => n.World).ToList();
        var wt = withTable.Nations.Select(n => n.World).ToList();
        var wn = noTable.Nations.Select(n => n.World).ToList();
        Assert.All(wa.Concat(wt).Concat(wn), w => Assert.True(w.PoliticsEnabled));
        Politics.OpenConsciousness(wa);   // 本物の開幕の置き（1 回）
        for (int i = 0; i < wa.Count; i++)   // 双子 B：A の意識を写す（同じ種の開幕の思想の取り分から始まる）
            foreach (var (pa, (pt, pn)) in wa[i].AllPops().Zip(wt[i].AllPops().Zip(wn[i].AllPops())))
            { pt.Consciousness = pa.Consciousness; pn.Consciousness = pa.Consciousness; }
        Assert.True(Ideologies.BuildCultureSplit(wt));   // 試験の中で表を作る（表ありの出し直し）
        foreach (var w in wt) Ideologies.UpdateShares(w);
        Ideologies.ClearCultureSplit(wt);
        foreach (var w in wn) Ideologies.UpdateShares(w);   // 表なし
        int differ = 0, same = 0;
        for (int i = 0; i < wa.Count; i++)
            foreach (var (pa, (pt, pn)) in wa[i].AllPops().Zip(wt[i].AllPops().Zip(wn[i].AllPops())))
            {
                for (int k = 0; k < Ideologies.Count; k++) Assert.Equal(pt.IdeologyShares[k], pa.IdeologyShares[k], 12);   // 開幕の置き＝表ありの出し直し
                bool split = false;
                for (int k = 0; k < Ideologies.Count; k++) if (Math.Abs(pt.IdeologyShares[k] - pn.IdeologyShares[k]) > 1e-9) split = true;
                if (split) differ++; else same++;
            }
        Assert.True(differ > 0 && same > 0, $"対照：表の有無で取り分が変わる層（{differ}）と変わらない層（{same}）の両方が居る（表が効かない盤では守りにならない）");
    }

    [Fact]
    public void 政治の止まっている国の意識は置かない()
    {
        var sim = new MultiNationSim(WorldData.Nations().Take(3).ToList(), 1789UL, _ => new NullAgent());
        sim.Nations[1].World.PoliticsEnabled = false;
        sim.WarmupEconomy(1);
        Assert.False(sim.Nations[1].World.PoliticsEnabled);
        Assert.All(sim.Nations[1].World.AllPops(), p => Assert.Equal(0.0, p.Consciousness));
        Assert.Contains(sim.Nations[0].World.AllPops(), p => p.Consciousness > 0);
        Assert.Contains(sim.Nations[2].World.AllPops(), p => p.Consciousness > 0);
    }

    /// <summary>対照：助走なしの盤は今までどおり 0 で始まり、最初の四半期は寄りの速さの分しか動かない（開幕の置きは助走の終わりだけ・四半期の歩の速さは 1 でない）。</summary>
    [Fact]
    public void 助走なしの盤は0から始まり_最初の四半期は速さの分だけ動く()
    {
        var sim = new MultiNationSim(WorldData.Nations().Take(3).ToList(), 1789UL, _ => new NullAgent());
        foreach (var n in sim.Nations) Assert.All(n.World.AllPops(), p => Assert.Equal(0.0, p.Consciousness));
        sim.StepQuarter();
        foreach (var n in sim.Nations)
        {
            Assert.All(n.World.AllPops(), p => Assert.InRange(p.Consciousness, 0.0, 0.015 + 1e-12));   // 目標は 1 以下＝1 歩は速さ 0.015 以下
            Assert.Contains(n.World.AllPops(), p => p.Consciousness > 0);
        }
    }
}
