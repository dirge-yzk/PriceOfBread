#!/usr/bin/env python3
"""opjump 追加：清の農村と都市の移りの駆動（計器 urxpd）を年ごとに。使い方：agg_urx.py <runs> <出力のフォルダ>
urxpd は本国の格（Core）の州×月で、PopDecision.Run と同じ式を組み直して、州の対の人数（農村＋都市）で重みをつけて足した物。
重みつきの平均＝w<列>の和 ÷ sumTotal の和（年の 4 四半期を足してから割る）。"""
import csv, glob, math, os, statistics, sys

RUNS, OUT = sys.argv[1], sys.argv[2]
ARM_ORDER = ['W20', 'A3F', 'W20F', 'A3FK', 'A3FKU']
YEARS = range(1783, 1798)
COLS = [('目標の割合（シグモイド）', 'wTargetPre'), ('今の都市の割合（対の中）', 'wCur'), ('z＝稼ぎの差÷温度', 'wZ'),
        ('工場労働者（都市）1人あたりの稼ぎ（現金・月）', 'wIncU'), ('農民（農村）1人あたりの稼ぎ（現金・月）', 'wIncR'),
        ('農民 1人あたりの自給の値（月）', 'wSubV'), ('都市の家賃（月）', 'wHousU')]
csv.field_size_limit(10 ** 9)


def num(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return math.nan


out = []
for arm in ARM_ORDER:
    sds = sorted(glob.glob(os.path.join(RUNS, f'{arm}_q*', 's*')))
    sds = [d for d in sds if os.path.exists(os.path.join(d, 'done.txt')) and glob.glob(os.path.join(d, 'ins', 'urxpd_s*.tsv'))]
    if not sds:
        continue
    acc = {}
    for sd in sds:
        p = glob.glob(os.path.join(sd, 'ins', 'urxpd_s*.tsv'))[0]
        sums = {}
        with open(p, encoding='utf-8', newline='') as f:
            for r in csv.DictReader(f, delimiter='\t'):
                if r['nation'] != '清':
                    continue
                y = int(r['year'])
                if y not in YEARS:
                    continue
                e = sums.setdefault(y, {})
                for c in ['sumTotal', 'sumFlowPos', 'sumFlowNeg', 'regionMonths'] + [c for _, c in COLS]:
                    e[c] = e.get(c, 0.0) + num(r[c])
        for y, e in sums.items():
            t = e['sumTotal']
            for lab, c in COLS:
                acc.setdefault((y, lab), []).append(e[c] / t if t > 0 else math.nan)
            acc.setdefault((y, '農村→都市の流れ（千人・年・式の値）'), []).append(e['sumFlowPos'])
            acc.setdefault((y, '都市→農村の流れ（千人・年・式の値）'), []).append(e['sumFlowNeg'])
    for (y, lab), v in sorted(acc.items()):
        v = [x for x in v if not math.isnan(x)]
        out.append([arm, '清', str(y), lab, len(v), statistics.median(v), min(v), max(v)])
with open(os.path.join(OUT, '10_qing_migration_drive.tsv'), 'w', encoding='utf-8', newline='\n') as f:
    f.write('腕\t国\t年\t項目\t種の数\t中央値\t最小\t最大\n')
    for r in out:
        f.write('\t'.join(x if isinstance(x, str) else (str(x) if isinstance(x, int) else f'{x:.6g}') for x in r) + '\n')
print(len(out))
