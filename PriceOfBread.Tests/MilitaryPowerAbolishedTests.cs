using System;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1850) 線 c252mp・台帳 A081：財 兵力（番号 88）を消した（兵士の給与は兵士 POP の所得へ直に届き市場を通らない・どの製法の入力でもない）。89 以上の財の番号は 1 つ詰めた。
/// 戻らないことの番人＝(T1) Catalog に MilitaryPowerId が無く財の数が 126・番号が 0..125 で詰まる (T2) 埋め込みの goods.json の id と名が Catalog と一致し、兵力の行が無く、inputs の goodId が範囲の内。
/// 名簿の番人（RetiredNameRosterTests の DeletedMp1850）はソースの文字を見張り、ここは型と表の形を見張る。期待は手で置いた名と番号（表を読んで作らない）。
/// 突然変異（結果は measurements/m1850_*）：M1 Catalog.cs に MilitaryPowerId を戻す→T1・名簿が赤。M2 goods.json に兵力の行を戻す→T2・GoodIdGuardTests が赤。M3 world.json の賦存の番号を旧へ戻す→GoodIdGuardTests が赤。M4 Validation.cs に語を戻す→名簿が赤。</summary>
public class MilitaryPowerAbolishedTests
{
    [Fact]
    public void T1_財の表に兵力が無く番号が詰まっている()
    {
        var all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        Assert.Null(typeof(Catalog).GetField("MilitaryPowerId", all));
        Assert.DoesNotContain(Catalog.Goods, g => g.Name == "兵力");
        Assert.Equal(122, Catalog.Goods.Length);   // fx/tin 錫鉱を消して 122・(2001) c288sk ビールと蒸留酒を酒へ畳んで 123・(1873) c258dg クロムとダイナマイトを消して 124
        for (int i = 0; i < Catalog.Goods.Length; i++) Assert.Equal(i, Catalog.Goods[i].Id);
        Assert.Equal(88, Catalog.SodaAshId);   // (1873) c258dg 88 の クロムを消した＝ソーダ灰が 88 へ詰まった
        Assert.Equal("ソーダ灰", Catalog.Goods[Catalog.SodaAshId].Name);
        Assert.Equal(92, Catalog.CinchonaBarkId);   // (2001) c288sk 123→92
        Assert.Equal("金鶏樹皮", Catalog.Goods[Catalog.CinchonaBarkId].Name);
    }

    [Fact]
    public void T2_埋め込みの財のデータの番号と名が表と一致する()
    {
        var asm = typeof(Catalog).Assembly;
        string name = Array.Find(asm.GetManifestResourceNames(), n => n.EndsWith("goods.json", StringComparison.Ordinal))!;
        using var s = asm.GetManifestResourceStream(name)!;
        using var doc = JsonDocument.Parse(s);
        var rows = doc.RootElement.EnumerateArray().ToArray();
        Assert.Equal(122, rows.Length);   // fx/tin 錫鉱を消して 122・(2001) c288sk ビールと蒸留酒を酒へ畳んで 123・(1873) c258dg クロムとダイナマイトを消して 124
        for (int i = 0; i < rows.Length; i++)
        {
            Assert.Equal(i, rows[i].GetProperty("id").GetInt32());
            Assert.Equal(Catalog.Goods[i].Name, rows[i].GetProperty("name").GetString());
            Assert.NotEqual("兵力", rows[i].GetProperty("name").GetString());
            foreach (var inp in rows[i].GetProperty("inputs").EnumerateArray())
            {
                int gid = inp.GetProperty("goodId").GetInt32();
                Assert.InRange(gid, 0, 125);
            }
        }
    }
}
