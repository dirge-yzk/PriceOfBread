using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1803) c239sw 席を減らす道を傷みと戦災だけにする（設計 skeleton_1209 丁の前半・上書き 18 (b) ①）の機構の番人。盤面は試験の中で置く。
/// 事前登録 measurements/m1803_20261212/prereg_sw.txt の門 G1〜G5。突然変異 μ1〜μ5（保守を戻す・大恐慌の廃棄を戻す・戦災を工業化度へ戻す・席に率を掛けない・株式会社を州の工業化度の最大へ戻す）で赤。
/// </summary>
public class SeatWearOnlyTests
{
    static Simulation France(ulong seed, int quarters)
    {
        var s = new Simulation(new Scenario { Seed = seed, Kind = ScenarioKind.France }, new NullAgent());
        s.Run(quarters);
        return s;
    }

    /// <summary>G1：工業化度が大きく建設 0 の州で、投資家の払い・セメント・石炭・技師・労働の需要は工業化度に依らない（保守の払いが 0）。
    /// 双子（同じ種）の片方だけ工業化度を 5 にする。旧の規則（μ1）では保守＝0.4×工業化度のセメントと要員と石炭が立つので赤。</summary>
    [Fact]
    public void G1_工業化度を積んでも建設0の州で保守の払いは立たない()
    {
        var lo = France(21, 8); var hi = France(21, 8);
        var coef = new Coefficients { IndInvestmentSpeed = 0 };   // 建設 0（望みの伸びが 0）
        foreach (var (s, ind) in new[] { (lo, 0.0), (hi, 5.0) })
        {
            var r = s.World.Region;
            r.CapitalEnabled = true;
            r.Industrialization = ind; r.OldVintageCapital = 0; r.StrandedVintage = 0;
            r.Pops[r.InvestorPopIndex].SetSavings(10_000_000);   // 予算は十分（旧の規則なら保守の予算が立つ）
            s.World.Discovered[Discovery.LocomotiveRow] = true;   // 旧の鉄道の石炭の門も開いた盤面
        }
        var rl = lo.World.Region; var rh = hi.World.Region;
        Assert.True(rl.InvestorPopIndex >= 0 && rl.Pops[rl.InvestorPopIndex].Savings.Value > 1e6, "前提が崩れた：投資家が居ない");
        EconomyStep.Run(rl, coef, 1.0, lo.World.Bank, lo.World);
        EconomyStep.Run(rh, coef, 1.0, hi.World.Bank, hi.World);
        int checkedGoods = 0;
        foreach (int g in new[] { coef.CementGoodId, Catalog.CoalId, Catalog.AdvLaborId, Catalog.LaborId })
        {
            Assert.True(BitConverter.DoubleToInt64Bits(rl.Markets[g].LastDemand) == BitConverter.DoubleToInt64Bits(rh.Markets[g].LastDemand),
                $"工業化度 5 の州で財 {Catalog.Goods[g].Name} の需要が動いた（{rl.Markets[g].LastDemand:R}→{rh.Markets[g].LastDemand:R}）＝保守の払いが残っている");
            checkedGoods++;
        }
        Assert.Equal(4, checkedGoods);
        double pl = rl.Pops[rl.InvestorPopIndex].PaidPerMonth.Value, ph = rh.Pops[rh.InvestorPopIndex].PaidPerMonth.Value;
        Assert.True(BitConverter.DoubleToInt64Bits(pl) == BitConverter.DoubleToInt64Bits(ph), $"投資家の払いが工業化度で動いた（{pl:R}→{ph:R}）");
    }

    static readonly System.Reflection.PropertyInfo PeakProp = typeof(World).GetProperty(nameof(World.GdpPeak))!;

    /// <summary>G2：国の GDP の落ち込みを閾値（旧 0.2）の上に置いても、工業化度・席・建てた席は落ち込みの無い双子と同じ。
    /// 旧の規則（μ2）では工業化度×(1−0.06×(落ち込み−0.2)) で削るので赤。</summary>
    [Fact]
    public void G2_大恐慌の落ち込みで席と工業化度を直に削らない()
    {
        var calm = France(33, 8); var dep = France(33, 8);
        PeakProp.SetValue(dep.World, dep.World.GdpTrend * 10.0);   // 落ち込み≒0.9（ピークの 1/10）
        Assert.True(dep.World.GdpDrawdown.Value > 0.5, $"前提が崩れた：落ち込み {dep.World.GdpDrawdown.Value}");
        calm.Run(1); dep.Run(1);
        Assert.True(dep.World.GdpDrawdown.Value > 0.5, $"前提が崩れた：1 四半期の後の落ち込み {dep.World.GdpDrawdown.Value}");
        int n = 0;
        for (int i = 0; i < calm.World.Regions.Count; i++)
        {
            var a = calm.World.Regions[i]; var b = dep.World.Regions[i];
            Assert.Equal(a.Name, b.Name);
            Assert.True(BitConverter.DoubleToInt64Bits(a.Industrialization) == BitConverter.DoubleToInt64Bits(b.Industrialization), $"{a.Name} の工業化度が落ち込みで動いた（{a.Industrialization:R}→{b.Industrialization:R}）");
            for (int k = 0; k < a.Producers.Count; k++)
            {
                if (a.Producers[k].IsRgo) continue;
                Assert.True(BitConverter.DoubleToInt64Bits(a.Producers[k].BuiltScale) == BitConverter.DoubleToInt64Bits(b.Producers[k].BuiltScale), $"{a.Name} の建てた席が落ち込みで動いた");
                Assert.True(BitConverter.DoubleToInt64Bits(a.Producers[k].Scale) == BitConverter.DoubleToInt64Bits(b.Producers[k].Scale), $"{a.Name} の席が落ち込みで動いた");
                n++;
            }
        }
        Assert.True(n >= 10, $"前提が崩れた：調べた工場が {n}");
    }

