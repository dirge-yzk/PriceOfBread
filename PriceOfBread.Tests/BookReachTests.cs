using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 運び手の財が 1 つも無い役務の製法（細菌学と電動機）は、思想と同じ到達（取引の割合×両国の新聞と識字）で伝わる
/// （設計 D:/PoB_work/spare_1205/root1230_germspread.md の段 1・事前登録 measurements/germspread_20261230_prereg.txt [3]）。
/// 盤は 4 か国で、取引の表・新聞・識字・知っているかを試験の中で置き、広がりの段 <c>StepDiffusion</c> だけを踏む。期待は手の数。
/// 壊し方と、それで赤になる試験の対は scripts/instruments/fxgermspread/mut_germspread.py。
/// </summary>
[Collection("Instruments")]
public class BookReachTests
{
    private static readonly int Germ = Catalog.DiscoveryRowNamed("細菌学"), Motor = Catalog.DiscoveryRowNamed("電動機"), GermSlot = Discovery.BookSlot(Germ);
    private const int Qing = 0, Uk = 1, Jp = 2, Fr = 3;

    private static MultiNationSim Nations4()
        => new([WorldData.ByName("清"), WorldData.ByName("イギリス"), WorldData.ByName("日本"), WorldData.ByName("フランス")], seed: 141);

    private static void Media(World w, double news, double literacy)
    {
        foreach (var r in w.Regions) foreach (var p in r.Pops) { p.NewsFill = news; p.Literacy = literacy; p.RadioFill = 0; }
    }

    /// <summary>新聞×識字＝清 .8×.5・英 .5×1・日 .5×.5・仏 1×.6。取引は清→英 6・清→日 2・英→仏 2（世界の和 10）。知っているのは名を挙げた国だけ。</summary>
    private static MultiNationSim Board(params int[] knowers)
    {
        var sim = Nations4();
        Media(sim.Nations[Qing].World, .8, .5); Media(sim.Nations[Uk].World, .5, 1.0); Media(sim.Nations[Jp].World, .5, .5); Media(sim.Nations[Fr].World, 1.0, .6);
        for (int i = 0; i < 4; i++) { var w = sim.Nations[i].World; w.Discovered[Germ] = knowers.Contains(i); w.Discovered[Motor] = false; Array.Clear(w.SpreadReach); }
        Trade(sim);
        return sim;
    }

    private static void Trade(MultiNationSim sim)
    {
        var pf = Enumerable.Range(0, 4).Select(_ => new double[4]).ToArray();
        pf[Qing][Uk] = 6; pf[Qing][Jp] = 2; pf[Uk][Fr] = 2;
        sim.Market.PairFlowQ = pf;
    }

    private static double Reach(MultiNationSim sim, int nation) => sim.Nations[nation].World.SpreadReach[GermSlot];
    private static void Near(double want, double got, string what) => Assert.True(Math.Abs(want - got) <= 1e-12, $"{what}：手の数 {want}・実際 {got}");

    /// <summary>印の付いた行＝〈財が役務・思想でない・運び手が 0 個〉の行と、過不足なく一致する（印を手で選んだ物にしない）。蒸気機関の行も役務（労働力）だが、機関が運び手なので付かない。</summary>
    [Fact]
    public void B1_印の付いた行は_運び手の無い役務の製法と一致する()
    {
        var carriers = Discovery.CarriersByRow(Nations4().Nations.Select(n => n.World));
        var rule = Enumerable.Range(0, Catalog.Discoveries.Length).Where(r =>
            Catalog.Discoveries[r] is { Good: >= 0 } d && !Discovery.IsSpread(d.Field) && Catalog.Goods[d.Good].Tier == GoodTier.Service && carriers[r].Length == 0).ToArray();
        Assert.Equal(["電動機", "細菌学"], rule.Select(r => Catalog.Discoveries[r].Name).ToArray());
        Assert.Equal(rule, Discovery.BookRows);
        Assert.Equal(GoodTier.Service, Catalog.Goods[Catalog.Discoveries[Discovery.SteamRow].Good].Tier); Assert.NotEmpty(carriers[Discovery.SteamRow]); Assert.Equal(-1, Discovery.BookSlot(Discovery.SteamRow));
    }

