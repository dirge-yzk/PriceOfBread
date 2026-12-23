using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>E2/E3（docs/202608/20260814_選挙を動詞にする_部分完了.md §3-0〜3-3・§7の梯子）の番人。
/// ON経路＝公示の中身（支持上位3思想＋看板議題）と
/// 加担の決着（押し込みが1回で消費される）を固定する。点火（E4＝AI即決）は単独の測定ラウンドで。</summary>
public class ElectionEventTests
{
    [Fact]
    public void ONでは公示が立ち加担は開票1回で消費される()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: 5);
        var w = sim.Nations[0].World;
        w.SelfPower!.IsPlayer = true;
        var c = w.Coef;   // ⚠sim.Coef ではない（Fiscal/議会は各国 World.Coef を読む＝汚職の試験の教訓）
        // ★計器の隔離（2026-09-22）：飢餓の駆動（既定で点火＝階層3分割と対）を外す。英1国だけの世界は食料を輸入できず（主食充足≈0.75）、
        //   飢餓の駆動で1786年に内戦へ入り選挙が止まる＝この番人の前提（選挙のある英が4年続く）が世界の偶然になる。測るのは選挙の公示の機構だけ。
        c.FamineDriveGain = 0;
        sim.StartWarmup();
        ElectionEvent? seen = null;
        for (int q = 0; q < (int)c.ElectionIntervalQuarters + 2 && seen is null; q++)
        {
            sim.StepQuarter();
            if (w.PendingElection is { } ev)
            {
                seen = ev;
                Assert.InRange(ev.AgendaIdeologies.Length, 1, 3);            // 支持のある思想だけが議題を掲げる
                Assert.Equal(ev.AgendaIdeologies.Length, ev.AgendaLabels.Length);
                foreach (var l in ev.AgendaLabels) Assert.False(string.IsNullOrEmpty(l));
                // 加担：議題の先頭の思想へ**裁量余剰の50%**を注ぐ（★E3''確定形＝第2引数はレバー＝金の割合。
                // 余白ゲートで拒まれても択は消える＝どちらでも公示はクリアされる）
                w.ResolveElection(ev.AgendaIdeologies[0], 0.5);
                Assert.Null(w.PendingElection);
            }
        }
        Assert.NotNull(seen);   // 公示が一度も立たない＝配線切れ
        // 開票（次の総選挙）を跨ぐと押し込みは必ず消費されている
        for (int q = 0; q < (int)c.ElectionIntervalQuarters + 2; q++) sim.StepQuarter();
        Assert.Equal(-1, w.ElectionPushIdeology);
        Assert.Equal(0.0, w.ElectionPushStrength, 12);
    }

    /// <summary>(2238) A6：本物の公示で、同じ族の自由と共和が違う議題を掲げる。思想の割合は試験が置き、要求の並びは盤の物を読む。</summary>
    [Fact]
    public void A6_公示の3つの議題は重ならず共和は自由の次の要求を掲げる()
    {
        var w = new Simulation(WorldData.ByName("イギリス").ToScenario(1789), new NullAgent()).World;
        foreach (var p in w.AllPops())
        {
            System.Array.Clear(p.IdeologyShares);
            p.IdeologyShares[(int)Ideology.Liberalism] = 0.5; p.IdeologyShares[(int)Ideology.Republicanism] = 0.3; p.IdeologyShares[(int)Ideology.Traditionalism] = 0.2;
        }
        var lib = FactionSnapshot.ComputeDemands(w, 1); var con = FactionSnapshot.ComputeDemands(w, 0);
        Assert.True(lib.Count >= 2 && con.Count == 3, $"前提が崩れた：要求の数 自由 {lib.Count}・保守 {con.Count}");
        var ev = Parliament.BuildElectionEvent(w, w.Coef);
        Assert.Equal([(int)Ideology.Liberalism, (int)Ideology.Republicanism, (int)Ideology.Traditionalism], ev.AgendaIdeologies);
        (PolicyAxis, bool) At(int k) => (ev.AgendaAxes[k], ev.AgendaIncrease[k]);
        Assert.Equal((lib[0].Axis, lib[0].Increase), At(0));
        Assert.Equal((lib[1].Axis, lib[1].Increase), At(1));
        Assert.Equal(con.Select(d => (d.Axis, d.Increase)).First(d => d != At(0) && d != At(1)), At(2));
        Assert.Equal(3, ev.AgendaLabels.Select(l => l[(l.IndexOf('：') + 1)..]).Distinct().Count());
    }
}
