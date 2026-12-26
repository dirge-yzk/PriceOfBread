using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1693) c205ud 統一の講和の併合（旗は消した・旧の道は突然変異で見る）の機構の番人。事前登録 measurements/m1693_20261207_prereg_ud.txt [8]。
/// 割譲の段（戦勝点 ≧ TerritoryCessionScore）が負け手の最後の 1 州を求め、その負け手が勝ち手の今の統一の目的の標的なら、四半期の末に国ごと併合する。
/// 盤面は試験の中で置く（独の 4 邦・仏・ジェノヴァ・統一の門だけ開ける）。期待値は盤面の置き方（誰が残るか・州の数・置いた額）から書き、
/// 期待の側でエンジンの判定の関数を呼ばない（前提の確かめだけ UnificationTargets を読む）。
/// 範囲は統一の目的の標的なら戦争の種類を問わない（どの講和でも）。投射圏・上陸・予算の判定と被征服の不満は割譲と同じ（T10・T11）。</summary>
public class UnificationPeaceAnnexTests
{
    static readonly string[] Names = ["プロイセン", "ハノーファー", "バイエルン", "ザクセン", "フランス", "ジェノヴァ"];

    static MultiNationSim Board()
    {
        var sim = new MultiNationSim(Array.ConvertAll(Names, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.Coef.UnificationNatioShare = new Share(0.0);   // 統一の門（ナショナリズムの取り分）だけ開ける
        foreach (var n in sim.Nations) n.World.Coef.UnificationNatioShare = new Share(0.0);
        foreach (var n in sim.Nations) { var p = n.World.SelfPower!; p.Religion = "カトリック"; }
        foreach (var nm in new[] { "プロイセン", "ハノーファー", "バイエルン", "ザクセン" }) P(sim, nm).Culture = "ドイツ";
        P(sim, "フランス").Culture = "フランス"; P(sim, "ジェノヴァ").Culture = "イタリア";
        P(sim, "ザクセン").Military = 0.001;   // 統一の AI の最弱の標的（(2193) 屈服線は 3×（軍＋住民を抑える兵）＝軍だけ小さくしても 0.192 あり、開幕のプロイセンの 0.179 では届かない＝保護国の枝を見る試験は勝ち手の兵も置く）
        return sim;
    }

    static Power P(MultiNationSim sim, string name) => sim.Nations.First(n => n.World.SelfPower!.Name == name).World.SelfPower!;
    static World W(MultiNationSim sim, string name) => P(sim, name).Nation!;
    static bool Alive(MultiNationSim sim, Power p) => sim.Diplomacy.Powers.Contains(p) || sim.Nations.Any(n => n.World.SelfPower == p);
    static void Peace(MultiNationSim sim, Power winner, Power loser, double score)
        => sim.Diplomacy.ResolvePeace(sim.Coef, new War { A = winner, B = loser, Score = score });

    /// <summary>盤面の前提：ザクセン（開幕の州 1 つ）は本国 1 州で、プロイセンの今の統一の目的の標的。</summary>
    static void Premise(MultiNationSim sim)
    {
        var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン");
        Assert.Single(W(sim, "ザクセン").Regions);
        var rule = Formations.UnificationCandidate(sim.Diplomacy, pr, pr.Nation!, sim.Coef);
        Assert.NotNull(rule);
        Assert.Contains(hv, Formations.UnificationTargets(sim.Diplomacy, pr, rule!));
    }

    [Fact]
    public void T1_他国の属国の標的に割譲の段で勝つと国ごと併合される()
    {
        var sim = Board();
        Premise(sim);
        var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン"); var fr = P(sim, "フランス");
        sim.Diplomacy.SetDependency(fr, hv);
        var region = W(sim, "ザクセン").Regions[0];
        var core0 = region.Pops.Select(p => p.CoreEthnicShare.Value).ToArray();
        int prRegions = pr.Nation!.Regions.Count, nations = sim.Nations.Count;
        Peace(sim, pr, hv, 1.3);
        Assert.True(Alive(sim, hv));   // 国を消すのは四半期の末
        sim.ReabsorbNations();
        Assert.False(Alive(sim, hv));
        Assert.Equal(nations - 1, sim.Nations.Count);
        Assert.Contains(region, pr.Nation!.Regions);
        Assert.Equal(prRegions + 1, pr.Nation!.Regions.Count);
        Assert.DoesNotContain(hv, sim.Diplomacy.DependentsOf(fr));
        Assert.Equal(core0, region.Pops.Select(p => p.CoreEthnicShare.Value).ToArray());   // 同じ文化の割譲（Ceded・sameCore）＝民族の核の取り分は変わらない
        Assert.Empty(sim.Diplomacy.PendingAnnexations);
    }

    [Fact]
    public void T2_併合の後の統一のAIは同じ組へ宣戦しない()
    {
        {
            var ctl = Board();   // 対照：併合のない盤面では統一の AI は最弱の標的ザクセンへ宣戦する（勝ち目の門は開いている＝兵を置く・下の主盤面と同じ置き方）
            Premise(ctl);
            { var cp = P(ctl, "プロイセン"); foreach (var q in ctl.Diplomacy.Powers) q.IsPlayer = q != cp && q != P(ctl, "ザクセン"); cp.Military = 1000; }
            ctl.Diplomacy.TryUnificationWars(ctl.Coef);
            Assert.Contains(ctl.Diplomacy.Wars, w => w.A == P(ctl, "プロイセン") && w.B == P(ctl, "ザクセン"));
            var sim = Board();
            Premise(sim);
            var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン");
            foreach (var p in sim.Diplomacy.Powers) p.IsPlayer = p != pr && p != hv;   // 宣戦を決めるのはプロイセン（とザクセン）だけ・ザクセンも AI＝併合でプロイセンが操作国に替わらない（反証役の指摘）
            pr.Military = 1000;   // 勝ち目の門は開ける（この試験の題は目的が片づいたかどうか・盤面の最弱の標的はザクセン）
            Peace(sim, pr, hv, 1.3);
            sim.ReabsorbNations();
            Assert.False(pr.IsPlayer, "前提：プロイセンは AI のまま（宣戦の判断が AI の標的の一覧を通る）");
            sim.Diplomacy.TryUnificationWars(sim.Coef);
            bool war = sim.Diplomacy.Wars.Any(w => (w.A == pr && w.B == hv) || (w.A == hv && w.B == pr));
            Assert.False(war, "併合の後に同じ組の宣戦が起きた");
        }
    }

    [Fact]
    public void T3_統一の目的でない勝ち手の1州の負け手は残る()
    {
        // (i) 統一の候補が立たない勝ち手（フランス）・(ii) 候補はあるが標的でない負け手（プロイセン→ジェノヴァ）
        foreach (var (winnerName, loserName) in new[] { ("フランス", "ザクセン"), ("プロイセン", "ジェノヴァ") })
        {
            var sim = Board();
            var win = P(sim, winnerName); var lose = P(sim, loserName);
            Assert.Single(W(sim, loserName).Regions);
            var rule = Formations.UnificationCandidate(sim.Diplomacy, win, win.Nation!, sim.Coef);
            Assert.True(rule is null || !Formations.UnificationTargets(sim.Diplomacy, win, rule).Contains(lose), $"前提：{loserName} は {winnerName} の統一の標的でない");
            if (winnerName == "プロイセン") Assert.NotNull(rule);   // (ii) は候補が立つ勝ち手
            sim.Diplomacy.SetDependency(P(sim, "バイエルン"), lose);   // 圧勝の塊の外（境界改定の枝）へ落とす
            Peace(sim, win, lose, 1.5);
            Assert.Empty(sim.Diplomacy.PendingAnnexations);
            sim.ReabsorbNations();
            Assert.True(Alive(sim, lose));
            Assert.Single(W(sim, loserName).Regions);
        }
    }

    static double[] Totals(MultiNationSim sim)
    {
        double tr = 0, sav = 0, debt = 0, bank = 0, gov = 0, fdebt = 0, held = 0, silver = 0, gold = 0, pop = 0;
        foreach (var n in sim.Nations)
        {
            var w = n.World; double fx = w.FxRate;
            tr += w.Treasury.Value * fx;
            foreach (var r in w.Regions)
                foreach (var p in r.Pops) { sav += p.Savings.Value * fx; debt += p.Debt.Value * fx; held += p.BondHoldings.Value * fx; }
            if (w.Bank is { } b) bank += (b.Loans.Value + b.HouseholdLoans.Value) * fx;
            gov += w.GovDebt.Value * fx; fdebt += w.ForeignDebt.Value * fx;
            silver += w.SilverReserveQty; gold += w.GoldReserveQty;
            foreach (var r in w.Regions) pop += r.SumPopulation();
        }
        return [tr, sav, debt, bank, gov, fdebt, held, silver, gold, pop];
    }

    [Fact]
    public void T4_併合の前後で国庫と預金と貸出と国債と人口の和が同じ()
    {
        var sim = Board();
        Premise(sim);
        var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン"); var hw = hv.Nation!;
        // 負け手に正の国庫と国内の国債（POP の保有と元本を同じ額）を置く
        var payers = hw.AllPops().Where(p => p.Savings.Value > 0).ToList();
        Assert.NotEmpty(payers);
        double x = 0.25 * payers.Sum(p => p.Savings.Value);
        World.Transfer((hw, payers), (hw, null, null), x, TreasuryCat.OtherIn);
        Assert.True(hw.Treasury.Value > 0, "前提：負け手の国庫が正");
        var holder = payers[0];
        holder.BondHoldings += new MoneyStock(1000.0); hw.GovDebt += new MoneyStock(1000.0);
        Peace(sim, pr, hv, 1.3);
        var before = Totals(sim);
        Assert.True(before[0] > 0 && before[4] > 0 && before[9] > 0, "前提：和が 0 でない");
        sim.ReabsorbNations();
        Assert.False(Alive(sim, hv));
        var after = Totals(sim);
        string[] label = ["国庫", "貯蓄", "負債", "銀行の貸出", "国債の元本", "外債", "国債の保有", "銀", "金", "人口"];
        for (int k = 0; k < before.Length; k++)
            Assert.True(Math.Abs(after[k] - before[k]) <= 1e-9 * Math.Max(1.0, Math.Abs(before[k])), $"{label[k]} の和が変わった：{before[k]} → {after[k]}");
        Assert.True(pr.Nation!.GovDebt.Value * pr.Nation.FxRate >= 1000.0 * hw.FxRate - 1e-9, "勝ち手が負け手の国債を引き継いでいない");
    }

    [Fact]
    public void T5_プレイヤーでもAIでも同じに併合される()
    {
        for (int who = 0; who < 3; who++)   // 0＝どちらも AI・1＝勝ち手がプレイヤー・2＝負け手がプレイヤー
        {
            var sim = Board();
            Premise(sim);
            var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン");
            foreach (var p in sim.Diplomacy.Powers) p.IsPlayer = false;
            if (who == 1) pr.IsPlayer = true;
            if (who == 2) hv.IsPlayer = true;
            Peace(sim, pr, hv, 1.3);
            sim.ReabsorbNations();
            Assert.False(Alive(sim, hv), $"場合 {who}：併合されていない");
            if (who == 2) Assert.True(pr.IsPlayer, "負け手がプレイヤーなら勝ち手が操作国になる（DissolveNation の今の扱い）");
            Assert.Equal(who == 0 ? 0 : 1, sim.Diplomacy.Powers.Count(p => p.IsPlayer));
        }
    }

    [Fact]
    public void T6_枝ごとの結果()
    {
        // (a) 他国の属国・1.5（圧勝でも属国化の枝に入れず境界改定へ）＝消える
        var a = Board(); Premise(a); var sxa = P(a, "ザクセン");
        a.Diplomacy.SetDependency(P(a, "フランス"), sxa);
        Peace(a, P(a, "プロイセン"), sxa, 1.5); a.ReabsorbNations();
        Assert.False(Alive(a, sxa), "(a) 他国の属国の標的が 1.5 で残った");
        // (b) 1.1＝割譲の段の外＝残る
        {
            var b = Board(); Premise(b);
            Peace(b, P(b, "プロイセン"), P(b, "ザクセン"), 1.1); b.ReabsorbNations();
            Assert.True(Alive(b, P(b, "ザクセン")), "(b) 割譲の段の外で消えた");
            Assert.Single(W(b, "ザクセン").Regions);
        }
        // (b′) 宗主なし・1.25（境界改定の枝）＝消える
        var b2 = Board(); Premise(b2); var sxb = P(b2, "ザクセン");
        Peace(b2, P(b2, "プロイセン"), sxb, 1.25); b2.ReabsorbNations();
        Assert.False(Alive(b2, sxb), "(b′) 宗主なしの標的が 1.25 で残った");
        // (c) 宗主なし・同族・1.5（保護国の枝）＝併合を先に試して消える（1.25 で消えて 1.5 で残る逆向きの段差を作らない＝反証役の指摘）
        {
            var c = Board(); Premise(c); var prc = P(c, "プロイセン"); var sxc = P(c, "ザクセン");
            Peace(c, prc, sxc, 1.5); c.ReabsorbNations();
            Assert.False(Alive(c, sxc), "(c) 保護国の枝で統一の標的が残った");
        }
    }

    [Fact]
    public void T10_投射圏の外の標的は割譲と同じく取れない()
    {
        // 割譲の投射圏（CessionMaxDistanceKm）を盤面で 1 km に縮める＝ザクセンの州は圏外（植民地格でない）。対照は T1（既定の圏で消える）。
        foreach (var score in new[] { 1.3, 1.5 })
        {
            var sim = Board(); Premise(sim);
            sim.Coef.CessionMaxDistanceKm = 1;
            foreach (var n in sim.Nations) n.World.Coef.CessionMaxDistanceKm = 1;
            var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン");
            Assert.NotEqual(RegionTier.Colonial, W(sim, "ザクセン").Regions[0].Tier);
            pr.Military = 1000;   // (2193) 置き換えた規則の盤面：保護国の線が 3×max(0.05, 軍)＝0.15 → 3×（軍＋住民を抑える兵）＝0.192 になり、開幕のプロイセンの 0.179 では届かない＝前提〈力の比で届く〉を兵で置く（T2 と同じ）
            Assert.True(sim.Diplomacy.VassalAcceptByForce(pr, hv, sim.Coef), "前提が崩れた：プロイセンの力が保護国の線に届かない");
            Peace(sim, pr, hv, score);
            Assert.Empty(sim.Diplomacy.PendingAnnexations);
            sim.ReabsorbNations();
            Assert.True(Alive(sim, hv), $"戦勝点 {score}：投射圏の外の標的が併合された");
            Assert.Single(W(sim, "ザクセン").Regions);
            if (score == 1.5) Assert.Contains(hv, sim.Diplomacy.DependentsOf(pr));   // 届かない標的は今の保護国
        }
    }

    [Fact]
    public void T11_併合した州の住民の闘争度は割譲と同じく直に足されない()
    {
        // (1984) 線 c285m2：割譲の被征服の不満の足し（CededColonyMilitancy）を消した（上書き 27 (c)・名簿 106）＝旧の番人〈0.1＋0.25〉を新しい規則〈直に動かない〉へ書き換えた（㉜ の改め）。
        //   被征服の不満は闘争度の目標の喪失の項（別の文化なら中核 0＝少数派の項）が四半期ごとに運ぶ。
        var sim = Board(); Premise(sim);
        var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン");
        var region = W(sim, "ザクセン").Regions[0];
        Assert.NotEmpty(region.Pops);
        foreach (var p in region.Pops) p.Militancy = 0.1;
        Peace(sim, pr, hv, 1.3);
        sim.ReabsorbNations();
        Assert.False(Alive(sim, hv));
        Assert.Contains(region, pr.Nation!.Regions);
        Assert.NotEmpty(region.Pops);
        foreach (var p in region.Pops) Assert.Equal(0.1, p.Militancy, 9);
    }


    /// <summary>国庫と国内の国債を置く（国庫は貯蓄から移す・国債は保有と元本を同じ額）。</summary>
    static void PutMoney(World w)
    {
        var payers = w.AllPops().Where(p => p.Savings.Value > 0).ToList();
        Assert.NotEmpty(payers);
        World.Transfer((w, payers), (w, null, null), 0.25 * payers.Sum(p => p.Savings.Value), TreasuryCat.OtherIn);
        payers[0].BondHoldings += new MoneyStock(1000.0); w.GovDebt += new MoneyStock(1000.0);
    }

    // プロイセンがハノーファーを、ハノーファーがザクセンを吸う鎖＝どちらを先に積んでも帰結は同じ。それぞれの段は併合か反乱の再併合。
    // 親（ハノーファー）が併合で先に消える再併合だけは済ませられない＝ザクセンの独立が確定し、州は第三国へ渡らない。ほかはプロイセンが全ての州とお金を持つ。
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void T12_国が消える予約が鎖になっても積んだ順で帰結が変わらない(bool topAnnex, bool bottomAnnex)
    {
        double[]? first = null;
        foreach (bool topFirst in new[] { true, false })
        {
            var sim = Board();
            var pr = P(sim, "プロイセン"); var hv = P(sim, "ハノーファー"); var sx = P(sim, "ザクセン");
            PutMoney(hv.Nation!); PutMoney(sx.Nation!);
            var all = pr.Nation!.Regions.Concat(hv.Nation!.Regions).Concat(sx.Nation!.Regions).ToHashSet();
            void Put(bool annex, Power winner, Power loser)
            {
                if (annex) sim.Diplomacy.PendingAnnexations.Add((winner, loser));
                else sim.Diplomacy.PendingReintegrations.Add((winner, loser, true, winner.Nation!.Polity));
            }
            if (topFirst) { Put(topAnnex, pr, hv); Put(bottomAnnex, hv, sx); } else { Put(bottomAnnex, hv, sx); Put(topAnnex, pr, hv); }
            bool freed = topAnnex && !bottomAnnex;
            var own0 = sx.Nation!.Regions.ToHashSet();
            foreach (var r in own0) { r.Tier = RegionTier.Colonial; r.Dominance = 0.3; }
            var before = Totals(sim);
            sim.ReabsorbNations();
            Assert.Empty(sim.Diplomacy.PendingAnnexations); Assert.Empty(sim.Diplomacy.PendingReintegrations);
            Assert.False(Alive(sim, hv), $"上の段が先 {topFirst}：ハノーファーが残った");
            Assert.True(Alive(sim, sx) == freed, $"上の段が先 {topFirst}：ザクセンの行き先が違う");
            if (freed)
            {
                Assert.True(own0.SetEquals(sx.Nation!.Regions));
                Assert.All(own0, r => { Assert.Equal(RegionTier.Core, r.Tier); Assert.Equal(1.0, r.Dominance); });
                all.ExceptWith(own0);
            }
            Assert.True(all.SetEquals(pr.Nation!.Regions));
            var after = Totals(sim);
            int[] keptSums = [0, 1, 4, 6, 9];   // 国庫・貯蓄・国債の元本・国債の保有・人口の和
            foreach (int k in keptSums)
                Assert.True(Math.Abs(after[k] - before[k]) <= 1e-9 * Math.Max(1.0, Math.Abs(before[k])), $"和 {k} が変わった：{before[k]} → {after[k]}");
            double[] own = [pr.Nation.Treasury.Value, pr.Nation.GovDebt.Value, pr.Nation.ForeignDebt.Value];
            if (first is null) first = own; else Assert.Equal(first, own);
        }
    }

    [Theory]
    [InlineData("プロイセン", "ハノーファー")]
    [InlineData("プロイセン", "ハノーファー", "ザクセン")]
    public void T13_併合の予約が輪になっても止まり1国だけ残る(params string[] ring)
    {
        var sim = Board();
        var ps = ring.Select(n => P(sim, n)).ToArray();
        var all = ps.SelectMany(p => p.Nation!.Regions).ToHashSet();
        for (int i = 0; i < ps.Length; i++) sim.Diplomacy.PendingAnnexations.Add((ps[i], ps[(i + 1) % ps.Length]));
        sim.ReabsorbNations();
        Assert.Empty(sim.Diplomacy.PendingAnnexations);
        for (int i = 0; i < ps.Length; i++) Assert.Equal(i == 0, Alive(sim, ps[i]));   // 最初に積んだ予約の勝ち手が残る
        Assert.True(all.SetEquals(ps[0].Nation!.Regions));
    }

    [Fact]
    public void T7_予約はセーブの往復で保たれる()
    {
        var sim = Board();
        Premise(sim);
        Peace(sim, P(sim, "プロイセン"), P(sim, "ザクセン"), 1.3);
        Assert.Single(sim.Diplomacy.PendingAnnexations);
        using var ms = new System.IO.MemoryStream();
        SaveGame.Save(sim, ms);
        ms.Position = 0;
        var sim2 = SaveGame.Load(ms);
        Assert.Single(sim2.Diplomacy.PendingAnnexations);
        var hv2 = P(sim2, "ザクセン");
        sim2.ReabsorbNations();
        Assert.False(Alive(sim2, hv2));
    }

    [Fact]
    public void T9_同じ四半期の同じ負け手の予約は1つ()
    {
        var sim = Board();
        Premise(sim);
        var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン");
        int prRegions = pr.Nation!.Regions.Count;
        Peace(sim, pr, hv, 1.3);
        Peace(sim, pr, hv, 1.3);
        Assert.Single(sim.Diplomacy.PendingAnnexations);
        sim.ReabsorbNations();
        Assert.False(Alive(sim, hv));
        Assert.Equal(prRegions + 1, pr.Nation!.Regions.Count);
    }
}
