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

    /// <summary>D5（(2013) c290wk・00一覧 0 の 147）：眠った作り手が起きる道。倒産でなく、発見済み（Discovery.Gate＞0）で採算が正（作りたい量 DesiredOutput＞0）、
    /// 産出 0・投入の充足 0 の作り手 Q を 1 つ残し（採算は盤面で Q の財の値段を 100 倍にして正にする）、Q の投入の財（G）を使う他の作り手と作る作り手は州の中で全て倒産にする。再点火の注文の割合はこの国の係数だけ 0
    /// （Q の注文が G の需要に入らない＝G の需要が 0 の月を作る）。G の在庫 1000。1 か月目：G の需要 0・在庫が正 → 配り率が正 → Q の投入の充足が正（値の 1 は D1 が見る）。
    /// 2 か月目：Q の産出の目標＝能力×充足×採算＞0 → 産出が正。期待は規則の式から手で決める（エンジンの作業配列を読まない）。
    /// 需要 0 の枝を 0 へ戻す突然変異（M1）では 1 か月目の充足が 0 のまま → 2 か月目の産出も 0 で赤。</summary>
    [Fact]
    public void D5_DormantProducer_ZeroDemandPositiveStock_WakesInTwoMonths()
    {
        int tried = 0;
        for (int k = 0; k < 40; k++)
        {
            var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
            var w = sim.Nations[1].World;
            w.Coef.ReignitionDemandFrac = new(0.0);   // 盤面の係数（この国だけ）＝止まった作り手の再開の注文を立てない
            Region? r = null; Producer? q = null; int[] g = [];
            int seen = 0;
            foreach (var rr in w.Regions)
            {
                foreach (var c in rr.Producers)
                {
                    if (c.Inputs.Count == 0 || c.Bankrupt || Discovery.Gate(rr, c) <= 0) continue;
                    if (!c.Inputs.All(i => PlainInput(i.GoodId, w.Coef))) continue;
                    if (seen++ < k) continue;
                    r = rr; q = c; g = c.Inputs.Select(i => i.GoodId).Distinct().ToArray();
                    break;
                }
                if (q is not null) break;
            }
            if (q is null || r is null) break;
            tried++;
            foreach (var s in r.Producers)
            {
                if (ReferenceEquals(s, q)) continue;
                if (!g.Contains(s.GoodId) && !s.Inputs.Any(i => g.Contains(i.GoodId))) continue;
                s.Bankrupt = true; s.Output = 0; s.DesiredOutput = 0; s.LastInputFill = 0;
            }
            q.Output = 0; q.LastInputFill = 0;
            foreach (int gi in g) r.Markets[gi].Stock = 1000.0;
            r.Markets[q.GoodId].Price *= 100.0;   // 盤面：Q の財の値段を 100 倍（採算が正＝値段＞限界費用）
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);   // 1 か月目
            bool zd = g.All(gi => r.Markets[gi].LastDemand <= 1e-12 && r.Markets[gi].Stock > 1e-12);
            if (!(zd && q.Output == 0 && q.DesiredOutput > 0 && !q.Bankrupt)) continue;   // 前提（需要 0・在庫が正・産出 0・採算が正）が立つ作り手を選ぶ
            _out.WriteLine($"{r.Name} {Catalog.Goods[q.GoodId].Name}（候補 {k}）: 1 か月目 充足 {q.LastInputFill:G4} 作りたい量 {q.DesiredOutput:G4}");
            Assert.True(q.LastInputFill > 0, $"需要 0・届く量が正の投入で充足が 0（{q.LastInputFill}）");   // 値の 1 は D1 が見る。D5 は起きる道だけ（次の形〈在庫に比例〉でも通る）
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);   // 2 か月目
            _out.WriteLine($"  2 か月目 産出 {q.Output:G4}");
            Assert.True(q.Output > 0, $"眠った作り手が起きない（産出 {q.Output}）");
            return;
        }
        Assert.Fail($"前提が崩れた：需要 0・在庫が正・採算が正の眠った作り手が見つからない（試した候補 {tried}）");
    }

    /// <summary>D6（(2017) c291wk2・00一覧 2 の 82′・記録して返した線の恒等の試験）：起きる主な道＝〈採算が 0 から正へ変わる月に、需要 0 の月に書いた投入の充足が残る〉の時点の並び。
    /// 盤面は D5 と同じ選び方（Q の投入の財 G を使う他の作り手と作る作り手は州の中で倒産・再点火の注文の割合はこの国だけ 0・G の在庫 1000）に、
    /// 1 か月目は Q の財の値段を元の 1e-6 倍（採算 0＝作りたい量 0）、2 か月目の前に元の 100 倍（採算が正）を置く。
    /// 1 か月目：G の需要 0・在庫が正 → 配り率が正 → Q は産出 0・作りたい量 0 のまま投入の充足が正（眠らずに能力の式を通った作り手だけを選ぶ）。
    /// 2 か月目：Q の産出の目標＝能力×（1 か月目の）充足×採算＞0 → 産出が正。期待は規則の式から手で決める（エンジンの作業配列を読まない）。
    /// 需要 0 の枝を 0 へ戻す突然変異（M1）では 1 か月目の充足が 0 で赤・起きる道を塞ぐ突然変異（M2）では 2 か月目の産出が 0 で赤。</summary>
    [Fact]
    public void D6_ProfitTurnsPositive_AfterZeroDemandMonth_Wakes()
    {
        int tried = 0;
        for (int k = 0; k < 60; k++)
        {
            var sim = new MultiNationSim([NationConfig.Britain(), WorldData.ByName("スペイン")], seed: 83) { DiplomacyFrozen = true };
            var w = sim.Nations[1].World;
            w.Coef.ReignitionDemandFrac = new(0.0);   // 盤面の係数（この国だけ）＝止まった作り手の再開の注文を立てない
            Region? r = null; Producer? q = null; int[] g = [];
            int seen = 0;
            foreach (var rr in w.Regions)
            {
                foreach (var c in rr.Producers)
                {
                    if (c.Inputs.Count == 0 || c.Bankrupt || Discovery.Gate(rr, c) <= 0) continue;
                    if (!c.Inputs.All(i => PlainInput(i.GoodId, w.Coef))) continue;
                    if (seen++ < k) continue;
                    r = rr; q = c; g = c.Inputs.Select(i => i.GoodId).Distinct().ToArray();
                    break;
                }
                if (q is not null) break;
            }
            if (q is null || r is null) break;
            tried++;
            foreach (var s in r.Producers)
            {
                if (ReferenceEquals(s, q)) continue;
                if (!g.Contains(s.GoodId) && !s.Inputs.Any(i => g.Contains(i.GoodId))) continue;
                s.Bankrupt = true; s.Output = 0; s.DesiredOutput = 0; s.LastInputFill = 0;
            }
            q.Output = 0; q.LastInputFill = 0;
            foreach (int gi in g) r.Markets[gi].Stock = 1000.0;
            double p0 = r.Markets[q.GoodId].Price;
            r.Markets[q.GoodId].Price = p0 * 1e-6;   // 盤面：1 か月目は採算 0（値段≦限界費用）
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);   // 1 か月目
            bool zd = g.All(gi => r.Markets[gi].LastDemand <= 1e-12 && r.Markets[gi].Stock > 1e-12);
            if (!(zd && q.Output == 0 && q.DesiredOutput == 0 && q.HeadsLastMonth > 0 && !q.Bankrupt)) continue;   // 前提（需要 0・在庫が正・産出 0・採算 0・眠らずに能力の式を通った）が立つ作り手を選ぶ
            _out.WriteLine($"{r.Name} {Catalog.Goods[q.GoodId].Name}（候補 {k}）: 1 か月目 充足 {q.LastInputFill:G4} 作りたい量 {q.DesiredOutput:G4}");
            Assert.True(q.LastInputFill > 0, $"需要 0・届く量が正の投入で充足が 0（{q.LastInputFill}）");
            r.Markets[q.GoodId].Price = p0 * 100.0;   // 盤面：2 か月目の前に採算を正へ
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);   // 2 か月目
            _out.WriteLine($"  2 か月目 作りたい量 {q.DesiredOutput:G4} 産出 {q.Output:G4}");
            if (!(q.DesiredOutput > 0)) continue;   // 前提（2 か月目の採算が正）
            Assert.True(q.Output > 0, $"採算が正へ変わった月に眠った作り手が起きない（産出 {q.Output}）");
            return;
        }
        Assert.Fail($"前提が崩れた：需要 0・在庫が正・採算 0 から正へ変わる眠った作り手が見つからない（試した候補 {tried}）");
    }
}
