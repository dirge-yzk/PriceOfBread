using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PriceOfBread.SimCore;
using PriceOfBread.SimCore.Display;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>予算表・成績表・記録の文・計器・道具の数の単位の番人（通貨・人の数・年の札・基数）。世界の結果には触れない数だけを見る。
/// 盤は為替 1 では差が見えない＝必ず為替を 1 から外して置く。期待は本体が実際に動かした額か、手の算術から作る。</summary>
[Collection("Instruments")]
public class ReportUnitsTests
{
    private static void Near(double want, double got, double rel = 1e-9) => Assert.True(Math.Abs(want - got) <= rel * Math.Max(1.0, Math.Abs(want)), $"期待 {want:G17}・実 {got:G17}");

    private static BudgetLine Row(IReadOnlyList<BudgetLine> ls, string key) => ls.First(l => l.Key == key);

    private static World Alone(NationConfig cfg)
    {
        var sim = new Simulation(cfg.ToScenario(41), new NullAgent());
        sim.Run(2);
        return sim.World;
    }

    [Theory]
    [InlineData(0.8)]
    [InlineData(1.6)]
    public void 関税の予測は自国の通貨で_清算が国庫へ入れた額と一致する(double fx)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France(), NationConfig.Prussia()], seed: 1789) { DiplomacyFrozen = true };
        for (int q = 0; q < 2; q++) sim.StepQuarter();
        sim.Coef.FreightRatePer10Mm = 0;   // 運賃 0＝輸入額（運賃込み）が関税の掛かる積出し価格と同じになる
        foreach (var n in sim.Nations) { n.World.Tariff = 0.2; n.World.Policy.TariffTarget = 0.2; n.World.CornLaws = ReformLevel.None; n.World.ExchangeRate = fx; }
        sim.Nations[0].World.ExchangeRate = 1.0;
        sim.Market.Step(sim.Nations, sim.Coef);
        int seen = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            if (!(w.LastTariffRevenuePerClearing > 1e-6)) continue;
            Near(w.LastTariffRevenuePerClearing, Row(FiscalTables.Budget(w, FiscalFlows.Zero).Income, "tariff").Forecast, 1e-6);
            if (w.FxRate != 1.0) seen++;
        }
        Assert.True(seen > 0, "前提が崩れた：為替が 1 でない国に関税の実収が無い");
        // 負の関税（輸出の補助）も同じ通貨：本体の払い＝輸出額÷為替×率（支払い率 1）
        var fr = sim.Nations[1].World; fr.LastExportValue = 1000; fr.Policy.TariffTarget = -0.1;
        Near(-0.1 * 1000 / fx, Row(FiscalTables.Budget(fr, FiscalFlows.Zero).Income, "tariff").Forecast);
    }

    // ここから下に足す
}
