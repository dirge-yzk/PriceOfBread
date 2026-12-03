# (1569) s2 の記録の読み手（採否に使わない・記録）：基線の生と腕の生の pstaple_s から、国ごとに R（パン÷米・腹 1.0）とパン・米・小麦粉・麦の値の
# 〈同じ種の 腕÷基線〉の種の中央値を出す。州の値は人口で重みづける。
# 使い方: python -I -X utf8 s2_read.py <基線の生> <腕の生> [年 ...]   既定の年＝1790 1850 1900
import csv, glob, os, statistics as st, sys
NATIONS = ['フランス', 'イギリス', 'プロイセン', 'ロシア', '日本', '清']
COLS = ['breadPrice', 'ricePrice', 'flourPrice', 'wheatPrice']
def load(d, years):
    out = {}
    for f in sorted(glob.glob(os.path.join(d, 'pstaple_s*.tsv'))):
        seed = os.path.basename(f)[len('pstaple_s'):-4]
        acc = {}
        with open(f, encoding='utf-8') as fh:
            for r in csv.DictReader(fh, delimiter='\t'):
                y = int(r['year'])
                if y not in years or r['nation'] not in NATIONS: continue
                try: v = {k: float(r[k]) for k in COLS + ['popK']}
                except ValueError: continue
                if any(x != x for x in v.values()) or v['popK'] <= 0 or v['breadPrice'] <= 0 or v['ricePrice'] <= 0: continue
                a = acc.setdefault((y, r['nation']), [0.0] * 5)
                a[0] += v['popK']
                for i, k in enumerate(COLS): a[i + 1] += v['popK'] * v[k]
        for key, a in acc.items():
            out[(key[0], key[1], seed)] = [a[i] / a[0] for i in range(1, 5)]
    return out
def main():
    years = [int(y) for y in sys.argv[3:]] or [1790, 1850, 1900]
    b, a = load(sys.argv[1], years), load(sys.argv[2], years)
    print('年\t国\t種の数\tR基線\tR腕\tR(腕÷基線)\tパン(腕÷基線)\t米(腕÷基線)\t小麦粉(腕÷基線)\t麦(腕÷基線)')
    for y in years:
        for n in NATIONS:
            seeds = sorted(s for (yy, nn, s) in b if yy == y and nn == n and (y, n, s) in a)
            if not seeds: print(f'{y}\t{n}\t0'); continue
            rb = [b[(y, n, s)][0] / b[(y, n, s)][1] for s in seeds]
            ra = [a[(y, n, s)][0] / a[(y, n, s)][1] for s in seeds]
            rat = [st.median([a[(y, n, s)][i] / b[(y, n, s)][i] for s in seeds if b[(y, n, s)][i] > 0]) for i in range(4)]
            rr = st.median([x / z for x, z in zip(ra, rb)])
            print(f'{y}\t{n}\t{len(seeds)}\t{st.median(rb):.3f}\t{st.median(ra):.3f}\t{rr:.3f}\t' + '\t'.join(f'{v:.3f}' for v in rat))
main()
