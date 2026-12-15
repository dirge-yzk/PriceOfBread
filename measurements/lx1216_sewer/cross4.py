#!/usr/bin/env python3
"""lx1216 sewer：腕をまたいだ比べ（種 1〜4 に揃える）。英仏普清の 1790〜1860 の平均（年末 10 年ごと 8 点）と 1860・1900 の人口・死亡率。
使い方：PYTHONUTF8=1 python3 -I cross4.py <抜き出しのフォルダ> <出力の tsv>"""
import csv, gzip, os, sys, math
from collections import defaultdict
ext, outp = sys.argv[1:3]
PARTS = {'W0': ['W0_a'], 'W1': ['W1_a'], 'W2': ['W2'], 'W4': ['W4'], 'W0(10種)': ['W0_a', 'W0_b', 'W0_c'], 'W1(10種)': ['W1_a', 'W1_b', 'W1_c']}
NS = ['イギリス', 'フランス', 'プロイセン', '清']
def rd(path):
    if os.path.exists(path + '.gz'):
        return list(csv.DictReader(gzip.open(path + '.gz', 'rt', encoding='utf-8'), delimiter='\t'))
    return list(csv.DictReader(open(path, encoding='utf-8'), delimiter='\t'))
def f(x):
    try: return float(x)
    except: return float('nan')
def mean(v):
    v = [x for x in v if not math.isnan(x)]
    return sum(v) / len(v) if v else float('nan')
def med(v):
    v = sorted(x for x in v if not math.isnan(x)); n = len(v)
    return float('nan') if not n else (v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2)
rows = []
for arm, parts in PARTS.items():
    ww = [r for p in parts for r in rd(os.path.join(ext, f'{p}_ww.tsv'))]
    pop = [r for p in parts for r in rd(os.path.join(ext, f'{p}_pop.tsv'))]
    for nm in NS:
        sel = [r for r in ww if r['nation'] == nm and r['scope'] == 'H' and r['recipe'] == '*' and int(r['year']) in range(1790, 1861, 10)]
        bys = defaultdict(list)
        for r in sel: bys[r['seed']].append(r)
        def per_seed(c, fn=lambda r, c: f(r[c])):
            return med([mean([fn(r, c) for r in L]) for L in bys.values()])
        share = per_seed('x', lambda r, c: f(r['producing']) / f(r['regions']) if f(r['regions']) > 0 else float('nan'))
        p = lambda y, c: med([f(r[c]) for r in pop if r['nation'] == nm and int(r['year']) == y])
        rows.append([arm, nm, len(bys), share, per_seed('prodPfPos'), per_seed('buyOverNeed'), per_seed('infraFillW'), per_seed('diseaseW'), per_seed('priceOverMcMed'),
                     p(1860, 'popK'), p(1900, 'popK'), p(1860, 'homePopK'), p(1900, 'homePopK'), p(1860, 'cdrPerMille'), p(1900, 'cdrPerMille')])
def g(x):
    return '' if isinstance(x, float) and math.isnan(x) else (f'{x:.4g}' if isinstance(x, float) else str(x))
with open(outp, 'w', encoding='utf-8', newline='\n') as o:
    o.write('arm\tnation\tseeds\tproducingShare1790_1860\tproducing_pf>0_1790_1860\tbuyOverNeed1790_1860\tinfraFill1790_1860\tdisease1790_1860\tpriceOverUnitCost1790_1860\tpopK1860\tpopK1900\thomePopMillions1860\thomePopMillions1900\tdeathRate1860\tdeathRate1900\n')
    for r in rows: o.write('\t'.join(g(x) for x in r) + '\n')
