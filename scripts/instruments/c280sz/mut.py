# (1961) c280sz 突然変異の当て方（使い捨ての木で 1 つずつ・バイトで読み書き）。使い方: python -I -X utf8 mut.py <木> <μ番号>
# m1＝下限 1 を戻す（旗 0＝38344dbc5 の形）・m2＝CanSellFactory の国有化法の拒みを外す・m3＝Seize の目標の行を消す。
import sys

SEIZE_NEW = 'p.StateTarget = Math.Max(p.StateTarget, FloorUnits(p, Coef, r.SlotsPlaced));   // 接収した持分を'
M = {
    'm1': [('PriceOfBread.SimCore/World.cs',
            SEIZE_NEW,
            'p.StateTarget = Math.Max(p.StateTarget, Math.Max(1, FloorUnits(p, Coef, r.SlotsPlaced)));   // 接収した持分を')],
    'm2': [('PriceOfBread.SimCore/World.cs',
            'if (r.NationalizedMask != 0 && Nationalization.IsNationalized(goodId, r.NationalizedMask)) return (false, 0, "国有化法の対象");',
            'if (false) return (false, 0, "国有化法の対象");')],
    'm3': [('PriceOfBread.SimCore/World.cs',
            SEIZE_NEW,
            '// m3   // 接収した持分を')],
}

tree, m = sys.argv[1], sys.argv[2]
for rel, old, new in M[m]:
    p = tree + '/' + rel
    b = open(p, 'rb').read()
    o, n = old.encode('utf-8'), new.encode('utf-8')
    c = b.count(o)
    if c != 1:
        raise SystemExit(f'{m}: {rel} の一致が {c} 件')
    open(p, 'wb').write(b.replace(o, n))
print(m, 'applied')
