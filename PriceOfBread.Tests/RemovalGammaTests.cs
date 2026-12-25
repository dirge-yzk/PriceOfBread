using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1873) 線 c258dg・台帳 A079・A081 削除の束 γ の番人（事前登録 measurements/m1873_20261214_prereg_dg.txt の門 G1〜G4）。
/// G1 海路の成約の着値に保険料の項が無い（保険料を引受の商人へ配らない）。G2 開通した運河の使い手の国庫から扼者への通行料の移しが無い・建設の拠出は前と同じ形で進む。
/// G3 パナマ運河の門は、火薬の製法の発見の行〈ダイナマイト〉が未発見の間は閉じている。G4 火薬の製法〈ダイナマイト〉・鉱山の増強材〔鉄・火薬〕・財クロムとダイナマイトが無い。
/// 期待は試験の側に手で置いた盤面と値（エンジンの式を呼ばない）。突然変異（measurements/m1873_20261214_mutations/）：M1 発見の行の名を変える→G3 赤・
/// M2 premA を戻す→G1 赤・M3 通行料を戻す→G2 赤・M4 火薬の製法〈ダイナマイト〉を消す→G4 赤。</summary>
public class RemovalGammaTests
{
    private static MultiNationSim Frozen(params string[] names)
    {
        var sim = new MultiNationSim(names.Select(OpeningFixture.Named).ToArray(), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        return sim;
    }

    /// <summary>G1：英と仏で財 g だけを取引する清算を 1 回（港湾料 0・海の運賃 0・線路 0）。仏の州のうち 1 つは財 g を買わない（需要と在庫の目標 0）。
    /// 保険料が着値に乗れば、その額は輸入国の全ての商人へ頭数で配られる＝買わない州の商人の貯蓄も動く。保険料が無ければ 1 ビットも動かない（手で置いた値 0）。</summary>
    [Fact]
    public void G1_海路の成約に保険料が乗らず買わない州の商人の貯蓄は動かない()
    {
        var (sim, g, seller, seller2, _) = TradeClearingTests.Make(WorldData.ByName("イギリス"), WorldData.ByName("フランス"));
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions) foreach (var m in r.Markets)   // ほかの財は取引しない
            if (!ReferenceEquals(m, r.Markets[g])) { m.LastDemand = 0; m.TargetStock = 0; m.LastProduced = 0; }
        sim.Coef.PortFeeRate = 0; sim.Coef.FreightRatePer10Mm = 0;   // 港湾料と船主の運賃（商人へ配る）を 0＝商人へ届くのは保険料だけになる盤面
        var inert = new List<(int n, Region r)>();
        for (int n = 0; n < sim.Nations.Count; n++)
        {
            var r = sim.Nations[n].World.Regions.FirstOrDefault(x => !ReferenceEquals(x, seller) && !ReferenceEquals(x, seller2) && x.MerchantPopIndex >= 0);
            if (r is null) continue;
            var m = r.Markets[g]; m.LastDemand = 0; m.TargetStock = 0; m.Stock = 0; m.LastProduced = 0;
            inert.Add((n, r));
        }
        var before = inert.Select(x => x.r.Pops[x.r.MerchantPopIndex].Savings.Value).ToArray();
        sim.Market.Step(sim.Nations, sim.Coef);
        int seller0 = sim.Nations.FindIndex(n => n.World.Regions.Contains(seller));
        int checkedN = 0;
        for (int k = 0; k < inert.Count; k++)
        {
            var (n, r) = inert[k];
            Assert.Equal(0.0, r.Markets[g].LastImport);   // 前提：この州は買わない
            bool seaImports = n != seller0 && sim.Nations[n].World.Regions.Any(x => x.Markets[g].LastImport > 1e-9);
            if (!seaImports) continue;   // 売り手の国でなく、同じ国の別の州が海を越えて輸入した国だけを見る（英は島＝仏の輸入は海路）
            Assert.Equal(before[k], r.Pops[r.MerchantPopIndex].Savings.Value);
            checkedN++;
        }
        Assert.True(checkedN >= 1, $"前提が崩れた：海路の輸入が立った国の買わない州の商人が無い（調べた {checkedN}）");
    }

