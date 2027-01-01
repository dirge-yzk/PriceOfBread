using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1831) 線 c247wg：清算の楔 wedge（関税＋穀物法×CornLawImportPenalty）の下界の道 Math.Min(wedge, 0.0)（BilateralMarket.cs の lbMul・a1Lb）と uP＝min(unitA, lp) を、手で並べた売り手の盤面で守る。
/// 読み（事前登録 m1831）：wedge＜0 なら Min は wedge そのもの＝外しても同じ。Min が効くのは wedge＞0（自国の売り手の楔は 0＝下界を baseMul で止めないと最安の自国の売り手を飛ばす）。
/// 負の楔の道（外国の売り手の着値を下げる）は Min(wedge,0.0) を 0.0 へ畳む変異で赤にする。
/// 期待は試験の中で手で置く：成約の相手（売り手の州の輸出）と、前提（下界と着値の大小）を価格と係数から組む。エンジンの清算の関数は呼ばない（Market.Step を回すだけ）。
/// 突然変異：M1 lbMul の Min を外す→W1 赤／M1b lbMul の Min(wedge,0.0) を 0.0 へ→W2 赤／M2 a1Lb の Min を外す→等価（外側が Math.Min(1.0,a1Lb)・運賃の上乗せ≧0）。</summary>
[Collection("Instruments")]
public class ClearingWedgeNonNegativeTests
{
    private sealed record Bd(MultiNationSim Sim, int G, Region Buyer, Region Own, Region Foreign, double Wp, int BuyerNation);

