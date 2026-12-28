using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 learn_s（段 0）：短い実走で、学びの帳（買えた量＝(実際に移った人＋徴兵で切った人)×大人の割合×大人 1 人の量）が比 1e-6 の内で合い、計器を点けても世界は同じビットで進む。払ったのに移らない・売上に入らない誤りは、ずれの列に出る。</summary>
[Collection("Instruments")]
public class LearnInstrumentTests
{
    private static MultiNationSim New() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("清")], seed: 1789UL);
    private static double D(IReadOnlyDictionary<string, string> r, string k) => double.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void 実走で学びの帳が合い世界は変わらない()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_learn_" + System.Guid.NewGuid().ToString("N"));
        var bare = New(); for (int q = 0; q < 8; q++) bare.StepQuarter();
        Instruments.Configure(dir, "*"); Instruments.SelectTables("learn_s");
        var sim = New();
        try { for (int q = 0; q < 8; q++) { sim.StepQuarter(); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); Instruments.SelectTables(null); Instruments.Configure(null, null); }
        Assert.Equal(Of(bare), Of(sim));
        var rows = SubstInstrumentTests.Rows(System.IO.Path.Combine(dir, "learn_s1789.tsv"), Instruments.LearnHeaderText);
        double S(params string[] ks) => rows.Sum(r => ks.Sum(k => D(r, k)));
        string[] J = ["eng", "tea", "bur", "doc"], F = ["Worker", "Artisan", "Merchant"];
        double bought = S("studyBoughtM1", "studyBoughtM2", "studyBoughtM3"), order = S("studyOrderM1", "studyOrderM2", "studyOrderM3"), want = S("studyWantM1", "studyWantM2", "studyWantM3");
        double entered = S([.. J.SelectMany(j => F.Select(f => $"{j}In{f}K"))]), all = S([.. J.SelectMany(j => F.Select(f => $"{j}AllIn{f}K"))]), tuition = S([.. J.Skip(1).SelectMany(j => F.Select(f => $"{j}In{f}K"))]);
        Assert.True(rows.Count > 50 && bought > 0 && tuition > 0 && S("engExitK", "teaExitK", "burExitK", "docExitK") > 0 && S("burInNear105K", "docInNear105K", "teaInNear105K", "engInNear105K") > 0, $"前提：行 {rows.Count}・買えた量 {bought}・学費の入り {tuition}");
        Assert.True(bought <= order * (1 + 1e-9) && order <= want * (1 + 1e-9), $"買えた {bought}・注文 {order}・要る {want}");
        Assert.True(S("studyGapQty") / bought < 1e-6, $"学びの帳のずれ {S("studyGapQty") / bought:E2}"); Assert.True(S("studyMoneyGap") / S("studyDuePaid") < 1e-6, $"お金のずれ {S("studyMoneyGap") / S("studyDuePaid"):E2}"); Assert.Equal(0, S("studyLostQty"));
        Assert.True(System.Math.Abs(all / entered - 1) < 1e-6, $"3 つの出し手からの入りは全部この式＝全ての道 {all}・式 {entered}");
        Assert.All(rows, r => Assert.Equal("3", r["months"]));
        static (double, double)[] Of(MultiNationSim s) => s.Nations.SelectMany(n => n.World.Regions).SelectMany(r => r.Pops).Select(p => (p.Size, p.Savings.Value)).ToArray();
    }

    /// <summary>わざと起こした誤りと徴兵：読める人が 4 分の 1 に減った月は、残りを〈切った分〉に数えてずれ 0。払ったのに 1 人も移らない月・売上に半分しか入らない月は、ずれの列に出る。</summary>
    [Theory]
    [InlineData("ok", 0.0, 0.0)] [InlineData("draft", 0.0, 0.75)] [InlineData("notMoved", 1.0, 0.0)] [InlineData("booked", 0.0, 0.0)]
    public void 払ったのに移らなければずれに出る(string kind, double gapShare, double cutShare)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_learnu_" + System.Guid.NewGuid().ToString("N"));
        var (w, r) = ProfessionEntryTests.Board(); var k = r.Pops[r.MeritFromIndex]; r.Pops[r.MeritToIndex].LastEarnedPerMonth = new MoneyPerMonth(60); SocialBoards.Open(r, r.MeritToIndex, 20); SocialBoards.HeadsNow(r);
        Instruments.Configure(dir, "*"); Instruments.SelectTables("learn_s");
        try
        {
            Meritocracy.OpenEntryDesk(r, w); var d = r.EntryDesk!; d.Bought[0] = 0.5; double qty = 0.5 * d.Study(0, w.Coef), planned = d.Heads(0, 0); Assert.True(qty > 0);
            Instruments.LearnOrder(w, r, 2 * qty); Instruments.LearnPaid(w, r, 0, qty, 2, 0.1, 2.2 * qty, kind == "booked" ? qty : 2 * qty); Instruments.LearnMonth(w, r);
            if (kind == "draft") { k.Size = planned; k.Literacy = 0.25; }
            if (kind == "notMoved") { Instruments.LearnSource(w, r, 0, 2 * qty, planned, planned, qty / planned); Instruments.LearnMonthEnd(w, r); }
            else { w.IsQuarterEndMonth = false; Meritocracy.EnterProfessions(r, w); }
            var a = Instruments.LearnPeek(r)!;
            Assert.Equal(qty, a["studyBoughtM1"], 1e-9); Assert.Equal(gapShare, a["studyGapQty"] / qty, 1e-9); Assert.Equal(cutShare, a["studyCutQty"] / qty, 1e-9);
            Assert.Equal(kind == "booked" ? qty : 0, a["studyMoneyGap"], 1e-9); Assert.Equal(kind == "notMoved" ? 0 : planned * (1 - cutShare), a["engInWorkerK"], 1e-9);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }
}
