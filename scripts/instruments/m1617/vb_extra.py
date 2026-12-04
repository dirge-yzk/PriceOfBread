# (1617) 合流の記録の読み手（c186vb の反証役 v2 の中 2 件・v の低 1 件・読むだけ・判定ではない）：
#   (a) 世界の工業化度の和（fslot_s の industrialization を年の最初の四半期の州で足す・9 国の計器の州だけ）
#   (b) 英の首都の州の小銃の在庫が尽きた四半期の数（armsfill_s の イギリス の rifleCapitalStockQty ≦ 1e-9・全期間と 1784〜1800 年）
#   (c) 国営の席が正の州の数（fslot_s の builtScaleSum＞0・年の最初の四半期）
#   python -I -X utf8 vb_extra.py base=<基線の ins> arm=<腕の ins> <種の起点> <種の終わり>
import sys, os, statistics
kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
pos = [a for a in sys.argv[1:] if '=' not in a]
s0, s1 = int(pos[0]), int(pos[1])
YEARS = (1790, 1850, 1900, 1950)

def rows(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t')
        for line in f:
            yield dict(zip(h, line.rstrip('\r\n').split('\t')))

def fl(x):
    try: return float(x)
    except Exception: return float('nan')

def seed(ins, s):
    out = {}
    p = os.path.join(ins, f'fslot_s{s}.tsv')
    if os.path.exists(p):
        firstq = {}
        ind = {}; built = {}
        for r in rows(p):
            y = int(r['year']); q = int(r['quarter'])
            if y not in YEARS: continue
            if y not in firstq: firstq[y] = q
            if q != firstq[y]: continue
            v = fl(r['industrialization'])
            if v == v: ind[y] = ind.get(y, 0.0) + v
            if fl(r['builtScaleSum']) > 0: built[y] = built.get(y, 0) + 1
        for y in YEARS:
            out[f'ind{y}'] = ind.get(y, float('nan')); out[f'stateReg{y}'] = built.get(y, 0)
    p = os.path.join(ins, f'armsfill_s{s}.tsv')
    if os.path.exists(p):
        z = z0 = n = 0
        for r in rows(p):
            if r['nation'] != 'イギリス': continue
            n += 1
            if not (fl(r['rifleCapitalStockQty']) > 1e-9):
                z += 1
                if int(r['year']) <= 1800: z0 += 1
        out['ukRifleEmptyQ'] = z; out['ukRifleEmptyQ1800'] = z0; out['ukRows'] = n
    return out

keys = [f'ind{y}' for y in YEARS] + [f'stateReg{y}' for y in YEARS] + ['ukRifleEmptyQ', 'ukRifleEmptyQ1800', 'ukRows']
print('key\tbase_median\tarm_median\tarm/base\tbase_range\tarm_range')
B = [seed(kw['base'], s) for s in range(s0, s1 + 1)]
A = [seed(kw['arm'], s) for s in range(s0, s1 + 1)]
for k in keys:
    b = [d[k] for d in B if k in d and d[k] == d[k]]; a = [d[k] for d in A if k in d and d[k] == d[k]]
    if not b or not a: print(f'{k}\t-\t-'); continue
    mb, ma = statistics.median(b), statistics.median(a)
    r = ma / mb if mb else float('nan')
    print(f'{k}\t{mb:.4g}\t{ma:.4g}\t{r:.3f}\t{min(b):.4g}〜{max(b):.4g}\t{min(a):.4g}〜{max(a):.4g}')
