#!/usr/bin/env python3
"""植民地の格の州の技師の層（cpop_s の className＝技師 の popK）を 3 つに分け、後から入った州は popclose_s の specialistInK（招聘）で入ったかを見る。
使い方：colonial_engineers.py <ins のフォルダ> <種>"""
import csv, sys, os, collections
csv.field_size_limit(10 ** 9)
d, s = sys.argv[1], sys.argv[2]
def rows(n):
    with open(os.path.join(d, f'{n}_s{s}.tsv'), encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')
tier = {(r['nation'], r['region']): r['tier'] for r in rows('region')}
eng = collections.defaultdict(dict)
for r in rows('cpop'):
    if r['className'] == '技師': eng[(r['nation'], r['region'])][int(r['quarter'])] = float(r['popK'])
spec = {((r['nation'], r['region']), int(r['quarter'])): float(r['specialistInK'] or 0) for r in rows('popclose')}
print('国\t州\t分類\t初めて正の四半期\t最大のpopK\tその四半期の招聘(千人)')
for k in sorted(eng):
    if tier.get(k) != 'Colonial': continue
    v = eng[k]; qs = sorted(v); mx = max(v.values())
    if v[qs[0]] > 0: cls, fq = '開幕から正', qs[0]
    elif mx > 0: cls = '後から正'; fq = min(q for q in qs if v[q] > 0)
    else: cls, fq = 'ずっと0', None
    sp = spec.get((k, fq), 0) if fq is not None else 0
    print(f"{k[0]}\t{k[1]}\t{cls}\t{'' if fq is None else 'q' + str(fq)}\t{mx:.4g}\t{sp:.3g}")
