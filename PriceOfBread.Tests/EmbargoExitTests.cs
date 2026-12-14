using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1889) 線 c262eb・(1893) 線 c263eb：平時の禁輸の出口（台帳 A088）の機構の番人。事前登録 measurements/m1889_20261215_prereg_eb.txt の門 A〜E と measurements/m1893_20261215_prereg_eb.txt の門 F1〜F3・G。
/// 挑発で立った禁輸は、交戦でなく・両向きの挑発の正のならしが流れ切り・緊張がライバルの線 RivalTensionThreshold 未満へ冷めた組で（(1893) c263eb で友好の線 FriendlyTensionMax から移した）、外交の月の段（DriftTension の末）で外れる（緩和の負のならしは止めない）。
/// 盤面は試験の中で置く（3 国 西・英・普・種 1789・1 四半期回した後）。月は Diplomacy.Step(c, month: 61)＝四半期の AI が走らない月。
/// 期待は手で置いた緊張（5・30・45・60・0）と線の既定（40・旧の線 20）からの向きだけ＝エンジンの式を写さない。
/// </summary>
[Collection("Instruments")]
public class EmbargoExitTests
{
    const ulong Seed = 1789UL;

    static MultiNationSim WarmSim()
    {
        var sim = new MultiNationSim([NationConfig.Iberia(), NationConfig.Britain(), NationConfig.Prussia()], seed: Seed);
        sim.StepQuarter();
        return sim;
    }

    static void SetTension(Diplomacy dip, Power a, Power b, double v) => dip.AddTension(a, b, v - dip.Tension(a, b), TensionReason.Initial);
    static void Month(MultiNationSim sim) => sim.Diplomacy.Step(sim.Coef, month: 61);
    static void FlushRamp(MultiNationSim sim) { for (int i = 0; i < 2 * sim.Coef.TensionActionRampMonths; i++) sim.Diplomacy.StepTensionRamp(sim.Coef); }

    static (MultiNationSim sim, Diplomacy dip, Power fr, Power br) Provoked()
    {
        var sim = WarmSim(); var dip = sim.Diplomacy;
        var fr = sim.Nations[0].World.SelfPower!; var br = sim.Nations[1].World.SelfPower!;
        Assert.False(dip.IsAtWar(fr, br), "前提：西と英が交戦中");
        Assert.False(dip.IsDependentOf(fr, br) || dip.IsDependentOf(br, fr), "前提：西と英に従属がある");
        Assert.True(dip.RaiseTension(fr, br, sim.Coef), "前提：西が英を挑発できない");
        return (sim, dip, fr, br);
    }

    [Fact]
    public void A_挑発で禁輸は押した瞬間に立つ()
    {
        var (_, dip, fr, br) = Provoked();
        Assert.True(dip.HasEmbargo(fr, br));
        Assert.True(dip.HasEmbargo(br, fr));
    }

    [Fact]
    public void B_ならしが済み交戦なしで緊張が線の下へ冷めると外れ交易の届きが戻る()
    {
        var (sim, dip, fr, br) = Provoked();
        FlushRamp(sim);
        Assert.Equal(0.0, dip.TensionRampRemaining(fr, br));
        Assert.Equal(0.0, dip.TensionRampRemaining(br, fr));
        Assert.True(dip.HasEmbargo(fr, br), "前提：ならしを流しただけで外れた");
        SetTension(dip, fr, br, 5);
        Month(sim);
        Assert.True(dip.Tension(fr, br) < sim.Coef.RivalTensionThreshold, $"前提：月の後の緊張 {dip.Tension(fr, br)} が線以上");
        Assert.False(dip.IsAtWar(fr, br), "前提：月の中で開戦した");
        Assert.False(dip.HasEmbargo(fr, br), "冷めた平時の組の禁輸が外れない（片方向の錠のまま）");
        double open = dip.TradeAccess(fr);
        Assert.True(dip.RaiseTension(fr, br, sim.Coef));   // 同じ盤面・同じ月で禁輸だけを戻す（TradeAccess はならしを読まない）
        double shut = dip.TradeAccess(fr);
        Assert.True(open > shut + 1e-9, $"外れても交易の届きが戻らない（外れ {open:G17}・禁輸 {shut:G17}）");
    }