    /// <summary>buyerNation 側の買い手 1 州・同じ国の売り手 Own（価格 ownF×世界の値段）・もう一方の国の売り手 Foreign（価格 forF×世界の値段）。他は売らず買わない。</summary>
    private static Bd Make(bool staple, int buyerNation, double ownF, double forF, double buyF, Action<Coefficients>? coef = null)
    {
        var (sim, g, _, _) = ClearingScopeTests.Board(2, c => { coef?.Invoke(c); }, staple: staple);
        ClearingScopeTests.SetCalendar(sim, 1800, 1);
        double wp = sim.Market.Price[g];
        var own = sim.Nations[buyerNation].World; var oth = sim.Nations[1 - buyerNation].World;
        var ports = own.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial).ToList();
        var fports = oth.Regions.Where(r => r.IsPort && r.Tier != RegionTier.Colonial).ToList();
        var buyer = own.Regions.First(r => r.Tier != RegionTier.Colonial && !ports.Contains(r));
        var ownS = ports[0]; var forS = fports[0];
        foreach (var n in sim.Nations)
            foreach (var r in n.World.Regions)
            {
                r.LastTradePotential = 0;
                foreach (var mk in r.Markets) if (!ReferenceEquals(mk, r.Markets[g])) { mk.LastDemand = 0; mk.TargetStock = 0; mk.LastProduced = 0; mk.Stock = 0; }
                var m = r.Markets[g];
                m.LastExport = 0; m.LastImport = 0; m.PrevImport = 0; m.PrevExport = 0; m.LastShortage = 0;
                if (ReferenceEquals(r, ownS) || ReferenceEquals(r, forS))
                { m.Price = (ReferenceEquals(r, ownS) ? ownF : forF) * wp; m.Stock = 1e6; m.TargetStock = 10; m.LastDemand = 10; m.LastProduced = 1e5; }
                else if (ReferenceEquals(r, buyer)) { m.Price = buyF * wp; m.Stock = 0; m.TargetStock = 50; m.LastDemand = 500; m.LastProduced = 0; }
                else { m.Price = wp; m.Stock = 0; m.TargetStock = 0; m.LastDemand = 0; m.LastProduced = 0; }
            }
        return new Bd(sim, g, buyer, ownS, forS, wp, buyerNation);
    }

    private static void Clear(Bd b) => b.Sim.Market.Step(b.Sim.Nations, b.Sim.Coef, firstClearingOfQuarter: true);

    [Fact]
    public void W1_正の関税でも自国の最安の売り手を飛ばさない()
    {
        var b = Make(false, buyerNation: 1, ownF: 0.6, forF: 0.9, buyF: 1.0);
        var w = b.Sim.Nations[1].World; w.Tariff = 0.8;   // (2190) で関税 1.0 から置き直した値。理由だった自国の売り手の届きの因子は (2233) で消えた＝0.8 のままでよい
        double tar = InternationalMarket.TariffRate(w, b.Sim.Coef);
        double bm = 1 + b.Sim.Coef.TransportMargin;
        double lp = b.Buyer.Markets[b.G].Price;
        Assert.True(tar > 0, $"正の関税が現れていない（前提の破れ）{tar}");
        Assert.True(0.6 * b.Wp * bm < lp, "自国の売り手の下界が買い手の値段以上（前提の破れ）");
        Assert.True(0.6 * b.Wp * (bm + tar) >= lp, $"外した形（lbMul＝baseMul＋wedge）でも飛ばされない盤面（変異を見分けない）{tar}");
        Clear(b);
        Assert.True(b.Buyer.Markets[b.G].LastImport > 1e-9, $"買い手が成約していない tar={tar} lp={lp} wp={b.Wp} own={b.Own.Markets[b.G].LastExport} for={b.Foreign.Markets[b.G].LastExport}");
        Assert.True(b.Own.Markets[b.G].LastExport > 1e-9, "自国の最安の売り手と成約していない");
        Assert.Equal(0.0, b.Foreign.Markets[b.G].LastExport);
    }

    [Fact]
    public void W2_負の楔で外国の売り手の下界は下がり最良になる()
    {
        var b = Make(true, buyerNation: 0, ownF: 0.6, forF: 0.8, buyF: 1.0, c => c.CornLawImportPenalty = -0.9);
        b.Sim.Nations[0].World.CornLaws = ReformLevel.Full;
        double tar = Math.Max(0, InternationalMarket.TariffRate(b.Sim.Nations[0].World, b.Sim.Coef));
        double wedge = tar + InternationalMarket.CornFactor(ReformLevel.Full) * b.Sim.Coef.CornLawImportPenalty;
        double bm = 1 + b.Sim.Coef.TransportMargin;
        Assert.True(wedge < 0, $"負の楔が現れていない（前提の破れ）{wedge}");
        Assert.True(0.8 * b.Wp * (bm + wedge) < 0.6 * b.Wp * bm, "外国の売り手が着値で最安にならない（前提の破れ）");
        Assert.True(0.8 * b.Wp * bm >= 0.6 * b.Wp * bm, "0 へ畳んだ形でも外国の売り手が最良（変異を見分けない）");
        Clear(b);
        Assert.True(b.Buyer.Markets[b.G].LastImport > 1e-9, "買い手が成約していない");
        Assert.True(b.Foreign.Markets[b.G].LastExport > 1e-9, "着値が最安の外国の売り手と成約していない");
        Assert.Equal(0.0, b.Own.Markets[b.G].LastExport);
    }

    [Fact]
    public void W3_売り手の価格が買い手の値段を超えても需要は買い手の値段で読む()
    {
        // 売り手 F の価格 0.6 が買い手の値段 0.5 より高い（楔 −0.9 で着値は lp 未満）＝unitA＝F の価格＞lp。需要の倍率は min(unitA, lp)＝lp の側で読む。
        var b = Make(true, buyerNation: 0, ownF: 3.0, forF: 0.6, buyF: 0.5, c => c.CornLawImportPenalty = -0.9);
        var w = b.Sim.Nations[0].World; w.CornLaws = ReformLevel.Full;
        var m = b.Buyer.Markets[b.G]; double lp = m.Price; double eps = b.Sim.Coef.PriceElasticity;
        double rpT = w.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel;
        Assert.True(0.6 * b.Wp > lp, "売り手の価格が lp 以下（前提の破れ）");
        Assert.True(rpT > 0.6 * b.Wp, "需要の倍率が unitA で 1 以下（変異を見分けない）");
        double xNeedLp = m.TargetStock + m.LastDemand * Math.Pow(rpT / lp, eps);
        double xNeedUnit = m.TargetStock + m.LastDemand * Math.Pow(rpT / (0.6 * b.Wp), eps);
        Clear(b);
        double got = m.LastImport;
        Assert.True(got > 1e-9, "買い手が成約していない");
        Assert.True(b.Foreign.Markets[b.G].LastExport > 1e-9, "F と成約していない");
        Assert.True(Math.Abs(xNeedLp - got) < Math.Abs(xNeedUnit - got), $"買った量が lp の需要に近くない lp={xNeedLp} unitA={xNeedUnit} got={got}");
    }
    [Fact]
    public void W4_負の楔で門を通り成約しない行はClearFailLpの印を残し二回目の清算でも成約しない()
    {
        // 先頭の売り手 Own 0.5wp・外国 F 0.9wp・買い手 lp 0.8wp・楔 −0.9。買い手の生産 P は、畳んだ形（楔を 0 へ）の上界 TS＋D×(rpT÷uMin)^ε−P が 0 以下になる大きさ。
        // 基線の下界は bm−0.9 で uMin が小さく門を通り、成約の単価 lp では需要が P で埋まるので成約せず :1177 で ClearFailLp＝lp の印が付く。畳んだ形（M4）は門で飛ばし印が付かない。
        var b = Make(true, buyerNation: 0, ownF: 0.5, forF: 0.9, buyF: 0.8, c => c.CornLawImportPenalty = -0.9);
        var w = b.Sim.Nations[0].World; w.CornLaws = ReformLevel.Full;
        var m = b.Buyer.Markets[b.G]; double lp = m.Price; double eps = b.Sim.Coef.PriceElasticity;
        double tar = Math.Max(0, InternationalMarket.TariffRate(w, b.Sim.Coef));
        double wedge = tar + InternationalMarket.CornFactor(ReformLevel.Full) * b.Sim.Coef.CornLawImportPenalty;
        double bm = 1 + b.Sim.Coef.TransportMargin;
        double rpT = w.Region.GoodOf(b.G)!.RefPrice * b.Buyer.PriceLevel;
        Assert.True(wedge < 0, $"負の楔が現れていない（前提の破れ）{wedge}");
        Assert.True(0.9 * b.Wp * (bm + wedge) < lp, "外国の売り手の着値が lp 未満でない（前提の破れ）");
        double uMut = Math.Min(lp, 0.5 * b.Wp * Math.Min(1.0, bm));
        double uBase = Math.Min(lp, 0.5 * b.Wp * Math.Min(1.0, bm + wedge));
        double needMut = m.TargetStock + m.LastDemand * Math.Pow(rpT / uMut, eps);
        double needBase = m.TargetStock + m.LastDemand * Math.Pow(rpT / uBase, eps);
        double needLp = m.TargetStock + m.LastDemand * Math.Pow(rpT / lp, eps);
        Assert.True(needBase > needMut && needMut >= needLp, "畳んだ形の上界が基線の上界より小さくない（前提の破れ）");
        var prods = b.Buyer.Producers.Where(pr => pr.GoodId == b.G).ToList();
        Assert.NotEmpty(prods);
        foreach (var pr in b.Buyer.Producers) pr.Output = 0;
        foreach (var pr in prods) pr.Output = needMut * 1.01 / prods.Count;   // 供給の見込み（写しの無い生産者は今の産出のまま）の和＝P
        m.LastProduced = needMut * 1.01;   // 畳んだ形の上界は 0 以下・成約の単価（lp 以下）の需要も P 以下
        Assert.True(m.LastProduced >= needMut && m.LastProduced < needBase, $"P が上界の差の間にない（前提の破れ）mut={needMut} base={needBase} lp={needLp} P={m.LastProduced}");
        Assert.Equal(0.0, m.ClearFailLp);
        b.Sim.Market.StepHold(b.Sim.Nations, b.Sim.Coef, firstClearingOfQuarter: true);   // (2438) 清算だけを続けて 2 回見る盤＝間に値段を歩かせない（清算の終わりの歩は PriceAfterClearingTests が見る）
        Assert.True(m.LastImport == 0.0, $"imp={m.LastImport} mut={needMut} base={needBase} lp={needLp} P={m.LastProduced} own={b.Own.Markets[b.G].LastExport} for={b.Foreign.Markets[b.G].LastExport}");
        Assert.Equal(0.0, b.Foreign.Markets[b.G].LastExport);
        Assert.Equal(0.0, b.Own.Markets[b.G].LastExport);
        Assert.Equal(lp, m.ClearFailLp);
        m.LastShortage = 1;
        b.Sim.Market.Step(b.Sim.Nations, b.Sim.Coef, firstClearingOfQuarter: false);
        Assert.Equal(0.0, m.LastImport);
        Assert.Equal(0.0, b.Own.Markets[b.G].LastExport);
        Assert.Equal(0.0, b.Foreign.Markets[b.G].LastExport);
    }
}
