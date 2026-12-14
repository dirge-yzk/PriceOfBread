using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 犯罪と抑止（治安）：秩序＝実効治安維持力の人口カバレッジ。秩序が崩れ・大衆が闘争的になると犯罪率が立つ（窃盗の移しは (1849) で消した・台帳 A079）。
/// 治安維持力に革命鎮圧以外の日常の役割を与える＝警察を捨てた国家の平時コスト。
/// </summary>
public class CrimeTests
{
    [Fact]
    public void 治安維持力を捨てた不満国家には犯罪が湧き保存則は保たれる()
    {
        var guarded = new Simulation(NationConfig.Russia().ToScenario(101), new NullAgent());   // 高い治安維持力＝抑止が効く（人口正規化後＝強度700）
        var lawless = new Simulation(NationConfig.Russia().ToScenario(101), new NullAgent());
        lawless.World.PoliticalLockEnabled = false;   // 治安維持力の放棄→犯罪の機構を検証＝政治ロック（軍/旧支配層が解体に反対）とは直交なので隔離
        lawless.World.Policy.CoercionTarget = 0;   // 警察を解体
        guarded.Run(200);
        var ex = Record.Exception(() => lawless.Run(200));   // 無秩序の盤面でも保存則（§11.6）が破れない
        Assert.Null(ex);
        Assert.True(lawless.World.PublicOrder < guarded.World.PublicOrder,
            $"警察を解体しても秩序が落ちない（{guarded.World.PublicOrder:P0}→{lawless.World.PublicOrder:P0}）");
        Assert.True(lawless.World.CrimeRate > guarded.World.CrimeRate,
            $"無秩序で犯罪が湧かない（抑止あり{guarded.World.CrimeRate:P3} vs なし{lawless.World.CrimeRate:P3}）");
    }

    [Fact]
    public void 犯罪の率は州の秩序を読まず国の秩序だけで決まる()
    {
        // (850) c69po：州の秩序 order_r（Rule の無統治の目標）は犯罪の率に入れない＝闘争度を 2 回数えない（思想⑨）。
        // (1903) 旗 RuleOrderByRegion は焼いた＝旗 0 と旗 1 の双子の比べは外した。国の秩序だけで決まることは、州の秩序を読ませる突然変異（measurements/m1903_20261215_mut_bb.txt）で赤を見る。
        // 盤面（警察が足りない・州ごとに闘争度が違う）を 1 か月だけ踏み、州の犯罪率が (1−国の秩序) に比例する形（C÷(1−国の秩序)が州ごとに有限で非負）を見る。
        var s = new Simulation(NationConfig.Russia().ToScenario(101), new NullAgent());
        var w = s.World;
        w.Coercion = 0.4 * System.Math.Max(1.0, w.Coef.PoliticalReferencePop) * w.Coef.CrimeOrderPerPop;   // 切る前の被覆 0.4
        int i = 0;
        foreach (var r in w.Regions) { double m = 0.05 + 0.3 * (i++ % 3); foreach (var p in r.Pops) { p.Militancy = m; p.SetFill(0.2); } }
        Assert.True(w.PoliticsEnabled, "前提：政治のある世界（犯罪の段が走る）");
        Crime.Step(w, w.Coef);
        Assert.True(w.PublicOrder < 1.0, $"前提：警察が足りない {w.PublicOrder}");
        Assert.Contains(w.Regions, r => r.CrimeRate > 0);
        double lim = w.Coef.CrimeBase * (1.0 - w.PublicOrder) * (1.0 + w.Coef.CrimeUrbanWeight);
        foreach (var r in w.Regions) Assert.InRange(r.CrimeRate, 0.0, lim * (1 + 1e-9));   // 州の率は国の秩序の側の上限（clamp01 の 1・都市の 1）の内
    }

    [Fact]
    public void 満たされた社会は警察が薄くても平和()   // 犯罪の母体＝貧しく不満な大衆（豊かさそのものが抑止）
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(103), new UtilityAgent());   // 統治AI＝豊かな社会
        sim.Run(200);
        Assert.True(sim.World.CrimeRate < 0.005,
            $"豊かに統治された社会で犯罪が高止まり（{sim.World.CrimeRate:P2}/月）");
    }
}
