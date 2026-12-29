using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(1014) 線 c94pe が開いた〈空の商人へ入る道〉の番人。元手の門（工場労働者の純資産が州の平均以上）は商人からも職人からも消えた＝商人は MerchantFlowTests の式、職人は ArtisanEntryTests の式で入る。
/// 期待は手で置く（エンジンの関数は期待に使わない）。手の数＝0.03×10×100÷(100＋1.5×10)＝0.260870（工場労働者 10 人・1 人の稼ぎ 1・商人が入れば受ける取り分 100・借り 0）。
/// 突然変異：空の商人を飛ばす・元手の効きを外す・率を 2% へ替える。</summary>
[Collection("Instruments")]
public class ColonyPettyEntryTests
{
    private const double Hand = 0.260869565;

    private static MultiNationSim Two(ulong seed)
        => new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: seed) { DiplomacyFrozen = true };

    /// <summary>州を 1 つ選び、全ての POP を頭数 10・貯蓄 100 にし、労働者・商人・職人・専門職（MeritToIndex）だけ上書きする。所得は頭数あたり 労働者 1・商人 20・職人 20・専門職 100。</summary>
    private static (World w, Region r) Craft(double merchantSize, double workerSav, double artisanSize = 7, double meritToSize = 10)
    {
        var sim = Two(1789UL);
        sim.StepQuarter();
        var w = sim.Nations[0].World;
        Region? pick = null;
        foreach (var x in w.Regions)
            if (x.MeritFromIndex >= 0 && x.MeritToIndex >= 0 && x.MerchantPopIndex >= 0 && x.ArtisanPopIndex >= 0
                && x.MeritFromIndex != x.MerchantPopIndex && x.MeritFromIndex != x.ArtisanPopIndex && x.MeritToIndex != x.MerchantPopIndex && x.MeritToIndex != x.ArtisanPopIndex) { pick = x; break; }
        Assert.NotNull(pick);   // 対照：選べる州が 1 つはある
        var r = pick!;
        foreach (var p in r.Pops) { p.Size = 10; p.SetSavings(100); }
        r.Pops[r.MeritFromIndex].SetSavings(workerSav);
        r.Pops[r.MerchantPopIndex].Size = merchantSize;
        r.Pops[r.ArtisanPopIndex].Size = artisanSize;
        r.Pops[r.MeritToIndex].Size = meritToSize;
        r.Pops[r.MeritFromIndex].EarnedPerMonth = r.Pops[r.MeritFromIndex].LastEarnedPerMonth = new MoneyPerMonth(10);
        r.Pops[r.MerchantPopIndex].EarnedPerMonth = r.Pops[r.MerchantPopIndex].LastEarnedPerMonth = new MoneyPerMonth(merchantSize > 0 ? 100 : 0);
        MerchantFlowTests.HouseholdsBuy(r, 100);
        r.Pops[r.ArtisanPopIndex].EarnedPerMonth = r.Pops[r.ArtisanPopIndex].LastEarnedPerMonth = new MoneyPerMonth(artisanSize > 0 ? 100 : 0);   // 0 人の職人は誰も稼いでいない
        r.Pops[r.MeritToIndex].EarnedPerMonth = r.Pops[r.MeritToIndex].LastEarnedPerMonth = new MoneyPerMonth(1000);
        w.Coef.CapitalRiseRatePerQuarter = new RatePerQuarter(0);   // 入った商人が同じ回に資本家へ昇る分を外す
        return (w, r);
    }

    /// <summary>T1：空の商人（頭数 0・入れば受ける取り分 100・借り 0）へ、工場労働者の持ち金に依らず同じ人数が入る（貯蓄 0 でも 400 でも）。</summary>
    [Theory]
    [InlineData(400)]
    [InlineData(0)]
    public void 荷の借りが無ければ空の商人へ持ち金に依らず入る(double workerSav)
    {
        var (w, r) = Craft(0, workerSav);
        Assert.True(Instruments.MerchLocks(r).MerchantEmpty, "商人が空でない（盤面の前提が崩れた）");
        Meritocracy.Step(w, w.Coef);
        double after = r.Pops[r.MerchantPopIndex].Size;
        Assert.True(System.Math.Abs(after - Hand) <= 1e-8, $"空の商人への入り {after:R} ≠ 手の {Hand}");
    }

    /// <summary>T2：商人がほぼ居ない（10 億分の 1）州に荷の借りが残る時は、立て替える持ち金が在る分だけ入る：持ち金 0 なら 0・工場労働者の持ち金の和（400）と同じ額の借りなら手の数の半分。ちょうど 0 人の州には借りが残らない（州の人が継ぐ）。</summary>
    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(400, 0.5)]
    public void 荷の借りが残る商人へは立て替えられる分だけ入る(double workerSav, double part)
    {
        var (w, r) = Craft(1e-9, workerSav);
        r.Pops[r.MerchantPopIndex].Debt = new MoneyStock(400); var g = r.Markets[0]; g.Stock = 8; g.Price = 100; g.MerchantShare = new Share(0.5);   // 店に商人の荷 400＝借りを覆う（覆わなければ、同じ社会移動の最後に、入った人も同じ割りで破産する＝MerchantBankruptcyTests）
        Meritocracy.Step(w, w.Coef);
        double after = r.Pops[r.MerchantPopIndex].Size;
        Assert.True(System.Math.Abs(after - part * Hand) <= 1e-8, $"商人への入り {after:R} ≠ 手の {part * Hand}");
    }

    /// <summary>T4：空の専門職（① の行き先）は、注文が無ければ開かない（注文が在れば開く＝<see cref="ProfessionEntryTests"/>）。空の職人は 1 人目からだけ開く（元手の条件なし＝<see cref="ArtisanEntryTests"/>）＝商人のように工場労働者の人数では入らない。対照：同じ盤面で商人は入る。</summary>
    [Fact]
    public void 注文の無い専門職の空の行き先は開かず職人は1人目からだけ開く()
    {
        double Art(out double merit, out double merch)
        {
            var (w, r) = Craft(0, 400, artisanSize: 0, meritToSize: 0);
            foreach (var x in w.Regions) if (!ReferenceEquals(x, r) && x.ArtisanPopIndex >= 0) { var a = x.Pops[x.ArtisanPopIndex]; a.LastEarnedPerMonth = new MoneyPerMonth(20 * a.Size); }   // 国の職人の平均＝1 人 20（商人と同じ魅力）
            SocialBoards.Open(r, r.MeritToIndex, 0); w.Coef.UpperFallRatePerQuarter = new RatePerQuarter(0);   // 上の層から落ちる人は、専門職でなく職人へ入る（学識が要る）＝ここでは止める
            SocialBoards.Quarter(w);
            merit = r.Pops[r.MeritToIndex].Size; merch = r.Pops[r.MerchantPopIndex].Size;
            return r.Pops[r.ArtisanPopIndex].Size;
        }
        double a1 = Art(out double m1, out double c1);
        Assert.InRange(a1, 1e-9, 0.01);   // 千人の単位＝10 人まで。工場労働者 10（千人）の 2% なら 0.2
        Assert.Equal(0.0, m1);
        Assert.True(c1 > 1e-6, $"対照が効かない（商人に入りが無い）：{c1}");
    }
}
