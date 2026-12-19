using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

public class InvariantTests
{
    [Fact]
    public void 放置シミュは全ティックで不変条件を保つ()
    {
        var sim = new Simulation(new Scenario { Seed = 5 }, new NullAgent());

        // 例外が飛ばなければ §11.6 は全ティックで保持されている
        var ex = Record.Exception(() => sim.Run(400));

        Assert.Null(ex);
    }

    [Fact]
    public void 自作農シナリオでは基礎貨幣が一定()
    {
        // ★2026-09-29（支払いの一元化 段2-2・作者裁定 Q11）：全ての世界に銀行がある＝与信が預金を作る（総マネー＝預金は与信の分だけ動く）。
        //   保存されるのは基礎貨幣（預金＋国庫−与信）。旧＝銀行の無い世界の総マネーがビット単位で一定（自営＝全取りで net=0）。
        var sim = new Simulation(new Scenario { Seed = 5 }, new NullAgent());
        double before = sim.World.BaseMoney.Value;
        sim.Run(400);
        Assert.True(Math.Abs(sim.World.BaseMoney.Value - before) <= 1e-9 * before, $"基礎貨幣が動いた（{before} → {sim.World.BaseMoney}）");
        Assert.True(Math.Abs(sim.World.TotalPopulation - (1000d + sim.World.PopulationDelta)) < 1e-3, "人口保存の破れ（基準＋出生死亡）");
    }

    [Fact]
    public void 保存則違反は即座に検出される()
    {
        // 不変条件が「壊れたとき確かに発火する」ことの自己検証。
        var sim = new Simulation(new Scenario { Seed = 9 }, new NullAgent());
        var inv = new MoneyConservation(sim.World);

        sim.World.Region.Pops[0].SetSavings(sim.World.Region.Pops[0].Savings.Value + (1.0));   // 人為的に総マネーを変える

        Assert.Throws<InvariantViolationException>(() => inv.Check(sim.World));
    }

    /// <summary>M7（2026-09-11）：pop への配分の唯一定義＝Pop.Distribute（2026-10-01 段4g に World.Distribute から移した・旧 Diplomacy の同文複製を削除・2026-09-28 に Colonial.DistributeToPops もここへ畳んだ＝全POP×頭数は呼び手が集合を名乗る）。
    /// Σ⊿Savings==amount（保存）・受け手不在（総人口0）で amount をそのまま返す・
    /// 額が 0 か NaN なら配らず 0 を返す（否定形ガード・額の大きさの床は無い＝微小な額も配り切る）。(2098) 注を今の式に合わせた（重みの和の境界は 0 より大）。</summary>
    [Fact]
    public void popへの配分は保存し受け手不在は返す()   // ★2026-09-28：分離で凍結した州（Region.Seceded）の腕は経路ごと削除（処理の一元化 段2 束3・作者裁定 g）
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var w = sim.World;
        Region? other = null;
        foreach (var r in w.Regions) if (!ReferenceEquals(r, w.Region) && r.SumPopulation() > 1 && (other is null || r.SumPopulation() > other.SumPopulation())) other = r;
        Assert.NotNull(other);
        double SumSavings() { double s = 0; foreach (var r in w.Regions) foreach (var p in r.Pops) s += p.Savings.Value; return s; }
        double OtherSavings() { double s = 0; foreach (var p in other!.Pops) s += p.Savings.Value; return s; }

        double before = SumSavings();
        Assert.Equal(0.0, Pop.Distribute(new List<Pop>(w.AllPops()), 1000.0));
        Assert.True(Math.Abs(SumSavings() - before - 1000.0) <= 1e-6, $"配分が保存しない（Σ⊿Savings={SumSavings() - before}）");

        double otherBefore = OtherSavings();
        Assert.True(otherBefore > 0, "前提が崩れた：他の州に貯蓄が無い");   // 受け手は国の全州（AllPops）

        double before3 = SumSavings();
        Assert.Equal(0.0, Pop.Distribute(new List<Pop>(w.AllPops()), 1e-13));
        Assert.Equal(0.0, Pop.Distribute(new List<Pop>(w.AllPops()), double.NaN));
        Assert.Equal(before3, SumSavings());   // 微小/NaN は1銭も動かさない

