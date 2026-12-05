import sys, os
from collections import defaultdict
# r1_M.txt の -M の州について、基線と腕の region_s の列を四半期ごとに並べる（読むだけ）
base, arm, lst = sys.argv[1], sys.argv[2], sys.argv[3]
QS = [int(x) for x in sys.argv[4].split(',')]
COLS = sys.argv[5].split(',')
want = defaultdict(set)
for ln in open(lst, encoding='utf-8'):
    c = ln.rstrip('\n').split('\t')
    if len(c) > 2 and c[1] == '-M': want[int(c[0][1:])].add(c[2])
def rd(d, s, regs):
    p = os.path.join(d, f'region_s{s}.tsv')
    f = open(p, encoding='utf-8'); h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
    o = {}
    for ln in f:
        c = ln.rstrip('\n').split('\t'); q = int(c[0])
        if q > max(QS): break
        if q in QS and c[ix['region']] in regs: o[(c[ix['region']], q)] = [c[ix[k]] for k in COLS]
    return o
agg = defaultdict(lambda: [0.0, 0.0])
for s in sorted(want):
    B = rd(base, s, want[s]); M = rd(arm, s, want[s])
    for r in sorted(want[s]):
        for q in QS:
            b = B.get((r, q)); m = M.get((r, q))
            if b is None or m is None: continue
            for k, x, y in zip(COLS, b, m):
                try: agg[(k, q)][0] += float(x); agg[(k, q)][1] += float(y)
                except ValueError: pass
for k in COLS:
    print(k, ' '.join(f'q{q}:{agg[(k,q)][0]:.3g}->{agg[(k,q)][1]:.3g}' for q in QS))