    /// <summary>放つ強さは製法と思想で別の関数＝思想の側（持つ人の割合）は製法の 2 マスを受け取らない（分野の参照表：思想の発見は社会・製法の発見は生産）。</summary>
    [Fact]
    public void B1b_思想の放つ強さの関数は_製法のマスを受け取らない()
    {
        var w = Board(Qing).Nations[Qing].World; var nat = Ideologies.National(w);
        for (int s = Discovery.SpreadRows.Length; s < Discovery.ReachSlots; s++) { int slot = s; Assert.Throws<IndexOutOfRangeException>(() => Discovery.SpreadSource(w, slot, nat)); }
        Assert.Equal(1.0, Discovery.BookSource(w, GermSlot)); Assert.Equal(0.0, Discovery.BookSource(w, Discovery.BookSlot(Motor)));
    }

    /// <summary>清だけが知る：届くのは清が売った英と日だけで、量は〈取引の割合×両国の新聞×識字〉。仏は知らない英からしか買っていないので 0・清は自分の種を書き戻さないので 0。誰も知らない双子は全ての国で 0。</summary>
    [Fact]
    public void B2_知識は知っている国が売った国にだけ届き_誰も知らなければ0()
    {
        var sim = Board(Qing); sim.StepDiffusion();
        Near(.6 * .4 * .5, Reach(sim, Uk), "英"); Near(.2 * .4 * .25, Reach(sim, Jp), "日"); Assert.Equal(0.0, Reach(sim, Fr)); Assert.Equal(0.0, Reach(sim, Qing));
        Trade(sim); sim.StepDiffusion();   // 積もる。英はまだ使っていないが、聞いた話（.12）は次へ渡す＝思想と同じ
        Near(2 * .12, Reach(sim, Uk), "英の 2 回目"); Near(.2 * .5 * .6 * .12, Reach(sim, Fr), "仏の 2 回目");
        var none = Board(); none.StepDiffusion();
        for (int i = 0; i < 4; i++) Assert.Equal(0.0, Reach(none, i));
    }

    /// <summary>伝わりの点＝70×(接触＋到達)÷(接触＋到達＋半分点)。到達だけでも、招いた技師の接触だけでも半分点で 35、両方なら足し算。</summary>
    [Fact]
    public void B3_到達は接触に足して読む()
    {
        var w = Board().Nations[Uk].World; double half = w.Coef.DiscoveryContactHalf;
        double Point(double contact, double reach)
        {
            w.SpreadReach[GermSlot] = reach; var ct = new double[Catalog.Discoveries.Length]; ct[Germ] = contact;
            return Discovery.Evaluate(w, new Discovery.WorldView(ct), w.Coef, includeKnown: true)[Germ].Transmit;
        }
        Assert.Equal(0.0, Point(0, 0)); Near(35.0, Point(0, half), "到達だけ"); Near(35.0, Point(half, 0), "接触だけ"); Near(70.0 * 2 / 3, Point(half, half), "両方");
    }

    /// <summary>細菌学の到達だけを動かすと、動くのは細菌学の伝わりの項だけ＝ほかの全ての行の 3 項と、細菌学の技術と必要の項はビット単位で同じ。</summary>
    [Fact]
    public void B4_細菌学の到達は_ほかの行のどの項も動かさない()
    {
        var sim = Nations4(); sim.StepQuarter(); var w = sim.Nations[Uk].World;   // 値段と作り手の量が立った盤
        for (int s = 0; s < w.SpreadReach.Length; s++) w.SpreadReach[s] = .01 * (s + 1);
        var ct = Enumerable.Range(0, Catalog.Discoveries.Length).Select(r => .002 * r).ToArray();
        Discovery.Terms[] At(double x) { w.SpreadReach[GermSlot] = x; return Discovery.Evaluate(w, new Discovery.WorldView(ct), w.Coef, includeKnown: true); }
        var a = At(0); var b = At(.3); static long B(double v) => BitConverter.DoubleToInt64Bits(v);
        Assert.True(a.Count(t => t.Transmit > 0) > 20 && a.Count(t => t.Need > 0) > 3, "前提：伝わりと必要の点が立つ行");
        for (int r = 0; r < a.Length; r++)
        {
            Assert.True(B(a[r].Tech) == B(b[r].Tech) && B(a[r].Need) == B(b[r].Need), $"{Catalog.Discoveries[r].Name} の技術か必要の項が動いた");
            Assert.True((B(a[r].Transmit) == B(b[r].Transmit)) == (r != Germ), $"{Catalog.Discoveries[r].Name} の伝わりの項");
        }
    }

