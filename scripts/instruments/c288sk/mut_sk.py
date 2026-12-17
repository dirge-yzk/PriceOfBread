# (2001) c288sk 突然変異を使い捨ての木に 1 つ当てる（バイトで読み書き）。
# 使い方：python -I -X utf8 mut_sk.py <木> <M1|M2|M3|M4|M5|M6>
#   M1 物品税の配列に酒を 2 度／M2 家内工業の配列に酒を 2 度／M3 麦の蒸留の行を落とす／
#   M4 酒の傷みの率 0.044→0.06（実行時の読み手 goods.json と Catalog の両方）／M5 酒の必要 0.17→0.12（同じく両方）／M6 傷みの段で酒を飛ばす（EconomyStep.cs）
import re, sys
T, M = sys.argv[1], sys.argv[2]


def ed(rel, old, new, cnt=1):
    p = f'{T}/{rel}'
    b = open(p, 'rb').read()
    o, n = old.encode(), new.encode()
    assert b.count(o) == cnt, (rel, old, b.count(o))
    open(p, 'wb').write(b.replace(o, n))


def json58(field, old, new):
    for rel in ('PriceOfBread.SimCore/goods.json',):
        p = f'{T}/{rel}'
        b = open(p, 'rb').read()
        m = re.search(rb'  \{\r?\n    "id": 58,\r?\n.*?\r?\n  \},', b, re.S)
        s = m.group(0)
        o = f'"{field}": {old},'.encode()
        assert s.count(o) == 1
        b = b[:m.start()] + s.replace(o, f'"{field}": {new},'.encode()) + b[m.end():]
        open(p, 'wb').write(b)


if M == 'M1':
    ed('PriceOfBread.SimCore/World.cs', 'ExciseGoods = [Catalog.LiquorId, ', 'ExciseGoods = [Catalog.LiquorId, Catalog.LiquorId, ')
elif M == 'M2':
    ed('PriceOfBread.SimCore/Simulation.cs', '        Catalog.LiquorId, Catalog.CheeseId, Catalog.LeatherGoodsId,', '        Catalog.LiquorId, Catalog.LiquorId, Catalog.CheeseId, Catalog.LeatherGoodsId,')
elif M == 'M3':
    p = f'{T}/PriceOfBread.SimCore/Simulation.cs'
    b = open(p, 'rb').read()
    i = b.index('RecipeName = "麦の蒸留"'.encode())
    s = b.rindex(b'\n', 0, i) + 1
    e = b.index(b'\n', b.index(b'] });', i)) + 1
    open(p, 'wb').write(b[:s] + b[e:])
elif M == 'M4':
    ed('PriceOfBread.SimCore/Catalog.cs', 'WearRatePerMonth: 0.044, BaseRecipeName: "醸造所"', 'WearRatePerMonth: 0.06, BaseRecipeName: "醸造所"')
    json58('wearRatePerMonth', '0.044', '0.06')
elif M == 'M5':
    ed('PriceOfBread.SimCore/Catalog.cs', 'GoodTier.Daily,        0.17, 0.67,', 'GoodTier.Daily,        0.12, 0.67,')
    json58('baseNeed', '0.17', '0.12')
elif M == 'M6':   # 追記 2：傷みの段で酒を飛ばす（S3 が月の経済の傷みの道を通ることの確かめ）
    ed('PriceOfBread.SimCore/EconomyStep.cs', '            if (good.WearRatePerMonth > 0)\n', '            if (good.WearRatePerMonth > 0 && good.Id != Catalog.LiquorId)\n')
else:
    raise SystemExit('unknown ' + M)
print('applied', M)
