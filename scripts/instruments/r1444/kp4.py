# (1444) c155kp 読むだけ：国ごとの kappaSum の比（腕÷SD0）を、開幕の州の数（region_s 種 1・四半期 0）の段で束ねる。
#   使い方: python kp4.py SD0=<ins> M=<ins> N1=<ins> N2=<ins>
import sys, os, csv
from collections import defaultdict
csv.field_size_limit(1 << 30); sys.stdout.reconfigure(encoding='utf-8')
arms = dict(a.split('=', 1) for a in sys.argv[1:])
def kap(d):
    T = defaultdict(lambda: [0.0, 0.0])
    for s in range(1, 11):
        with open(os.path.join(d, f'sbu_s{s}.tsv'), encoding='utf-8', newline='') as f:
            r = csv.reader(f, delimiter='\t'); h = next(r); ik = h.index('kappaSum'); im = h.index('regionMonths'); iN = h.index('nation')
            for x in r: T[x[iN]][0] += float(x[ik]); T[x[iN]][1] += float(x[im])
    return T
K = {n: kap(d) for n, d in arms.items()}
nreg = defaultdict(int)
with open(os.path.join(arms['SD0'], 'region_s1.tsv'), encoding='utf-8', newline='') as f:
    r = csv.reader(f, delimiter='\t'); h = next(r); iq = h.index('quarter'); iN = h.index('nation')
    for x in r:
        if x[iq] != '0': break
        nreg[x[iN]] += 1
bins = [(1, 1), (2, 3), (4, 8), (9, 999)]
names = [n for n in arms if n != 'SD0']
print('regions\tnations\t' + '\t'.join(f'{n}_k\t{n}_rm\t{n}_kbar' for n in arms))
for a, b in bins:
    ns = [n for n in nreg if a <= nreg[n] <= b]
    cells = []
    for arm in arms:
        k = sum(K[arm][n][0] for n in ns); rm = sum(K[arm][n][1] for n in ns)
        cells.append(f'{k:.1f}\t{rm:.0f}\t{k/rm if rm else 0:.5f}')
    print(f'{a}-{b}\t{len(ns)}\t' + '\t'.join(cells))
