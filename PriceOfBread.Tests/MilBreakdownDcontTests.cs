using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2427) c387pu 闘争度の内訳の読み手の盤面：仏 1789＋英・外国との戦争×全員徴兵・州の外国の分 0.2・中核 1・全員の食が平常 1.0 から急に落ちて飢えの項 0.2。
/// 期待は手の数＝喪失 0.5×0.2＋（大衆なら 4×州の兵÷(兵＋庶民)）・飢え 30×(1−充足−0.07)＝0.2。</summary>
internal static class MilBreakdownBoard
{
    public const double Famine = 0.2;
    private const double Fill = 1.0 - 0.07 - Famine / 30.0;

    public static (MultiNationSim Sim, World W) Make()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        foreach (var r in w.Regions)
        {
            if (r.Rule.Length == 4) r.Rule[2] = 0.2;
            double commoners = 0;
            foreach (var p in r.Pops) if (!p.IsSoldier && p.IsCommoner) commoners += p.Size;
            foreach (var p in r.Pops) { if (p.IsSoldier) p.Size = 0.05 * commoners; p.CoreEthnicShare = new Share(1.0); p.FoodNeed = 1.0; p.FoodMet = Fill; p.FoodRef = 1.0; }
        }
        w.ConscriptionLaw = ConscriptionLaw.Universal;
        sim.Diplomacy.Wars.Clear();
        sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower!, Score = 0.0 });
        return (sim, w);
    }

    /// <summary>手の数の喪失の項（州の割合はテストの側で数える）。</summary>
    public static double Loss(Region r, Pop p)
    {
        double soldiers = 0, commoners = 0;
        foreach (var q in r.Pops) { if (q.IsSoldier) soldiers += q.Size; else if (q.IsCommoner) commoners += q.Size; }
        double share = soldiers + commoners > 1e-9 ? soldiers / (soldiers + commoners) : 0;
        bool mass = p.IsCommoner && !p.IsModernElite;
        return 0.5 * (r.Rule.Length == 4 ? 0.2 : 0) + (mass ? 4.0 * share : 0);
    }

    /// <summary>大衆の人口で重みを付けた喪失の項の平均（手の数）。</summary>
    public static double MassLoss(World w)
    {
        double sum = 0, size = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Pops)
                if (p.Size > 1e-9 && p.IsCommoner && !p.IsModernElite) { sum += Loss(r, p) * p.Size; size += p.Size; }
        return sum / size;
    }
}

[Collection("Instruments")]
public class MilBreakdownDcontTests
{
    [Fact]
    public void 計器dcontの内訳の2列は今の盤面の喪失と飢えの項の大衆の平均()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_mbd_" + Guid.NewGuid().ToString("N"));
        var (sim, w) = MilBreakdownBoard.Make();
        double loss = MilBreakdownBoard.MassLoss(w);
        Assert.True(loss > 0.2, $"対照：徴兵の項が立つ盤面（喪失 {loss}）");
        Instruments.Configure(dir, "*");
        try
        {
            Instruments.Quarter(sim, 1789UL, 3);
            Instruments.Close(sim);
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "dcont_s1789.tsv"));
            var h = lines[0].Split('\t').ToList();
            var row = lines.Skip(1).Select(l => l.Split('\t')).Single(f => f[h.IndexOf("nation")] == w.SelfPower!.Name);
            double Read(string column) => double.Parse(row[h.IndexOf(column)], CultureInfo.InvariantCulture);
            Assert.Equal(loss, Read("milLossMeanShare"), 8);
            Assert.Equal(MilBreakdownBoard.Famine, Read("milFamineMeanShare"), 8);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }
}
