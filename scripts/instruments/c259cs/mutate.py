# -*- coding: utf-8 -*-
"""(1877) c259cs 突然変異を使い捨ての木に当てる（バイトで置き換え・1 か所だけ）。
使い方: python -I -X utf8 mutate.py <木> <M1|M2|M3>
"""
import os, sys

PP = 'PriceOfBread.SimCore/PolicyPreferences.cs'
PO = 'PriceOfBread.SimCore/Politics.cs'
MUT = {
    'M1': (PP, b'double regDrive = dsz > 1e-9 ? dm / dsz : 0;', b'double regDrive = Politics.AvgRegionMilitancy(r);'),   # 何もしない実装＝今の闘争度へ戻す
    'M2': (PO, b'=> w.EthnicEnabled ? c.MinorityMilitancy * (1.0 - p.CoreEthnicShare.Value) : 0;', b'=> w.EthnicEnabled ? c.MinorityMilitancy : 0;'),   # (1-core) を外す
    'M3': (PO, b'double minorityMil = MinorityMilitancyDrive(w, c, p);', b'double minorityMil = 0;'),   # :159 が口を通らない
}

tree, name = sys.argv[1], sys.argv[2]
f, old, new = MUT[name]
p = os.path.join(tree, f)
b = open(p, 'rb').read()
assert b.count(old) == 1, (name, b.count(old))
open(p, 'wb').write(b.replace(old, new))
print('applied', name, f)
