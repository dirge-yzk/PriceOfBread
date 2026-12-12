using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1833) c248bs 守る海の振れ（台帳 A074 ⑩）：海盆の居場所 Power.BasinPresence が凍った港の四半期で振れないこと。
/// 盤面は試験の中で置く（港の海盆・凍結・取扱高・植民地）。期待値は手で書いた割合から作る（エンジンの関数の出力を写さない）。
/// G1 凍った港しか無い海盆は前の値を保ち、残りを〈保たない海盆の前の値の和〉で今の割合へ配る／G2 港が全て凍った国も同じ道（港の海盆は前の値・植民地の分は前の残りを今の割合で＝倍にならない）／G2b 開幕の零からは今の式／G3 凍らない国は今の式とビットで同じ。</summary>
public class BasinPresenceFrozenHoldTests
{
    static Region Port(Basin b, double throughput, bool frozen) => new() { IsPort = true, SeaBasin = b, LastPortThroughput = throughput, LastPortFrozen = frozen };

    static (Power P, World W) Board(params Region[] regions)
    {
        var w = new World([.. regions], new Coefficients());
        var p = new Power { Name = "試験国", Nation = w };
        return (p, w);
    }

    static Colony ColonyAt(double lat, double lon, double population) => new() { Name = $"植民地{lat}", Latitude = lat, Longitude = lon, Population = population };

    [Fact]
    public void G1_凍った港しか無い海盆は前の値を保ち残りを今の割合へ配る()
    {
        var baltic = Port(Basin.Baltic, 30, false);
        var atlantic = Port(Basin.Atlantic, 70, false);
        var (p, w) = Board(baltic, atlantic);
        var india = ColonyAt(19.0, 72.8, 1.0);   // Value＝資源 0＋0.5＋人口 1×0.5＝1
        p.ColonyList.Add(india);
        int ib = (int)SeaGraph.BasinAt(india.Latitude, india.Longitude);
        Assert.NotEqual((int)Basin.Baltic, ib); Assert.NotEqual((int)Basin.Atlantic, ib);   // 盤面の前提：植民地は第 3 の海盆
        var c = new Coefficients();

        Diplomacy.SyncBasinPresence(p, w, c);   // 凍らない四半期：港の半分 30:70・植民地の半分 1
        double balticBefore = 0.5 * (30.0 / 100.0);
        Assert.Equal(balticBefore, p.BasinPresence[(int)Basin.Baltic], 12);

        baltic.LastPortFrozen = true; baltic.LastPortThroughput = 0;   // 冬：バルト海の港だけ凍る・大西洋の港は取扱高が変わる
        atlantic.LastPortThroughput = 50;
        Diplomacy.SyncBasinPresence(p, w, c);
        var bp = p.BasinPresence;
        Assert.Equal(balticBefore, bp[(int)Basin.Baltic], 12);   // 前の値のまま（旧の式なら 0）
        // 保たない海盆の前の値の和（0.35＋0.5＝0.85）を、今の割合（大西洋の港の半分 0.5・植民地の半分 0.5）で配る
        Assert.Equal((1.0 - balticBefore) * 0.5, bp[(int)Basin.Atlantic], 12);
        Assert.Equal((1.0 - balticBefore) * 0.5, bp[ib], 12);
        double sum = 0; foreach (var v in bp) sum += v;
        Assert.Equal(1.0, sum, 12);
    }

    [Fact]
    public void G2_港が全て凍った国は港の海盆を保ち植民地の分は前の残りを今の割合で配る()
    {
        var a = Port(Basin.Baltic, 40, false);
        var b = Port(Basin.Baltic, 60, false);
        var (p, w) = Board(a, b);
        var c1 = ColonyAt(19.0, 72.8, 1.0); var c2 = ColonyAt(18.0, -77.0, 3.0);   // Value 1 と 2
        p.ColonyList.Add(c1); p.ColonyList.Add(c2);
        int i1 = (int)SeaGraph.BasinAt(c1.Latitude, c1.Longitude), i2 = (int)SeaGraph.BasinAt(c2.Latitude, c2.Longitude);
        Assert.NotEqual(i1, i2); Assert.NotEqual((int)Basin.Baltic, i1); Assert.NotEqual((int)Basin.Baltic, i2);   // 盤面の前提：植民地は別々の第 2・第 3 の海盆
        var c = new Coefficients();

        Diplomacy.SyncBasinPresence(p, w, c);
        Assert.Equal(0.5, p.BasinPresence[(int)Basin.Baltic], 12);   // 港の半分は全てバルト海
        long balticBits = System.BitConverter.DoubleToInt64Bits(p.BasinPresence[(int)Basin.Baltic]);

        a.LastPortFrozen = b.LastPortFrozen = true; a.LastPortThroughput = b.LastPortThroughput = 0;
        c2.Population = 9.0;   // 植民地の重みが冬の間に変わる：Value 1 と 5
        Diplomacy.SyncBasinPresence(p, w, c);
        var bp = p.BasinPresence;
        Assert.Equal(balticBits, System.BitConverter.DoubleToInt64Bits(bp[(int)Basin.Baltic]));   // 港の海盆は前の値とビットで同じ（旧の式なら 0）
        // 植民地の分は前の残り 0.5 を、今の割合 1:5 で配る（旧の式なら植民地が全量 1/6 と 5/6＝倍）
        Assert.Equal(0.5 * 1.0 / 6.0, bp[i1], 12);
        Assert.Equal(0.5 * 5.0 / 6.0, bp[i2], 12);
        double sum = 0; foreach (var v in bp) sum += v;
        Assert.Equal(1.0, sum, 12);
    }

    [Fact]
    public void G2b_前の値が無い開幕の最初の置き直しは凍っていても今の式で置く()
    {
        var a = Port(Basin.Baltic, 0, true);
        var b = Port(Basin.Atlantic, 0, true);
        var (p, w) = Board(a, b);
        Diplomacy.SyncBasinPresence(p, w, new Coefficients());
        Assert.Equal(0.5, p.BasinPresence[(int)Basin.Baltic], 12);   // 取扱高 0・植民地なし＝港の数で等分（零のまま残さない）
        Assert.Equal(0.5, p.BasinPresence[(int)Basin.Atlantic], 12);
    }

    [Fact]
    public void G3_凍らない国は今の式とビットで同じ()
    {
        var a = Port(Basin.Atlantic, 25, false);
        var m = Port(Basin.Mediterranean, 75, false);
        var (p, w) = Board(a, m);
        var col = ColonyAt(19.0, 72.8, 1.0);
        p.ColonyList.Add(col);
        int ib = (int)SeaGraph.BasinAt(col.Latitude, col.Longitude);
        var c = new Coefficients();
        Diplomacy.SyncBasinPresence(p, w, c);   // 前の値を持たせる
        a.LastPortThroughput = 10; m.LastPortThroughput = 30;
        Diplomacy.SyncBasinPresence(p, w, c);
        var e = new double[Basins.Count];
        e[(int)Basin.Atlantic] += 0.5 * 10.0 / 40.0; e[(int)Basin.Mediterranean] += 0.5 * 30.0 / 40.0; e[ib] += 0.5 * 1.0 / 1.0;
        for (int i = 0; i < e.Length; i++)
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(e[i]), System.BitConverter.DoubleToInt64Bits(p.BasinPresence[i]));
    }
}
