using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>昔の診療の材料は薬だけ、発見〈細菌学〉の後の〈消毒の診療〉は薬と石鹸（設計 D:/PoB_work/spare_1205/root1228_medprice.md §5・root1229_doctoreffect.md §6〈AI の推奨・確認待ち〉）。
/// 前は医療 1 に石鹸 0.05 も要り、石鹸の棚が空の州では薬が在っても診療が全部止まっていた（1790 年の医者の作った量は診られる量の 0.49）。
/// 盤は試験の中で置く：1 州・値段 1・医者 1 人の層と薬と石鹸の棚だけ。作り手の材料は、昔の診療＝財の表の行、消毒の診療＝表 CareRecipes の行から写す（本番の作り手と同じ）。期待は手の算術で書く。
/// 突然変異：表へ石鹸 0.05 を戻す→1・3・4 が赤／薬の行を消す→4 つとも赤／表の片方だけ戻す→BreakDetectionTests も赤／作る量が材料の届きの一番小さい比を読まない→2・5 が赤／消毒の診療の石鹸を消す→4・5 が赤。</summary>
public class DoctorMaterialTests
{
    private const int Med = Catalog.MedicineId, Soap = Catalog.SoapId, Health = Catalog.HealthcareId, Doctor = 9;
    private const double MedicinePerCare = 0.10, SoapPerCleanCare = 0.05;   // 医療 1 に要る薬・消毒の診療 1 に要る石鹸（手の数）
    private const string Clean = "消毒の診療";
    private static readonly int Germ = Catalog.DiscoveryRowNamed("細菌学");

    private static Good G(int id) => new()
    {
        Id = id, Name = Catalog.Goods[id].Name, Tier = Catalog.Goods[id].Tier, BaseNeed = 0, RefPrice = 1.0, Elasticity = 0.6, WearRatePerMonth = 0, NonTradeable = Catalog.Goods[id].NonTradeable,
    };

    /// <summary>棚の量だけを変えた 1 か月。戻り＝計画（材料が満ちた時に作る量）・作った量・薬と石鹸の注文・医者の届き。</summary>
    private static (double Plan, double Made, double MedOrder, double SoapOrder, double Fill) Month(double medicineStock, double soapStock, bool germ = false)
    {
        var mk = new Market[Catalog.Goods.Length];
        for (int i = 0; i < mk.Length; i++) mk[i] = new Market { Price = 1.0, Stock = 0, TargetStock = 1 };
        mk[Med].Stock = medicineStock; mk[Soap].Stock = soapStock;
        var doctor = new Pop { ClassId = Doctor, ClassName = "医者", IsUrban = true, Size = 100, Savings = new MoneyStock(1e6) };
        var care = new Producer { GoodId = Health, Productivity = 4.0, MarginalCost = 0.3, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 10, Scale = 1, RecipeName = germ ? Clean : "",
            Inputs = [.. germ ? Catalog.CareRecipes.Single(x => x.Recipe == Clean).Materials : Catalog.Goods[Health].Inputs] };
        var known = Enumerable.Repeat(true, 4096).ToArray(); known[Germ] = germ;   // 細菌学だけを知るか知らないか＝知ると昔の診療は退く
        var r = new Region { Id = 0, Name = "盤", Discovered = known, Goods = [G(Med), G(Soap), G(Health)], Pops = [doctor], Producers = [care], Markets = mk };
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

    /// <summary>細菌学を知る州の消毒の診療：石鹸の棚が空なら、薬が在っても作った診療は 0。棚が足りない方の割合だけ作る。</summary>
    [Theory]
    [InlineData(1.0, 0.0, 0.0)]
    [InlineData(1.0, 0.4, 0.4)]
    [InlineData(0.3, 1.0, 0.3)]
    [InlineData(1.0, 1.0, 1.0)]
    public void 盤5_消毒の診療は薬と石鹸の足りない方の分だけ診る(double medicine, double soap, double want)
    {
        var full = Month(1e6, 1e6, germ: true);
        Assert.True(full.Plan > 1, $"前提が崩れた：消毒の診療の計画が無い（{full.Plan}）");
        var m = Month(medicine * MedicinePerCare * full.Plan, soap * SoapPerCleanCare * full.Plan, germ: true);
        Near(full.Plan, m.Plan, "計画（盤の前提＝棚で変わらない）");
        Near(want * full.Plan, m.Made, "診た量");
        Near(MedicinePerCare * full.Plan, m.MedOrder, "薬の注文"); Near(SoapPerCleanCare * full.Plan, m.SoapOrder, "石鹸の注文");
    }

    [Fact]
    public void 盤4_開幕の全ての国と州の診療の材料は_昔は薬だけ_消毒は薬と石鹸()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new NullAgent(), null);
        int n = 0;
        foreach (var nation in sim.Nations) foreach (var r in nation.World.Regions) foreach (var p in r.Producers.Where(p => p.GoodId == Health))
        {
            n++;
            Assert.Contains(p.RecipeName, new[] { "", Clean });
            Assert.Equal(p.RecipeName == Clean ? [(Med, MedicinePerCare), (Soap, SoapPerCleanCare)] : [(Med, MedicinePerCare)], p.Inputs.Select(i => (i.GoodId, i.QtyPerOutput)).ToArray());
        }
        Assert.True(n >= 100, $"前提が崩れた：医者の作り手が {n} 件しか無い");
    }
}
