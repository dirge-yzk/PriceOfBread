# 紙の台本 (2368) c373bp：基線の生（fiscal_s・nation_s）で、国債の価格の旧〈基礎金利÷市場〉と新〈平均クーポン÷市場〉を同じ行で並べる。
# 使い方：python -I -X utf8 paper_bp.py <生のフォルダ> <種の範囲 1-10>
import sys, collections
d, rng = sys.argv[1], sys.argv[2]; a, b = map(int, rng.split('-'))
BASE, W = 0.024, 0.5
ERAS = [(1783, 1815), (1816, 1849), (1850, 1899), (1900, 1950)]
def era(y): return next(i for i, (p, q) in enumerate(ERAS) if p <= y <= q)
S = collections.defaultdict(lambda: [0]*12)
seeds = collections.defaultdict(lambda: [0, 0.0, 0.0])
for s in range(a, b+1):
    gdp = {}
    with open(f'{d}/nation_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); iq, iy, inn, ig = (h.index(x) for x in ('quarter', 'year', 'nation', 'nominalGdpPerYear'))
        for l in f:
            c = l.split('\t'); gdp[(int(float(c[iq])), c[inn])] = float(c[ig])
    with open(f'{d}/fiscal_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); im, inn, iy, idb, ir, ic = (h.index(x) for x in ('monthIndex', 'nation', 'year', 'govDebtStock', 'govBondRatePerYear', 'govAvgCouponPerYear'))
        for l in f:
            c = l.split('\t'); debt = float(c[idb])
            if not debt > 1e-6: continue
            y = int(float(c[iy])); r = float(c[ir]); q = float(c[ic]); e = era(y)
            old = BASE/r if r > 1e-9 else 1.0; new = q/r if r > 1e-9 else 1.0
            lo, ln = max(0, 1-old), max(0, 1-new)
            m = int(float(c[im])); g = gdp.get(((m-1)//3, c[inn])) or gdp.get(((m-1)//3+1, c[inn]))
            x = S[e]; x[0] += 1; x[1] += lo; x[2] += ln; x[3] += new > 1; x[4] += new < old; x[5] += r <= 1e-9; x[11] = max(x[11], new)
            z = seeds[(e, s)]; z[0] += 1; z[1] += lo; z[2] += ln
            if g and g > 0:
                k = min(1.0, debt/g); x[6] += 1; x[7] += W*lo*k; x[8] += W*ln*k; x[9] += (W*lo*k > 0.02); x[10] += (W*ln*k > 0.02)
print('期間\t行\t値下がり旧\t新\t新の価格>1の割合\t新<旧の割合\t市場の金利<=0の行\tGDPが付いた行\t信頼の下げ旧\t新\t下げ>0.02の割合 旧\t新\t新の価格の最大')
for i, (p, q) in enumerate(ERAS):
    x = S[i]; n, k = x[0] or 1, x[6] or 1
    print(f'{p}-{q}\t{x[0]}\t{x[1]/n:.4f}\t{x[2]/n:.4f}\t{x[3]/n:.4f}\t{x[4]/n:.4f}\t{x[5]}\t{x[6]}\t{x[7]/k:.5f}\t{x[8]/k:.5f}\t{x[9]/k:.4f}\t{x[10]/k:.4f}\t{x[11]:.3f}')
print('種ごとの値下がり（旧→新）')
for i, (p, q) in enumerate(ERAS):
    print(f'{p}-{q}\t' + ' '.join(f's{s}:{z[1]/z[0]:.3f}>{z[2]/z[0]:.3f}' for s in range(a, b+1) if (z := seeds[(i, s)])[0]))