        foreach (var r in w.Regions) foreach (var p in r.Pops) p.Size = 0;
        Assert.Equal(700.0, Pop.Distribute(new List<Pop>(w.AllPops()), 700.0));   // 受け手不在＝配れなかった額をそのまま返す（呼び手が出所へ戻す）
    }

    /// <summary>NaN破綻の番人（2026-09-21）：★本国を全て失い植民地だけが残った国の形を固定する。
    /// 現金が尽きた州では州合計の貯蓄が浮動小数の残差で極小の**負値**になる（実測＝S1 の腕＝当時の旗 PoliticalCapitalStock=1（2026-09-21 ㉖で既定へ焼き込み）・seed6 の1831年、
    /// 本国州を全部失い植民地3州へ縮んだスペインのエルパソ州で rSav=−8.3e-16＝資本家popの−8.9e-16 が残っただけ）。
    /// 旧の州の物価の乗数は (州の1人あたり貯蓄 / 国の1人あたり貯蓄)^0.3 で、Math.Pow(負, 0.3)=NaN が州物価→MarketFlow の価格→専売益→国庫→popの貯蓄 と
    /// 伝播し「非負境界：貯蓄[貴族] が NaN」で落ちていた。
    /// (1668) 州の物価の乗数（RegionalPriceLevelWeight・Min・Max と Region.LocalPriceMultiplier）を名ごと消した＝州の物価は国の物価そのもの。
    /// 現金の厚さが違う州（現金 0 に丸めの負の残差・現金 10 倍）を同じ国に置いても、全ての州の物価が国の物価とビットで同じ（旧の規則なら現金 0 の州は 0.7 倍）。
    /// 有限性の番人（州物価・価格・在庫・貯蓄・国庫）は旧の試験から残す。</summary>
    [Fact]
    public void 現金の厚さが違う州でも州の物価は国の物価と同じ()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(6), new NullAgent());
        var w = sim.World;
        Region? poor = null, rich = null;
        foreach (var r in w.Regions)
            if (!ReferenceEquals(r, w.Region) && r.Pops.Count > 0 && r.SumPopulation() > 1) { if (poor is null) poor = r; else if (rich is null) rich = r; }
        Assert.NotNull(poor);
        Assert.NotNull(rich);

        // 破綻した州＝全popの現金が尽き、1popにだけ丸め残差の負値が残る（実測と同じ桁）・豊かな州＝現金 10 倍
        foreach (var p in poor!.Pops) p.SetSavings(0);
        poor.Pops[0].SetSavings(-8.881784197001252e-16);
        foreach (var p in rich!.Pops) p.SetSavings(p.Savings.Value * 10.0 + 1.0);
        double natSav = 0, natPop = 0;
        foreach (var r in w.Regions) foreach (var p in r.Pops) { natSav += p.Savings.Value; natPop += p.Size; }
        Assert.True(natSav / natPop > 1e-9, "前提：国の1人あたり貯蓄が正（州の間で現金の厚さが違う盤面）");
        double poorSav = 0, richSav = 0;
        foreach (var p in poor.Pops) poorSav += p.Savings.Value;
        foreach (var p in rich.Pops) richSav += p.Savings.Value;
        double poorPc = poorSav / poor.SumPopulation(), richPc = richSav / rich.SumPopulation();
        Assert.True(richPc > 2.0 * (natSav / natPop) && poorPc <= 0, $"前提：現金の厚さが違う（豊かな州 {richPc}・国 {natSav / natPop}・貧しい州 {poorPc}）");

        sim.UpdateWagePremiums();

        // 伝播の番人：この盤面から1日進めても、州物価→価格→国庫→貯蓄のどこにも NaN／∞ が出ない。
        // ⚠植えた残差そのもの（負の貯蓄）は非負境界が正しく咎めるので、ここで見るのは**有限性だけ**
        //   （実機では月末の BackstopNegativeSavings の後に残差が生まれ、次の検査までに NaN へ化けていた）。
        sim.StepDay();
        static bool Bad(double v) => double.IsNaN(v) || double.IsInfinity(v);
        int checkedRegions = 0;
        foreach (var r in w.Regions)
        {
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(w.PriceLevel), System.BitConverter.DoubleToInt64Bits(r.PriceLevel));   // 州の物価＝国の物価（州の乗数なし）
            checkedRegions++;
            Assert.False(Bad(r.PriceLevel), $"州物価が NaN／∞（{r.Name}）");
            foreach (var m in r.Markets) Assert.False(Bad(m.Price) || Bad(m.Stock), $"価格／在庫が NaN／∞（{r.Name}）");
            foreach (var p in r.Pops) Assert.False(Bad(p.Savings.Value) || Bad(p.Size), $"貯蓄／規模が NaN／∞（{r.Name}・{p.ClassName}）");
        }
        Assert.False(Bad(w.Treasury.Value) || Bad(w.PriceLevel), "国庫／物価水準が NaN／∞");
        Assert.True(checkedRegions >= 2, $"調べた州が少ない（{checkedRegions}）");
    }
}
