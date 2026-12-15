#!/usr/bin/env python3
"""lx1215 帯の計測：腕ごとの抜き出し（agg_arm.py の出力）から、読むための横長の表（年が列）を作る。

使い方：PYTHONUTF8=1 python3 -I make_tables.py <出力のフォルダ> A=<agg_A.tsv> C=<agg_C.tsv> Bp=<agg_Bp.tsv>
各セルは「種 4 つの中央値 [最小, 最大]」。「9国計」の行は、種ごとに 9 国を足してから中央値・最小・最大を取る。
"""
import math
import os
import sys
from collections import defaultdict

YEARS = list(range(1790, 1941, 10))
NATIONS = ['フランス', 'イギリス', 'プロイセン', '清', 'ロシア', 'オスマン', 'オーストリア', '日本', 'アメリカ']
SERVICES = ['医療', '教育', '行政', '家事奉仕', '上下水道']
LABORS = ['労働力', '高度労働力', '農業労働力']
CLASSES = ['医者', '官僚', '教師', '技師', '使用人', '工場労働者']
ARMS = ['A', 'C', 'Bp']
COUNT_STATS = {'n', 'ge20', 'ge1000', 'naninf', 'regionMonths', 'hitMonths'}


def med(v):
    v = sorted(v)
    n = len(v)
    return float('nan') if n == 0 else (v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2)


def fmt(v, is_count):
    if math.isnan(v):
        return 'nan'
    if is_count:
        return f'{v:.0f}' if abs(v - round(v)) < 1e-9 else f'{v:.1f}'
    return f'{v:.3g}'


def cell(vals, is_count):
    fin = [x for x in vals if not (math.isnan(x) or math.isinf(x))]
    if not fin:
        return '-' if not vals else 'nan'
    m, lo, hi = med(fin), min(fin), max(fin)
    s = fmt(m, is_count) if lo == hi else f'{fmt(m, is_count)} [{fmt(lo, is_count)}, {fmt(hi, is_count)}]'
    if len(fin) < len(vals):
        s += f' (nan {len(vals) - len(fin)})'
    return s


def main():
    outdir = sys.argv[1]
    os.makedirs(outdir, exist_ok=True)
    data = defaultdict(dict)   # (arm, metric, key, nation, year) -> {seed: value}
    for spec in sys.argv[2:]:
        arm, path = spec.split('=', 1)
        with open(path, encoding='utf-8') as f:
            next(f)
            for line in f:
                seed, year, nation, metric, key, value = line.rstrip('\n').split('\t')
                data[(arm, metric, key, nation, int(year))][int(seed)] = float(value)
    seeds = sorted({s for d in data.values() for s in d})

    def vals(arm, metric, key, nation, year):
        d = data.get((arm, metric, key, nation, year))
        return [] if d is None else [d[s] for s in sorted(d)]

    def total(arm, metric, key, year):
        out = []
        for s in seeds:
            got = [data[(arm, metric, key, n, year)][s] for n in NATIONS if s in data.get((arm, metric, key, n, year), {})]
            if got:
                out.append(sum(got))
        return out

    def write(name, head_cols, rows):
        with open(os.path.join(outdir, name), 'w', encoding='utf-8', newline='\n') as f:
            f.write('\t'.join(head_cols + [str(y) for y in YEARS]) + '\n')
            for r in rows:
                f.write('\t'.join(r) + '\n')

    for tag, goods in (('1_services', SERVICES), ('2_labor', LABORS)):
        rows = []
        for arm in ARMS:
            for g in goods:
                for st in ('p50', 'p90', 'hitShare', 'regionMonths'):
                    for n in NATIONS:
                        rows.append([arm, g, st, n] + [cell(vals(arm, 'band_' + st, g, n, y), st == 'regionMonths') for y in YEARS])
        write(f'{tag}_band_regionmonth.tsv', ['腕', '財', '値（州×月・値段÷(参照価格×州の物価水準)）', '国'], rows)
        rows = []
        for arm in ARMS:
            for g in goods:
                for sc, scj in (('home', '本国'), ('colony', '植民地')):
                    for st in ('n', 'pl_p50', 'pl_p90', 'pl_max', 'pl_ge20', 'pl_ge1000', 'ref_max', 'ref_ge20', 'ref_ge1000', 'pl_naninf'):
                        metric = f'snap_{sc}_{st}' if st != 'n' else f'snap_{sc}_n'
                        is_count = st.split('_')[-1] in COUNT_STATS
                        for n in NATIONS:
                            rows.append([arm, g, scj, st, n] + [cell(vals(arm, metric, g, n, y), is_count) for y in YEARS])
                        if is_count:
                            rows.append([arm, g, scj, st, '9国計'] + [cell(total(arm, metric, g, y), True) for y in YEARS])
        write(f'{tag}_snap_regionyearend.tsv', ['腕', '財', '州', '値（州×年末の点・10 年ごと。pl＝÷(参照価格×州の物価水準)・ref＝÷参照価格）', '国'], rows)

    rows = []
    for arm in ARMS:
        for c in CLASSES:
            for st in ('sizeK', 'earnPerCap', 'earnOverWorker'):
                for n in NATIONS:
                    rows.append([arm, c, st, n] + [cell(vals(arm, 'class_' + st, c, n, y), False) for y in YEARS])
    write('3_classes.tsv', ['腕', '階級', '値（sizeK＝人数（千）・earnPerCap＝1 人あたりの稼ぎ（月）・earnOverWorker＝÷工場労働者の 1 人あたり）', '国'], rows)

    rows = []
    for arm in ARMS:
        for st, m in (('人口（千）', 'pop_popK'), ('死亡率（千分率・年）', 'pop_cdrPerMille'), ('就学の充足', 'pop_eduFill'),
                      ('識字（pop_s）', 'pop_literacy'), ('識字（reform_s）', 'reform_literacy'), ('公教育の割合', 'pop_publicEdu')):
            for n in NATIONS:
                rows.append([arm, st, n] + [cell(vals(arm, m, '', n, y), False) for y in YEARS])
    write('4_people.tsv', ['腕', '値', '国'], rows)

    rows = []
    for arm in ARMS:
        for st, key in (('行政の払い÷国の支出', 'Admin'), ('教育の払い÷国の支出', 'Education')):
            for n in NATIONS:
                rows.append([arm, st, n] + [cell(vals(arm, 'fiscal_share', key, n, y), False) for y in YEARS])
    write('5_fiscal.tsv', ['腕', '値（その年の 12 か月の和）', '国'], rows)
    print('書いた：', sorted(x for x in os.listdir(outdir) if x.endswith('.tsv')))


if __name__ == '__main__':
    main()
