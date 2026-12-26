# (2297) 紙：基線の生（prodcap_s・10 年おきの州の産出）を線形につないで累計し、新しい初めの量＝延べ人手×生産性 で品位を当てる（値段と人手の戻りは解かない）。
# 使い方：python -I -X utf8 paper_dep.py <基線の生> [1-10]
import sys, collections, statistics as st
from multiprocessing import Pool
D = {'原油': 50000, '銅鉱': 50000, '石炭': 1000000, '鉄鉱石': 1000000, '鉛鉱': 5000, '硫黄': 5000, '硝石': 5000}
gr = lambda fr: 1.0 if fr >= .5 else .15 + .85 * max(0., fr) / .5
Y = (1890, 1900, 1910, 1913, 1950)
def go(a):
    B, s = a; R = collections.defaultdict(list)
    with open(f'{B}/prodcap_s{s}.tsv', 'rb') as h:
        h.readline(); K = {k.encode(): k for k in D}
        for l in h:
            c = l.split(b'\t', 12)
            if c[4] in K: R[c[2], K[c[4]]].append((int(c[0]), '清' if c[3].decode() == '清' else '残', float(c[8]), float(c[11])))
    A = collections.defaultdict(float)
    for (r, g), q in R.items():
        cum = 0.; py, po = 1783, 0.
        for y, z, pr, o in sorted(q):
            cum += 12 * (y - py) * (o + po) / 2 if py > 1783 else 12 * (y - py) * o
            py, po = y, o; n = D[g] * pr
            if y in Y and o > 0:
                fr = 1 - cum / n if n > 0 else 1.
                A[g, z, y, 'o'] += o; A[g, z, y, 'g'] += o * gr(fr); A[g, z, y, 'c'] += cum; A[g, z, y, 'n'] += n
    return dict(A)
if __name__ == '__main__':
    B = sys.argv[1]; a, b = (int(x) for x in (sys.argv[2] if len(sys.argv) > 2 else '1-10').split('-'))
    with Pool(4) as p: Z = p.map(go, [(B, s) for s in range(a, b + 1)], 1)
    m = lambda v: f'{st.median(v):.3f}〔{min(v):.3f}〜{max(v):.3f}〕' if v else '-'
    for g in D:
        for z in '清残':
            print(g, z, *[f"{y}：品位 {m([x[g, z, y, 'g'] / x[g, z, y, 'o'] for x in Z if x.get((g, z, y, 'o'), 0) > 0])} 掘った割合 {m([x[g, z, y, 'c'] / x[g, z, y, 'n'] for x in Z if x.get((g, z, y, 'n'), 0) > 0])}" for y in Y], sep='\t')
