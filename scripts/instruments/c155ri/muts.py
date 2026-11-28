# (1442) c155ri 突然変異：使い捨ての木 <木> のソースを 1 つずつ書き換える（バイトで読み書き）。
# 使い方：python muts.py <木の根> <M1|M2|M3|M4|M5|M6|M0>   M0＝書き換えない（対照）
import sys
root, m = sys.argv[1], sys.argv[2]
E = root + '/PriceOfBread.SimCore/EconomyStep.cs'
T = root + '/PriceOfBread.SimCore/Transport.cs'
FLAG = '!(coef.RailInfraViaTransport > 0)'
def sub(p, pairs):
    b = open(p, 'rb').read()
    for o, n in pairs:
        o = o.encode('utf-8'); n = n.encode('utf-8')
        c = b.count(o)
        if c < 1: sys.exit(f'見つからない：{o[:80]!r}')
        b = b.replace(o, n)
    open(p, 'wb').write(b)
if m == 'M1':   # 旗 1 で建設の線路と機関車の需要を残す
    sub(E, [('if (railLoco && ' + FLAG + ')   // (1442) 旗＞0 は建設の', 'if (railLoco)   // (1442) 旗＞0 は建設の')])
elif m == 'M2':   # 旗 1 で保守の線路と機関車の需要を残す
    sub(E, [('if (' + FLAG + ')   // (1442) 旗＞0 は保守の線路と機関車の需要を立てない', 'if (true)   // (1442) 旗＞0 は保守の線路と機関車の需要を立てない')])
elif m == 'M3':   # 旗を読まない（常に旧）
    sub(E, [(FLAG, 'true')])
elif m == 'M4':   # Transport の BuyToward（線路）を飛ばす
    sub(T, [('        BuyToward(w, c, [c.RailGoodId, c.LocoGoodId], target * railGate, rail: true, 1.0, rm);', '        // M4 BuyToward の線路を飛ばす')])
elif m == 'M5':   # 旗 1 で建設の単価に線路と機関車を残す
    sub(E, [(' && ' + FLAG + ')   // (1442) 旗 RailInfraViaTransport＞0 は線路と機関車を建設の単価に入れない', ')   // M5')])
elif m == 'M6':   # ㉜ の書き換えを外す（旧の番人の盤面の旗 0 の明示を消す）
    for f in ('RailLocoDiscoveryTests.cs', 'RailLocoGateWorldTests.cs'):
        sub(root + '/PriceOfBread.Tests/' + f, [('RailInfraViaTransport = 0, ', ''), (' n.World.Coef.RailInfraViaTransport = 0;', '')])
elif m != 'M0':
    sys.exit('知らない突然変異 ' + m)
print('ok', m)