    [Fact]
    public void C1_ならしが残る間は緊張が低くても外れない()
    {
        var (sim, dip, fr, br) = Provoked();
        SetTension(dip, fr, br, 0);
        Month(sim);
        Assert.True(dip.TensionRampRemaining(fr, br) > 0, "前提：1 か月でならしが流れ切った");
        Assert.True(dip.Tension(fr, br) < sim.Coef.RivalTensionThreshold, $"前提：緊張 {dip.Tension(fr, br)} が線以上（ならしの条件を測れない）");
        Assert.True(dip.HasEmbargo(fr, br), "挑発のならしが残る月に禁輸が外れた");
    }

    [Fact]
    public void C2_線以上の緊張では外れない()
    {
        var (sim, dip, fr, br) = Provoked();
        FlushRamp(sim);
        SetTension(dip, fr, br, 60);
        Month(sim);
        Assert.Equal(0.0, dip.TensionRampRemaining(fr, br));
        Assert.True(dip.Tension(fr, br) >= sim.Coef.RivalTensionThreshold, $"前提：緊張 {dip.Tension(fr, br)} が線の下");
        Assert.True(dip.HasEmbargo(fr, br), "線以上の緊張の組で禁輸が外れた");
    }

    [Fact]
    public void C3_緩和の負のならしが流れる間も冷めた組は外れる()
    {
        var (sim, dip, fr, br) = Provoked();
        FlushRamp(sim);
        Assert.True(dip.EaseTension(fr, br, sim.Coef), "前提：西が英へ緩和できない");
        SetTension(dip, fr, br, 5);
        Month(sim);
        Assert.True(dip.TensionRampRemaining(fr, br) < 0, $"前提：緩和のならしが 1 か月で流れ切った（{dip.TensionRampRemaining(fr, br)}）");
        Assert.False(dip.TensionRampRemaining(br, fr) > 0, "前提：逆向きに挑発のならしがある");
        Assert.True(dip.Tension(fr, br) < sim.Coef.RivalTensionThreshold, $"前提：月の後の緊張 {dip.Tension(fr, br)} が線以上");
        Assert.False(dip.IsAtWar(fr, br), "前提：月の中で開戦した");
        Assert.False(dip.HasEmbargo(fr, br), "緩和を押したら禁輸が長く残った（負のならしで外れが止まる）");
    }

