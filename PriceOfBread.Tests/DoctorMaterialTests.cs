using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>昔の診療の材料は薬だけ、発見〈細菌学〉の後の〈消毒の診療〉は薬と石鹸（設計 D:/PoB_work/spare_1205/root1228_medprice.md §5・root1229_doctoreffect.md §6〈AI の推奨・確認待ち〉）。
/// 前は医療 1 に石鹸 0.05 も要り、石鹸の棚が空の州では薬が在っても診療が全部止まっていた（1790 年の医者の作った量は診られる量の 0.49）。
/// 盤は試験の中で置く：1 州・値段 1・医者 1 人の層と薬と石鹸の棚だけ。作り手の材料は、昔の診療＝財の表の行、消毒の診療＝表 CareRecipes の行から写す（本番の作り手と同じ）。期待は手の算術で書く。
/// 突然変異：表へ石鹸 0.05 を戻す→1・3・4 が赤／薬の行を消す→4 つとも赤／表の片方だけ戻す→BreakDetectionTests も赤／作る量が材料の届きの一番小さい比を読まない→2・5 が赤／消毒の診療の石鹸を消す→4・5・6・7 が赤／計画が前の月の届きを読まない→6 が赤。</summary>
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

    /// <summary>何か月も続けて回す 1 州の盤：昔の診療と消毒の診療を本番と同じに並べる（消毒の始まりは規模 0・産出 0）。毎月、医療・薬・石鹸の値段を 1・医療の棚を空に戻す＝採算と在庫の調整を月の間で動かさない。</summary>
    private sealed class Months
    {
        public readonly Producer Old = Row("", Catalog.Goods[Health].Inputs, 1), New = Row(Clean, Catalog.CareRecipes.Single(x => x.Recipe == Clean).Materials, 0);
        private readonly Region _r; private readonly bool[] _known = Enumerable.Repeat(true, 4096).ToArray(); private readonly Coefficients _c = new();
        private static Producer Row(string name, System.Collections.Generic.IEnumerable<Input> inputs, double scale) => new()
        { GoodId = Health, Productivity = 4.0, MarginalCost = 0.3, LaborPopIndex = 0, OwnerPopIndex = 0, RentShare = default, Output = 0, Scale = scale, RecipeName = name, Inputs = [.. inputs] };

        public Months()
        {
            var mk = new Market[Catalog.Goods.Length];
            for (int i = 0; i < mk.Length; i++) mk[i] = new Market { Price = 1.0, Stock = 0, TargetStock = 1 };
            var doctor = new Pop { ClassId = Doctor, ClassName = "医者", IsUrban = true, Size = 100, Savings = new MoneyStock(1e9) };
            _r = new Region { Id = 0, Name = "盤", Discovered = _known, Goods = [G(Med), G(Soap), G(Health)], Pops = [doctor], Producers = [Old, New], Markets = mk };
        }

        /// <summary>1 か月。薬は山ほど、石鹸の棚は soap。戻り＝その月に作った消毒の診療。</summary>
        public double Step(bool germ, double soap)
        {
            _known[Germ] = germ; var mk = _r.Markets;
            foreach (int g in new[] { Med, Soap, Health }) mk[g].Price = 1.0;
            mk[Med].Stock = 1e9; mk[Soap].Stock = soap; mk[Health].Stock = 0;
            EconomyStep.Run(_r, _c);
            return New.MadeOutput;
        }

        /// <summary>細菌学を知り、石鹸が山ほど在る月を 200 回＝計画が落ち着いた盤と、その満額の量。</summary>
        public static (Months B, double Full) Settled()
        {
            var b = new Months(); for (int m = 0; m < 200; m++) b.Step(true, 1e9);
            Assert.True(b.New.Output > 1, $"前提が崩れた：消毒の診療の計画が無い（{b.New.Output}）"); Near(b.New.Output, b.New.MadeOutput, "満額の月の診た量");
            return (b, b.New.Output);
        }
    }

    /// <summary>石鹸が、要る量の 7 割しか届かない月が続く盤。計画は前の月の届きへ月 15% ずつ寄り、作る量はその月の届きをもう 1 度掛ける（台帳 A116 の〈作り手の見込み〉の例外）。
    /// 満額を 1 とした計画＝1 → 1−.15×(1−.7)＝.955 → .955−.15×(.955−.7)＝.91675、作る量はその .7 倍。長く続くと .7×.7＝.49。石鹸が戻った月は、計画（.7）の満額を作る。</summary>
    [Fact]
    public void 盤6_石鹸の届き7割が続くと診療は7割から4割9分へ落ちる()
    {
        var (b, full) = Months.Settled(); double plan = 1.0;
        foreach (double want in new[] { 0.7, 0.6685, 0.641725 })
        {
            Near(want * full, b.Step(true, 0.7 * SoapPerCleanCare * plan * full), "診た量"); Near(plan * full, b.New.Output, "計画"); Near(0.7, b.New.LastInputFill, "石鹸の届き");
            plan += 0.15 * (0.7 - plan);
        }
        for (int m = 0; m < 200; m++) b.Step(true, 0.7 * SoapPerCleanCare * (b.New.Output + 0.15 * (0.7 * full - b.New.Output)));
        Near(0.49 * full, b.New.MadeOutput, "長く続いた後の診た量");
        Near(0.7 * full, b.Step(true, 1e9), "石鹸が戻った月");
    }

    /// <summary>石鹸の無い州で細菌学を知った盤：昔の診療は退き、石鹸が無い間は診療が 0。石鹸が届いた月もまだ 0（計画が前の月の届き 0 を読む）、次の月から満額へ月 15% ずつ寄る（1−.85^n）。届きの控え 0 のまま固まらない。</summary>
    [Fact]
    public void 盤7_石鹸の無い州でも後で石鹸が届けば消毒の診療が立ち上がる()
    {
        double full = Months.Settled().Full; var b = new Months();
        for (int m = 0; m < 4; m++) { Assert.Equal(0.0, b.Step(false, 0)); Assert.True(b.Old.MadeOutput > 1, "前提：知る前は昔の診療を作る"); }
        for (int m = 0; m < 6; m++) { Assert.Equal(0.0, b.Step(true, 0)); Assert.Equal(0.0, b.Old.MadeOutput); }
        Assert.Equal(0.0, b.New.LastInputFill);
        Assert.Equal(0.0, b.Step(true, 1e9));
        foreach (double want in new[] { 0.15, 0.2775, 0.385875 }) Near(want * full, b.Step(true, 1e9), "立ち上がりの診た量");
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
