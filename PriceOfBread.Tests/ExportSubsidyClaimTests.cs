using System;
using System.IO;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>負の関税（輸出補助）の月初の請求の見込みが、払いの側（清算の末尾）と同じ率＝条約港の減率と下限を通した率を読む。期待は手の数。</summary>
public class ExportSubsidyClaimTests
{
    [Fact]
    public void 請求の見込みは条約港の減率と下限を通した率で出る()
    {
        var w = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789).Nations[0].World;
        w.LastExportValue = 1000; w.ExchangeRate = 2; w.Coef.TariffFloor = -0.5;
        foreach (var r in w.Regions) { r.ForeignRulers = []; r.ForeignShares = []; }
        w.Tariff = -0.4;
        Assert.Equal(200.0, InternationalMarket.ExportSubsidyClaim(w), 9);   // 1000÷2×0.4
        int ports = 0;
        foreach (var r in w.Regions) if (r.IsPort) { ports++; Politics.AddForeignShare(r, "イギリス", 0.5); }
        Assert.True(ports > 0, "前提：港が無い");
        Assert.Equal(100.0, InternationalMarket.ExportSubsidyClaim(w), 9);   // 港の半分が外国の持分＝率も半分
        foreach (var r in w.Regions) { r.ForeignRulers = []; r.ForeignShares = []; }
        w.Tariff = -0.9;
        Assert.Equal(250.0, InternationalMarket.ExportSubsidyClaim(w), 9);   // 下限 −0.5
        w.Tariff = 0.3;
        Assert.Equal(0.0, InternationalMarket.ExportSubsidyClaim(w));
    }

    [Fact]
    public void 月初の請求はこの1本を呼び生の関税から組まない()
    {
        string s = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore", "Simulation.cs"));
        Assert.Contains("InternationalMarket.ExportSubsidyClaim(World)", s);
        Assert.DoesNotContain("-World.Tariff", s);
    }
}
