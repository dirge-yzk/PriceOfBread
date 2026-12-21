# (2100) c313ds 使い捨ての木に数えのフックを同じ行の後ろへ足す（行を足さない＝呼び手の行の鍵を動かさない）。(2086) c309ds の写しを基線と線の 2 つの形へ。
#   呼び方：python -I -X utf8 diag_patch.py <木> base|line（line は apply_ds.py new の後に当てる）・DsDiag.cs.txt と DsDiagProbeTests.cs.txt を写す
import sys, os, shutil
tree, mode = sys.argv[1], sys.argv[2]
S = os.path.dirname(os.path.abspath(__file__))
T = os.path.join(tree, 'PriceOfBread.SimCore', 'Transport.cs')
I = os.path.join(tree, 'PriceOfBread.SimCore', 'InternationalMarket.cs')
C = os.path.join(tree, 'PriceOfBread.SimCore', 'CapitalMarket.cs')
PAY = b'        PaySales(buyer is null ? (w, null) : (w, [buyer]), r, g, pay, w, cat, routeFile: routeFile, routeLine: routeLine);'
PAYN = b'        double dsMv = PaySales(buyer is null ? (w, null) : (w, [buyer]), r, g, pay, w, cat, routeFile: routeFile, routeLine: routeLine); DsDiag.M(r, routeFile, routeLine, pay, dsMv);'
H = b'double moved = World.Transfer(from, (w, pops, heldSum > 1e-9 ? held : null), amount, cat, routeFile: routeFile, routeLine: routeLine);'
HN = b'DsDiag.H(heldSum, amount); ' + H
if mode == 'line':
    R = [
     (I, b'if (m.Price <= 0) return 0;', b'bool ds119 = m.Stock <= 1e-9 || m.Price <= 1e-9; if (m.Price <= 0) return 0;'),
     (I, b'if (buy <= 0) return 0;', b'if (buy <= 0) return 0; DsDiag.P(routeFile, routeLine, ds119, buy <= 1e-9, m.Price <= 1e-9, buy, pay);'),
     (T, b'if (gapUnits <= 0) return 0;', b'DsDiag.G131(gapUnits); if (gapUnits <= 0) return 0;'),
     (T, b'if (buy <= 0) continue;', b'if (buy <= 0) continue; DsDiag.G189(buy, buy * c.TransportCapPerUnit * mult);'),
     (T, b'if (!(got[k] > 0)) continue;', b'DsDiag.G270(got[k]); if (!(got[k] > 0)) continue;'),
     (T, b'if (!(got > 0)) return 0;', b'DsDiag.G322(got); if (!(got > 0)) return 0;'),
    ]
elif mode == 'base':
    R = [
     (I, b'if (buy <= 1e-9) return 0;', b'if (buy <= 1e-9) return 0; DsDiag.P(routeFile, routeLine, false, false, m.Price <= 1e-9, buy, pay);'),
    ]
else: sys.exit('形が不明：' + mode)
R += [(I, PAY, PAYN), (C, H, HN)]
for p, a, b in R:
    s = open(p, 'rb').read()
    if s.count(a) != 1: sys.exit(f'当たりが 1 つでない {a}')
    open(p, 'wb').write(s.replace(a, b)); print('ok', a.decode()[:60])
shutil.copy(os.path.join(S, 'DsDiag.cs.txt'), os.path.join(tree, 'PriceOfBread.SimCore', 'DsDiag.cs'))
shutil.copy(os.path.join(S, 'DsDiagProbeTests.cs.txt'), os.path.join(tree, 'PriceOfBread.Tests', 'DsDiagProbeTests.cs'))
print('copied')
