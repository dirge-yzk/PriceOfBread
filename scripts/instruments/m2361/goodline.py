# (2357) 財ごとの世界の需要・産出・（需要で重くした国の値段÷参照×物価）を 10 年ごとに並べる（pcost_s・記録だけ）：python -I -X utf8 goodline.py <財,財,…> <名>=<生>:<起点> …
import collections as C, csv, sys
g = sys.argv[1].split(',')
for a in sys.argv[2:]:
    n, r = a.split('=', 1); d, b = r.rsplit(':', 1); T = C.defaultdict(lambda: [0.0] * 4); f = lambda x: float(x) if x and x != 'nan' else 0.0
    for s in range(int(b), int(b) + 10):
        for r in csv.DictReader(open(f'{d}/pcost_s{s}.tsv', encoding='utf-8-sig'), delimiter='\t'):
            if r['good'] in g:
                t = T[r['good'], int(r['year'])]; q, p, w, z = (f(r[k]) for k in ('demandQty', 'srcProdQty', 'priceDemW', 'refTimesPlDemW')); t[0] += q / 10; t[1] += p / 10
                if w and z: t[2] += q * w; t[3] += q * z
    for x in g: print(n, x, ' '.join(f'{y}:{T[x, y][0]:.4g}/{T[x, y][1]:.4g}/{T[x, y][2] / T[x, y][3] if T[x, y][3] else 0:.2f}' for y in range(1790, 1951, 10)), sep='\t')
