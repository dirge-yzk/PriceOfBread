using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1693) c205ud 統一の講和の併合（旗 <see cref="Coefficients.UnificationPeaceAnnex"/>）の機構の番人。事前登録 measurements/m1693_20261207_prereg_ud.txt [8]。
/// 割譲の段（戦勝点 ≧ TerritoryCessionScore）が負け手の最後の 1 州を求め、その負け手が勝ち手の今の統一の目的の標的なら、四半期の末に国ごと併合する。
/// 盤面は試験の中で置く（独の 4 邦・仏・ジェノヴァ・統一の門だけ開ける）。期待値は盤面の置き方（誰が残るか・州の数・置いた額）から書き、
/// 期待の側でエンジンの判定の関数を呼ばない（前提の確かめだけ UnificationTargets を読む）。旗は既定の値を読む（既定 0 の木では T1・T2・T4〜T9・T11 が赤）。
/// 範囲は統一の目的の標的なら戦争の種類を問わない（どの講和でも）。投射圏・上陸・予算の判定と被征服の不満は割譲と同じ（T10・T11）。</summary>
public class UnificationPeaceAnnexTests
{
    static readonly string[] Names = ["プロイセン", "ハノーファー", "バイエルン", "ザクセン", "フランス", "ジェノヴァ"];

