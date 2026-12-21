# (2157) 合流の記録（sd の反証役 v2 中）：建設の数と工場の数を基線と腕で並べる（読むだけ・門ではない）。
#   python -I -X utf8 build_read.py <基線の ins> <腕の ins> <種の起点> <種の数>
#   factory_s の factoryCount（国×四半期）を年代ごとの和で・fslot_s の builtUnits（州×四半期）を年代ごとの和で並べる。
import sys, os, csv
base, arm = sys.argv[1], sys.argv[2]
s0 = int(sys.argv[3]); ns = int(sys.argv[4])
BANDS = [(1783, 1819), (1820, 1859), (1860, 1899), (1900, 1950)]

def band(y):
    for a, b in BANDS:
        if a <= y <= b: return f'{a}-{b}'
    return None

def read(d, tab, col):
    out = {}
    n = 0
    for s in range(s0, s0 + ns):
        p = os.path.join(d, f'{tab}_s{s}.tsv')
        if not os.path.exists(p): continue
        n += 1
        with open(p, encoding='utf-8', newline='') as f:
            r = csv.reader(f, delimiter='\t'); h = next(r)
            iy, ic = h.index('year'), h.index(col)
            for row in r:
                try: y = int(float(row[iy])); v = float(row[ic])
                except (ValueError, IndexError): continue
                k = band(y)
                if k is None or v != v: continue
                out[k] = out.get(k, 0.0) + v
    return out, n

for tab, col in (('factory', 'factoryCount'), ('fslot', 'builtUnits')):
    b, nb = read(base, tab, col); a, na = read(arm, tab, col)
    print(f'[{tab}.{col}] 種の数 基線 {nb}・腕 {na}（年代ごとの和・腕÷基線）')
    for lo, hi in BANDS:
        k = f'{lo}-{hi}'; x = b.get(k, 0.0); y = a.get(k, 0.0)
        print(f'  {k}\t基線 {x:.6g}\t腕 {y:.6g}\t比 {(y / x if x else float("nan")):.4f}')
