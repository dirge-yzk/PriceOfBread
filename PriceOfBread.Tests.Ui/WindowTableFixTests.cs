using System.Reflection;
using PriceOfBread.App;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore.Display;
using PriceOfBread.App.Layout;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>(2279) c354wn 画面の窓と年表の誤り 10 件の番人。実際の GameViewModel を作って確かめる（タイマーは動かさず Shutdown で止める・画面は出さない）。期待は手の数か盤で作る。</summary>
public class WindowTableFixTests
{
    private const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;

    private static (MultiNationSim Sim, GameViewModel Vm, World W, Power Me, World Fw) Board()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 2279UL, coef: new Coefficients()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var me = w.SelfPower!;
        me.IsPlayer = true;
        foreach (var p in sim.Diplomacy.Powers) if (p != me) sim.Diplomacy.SeedTension(me, p, 0);   // 緊張の窓を混ぜない
        return (sim, new GameViewModel(sim, 0), w, me, sim.Nations[1].World);
    }

    private static T Get<T>(object o, string name) => (T)o.GetType().GetField(name, NP)!.GetValue(o)!;
    private static void Set(object o, string name, object? v) => o.GetType().GetField(name, NP)!.SetValue(o, v);
    private static object? Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, NP)!.Invoke(o, args);
    private static Region Port(World w) => w.Regions.First(r => r.IsPort && MapData.CityCoords.ContainsKey(r.Name) && !ReferenceEquals(r, w.Region));
    private static MapHoverInfo Hover(GameViewModel vm, Region rg) => (MapHoverInfo)Call(vm, "ProvinceHoverOf", rg)!;
    private static string PortLine(MapHoverInfo h) => h.Lines.First(l => l.Text.StartsWith("港の取引額")).Text;
    private static void RefreshAll(GameViewModel vm) => Call(vm, "Refresh", true);

    // ---- B57：窓「州」の中身が最後に押した時の値のまま更新されない ----
    [Fact]
    public void B57_ShownProvince_FollowsTheQuarterRefresh()
    {
        var (_, vm, w, _, _) = Board();
        try
        {
            var rg = Port(w);
            rg.LastPortThroughput = 3000;
            vm.MapHover = Hover(vm, rg);
            Assert.Equal($"港の取引額：{Fmt.Money(1000)}/月", PortLine(vm.ShownHover!));
            rg.LastPortThroughput = 9000;
            RefreshAll(vm);   // 四半期の更新
            Assert.Equal($"港の取引額：{Fmt.Money(3000)}/月", PortLine(vm.ShownHover!));   // 今の値（手の数＝9000÷3）
        }
        finally { vm.Shutdown(); }
    }

    [Fact]
    public void B57_ShownProvince_TitleFollowsTheNewOwnerAfterCession()
    {
        var (sim, vm, w, _, fw) = Board();
        try
        {
            var rg = Port(w);
            vm.MapHover = Hover(vm, rg);
            string before = vm.ShownHover!.Title;
            w.Regions.Remove(rg); fw.Regions.Add(rg);   // 割譲＝州の持ち主が替わる
            RefreshAll(vm);
            Assert.NotEqual(before, vm.ShownHover!.Title);
            Assert.Contains(PowerLabel.Of(fw.SelfPower!, sim.Diplomacy.Wars), vm.ShownHover.Title);
        }
        finally { vm.Shutdown(); }
    }

    [Fact]
    public void B57_ClosedWindow_IsNotRebuilt_UntilReopened()
    {
        var (_, vm, w, _, _) = Board();
        try
        {
            var rg = Port(w);
            rg.LastPortThroughput = 3000;
            vm.MapHover = Hover(vm, rg);
            var old = vm.ShownHover;
            vm.Layout.Toggle(Slot.Province);            // 閉じる
            Assert.False(vm.Layout.IsShown(Slot.Province));
            rg.LastPortThroughput = 9000;
            RefreshAll(vm);
            Assert.Same(old, vm.ShownHover);            // 閉じている間は作り直さない
            vm.Layout.Toggle(Slot.Province);            // 開き直す
            Assert.NotSame(old, vm.ShownHover);
            Assert.Equal($"港の取引額：{Fmt.Money(3000)}/月", PortLine(vm.ShownHover!));
        }
        finally { vm.Shutdown(); }
    }
}
