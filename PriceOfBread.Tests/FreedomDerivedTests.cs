using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>線 fx/holdmand の項 P20（〈AI の推奨・確認待ち〉・事前の登録 D:/PoB_work/spare_1205/root1224_fx_holdmand.md）：自由度は貯めず、参政権と報道の法から読む時に計算する。
/// 旧＝Politics.Step の終わりに書いた欄を次の四半期に読む＝法を変えた四半期の侵食と、国どうしの法の隔たりの緊張が、変える前の値を読んだ。突然変異〈欄へ戻す〉で全て赤。</summary>
public class FreedomDerivedTests
{
    private const string GapReason = "制度ギャップ侵食(意識と参政権・報道の乖離)";

    [Fact]
    public void 法を変えた同じ四半期に_正統性の侵食は新しい自由度を読む()
    {
        double Gap(bool reform)
        {
            var w = new Simulation(NationConfig.France().ToScenario(41), new NullAgent()).World;
            w.Explain = new ExplainLedger();
            foreach (var p in w.AllPops()) p.Consciousness = 0.5;
            w.Suffrage = Suffrage.None; w.Censorship = CensorshipLaw.StatePressOnly;
            Politics.Step(w, w.Coef);
            foreach (var p in w.AllPops()) p.Consciousness = 0.5;
            if (reform) { w.Suffrage = Suffrage.Universal; w.Censorship = CensorshipLaw.FreePress; }   // 自由度 0.65＋0.25＝0.9＞代表の閾値 0.6
            Politics.Step(w, w.Coef);
            return w.Explain.Get("Legitimacy").Single(t => t.Reason == GapReason).Delta;
        }
        Assert.True(Gap(false) < 0, "前提：閉じた法のままなら侵食がある");
        Assert.Equal(0.0, Gap(true));
    }

    [Fact]
    public void 法を変えた同じ月に_国どうしの法の隔たりの緊張は新しい自由度を読む()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], 7, _ => new NullAgent());
        var d = sim.Diplomacy; var c = sim.Nations[0].World.Coef;
        var a = sim.Nations[0].World.SelfPower!; var b = sim.Nations[1].World.SelfPower!;
        Assert.False(d.IsAtWar(a, b));
        var wa = a.Nation!; var wb = b.Nation!;
        double Law() => d.TensionBreakdown(a, b).Where(t => t.Reason == TensionReason.Law).Sum(t => t.Value);
        double Step()
        {
            d.SeedTension(a, b, 50);   // 0 と上限から離す
            double before = Law();
            typeof(Diplomacy).GetMethod("AffinityTensions", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(d, [c]);
            return Law() - before;
        }
        wa.Suffrage = Suffrage.None; wa.Censorship = CensorshipLaw.StatePressOnly;        // 0.20
        wb.Suffrage = Suffrage.Universal; wb.Censorship = CensorshipLaw.FreePress;        // 0.90
        Assert.Equal(0.70 * c.LawTensionPerMonth, Step(), 9);
        wa.Suffrage = Suffrage.Universal; wa.Censorship = CensorshipLaw.FreePress;        // 隔たり 0
        Assert.Equal(0.0, Step(), 9);
    }

    /// <summary>セーブの往復：自由度は参政権と報道から戻る。欄が無い（世界の欄の名に自由度が残っていない）。助走で政治を止めた間も法の値を返す。</summary>
    [Fact]
    public void 自由度はセーブに載せず_往復の後も法から同じ値を返す()
    {
        Assert.DoesNotContain(typeof(World).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), f => f.Name.Contains("Freedom>") || f.Name == "Freedom");
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], 7, _ => new NullAgent());
        sim.StartWarmup();
        for (int q = 0; q < 2; q++) sim.StepQuarter();
        var w = sim.Nations[0].World;
        w.Suffrage = Suffrage.Census; w.Censorship = CensorshipLaw.Censorship;   // 四半期の途中で法が変わった盤
        Assert.Equal(0.65, w.Freedom, 12);                                        // 0.50＋0.25×0.6
        w.PoliticsEnabled = false; Assert.Equal(0.65, w.Freedom, 12); w.PoliticsEnabled = true;
        using var ms = new MemoryStream();
        SaveGame.Save(sim, ms); ms.Position = 0;
        var back = SaveGame.Load(ms);
        Assert.Equal(0, SaveGame.StateDiff(sim, back, 5).Values);
        for (int i = 0; i < sim.Nations.Count; i++) Assert.Equal(sim.Nations[i].World.Freedom, back.Nations[i].World.Freedom);
        sim.StepQuarter(); back.StepQuarter();
        Assert.Equal(0, SaveGame.StateDiff(sim, back, 5).Values);
    }
}