    /// <summary>OneFront（WarThemeTests と同じ作り）：仏を劣勢（戦勝点 −0.5）にした 1 戦線の盤面。</summary>
    static (MultiNationSim sim, World fr) LosingWar()
    {
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Britain()], seed: 1789);
        sim.Coef.WarDeclareTension = 1e9;
        sim.Run(20);
        for (int extra = 0; extra < 20 && (sim.Diplomacy.Wars.Count > 0 || sim.Nations.Count != 2); extra++) sim.StepQuarter();
        Assert.True(sim.Diplomacy.Wars.Count == 0 && sim.Nations.Count == 2, "前提が崩れた：内戦が終わらない");
        foreach (var n in sim.Nations) n.World.SelfPower!.WarExhaustion = 0;
        sim.Coef.SeaInvasionControlMin = 0;
        var fr = sim.Nations[0].World; var br = sim.Nations[1].World;
        sim.Diplomacy.Wars.Add(new War { A = fr.SelfPower!, B = br.SelfPower!, Score = -0.5 });
        return (sim, fr);
    }

    /// <summary>G3：負けている戦争で接触のある国は、工場の席（労働を買う・RGO でない・役務でない）と建てた席が同じ (1−wear) 倍になり、工業化度・RGO の席・席でない作り手（役務と労働力）の Scale は変わらない。
    /// wear は同じ月に同じ率で削られる港の容量の比から読む（試験の側で係数から作らない）。旧の規則（μ3）では工業化度が (1−wear) 倍・席はそのまま＝赤。μ4（席に率を掛けない）も赤。</summary>
    [Fact]
    public void G3_戦災は工場の席を削り工業化度とRGOを削らない()
    {
        var (sim, fr) = LosingWar();
        int nr = fr.Regions.Count;
        fr.Regions[0].PortCapacity = 1000.0;   // wear を読む物差し（この盤面の港の容量は 0 なので 1 州に置く・戦災は港を同じ率で削る）
        var ind0 = new double[nr]; var port0 = new double[nr];
        var sc0 = new List<double[]>(); var bs0 = new List<double[]>();
        for (int i = 0; i < nr; i++)
        {
            var r = fr.Regions[i];
            ind0[i] = r.Industrialization; port0[i] = r.PortCapacity;
            sc0.Add(r.Producers.Select(p => p.Scale).ToArray()); bs0.Add(r.Producers.Select(p => p.BuiltScale).ToArray());
        }
        sim.Diplomacy.Step(sim.Coef, month: 60);
        int pr = -1;
        for (int i = 0; i < nr; i++) if (port0[i] > 1e-6) { pr = i; break; }
        Assert.True(pr >= 0, "前提が崩れた：港のある州が無い");
        double keep = fr.Regions[pr].PortCapacity / port0[pr];
        Assert.True(keep < 1.0 - 1e-9 && keep > 0, $"前提が崩れた：戦災が立っていない（港の比 {keep:R}）");
        int fac = 0, rgo = 0, other = 0;
        for (int i = 0; i < nr; i++)
        {
            var r = fr.Regions[i];
            Assert.True(BitConverter.DoubleToInt64Bits(r.Industrialization) == BitConverter.DoubleToInt64Bits(ind0[i]), $"{r.Name} の工業化度が戦災で動いた（{ind0[i]:R}→{r.Industrialization:R}）");
            for (int k = 0; k < r.Producers.Count; k++)
            {
                var p = r.Producers[k];
                if (p.IsRgo)
                {
                    Assert.True(BitConverter.DoubleToInt64Bits(p.Scale) == BitConverter.DoubleToInt64Bits(sc0[i][k]), $"{r.Name} の RGO の席が戦災で動いた");
                    rgo++;
                    continue;
                }
                bool seat = p.BuysLabor && p.GoodId >= 0 && p.GoodId < Catalog.Goods.Length && Catalog.Goods[p.GoodId].Tier != GoodTier.Service;   // 工場の席（試験の側で書く）
                if (!seat)
                {
                    Assert.True(BitConverter.DoubleToInt64Bits(p.Scale) == BitConverter.DoubleToInt64Bits(sc0[i][k]), $"{r.Name} の席でない作り手 {p.RecipeName} の Scale が戦災で動いた");
                    if (sc0[i][k] > 1e-9) other++;
                    continue;
                }
                if (sc0[i][k] > 1e-9)
                {
                    Assert.Equal(sc0[i][k] * keep, p.Scale, sc0[i][k] * 1e-9);
                    fac++;
                }
                if (bs0[i][k] > 1e-9) Assert.Equal(bs0[i][k] * keep, p.BuiltScale, bs0[i][k] * 1e-9);
            }
        }
        Assert.True(fac >= 10 && rgo >= 1 && other >= 1, $"前提が崩れた：調べた工場 {fac}・RGO {rgo}・席でない作り手 {other}");
    }

    /// <summary>G4：株式会社の必要性は席の値打ちで動き（(1810) c241js から資本家の層が持つ民間の席の値打ち÷資本家の層の持ち金）、工業化度だけを変えても動かない。
    /// 旧の規則（μ5）では州の工業化度の最大を読むので、工業化度を 10 倍にすると動く＝赤。資本家の持つ席を 2 倍にすると比が 2 倍になる（値は試験の側で数え直す）。</summary>
    [Fact]
    public void G4_株式会社の必要性は席の値打ちで動き工業化度では動かない()
    {
        var sc = NationConfig.Britain().ToScenario(41, sharedWorld: true);
        var sim = new Simulation(sc, new NullAgent());
        sim.Run(2);
        var w = sim.World; var c = w.Coef;
        double Need() => Discovery.Evaluate(w, null, c, includeKnown: true)[Discovery.JointStockRow].Need;
        double Share()
        {
            double v = 0, e = 0;   // (1810) c241js v＝資本家の層が持つ民間の席の値打ち・e＝資本家の層の持ち金の正
            foreach (var r in w.Regions)
            {
                int ci = r.InvestorPopIndex;
                if (ci < 0) continue;
                double seats = 0;
                foreach (var p in r.Producers)
                    if (r.SlotsPlaced && p.OwnerPopIndex == ci && !p.Bankrupt && p.Scale > 0 && p.BuysLabor && !p.IsRgo && p.GoodId >= 0 && Catalog.Goods[p.GoodId].Tier != GoodTier.Service)
                        seats += p.Scale - System.Math.Min(p.BuiltScale, p.Scale);
                if (seats > 0) v += seats * FactoryEquipment.SlotBundleCount(c) * EconomyStep.BundleCost(r, c) * (1.0 + c.ConstructionLaborWageFrac);
                if (r.Pops[ci].Savings.Value > 0) e += r.Pops[ci].Savings.Value;
            }
            return v / e;
        }
        double h = c.DiscoveryNeedHalfInstitution;
        double N(double s) => Discovery.TermMax * s / (s + h);
        double s0 = Share(), n0 = Need();
        Assert.True(s0 > 0 && n0 > 0, $"前提が崩れた：席の値打ちの比 {s0}・必要性 {n0}");
        Assert.Equal(N(s0), n0, 9);
        foreach (var r in w.Regions) { r.Industrialization *= 10.0; r.OldVintageCapital *= 10.0; r.Industrialization += 1.0; }
        double n1 = Need();
        Assert.True(BitConverter.DoubleToInt64Bits(n0) == BitConverter.DoubleToInt64Bits(n1), $"工業化度だけを変えて株式会社の必要性が動いた（{n0:R}→{n1:R}）");
        int doubled = 0;
        foreach (var r in w.Regions)
            foreach (var p in r.Producers)
                if (r.InvestorPopIndex >= 0 && p.OwnerPopIndex == r.InvestorPopIndex && p.BuysLabor && !p.IsRgo && p.GoodId >= 0 && Catalog.Goods[p.GoodId].Tier != GoodTier.Service && p.Scale > 0) { p.Scale *= 2.0; p.BuiltScale *= 2.0; doubled++; }   // (1810) 資本家の持つ作り手の民間の席をちょうど 2 倍
        Assert.True(doubled >= 5, $"前提が崩れた：席のある工場 {doubled}");
        double s2 = Share(), n2 = Need();
        Assert.Equal(2.0 * s0, s2, 9);
        Assert.Equal(N(s2), n2, 9);
        Assert.True(n2 > n0, $"席を 2 倍にして必要性が上がらない（{n0}→{n2}）");
    }

    /// <summary>G5：保存則。落ち込みを閾値の上に置き、戦争の盤面でなく単独の国を 4 四半期回して、基礎貨幣の保存（MoneyConservation）が毎四半期成り立つ。</summary>
    [Fact]
    public void G5_落ち込みの盤面でお金の和が保たれる()
    {
        var s = France(45, 8);
        PeakProp.SetValue(s.World, s.World.GdpTrend * 10.0);
        var mc = new MoneyConservation(s.World);
        int q = 0;
        for (; q < 4; q++) { s.Run(1); mc.Check(s.World); }
        Assert.Equal(4, q);
        Assert.False(double.IsNaN(s.World.Treasury.Value));
    }
}
