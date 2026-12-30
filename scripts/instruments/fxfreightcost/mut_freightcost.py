"""fx/freightcost 突然変異の台本（段 1＝船と港が数える海の荷を、四半期の清算の平均の実の荷にする）。
使い方：python -I -X utf8 mut_freightcost.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 c1,c2,s3] ／ 番号の代わりに check＝宛て先だけを見る。
c＝この線の壊し 17 件。ほかの 76 件は fxshipstack の表をそのまま読み、この線で字か意味の変わった 8 件だけ下の FIX で替える（s7 は予定の盤だけ＝番の行の荷が 1 倍になり、S10 の盤〔船が足りる〕ではこの壊しも 1 を返す。後の財だけが半分切られる盤が見る・a6 と a7＝〈順番待ちの倍を落とす〉は、倍を戻す壊しへ・a5 は売り手の側の km を落とす壊しへ・s12 と s14 と k25 は字だけ・s15 は赤になる盤を足しただけ）。走らせ方・対照・当たりの決まりは fxshipstack の台本と同じ物を使う。"""
import os, sys, types
HERE = os.path.dirname(os.path.abspath(__file__)); P = os.path.join(HERE, '..', 'fxshipstack', 'mut_shipstack.py'); SRC = open(P, encoding='utf-8').read(); MARK = "\nif __name__ == '__main__':"; assert SRC.count(MARK) == 1
m = types.ModuleType('mut_shipstack'); m.__file__ = P; exec(compile(SRC.split(MARK)[0], 'mut_shipstack.py', 'exec'), m.__dict__); B = m.B; MUT = m.MUT
OWN = 'seaOwnH[ps] += q * ks.SeaKm(pn, t, rowBase + pn);'; SEA = 'double wSea = qA * Ws;'; WC = 'double wC = q * Ws, hC = wC * kmP * 0.5;'; MEAN = 'k <= 1 ? x : mean + (x - mean) / k;'; FAIL = 'if (!dealtRow && !(wantSellQ + wantBuyQ > 0)) m.ClearFailLp = lp;'
CS = ' cutPot[nS] += wS; cutHaul[nS] += hS;'; PICK = '(needS && (rmSeen[k] & 1) == 0) || '; TAKE = 'if (needS && (rmSeen[pick] & 1) == 0)'
FIX = {
 's7': (m.MUT['s7'][0], 'S5_S6_ S11_', B, m.MUT['s7'][3]),
 's12': (m.MUT['s12'][0], 'S5_S6_ S9_', B, [(CS, '')]),
 's14': (m.MUT['s14'][0], 'S9b_', B, [(m.CB, m.MUT['s14'][3][0][1]), (CS, ' cutPot[nS] += hS / c.ShipSailKmPerMonth + wS * seaWait[nS] * c.ShipSailPortMonths * 0.5;'), (m.CT, 'cutTime = cutPot[t];')]),
 's15': ('相手の国の船だけが尽きた荷まで、売り手の側へ立てる', 'S17_ S18_ B2_ S25_ S26_', B, m.MUT['s15'][3]),
 'a5': ('通らなかった荷の km を落とす（売り手）', 'H25_', B, [(OWN, 'seaOwnH[ps] += 0 * q * ks.SeaKm(pn, t, rowBase + pn);')]),
 'a6': ('順番待ちの倍を戻す（買い手の通らなかった荷）', 'H25b_', B, [(WC, 'double wC = q * Ws * potW, hC = wC * kmP * 0.5;')]),
 'a7': ('順番待ちの倍を戻す（通った荷の運びだけ）', 'H25b_', B, [(m.HS, 'double hS = wSea * potW * seaKmA * 0.5;')]),
 'k25': ('船の海の潜在量を立てる', 'B1_', B, [(SEA, 'double wSea = qA * Wg;')]),
}
MUT.update(FIX)
NEW = [
 ('順番待ちの倍を戻す（通った荷）', 'S10_ S20_', B, [(SEA, 'double wSea = qA * Ws * potW;')]),
 ('順番待ちの倍を戻す（売り手の通らなかった荷）', 'H25b_', B, [('wS = kS * seaOwnW[s], hS', 'wS = kS * seaWantW[s], hS')]),
 ('陸の脚の倍まで落とす', 'S20_', B, [('double wA = qA * Wg * potW;', 'double wA = qA * Wg;')]),
 ('平均でなく最後の清算を書く', 'S21_', B, [(MEAN, 'x;')]),
 ('四半期の頭で書き直さない', 'S21_', B, [(MEAN, 'mean + (x - mean) / 3;')]),
 ('何回目かを渡さない（いつも 2 回目）', 'S21_', 'PriceOfBread.SimCore/InternationalMarket.cs', [('firstClearingOfQuarter ? 1 : clearingOfQuarter);', 'firstClearingOfQuarter ? 1 : 2);')]),
 ('2・3 回目の通らない荷を捨てる（売り手）', 'S22_ S24_', B, [('if (!(seaWant[s] > 0)) continue;', 'if (thin || !(seaWant[s] > 0)) continue;')]),
 ('2・3 回目の通らない荷を捨てる（買い手）', 'S22_ S25_', B, [('needB = !buyerSea && want - wantBuyQ > 0;', 'needB = !thin && !buyerSea && want - wantBuyQ > 0;')]),
 ('2・3 回目に通った荷を数えない', 'S21_ S22_', B, [(SEA, 'double wSea = thin ? 0.0 : qA * Ws;')]),
 ('船の訳で届かなかった行にも印を付ける', 'S23_', B, [(FAIL, 'if (!dealtRow) m.ClearFailLp = lp;')]),
 ('値段の訳で買わなかった行に印を付けない', '不足で起きたが成約しない行は', B, [(FAIL, 'if (dealtRow) m.ClearFailLp = lp;')]),
 ('見直しで同じ売り手を 2 度控える', 'S24_', B, [('for (int k = 0; k < seen; k++) if (sc.RmS[k] == s) return n; ', '')]),
 ('月の清算も律速率を書く', '月の清算も運べない荷を数え', B, [('if (!thin) tr[t].r.LastTradeThrottle', 'tr[t].r.LastTradeThrottle')]),
 ('買い手の側へ、売り手の国の船だけが尽きた荷まで立てる', 'B4_ S22_', B, [('needB = !buyerSea && want - wantBuyQ > 0;', 'needB = want - wantBuyQ > 0;')]),
 ('船の余る国の売り手を選びから外す（欲しい量を使わせない）', 'S26_', B, [(PICK, '(needS && (rmSeen[k] & 1) == 0 && !SeaOpen(seaLeft[tr[sellers[rmS[k]].Node].pool], Ws)) || '), (TAKE, 'if (needS && (rmSeen[pick] & 1) == 0 && !SeaOpen(seaLeft[tr[pn].pool], Ws))')]),
 ('計器の今までの列へ、自分の国の船が尽きた分だけを渡す', 'S26_', B, [('ls?.SellerCut(nS, wS, kS * seaWantW[s],', 'ls?.SellerCut(nS, wS, wS,')]),
 ('海の運びだけ平均にしない', 'S21_', B, [('MeanOf(tr[t].r.LastSeaHaul, seaHaulNew[t], clearingOfQuarter)', 'seaHaulNew[t]')]),
]
MUT.update({f'c{i}': r for i, r in enumerate(NEW, 1)}); m.CLS = (*m.CLS, 'TradeClearingTests')
if __name__ == '__main__': exec(compile(MARK + SRC.split(MARK)[1], 'mut_shipstack.py', 'exec'), {**m.__dict__, '__name__': '__main__'})