    static MultiNationSim Board(double? flag)
    {
        var sim = new MultiNationSim(Array.ConvertAll(Names, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.Coef.UnificationNatioShare = new Share(0.0);   // 統一の門（ナショナリズムの取り分）だけ開ける
        foreach (var n in sim.Nations) n.World.Coef.UnificationNatioShare = new Share(0.0);
        if (flag is { } f)
        {
            sim.Coef.UnificationPeaceAnnex = f;
            foreach (var n in sim.Nations) n.World.Coef.UnificationPeaceAnnex = f;
        }
        foreach (var n in sim.Nations) { var p = n.World.SelfPower!; p.Religion = "カトリック"; }
        foreach (var nm in new[] { "プロイセン", "ハノーファー", "バイエルン", "ザクセン" }) P(sim, nm).Culture = "ドイツ";
        P(sim, "フランス").Culture = "フランス"; P(sim, "ジェノヴァ").Culture = "イタリア";
        P(sim, "ザクセン").Military = 0.001;   // 力の比で必ず届く（保護国の枝の受け入れ）・統一の AI の最弱の標的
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
        // 対照：旗 0 の同じ盤面では最後の 1 州のガードで残る
        var old = Board(0);
        Premise(old);
        old.Diplomacy.SetDependency(P(old, "フランス"), P(old, "ザクセン"));
        Peace(old, P(old, "プロイセン"), P(old, "ザクセン"), 1.3);
        old.ReabsorbNations();
        Assert.True(Alive(old, P(old, "ザクセン")));
        Assert.Single(W(old, "ザクセン").Regions);

        var sim = Board(null);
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
        foreach (var flag in new double?[] { 0, null })
        {
            var sim = Board(flag);
            Premise(sim);
            var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン");
            foreach (var p in sim.Diplomacy.Powers) p.IsPlayer = p != pr && p != hv;   // 宣戦を決めるのはプロイセン（とザクセン）だけ・ザクセンも AI＝併合でプロイセンが操作国に替わらない（反証役の指摘）
            sim.Coef.UnificationWarOutlook = 0;   // 勝ち目の門は外す（この試験の題は目的が片づいたかどうか・盤面の最弱の標的はザクセン）
            Peace(sim, pr, hv, 1.3);
            sim.ReabsorbNations();
            Assert.False(pr.IsPlayer, "前提：プロイセンは AI のまま（宣戦の判断が AI の標的の一覧を通る）");
            sim.Diplomacy.TryUnificationWars(sim.Coef);
            bool war = sim.Diplomacy.Wars.Any(w => (w.A == pr && w.B == hv) || (w.A == hv && w.B == pr));
            if (flag == 0) Assert.True(war, "対照：旗 0 では残った最弱の標的へ同じ組でまた宣戦する（盤面が輪を作れることの確かめ）");
            else Assert.False(war, "併合の後に同じ組の宣戦が起きた");
        }
    }

    [Fact]
    public void T3_統一の目的でない勝ち手の1州の負け手は残る()
    {
        // (i) 統一の候補が立たない勝ち手（フランス）・(ii) 候補はあるが標的でない負け手（プロイセン→ジェノヴァ）
        foreach (var (winnerName, loserName) in new[] { ("フランス", "ザクセン"), ("プロイセン", "ジェノヴァ") })
        {
            var sim = Board(null);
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
        var sim = Board(null);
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
            var sim = Board(null);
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
        var a = Board(null); Premise(a); var sxa = P(a, "ザクセン");
        a.Diplomacy.SetDependency(P(a, "フランス"), sxa);
        Peace(a, P(a, "プロイセン"), sxa, 1.5); a.ReabsorbNations();
        Assert.False(Alive(a, sxa), "(a) 他国の属国の標的が 1.5 で残った");
        // (b) 1.1＝割譲の段の外＝旗 0 でも 1 でも残る
        foreach (var flag in new double?[] { 0, null })
        {
            var b = Board(flag); Premise(b);
            Peace(b, P(b, "プロイセン"), P(b, "ザクセン"), 1.1); b.ReabsorbNations();
            Assert.True(Alive(b, P(b, "ザクセン")), "(b) 割譲の段の外で消えた");
            Assert.Single(W(b, "ザクセン").Regions);
        }
        // (b′) 宗主なし・1.25（境界改定の枝）＝消える
        var b2 = Board(null); Premise(b2); var sxb = P(b2, "ザクセン");
        Peace(b2, P(b2, "プロイセン"), sxb, 1.25); b2.ReabsorbNations();
        Assert.False(Alive(b2, sxb), "(b′) 宗主なしの標的が 1.25 で残った");
        // (c) 宗主なし・同族・1.5（保護国の枝）＝旗 1 は併合を先に試して消える（1.25 で消えて 1.5 で残る逆向きの段差を作らない＝反証役の指摘）・旗 0 は今の保護国
        foreach (var flag in new double?[] { 0, null })
        {
            var c = Board(flag); Premise(c); var prc = P(c, "プロイセン"); var sxc = P(c, "ザクセン");
            Peace(c, prc, sxc, 1.5); c.ReabsorbNations();
            if (flag == 0)
            {
                Assert.True(Alive(c, sxc), "(c) 旗 0 の保護国の枝で消えた");
                Assert.Single(W(c, "ザクセン").Regions);
                Assert.Contains(sxc, c.Diplomacy.DependentsOf(prc));   // 対照：旗 0 は保護国（力の比で受け入れる盤面）
            }
            else Assert.False(Alive(c, sxc), "(c) 旗 1 の保護国の枝で統一の標的が残った");
        }
    }

    [Fact]
    public void T10_投射圏の外の標的は割譲と同じく取れない()
    {
        // 割譲の投射圏（CessionMaxDistanceKm）を盤面で 1 km に縮める＝ザクセンの州は圏外（植民地格でない）。対照は T1（既定の圏で消える）。
        foreach (var score in new[] { 1.3, 1.5 })
        {
            var sim = Board(null); Premise(sim);
            sim.Coef.CessionMaxDistanceKm = 1;
            foreach (var n in sim.Nations) n.World.Coef.CessionMaxDistanceKm = 1;
            var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン");
            Assert.NotEqual(RegionTier.Colonial, W(sim, "ザクセン").Regions[0].Tier);
            Peace(sim, pr, hv, score);
            Assert.Empty(sim.Diplomacy.PendingAnnexations);
            sim.ReabsorbNations();
            Assert.True(Alive(sim, hv), $"戦勝点 {score}：投射圏の外の標的が併合された");
            Assert.Single(W(sim, "ザクセン").Regions);
            if (score == 1.5) Assert.Contains(hv, sim.Diplomacy.DependentsOf(pr));   // 届かない標的は今の保護国
        }
    }

    [Fact]
    public void T11_併合した州の住民に割譲と同じ被征服の不満が足される()
    {
        var sim = Board(null); Premise(sim);
        sim.Coef.CededColonyMilitancy = 0.25;
        foreach (var n in sim.Nations) n.World.Coef.CededColonyMilitancy = 0.25;
        var pr = P(sim, "プロイセン"); var hv = P(sim, "ザクセン");
        var region = W(sim, "ザクセン").Regions[0];
        Assert.NotEmpty(region.Pops);
        foreach (var p in region.Pops) p.Militancy = 0.1;
        Peace(sim, pr, hv, 1.3);
        sim.ReabsorbNations();
        Assert.False(Alive(sim, hv));
        Assert.Contains(region, pr.Nation!.Regions);
        Assert.NotEmpty(region.Pops);
        foreach (var p in region.Pops) Assert.Equal(0.35, p.Militancy, 9);
    }

    [Fact]
    public void T7_予約はセーブの往復で保たれる()
    {
        var sim = Board(null);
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
    public void T8_既定は1()
        => Assert.Equal(1.0, new Coefficients().UnificationPeaceAnnex);

    [Fact]
    public void T9_同じ四半期の同じ負け手の予約は1つ()
    {
        var sim = Board(null);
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
