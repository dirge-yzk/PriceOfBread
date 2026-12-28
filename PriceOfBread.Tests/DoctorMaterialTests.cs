using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>医者の材料は薬だけ（設計 D:/PoB_work/spare_1205/root1228_medprice.md §5〈AI の推奨・確認待ち〉）。
/// 前は医療 1 に石鹸 0.05 も要り、石鹸の棚が空の州では薬が在っても診療が全部止まっていた（1790 年の医者の作った量は診られる量の 0.49）。
/// 盤は試験の中で置く：1 州・値段 1・医者 1 人の層と薬と石鹸の棚だけ。作り手の材料は財の表の行から写す（開幕の作り手と同じ）。期待は手の算術で書く。
/// 突然変異：表へ石鹸 0.05 を戻す→1・3・4 が赤／薬の行を消す→4 つとも赤／表の片方だけ戻す→BreakDetectionTests も赤／作る量が材料の届きの一番小さい比を読まない→2 が赤。</summary>
public class DoctorMaterialTests
{
    private const int Med = Catalog.MedicineId, Soap = Catalog.SoapId, Health = Catalog.HealthcareId, Doctor = 9;
    private const double MedicinePerCare = 0.10;   // 医療 1 に要る薬（手の数）

    private static Good G(int id) => new()
    {
        Id = id, Name = Catalog.Goods[id].Name, Tier = Catalog.Goods[id].Tier, BaseNeed = 0, RefPrice = 1.0, Elasticity = 0.6, WearRatePerMonth = 0, NonTradeable = Catalog.Goods[id].NonTradeable,
    };

    /// <summary>棚の量だけを変えた 1 か月。戻り＝計画（材料が満ちた時に作る量）・作った量・薬と石鹸の注文・医者の届き。</summary>
    private static (double Plan, double Made, double MedOrder, double SoapOrder, double Fill) Month(double medicineStock, double soapStock)
    {
        var mk = new Market[Catalog.Goods.Length];
        for (int i = 0; i < mk.Length; i++) mk[i] = new Market { Price = 1.0, Stock = 0, TargetStock = 1 };
        mk[Med].Stock = medicineStock; mk[Soap].Stock = soapStock;
        var doctor = new Pop { ClassId = Doctor, ClassName = "医者", IsUrban = true, Size = 100, Savings = new MoneyStock(1e6) };
        var care = new Producer { GoodId = Health, Productivity = 4.0, MarginalCost = 0.3, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 10, Scale = 1, Inputs = [.. Catalog.Goods[Health].Inputs] };
        var r = new Region { Id = 0, Name = "盤", Discovered = Enumerable.Repeat(true, 4096).ToArray(), Goods = [G(Med), G(Soap), G(Health)], Pops = [doctor], Producers = [care], Markets = mk };
        EconomyStep.Run(r, new Coefficients());
        return (care.Output, mk[Health].LastProduced, mk[Med].LastDemand, mk[Soap].LastDemand, care.LastInputFill);
    }

    private static void Near(double want, double got, string what) => Assert.True(Math.Abs(want - got) <= 1e-9 * Math.Max(1, Math.Abs(want)), $"{what}：手の数 {want}・実際 {got}");

    [Fact]
    public void 盤1_石鹸の棚が空でも薬が在れば計画の満額を診る()
    {
        var m = Month(1e6, 0);
        Assert.True(m.Plan > 1, $"前提が崩れた：医者の計画が無い（{m.Plan}）");
        Near(m.Plan, m.Made, "診た量");
        Near(MedicinePerCare * m.Plan, m.MedOrder, "薬の注文");
        Assert.Equal(0.0, m.SoapOrder);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(0.1)]
    [InlineData(0.0)]
    public void 盤2_薬の棚が足りない分だけ診る量が減る(double share)
    {
        var full = Month(1e6, 1e6);
        Assert.True(full.Plan > 1, $"前提が崩れた：医者の計画が無い（{full.Plan}）");
        var m = Month(share * MedicinePerCare * full.Plan, 1e6);   // 同じ計画・薬は要る量の share 倍・石鹸は山ほど在る
        Near(full.Plan, m.Plan, "計画（盤の前提＝棚で変わらない）");
        Near(share, m.Fill, "薬の届き");
        Near(share * full.Plan, m.Made, "診た量");
    }

    [Fact]
    public void 盤3_財の表の医療の材料は薬0_1だけ()
        => Assert.Equal([(Med, MedicinePerCare)], Catalog.Goods[Health].Inputs.Select(i => (i.GoodId, i.QtyPerOutput)));   // 書き手の表（BuiltinGoods）との一致は BreakDetectionTests

    [Fact]
    public void 盤4_開幕の全ての国と州の医者の材料は薬0_1だけ()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent(), null);
        int n = 0;
        foreach (var nation in sim.Nations) foreach (var r in nation.World.Regions) foreach (var p in r.Producers.Where(p => p.GoodId == Health))
        {
            n++;
            Assert.Equal([(Med, MedicinePerCare)], p.Inputs.Select(i => (i.GoodId, i.QtyPerOutput)));
        }
        Assert.True(n >= 100, $"前提が崩れた：医者の作り手が {n} 件しか無い");
    }
}
