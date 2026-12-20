using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2113) c317md 薬の鎖の 1 本目（台帳 A117・案 B・設計 D:/PoB_work/spare_1205/root1220_med.md 版 2 の §3-3）：
/// 医薬品の既定の作り方〈生薬〉の投入は果実だけ。果実の量 q は費用を変えない置き換え＝q×参照(果実)＝0.25×参照(硫酸)＋0.2028×参照(ソーダ灰)＋0.3×参照(果実)。
/// 期待は旧の作り方の量（0.25・0.2028・0.3＝(2113) より前の Catalog.cs の医薬品の行の literal）と参照の値段から試験の側で組む（財の表の q から作らない＝同語反復にしない）。
/// 試験 A は (2113) で 1 回だけ解いた量の番人。後の線で硫酸・ソーダ灰・果実の参照の値段が変わって赤になったら、その線の事前登録で〈q を解き直す〉か
/// 〈量をそのまま置き、右辺を (2113) の時点の参照の値段の literal で固める〉かを決める（measurements/m2113_20261220_prereg_md.txt の追記 2）。
/// ⚠突然変異（measurements/m2113_mut_md.tsv）：μ1 硫酸 0.25 を戻す→A・C 赤／μ2 ソーダ灰 0.2028 を戻す→A・C 赤／μ3 q を 0.3 にする→A 赤。</summary>
/// (2119) c318md：(2113) の形を hj の入った main（174e02808）へ写して回し直した（事前登録 measurements/m2119_20261220_prereg_md.txt・突然変異 measurements/m2119_mut_md.tsv）。
public class MedicineHerbalRecipeTests
{
    // 旧の作り方（〈製薬〉）の量＝費用を変えない置き換えの右辺の literal
    private const double OldSulfuric = 0.25, OldSodaAsh = 0.2028, OldFruit = 0.3;

    [Fact]
    public void A_医薬品の既定の作り方は果実だけで費用を変えない量()
    {
        var g = Catalog.Goods[Catalog.MedicineId];
        Assert.Equal("医薬品", g.Name);
        double rf = Catalog.RefPrices[Catalog.FruitId], rs = Catalog.RefPrices[Catalog.SulfuricAcidId], ra = Catalog.RefPrices[Catalog.SodaAshId];
        Assert.True(double.IsFinite(rf) && rf > 0 && double.IsFinite(rs) && rs > 0 && double.IsFinite(ra) && ra > 0, $"参照の値段が正でない：果実 {rf}・硫酸 {rs}・ソーダ灰 {ra}");
        double rhs = OldSulfuric * rs + OldSodaAsh * ra + OldFruit * rf;
        Assert.True(g.Inputs.Length == 1 && g.Inputs[0].GoodId == Catalog.FruitId,
            $"投入が果実だけでない：[{string.Join(",", g.Inputs.Select(i => $"{Catalog.Goods[i.GoodId].Name} {i.QtyPerOutput:R}"))}]（式の q＝{rhs / rf:R}）");
        Assert.Equal("生薬", g.BaseRecipeName);
        double q = g.Inputs[0].QtyPerOutput;
        double rel = System.Math.Abs(q * rf - rhs) / rhs;
        Assert.True(rel <= 1e-12, $"q×参照(果実)={q * rf:R} と右辺 {rhs:R} の相対差 {rel:R}（式の q＝{rhs / rf:R}・表の q＝{q:R}）");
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
