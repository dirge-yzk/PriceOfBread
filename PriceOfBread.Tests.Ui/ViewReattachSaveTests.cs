using System.Reflection;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>(2219) 画面の操作国の取り違えと付け直し・セーブの番人。実際の GameViewModel を作って確かめる（タイマーは動かさず Shutdown で止める・画面は出さない）。
/// 盤：イギリスとフランスの世界に SpawnNation で末尾に 1 国を足す＝Powers は開幕の国の後ろに抽象の標的が挟まるので、Nations の添字と Powers の添字が食い違う。</summary>
public class ViewReattachSaveTests
{
    private const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;

    private sealed record Board(MultiNationSim Sim, int Appended);

    private static Board MakeBoard()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 2219UL, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations.First(n => Instruments.NameOf(n.World) == "イギリス");
        var regs = new List<Region> { uk.World.Regions[^1] };
        typeof(MultiNationSim).GetMethod("SpawnNation", NP)!.Invoke(sim, [uk, regs, null]);
        Assert.Equal(3, sim.Nations.Count);
        return new(sim, sim.Nations.Count - 1);
    }

    private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, NP)!.GetValue(o)!;
    private static void SetField(object o, string name, object? v) => o.GetType().GetField(name, NP)!.SetValue(o, v);
    private static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, NP)!.Invoke(o, args)!;

    private static Power MeOf(GameViewModel vm) => (Power)typeof(GameViewModel).GetProperty("Me", NP)!.GetValue(vm)!;

    // ---- T1 H1：操作国の引き方 ----
    [Fact]
    public void H1_AppendedNation_MeIsOwnPower_NotPowersByNationIndex()
    {
        var b = MakeBoard();
        var powers = b.Sim.Diplomacy.Powers;
        Assert.NotSame(b.Sim.Nations[b.Appended].World.SelfPower, powers[b.Appended]);   // 前提：添字で引くと別の物を指す盤になっている
        var vm = new GameViewModel(b.Sim, b.Appended);
        try { Assert.Same(b.Sim.Nations[b.Appended].World.SelfPower, MeOf(vm)); }
        finally { vm.Shutdown(); }
        var vm0 = new GameViewModel(b.Sim, 0);   // 逆側：開幕の国は添字が同じ＝今と同じ
        try { Assert.Same(powers[0], MeOf(vm0)); Assert.Same(b.Sim.Nations[0].World.SelfPower, MeOf(vm0)); }
        finally { vm0.Shutdown(); }
    }

    // ---- T1b H1：走査の番人（Powers を Nations の添字で引く口が App に無い） ----
    [Fact]
    public void H1_Scan_NoPowersIndexedByPlayerIndexInApp()
    {
        string dir = System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.App");
        var hits = new List<string>();
        foreach (var f in System.IO.Directory.EnumerateFiles(dir, "*.cs", System.IO.SearchOption.AllDirectories))
        {
            if (f.Contains($"{System.IO.Path.DirectorySeparatorChar}obj{System.IO.Path.DirectorySeparatorChar}") || f.Contains($"{System.IO.Path.DirectorySeparatorChar}bin{System.IO.Path.DirectorySeparatorChar}")) continue;
            var lines = System.IO.File.ReadAllLines(f);
            for (int i = 0; i < lines.Length; i++)
                if (System.Text.RegularExpressions.Regex.IsMatch(lines[i], @"Powers\[_playerIndex\]")) hits.Add($"{System.IO.Path.GetFileName(f)}:{i + 1}");
        }
        Assert.Empty(hits);   // 件数の予言＝0
    }

    // ---- T8 P3：総動員 ----
    [Fact]
    public void P3_PeaceRefresh_DoesNotWriteMobilized()
    {
        var b = MakeBoard();
        var vm = new GameViewModel(b.Sim, 0);
        try
        {
            var w = b.Sim.Nations[0].World;
            Assert.False(w.AtWarNow);
            w.Mobilized = true;
            Call(vm, "Refresh", true);
            Assert.True(w.Mobilized);   // 平時に戻すのは本体（四半期の頭）＝画面は書かない
        }
        finally { vm.Shutdown(); }
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]   // 平時の窓：旗が残っていても印を付けない
    [InlineData(true, true, true)]     // 別の戦争で交戦中に総動員：付いたまま
    [InlineData(false, true, false)]
    public void P3_WarPopupMobilizeInitial(bool mobilized, bool atWar, bool expected)
        => Assert.Equal(expected, GameViewModel.WarPopupMobilizeInitial(mobilized, atWar));
}
