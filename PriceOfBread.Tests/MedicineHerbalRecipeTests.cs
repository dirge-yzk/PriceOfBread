using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2113) c317md 薬の鎖の 1 本目（台帳 A117・案 B）：医薬品の既定の作り方〈生薬〉の投入は果実だけ。
/// (2132) c322mf（台帳 A119・A120・設計 D:/PoB_work/spare_1205/root1221_medfruit.md 版 2）：果実の量は物の量 0.25（旧の作り方〈製薬〉の果実 0.3 を 0.25 刻みへ寄せた数・新しい根拠の数ではない）。
/// (2113) の〈旧の硫酸 0.25・ソーダ灰 0.2028・果実 0.3 と参照の値段で同じ費用〉の置き換え（q＝1.3741）はやめた＝化学の鉱物・木・工場の手間の値打ちを果実の量へ割り戻さない。
/// 期待は試験の側の literal（量 0.25・FactoryVa 0.06・労働 0.5・高度労働 0.02）と労働・高度労働・果実の参照の値段から組む（財の表の q や Catalog の労働の口から作らない＝同語反復にしない）。
/// ⚠突然変異（measurements/m2132_mut_mf.tsv）：μ1 q を 1.3741 へ戻す→A2 赤／μ2 硫酸 0.25・ソーダ灰 0.2028 を戻す→A2・C 赤／μ3 費用の分を労働へ移す→A2 赤。</summary>
/// (2119) c318md：(2113) の形を hj の入った main（174e02808）へ写して回し直した（事前登録 measurements/m2119_20261220_prereg_md.txt・突然変異 measurements/m2119_mut_md.tsv）。
public class MedicineHerbalRecipeTests
{
    // (2132) 生薬 1 単位あたりの果実の量（物の量・台帳 A120 の 0.25 刻み）と、工場の財の参照の値段の式の literal
    private const double Fruit = 0.25, FactoryVa = 0.06, Labor = 0.5, AdvLabor = 0.02;

    [Fact]
    public void A2_医薬品の既定の作り方は果実0点25だけで値段は作り方の式()
    {
        var g = Catalog.Goods[Catalog.MedicineId];
        Assert.Equal("医薬品", g.Name);
        double rf = Catalog.RefPrices[Catalog.FruitId], rl = Catalog.RefPrices[Catalog.LaborId], rv = Catalog.RefPrices[Catalog.AdvLaborId];
        Assert.True(double.IsFinite(rf) && rf > 0 && double.IsFinite(rl) && rl > 0 && double.IsFinite(rv) && rv > 0, $"参照の値段が正でない：果実 {rf}・労働 {rl}・高度労働 {rv}");
        Assert.True(g.Inputs.Length == 1 && g.Inputs[0].GoodId == Catalog.FruitId,
            $"投入が果実だけでない：[{string.Join(",", g.Inputs.Select(i => $"{Catalog.Goods[i.GoodId].Name} {i.QtyPerOutput:R}"))}]");
        Assert.Equal("生薬", g.BaseRecipeName);
        double q = g.Inputs[0].QtyPerOutput;
        Assert.True(System.Math.Abs(q - Fruit) <= 1e-15, $"生薬の果実の量 {q:R}（{Fruit:R} を期待＝物の量・費用を変えない置き換えの 1.3741 でない）");
        double want = FactoryVa + Labor * rl + AdvLabor * rv + Fruit * rf;
        double rm = Catalog.RefPrices[Catalog.MedicineId];
        Assert.True(double.IsFinite(rm) && rm > 0, $"医薬品の参照の値段 {rm}");
        double rel = System.Math.Abs(rm - want) / want;
        Assert.True(rel <= 1e-12, $"医薬品の参照の値段 {rm:R} と作り方の式 {want:R} の相対差 {rel:R}（費用が別の口へ逃げていないか）");
    }

    /// <summary>盤：1 州の国（スイス・1789 年）。毎日、硫酸とソーダ灰の在庫を 0・その作り手の産出と生産性と規模を 0 に置き（輸入も在庫に入る前に消える）、果実の在庫を置く。
    /// 2 か月の後、医薬品の既定の作り手が実際に作った量（Output×LastInputFill）が正（1 か月目の計画の Output は開幕の 0 を読むので、果実で充足 1 でも作った量は 2 か月目から立つ＝事前登録の追記 1）。対照：硫酸かソーダ灰を投入に持つ作り手（月の歩を通った物）の充足は 0。</summary>
    [Fact]
    public void C_硫酸とソーダ灰の無い1州の国で医薬品の既定の作り手は果実で作る()
    {
        var sim = new Simulation(WorldData.ByName("スイス").ToScenario(1789), new NullAgent());
        var w = sim.World;
        Assert.Single(w.Regions);
        var r = w.Regions[0];
        int[] starved = [Catalog.SulfuricAcidId, Catalog.SodaAshId];
        var med = r.Producers.Single(p => p.GoodId == Catalog.MedicineId && p.RecipeName.Length == 0);
        for (int d = 0; d < 2 * Calendar.DaysPerMonth; d++)
        {
            foreach (var p in r.Producers)
                if (System.Array.IndexOf(starved, p.GoodId) >= 0) { p.Output = 0; p.Productivity = 0; p.Scale = 0; }
            foreach (int g in starved) r.Markets[g].Stock = 0;
            if (r.Markets[Catalog.FruitId].Stock < 1000) r.Markets[Catalog.FruitId].Stock = 1000;
            sim.StepDay();
        }
        int chemRows = 0, chemLive = 0;
        foreach (var p in r.Producers)
            if ((p.Scale != 0 || p.Output != 0) && p.Inputs.Any(i => System.Array.IndexOf(starved, i.GoodId) >= 0))
            {
                chemRows++;
                if (p.LastInputFill > 0) chemLive++;
            }
        Assert.True(chemRows >= 1, $"対照：硫酸かソーダ灰を投入に持つ作り手が {chemRows}（1 以上を期待＝盤が空回りしていない）");
        Assert.True(chemLive == 0, $"対照：硫酸とソーダ灰を 0 にしても充足が正の作り手が {chemLive}／{chemRows}（盤が化学の投入を断てていない）");
        Assert.True(double.IsFinite(med.Output) && double.IsFinite(med.LastInputFill));
        double made = med.Output * med.LastInputFill;
        Assert.True(made > 0, $"医薬品の既定の作り手の実際に作った量 {made:G6}（Output {med.Output:G6}・充足 {med.LastInputFill:G6}・規模 {med.Scale:G6}・能力 {med.Capacity:G6}・望み {med.DesiredOutput:G6}・果実の在庫 {r.Markets[Catalog.FruitId].Stock:G6}）");
        Assert.DoesNotContain(med.Inputs, i => i.GoodId == Catalog.SulfuricAcidId || i.GoodId == Catalog.SodaAshId);
        Assert.Contains(med.Inputs, i => i.GoodId == Catalog.FruitId && i.QtyPerOutput > 0);
    }
}
