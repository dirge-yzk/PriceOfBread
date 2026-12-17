#!/usr/bin/env python3
"""腕と種ごとの要約の表。使い方：arm_summary.py <runs のフォルダ> <腕:種>...
  ペルーの採掘・銀＝peru 州の region_s・mintreg の 1799〜1803 年の四半期の平均
  銀の値・金/銀・物価＝スペインの首都の mintreg と nation（1795〜1803 年の平均）
  広い貨幣・基礎貨幣＝1803 年の最後の四半期（基礎貨幣＝mintcap の cover × stock の totalMoneyStock）
  分離＝ペルー州の持ち主の国がスペイン以外になった四半期があったか"""
import csv, sys, os, subprocess
csv.field_size_limit(10 ** 9)
root = sys.argv[1]
def rows(d, n, s):
    with open(os.path.join(d, f'{n}_s{s}.tsv'), encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')
m = lambda v: sum(v) / len(v) if v else float('nan')
here = os.path.dirname(os.path.abspath(__file__))
print('腕\t種\tペルー採掘(1799-03)\tペルー銀(1799-03)\t分離\t空洞の件(20四半期)\t空洞の州\t銀の値\t金/銀\t物価\t広い貨幣1803\t基礎貨幣1803')
for a in sys.argv[2:]:
    arm, s = a.split(':'); d = os.path.join(root, arm, 's' + s, 'ins')
    ext, sec = [], False
    for r in rows(d, 'region', s):
        if r['region'] == 'ペルー':
            if int(r['year']) >= 1799: ext.append(float(r['extractionOutputRefValuePerMonth']))
            if r['nation'] != 'スペイン': sec = True
    ag, agp, ra, pl = [], [], [], []
    for r in rows(d, 'mintreg', s):
        y = int(r['year'])
        if r['region'] == 'ペルー' and y >= 1799: agp.append(float(r['prodAg']))
        if r['nation'] == 'スペイン' and r['region'] == 'マドリード' and y >= 1795:
            a1, b1 = float(r['priceAg']), float(r['priceAu']); ag.append(a1)
            if a1 > 0: ra.append(b1 / a1)
    for r in rows(d, 'nation', s):
        if r['nation'] == 'スペイン' and int(r['year']) >= 1795: pl.append(float(r['priceLevel']))
    cov = [float(r['cover']) for r in rows(d, 'mintcap', s) if r['nation'] == 'スペイン'][-1]
    br = [float(r['totalMoneyStock']) for r in rows(d, 'stock', s) if r['nation'] == 'スペイン' and r['time'].startswith('q')][-1]
    out = subprocess.run([sys.executable, '-I', os.path.join(here, 'hollow_regions.py'), os.path.join(d, f'region_s{s}.tsv'), '--list'], capture_output=True, text=True, encoding='utf-8').stdout.strip().split('\n')
    n = out[0].split('\t')[-1]; names = ','.join(l.split('\t')[0] for l in out[1:] if l)
    print(f"{arm}\t{s}\t{m(ext):.1f}\t{m(agp):.1f}\t{'あり' if sec else 'なし'}\t{n}\t{names or '-'}\t{m(ag):.4f}\t{m(ra):.3f}\t{m(pl):.4f}\t{br:.0f}\t{br*cov:.0f}")
