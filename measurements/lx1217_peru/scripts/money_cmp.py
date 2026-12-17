#!/usr/bin/env python3
"""国の 銀の値・金銀の比・物価・基礎貨幣 を年ごとに出す。
使い方：money_cmp.py <ins のフォルダ> <種> <国> [首都の州]
  銀の値・金の値 = mintreg の priceAg・priceAu（首都の州、その年の四半期の平均）
  金/銀 = 金の値 ÷ 銀の値（同じ州・同じ四半期で割ってから年で平均）
  物価 = nation の priceLevel（その年の四半期の平均）
  広い貨幣 = stock の totalMoneyStock（その年の最後の四半期）
  基礎貨幣 = mintcap の cover（基礎貨幣÷広い貨幣、その年の最後の四半期）× 広い貨幣"""
import csv, sys, os, collections
csv.field_size_limit(10 ** 9)
d, s, nat = sys.argv[1], sys.argv[2], sys.argv[3]
cap = sys.argv[4] if len(sys.argv) > 4 else 'マドリード'
def rows(n):
    with open(os.path.join(d, f'{n}_s{s}.tsv'), encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')
ag = collections.defaultdict(list); au = collections.defaultdict(list); ra = collections.defaultdict(list)
for r in rows('mintreg'):
    if r['nation'] == nat and r['region'] == cap:
        y = int(r['year']); a, b = float(r['priceAg']), float(r['priceAu'])
        ag[y].append(a); au[y].append(b)
        if a > 0: ra[y].append(b / a)
pl = collections.defaultdict(list)
for r in rows('nation'):
    if r['nation'] == nat: pl[int(r['year'])].append(float(r['priceLevel']))
cv = {}
for r in rows('mintcap'):
    if r['nation'] == nat: cv[int(r['year'])] = float(r['cover'])
br = {}
for r in rows('stock'):
    if r['nation'] == nat and r['time'].startswith('q'): br[int(r['year'])] = float(r['totalMoneyStock'])
m = lambda v: sum(v) / len(v) if v else float('nan')
print('year\t銀の値\t金の値\t金/銀\t物価\t広い貨幣\t基礎貨幣')
for y in sorted(set(ag) | set(pl)):
    b = br.get(y, float('nan')); c = cv.get(y, float('nan'))
    print(f"{y}\t{m(ag[y]):.4f}\t{m(au[y]):.4f}\t{m(ra[y]):.3f}\t{m(pl[y]):.4f}\t{b:.0f}\t{b * c:.0f}")
