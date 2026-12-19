# (2086) c309ds 使い捨ての木に数えのフックを同じ行の後ろへ足す（行を足さない＝呼び手の行の鍵を動かさない）。新しい形（apply_ds.py new）の後に当てる。
#   呼び方：python -I -X utf8 diag_patch.py <木>
import sys, os
tree = sys.argv[1]
T = os.path.join(tree, 'PriceOfBread.SimCore', 'Transport.cs')
I = os.path.join(tree, 'PriceOfBread.SimCore', 'InternationalMarket.cs')
R = [
 (I, b'if (m.Price <= 0) return 0;', b'bool dsOld = m.Stock <= 1e-9 || m.Price <= 1e-9; if (m.Price <= 0) return 0;'),
 (I, b'if (buy <= 0) return 0;', b'if (buy <= 0) return 0; DsDiag.P(routeFile, routeLine, dsOld || buy <= 1e-9, m.Price <= 1e-9, buy, pay);'),
 (T, b'if (gapUnits <= 0) return 0;', b'DsDiag.G131(gapUnits); if (gapUnits <= 0) return 0;'),
 (T, b'if (buy <= 0) continue;', b'if (buy <= 0) continue; DsDiag.G189(buy, buy * c.TransportCapPerUnit * mult);'),
 (T, b'if (!(got[k] > 0)) continue;', b'DsDiag.G270(got[k]); if (!(got[k] > 0)) continue;'),
 (T, b'if (!(got > 0)) return 0;', b'DsDiag.G322(got); if (!(got > 0)) return 0;'),
]
for p, a, b in R:
    s = open(p, 'rb').read()
    if s.count(a) != 1: sys.exit(f'当たりが 1 つでない {a}')
    open(p, 'wb').write(s.replace(a, b)); print('ok', a.decode())
