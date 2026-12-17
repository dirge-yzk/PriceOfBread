using PriceOfBread.SimCore;
using Xunit;
using Xunit.Abstractions;

namespace PriceOfBread.Tests;

/// <summary>(2007) c289dz 案 B：需要 0 の月の配り率を極限の向きへ（事前登録 measurements/m2007_20261218_prereg_dz.txt の D1〜D3）。
/// 規則：配り率＝min(1, 届く量÷需要)。需要が 0（1e-12 以下）の月は、需要を 0 へ近づけた極限＝届く量が正なら 1・0 なら 0。払いは需要 0 なので 0（無から有なし）。
/// 盤面は試験の中で置く：英とスペイン（種 83）のスペインの州から、投入が全て〈家計が買わない・軍需と建設の束の外・労働の外〉の財の作り手を 1 つ選び、
/// その投入の財（G）を使う作り手と作る作り手を州の中で全て倒産（産出 0・作りたい量 0・投入の充足 0）にして、G の需要と産出を 0 にする。
/// D1＝G の在庫が正なら、月の後の G の配り率（Market.LastRation）が 1・選んだ作り手の投入の充足が 1。D2＝G の在庫が 0 なら、どちらも 0。
/// D3＝D1 の月に G の売れた量（Market.LastSold）が 0（払いも渡しも無い）。期待は規則の式から手で決める（エンジンの作業配列を読まない）。</summary>
public class ZeroDemandRationTests
{
    private readonly ITestOutputHelper _out;
    public ZeroDemandRationTests(ITestOutputHelper o) { _out = o; }

    private sealed record Board(World W, Region R, Producer Q, int[] G);

    private static bool PlainInput(int g, Coefficients c)
    {
        if (g < 0 || g >= Catalog.Goods.Length) return false;
        var good = Catalog.Goods[g];
        if (good.BaseNeed > 0 || good.Tier == GoodTier.Service || good.Tier == GoodTier.Staple) return false;
        if (g == Catalog.LaborId || g == c.MachineGoodId || g == c.CementGoodId || Array.IndexOf(c.MilitaryGoods, g) >= 0) return false;
        if (g == Catalog.AdminId || g == Catalog.InfrastructureId || g == Catalog.CrudeOilId) return false;
        return true;
    }

    private static Board Make(double stock)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[1].World;
        foreach (var r in w.Regions)
            foreach (var q in r.Producers)
            {
                if (q.Inputs.Count == 0 || Discovery.Gate(r, q) <= 0) continue;
                if (!q.Inputs.All(i => PlainInput(i.GoodId, w.Coef))) continue;
                int[] g = q.Inputs.Select(i => i.GoodId).Distinct().ToArray();
                foreach (var s in r.Producers)
                {
                    if (!g.Contains(s.GoodId) && !s.Inputs.Any(i => g.Contains(i.GoodId))) continue;
                    s.Bankrupt = true; s.Output = 0; s.DesiredOutput = 0; s.LastInputFill = 0;
                }
                foreach (int gi in g) r.Markets[gi].Stock = stock;
                return new Board(w, r, q, g);
            }
        throw new InvalidOperationException("前提が崩れた：投入が全て素の財の作り手が無い");
    }

    private void Run(Board b)
    {
        EconomyStep.Run(b.R, b.W.Coef, 1.0, b.W.Bank, b.W);
        foreach (int gi in b.G)
        {
            var m = b.R.Markets[gi];
            _out.WriteLine($"{b.R.Name} {Catalog.Goods[b.Q.GoodId].Name} 投入 {Catalog.Goods[gi].Name}: 需要 {m.LastDemand:G4} 在庫 {m.Stock:G4} 売れた {m.LastSold:G4} 配り率 {m.LastRation.Value:G4}");
            Assert.True(m.LastDemand <= 1e-12, $"前提が崩れた：{Catalog.Goods[gi].Name} の需要が 0 でない（{m.LastDemand}）");
        }
    }

    [Fact]
    public void D1_ZeroDemandPositiveSupply_RationOne()
    {
        var b = Make(1000.0);
        Run(b);
        foreach (int gi in b.G)
        {
            Assert.True(b.R.Markets[gi].Stock > 1e-12, "前提が崩れた：在庫が正でない");
            Assert.Equal(1.0, b.R.Markets[gi].LastRation.Value);   // 極限 min(1, 届く量÷需要)→1（需要→0・届く量＞0）
        }
        Assert.Equal(1.0, b.Q.LastInputFill);   // 最も不足する投入の配り率＝1
        Assert.True(b.G.Length >= 1);
    }

    [Fact]
    public void D2_ZeroDemandZeroSupply_RationZero()
    {
        var b = Make(0.0);
        Run(b);
        foreach (int gi in b.G)
        {
            Assert.Equal(0.0, b.R.Markets[gi].Stock);   // 前提：届く量 0（作り手は倒産・在庫 0）
            Assert.Equal(0.0, b.R.Markets[gi].LastRation.Value);   // 届く量 0 なら 0（無から有なし）
        }
        Assert.Equal(0.0, b.Q.LastInputFill);
    }

    [Fact]
    public void D3_ZeroDemandMonth_NothingSoldNothingPaid()
    {
        var b = Make(1000.0);
        Run(b);
        foreach (int gi in b.G)
        {
            Assert.Equal(0.0, b.R.Markets[gi].LastSold);   // 需要 0 の月は渡しも払いも 0
            Assert.True(b.R.Markets[gi].Stock <= 1000.0 + 1e-9, "無から有：在庫が増えた");   // 作り手は倒産＝増える道は無い
        }
        Assert.Equal(0.0, b.Q.Output);
    }

    /// <summary>D4（突然変異 M4〈教育の枝だけ旧へ〉が D1〜D3 で緑のままだった穴を埋める）：役務の優先配分の枝（教育）でも、需要 0 の月の配り率は届く量が正なら 1。
    /// 盤面：スペインの州の教育の値段を 1e20 に置き（家計の買える量＝予算÷値段が 1e-12 の下）、義務教育の財源率を 0（国庫の買いなし）・教育の在庫 1000。</summary>
    [Fact]
    public void D4_EducationBranch_ZeroDemandPositiveSupply_RationOne()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
        var w = sim.Nations[1].World;
        var r = w.Region;
        int e = Catalog.EducationId;
        r.CompulsoryEduFunding = 0;
        r.Markets[e].Price = 1e20;
        r.Markets[e].Stock = 1000.0;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        var m = r.Markets[e];
        _out.WriteLine($"{r.Name} 教育: 需要 {m.LastDemand:G4} 在庫 {m.Stock:G4} 売れた {m.LastSold:G4} 配り率 {m.LastRation.Value:G4}");
        Assert.True(m.LastDemand <= 1e-12, $"前提が崩れた：教育の需要が 0 でない（{m.LastDemand}）");
        Assert.True(m.Stock > 1e-12, "前提が崩れた：教育の在庫が正でない");
        Assert.Equal(1.0, m.LastRation.Value);
        Assert.True(m.LastSold <= 1e-12, "需要 0 の月に渡しが立った");
    }
}
