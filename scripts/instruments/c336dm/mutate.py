# (2188) c336dm 突然変異を使い捨ての木に当てる（事前登録 m2188 [5]）。使い方: python -I -X utf8 mutate.py <木> <base|M0|M1|M2|M3|M3a|M4|M5|M6|M7>
import os, subprocess, sys
tree, mu = sys.argv[1], sys.argv[2]
TR, IM = 'PriceOfBread.SimCore/Transport.cs', 'PriceOfBread.SimCore/InternationalMarket.cs'
def sub(rel, a, c):
    p = os.path.join(tree, rel); s = open(p, 'rb').read().decode('utf-8')
    assert s.count(a) == 1, (rel, a, s.count(a)); open(p, 'wb').write(s.replace(a, c).encode('utf-8'))
NOTED = 'double noted = sumP <= 0 ? want : System.Math.Max(x, System.Math.Min(want, sav / sumP));'
REST = 'm.LastDemand += System.Math.Max(0, noted - req - natGot);'
PROC = 'Math.Min(want, Math.Max(0, buyer.Savings.Value) / m.Price)'
if mu == 'M0': subprocess.check_call(['git', '-C', tree, 'checkout', '-q', 'c09e5df1f', '--', TR, IM])   # 着手前の本体＝何もしない実装
elif mu == 'M1': sub(TR, NOTED, 'double noted = want;')
elif mu == 'M2': sub(TR, NOTED, 'double noted = x;')
elif mu == 'M3': sub(TR, NOTED, 'double noted = sumP <= 0 ? want : System.Math.Min(want, sav / sumP);'); sub(TR, REST, 'm.LastDemand += noted - req - natGot;')
elif mu == 'M3a': sub(TR, NOTED, 'double noted = sumP <= 0 ? want : System.Math.Min(want, sav / sumP);')
elif mu == 'M4': sub(TR, REST, 'm.LastDemand += System.Math.Max(0, noted - req);')
elif mu == 'M5': sub(IM, PROC, 'want')
elif mu == 'M6': sub(IM, PROC, 'Math.Min(m.Stock, Math.Min(want, Math.Max(0, buyer.Savings.Value) / m.Price))')
elif mu == 'M7': sub(TR, REST, 'm.LastDemand += System.Math.Max(0, noted - natGot);')
elif mu != 'base': raise SystemExit('知らない突然変異 ' + mu)
print('当てた', mu)
