using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1743) c221xp：外圧 World.ExternalPressure を消した線（作者 12-09「威信など過去に廃止した値がソースコードに残っていれば、全部消してください」・台帳 A019・A024）の門。
/// 事前登録 measurements/m1743_20261209_prereg_xp.txt。旧の木では NationConfig の 0.3 が単国の盤面に入り、T1（×1.15）と T2（押し 0.09）が赤になる。
/// 名の番人は RetiredNameRosterTests の DeletedXp1743。</summary>
[Collection("Instruments")]
public class ExternalPressureRemovalTests
{
    private const ulong Seed = 1789UL;

    /// <summary>T1：改革派の力に外からの倍が無い＝MeasureMobilization の改革派の力が Σ（兵を除く POP の規模×意識×(1−闘争度)）×hope と全ビットで一致。
    /// 組合の動員は 0（UnionMobilization＝0）・hope＝1÷2（政変 2 回）。突然変異 μ1（×(1＋0.5×0.3) を戻す）→赤。</summary>
    [Fact]
    public void T1_改革派の力は規模と意識と闘争度とhopeだけで決まる()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(Seed), new NullAgent());
        var w = sim.World;
        w.Coef.UnionMobilization = 0;
        w.RecentRegimeChanges = 2;
        int k = 0;   // 開幕の盤面は意識 0＝試験の中で意識と闘争度を置く（兵を除く POP ごとに別の値）
        foreach (var p in w.AllPops()) { if (p.IsSoldier) continue; p.Consciousness = 0.2 + 0.15 * (k % 5); p.Militancy = 0.1 * (k % 4); k++; }
        double sum = 0; int n = 0;
        foreach (var p in w.AllPops())
        {
            if (p.IsSoldier) continue;
            sum += p.Size * p.Consciousness * (1 - p.Militancy);
            n++;
        }
        Assert.True(n >= 2 && sum > 0, $"対照：兵でない POP の改革の和が無い（{n} 本・{sum}）");
        Politics.MeasureMobilization(w, w.Coef);
        double expected = sum * (1.0 / 2.0);
        Assert.Equal(BitConverter.DoubleToInt64Bits(expected), BitConverter.DoubleToInt64Bits(w.ReformistPower));
    }

    /// <summary>T2：敗戦・失地・戦勝の衝撃が全て 0 なら国民主義の押しは 0。土地の地代が 0 の兵でも閉じた層でもない POP は、
    /// 思想の素の重みが r[0]＝r[4]＝0.5（地代 0＝rentier 0）＝押しが 0 なら割合が全ビットで等しい。陽性の対照：敗戦の衝撃 0.5 なら r[4] が r[0] を上回る。
    /// 突然変異 μ2（国民主義の押しに定数 0.09 を戻す）→赤。</summary>
    [Fact]
    public void T2_出来事が無ければ国民主義の押しは0_敗戦の衝撃なら正()
    {
        World Board(double defeat)
        {
            var sim = new Simulation(NationConfig.France().ToScenario(Seed), new NullAgent());
            var w = sim.World;
            w.DefeatShock = defeat; w.LostRegionsCumulative = 0; w.VictoryShock = 0; w.ManifestoCredit = 0;
            foreach (var p in w.AllPops()) if (!p.IsSoldier && !p.Closed) p.LandRentPerMonth = new MoneyPerMonth(0);
            Ideologies.UpdateShares(w);
            return w;
        }
        var w0 = Board(0.0);
        int seen = 0;
        foreach (var p in w0.AllPops())
        {
            if (p.IsSoldier || p.Closed) continue;
            seen++;
            var s = p.IdeologyShares;
            Assert.True(s[0] > 0, $"前提：r[0] の割合が正（{s[0]}）");
            Assert.Equal(BitConverter.DoubleToInt64Bits(s[0]), BitConverter.DoubleToInt64Bits(s[4]));
        }
        Assert.True(seen >= 1, $"対照：調べた POP が無い（{seen}）");
        var w1 = Board(0.5);
        int pos = 0;
        foreach (var p in w1.AllPops())
        {
            if (p.IsSoldier || p.Closed) continue;
            if (p.IdeologyShares[4] > p.IdeologyShares[0]) pos++;
        }
        Assert.True(pos == seen, $"陽性の対照：敗戦の衝撃で国民主義が押されない POP がある（{pos}/{seen}）");
    }

    /// <summary>T3：計器 center_s の改革の量（mRefOutIndex）は、同じ盤面のエンジンの改革派の力と一致する（計器だけに倍が残っていない）。
    /// 予算の法が勅令（票の道 0）の国・全ての POP の中核の民族の割合 1・組合の動員 0 の盤面で、計器の行と、直後に MeasureMobilization を呼んだ値を
    /// 相対 1e-8（計器の書式 G10）で比べる。突然変異 μ3（計器だけに ×(1＋0.5×0.3) を戻す）→赤。</summary>
    [Fact]
    public void T3_計器centerの改革の量はエンジンの改革派の力と同じ()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_xp_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.Configure(dir, "*");
            Instruments.SelectTables("center_s");
            var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], Seed, _ => new UtilityAgent(), null);
            foreach (var nn in sim.Nations) nn.World.Coef.UnionMobilization = 0;
            sim.DiplomacyFrozen = true;
            try
            {
                Instruments.Phase(sim, Seed, "open");
                sim.StartWarmup();
                Instruments.Phase(sim, Seed, "warm");
                sim.StepQuarter();
                foreach (var nn in sim.Nations) foreach (var p in nn.World.AllPops()) p.CoreEthnicShare = new Share(1.0);
                Instruments.Quarter(sim, Seed, 0);
            }
            finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"center_s{Seed}.tsv"));
            var head = lines[0].Split('\t');
            int iN = Array.IndexOf(head, "nation"), iR = Array.IndexOf(head, "mRefOutIndex");
            Assert.True(iN >= 0 && iR >= 0, "列が無い");
            int checkedRows = 0;
            foreach (var nn in sim.Nations)
            {
                var w = nn.World;
                if (PowerCenter.KFromPolity(w.Polity) != BudgetLaw.Decree) continue;
                var row = lines.Skip(1).Select(l => l.Split('\t')).Single(f => f[iN] == Instruments.NameOf(w));
                double ins = double.Parse(row[iR], System.Globalization.CultureInfo.InvariantCulture);
                Politics.MeasureMobilization(w, w.Coef);
                double eng = w.ReformistPower;
                Assert.True(eng > 0 && ins > 0, $"対照：改革の量が正（{Instruments.NameOf(w)} 計器 {ins}・エンジン {eng}）");
                Assert.True(Math.Abs(ins - eng) <= 1e-8 * eng, $"{Instruments.NameOf(w)}：計器 {ins} ≠ エンジン {eng}");
                checkedRows++;
            }
            Assert.True(checkedRows >= 1, $"対照：勅令の国の行が無い（{checkedRows}）");
        }
        finally
        {
            Instruments.SelectTables(null); Instruments.Configure(null, null);
            try { System.IO.Directory.Delete(dir, true); } catch (System.IO.IOException) { }
        }
    }

    /// <summary>T4：2 国（英・仏・助走あり・8 四半期）でお金と人口が保存され、政治の量と思想の割合に非有限が無い。</summary>
    [Fact]
    public void T4_2国でお金と人口が保存され非有限が無い()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: Seed, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var nn in sim.Nations) nn.TelemetryEnabled = false;
        sim.StartWarmup();
        (double Pop, double Money) Totals()
        {
            double pop = 0, money = 0;
            foreach (var nn in sim.Nations)
            {
                var w = nn.World;
                foreach (var r in w.Regions) pop += r.SumPopulation();
                pop -= w.DiagBirths - w.DiagDeaths - w.WarDeadCumulative;
                money += w.BaseMoney.Value - w.CumulativeGoldMinted.Value - w.CumulativeFiatIssued.Value;
            }
            money -= sim.Diplomacy.CumulativeFxResidual;
            return (pop, money);
        }
        var t0 = Totals();
        int bad = 0, seenPops = 0;
        for (int q = 0; q < 8; q++)
        {
            sim.StepQuarter();
            var t = Totals();
            Assert.True(Math.Abs(t.Pop - t0.Pop) <= 1e-6 * Math.Max(1.0, Math.Abs(t0.Pop)), $"Q{q + 1}：人口が保存されない（{t0.Pop} → {t.Pop}）");
            Assert.True(Math.Abs(t.Money - t0.Money) <= 1e-6 * Math.Max(1.0, Math.Abs(t0.Money)), $"Q{q + 1}：お金が保存されない（{t0.Money} → {t.Money}）");
            t0 = t;
            foreach (var nn in sim.Nations)
            {
                var w = nn.World;
                if (!double.IsFinite(w.ReformistPower) || !double.IsFinite(w.RadicalPower)) bad++;
                foreach (var p in w.AllPops()) { seenPops++; foreach (var v in p.IdeologyShares) if (!double.IsFinite(v)) bad++; }
            }
        }
        Assert.Equal(2, sim.Nations.Count);
        Assert.True(seenPops > 0, "対照：POP が無い");
        Assert.Equal(0, bad);
    }
}