    [Fact]
    public void D1_交戦中は外れず終戦で外れる()
    {
        var sim = WarmSim(); var dip = sim.Diplomacy;
        var fr = sim.Nations[0].World.SelfPower!; var br = sim.Nations[1].World.SelfPower!;
        Assert.True(dip.DeclareWar(fr, br, sim.Coef), "前提：西が英へ宣戦できない");
        Assert.True(dip.HasEmbargo(fr, br), "開戦の強制禁輸が立たない");
        SetTension(dip, fr, br, 0);
        Month(sim);
        Assert.True(dip.IsAtWar(fr, br), "前提：1 か月で戦争が終わった");
        Assert.True(dip.Tension(fr, br) < sim.Coef.RivalTensionThreshold, $"前提：緊張 {dip.Tension(fr, br)} が線以上（交戦の条件を測れない）");
        Assert.Equal(0.0, dip.TensionRampRemaining(fr, br));
        Assert.Equal(0.0, dip.TensionRampRemaining(br, fr));
        Assert.True(dip.HasEmbargo(fr, br), "交戦中の組の禁輸が外れた");
        int wi = dip.Wars.FindIndex(w => (w.A == fr && w.B == br) || (w.A == br && w.B == fr));
        Assert.True(wi >= 0, "前提：西と英の戦争が一覧に無い");
        // 講和の 1 本（ResolvePeace → EndWar）＝月の講和の走査が通る口（private）を盤面から直に踏む
        typeof(Diplomacy).GetMethod("ConcludeWar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(dip, [sim.Coef, dip.Wars[wi], wi, null, 1.0]);
        Assert.False(dip.IsAtWar(fr, br), "前提：講和で戦争が終わらない");
        Assert.False(dip.HasEmbargo(fr, br), "終戦で禁輸が外れない");
    }

    [Fact]
    public void D2_従属の整列と国の除去の外し方は今のまま()
    {
        var (sim, dip, fr, br) = Provoked();
        dip.SetDependency(fr, br);
        dip.StepDependency(sim.Coef, 61);
        Assert.False(dip.HasEmbargo(fr, br), "従属の整列で禁輸が外れない");

        var (sim2, dip2, fr2, br2) = Provoked();
        dip2.RemovePower(br2, sim2.Coef);
        Assert.False(dip2.HasEmbargo(fr2, br2), "国の除去で禁輸が外れない");
    }

    [Fact]
    public void E_計器の外れの資格の延べはエンジンが外した延べと一致する()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_eb_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("dipcool_s");
        string[] head, row;
        try
        {
            var sim = new MultiNationSim([NationConfig.Iberia(), NationConfig.Britain(), NationConfig.Prussia()], seed: Seed);
            var dip = sim.Diplomacy; var c = sim.Coef;
            var fr = sim.Nations[0].World.SelfPower!; var br = sim.Nations[1].World.SelfPower!;
            try
            {
                Instruments.Phase(sim, Seed, "open");
                sim.StartWarmup();
                Instruments.Phase(sim, Seed, "warm");
                sim.StepQuarter(); Instruments.Quarter(sim, Seed, 0);   // ここまでの月を 1 行目へ流す
                Assert.True(dip.RaiseTension(fr, br, c), "前提：西が英を挑発できない");
                SetTension(dip, fr, br, 5); Month(sim);                  // ① ならしが残る＝資格なし・外さない（ならしの条件を外す突然変異で食い違う）
                Assert.True(dip.HasEmbargo(fr, br), "ならしが残る月に外れた");
                FlushRamp(sim);
                SetTension(dip, fr, br, 60); Month(sim);                 // ② 線以上＝資格なし・外さない（線を無視する突然変異で食い違う）
                Assert.True(dip.HasEmbargo(fr, br), "線以上の月に外れた");
                SetTension(dip, fr, br, 5); Month(sim);                  // ③ 資格あり・外す
                Assert.False(dip.HasEmbargo(fr, br), "資格のある月に外れない");
                Instruments.Quarter(sim, Seed, 1);
            }
            finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"dipcool_s{Seed}.tsv"));
            head = lines[0].Split('\t');
            Assert.Equal(Instruments.DipcoolHeaderText.Split('\t'), head);
            Assert.True(lines.Length >= 3, $"前提：行の数 {lines.Length}");
            row = lines[2].Split('\t');
            Assert.Equal(head.Length, row.Length);
        }
        finally
        {
            Instruments.SelectTables(null); Instruments.Configure(null, null);
            if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
        }
        int Col(string name) => int.Parse(row[System.Array.IndexOf(head, name)], System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(Col("embPeacePairs") >= 1, $"平時の禁輸の組 {Col("embPeacePairs")}");
        Assert.True(Col("embExitRows") >= 1, $"外れの資格の延べ {Col("embExitRows")}");
        Assert.Equal(Col("embExitRows"), Col("embReleasedRows"));
    }

    [Fact]
    public void F1_緊張が友好の線とライバルの線の間でも冷めた組は外れる()
    {
        var (sim, dip, fr, br) = Provoked();
        FlushRamp(sim);
        SetTension(dip, fr, br, 30);
        Month(sim);
        double t = dip.Tension(fr, br);
        Assert.True(t >= sim.Coef.FriendlyTensionMax && t < sim.Coef.RivalTensionThreshold, $"前提：月の後の緊張 {t} が友好の線とライバルの線の間にない");
        Assert.False(dip.IsAtWar(fr, br), "前提：月の中で開戦した");
        Assert.False(dip.HasEmbargo(fr, br), "ライバルの線の下へ冷めた平時の組の禁輸が外れない");
    }

    [Fact]
    public void F2_ライバルの線以上の間は外れない()
    {
        var (sim, dip, fr, br) = Provoked();
        FlushRamp(sim);
        SetTension(dip, fr, br, 45);
        Month(sim);
        Assert.Equal(0.0, dip.TensionRampRemaining(fr, br));
        Assert.True(dip.Tension(fr, br) >= sim.Coef.RivalTensionThreshold, $"前提：月の後の緊張 {dip.Tension(fr, br)} がライバルの線の下");
        Assert.True(dip.HasEmbargo(fr, br), "ライバルの線以上の組で禁輸が外れた");
    }

    [Fact]
    public void F3_Idの大きい国が小さい国を挑発した組は逆の向きのならしが残る間は外れない()
    {
        var sim = WarmSim(); var dip = sim.Diplomacy;
        var x = sim.Nations[0].World.SelfPower!; var y = sim.Nations[1].World.SelfPower!;
        var (actor, target) = x.Id > y.Id ? (x, y) : (y, x);
        Assert.True(actor.Id > target.Id, "前提：挑発する側の Id が相手より大きくない");
        Assert.False(dip.IsAtWar(actor, target), "前提：交戦中");
        Assert.True(dip.RaiseTension(actor, target, sim.Coef), "前提：挑発できない");
        SetTension(dip, actor, target, 5);
        Month(sim);
        Assert.True(dip.TensionRampRemaining(actor, target) > 0, "前提：1 か月で挑発のならしが流れ切った");
        Assert.False(dip.TensionRampRemaining(target, actor) > 0, "前提：鍵の向き（小 Id→大 Id）に挑発のならしがある");
        Assert.True(dip.Tension(actor, target) < sim.Coef.RivalTensionThreshold, $"前提：緊張 {dip.Tension(actor, target)} が線以上（ならしの条件を測れない）");
        Assert.True(dip.HasEmbargo(actor, target), "鍵と逆の向きの挑発のならしが残る月に禁輸が外れた");
    }

    [Fact]
    public void G_計器は旧の線の資格と往復とならしだけの形の候補を同じ盤面で数える()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_eb_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        Instruments.SelectTables("dipcool_s");
        string[] head, row;
        try
        {
            var sim = new MultiNationSim([NationConfig.Iberia(), NationConfig.Britain(), NationConfig.Prussia()], seed: Seed);
            var dip = sim.Diplomacy; var c = sim.Coef;
            var fr = sim.Nations[0].World.SelfPower!; var br = sim.Nations[1].World.SelfPower!;
            try
            {
                Instruments.Phase(sim, Seed, "open");
                sim.StartWarmup();
                Instruments.Phase(sim, Seed, "warm");
                sim.StepQuarter(); Instruments.Quarter(sim, Seed, 0);   // ここまでの月を 1 行目へ流す
                Assert.True(dip.RaiseTension(fr, br, c), "前提：西が英を挑発できない");
                SetTension(dip, fr, br, 30); Month(sim);                 // ① ならしが残る＝どの形でも資格なし
                Assert.True(dip.HasEmbargo(fr, br), "ならしが残る月に外れた");
                FlushRamp(sim);
                SetTension(dip, fr, br, 60); Month(sim);                 // ② ならしが流れ切った・線以上＝ならしだけの形の資格に初めて入る・新旧の線の資格なし
                Assert.True(dip.HasEmbargo(fr, br), "ライバルの線以上の月に外れた");
                SetTension(dip, fr, br, 30); Month(sim);                 // ③ 新の線の資格あり・旧の線の資格なし＝外れる
                Assert.False(dip.HasEmbargo(fr, br), "新の線の資格のある月に外れない");
                Assert.True(dip.RaiseTension(fr, br, c), "前提：西が英を再び挑発できない");
                Month(sim);                                              // ④ 再び立った禁輸を計器が見る＝往復 1
                Assert.True(dip.HasEmbargo(fr, br), "再び挑発した月に外れた");
                Instruments.Quarter(sim, Seed, 1);
            }
            finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"dipcool_s{Seed}.tsv"));
            head = lines[0].Split('\t');
            Assert.Equal(Instruments.DipcoolHeaderText.Split('\t'), head);
            Assert.True(lines.Length >= 3, $"前提：行の数 {lines.Length}");
            row = lines[2].Split('\t');
            Assert.Equal(head.Length, row.Length);
        }
        finally
        {
            Instruments.SelectTables(null); Instruments.Configure(null, null);
            if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
        }
        double Col(string name) => double.Parse(row[System.Array.IndexOf(head, name)], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(1.0, Col("embExitRows"));
        Assert.Equal(1.0, Col("embReleasedRows"));
        Assert.Equal(0.0, Col("embExitRowsOld"));
        Assert.Equal(1.0, Col("embReraiseRows"));
        // (1893) 腕の前の反証役の低：長さの和を盤面の月の数から等号で確かめる（エンジンと計器の式を写さない）。
        // 盤面の月：① 最初に見た月・② ならしだけの形の資格に入った月・③ 外れた月・④ 再び立った月（1 か月ずつ進めた）。
        const int seenMonth = 1, altMonth = 2, releasedMonth = 3, reraisedMonth = 4;
        Assert.Equal(reraisedMonth - releasedMonth, Col("embReraiseGapMonthsSum"));
        Assert.Equal(1.0, Col("embAltRampRows"));
        Assert.Equal(altMonth - seenMonth, Col("embAltRampAgeSum"));
    }
}
