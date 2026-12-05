using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1616) c186lt 席の道を l≠0.5 で確かめる機構の試験（FactorySlotTests は盤面が l＝0.5 の工場だけ）。小麦粉 l＝0.05・パン l＝0.25・他 l＝0.5・λ0＝7。
/// 期待は手計算のリテラル。事前登録 measurements/m1616_20261204_prereg_lt.txt。DistributeSlots の重みは Assert しない。</summary>
public class FactorySlotLaborTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious, ExternalPressure = 0.1,
    };

    /// <summary>小麦粉・パン・他の適格な工場が門の開いた状態で揃う州を探し、他の適格な工場の取り分を 0 に置く。</summary>
    private static (Region r, Producer flour, Producer bread, Producer other) Board(Simulation sim)
    {
        var w = sim.World;
        foreach (var r in w.Regions)
        {
            Producer? f = null, b = null, o = null;
            foreach (var p in r.Producers)
            {
                if (!FactoryEquipment.Eligible(p) || p.Bankrupt || !(Discovery.Gate(r, p) > 0)) continue;
                if (p.GoodId == Catalog.FlourId) f ??= p;
                else if (p.GoodId == Catalog.BreadId) b ??= p;
                else o ??= p;
            }
            if (f is null || b is null || o is null) continue;
            foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.HeadsLastMonth = 0; }
            foreach (var p in new[] { f, b, o }) p.Productivity = 1.0;
            return (r, f, b, o);
        }
        throw new Xunit.Sdk.XunitException("小麦粉・パン・他の適格な工場が門の開いた状態で揃う州が無い");
    }

    private static Simulation Make(ulong seed)
    {
        var sim = new Simulation(Fr(seed), new NullAgent());
        sim.World.Coef.FactorySlots = 1;
        return sim;
    }

    [Fact]
    public void L1_素の労働は小麦粉0_05_パン0_25_他0_5()
    {
        var (_, f, b, o) = Board(Make(41));
        Assert.Equal(0.05, FactoryEquipment.RawLabor(f), 12);
        Assert.Equal(0.25, FactoryEquipment.RawLabor(b), 12);
        Assert.Equal(0.5, FactoryEquipment.RawLabor(o), 12);
    }

    [Fact]
    public void L2_席の能力はScale掛けλ0割るl掛けboost()
    {
        var (_, f, b, o) = Board(Make(42));
        f.Scale = 1.0; b.Scale = 1.0; o.Scale = 1.0;
        Assert.Equal(7.0 / 0.05 * 1.5, FactoryEquipment.SlotCapacity(f, 1.5), 9);   // 210
        Assert.Equal(7.0 / 0.25 * 1.5, FactoryEquipment.SlotCapacity(b, 1.5), 9);   // 42
        Assert.Equal(7.0 / 0.5 * 1.5, FactoryEquipment.SlotCapacity(o, 1.5), 9);    // 21
        Assert.Equal(210.0, FactoryEquipment.SlotCapacity(f, 1.5), 9);
        Assert.Equal(42.0, FactoryEquipment.SlotCapacity(b, 1.5), 9);
        Assert.Equal(21.0, FactoryEquipment.SlotCapacity(o, 1.5), 9);
    }

    /// <summary>頭数の立った工場の席＝頭数×Productivity×l÷7。眠った工場（頭数 0・門が開き倒産でない）は取り分×k（k＝頭数から置いた席の和÷その工場の取り分の和）を今の式のまま固定する。
    /// 注：k は取り分の単位（小麦粉の取り分は l が小さく席が少ない）と席の単位を混ぜる＝取り分 1 あたりの席は l に比例して違うので、眠った小麦粉の席は ×9.2 の向きにずれる（直すのは 2 の⑱・この試験は今の値を固定する）。</summary>
    [Fact]
    public void L3_置きは頭数から席を置き_眠った工場は州の換算kで置く()
    {
        var sim = Make(43);
        var (r, f, b, o) = Board(sim);
        f.HeadsLastMonth = 70; f.Scale = 2.0;    // 席＝70×0.05÷7＝0.5
        b.HeadsLastMonth = 28; b.Scale = 1.0;    // 席＝28×0.25÷7＝1.0
        o.HeadsLastMonth = 0; o.Scale = 3.0;     // 眠り＝3×k
        // 手計算：置く工場は小麦粉とパンだけ（他の適格な工場は取り分 0・頭数 0）。k＝(0.5＋1.0)÷(2.0＋1.0)＝0.5
        FactoryEquipment.PlaceSlots(r, sim.World.Coef);
        Assert.True(r.SlotsPlaced);
        Assert.Equal(0.5, f.Scale, 12);
        Assert.Equal(1.0, b.Scale, 12);
        Assert.Equal(1.5, o.Scale, 12);          // 3×0.5
    }

    [Fact]
    public void L4_注入された頭数は席掛け稼働_1を超えない()
    {
        var (_, f, b, o) = Board(Make(44));
        f.Scale = 4.0; f.Capacity = 840.0; f.Output = 210.0;   // 稼働 0.25 → 1.0
        b.Scale = 2.0; b.Capacity = 84.0; b.Output = 168.0;    // 稼働 2 → 1 で頭打ち → 2.0
        o.Scale = 3.0; o.Capacity = 0.0; o.Output = 5.0;       // 能力 0 → 0
        Assert.Equal(1.0, FactoryEquipment.InjectedHeads(f), 12);
        Assert.Equal(2.0, FactoryEquipment.InjectedHeads(b), 12);
        Assert.Equal(0.0, FactoryEquipment.InjectedHeads(o), 12);
    }
}
