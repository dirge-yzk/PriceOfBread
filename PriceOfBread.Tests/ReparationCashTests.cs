using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>fx/taxrep 乙：賠償は、敗者の国庫に在る分だけ現金で払い、残りは勝者への国債になる（Diplomacy.PayReparations の 1 本）。
/// 同じ束の勝者には同じ率（国庫÷賠償の和）で現金を払う。期待は手の数。突然変異は measurements/taxrep_20261230_mut.tsv。</summary>
[Collection("Instruments")]
public class ReparationCashTests
{
    private static MultiNationSim Sim(params string[] names)
    {
        var sim = new MultiNationSim(System.Array.ConvertAll(names, OpeningFixture.Named), seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) { n.TelemetryEnabled = false; n.World.ExchangeRate = 1.0; n.World.FiscalFundingRatio = new Share(0.5); }   // 先月の支払い率 .5＝賠償には掛からない
        return sim;
    }
    private static double WarLedger(World w) => w.TreasuryLedger[(int)TreasuryCat.WarCost];
    private static double GoldMoney(MultiNationSim sim) => sim.Nations.Sum(n => (n.World.Treasury.Value + n.World.AllPops().Sum(p => p.Savings.Value)) * n.World.FxRate);

    [Theory]
    [InlineData(17532.0, 17532.0, 58899.0)]    // フランス・種 4・1785 年 7 月の数：賠償 76,431・国庫 17,532
    [InlineData(100000.0, 76431.0, 0.0)]       // 国庫が足りる＝全額が現金（先月の支払い率 .5 でも）
    [InlineData(-50.0, 0.0, 76431.0)]          // 負の国庫＝現金は無い
    [InlineData(double.NaN, 0.0, 76431.0)]     // 数でない国庫＝現金は無い
    public void 国庫に在る分だけ現金で残りは国債(double treasury, double cash, double bond)
    {
        var sim = Sim("フランス", "イギリス");
        World fr = sim.Nations[0].World, uk = sim.Nations[1].World;
        uk.ExchangeRate = 0.5;   // 英の 1＝仏の .5
        fr.SetTreasuryRaw(treasury);
        double t0 = uk.Treasury.Value, d0 = fr.GovDebt.Value, f0 = fr.ForeignDebt.Value, c0 = uk.ForeignBondClaims.Value;
        sim.Diplomacy.PayReparations(fr.SelfPower!, [(uk.SelfPower!, 76431.0)]);
        if (!double.IsNaN(treasury)) Assert.Equal(treasury - cash, fr.Treasury.Value, 9);
        Assert.Equal(2 * cash, uk.Treasury.Value - t0, 6);
        Assert.Equal(bond, fr.GovDebt.Value - d0, 6);
        Assert.Equal(bond, fr.ForeignDebt.Value - f0, 6);
        Assert.Equal(2 * bond, uk.ForeignBondClaims.Value - c0, 6);   // 勝者の持ち分は為替で換算
        new BondLedger().Check(fr);
    }

    [Theory]
    [InlineData(300.0, 100.0)]
    [InlineData(100.0, 300.0)]   // 並びを入れ替えても同じ率
    public void 同じ束の勝者には同じ率で現金を払う(double claimUk, double claimEs)
    {
        // 賠償の和 400・国庫 160＝率 .4
        var sim = Sim("フランス", "イギリス", "スペイン");
        World fr = sim.Nations[0].World, uk = sim.Nations[1].World, es = sim.Nations[2].World;
        fr.SetTreasuryRaw(160);
        double u0 = uk.Treasury.Value, e0 = es.Treasury.Value, uc = uk.ForeignBondClaims.Value, ec = es.ForeignBondClaims.Value;
        sim.Diplomacy.PayReparations(fr.SelfPower!, [(uk.SelfPower!, claimUk), (es.SelfPower!, claimEs)]);
        Assert.Equal(0.4 * claimUk, uk.Treasury.Value - u0, 6);
        Assert.Equal(0.4 * claimEs, es.Treasury.Value - e0, 6);
        Assert.Equal(0.6 * claimUk, uk.ForeignBondClaims.Value - uc, 6);
        Assert.Equal(0.6 * claimEs, es.ForeignBondClaims.Value - ec, 6);
        Assert.True(fr.Treasury.Value >= 0 && fr.Treasury.Value < 1e-9, $"敗者の国庫が 0 でない（{fr.Treasury.Value:G17}）");
    }

    [Fact]
    public void 割り算の丸めで国庫が0を割らない()
    {
        var sim = Sim("フランス", "イギリス", "スペイン", "ロシア");
        var fr = sim.Nations[0].World; var win = sim.Nations.Skip(1).Select(n => n.World.SelfPower!).ToArray();
        for (int i = 1; i <= 200; i++)
        {
            fr.SetTreasuryRaw(i / 7.0);
            sim.Diplomacy.PayReparations(fr.SelfPower!, [(win[0], i * 1.1), (win[1], i / 3.0), (win[2], i * 0.7)]);
            Assert.True(fr.Treasury.Value >= 0 && fr.Treasury.Value < 1e-9, $"{i}：{fr.Treasury.Value:G17}");
        }
    }

