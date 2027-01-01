# (2441) 恒等の線 c390pe2（計器 priceelas_s の食の角の見分け）の読み：食の財ごとの〈角の額の率・t が作れない額の率・平均の弾力〉を、基準と腕 Z の生（同じ世界）で種ごとに並べる。記録だけ（反証役の中への答え：腕 Z の検算は食の行の 3 列の値を見ていない）。
#   python -I -X utf8 corner.py <基準の生> <腕 Z の生> <種,種,…>
import sys, json, os
R = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'))
F = [g['name'] for g in json.load(open(os.path.join(R, 'PriceOfBread.SimCore', 'goods.json'), encoding='utf-8-sig')) if g.get('nutrition', -1) > 0]
def rd(d, s):
    o = {}
    with open(f'{d}/priceelas_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in ('good', 'hhVal', 'hhElasW', 'hhFoodNoTVal', 'hhCornerVal')]
        for l in f:
            v = l.rstrip('\r\n').split('\t'); g, *x = (v[i] for i in I)
            if g in F: t = o.setdefault(g, [0.0] * 4); t[:] = [a + float(b) for a, b in zip(t, x)]
    return o
S = [int(x) for x in sys.argv[3].split(',')]; A, B = ({s: rd(d, s) for s in S} for d in sys.argv[1:3])
print('財', '種', '食の額', '角の額の率 旧→新', 't が作れない額の率 旧→新', '平均の弾力 旧→新', sep='\t')
def row(g, s, a, b):
    f = lambda t: (t[3] / t[0], t[2] / t[0], t[1] / ((t[0] - t[2] - t[3]) or 1))
    x, y = f(a), f(b); print(g, s, f'{a[0]:.4g}', f'{x[0]:.5f}→{y[0]:.5f}', f'{x[1]:.6f}→{y[1]:.6f}', f'{x[2]:.4f}→{y[2]:.4f}', sep='\t')
for g in F:
    if not any(A[s].get(g, [0])[0] for s in S): continue
    for s in S: row(g, s, A[s][g], B[s][g])
    row(g, '和', [sum(A[s][g][i] for s in S) for i in range(4)], [sum(B[s][g][i] for s in S) for i in range(4)])
al = lambda Q: [sum(Q[s][g][i] for s in S for g in Q[s]) for i in range(4)]
row('食の全部', '和', al(A), al(B))
