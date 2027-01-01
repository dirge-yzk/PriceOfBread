"""fx/shiplux 突然変異の台本（船の代金と乗組の賃金を、払い手の贅沢の割り当てから月に 1 度だけ引く）。
使い方：python -I -X utf8 mut_shiplux.py <使い捨ての木（この枝の写し）> <出力の表> [番号の並び 例 m1,m5] ／ 番号の代わりに check＝宛て先だけを見る。
走らせ方・対照・当たりの決まりは fxshipstack の台本をそのまま使う（この線の表だけを回す・組は ShipLuxuryTests だけ）。"""
import os, sys, types
HERE = os.path.dirname(os.path.abspath(__file__)); P = os.path.join(HERE, '..', 'fxshipstack', 'mut_shipstack.py'); SRC = open(P, encoding='utf-8').read(); MARK = "\nif __name__ == '__main__':"; assert SRC.count(MARK) == 1
m = types.ModuleType('mut_shipstack'); m.__file__ = P; exec(compile(SRC.split(MARK)[0], 'mut_shipstack.py', 'exec'), m.__dict__)
S = 'PriceOfBread.SimCore/'; E, TR, SM, MO, LX, IL = (S + x + '.cs' for x in ('EconomyStep', 'Transport', 'Simulation', 'Model', 'LuxuryResidual', 'Instruments/InstrumentsLux'))
SUB = '- port - ship - needPaid'; PICK = 's = ip == shipPayer ? shipDue : 0'; SHARE = 'due * (Budget(w.Regions[i].Pops[p]) / held)'; GOT = 'Math.Min(m.LastRation.Of(o.Q[k]), o.Seen[k])'; PASS = 'ships?.Of(r), ports, shipDues[taxRi]);'
LOOP = 'for (int k = 0; k < o.Q.Length; k++) { var m = o.R.Markets[c.ShipGoodIds[k]];'
TAKE = 'double s = take * (Math.Max(0, p._savings.Value) / held); p._savings -= new MoneyStock(s);'
NEW = [
 ('船の項を引かない', 'D1と D3_', LX, [(SUB, '- port - needPaid')]),
 ('船の項を 2 度引く', 'D1と D3_', LX, [(SUB, '- port - ship - ship - needPaid')]),
 ('全ての層から引く', 'D2_ D13_', E, [(PICK, 's = shipDue')]),
 ('商人だけから引く（居ない州の投資家を忘れる）', 'D3_', E, [(PICK, 's = ip == region.MerchantPopIndex ? shipDue : 0')]),
 ('港の月割を船で上書きする', 'D3_', E, [('h = inv ? portMonth : 0, ' + PICK, 'h = inv && !(shipDue > 0) ? portMonth : 0, ' + PICK)]),
 ('払い手の人数で均等に割る', 'D5_ D8と', TR, [(SHARE, 'due / ShipPayers(w).Count')]),
 ('乗組の届いた割合を外す', 'D5_', TR, [('due += m.LastRation.Of(q) * m.Price; }\n        if (held == 0)', 'due += q * m.Price; }\n        if (held == 0)')]),
 ('船の届いた割合を外す', 'D6_ D8と', TR, [(GOT, 'Math.Min(o.Q[k], o.Seen[k])')]),
 ('港までの運賃を外す', 'D6_', TR, [(GOT + ' * (m.Price * (1.0 + o.Haul.Fr))', GOT + ' * m.Price')]),
 ('船の行を外す', 'D6_ D8と', TR, [('due += ' + GOT, 'due += 0 * ' + GOT)]),
 ('見込みの元の頭打ちを外す', 'D6_', TR, [(GOT, 'm.LastRation.Of(o.Q[k])')]),
 ('見込みの元に造船所を数えない（在庫だけ）', 'D6_', TR, [('q[i][k] = at[i][k] = x; tot += x;', 'q[i][k] = x; at[i][k] = r.Markets[g].Stock; tot += x;')]),
 ('0 割りの守りを外す', 'D10と', TR, [('        if (held == 0) return dues;\n', '')]),
 ('計器の列を 0 にする', 'D13_ D14_', IL, [('S(LuxShipDue, ship);', 'S(LuxShipDue, 0);')]),
 ('1 つ隣の州の分を渡す', 'D14_', SM, [(PASS, 'ships?.Of(r), ports, shipDues[(taxRi + 1) % shipDues.Length]);')]),
 ('月の歩が渡さない', 'D14_', SM, [(PASS, 'ships?.Of(r), ports);')]),
 ('払いで稼ぎも減らす（二重）', 'D8と', MO, [(TAKE, TAKE + ' p.EarnedPerMonth -= new MoneyPerMonth(s);')]),
 ('払いを均等にする', 'D8と', MO, [(TAKE, 'double s = take / payers.Count(x => x._savings.Value > 0) * (p._savings.Value > 0 ? 1 : 0); p._savings -= new MoneyStock(s);')]),
 ('払い手を投資家から選ぶ', 'D5_ D8と', TR, [('r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex;', 'r.InvestorPopIndex >= 0 ? r.InvestorPopIndex : r.MerchantPopIndex;')]),
 ('貯蓄の和を州の並びで足す', 'D7_', TR, [('held = Budget(ShipPayers(w));\n        foreach (var o in ships.Rows)', 'held = 0; foreach (var r0 in w.Regions) { int i0 = ShipPayerIndex(r0); if (i0 >= 0) held += Budget(r0.Pops[i0]); }\n        foreach (var o in ships.Rows)')]),
 ('1 つ目の船の財（帆船）だけを数える', 'D6_', TR, [(LOOP, LOOP.replace('k < o.Q.Length', 'k < 1'))]),
 ('汽船に帆船の値段を使う', 'D6_', TR, [(GOT + ' * (m.Price *', GOT + ' * (o.R.Markets[c.ShipGoodIds[0]].Price *')]),
 ('汽船の見込みの元を控えない', 'D6_', TR, [('q[i][k] = at[i][k] = x; tot += x;', 'q[i][k] = x; at[i][k] = k == 0 ? x : 0; tot += x;')]),
 ('実際に細った額の列に、引いた額をそのまま入れる', 'D15_', IL, [('S(LuxShipCut, unitCost > 0 ? LuxuryResidual.Allot(before + ship) - x : 0);', 'S(LuxShipCut, ship);')]),
]
m.MUT.clear(); m.MUT['n0'] = ('壊さない（対照）', '', '', []); m.MUT.update({f'm{i}': r for i, r in enumerate(NEW, 1)}); m.CLS = ('ShipLuxuryTests',)
if __name__ == '__main__': exec(compile(MARK + SRC.split(MARK)[1], 'mut_shipstack.py', 'exec'), {**m.__dict__, '__name__': '__main__'})