    /// <summary>月の歩から通す：敗者フランスが同じ月に 3 国（列強の会議の削りは既定のまま＝国ごとに違いうる）との戦争で崩れる。
    /// 3 国の（現金÷（現金＋国債））が等しく、現金の和は国庫の全部。プレイヤーが敗者・勝者のどちらでも同じ。</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void 崩壊の束の講和は全員に同じ率で払いプレイヤーでも同じ(int player)
    {
        var sim = Sim("フランス", "イギリス", "スペイン", "ロシア", "オーストリア");
        var c = sim.Coef; c.TrenchDefenseWeight = 0; c.SeaInvasionControlMin = 0; c.ColonyCaptureBudget = 0; c.TerritoryCessionScore = 1e9;
        Assert.True(c.ConcertReparationRestraint > 0, "前提が崩れた：会議の削りが無い");
        var p = sim.Nations.Select(n => n.World.SelfPower!).ToArray();
        foreach (var x in p) { x.WarExhaustion = 0; x.IsPlayer = false; }
        if (player >= 0) p[player].IsPlayer = true;
        p[0].WarExhaustion = 1.0;
        var fr = sim.Nations[0].World; fr.SetTreasuryRaw(500);
        sim.Diplomacy.Wars.Add(new War { A = p[1], B = p[0], PushA = 3e12, PushB = 1 });
        sim.Diplomacy.Wars.Add(new War { A = p[0], B = p[2], PushA = 1, PushB = 1e12 });
        sim.Diplomacy.Wars.Add(new War { A = p[3], B = p[0], PushA = 2e12, PushB = 1 });
        double[] w0 = p.Select(x => WarLedger(x.Nation!)).ToArray(), b0 = p.Select(x => x.Nation!.ForeignBondClaims.Value).ToArray();
        double money = GoldMoney(sim);
        sim.Diplomacy.Step(sim.Coef, month: 61);   // 四半期の AI・調停が走らない月
        Assert.Empty(sim.Diplomacy.Wars);
        double[] cash = new double[4], bond = new double[4];
        for (int i = 1; i <= 3; i++) { cash[i] = WarLedger(p[i].Nation!) - w0[i]; bond[i] = p[i].Nation!.ForeignBondClaims.Value - b0[i]; Assert.True(cash[i] > 0 && bond[i] > 0, $"{i}：現金 {cash[i]:G6}・国債 {bond[i]:G6}"); }
        Assert.Equal(500.0, cash.Sum(), 6);
        double rate = 500.0 / (cash.Sum() + bond.Sum());
        for (int i = 1; i <= 3; i++) Assert.Equal(rate, cash[i] / (cash[i] + bond[i]), 9);
        Assert.Equal(money, GoldMoney(sim), 3);   // お金は動くだけ
    }

    [Fact]
    public void 勝者の1国が敗者を併合してもお金の和は変わらない()
    {
        // 統一の標的ザクセン（1 州）が、フランスとプロイセンに同じ束で負け、プロイセンが四半期の末に国ごと併合する
        var sim = Sim("プロイセン", "ハノーファー", "バイエルン", "ザクセン", "フランス");
        sim.Coef.UnificationNatioShare = new Share(0.0);
        foreach (var n in sim.Nations) { n.World.Coef.UnificationNatioShare = new Share(0.0); n.World.SelfPower!.Religion = "カトリック"; n.World.SelfPower!.Culture = "ドイツ"; }
        Power pr = sim.Nations[0].World.SelfPower!, sx = sim.Nations[3].World.SelfPower!, fr = sim.Nations[4].World.SelfPower!; fr.Culture = "フランス";
        World sxW = sx.Nation!, frW = fr.Nation!, prW = pr.Nation!;
        sxW.SetTreasuryRaw(60);
        double money = GoldMoney(sim), f0 = frW.Treasury.Value, p0 = prW.Treasury.Value;
        sim.Diplomacy.ResolvePeace(sim.Coef, new War { A = pr, B = sx, Score = 1.3 }, new Diplomacy.CollapseGroup { Sa = 1, AbsMax = 1.3, CedeLeft = 1 }, 0.5);   // 併合の予約だけを作る（払いは下の 1 回）
        Assert.NotEmpty(sim.Diplomacy.PendingAnnexations);
        sim.Diplomacy.PayReparations(sx, [(fr, 100.0), (pr, 300.0)]);
        Assert.Equal(15.0, frW.Treasury.Value - f0, 9);
        Assert.Equal(45.0, prW.Treasury.Value - p0, 9);
        sim.ReabsorbNations();
        Assert.Equal(4, sim.Nations.Count);
        Assert.Equal(money, GoldMoney(sim), 3);
    }
}
