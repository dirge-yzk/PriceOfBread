# (2142) 合流：mf の事前登録 §R11 指摘 4 の記録（門にしない）。税の重さ・充足・不満度の関係を、既存の計器の表 dcont_s（満たされた割合・不満度・層の人口）と fiscal_s（税の台帳 ledgerTaxPerMonth）で、期ごとに基線と腕を並べる。
#   python -I -X utf8 taxchain.py <基線の生> <腕の生> <種の起点> <種の数>
import sys, csv, collections
def rd(p):
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        for row in r: yield dict(zip(h, row))
P = [(1783, 1819), (1820, 1859), (1860, 1899), (1900, 1950)]
def per(y):
    for i, (a, b) in enumerate(P):
        if a <= y <= b: return i
    return None
def agg(d, s0, n):
    A = collections.defaultdict(lambda: [0.0, 0.0, 0.0, 0.0])
    for s in range(s0, s0 + n):
        for r in rd(f'{d}/dcont_s{s}.tsv'):
            try: y = int(float(r['year'])); w = float(r['massPopK']); sat = float(r['satMeanShare']); dc = float(r['discontentMeanShare'])
            except (ValueError, KeyError): continue
            i = per(y)
            if i is None or w != w or sat != sat or dc != dc: continue
            a = A[i]; a[0] += w; a[1] += w * sat; a[2] += w * dc
        for r in rd(f'{d}/fiscal_s{s}.tsv'):
            try: y = int(float(r['year'])); t = float(r['ledgerTaxPerMonth'])
            except (ValueError, KeyError): continue
            i = per(y)
            if i is None or t != t: continue
            A[i][3] += t
    return A
b = agg(sys.argv[1], int(sys.argv[3]), int(sys.argv[4])); a = agg(sys.argv[2], int(sys.argv[3]), int(sys.argv[4]))
print('period\tsat_base\tsat_arm\tdisc_base\tdisc_arm\ttax_per_popK_base\ttax_per_popK_arm\ttax_ratio(arm/base)')
for i, (p0, p1) in enumerate(P):
    B, Aa = b[i], a[i]
    f = lambda x, k: x[k] / x[0] if x[0] else float('nan')
    tb = B[3] / B[0] if B[0] else float('nan'); ta = Aa[3] / Aa[0] if Aa[0] else float('nan')
    print(f'{p0}-{p1}\t{f(B,1):.4f}\t{f(Aa,1):.4f}\t{f(B,2):.4f}\t{f(Aa,2):.4f}\t{tb:.4g}\t{ta:.4g}\t{(ta/tb if tb else float("nan")):.4f}')
