using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (2224) 州ごとの耕地のデータ（places.json の arable・千 ha）と作物の判定 IsCrop と ArableHaOf の番人。設計 root1222_farmslot.md 版 4 §4〈線 1〉。期待は TSV の列と手の数から組む（エンジンの関数で期待を作らない）。
/// 突然変異：窓を 1970 年の列へ替える→T2 赤・km² と ha の取り違い→T2 赤・木を作物に入れる→T4 赤・役務を作物に入れる→T4 赤・places.json の 1 行を消す→T1 赤・
/// 欄の無い時に 0 を返す→T6 赤・places.json の点を港の座標で割り付けた値に戻す→T3 赤。
/// </summary>
public class FarmArableTests
{
    private static readonly string[] NoArable = ["アシャンティ", "コンゴ", "コーカンド", "サマルカンド", "ハーグ", "ユトレヒト", "ボストン"];

    private sealed record Tsv(string[] Header, List<string[]> Rows)
    {
        public double V(string[] row, string col) => double.Parse(row[Array.IndexOf(Header, col)], System.Globalization.CultureInfo.InvariantCulture);
        public double Of(string name, string col) => V(Rows.Single(r => r[0] == name), col);
        public double Sum(string col) => Rows.Sum(r => V(r, col));
    }

    private static Tsv Load()
    {
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "hyde_province_cropland.tsv"));
        return new Tsv(lines[0].Split('\t'), lines.Skip(1).Where(l => l.Length > 0).Select(l => l.Split('\t')).ToList());
    }

    private static void Within(double expectedPercent, double expected, double actual, string what)
        => Assert.True(Math.Abs(actual - expected) <= expected * expectedPercent / 100.0, $"{what} 期待 {expected}（±{expectedPercent}%）・実際 {actual}");

    [Fact]
    public void T1_欄なしは名指しの7行だけで残りの337行は欄を持つ()
    {
        var none = Places.All.Where(p => p.Arable is null).Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(NoArable.OrderBy(n => n, StringComparer.Ordinal).ToArray(), none);
        Assert.Equal(337, Places.All.Count(p => p.Arable is not null));
        Assert.Equal(344, Places.All.Count);
        // 欄なしの 7 行は読み込みで落ちず、引いた時だけ例外
        foreach (var n in NoArable) Assert.Throws<InvalidOperationException>(() => Places.ArableHaOf(n));
    }

    [Fact]
    public void T2_placesとTSVのysmax1950が一致し列の和が固定の値になる()
    {
        var t = Load();
        Assert.Equal(337, t.Rows.Count);
        foreach (var r in t.Rows)
        {
            var p = Places.All.Single(x => x.Name == r[0]);
            Assert.NotNull(p.Arable);
            Assert.True(Math.Abs(p.Arable!.Value - t.V(r, "ysmax1950_kha")) <= 0.05, $"{r[0]}：places {p.Arable}・TSV {t.V(r, "ysmax1950_kha")}");
        }
        Within(0.1, 1_300_400, Places.All.Sum(p => p.Arable ?? 0.0), "places の arable の和（千 ha）");
        Within(0.1, 1_300_400, t.Sum("ysmax1950_kha"), "ysmax1950 の和");
        Within(0.1, 1_558_600, t.Sum("max1970_kha"), "max1970 の和（格子の生の和 1,558.568 百万 ha と照らした値）");
        Within(0.1, 1_357_700, t.Sum("max1950_kha"), "max1950 の和");
        Within(0.1, 1_486_000, t.Sum("ysmax1970_kha"), "ysmax1970 の和");
        // 単位：千 ha→ha は 1000 倍（km² の取り違いなら 10 倍・100 倍ずれる）
        Assert.Equal(Places.All.Single(x => x.Name == "パリ").Arable!.Value * 1000.0, Places.ArableHaOf("パリ"), 6);
    }

    [Fact]
    public void T3_割り付けの誤りの再発の見張り_州の値の固定()
    {
        double Kha(string n) => Places.ArableHaOf(n) / 1000.0;
        Assert.True(Kha("内陸ベンガル") >= 12_000, $"内陸ベンガル {Kha("内陸ベンガル")}");
        Assert.True(Kha("カトマンズ") <= 2_300, $"カトマンズ {Kha("カトマンズ")}");
        Assert.True(Kha("ラサ") <= 200, $"ラサ {Kha("ラサ")}");
        Assert.Equal(0.0, Kha("ジブラルタル"));
        Assert.True(Kha("ポンディシェリ") <= 30, $"ポンディシェリ {Kha("ポンディシェリ")}");
        Assert.True(Kha("ザンジバル") <= 100, $"ザンジバル {Kha("ザンジバル")}");
        Assert.True(Kha("チロエ") <= 100, $"チロエ {Kha("チロエ")}");
        double cape = Kha("ケープタウン") + Kha("南アフリカ");
        Assert.InRange(cape, 2_700, 3_100);
    }

    [Fact]
    public void T4_作物は19財で役務と木と生糸は入らない()
    {
        string[] expected = ["麦", "米", "野菜", "ジャガイモ", "トウモロコシ", "綿花", "麻", "果実", "染料", "葉煙草", "サトウキビ", "カカオ", "香辛料", "茶", "コーヒー", "アヘン", "生ゴム", "パーム油", "金鶏樹皮"];
        var crops = Catalog.Goods.Where(g => Catalog.IsCrop(g.Id)).Select(g => g.Name).ToArray();
        Assert.Equal(expected.OrderBy(n => n, StringComparer.Ordinal).ToArray(), crops.OrderBy(n => n, StringComparer.Ordinal).ToArray());
        foreach (var n in new[] { "労働力", "高度労働力", "農業労働力", "家事奉仕", "木", "生糸" })
        {
            var g = Catalog.Goods.FirstOrDefault(x => x.Name == n);
            if (g.Name is null) continue;   // 名が無い財（木の名の揺れ）は上の一致で足りる
            Assert.False(Catalog.IsCrop(g.Id), n);
        }
        Assert.False(Catalog.IsCrop(Catalog.LaborId));
        Assert.False(Catalog.IsCrop(Catalog.TimberId));
        Assert.False(Catalog.IsCrop(Catalog.SilkId));
    }

    [Fact]
    public void T5_麦100千単位毎月で取れ高40は30千haを要る()
    {
        // 手計算：100 千単位/月×12 か月＝1200 千単位/年・1 ha 40 単位/年 → 30 千 ha
        Assert.Equal(30.0, Instruments.FarmslotAreaKha(100.0, 40.0), 12);
        Assert.Equal(15.0, Instruments.FarmslotAreaKha(100.0, 80.0), 12);
        Assert.Equal(0.0, Instruments.FarmslotAreaKha(100.0, 0.0));
        var rows = Instruments.FarmslotRowsOf("麦");
        Assert.Equal(40.0, rows[0].Yield);
        Assert.Equal(2, rows.Length);
        Assert.Single(Instruments.FarmslotRowsOf("茶"));
        Assert.Equal("仮", Instruments.FarmslotRowsOf("茶")[0].Src);
    }

    [Fact]
    public void T6_名の無い盤は1e9で書かれた0は0で欄なしは例外()
    {
        Assert.Equal(1e9, Places.ArableHaOf("試験の盤の名"));
        Assert.Equal(0.0, Places.ArableHaOf("ジブラルタル"));
        Assert.Throws<InvalidOperationException>(() => Places.ArableHaOf("ボストン"));
    }
}
