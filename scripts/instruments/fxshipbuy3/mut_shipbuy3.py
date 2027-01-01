"""fx/shipbuy3 突然変異の台本（海の荷を両端のどちらの国の船でも運べるようにし、海の運賃を運んだ国の船主へ渡す）。
使い方：python -I -X utf8 mut_shipbuy3.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 d1,d2,s3] ／ 番号の代わりに check＝宛て先だけを見る。
d＝この線の壊し・e＝main の陸の残りの線を載せ直した所の壊し（枝 fx/shipbuy5）。ほかは fxfreightcost の表（その中で fxshipstack の表も読む）をそのまま読み、この線で字か意味の変わった物だけ下の FIX で替える。GONE＝外した 5 件のうち、宛て先の機構が消えた 4 件（s15 と c14＝〈相手の国の船だけが尽きた荷〉の分け・c15＝船の余る売り手を選びから外す形・c16＝計器へ〈自分の国の分だけ〉を渡す形：国をまたぐ荷が通らないのは両方の国の船が尽きた時だけになり、分ける物が無い）。走らせ方・対照・当たりの決まりは同じ物を使う。"""
import os, types
HERE = os.path.dirname(os.path.abspath(__file__)); P = os.path.join(HERE, '..', 'fxfreightcost', 'mut_freightcost.py'); SRC = open(P, encoding='utf-8').read(); MARK = "\nif __name__ == '__main__':"; assert SRC.count(MARK) == 1
q = types.ModuleType('mut_freightcost'); q.__file__ = P; exec(compile(SRC.split(MARK)[0], 'mut_freightcost.py', 'exec'), q.__dict__); m, B, MUT = q.m, q.B, q.MUT
for k in ('s15', 'c14', 'c15', 'c16', 'k15'): del MUT[k]   # k15＝凍った港の残りの印 −1 を 0 にする壊し。SeaPair が凍った港を先に見るので世界の結果は変わらない（印を読むのは計器の内訳の欄だけ）。凍った港の働きは d2 が見る
ONE = 'if (poolS == poolT || !SeaOpen(seaLeft[poolS], Ws)) { useT += useS; useS = 0; }'; SWEEP = 'SeaPair(seaLeft, nn, poolT, tr[sellers[candS[k]].Node].pool, Ws)) continue;'; FAIL = 'if (!dealtRow && !(cutQ > 0)) m.ClearFailLp = lp;'
ROW = '                if (cutOwn > 0)\n                {   // 買い手の側'; KB = 'Math.Min((wantStock - m.Stock + landQ) / cutQ, (budget[t] + landPay) / cutPay)'
def fix(k, w, ed): MUT[k] = (MUT[k][0], w or MUT[k][1], B, ed)
fix('s2', '', [(ONE, 'if (poolS == poolT) useS = 0; else if (!SeaOpen(seaLeft[poolS], Ws)) { useT += useS; useS = 0; }')])
fix('s3', '', [(' seaLeft[poolS] = SeaLeft(seaLeft[poolS], useS, qA); }', ' }')])
fix('s4', '', [(SWEEP, SWEEP.replace(')) continue;', ') || candS[k] != bestA) continue;'))])
fix('s5', '', [('                    if (shipOut)\n', '                    if (shipOut && !gone)\n')])
fix('a5', '', [('double hQ = q * ks.SeaKm(pn, t, rowBase + pn);', 'double hQ = 0 * q * ks.SeaKm(pn, t, rowBase + pn);')])
fix('a6', '', [('wC = kB * cutOwn * Ws, hC', 'wC = kB * cutOwn * Ws * potW, hC')])
fix('c2', '', [('wS = kS * seaOwnW[s], hS', 'wS = kS * seaWantW[s], hS')])
fix('c7', '', [('if (!(seaOwnW[s] > 0)) continue;', 'if (thin || !(seaOwnW[s] > 0)) continue;')])
fix('c8', 'S22_ S24_', [(ROW, ROW.replace('if (cutOwn', 'if (!thin && cutOwn'))])
fix('c10', '', [(FAIL, 'if (!dealtRow) m.ClearFailLp = lp;')])
fix('c11', '', [(FAIL, 'if (dealtRow) m.ClearFailLp = lp;')])
NEW = [
 ('両端の国の船が両方とも要る形へ戻す', 'S3_ S17_ S26_', B, [('(SeaOpen(left[a], weight) || SeaOpen(left[b], weight))', '(SeaOpen(left[a], weight) && SeaOpen(left[b], weight))')]),
 ('凍った港を見ない', 'H2_ B3_', B, [('=> a != ice && b != ice && (SeaOpen(', '=> (SeaOpen(')]),
 ('売り手の国だけが運ぶ時に、自分の端の分しか引かない', 'S3_', B, [('{ useS += useT; useT = 0; }', '{ useT = 0; }')]),
 ('買い手の国だけが運ぶ時に、自分の端の分しか引かない', 'S3_', B, [(ONE, 'if (poolS == poolT) { useT += useS; useS = 0; } else if (!SeaOpen(seaLeft[poolS], Ws)) { useS = 0; }')]),
 ('途中で尽きても引く端を決め直さない', 'S3_ S4_', B, [('if (!gone && !shipOut) { keepBest = true; continue; }', 'if (!gone) { keepBest = true; continue; }')]),
 ('尽きた時に、成約した売り手の国の組だけで外すかを決める', 'S27_', B, [(SWEEP, 'SeaPair(seaLeft, nn, poolT, poolS, Ws)) continue;')]),
 ('買い手の側を、まだ足りない分に縮めない', 'T1_船の無い T7_', B, [('Math.Max(0, Math.Min(1.0, ' + KB + '))', '1.0')]),
 ('縮めを予算抜きで決める', 'T7_', B, [(KB, '(wantStock - m.Stock + landQ) / cutQ')]),
 ('陸で代えた分まで買い手の側から引く', 'B2_ B3_', B, [('else if (cutQ > 0) { landQ += qA;', 'else if (cutQ < 0) { landQ += qA;')]),
 ('海の運賃を世界の袋へ戻す', 'S28_', B, [('                    if (useSum > 0)\n', '                    if (useSum < 0)\n')]),
 ('受け手の居ない国の門を外す', 'S29_', B, [('if (shipOwners[siA] is null) freightPool += fS; else shipRecv[siA] += fS;', 'shipRecv[siA] += fS;')]),
 ('立て終えた行で、船の残る国の売り手まで飛ばす', 'T8_', B, [('if (cutFull && !SeaPair(seaLeft, nn, poolT, trL[sn].pool, Ws) && !LandLinked(sn, t))', 'if (cutFull && !LandLinked(sn, t))')]),
 ('運賃を、引いた時間でなく両端で半分ずつ配る', 'S28_', B, [('byT = useSum > 0 ? useT / useSum : 0.0;', 'byT = useSum > 0 ? siA == ni ? 1.0 : 0.5 : 0.0;')]),
 ('計器の海の残りを、いつも両端から半分ずつ引く', 'S3_ S26_', 'PriceOfBread.SimCore/Instruments/InstrumentsCapskip.cs', [('if (Empty(seller)) { tB += tS; tS = 0; } else if (Empty(buyer)) { tS += tB; tB = 0; }', '')]),
 ('どちらも凍った荷を、売り手の側に立てない', 'H2c_', B, [('if (iceP || !iceT) { seaOwnW', 'if (!iceT) { seaOwnW')]),
 ('凍った売り手の荷を、凍っていない買い手の側にも立てる', 'H2_ H2b_ H3b_', B, [('if (iceT || !iceP) { cutOwn += q;', '{ cutOwn += q;')]),
 ('凍った買い手の荷を、凍っていない売り手の側にも立てる', 'H2b_ H3b_', B, [('if (iceP || !iceT) { seaOwnW[ps] += q;', '{ seaOwnW[ps] += q;')]),
]
# e＝main の線 c387lr（陸へ替えた荷・氷の解けた州・海の危険は海の道だけ）を、国の船の形へ載せ直した所の壊し（宛て先の組は LandRestTests）
BACK = 'if (candR[bestPos] == RoadLandFromSea) { backQ += qA;'; RL, RP = 'if (hostileRow && road2 == RoadSea)', 'if (hostileRow && proad == RoadSea)'
LAND = [
 ('陸へ替えた荷を欲しい量から 2 度引く', 'L1_ L7_', B, [('(m.Stock - backQ)', 'm.Stock')]),
 ('陸へ替えた荷の払いを予算から 2 度引く', 'L5_', B, [('(budget[t] + backPay - cutPay) / unitP', '(budget[t] - cutPay) / unitP'), ('!(budget[t] + backPay - cutPay > 0)', '!(budget[t] - cutPay > 0)')]),
 ('氷の解けた州を、今の四半期の凍りで見る', 'T1T2_ T3_', B, [('(clearingQuarter + Calendar.QuartersPerYear - 1) % Calendar.QuartersPerYear)', 'clearingQuarter % Calendar.QuartersPerYear)')]),
 ('いつも起こす', 'T4_', B, [('|| thaw[t];', '|| true;')]),
 ('氷で起きた番の行の陸の倍を番の数のままにする', 'T3_', B, [('if (inTurn && !wakeThr) potW = idleN;', 'if (inTurn && (!wakeThr || thaw[t])) potW = idleN;')]),
 ('初めから陸の組に海の危険を掛ける', 'R1_', B, [(RL, 'if (hostileRow)'), (RP, 'if (hostileRow)'), ('if (risk2 > 0 && LandFare', 'if (road2 == RoadSea && risk2 > 0 && LandFare'), ('if (prisk > 0 && LandFare', 'if (proad == RoadSea && prisk > 0 && LandFare')]),
 ('海から陸へ替えた荷に海の危険を掛ける', 'R2_', B, [('{ road2 = RoadLandFromSea; km2 = km2L; fac2 = fac2L;', '{ road2 = RoadLandFromSea; km2 = km2L; fac2 = fac2L + risk2 + bb2;')]),
 ('成約の途中で陸へ替えた荷に海の危険を掛ける', 'R5_', B, [('candK![k] = km3; candF![k] = fac3;', 'fac3 += hostileRow ? PairRisk(sn3, t) : 0.0; candK![k] = km3; candF![k] = fac3;')]),
 ('海の道からも危険を外す', 'R3_ R6_', B, [(RL, 'if (hostileRow && road2 == RoadLandFromSea)'), (RP, 'if (hostileRow && proad == RoadLandFromSea)')]),
 ('危険を見て道を選び直さない', 'R4_ R6_', B, [('&& fac2R < fac2)', '&& fac2R < 0)'), ('&& pfacR < pfac)', '&& pfacR < 0)')]),
 ('後回しの充填の側だけ道を選び直さない', 'G1_', B, [('&& pfacR < pfac)', '&& pfacR < 0)')]),
]
MUT.update({f'd{i}': r for i, r in enumerate(NEW, 1)}); MUT.update({f'e{i}': r for i, r in enumerate(LAND, 1)}); m.CLS = (*m.CLS, 'CapSkipSellerPotentialTests', 'LandRestTests')
if __name__ == '__main__': exec(compile(MARK + q.SRC.split(MARK)[1], 'mut_shipstack.py', 'exec'), {**m.__dict__, '__name__': '__main__'})
