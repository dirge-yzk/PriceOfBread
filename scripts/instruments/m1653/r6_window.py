# (1653) 合流の記録 [R6]（門ではない・vc の反証役 v の中と v2 の低の推奨）：徴募の窓をまたいで〈兵K×即応度〉が保たれたか。
#   python -I -X utf8 r6_window.py <基線の生 ins> <腕の生 ins> [種の起点=1] [種の数=10]
#   窓＝stock_s の行 q（atWarFlag=1）で、nation_s の兵K(q) ≥ 2×兵K(q-4)（兵K(q-4)>0）かつ stock_s に q-4 の行がある国×四半期。
#   比＝兵K(q)×即応度(q) ÷ (兵K(q-4)×即応度(q-4))（分母 0 の行は数えない）。基線と腕を同じ台本で数えて並べる。
#   エンジンの関数は呼ばない（表だけを読む）。
import os, sys
sys.stdout.reconfigure(newline='\n')
a = sys.argv[1:] + [None] * 4
B, A = a[0], a[1]; s0 = int(a[2] or 1); ns = int(a[3] or 10)
def rd(p):
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        return [dict(zip(h, l.rstrip('\n').split('\t'))) for l in f if l.strip()]
def fl(x):
    try: return float(x)
    except Exception: return float('nan')
def med(v):
    v = sorted(v)
    return v[len(v) // 2] if v else float('nan')
def run(d):
    rat, seeds = [], 0
    for s in range(s0, s0 + ns):
        nat, st = rd(os.path.join(d, 'nation_s%d.tsv' % s)), rd(os.path.join(d, 'stock_s%d.tsv' % s))
        if nat is None or st is None: continue
        seeds += 1
        sk = {(r['nation'], int(r['quarter'])): fl(r['soldierK']) for r in nat}
        rdy, war = {}, {}
        for r in st:
            t = r['time']
            if not t.startswith('q'): continue
            q = int(t[1:]); rdy[(r['nation'], q)] = fl(r['militaryReadinessShare']); war[(r['nation'], q)] = r['atWarFlag'] == '1'
        for (n, q), w in war.items():
            if not w or (n, q - 4) not in rdy: continue
            k1, k0 = sk.get((n, q), float('nan')), sk.get((n, q - 4), float('nan'))
            if not (k0 > 0 and k1 >= 2 * k0): continue
            num, den = k1 * rdy[(n, q)], k0 * rdy[(n, q - 4)]
            if den > 0 and num == num: rat.append(num / den)
    return seeds, rat
print('[0] 基線 %s・腕 %s・種 %d〜%d' % (B, A, s0, s0 + ns - 1))
for nm, d in (('基線', B), ('腕', A)):
    seeds, r = run(d)
    n = len(r)
    print('[R6] %s 種 %d・窓の行 %d・兵K×即応度の (q)÷(q-4) の中央値 %.4g・1 未満の割合 %.4g・0.5 未満の割合 %.4g' % (
        nm, seeds, n, med(r), sum(x < 1 for x in r) / max(1, n), sum(x < 0.5 for x in r) / max(1, n)))
