using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>
/// (2220) 線 c342lf：国有化の没収の恐れ（旧 Region.SeizureChill＝無補償で工場を取られた資本家の次の投資の予算を ×(1−恐れ) で減らす掛け算）を消した番人。
/// 門 1：本物の接収（World.StepStateTargets・無補償）の後に、投資家の貯蓄を置いて EconomyStep.Run を回すと、民間の投資の予算（計器 consf_s の予算の積み）が
///   貯蓄の手の数×IndInvestmentFrac と一致し、接収をしなかった双子の盤とも同じ（恐れで減らない）。逆側＝取られて貯蓄が減った分は予算も同じ比で減る。
/// 期待の値はエンジンの関数を呼ばず、貯蓄と係数から手で作る。
/// </summary>
[Collection("Instruments")]
public class SeizureNoChillTests
{
    private readonly ITestOutputHelper _out;
    public SeizureNoChillTests(ITestOutputHelper o) { _out = o; }

    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400, EducationLaw = EducationLaw.Religious,
    };

    /// <summary>接収の盤：暖機の後、石炭を国有化の対象にして抵抗 0・速さ 0.25 で 1 回接収する（無補償＝貯蓄は動かない）。seize=false なら接収しない双子。</summary>
    private static (World w, Region r, Producer p) Board(bool seize)
    {
        var sim = new Simulation(Fr(2025), new NullAgent());
        sim.World.BaseCoercion = 80; sim.World.Policy.CoercionTarget = 80;
        sim.World.Coef.InfraBudgetScale = 0;
        sim.Run(40);
        var w = sim.World; var r = w.Regions[0];
        var p = r.Producers.Find(x => x.GoodId == Catalog.CoalId)!;
        if (seize)
        {
            w.Coef.NationalizationSeizureRate = 0.25;
            w.NationalizeMines = true;
            r.NationalizedMask = w.NationalizedMask();
            p.BuiltScale = 0;
            w.Coef.SeizureResistanceWeight = 0.0;
            double sav0 = r.Pops[r.InvestorPopIndex].Savings.Value;
            w.StepStateTargets();
            Assert.True(p.BuiltScale > 0, "前提：接収が進まない");
            Assert.Equal(sav0, r.Pops[r.InvestorPopIndex].Savings.Value);   // 無補償
            // 接収の持ち物（持分・目標・国有の印）は元へ戻す＝双子との違いは接収が残した状態だけ
            p.BuiltScale = 0; p.StateTarget = 0; w.Coef.NationalizationSeizureRate = 0; w.NationalizeMines = false; r.NationalizedMask = 0;
        }
        return (w, r, p);
    }

    private static double Budget(World w, Region r, double savings)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_nochill_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*"); Instruments.SelectTables("consf_s");
            r.Pops[r.InvestorPopIndex].SetSavings(savings);
            var before = Instruments.U4Of(r)?.Budget ?? 0.0;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            var a = Instruments.U4Of(r);
            Assert.NotNull(a);
            Assert.True(a!.Judged >= 1, "前提：投資の判定が走らない");
            return a.Budget - before;
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 門1_無補償で工場を取られても次の月の民間の投資の予算は恐れで減らない()
    {
        const double S = 1e15;
        var (ws, rs, _) = Board(true); var (wn, rn, _) = Board(false);
        double bs = Budget(ws, rs, S), bn = Budget(wn, rn, S);
        _out.WriteLine($"接収後の予算={bs:G10}・双子={bn:G10}・貯蓄×割合={S * ws.Coef.IndInvestmentFrac.Value:G10}");
        Assert.True(bs > 0, "前提：予算が立たない");
        Assert.Equal(bn, bs);                                            // 接収の履歴は予算に効かない
        double hand = S * ws.Coef.IndInvestmentFrac.Value;               // 手の数＝貯蓄×割合
        Assert.True(Math.Abs(bs / hand - 1.0) < 1e-3, $"予算 {bs} は 貯蓄×割合 {hand} と一致するはず");
    }

    [Fact]
    public void 門1逆側_取られて貯蓄が減った分は予算も同じ比で減る()
    {
        const double S = 1e15;
        var (ws, rs, _) = Board(true); var (wh, rh, _) = Board(true);
        double full = Budget(ws, rs, S), half = Budget(wh, rh, S / 2);
        _out.WriteLine($"全額={full:G10}・半分={half:G10}");
        Assert.True(Math.Abs(half / full - 0.5) < 1e-3, $"貯蓄が半分なら予算も半分のはず：{half / full}");
    }
}
