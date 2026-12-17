# (1917) c269mt の突然変異の置き換え（バイトで読み書き＝CR と BOM を保つ）。使い方: python -I -X utf8 mutate.py <木> <変異名>
import os, subprocess, sys
T, M = sys.argv[1], sys.argv[2]
CAT = os.path.join(T, 'PriceOfBread.SimCore', 'Catalog.cs')
GJ = os.path.join(T, 'PriceOfBread.SimCore', 'goods.json')

def rep(p, old, new, count=1):
    b = open(p, 'rb').read()
    o, n = old.encode('utf-8'), new.encode('utf-8')
    assert b.count(o) == count, (p, old, b.count(o))
    open(p, 'wb').write(b.replace(o, n))

def gj_qty(name, gid, old, new):
    b = open(GJ, 'rb').read()
    s = b.decode('utf-8')
    i = s.index('"name": "%s"' % name); j = s.index('"goodId": %d,' % gid, i)
    q = s.index('"qtyPerOutput": ' + old, j)
    assert q - j < 60
    s = s[:q] + '"qtyPerOutput": ' + new + s[q + len('"qtyPerOutput": ' + old):]
    open(GJ, 'wb').write(s.encode('utf-8'))

if M == 'none':
    pass
elif M == 'flag0':   # 何もしない実装＝データの直しの前（e1bea9d69）の Catalog.cs と goods.json
    for f in ('PriceOfBread.SimCore/Catalog.cs', 'PriceOfBread.SimCore/goods.json'):
        subprocess.run(['git', '-C', T, 'checkout', 'e1bea9d69', '--', f], check=True)
elif M == 'MD1':     # goods.json を直し忘れる（目録だけ直す）
    gj_qty('肉', 19, '2.2', '0.6'); gj_qty('干物', 20, '2.2', '0.7')
elif M == 'MD2':     # 農の口を戻す
    rep(CAT, 'RiceId => 0.88, PreservedMeatId => 2.0, DriedFishId => 1.3, _ => 0.4', 'RiceId => 0.88, _ => 0.4')
elif M == 'MD3':     # 肉の歩留まりを戻す（目録と goods.json の両方）
    rep(CAT, '[I(LivestockId,2.2)], NonTradeable: true', '[I(LivestockId,0.6)], NonTradeable: true')
    gj_qty('肉', 19, '2.2', '0.6')
elif M == 'MD4':     # 工場の口を戻す
    rep(CAT, 'BreadId => 0.25, PreservedMeatId => 2.0, DriedFishId => 1.3, _ => 0.5', 'BreadId => 0.25, _ => 0.5')
elif M == 'MD5':     # 缶詰の栄養を 0.5（目録と goods.json の両方＝走る値は goods.json から読む・Catalog.LoadGoods）
    rep(CAT, 'I(SaltId,0.2)], Nutrition: 1.0, WearRatePerMonth: 0.005)', 'I(SaltId,0.2)], Nutrition: 0.5, WearRatePerMonth: 0.005)')
    b = open(GJ, 'rb').read().decode('utf-8')
    i = b.index('"name": "缶詰"'); j = b.index('"nutrition": 1', i); assert j - i < 800
    b = b[:j] + '"nutrition": 0.5' + b[j + len('"nutrition": 1'):]
    open(GJ, 'wb').write(b.encode('utf-8'))
else:
    sys.exit('unknown ' + M)
