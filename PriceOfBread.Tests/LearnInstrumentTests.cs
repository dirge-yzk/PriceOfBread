using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>段 0 の腕〈学費なしで式だけ〉の木（probe/learn-free）：学費の要る道が無い。推す形の木との違いは Meritocracy.PaysTuition の 1 行だけ（この木では、学費を見る試験 LearningFeeTests と、買えた割合 0.5 の盤〈四つの職の入りは…〉は、学費が無いので赤になるのが正しい）。</summary>
[Collection("Instruments")]
public class LearnFreeArmTests
{
    /// <summary>教える人が居ず、教育の在庫が 0 の州でも、入ろうとする人が全員、4 つの職へ入る。学びの注文は 0。</summary>
    [Fact]
    public void 教育の在庫が0でも全員が入る()
    {
        var (w, r) = ProfessionEntryTests.Board(); int[] pro = SocialBoards.Pros(r); var e = r.Markets[Catalog.EducationId]; e.Stock = 0;
        r.Producers.Single(p => p.GoodId == Catalog.EducationId && p.LaborPopIndex == r.TeacherPopIndex).Output = 0; r.Pops[r.TeacherPopIndex].Size = 0; r.Pops[r.ClergyPopIndex].Size = 0;
        foreach (int i in pro) { if (i == r.TeacherPopIndex) continue; r.Pops[i].LastEarnedPerMonth = new MoneyPerMonth(90); SocialBoards.Open(r, i, 20); }
        foreach (int i in new[] { r.ArtisanPopIndex, r.MerchantPopIndex }) r.Pops[i].Literacy = 0.5;
        foreach (var p in r.Pops) { p.EarnedPerMonth = p.LastEarnedPerMonth; p.SetSavings(1000 * p.Size); }
        SocialBoards.HeadsNow(r); EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        var d = r.EntryDesk!; double[] before = pro.Select(i => r.Pops[i].Size).ToArray(); Assert.Equal(0, e.LastSold);
        for (int s = 0; s < 3; s++) { Assert.Equal(0, d.Study(s, w.Coef)); foreach (int k in new[] { 0, 2, 3 }) { Assert.True(d.Plan[s * 4 + k] > 0.01, $"前提：出し手 {s}・職 {k}"); Assert.Equal(d.Plan[s * 4 + k], d.Heads(s, k)); } }
        Meritocracy.EnterProfessions(r, w);
        foreach (int k in new[] { 0, 2, 3 }) Assert.Equal(d.Plan[k] + d.Plan[4 + k] + d.Plan[8 + k], r.Pops[pro[k]].Size - before[k], 1e-9);
    }

    [Fact]
    public void 実走で学びの列は0で入りの列が出る()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_learnf_" + System.Guid.NewGuid().ToString("N")); Instruments.Configure(dir, "*"); Instruments.SelectTables("learn_s");
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("清")], seed: 1789UL);
        try { for (int q = 0; q < 4; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "learn_s1789.tsv"), Instruments.LearnHeaderText);
        double S(params string[] ks) => rows.Sum(r => ks.Sum(k => double.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(0, S("studyWantM1", "studyOrderM1", "studyBoughtM2", "studyPaid", "studyGapQty", "studyLostQty")); Assert.True(S("burInWorkerK", "docInWorkerK") > 0 && S("engInArtisanK") > 0 && S("burInArtisanK", "teaInArtisanK", "docInArtisanK") > 0);
    }
}
