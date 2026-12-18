using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2022) c292rk 製法の鍵の書き換えの機構の試験（事前登録 measurements/m2022_20261218_prereg_rk.txt の §5・台帳 A109）。
/// 塩の産地＝〈製塩場〉・原油の産地＝〈油井〉（原油は鉱物の判定に入るので腕はそれより前）・米から作る酒＝〈米の蒸留〉。
/// 期待は字のリテラルで手で書く（Catalog から作らない）。盤面は試験の中で標準の 5 か国の開幕の世界を建てる。
/// ⚠突然変異（measurements/m2022_20261218_mut_rk.txt）：M1 塩の腕を外す／M2 原油の腕を外す／M3 原油の腕を鉱物の腕の後ろへ→K1・K2 赤／M4 米酒のまま→K1 赤。</summary>
public class RecipeKeyRenameTests
{
    private static List<Producer> AllProducers()
    {
        var all = new List<Producer>();
        foreach (var cfg in new[] { NationConfig.Britain(), NationConfig.France(), NationConfig.Japan(), NationConfig.America(), NationConfig.Russia() })
        {
            var w = new Simulation(cfg.ToScenario(41), new NullAgent()).World;
            foreach (var r in w.Regions) all.AddRange(r.Producers);
        }
        return all;
    }

    [Fact]
    public void K1_開幕の世界で塩は製塩場_原油は油井_米の酒は米の蒸留で旧の鍵の作り手は0()
    {
        var ps = AllProducers();
        var salt = ps.Where(p => p.GoodId == Catalog.SaltId && p.IsRgo).ToList();
        var oil = ps.Where(p => p.GoodId == Catalog.CrudeOilId && p.IsRgo).ToList();
        Assert.True(salt.Count >= 1, $"塩の産地の作り手 {salt.Count}");   // 対照の件数
        Assert.True(oil.Count >= 1, $"原油の産地の作り手 {oil.Count}");
        Assert.All(salt, p => Assert.Equal("製塩場", p.RecipeName));
        Assert.All(oil, p => Assert.Equal("油井", p.RecipeName));
        Assert.Contains(ps, p => p.GoodId == Catalog.LiquorId && p.RecipeName == "米の蒸留");
        Assert.DoesNotContain(ps, p => p.GoodId == Catalog.SaltId && p.RecipeName == "農場");
        Assert.DoesNotContain(ps, p => p.GoodId == Catalog.CrudeOilId && p.RecipeName == "鉱山");
        Assert.DoesNotContain(ps, p => p.GoodId == Catalog.LiquorId && p.RecipeName == "米酒");
        // 腕の順の取り違えを拾う対照：鉄鉱石の産地は〈鉱山〉・小麦の産地は〈農場〉のまま
        var ore = ps.Where(p => p.GoodId == Catalog.IronOreId && p.IsRgo).ToList();
        var wheat = ps.Where(p => p.GoodId == Catalog.WheatId && p.IsRgo).ToList();
        Assert.True(ore.Count >= 1 && wheat.Count >= 1, $"鉄鉱石 {ore.Count}・小麦 {wheat.Count}");
        Assert.All(ore, p => Assert.Equal("鉱山", p.RecipeName));
        Assert.All(wheat, p => Assert.Equal("農場", p.RecipeName));
    }

    [Fact]
    public void K2_原料の施設の名の口は塩と原油を専用の名で返し鉱物と畑と森は元のまま()
    {
        Assert.Equal("製塩場", Catalog.RgoFacilityName(Catalog.SaltId));
        Assert.Equal("油井", Catalog.RgoFacilityName(Catalog.CrudeOilId));
        Assert.Equal("鉱山", Catalog.RgoFacilityName(Catalog.IronOreId));
        Assert.Equal("鉱山", Catalog.RgoFacilityName(Catalog.CoalId));
        Assert.Equal("農場", Catalog.RgoFacilityName(Catalog.WheatId));
        Assert.Equal("伐採場", Catalog.RgoFacilityName(Catalog.TimberId));
    }
}
