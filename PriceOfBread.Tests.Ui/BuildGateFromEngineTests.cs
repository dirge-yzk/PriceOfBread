using PriceOfBread.App;
using PriceOfBread.App.ViewModels;
using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>(2310) c360pu 名簿 362：生産の画面の州の行の着工の可否と理由は、本体の 1 本（World.CanBuildFactory＝BuildFactory と同じ条件）から読む。
/// 旧は画面が国庫と満額の初日の労務費を比べ、1 回の建設の比 ρ（不足÷1 棟）を掛けなかった＝不足が 1 棟に満たない州で、画面だけが〈国庫不足〉と出していた。
/// 期待の額は外で組んだ式（工賃＝(1−素材の割合)×建設費÷工期の日数・1 四半期＝90 日・ρ＝不足の棟数÷1 棟）から手で作る。</summary>
public class BuildGateFromEngineTests
{
    private static (World W, int Ri, Region Rg, Producer P, double Pay, double U) Board()
    {
        var w = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789).Nations[0].World;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var rg = w.Regions[ri];
            var p = rg.Producers.FirstOrDefault(q => Catalog.Goods[q.GoodId].Tier != GoodTier.Service && !q.Bankrupt && q.ConstructionLeft <= 0 && FactoryEquipment.Eligible(q)
                                                     && ReferenceEquals(World.FindFactory(rg, q.GoodId), q) && Discovery.Gate(rg, q) > 0);
            if (p is null) continue;
            var spec = Catalog.FactorySpec(p.GoodId);
            double pay = (1.0 - w.Coef.FactoryMaterialFrac.Value) * spec.Cost / (Math.Max(1, spec.Quarters) * 90.0);
            return (w, ri, rg, p, pay, FactoryEquipment.UnitSeats(p, w.Coef, rg.SlotsPlaced));
        }
        throw new Xunit.Sdk.XunitException("前提：着工できる生産者が無い");
    }

    [Fact]
    public void 不足が半棟なら半額で足りる州は画面も可で_半額に満たない州はどちらも不可()
    {
        var (w, ri, _, p, pay, u) = Board();
        Assert.True(pay > 0 && u > 0);
        p.StateTarget = 1; p.BuiltScale = 0.5 * u;   // 目標 1 棟に対し半棟を持つ＝不足 g＝0.5 棟・ρ＝k÷u＝0.5

        w.SetTreasuryRaw(0.75 * pay);   // 満額の初日の労務費より少なく、ρ を掛けた額 0.5×pay より多い
        var (can, why) = GameViewModel.BuildGateOf(w, ri, p.GoodId);
        Assert.True(can, "旧の画面は満額の工賃と比べて〈国庫不足〉と出していた");
        Assert.Null(why);
        Assert.True(w.CanBuildFactory(ri, p.GoodId).Ok);

        w.SetTreasuryRaw(0.25 * pay);   // ρ を掛けた額にも足りない
        (can, why) = GameViewModel.BuildGateOf(w, ri, p.GoodId);
        Assert.False(can);
        Assert.Contains("国庫不足", why);
        Assert.False(w.CanBuildFactory(ri, p.GoodId).Ok);

        w.SetTreasuryRaw(0.75 * pay);   // 画面の可が本当に着工できる＝工賃は ρ を掛けた額で記帳される
        Assert.True(w.BuildFactory(ri, p.GoodId));
        Assert.Equal(0.5 * pay, p.ConstructionPayPerDay, 9);
    }

    [Fact]
    public void 発見の門が閉じた州と建設中の州と産地の無い州と役務は画面の可否が本体と一致し理由の文は画面の表で選ぶ()
    {
        var (w, ri, rg, p, pay, _) = Board();
        w.SetTreasuryRaw(1e9 * pay);
        Assert.True(GameViewModel.BuildGateOf(w, ri, p.GoodId).Can);   // 前提：何も塞がなければ可

        // 産地の無い州（本体の述語が先に弾く）
        int none = Enumerable.Range(0, Catalog.Goods.Length).First(g => Catalog.Goods[g].Tier != GoodTier.Service && World.FindFactory(rg, g) is null);
        var noneGate = GameViewModel.BuildGateOf(w, ri, none);
        Assert.False(noneGate.Can); Assert.Equal("この州に産地なし", noneGate.Reason);
        Assert.Equal(w.CanBuildFactory(ri, none).Ok, noneGate.Can);

        // 役務は建てられない（本体の文のまま）
        int svc = Enumerable.Range(0, Catalog.Goods.Length).First(g => Catalog.Goods[g].Tier == GoodTier.Service && World.FindFactory(rg, g) is not null);
        var svcGate = GameViewModel.BuildGateOf(w, ri, svc);
        Assert.Equal(w.CanBuildFactory(ri, svc).Ok, svcGate.Can); Assert.False(svcGate.Can);
        Assert.Equal(w.CanBuildFactory(ri, svc).Reason, svcGate.Reason);

        // 発見の門が閉じた州
        foreach (var q in rg.Producers.Where(q => q.GoodId == p.GoodId)) { q.SiteRow = 0; q.SiteFound = false; }   // 同じ財の他の個体も閉じる（本体が掴む個体は FindFactory の 1 本）
        Assert.False(Discovery.Gate(rg, World.FindFactory(rg, p.GoodId)!) > 0);
        var closed = GameViewModel.BuildGateOf(w, ri, p.GoodId);
        Assert.False(closed.Can); Assert.Equal("技術不足", closed.Reason);
        Assert.Equal(w.CanBuildFactory(ri, p.GoodId).Ok, closed.Can);
    }

    [Fact]
    public void 建設中の州は可否が不可で残りの年数を画面が足す()
    {
        var (w, ri, _, p, pay, _) = Board();
        w.SetTreasuryRaw(1e9 * pay);
        p.ConstructionLeft = 180;   // 半年（360 日＝1 年）
        var g = GameViewModel.BuildGateOf(w, ri, p.GoodId);
        Assert.False(g.Can);
        Assert.Equal("建設中 あと0.5年", g.Reason);
        Assert.False(w.CanBuildFactory(ri, p.GoodId).Ok);
    }

    [Fact]
    public void 着工できて工事が無い月は建設中と出さず工事中の月だけ建設中と出る()
    {
        var (w, ri, _, p, pay, _) = Board();
        w.SetTreasuryRaw(1e9 * pay);
        int u = w.StateUnitsOf(p), want = u + 1;   // 目標が今の棟数より多い行
        Assert.Equal("着工待ち", GameViewModel.CounterNoteOf(w, ri, p.GoodId, want, u));   // (2328) 着工できる・工事は無い＝〈着工待ち〉（旧は空）。〈建設中〉とは出さない
        Assert.DoesNotContain("建設中", GameViewModel.CounterNoteOf(w, ri, p.GoodId, want, u));
        p.ConstructionLeft = 90;
        Assert.StartsWith("建設中", GameViewModel.CounterNoteOf(w, ri, p.GoodId, want, u));
        p.ConstructionLeft = 0;
        w.SetTreasuryRaw(0);
        Assert.Equal("国庫不足", GameViewModel.CounterNoteOf(w, ri, p.GoodId, want, u));   // 本体の理由に額を持たない
    }

    /// <summary>(2328) 州の行の理由の欄の字（CounterNoteOf）の盤：着工待ち・建設中・国庫不足・技術不足・産地なし・目標＝今（空）・目標＜今（払い下げの字）。
    /// 突然変異：1 つ目の分岐（目標＞棟数）を空へ戻す→着工待ち・建設中・国庫不足・技術不足・産地なしが赤／着工待ちを目標＝今の月にも出す→目標＝今が赤。</summary>
    [Fact]
    public void 理由の欄の字は目標と棟数と着工の可否から1つの関数で決まる()
    {
        var (w, ri, rg, p, pay, _) = Board();
        w.SetTreasuryRaw(1e9 * pay);
        int g = p.GoodId, u = w.StateUnitsOf(p);
        Assert.Equal("着工待ち", GameViewModel.CounterNoteOf(w, ri, g, u + 1, u));
        Assert.Equal("", GameViewModel.CounterNoteOf(w, ri, g, u, u));   // 目標＝今は空（着工できる月でも）
        p.ConstructionLeft = 180;
        Assert.Equal("建設中 あと0.5年", GameViewModel.CounterNoteOf(w, ri, g, u + 1, u));
        p.ConstructionLeft = 0;
        w.SetTreasuryRaw(0);
        Assert.Equal("国庫不足", GameViewModel.CounterNoteOf(w, ri, g, u + 1, u));
        w.SetTreasuryRaw(1e9 * pay);
        int none = Enumerable.Range(0, Catalog.Goods.Length).First(x => Catalog.Goods[x].Tier != GoodTier.Service && World.FindFactory(rg, x) is null);
        Assert.Equal("この州に産地なし", GameViewModel.CounterNoteOf(w, ri, none, 1, 0));
        Assert.Equal("", GameViewModel.CounterNoteOf(w, ri, none, 0, 0));   // 画面の行は産地の無い州では 0・0 を渡す
        // 目標＜今：払い下げの字（本体の CanSellFactory の読み）
        p.BuiltScale = 2.0 * w.Coef.FactoryBuildScale;
        int u2 = w.StateUnitsOf(p);
        string sell = GameViewModel.CounterNoteOf(w, ri, g, 0, Math.Max(1, u2));
        var sale = w.CanSellFactory(ri, g);
        Assert.Equal(sale.Ok ? $"払い下げ 1棟 {PriceOfBread.App.Fmt.Money(sale.Price)}" : sale.Reason.Length > 0 ? sale.Reason : "払い下げ不可", sell);
        Assert.NotEqual("", sell);
        foreach (var q in rg.Producers.Where(q => q.GoodId == g)) { q.SiteRow = 0; q.SiteFound = false; }
        Assert.Equal("技術不足", GameViewModel.CounterNoteOf(w, ri, g, u + 1, u));
    }

    /// <summary>(2328) 画面の州の行 ProdRegionRow.CounterNote を盤面から直に読む（実際の GameViewModel を作り、生産ページを開いて財を選ぶ。画面は起動しない・未確認）。</summary>
    [Fact]
    public void 画面の州の行の理由の欄は着工待ちと建設中と空を出す()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);
        var w = sim.Nations[0].World;
        // 試験の組は InvariantGlobalization（csproj）＝ja-JP の並べ替えが作れない。州の行の字には並びは関係しないので、並べ替えの器だけ Ordinal に差し替える（App の本番は触らない）。
        var cmpField = typeof(GameViewModel).GetField("_jaNameComparer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var cmpBefore = cmpField.GetValue(null);   // 静的な欄は他の試験と共有＝終わりに元の値へ戻す
        cmpField.SetValue(null, StringComparer.OrdinalIgnoreCase);
        GameViewModel vm = null!;
        try
        {
            vm = new GameViewModel(sim, 0);
            int ri = -1; Producer? p = null;
            for (int i = 0; i < w.Regions.Count && p is null; i++)
            {
                var rg0 = w.Regions[i];
                p = rg0.Producers.FirstOrDefault(q => Catalog.Goods[q.GoodId].Tier != GoodTier.Service && !q.Bankrupt && q.ConstructionLeft <= 0 && FactoryEquipment.Eligible(q)
                                                      && ReferenceEquals(World.FindFactory(rg0, q.GoodId), q) && Discovery.Gate(rg0, q) > 0);
                if (p is not null) ri = i;
            }
            Assert.NotNull(p);
            var rg = w.Regions[ri];
            w.SetTreasuryRaw(1e12);
            int u = w.StateUnitsOf(p!);
            // 画面の組み立て（RefreshProduction）は Avalonia の描画の基盤が要る＝州の行を作る BuildProdDetail だけを、同じ入力（本体の集計 ProductionStats）で呼ぶ。
            var T = typeof(GameViewModel); const System.Reflection.BindingFlags NP = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            T.GetMethod("EnsureProdLayout", NP)!.Invoke(vm, []);
            T.GetField("_prodSelGood", NP)!.SetValue(vm, p!.GoodId);
            string Note()
            {
                var st = PriceOfBread.SimCore.Display.ProductionStats.Collect(w);
                var detail = (ProdDetail?)T.GetMethod("BuildProdDetail", NP)!.Invoke(vm, [st.Prod, st.Sold, st.SubsRate]);
                Assert.NotNull(detail);
                Assert.Equal(p.GoodId, detail!.GoodId);
                return detail.Regions.Single(r => r.Name == rg.Name).CounterNote;
            }
            p.StateTarget = u + 1;
            Assert.Equal("着工待ち", Note());
            p.ConstructionLeft = 90;
            Assert.StartsWith("建設中", Note());
            p.ConstructionLeft = 0; p.StateTarget = u;
            Assert.Equal("", Note());
        }
        finally { cmpField.SetValue(null, cmpBefore); if (vm is not null) vm.Shutdown(); }   // (2338) 共有の静的な欄を先に戻す＝Shutdown が投げても、ほかの試験と共有する欄が戻る
    }

    private static string AppDir([System.Runtime.CompilerServices.CallerFilePath] string self = "") => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(self))!, "PriceOfBread.App");

    private static string StripComment(string line) { int i = line.IndexOf("//", StringComparison.Ordinal); return i >= 0 ? line[..i] : line; }

    [Fact]
    public void 画面の中で着工の可否の本体の述語を呼ぶ行は_BuildGateOfの中の1か所だけ()
    {
        string dir = AppDir();
        Assert.True(Directory.Exists(dir), "前提：App のソースの場所が見つからない " + dir);
        var hits = new List<string>();
        foreach (var f in Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories))
        {
            if (f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) || f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)) continue;
            var lines = File.ReadAllLines(f);
            for (int i = 0; i < lines.Length; i++) if (StripComment(lines[i]).Contains("CanBuildFactory(", StringComparison.Ordinal)) hits.Add($"{Path.GetFileName(f)}:{i + 1}");
        }
        Assert.True(hits.Count == 1 && hits[0].StartsWith("GameViewModel.Production.cs:"), "画面が本体の着工の可否を直に呼ぶ行は BuildGateOf の 1 か所だけ：" + string.Join(", ", hits));
    }
}