    private static void Invoke(MultiNationSim sim, string name) => typeof(MultiNationSim).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(sim, null);

    /// <summary>G2：扼者（スエズの host カイロを持つオスマン）と遠い使い手（英・日本）の盤面。スエズを開通にし、使い手の港の取扱高を正に置いて運河の段を 1 回回す
    /// ＝全ての国の国庫と全ての POP の貯蓄が 1 ビットも動かない（通行料と配当が無い）。閉じた運河（パナマ・建設費 1e18・requires の行を既知）では拠出が進む（進捗＝投資家の払いの金建ての和）。</summary>
    [Fact]
    public void G2_開通した運河の通行料の移しが無く建設の拠出は進む()
    {
        var sim = Frozen("オスマン", "イギリス", "日本");
        var suez = sim.Diplomacy.Chokepoints.Find(k => k.Id == "suez")!;
        var pan = sim.Diplomacy.Chokepoints.Find(k => k.Id == "panama")!;
        Assert.True(suez.IsCanal && pan.IsCanal);
        suez.IsOpen = true;
        int pr = CanalGate.RequiresRowOf(pan.Id);
        Assert.True(pr >= 0);
        int ports = 0;
        foreach (var n in sim.Nations)
        {
            n.World.FiscalFundingRatio = new Share(1.0);
            n.World.Discovered[pr] = false;   // パナマの建設は進めない（この段では開いた運河だけを見る）
            foreach (var r in n.World.Regions) if (r.IsPort) { r.LastPortThroughput = 1000; ports++; }
        }
        Assert.True(ports >= 2, "前提が崩れた：港の州が無い");
        var tre = sim.Nations.Select(n => n.World.Treasury.Value).ToArray();
        var sav = sim.Nations.SelectMany(n => n.World.Regions.SelectMany(r => r.Pops)).Select(p => p.Savings.Value).ToArray();
        Invoke(sim, "RewirePorts");   // 押さえる国の解決は配線の張り直しの中
        Invoke(sim, "StepCanals");
        Assert.True(suez.Owner is { Nation: { } ow } && ReferenceEquals(ow, sim.Nations[0].World), "前提が崩れた：スエズの扼者が盤面のオスマンでない");
        Assert.Equal(tre, sim.Nations.Select(n => n.World.Treasury.Value).ToArray());
        Assert.Equal(sav, sim.Nations.SelectMany(n => n.World.Regions.SelectMany(r => r.Pops)).Select(p => p.Savings.Value).ToArray());
        // 建設：閉じたパナマの requires の行を既知にすると、拠出（投資家→労働の工賃）が進む＝前と同じ形
        pan.BuildCost = 1e18; double p0 = pan.BuildProgress;
        foreach (var n in sim.Nations) n.World.Discovered[pr] = true;
        double inv0 = sim.Nations.Sum(n => CapitalMarket.InvestorSavings(n.World) * n.World.FxRate);
        Invoke(sim, "StepCanals");
        double want = sim.Coef.CanalInvestFrac.Value * inv0;   // (2194) c337cn 残りに届かない間は、進み＝割合×投資家の貯蓄（金建て）の和
        Assert.True(want > 0 && Math.Abs(pan.BuildProgress - p0 - want) <= 1e-9 * want, $"建設の進み {pan.BuildProgress - p0} ≠ 割合×貯蓄の金建ての和 {want}");
        Assert.False(pan.IsOpen);
        Assert.True(sim.Nations.Sum(n => CapitalMarket.InvestorSavings(n.World) * n.World.FxRate) < inv0, "投資家が払っていない");
    }