    /// <summary>到達の並び＝思想の 4 マス（番号は前と同じ）の後ろに、本で伝わる製法の行。</summary>
    [Fact]
    public void B5_思想の4マスの番号は動かない()
    {
        int[] ideas = [Discovery.SocialismRow, Discovery.CommunismRow, Discovery.ImperialismRow, Discovery.FascismRow];
        for (int s = 0; s < ideas.Length; s++) { Assert.Equal(s, Discovery.SpreadSlot(ideas[s])); Assert.Equal(-1, Discovery.BookSlot(ideas[s])); }
        Assert.Equal(4, Discovery.BookSlot(Motor)); Assert.Equal(5, Discovery.BookSlot(Germ)); Assert.Equal(-1, Discovery.SpreadSlot(Germ));
        Assert.Equal(6, Nations4().Nations[Qing].World.SpreadReach.Length);
    }

    /// <summary>読めない国には届かず、読めない国からも届かない。買い手の識字が半分なら、届く量も半分。</summary>
    [Fact]
    public void B6_届く量は_両国の新聞と識字の両方に比例する()
    {
        double Uk1(double sellerLit, double buyerLit)
        {
            var sim = Board(Qing); Media(sim.Nations[Qing].World, .8, sellerLit); Media(sim.Nations[Uk].World, .5, buyerLit); sim.StepDiffusion(); return Reach(sim, Uk);
        }
        Near(.12, Uk1(.5, 1.0), "元"); Near(.06, Uk1(.5, .5), "買い手の識字が半分"); Near(.06, Uk1(.25, 1.0), "売り手の識字が半分");
        Assert.Equal(0.0, Uk1(.5, 0)); Assert.Equal(0.0, Uk1(0, 1.0));
        var noNews = Board(Qing); Media(noNews.Nations[Uk].World, 0, 1.0); noNews.StepDiffusion(); Assert.Equal(0.0, Reach(noNews, Uk));
    }

    /// <summary>保存して読み直しても到達が同じ。並びが 4 マスだった古いセーブの国が混じっても落ちず、その国の細菌学の到達は 0 のまま。</summary>
    [Fact]
    public void B7_到達は保存で残り_4マスの古い並びでも落ちない()
    {
        var a = Board(Qing); a.StepDiffusion(); Assert.True(Reach(a, Uk) > 0);
        using var ms = new System.IO.MemoryStream(); SaveGame.Save(a, ms); ms.Position = 0; var b = SaveGame.Load(ms);
        for (int i = 0; i < 4; i++) Assert.Equal(a.Nations[i].World.SpreadReach, b.Nations[i].World.SpreadReach);
        var old = Board(Qing); var w = old.Nations[Uk].World; w.SpreadReach = [.1, .2, .3, .4]; old.StepDiffusion();
        Assert.Equal(4, w.SpreadReach.Length); Near(.2 * .4 * .25, Reach(old, Jp), "新しい並びの日");
        Assert.Equal(0.0, Discovery.Evaluate(w, null, w.Coef, includeKnown: true)[Germ].Transmit);
        Trade(old); old.StepDiffusion(); Assert.Equal(0.0, Reach(old, Fr));   // 古い並びの英は、聞いた話を渡さない
    }

    /// <summary>計器 idn_s の右の端の 3 列（知っているか・届いた知識・伝わりの点）が、手で置いた値のとおりに出る。</summary>
    [Fact]
    public void B8_計器の3列は置いた値のとおりに出る()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_book_" + Guid.NewGuid().ToString("N")); const ulong seed = 1883UL;
        Instruments.Configure(dir, "*");
        try
        {
            Instruments.SelectTables("idn_s"); var sim = Board(Qing);
            Instruments.Phase(sim, seed, "warm");
            for (int i = 0; i < 4; i++)
            {
                var w = sim.Nations[i].World; w.SpreadReach[Discovery.BookSlot(Motor)] = .7; w.SpreadReach[GermSlot] = i == Uk ? w.Coef.DiscoveryContactHalf : 0;
                Instruments.IdnObserve(w, null, w.Coef, Discovery.Evaluate(w, null, w.Coef));
            }
            Instruments.Quarter(sim, seed, 0); Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "idn_s" + seed + ".tsv")).Select(l => l.Split('\t')).ToArray();
            Assert.Equal(["knownGerm", "reachGerm", "transGerm"], lines[0][^3..]); Assert.Equal(5, lines.Length); Assert.All(lines, l => Assert.Equal(lines[0].Length, l.Length));
            string[] Of(int i) => lines.Skip(1).Single(l => l[2] == Instruments.NameOf(sim.Nations[i].World))[^3..];
            Assert.Equal(["1", "0", "0"], Of(Qing)); Assert.Equal(["0", "0.05", "35"], Of(Uk)); Assert.Equal(["0", "0", "0"], Of(Jp));
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { } }
    }
}
