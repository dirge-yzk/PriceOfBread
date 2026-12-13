# (1853) c253lb 突然変異（使い捨ての木に当てる）。使い方: python -I -X utf8 mut_lb.py <木> <mu1|mu2|mu3|none>
# 各突然変異は消した働きを 1 つだけ戻す。門ごとの赤と緑の表は measurements/m1853_20261214_prereg_lb.txt。
import sys
R, MU = sys.argv[1], sys.argv[2]
S = R + '/PriceOfBread.SimCore/'


def rp(p, old, new, count=1):
    t = open(p, 'rb').read().decode('utf-8')
    assert t.count(old) == count, (p, old[:70], t.count(old))
    open(p, 'wb').write(t.replace(old, new).encode('utf-8'))


if MU == 'mu1':   # 清算の軍需財に 1−Σ(緊張≥60 の相手の比重)（床 0.1）を掛け戻す＝旧の禁止の国の働き
    p = S + 'BilateralMarket.cs'
    rp(p, '            corn[i] = CornFactor(w0.CornLaws);\n',
       '            corn[i] = CornFactor(w0.CornLaws);\n'
       '            { double lost = 0; if (w0.Diplomacy is { } dd && w0.SelfPower is { } me) foreach (var pp in dd.Powers) if (pp != me && pp.Nation is not null && dd.Tension(me, pp) >= 60.0) lost += pp.TradeWeight; mutAcc[i] = Math.Clamp(1.0 - lost, 0.1, 1.0); }\n')
    rp(p, 'var corn = ClearScratch.Fit(ref sc.Corn, nn);', 'var corn = ClearScratch.Fit(ref sc.Corn, nn); var mutAcc = new double[nn];')
    rp(p, '            double Wg = Catalog.TransportWeight(g);\n',
       '            double Wg = Catalog.TransportWeight(g);\n            bool mutMil = g == Catalog.RifleId || g == Catalog.AmmunitionId || g == Catalog.ArtilleryId || g == Catalog.WarshipId;\n')
    rp(p, 'SellerReach(tr[t].access, tar[ni], c)', 'SellerReach(tr[t].access, tar[ni], c) * (mutMil ? mutAcc[ni] : 1.0)')
    rp(p, 'SellerReach(tr[snA].access, tar[siA], c)', 'SellerReach(tr[snA].access, tar[siA], c) * (mutMil ? mutAcc[siA] : 1.0)')
elif MU == 'mu2':   # 招聘の heads に旧の〈制限〉の段 ×(1−0.5) を掛け戻す
    rp(S + 'MultiNationSim.cs', 'pool * _coef.RecruitMaxFracOfSource.Value);', 'pool * _coef.RecruitMaxFracOfSource.Value) * (1.0 - 0.5);')
elif MU == 'mu3':   # 買い手の楔に同業組合の項 0.15×職人の自営レシピの割合を戻す（独占レントの欄に足す＝楔の和に入る）
    rp(S + 'EconomyStep.cs', '        return (stateMonop, distM, monRent, insure);',
       '        if (region.ArtisanPopIndex >= 0 && gi >= 0) { double tot = 0, art = 0; foreach (var pr in region.Producers) { if (pr.GoodId != gi || !(pr.Output > 0)) continue; tot += pr.Output; if (pr.LaborPopIndex == region.ArtisanPopIndex && pr.OwnerPopIndex == region.ArtisanPopIndex) art += pr.Output; } if (tot > Eps) monRent += 0.15 * PoliticalQuantities.Clamp01(art / tot); }\n'
       '        return (stateMonop, distM, monRent, insure);')
elif MU != 'none':
    raise SystemExit('unknown ' + MU)
print('applied', MU)
