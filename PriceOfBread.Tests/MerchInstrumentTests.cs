using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(1007) 線 c93ms：計器 <c>merch_s</c>（商人・職人の空と 1 人あたりの純資産の再計算・読むだけ。入口の元手の門と、それを写す錠 A・B の列は消えた）の番人。事前登録 measurements/m1007_20261110_prereg_ms.txt の T1〜T4・T6。
/// 期待は手で置く（エンジンの関数は期待に使わない）：T1 は手の表・T2 は手で置いた貯蓄から手の式・T4 は別の計器 cpop_s。
/// 突然変異（使い捨ての木・measurements/m1007_20261110_mutations.txt）：Mu2 max(0,貯蓄) を外す・Mu3 merchantK に職人を足す・Mu4 植民地格だけを書く・Mu5 meritActive を外す。</summary>
[Collection("Instruments")]
public class MerchInstrumentTests
{
    private static MultiNationSim Two(ulong seed)
        => new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: seed) { DiplomacyFrozen = true };

    /// <summary>(1723) 商人と職人の行き来を止める盤面の凍結（両国の係数）＝どちらも中流の出の率を読む。</summary>
    private static void FreezePetty(MultiNationSim sim)
    {
        foreach (var n in sim.Nations) n.World.Coef.MiddleExitRatePerQuarter = new RatePerQuarter(0);
    }

    /// <summary>手で置いた州：先頭から全ての POP を頭数 10・貯蓄 100 にし、労働者（MeritFromIndex）と商人・職人だけ上書きする。</summary>
    private static Region Craft(MultiNationSim sim, double merchantSize, double workerSav, double artisanSize = 7)
    {
        var w = sim.Nations[0].World;
        Region? pick = null;
        foreach (var r in w.Regions)
            if (r.MeritFromIndex >= 0 && r.MeritToIndex >= 0 && r.MerchantPopIndex >= 0 && r.ArtisanPopIndex >= 0 && r.MeritFromIndex != r.MerchantPopIndex && r.MeritFromIndex != r.ArtisanPopIndex) { pick = r; break; }
        Assert.NotNull(pick);
        foreach (var p in pick!.Pops) { p.Size = 10; p.SetSavings(100); }
        pick.Pops[pick.MeritFromIndex].SetSavings(workerSav);
        pick.Pops[pick.MerchantPopIndex].Size = merchantSize;
        pick.Pops[pick.ArtisanPopIndex].Size = artisanSize;
        return pick;
    }

    /// <summary>T1：商人の空の印と人数（商人が 空／空でない）。職人は常に 7＝商人の空に職人を足すと赤。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(5.0)]
    public void 商人の空の印と人数(double merchantSize)
    {
        var sim = Two(1789UL);
        var m = Instruments.MerchLocks(Craft(sim, merchantSize, 400));
        Assert.True(m.MeritActive);
        Assert.Equal(merchantSize <= 1e-9, m.MerchantEmpty);
        Assert.False(m.ArtisanEmpty);
        Assert.Equal(merchantSize, m.MerchantK, 12);
        Assert.Equal(7.0, m.ArtisanK, 12);
        Assert.Equal(40.0, m.WorkerSavPerCap, 12);
    }

    /// <summary>T6：エンジンが小営業の入口の節に着かない州（MeritToIndex＜0）は meritActive が 0。</summary>
    [Fact]
    public void 昇格先が無い州は入口の節に着かない()
    {
        var sim = Two(1789UL);
        var r = Craft(sim, 5, 400);
        int keep = r.MeritToIndex;
        r.MeritToIndex = -1;
        var m = Instruments.MerchLocks(r);
        r.MeritToIndex = keep;
        Assert.False(m.MeritActive);
    }

    /// <summary>T2：負の貯蓄の POP を含む州の avgPerCap は max(0,貯蓄) の和÷頭数。n 個の POP のうち 1 つが −500・他は 100・頭数は全て 10＝(n−1)×100÷(10n)。</summary>
    [Fact]
    public void 負の貯蓄は平均から除く()
    {
        var sim = Two(1789UL);
        var r = Craft(sim, 5, 100);
        int n = r.Pops.Count;
        int neg = r.MerchantPopIndex;   // 商人の POP を −500 にする（労働者ではない）
        r.Pops[neg].SetSavings(-500);
        var m = Instruments.MerchLocks(r);
        // 商人は頭数 5・職人は 7・他の n−2 個は 10：頭数の和＝10(n−2)+12・正の貯蓄の和＝(n−1)×100（商人の −500 は除く）
        double want = (n - 1) * 100.0 / (10.0 * (n - 2) + 12.0);
        Assert.Equal(want, m.AvgPerCap, 10);
        Assert.True(m.AvgPerCap > 0, "負の貯蓄を和に入れている");
    }

    /// <summary>英仏を n 四半期回し、出力のフォルダを返す。</summary>
    private static string Run(ulong seed, int quarters, Action<MultiNationSim>? board = null)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_merch_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = Two(seed);
        board?.Invoke(sim);
        try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); Instruments.Quarter(sim, seed, q); } }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        return dir;
    }

    /// <summary>T3：実走の行。cearn_s（全ての州×四半期）と (quarter,nation,region) で 1 対 1・Tier が複数・列の整合。</summary>
    [Fact]
    public void 実走の行は全ての州であり格が複数ある()
    {
        string dir = Run(1789UL, 4);
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "merch_s1789.tsv"), Instruments.MerchHeaderText);
        var ce = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "cearn_s1789.tsv"), null);
        Assert.NotEmpty(rows);
        var keys = rows.Select(r => (r["quarter"], r["nation"], r["region"])).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.Equal(ce.Select(r => (r["quarter"], r["nation"], r["region"])).OrderBy(k => k).ToList(), keys.OrderBy(k => k).ToList());
        Assert.True(rows.Select(r => r["tier"]).Distinct().Count() >= 2, "格が 1 種類しかない");
        foreach (var r in rows)
        {
            bool mEmpty = SubstInstrumentTests.D(r, "merchantK") <= 1e-9;
            Assert.Equal(mEmpty ? "1" : "0", r["merchantEmpty"]);
            Assert.True(SubstInstrumentTests.D(r, "popK") + 1e-9 >= SubstInstrumentTests.D(r, "merchantK") + SubstInstrumentTests.D(r, "artisanK") + SubstInstrumentTests.D(r, "workerK") - 1e-6);
        }
    }

    /// <summary>T4（G1）：植民地格の州×四半期で、merch_s の merchantEmpty が cpop_s の商人の popK≦1e-9 と一致（ずれ 0）。上側＝本国格の行は cpop_s に無い＝混ぜると突き合わせが空振りする。</summary>
    [Fact]
    public void 植民地格の商人の空はcpop_sと一致する()
    {
        string dir = Run(1790UL, 6, FreezePetty);   // (1723) c214fb ㊴ の直し：(1718) の種の選び直し 1790→1791 は盤面の探し（旗 1 の結果を見た後に 12 種から通る種を選んだ型）なので戻し、ずれの根（merch_s は社会移動の前・cpop_s は四半期の末に取る＝その間の小商いの入口〔Meritocracy の PettyEntry・空の商人へも入る道〕で空が埋まる）を盤面で止めた（入口の率 0＝盤面の凍結・法の経路の試験の合流を切るのと同じ型）。種は main の 1790。旧の注：(1714) c211f2 ㊴ 種の選び直し 1789→1790（仏の南部サン=ドマングの商人が社会移動で 0→0.029 になった 1 行がずれた）
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "merch_s1790.tsv"), Instruments.MerchHeaderText);
        var cp = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "cpop_s1790.tsv"), null);
        var cpMerchant = new Dictionary<(string, string, string), bool>();
        foreach (var r in cp) if (r["className"] == "商人") cpMerchant[(r["quarter"], r["nation"], r["region"])] = SubstInstrumentTests.D(r, "popK") <= 1e-9;
        int matched = 0, diff = 0, nonColonialWithCpop = 0, coreRows = 0;
        foreach (var r in rows)
        {
            bool colonial = r["tier"] == "Colonial";
            if (!colonial) coreRows++;
            if (cpMerchant.TryGetValue((r["quarter"], r["nation"], r["region"]), out bool cpEmpty))
            {
                if (!colonial) nonColonialWithCpop++;
                matched++;
                if (cpEmpty != (r["merchantEmpty"] == "1")) diff++;
            }
        }
        Assert.True(matched > 0, "植民地格の突き合わせた行が無い（前提が崩れた）");
        Assert.Equal(0, diff);
        Assert.Equal(0, nonColonialWithCpop);
        Assert.True(coreRows > 0, "本国格の行が無い（上側の前提が崩れた）");
    }
}
