#!/usr/bin/env python3
# (1533) 合流の記録（門ではない）：vd の v2 の中〈国ごとの片寄り〉を minecap_s で読む。
#   呼び方：python mc_nation.py <基線の生> <腕の生> <種の起点> <種の数>
#   国ごと・年ごとに、鉱物の産出の和（outputSum）と産出の重みの残りの割合（depFracOutW）と品位（gradeOutW）を基線と腕で並べる。
#   同じ (年・国・財) の行が複数あれば最後の行を使う。nan の行は重みから外す。エンジンの関数は呼ばない。
import csv, os, sys, math
sys.stdout.reconfigure(encoding='utf-8', newline='\n')
B, A, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
NAT = ['マラータ同盟', 'オスマン', 'ハイデラバード', 'アワド', '清', 'イギリス', 'アメリカ']
YRS = ['1800', '1820', '1850', '1900']
def load(d):
    agg = {}
    for s in range(s0, s0 + n):
        last = {}
        with open(os.path.join(d, 'minecap_s%d.tsv' % s), encoding='utf-8', newline='') as h:
            for r in csv.DictReader(h, delimiter='\t'):
                if r['year'] in YRS and r['nation'] in NAT: last[(r['year'], r['nation'], r['good'])] = r
        for (y, na, g), r in last.items():
            o = float(r['outputSum']); a = agg.setdefault((na, y), [0.0, 0.0, 0.0, 0.0])
            a[0] += o
            df, gr = float(r['depFracOutW']), float(r['gradeOutW'])
            if o > 0 and not math.isnan(df): a[1] += o * df; a[3] += o
            if o > 0 and not math.isnan(gr): a[2] += o * gr
    return agg
b, a = load(B), load(A)
print('# (1533) mc_nation 種 %d〜%d・国×年：産出の和（基線→腕・比）・残りの割合・品位（産出の重み）' % (s0, s0 + n - 1))
f = lambda v: (v[1] / v[3], v[2] / v[3]) if v[3] > 0 else (float('nan'), float('nan'))
for na in NAT:
    for y in YRS:
        x, z = b.get((na, y), [0, 0, 0, 0]), a.get((na, y), [0, 0, 0, 0])
        r = z[0] / x[0] if x[0] > 0 else float('nan')
        (dx, gx), (dz, gz) = f(x), f(z)
        print('MC\t%s\t%s\tout=%.4g→%.4g\tratio=%.3f\tdep=%.3f→%.3f\tgrade=%.3f→%.3f' % (na, y, x[0], z[0], r, dx, dz, gx, gz))
