# (1511) c167cb 突然変異 μ1〜μ3 の編集（使い捨ての木 D:/PoB_work/wt_c167cb_mut の InstrumentsClsflow.cs の ClsUrbEnd だけを書き換える）。バイトで読み書きする。
import sys
C = 'D:/PoB_work/wt_c167cb_mut/PriceOfBread.SimCore/Instruments/InstrumentsClsflow.cs'
IN = [("ClsRuralUrbanIn, dU);", "ClsRuralUrbanIn, %s * dU);"), ("ClsRuralUrbanIn, dR);", "ClsRuralUrbanIn, %s * dR);")]
OUT = [("ClsRuralUrbanOut, -dR);", "ClsRuralUrbanOut, %s * -dR);"), ("ClsRuralUrbanOut, -dU);", "ClsRuralUrbanOut, %s * -dU);")]
m = sys.argv[1]
if m == 'mu1': pairs = [(a, b % '0.99') for a, b in IN]        # 入りの量を 0.99 倍
elif m == 'mu2': pairs = [(a, b % '0.99') for a, b in OUT]     # 出の量を 0.99 倍
elif m == 'mu3': pairs = [(a, b % '1.0001') for a, b in IN]    # 入りの量を 1.0001 倍（小さなずれ）
else: sys.exit('知らない突然変異 ' + m)
b = open(C, 'rb').read()
for old, new in pairs:
    o = old.encode('utf-8'); c = b.count(o)
    if c != 1: print('NG', c, old); sys.exit(1)
    b = b.replace(o, new.encode('utf-8'))
open(C, 'wb').write(b)
print('ok', m, len(pairs))