    /// <summary>G3：パナマ運河の requires〈ダイナマイト〉は、火薬の製法〈ダイナマイト〉の発見の行（1860 年代）を指す。未発見の間は門が閉じ、発見で開く。
    /// 行が見つからないと門が最初から開く（RequirementMet は r＜0 で真）ので、r≧0 を先に確かめる。</summary>
    [Fact]
    public void G3_パナマの門は発見の行ダイナマイトが未発見の間は閉じている()
    {
        int r = CanalGate.RequiresRowOf("panama");
        Assert.True(r >= 0, "パナマの requires が発見の行を指していない");
        Assert.Equal(Catalog.DiscoveryRowNamed("ダイナマイト"), r);
        var d = Catalog.Discoveries[r];
        Assert.Equal(DiscoveryField.Process, d.Field);
        Assert.Equal(Catalog.GunpowderId, d.Good);
        Assert.Equal("ダイナマイト", d.Recipe);
        Assert.Equal(1860, d.Decade);
        var w = Frozen("イギリス").Nations[0].World;
        w.Discovered[r] = false;
        Assert.False(CanalGate.RequirementMet(w, "panama"));
        w.Discovered[r] = true;
        Assert.True(CanalGate.RequirementMet(w, "panama"));
    }

    /// <summary>G4：火薬に製法〈ダイナマイト〉（硫酸 0.5＋硝石 0.125・(2144) c324rs 0.4・0.1 から作り方の量の 0.25 刻みへ＝事前登録 m2144 2 節）があり、鉱物の増強材が〔鉄・火薬〕、財の表にクロムとダイナマイトが無く、製法〈クロムなめし〉が無い。</summary>
    [Fact]
    public void G4_ダイナマイトは火薬の製法でクロムは無く鉱山の増強材は鉄と火薬()
    {
        Assert.Equal(122, Catalog.Goods.Length);   // fx/tin 錫鉱を消して 122・(2001) c288sk ビールと蒸留酒を酒へ畳んで 123
        for (int i = 0; i < Catalog.Goods.Length; i++) Assert.Equal(i, Catalog.Goods[i].Id);
        Assert.DoesNotContain(Catalog.Goods, g => g.Name == "クロム" || g.Name == "ダイナマイト");
        Assert.DoesNotContain(Catalog.Discoveries, x => x.Name == "クロムなめし");
        var w = new Simulation(NationConfig.Britain().ToScenario(41, sharedWorld: true), new NullAgent()).World;
        var r0 = w.Regions[0];
        var dyn = r0.Producers.Where(p => p.GoodId == Catalog.GunpowderId && p.RecipeName == "ダイナマイト").ToList();
        Assert.Single(dyn);
        var mats = dyn[0].Inputs.Where(i => !Catalog.IsLaborGood(i.GoodId)).Select(i => (i.GoodId, i.QtyPerOutput)).OrderBy(x => x.GoodId).ToArray();
        Assert.Equal(new[] { (Catalog.SulfuricAcidId, 0.5), (Catalog.SaltpeterId, 0.125) }.OrderBy(x => x.Item1).ToArray(), mats);
        Assert.DoesNotContain(r0.Producers, p => p.RecipeName == "クロムなめし");
        Assert.Equal(new[] { "" }, r0.Producers.Where(p => p.GoodId == Catalog.LeatherId).Select(p => p.RecipeName).Distinct().ToArray());
        int minerals = 0;
        for (int id = 0; id < Catalog.Goods.Length; id++)
        {
            if (!Catalog.IsMineral(id)) continue;
            Assert.Equal(new[] { Catalog.IronId, Catalog.GunpowderId }, Catalog.RgoBoosterGoods(id));
            minerals++;
        }
        Assert.Equal(12, minerals);   // 鉄鉱石・石炭・銅鉱・鉛鉱・金・硫黄・石灰石・珪砂・粘土・原油・硝石・銀（クロムを消して 14→13・fx/tin 錫鉱を消して 13→12）
    }
}
