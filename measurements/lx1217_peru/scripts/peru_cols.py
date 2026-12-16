#!/usr/bin/env python3
"""ペルー州の列を四半期ごとに出す。使い方：peru_cols.py <ins のフォルダ> <種> [州の名]"""
import csv, sys, os
csv.field_size_limit(10 ** 9)
d, s = sys.argv[1], sys.argv[2]
reg = sys.argv[3] if len(sys.argv) > 3 else 'ペルー'
def rows(n):
    with open(os.path.join(d, f'{n}_s{s}.tsv'), encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')
fs = {int(r['quarter']): r for r in rows('fslot') if r['region'] == reg}
mr = {int(r['q']): r for r in rows('mintreg') if r['region'] == reg}
rg = {int(r['quarter']): r for r in rows('region') if r['region'] == reg}
def g(r, k, w=9):
    return (r.get(k, '') if r else '')[:w]
print('q\tyear\tnation\tpopK\textOut\textAct/bk\tbundleCost\tdesired\tgross\thurdle\tprodAg\tpriceAg\tparityAg\tdemandAg\tstockAg\tqtyAg(造幣)\tboughtM\taboveM\tnoStockM\twLaborAg\temployed\tgrade\tdepositFrac')
for q in sorted(set(fs) | set(mr) | set(rg)):
    a, b, c = fs.get(q), mr.get(q), rg.get(q)
    print('\t'.join([str(q), g(c, 'year', 4), g(c, 'nation', 6), g(c, 'populationK', 7), g(c, 'extractionOutputRefValuePerMonth', 7),
                     g(c, 'extractionActiveCount', 3) + '/' + g(c, 'extractionBankruptCount', 3),
                     g(a, 'bundleCostMean'), g(a, 'desiredUnitsMean'), g(a, 'grossMean'), g(a, 'hurdleMean'),
                     g(b, 'prodAg'), g(b, 'priceAg'), g(b, 'parityAg'), g(b, 'demandAg'), g(b, 'stockAg'), g(b, 'qtyAg'), g(b, 'boughtM', 3), g(b, 'aboveM', 3), g(b, 'noStockM', 3),
                     g(b, 'wLaborAg'), g(b, 'employed'), g(b, 'grade', 5), g(b, 'depositFrac', 6)]))
