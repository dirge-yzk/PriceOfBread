# (1569) s2 の記録の台本：pstaple_s の生から国ごとの R（パン÷米の市場の値・腹は 1.0）とパン・小麦粉・米・麦の値の種の中央値を出す。
# 使い方: python -I -X utf8 r_by_nation.py <生のフォルダ> [年 ...]   既定の年＝1790 1850 1900
import csv, glob, os, statistics as st, sys
NATIONS = ['フランス', 'イギリス', 'プロイセン', 'ロシア', '日本', '清']
d = sys.argv[1]; years = [int(y) for y in sys.argv[2:]] or [1790, 1850, 1900]
rows = {}
for f in sorted(glob.glob(os.path.join(d, 'pstaple_s*.tsv'))):
    seed = os.path.basename(f)[len('pstaple_s'):-4]
    with open(f, encoding='utf-8') as fh:
        for r in csv.DictReader(fh, delimiter='\t'):
            y = int(r['year'])
            if y not in years or r['nation'] not in NATIONS: continue
            def fl(k):
                try: v = float(r[k]); return v if v == v else None
                except: return None
            rows.setdefault((y, r['nation'], seed), []).append({k: fl(k) for k in ['popK', 'breadPrice', 'ricePrice', 'flourPrice', 'wheatPrice']})
print('年\t国\t種の数\tR(人口の重みの国の中央)\tパン\t米\t小麦粉\t麦')
for y in years:
    for n in NATIONS:
        per = []
        for (yy, nn, s), rs in rows.items():
            if yy != y or nn != n: continue
            ok = [x for x in rs if x['breadPrice'] and x['ricePrice'] and x['popK']]
            if not ok: continue
            w = sum(x['popK'] for x in ok)
            g = lambda k: sum(x['popK'] * (x[k] or 0) for x in ok) / w
            per.append((g('breadPrice') / g('ricePrice'), g('breadPrice'), g('ricePrice'), g('flourPrice'), g('wheatPrice')))
        if not per: print(f'{y}\t{n}\t0'); continue
        m = [st.median(c) for c in zip(*per)]
        print(f'{y}\t{n}\t{len(per)}\t' + '\t'.join(f'{v:.3f}' for v in m))
