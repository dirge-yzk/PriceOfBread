using System;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1843) 線 c250he・台帳 A081：高等教育を財ごと消した（必要量の係数 0・3 つの買い手が全て 0・充足の読み手は補助の配分だけで、点けても世界に効かなかった）。
/// 戻らないことの番人＝(T1) 欄と係数が Pop・Region・Coefficients に無い (T2) 財の表に高等教育が無く番号が 0..n−1 で詰まっている (T3) 研究者の層は無く（階級 13 の POP が全州に無い）大学の作り手も現れない。
/// 名簿の番人（RetiredNameRosterTests の DeletedHe1843）はソースの文字を見張り、ここは型と表の形を見張る。期待は手で置いた名と番号（表を読んで作らない）。
/// 突然変異（結果は measurements/m1844_*）：Model.cs に HigherEduFill を戻す→T1 赤・Catalog.cs に財の行を 1 本戻す→T2 赤・Simulation.cs に大学の足す行を戻す→T3 赤。</summary>
public class HigherEduAbolishedTests
{
    [Fact]
    public void T1_高等教育の欄と係数は型に無い()
    {
        string[] popNames = ["HigherEduFill"];
        string[] regionNames = ["HigherEduFunding"];
        string[] coefNames = ["UniversityProductivity", "HigherEduNeedPerEducated", "ModernizationToHigherEdu", "ScholarshipTopStage"];
        var all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        foreach (string n in popNames) Assert.Null(typeof(Pop).GetField(n, all));
        foreach (string n in regionNames) Assert.Null(typeof(Region).GetField(n, all));
        foreach (string n in coefNames) Assert.Null(typeof(Coefficients).GetField(n, all));
        Assert.True(typeof(Coefficients).GetField("EngineerInviteToRecruit", all) is not null, "対照：近代化の予算の招聘は残す");
    }

    [Fact]
    public void T2_財の表に高等教育が無く番号が詰まっている()
    {
        Assert.DoesNotContain(Catalog.Goods, g => g.Name == "高等教育");
        for (int i = 0; i < Catalog.Goods.Length; i++) Assert.Equal(i, Catalog.Goods[i].Id);
        Assert.Equal(121, Catalog.RefrigeratorId);   // fx/tin 錫鉱を消して 1 つ詰めた・(1873) c258dg クロムとダイナマイトを消して 2 つ詰めた
        Assert.Equal("冷蔵庫", Catalog.Goods[Catalog.RefrigeratorId].Name);
        Assert.Equal(92, Catalog.CinchonaBarkId);   // (2001) c288sk 123→92
        Assert.Equal("金鶏樹皮", Catalog.Goods[Catalog.CinchonaBarkId].Name);
        Assert.Equal(122, Catalog.Goods.Length);   // fx/tin 錫鉱を消して 122・(2001) c288sk ビールと蒸留酒を酒へ畳んで 123
    }

    [Fact]
    public void T3_研究者の層は無く作り手の財の番号は表の範囲に収まる()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        foreach (var r in sim.World.Regions)
        {
            Assert.DoesNotContain(r.Pops, p => p.ClassId == 13);   // 階級 13（研究者）の POP はどの州にも無い（(2333) c365rs で層ごと消した）
            foreach (var p in r.Producers)
            {
                Assert.True(p.GoodId >= 0 && p.GoodId < Catalog.Goods.Length);
                // (2338) 外した Assert：Assert.NotEqual("高等教育", Catalog.Goods[p.GoodId].Name)。表に高等教育が無い事は T2 が決める＝表を変えずに作り手の名が高等教育になる道が無く、世界の側の突然変異（番号を範囲の外へ・階級 13 の層を足す）では赤にならなかった（表を直に書き換えた時だけ赤で、その時は T2 が先に赤）
            }
        }
        sim.Run(1);   // 毎月の保存の検査が走る＝例外が出ないこと自体が確かめ
    }
}
