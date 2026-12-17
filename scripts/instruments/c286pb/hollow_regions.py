#!/usr/bin/env python3
"""人の居る州で〈産出 0 が続く〉件を数える読み手（計器の表 region_s から）。
使い方：hollow_regions.py <region_s のファイル>... [--min 20] [--pop 1] [--qmax Q] [--list]
  (c286pb 写し：元は枝 lx/1217-peru 0d5067654 の measurements/lx1217_peru/scripts/hollow_regions.py・--qmax だけ足した)
  産出＝factoryOutputRefValuePerMonth＋extractionOutputRefValuePerMonth（参照価格建ての月の産出・工場と採掘）。
  人の居る＝populationK が --pop（千人）以上。
  件＝同じ州（州の名）で、人の居る四半期のうち産出が 0 の四半期が --min 以上続いた区間（持ち主の国が変わっても州で数える）。
  出力：ファイルごとに件の数。--list で件ごとに 州・始まり・終わり・長さ・その間の国・人口の中央値。"""
import csv, os, statistics, sys

csv.field_size_limit(10 ** 9)
args = [a for a in sys.argv[1:]]
MIN, POP, LIST, QMAX = 20, 1.0, False, None
files = []
i = 0
while i < len(args):
    a = args[i]
    if a == '--min':
        MIN = int(args[i + 1]); i += 2; continue
    if a == '--pop':
        POP = float(args[i + 1]); i += 2; continue
    if a == '--qmax':
        QMAX = int(args[i + 1]); i += 2; continue
    if a == '--list':
        LIST = True; i += 1; continue
    files.append(a); i += 1


def num(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return float('nan')


total = 0
for path in files:
    by = {}
    with open(path, encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            q = int(r['quarter'])
            if QMAX is not None and q > QMAX:
                continue
            out = num(r['factoryOutputRefValuePerMonth']) + num(r['extractionOutputRefValuePerMonth'])
            by.setdefault(r['region'], {})[q] = (out, num(r['populationK']), r['nation'])
    cases = []
    for reg, qs in by.items():
        run = []
        for q in sorted(qs) + [None]:
            v = qs.get(q) if q is not None else None
            hollow = v is not None and v[1] >= POP and v[0] == 0
            if hollow and (not run or q == run[-1] + 1):
                run.append(q); continue
            if len(run) >= MIN:
                nats = sorted({qs[k][2] for k in run})
                cases.append((reg, run[0], run[-1], len(run), '・'.join(nats), statistics.median(qs[k][1] for k in run)))
            run = [q] if hollow else []
    total += len(cases)
    print(f'{path}\t件の数\t{len(cases)}')
    if LIST:
        for c in sorted(cases, key=lambda x: (x[4], x[0])):
            print('\t'.join([c[0], f'q{c[1]}', f'q{c[2]}', str(c[3]), c[4], f'{c[5]:.0f}']))
if len(files) > 1:
    print(f'合計\t{total}')
