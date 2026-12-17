# (1980) c284nv 突然変異の当て手：python -I -X utf8 mut.py <木> <名>（SelfPlay.cs の 1 か所を置き換える・見つからなければ止まる）。表は事前登録 measurements/m1980_20261217_prereg_nv.txt §3。
import sys, os
tree, name = sys.argv[1], sys.argv[2]
p = os.path.join(tree, 'PriceOfBread.SimCore', 'SelfPlay.cs')
s = open(p, 'rb').read().decode('utf-8')
LOST = "double lost = (w0 > NonSeatShareEps ? wvo / w0 : vo / m) - (w0 + d > NonSeatShareEps ? wvo / (w0 + d) : vo / m);"
DV = "dv = rg.Pops[pr.LaborPopIndex].Size * ((sh1 - sh0) * vB - lost) * rk;"
M = {
 'm1': (LOST, "double lost = 0.0;"),
 'm2': ("double sh0 = w0 > NonSeatShareEps ? a / w0 : 1.0 / m;", "double sh0 = w0 > NonSeatShareEps ? a / w0 : 0.0;"),
 'm3': (LOST, "double lost = (sh1 - sh0) * (m > 1 ? vo / (m - 1) : 0.0);"),
 'm4': (DV, "dv = rg.Pops[pr.LaborPopIndex].Size * ((sh1 - sh0) * vB - (FactoryEquipment.Eligible(pr) ? 0.0 : lost)) * rk;"),
 'm5': (DV, "dv = Math.Max(0.0, rg.Pops[pr.LaborPopIndex].Size * ((sh1 - sh0) * vB - lost) * rk);"),
}
a, b = M[name]
assert s.count(a) == 1, (name, s.count(a))
open(p, 'wb').write(s.replace(a, b).encode('utf-8'))
print('applied', name)
