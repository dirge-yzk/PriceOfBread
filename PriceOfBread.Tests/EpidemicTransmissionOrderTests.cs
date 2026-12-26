using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1965) 線 c281ep：国をまたぐ疫病の飛び火は、年の頭の感染源だけで判定する（docs/分野の参照表.md の決まり 5・並び順を因果にしない）。
/// 同じ年に飛び火でうつった国は、その年は感染源にならない＝連鎖は翌年から。事前登録 measurements/m1965_20261217_prereg_ep.txt。
/// 盤面：4 国を緯度 0 に並べ、A・B・C を経度 0/10/20（隣どうし約 1,112 km・A と C は約 2,224 km）、D を経度 120（どこからも届かない）。
/// 届き 1,500 km・交易と交戦の伝播 0・確率 1e6（届けば必ずうつる）・A だけが感染源。</summary>
public class EpidemicTransmissionOrderTests
{
    private const int Contagious = 3;

    /// <summary>国 i を経度 lons[i] に置き、src 番の国だけを感染源にして飛び火を 1 回回す。国ごとの残り年数を返す。</summary>
    private static int[] Run(double[] lons, int src)
    {
        var step = typeof(MultiNationSim).GetMethod("StepEpidemicTransmission", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(step);
        var sim = new MultiNationSim(MultiNationShared.FourNations(), seed: 1789);
        Assert.Equal(4, sim.Nations.Count);
        var c = sim.Coef;
        c.EpidemicTransmitRange = 1500; c.EpidemicTradeTransmit = 0; c.EpidemicWarTransmit = 0;
        c.EpidemicTransmitChance = 1e6; c.EpidemicContagiousYears = Contagious;
        for (int i = 0; i < 4; i++)
        {
            var w = sim.Nations[i].World;
            w.Latitude = 0; w.Longitude = lons[i];
            w.EpidemicActiveYears = i == src ? Contagious : 0;
        }
        sim.Nations[0].World.Year++;   // 飛び火は年の変わり目に 1 回
        step!.Invoke(sim, null);
        var years = new int[4];
        for (int i = 0; i < 4; i++) years[i] = sim.Nations[i].World.EpidemicActiveYears;
        return years;
    }

    [Fact]
    public void 同じ年に飛び火でうつった国は感染源にならない_A_B_Cの順でCは0のまま()
    {
        // 並び：0=A(経度0・感染源)・1=B(10)・2=C(20)・3=D(120)
        var y = Run(new[] { 0.0, 10.0, 20.0, 120.0 }, src: 0);
        Assert.Equal(Contagious - 1, y[0]);   // 感染源を 1 年務めた
        Assert.Equal(Contagious, y[1]);       // うつった年は務めていない
        Assert.True(y[1] > 0, "前提：A から届く B はうつる（飛び火が働いている）");
        Assert.Equal(0, y[2]);   // 旧の形（感染源を生の値で読む）では、同じ巡回でうつった B から C へうつって赤
        Assert.Equal(0, y[3]);
    }

    [Fact]
    public void 並び順を逆にしても全ての国の残り年数が同じ()
    {
        var fwd = Run(new[] { 0.0, 10.0, 20.0, 120.0 }, src: 0);   // 0=A・1=B・2=C・3=D
        var rev = Run(new[] { 20.0, 10.0, 0.0, 120.0 }, src: 2);   // 0=C・1=B・2=A・3=D
        Assert.Equal(fwd[0], rev[2]);   // A
        Assert.Equal(fwd[1], rev[1]);   // B
        Assert.Equal(fwd[2], rev[0]);   // C
        Assert.Equal(fwd[3], rev[3]);   // D
        Assert.True(rev[1] > 0, "前提：逆の順でも B はうつる");
    }

    /// <summary>疫病の海路：感染源と受け手のどちらかが第三国と戦っていても、近くも直の交戦も無い組のうつり方は平時と同じ（直の交戦だけが戦争の道で強まる）。</summary>
    [Fact]
    public void 第三国との戦争で疫病の海路は変わらない()
    {
        var step = typeof(MultiNationSim).GetMethod("StepEpidemicTransmission", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var last = typeof(MultiNationSim).GetField("_lastEpiYear", BindingFlags.NonPublic | BindingFlags.Instance)!;
        // 受け手 A・感染源 B・A は C と戦う。確率を 0.6×都市の割合×係数＝1 をわずかに超える所へ置く＝平時は必ずうつる。
        // 5 種×40 回の独立な引き＝海路が 1 割弱まれば 200 回とも当たる確率は 1e-9（12 回だけの前の形では 28% で見逃した＝突然変異 mu8）
        int Hits(bool war)
        {
            int hits = 0;
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var sim = new MultiNationSim(MultiNationShared.FourNations(), seed: seed); var c = sim.Coef; sim.Diplomacy.Wars.Clear();
                c.EpidemicTransmitRange = 1;
                for (int i = 0; i < 4; i++) { var w = sim.Nations[i].World; w.Latitude = 0; w.Longitude = 40.0 * i; }
                var a = sim.Nations[0].World;
                if (war) sim.Diplomacy.Wars.Add(new War { A = a.SelfPower!, B = sim.Nations[2].World.SelfPower! });
                for (int rep = 0; rep < 40; rep++)
                {
                    for (int i = 0; i < 4; i++) sim.Nations[i].World.EpidemicActiveYears = i == 1 ? 3 : 0;
                    last.SetValue(sim, int.MinValue);
                    c.EpidemicTransmitChance = 1.0001 / (c.EpidemicTradeTransmit * a.UrbanShare);
                    step.Invoke(sim, null);
                    if (a.EpidemicActiveYears > 0) hits++;
                }
            }
            return hits;
        }
        Assert.Equal(200, Hits(false));   // 対照：平時は必ずうつる
        Assert.Equal(200, Hits(true));
    }
}
