using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>旗の寿命の表の番人（(1548) c173zj・裁定の台帳 A026・作者 2026-12-02「旗に寿命」）。
/// 表 scripts/instruments/flags/flag_life.tsv は Coefficients の public の欄（double・int・bool・Share）のうち既定がちょうど 0 か 1 の物を 1 行ずつ持つ（(1561) c175zf で int・bool・Share へ広げた＝読み方は DormantIdentityTests の TryToDouble と同じ・bool は false=0・true=1）。
/// 期待値の出所は表（手で書いた物）で、Coefficients から作らない。日付も波の現在値も読まない（波の番号だけ）。
/// 新しい旗や係数を既定 0／1 で足したら、表に行を足さない限り赤になる。</summary>
public class FlagLifeTableTests
{
    private static readonly string[] Kinds = ["旗", "重み", "器", "診断"];
    private static readonly string[] Handlings = ["", "消す", "点ける", "焼く", "残す"];   // 〈扱い〉の列の語（空は未決）

    private static List<string[]> Rows()
    {
        string p = Path.Combine(GoodIdGuardTests.RepoRoot(), "scripts", "instruments", "flags", "flag_life.tsv");
        var lines = File.ReadAllLines(p).Where(l => l.Length > 0 && !l.StartsWith('#')).ToList();
        Assert.Equal("名", lines[0].Split('\t')[0]);
        return lines.Skip(1).Select(l => l.Split('\t')).ToList();
    }

    private static bool InPopulation(FieldInfo f) => f.FieldType == typeof(double) || f.FieldType == typeof(int) || f.FieldType == typeof(bool) || f.FieldType == typeof(Share);

    private static IEnumerable<FieldInfo> PopulationFields() =>
        typeof(Coefficients).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(InPopulation);

    private static double ValueOf(FieldInfo f, Coefficients c)
    {
        object o = f.GetValue(c)!;
        if (o is bool b) return b ? 1.0 : 0.0;
        Assert.True(UnitValues.TryToDouble(o, out double d), $"「{f.Name}」の値を数で読めない");
        return d;
    }

    /// <summary>表の名の集合に対して、既定が 0 か 1 なのに表に無い欄の名（母集合の読み方の本体）。</summary>
    private static List<string> MissingFrom(IEnumerable<string> tableNames)
    {
        var c = new Coefficients();
        var inTable = new HashSet<string>(tableNames);
        return PopulationFields().Where(f => { double v = ValueOf(f, c); return v == 0.0 || v == 1.0; })
            .Select(f => f.Name).Where(n => !inTable.Contains(n)).ToList();
    }

    [Fact]
    public void 表の全ての行の名はCoefficientsにあり既定が表と同じである()
    {
        var c = new Coefficients();
        var rows = Rows();
        Assert.True(rows.Count >= 61, $"表の行が少なすぎる（{rows.Count}）＝読み損ねの疑い");   // (2179) c334p3 下限 67→61（旗 6 行を消した）・(2175) c333tx 下限 71→67（凍結の度合い・特権の台帳の旗 4 行を表から外した）。(2169) c332p2 下限 76→71（借りの旗 5 本の行を表から外した）。(2144) c324rs CompostLivestockInput の既定が 1→1.25 で 0 か 1 でなくなり行を消した（79→78）・(2134) c322ua UrbanFlowReal の行を消した（80→79）・(2092) c310bg BuildingGoodBundle の行を消した（81→80）・(2078) c307fk FactoryBankruptcyEnabled の行を消した（82→81）・(2070) c305dc DiscoveryClockStock の行を消した・(1984) c285m2 PrivilegeStripMilitancy の行を消した＝95→94・(2047) c299sr SilverRushEnabled の行を消した＝88→87・(2023) c292hc 5 本の行を消した＝94→89・(2027) c293ep EduProducersCoexist の行を消した＝89→88・(2050) c300cd OpeningColonyDominanceFull の行を消した＝87→86・(2055) c301rd ReturnedDominanceFull の行を消した＝86→85・(2058) c302ia InvadeSparesAlly の行を消した＝85→84・(2062) c303gs FactoryBuildPriceGateScale の行を消した＝84→83
        foreach (var r in rows)
        {
            Assert.Equal(9, r.Length);   // 名・既定・種類・点けた波・焼く期限・出どころ＋扱い・効き・注（作者 12-14・台帳 A086）
            var f = typeof(Coefficients).GetField(r[0]);
            Assert.True(f is not null && InPopulation(f), $"表の「{r[0]}」が Coefficients の public の double・int・bool・Share に無い（消した・改名したなら表の行も外す）");
            double v = ValueOf(f!, c);
            Assert.True(v == double.Parse(r[1]), $"「{r[0]}」の既定が表と違う（表 {r[1]}・今 {v}）＝既定を変えたなら表の行を直す");
        }
    }

    [Fact]
    public void 既定が0か1の欄は全て表にある()
    {
        var missing = MissingFrom(Rows().Select(r => r[0]));
        Assert.True(missing.Count == 0, "旗の寿命の表に無い欄（既定が 0 か 1）：" + string.Join("・", missing) + "＝表に行（種類・点けた波・期限）を足す");
    }

    [Fact]
    public void 母集合はint_Shareの欄も読み表から外した行を不足に出す()
    {
        var names = Rows().Select(r => r[0]).ToList();
        Assert.Empty(MissingFrom(names));
        // 型ごとに 1 本ずつ（int・Share・double）外した表で不足に出る＝広げる前の読み方（double だけ）では int・Share の 2 本は出ない。bool の見本だった FactoryBankruptcyEnabled は (2078) で焼いた＝今の Coefficients に bool の欄は無い（母集合の読み InPopulation は bool を含んだまま残す）
        Assert.Empty(typeof(Coefficients).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.FieldType == typeof(bool)).Select(f => f.Name));
        foreach (string n in new[] { "AntiHegemonExtraAlliances", "NationalizationStateShare", "TargetStockBuffer" })
        {
            var f = typeof(Coefficients).GetField(n)!;
            Assert.True(f is not null && InPopulation(f), $"試験の前提：{n} が母集合の型にある");
            Assert.True(names.Contains(n), $"試験の前提：{n} が表にある");
            var missing = MissingFrom(names.Where(x => x != n));
            Assert.Equal(new[] { n }, missing);
        }
    }

    [Fact]
    public void 表の行の形が正しい()
    {
        var rows = Rows();
        Assert.Equal(rows.Count, rows.Select(r => r[0]).Distinct().Count());
        foreach (var r in rows)
        {
            Assert.Contains(r[2], Kinds);
            Assert.True(Handlings.Contains(r[6]), $"「{r[0]}」の扱い「{r[6]}」が 空・消す・点ける・焼く・残す のどれでもない");
            Assert.Contains(r[1], new[] { "0", "1" });
            if (r[2] == "旗")
            {
                if (r[3] == "不明") Assert.Equal("不明", r[4]);
                else
                {
                    Assert.True(int.TryParse(r[3], out int w), $"旗「{r[0]}」の点けた波が数でも不明でもない");
                    Assert.True(int.TryParse(r[4], out int dl), $"旗「{r[0]}」の期限が数でも不明でもない");
                    Assert.Equal(w + 2, dl);
                }
            }
            else
            {
                Assert.Equal("-", r[3]);
                Assert.Equal("-", r[4]);
            }
        }
    }
}
