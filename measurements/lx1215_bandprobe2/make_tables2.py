#!/usr/bin/env python3
"""lx1215 bandprobe2：腕ごとの抜き出し（agg2.py の出力）から、報告の 1〜5 番の表を作る。

使い方：PYTHONUTF8=1 python3 -I make_tables2.py <抜き出しのフォルダ> <表の出力のフォルダ> A C12 D E
数の表のセルは「種 4 つの中央値 [最小, 最大]」。9国計は種ごとに 9 国を足してから中央値・最小・最大を取る。
州の値の中央値（張り付いた州の lastDemand・家事奉仕・上下水道）は、4 種の州を全部一緒にした中央値。
"""
import csv
import math
import os
import sys
from collections import defaultdict

NATIONS = ['フランス', 'イギリス', 'プロイセン', '清', 'ロシア', 'オスマン', 'オーストリア', '日本', 'アメリカ']
YEARS = list(range(1790, 1941, 10))
SERVICES = ['医療', '教育', '行政', '家事奉仕', '上下水道']
csv.field_size_limit(1 << 30)


def fnum(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return float('nan')


def fin(v):
    return [x for x in v if not (math.isnan(x) or math.isinf(x))]


def med(v):
    v = sorted(fin(v))
    n = len(v)
    return float('nan') if n == 0 else (v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2)


def fmt(v, cnt=False):
    if v is None or (isinstance(v, float) and math.isnan(v)):
        return '-'
    if isinstance(v, float) and math.isinf(v):
        return 'inf'
    if cnt:
        return f'{v:.0f}' if abs(v - round(v)) < 1e-9 else f'{v:.1f}'
    return f'{v:.3g}'


def cell(vals, cnt=False):
    f = fin(vals)
    if not f:
        return '-'
    m, lo, hi = med(f), min(f), max(f)
    return fmt(m, cnt) if lo == hi else f'{fmt(m, cnt)} [{fmt(lo, cnt)}, {fmt(hi, cnt)}]'


def read_long(path):
    d = defaultdict(dict)   # (metric, key, nation, scope, year) -> {seed: v}
    with open(path, encoding='utf-8') as f:
        next(f)
        for line in f:
            s, y, nm, sc, m, k, v = line.rstrip('\n').split('\t')
            d[(m, k, nm, sc, int(y))][int(s)] = fnum(v)
    return d


def read_rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f, delimiter='\t'))


def main():
    src, out = sys.argv[1], sys.argv[2]
    arms = sys.argv[3:]
    os.makedirs(out, exist_ok=True)
    L = {a: read_long(os.path.join(src, f'{a}_long.tsv')) for a in arms}

    def vals(a, m, k, nm, sc, y):
        d = L[a].get((m, k, nm, sc, y))
        return [] if d is None else [d[s] for s in sorted(d)]

    def total(a, m, k, sc, y):
        per = defaultdict(float); seen = set()
        for nm in NATIONS:
            for s, v in L[a].get((m, k, nm, sc, y), {}).items():
                if not math.isnan(v):
                    per[s] += v; seen.add(s)
        return [per[s] for s in sorted(seen)]

    def write(name, head, rows):
        with open(os.path.join(out, name), 'w', encoding='utf-8', newline='\n') as f:
            f.write('\t'.join(head) + '\n')
            for r in rows:
                f.write('\t'.join(r) + '\n')

    ycols = [str(y) for y in YEARS]

    # 1 番：数（9国計）と最大
    rows = []
    for a in arms:
        for g in SERVICES:
            for sc, scj in (('home', '本国'), ('colony', '植民地')):
                for m in ('n', 'ge20', 'ge1e3', 'ge1e5', 'ge1e6', 'naninf'):
                    rows.append([a, g, scj, m, '9国計'] + [cell(total(a, m, g, sc, y), True) for y in YEARS])
                rows.append([a, g, scj, 'max（4 種・9 国の最大）', '9国'] + [fmt(max(fin(sum((vals(a, 'max', g, nm, sc, y) for nm in NATIONS), [])), default=float('nan'))) for y in YEARS])
                for m in ('sellerZero', 'prodZero', 'bothPos') + (('colonyNoCpop',) if sc == 'colony' else ()) + (('workerZero',) if g == '上下水道' and sc == 'colony' else ()):
                    rows.append([a, g, scj, f'≥1e3 のうち {m} の州の数', '9国計'] + [cell(total(a, f'stuck_{m}_n', g, sc, y), True) for y in YEARS])
                if sc == 'colony':
                    for m in ('cpopCapAgree', 'cpopCapDisagree'):
                        rows.append([a, g, scj, f'≥1e3 のうち cpop と capacity の目安が {"合う" if m.endswith("Agree") else "合わない"} 州の数', '9国計'] + [cell(total(a, f'stuck_{m}_n', g, sc, y), True) for y in YEARS])
    write('1_stuck_counts.tsv', ['腕', '役務', '州', '値（州×年末の点・10 年ごと。値段÷(参照0.6×州の物価水準)）', '国'] + ycols, rows)

    # 1 番：lastDemand の中央値（張り付いた州を 4 種・9 国まとめて）
    rows = []
    for a in arms:
        p = os.path.join(src, f'{a}_stuck.tsv')
        R = read_rows(p) if os.path.exists(p) else []
        grp = defaultdict(list)
        for r in R:
            grp[(r['good'], r['scope'], r['bucket'], int(r['year']))].append(fnum(r['lastDemand']))
            grp[(r['good'], r['scope'], 'all', int(r['year']))].append(fnum(r['lastDemand']))
        for g in SERVICES:
            for sc, scj in (('home', '本国'), ('colony', '植民地')):
                for b in ('all', 'sellerZero', 'prodZero', 'bothPos'):
                    rows.append([a, g, scj, b] + [(f"{fmt(med(grp[(g, sc, b, y)]))} (n{len(grp[(g, sc, b, y)])})" if grp.get((g, sc, b, y)) else '-') for y in YEARS])
    write('1_stuck_lastDemand.tsv', ['腕', '役務', '州', '組（all＝≥1e3 の全部。sellerZero の本国は prodcap の capacity が全部 0 を目安にした数）'] + [f'{y}（中央値 (州の数 4 種の和)）' for y in YEARS], rows)

    # 2 番：家事奉仕の本国の州
    rows = []
    for a in arms:
        p = os.path.join(src, f'{a}_dom.tsv')
        if not os.path.exists(p):
            continue
        grp = defaultdict(list)
        for r in read_rows(p):
            grp[(r['nation'], int(r['year']))].append(r)
        for nm in ('イギリス', 'フランス', 'プロイセン', 'オスマン'):
            for y in range(1840, 1931, 10):
                R = grp.get((nm, y), [])
                if not R:
                    continue
                col = lambda c: [fnum(r[c]) for r in R]
                ds = col('demandOverSupply')
                rows.append([a, nm, str(y), str(len(R)),
                             fmt(med(col('lastDemand'))), fmt(med(col('lastProduced'))),
                             fmt(med(ds)), fmt(max(fin(ds), default=float('nan'))), str(sum(1 for x in ds if math.isinf(x))),
                             fmt(med(col('priceOverRef'))), fmt(max(fin(col('priceOverRef')), default=float('nan'))),
                             str(sum(1 for x in col('priceOverRefPl') if x >= 1e3)),
                             fmt(med(col('capacity'))), str(sum(1 for x in col('capacity') if not (x > 0))),
                             fmt(med(col('nationServantPopK')))])
    write('2_domestic_home.tsv', ['腕', '国', '年', '州×種の数', 'lastDemand 中央値', 'lastProduced 中央値', '需要÷供給 中央値', '需要÷供給 最大（供給 0 は除く）',
                                  '供給 0・需要正の州×種', '値段÷参照(0.6) 中央値', '値段÷参照 最大', '値段÷(参照×物価)≥1e3 の州×種', 'capacity 中央値（prodcap_s）',
                                  'capacity 0 の州×種', '国の使用人 popK（pop_s の C 行・4 種の中央値）'], rows)

    # 3 番：上下水道の本国の州（国ごとのまとめ）と北京
    rows = []; bj = []
    for a in arms:
        p = os.path.join(src, f'{a}_sewer.tsv')
        if not os.path.exists(p):
            continue
        grp = defaultdict(list)
        for r in read_rows(p):
            if r['region'] == '北京':
                bj.append([a] + [r[c] for c in ('seed', 'year', 'q', 'tier', 'lastDemand', 'lastProduced', 'stock', 'targetStock', 'price', 'inputPricePerUnit', 'regionPriceLevel', 'priceOverRefPl', 'capacity')])
            if r['tier'] == 'Colonial':
                continue
            grp[(r['nation'], int(r['year']))].append(r)
        for nm in ('清', 'プロイセン', 'フランス', 'イギリス'):
            for y in YEARS:
                R = grp.get((nm, y), [])
                if not R:
                    continue
                col = lambda c: [fnum(r[c]) for r in R]
                rows.append([a, nm, str(y), str(len(R))] + [fmt(med(col(c))) for c in ('lastDemand', 'lastProduced', 'stock', 'targetStock', 'price', 'inputPricePerUnit', 'priceOverRefPl', 'capacity')]
                            + [str(sum(1 for x in col('lastProduced') if not (x > 0))), str(sum(1 for x in col('stock') if not (x > 0))),
                               str(sum(1 for x in col('priceOverRefPl') if x >= 1e3)), fmt(max(fin(col('priceOverRefPl')), default=float('nan')))])
    write('3_sewer_home.tsv', ['腕', '国', '年', '州×種の数', 'lastDemand', 'lastProduced', 'stock', 'targetStock', 'price', 'inputPricePerUnit', '値段÷(参照×物価)', 'capacity',
                               '産出 0 の州×種', '在庫 0 の州×種', '≥1e3 の州×種', '値段÷(参照×物価) 最大'], rows)
    bj.sort(key=lambda r: (r[0], int(r[1]), int(r[2])))
    write('3_sewer_beijing.tsv', ['腕', 'seed', 'year', 'q', 'tier', 'lastDemand', 'lastProduced', 'stock', 'targetStock', 'price', 'inputPricePerUnit', 'regionPriceLevel', '値段÷(参照×物価)', 'capacity'], bj)

    rows = []
    for a in arms:
        for nm in NATIONS:
            for lab, m, k, sc in (('上下水道の請求（claimInfra・年の和）', 'fiscal_claimYear', 'claimInfraPerMonth', 'nation'),
                                  ('上下水道の請求÷請求の総額', 'fiscal_infraOverClaim', '', 'nation'),
                                  ('行政の払い（ledgerAdmin・年の和）', 'fiscal_out', 'Admin', 'nation'),
                                  ('払いの率（payRateShare・月の平均）', 'fiscal_mean', 'payRateShare', 'nation'),
                                  ('行政の充足（adminFillShare・月の平均）', 'fiscal_mean', 'adminFillShare', 'nation'),
                                  ('lockSewer 本国', 'capvan', 'lockSewer', 'home'), ('lockSewer 植民地', 'capvan', 'lockSewer', 'colonial'),
                                  ('lockInputBlockedN 本国', 'capvan', 'lockInputBlockedN', 'home'), ('lockInputBlockedN 植民地', 'capvan', 'lockInputBlockedN', 'colonial')):
                rows.append([a, lab, nm] + [cell(vals(a, m, k, nm, sc, y)) for y in YEARS])
    write('3_sewer_fiscal_capvan.tsv', ['腕', '値（fiscal_s は 12 か月・capvan_s は 4 四半期の和）', '国'] + ycols, rows)

    # 4 番：主食でない財の本国の中央値の比（D÷A・E÷A）
    base = 'A'
    for a in [x for x in arms if x != base]:
        keys = {(k, nm, y) for (m, k, nm, sc, y) in L[a] if m == 'g4_priceMed'}
        per_good = defaultdict(lambda: {'p': [], 'd': []})
        detail = []
        for (g, nm, y) in sorted(keys):
            pa, pb = med(vals(a, 'g4_priceMed', g, nm, 'home', y)), med(vals(base, 'g4_priceMed', g, nm, 'home', y))
            da, db = med(vals(a, 'g4_demMed', g, nm, 'home', y)), med(vals(base, 'g4_demMed', g, nm, 'home', y))
            rp = pa / pb if pb and pb > 0 else float('nan')
            rd = da / db if db and db > 0 else float('nan')
            per_good[g]['p'].append(rp); per_good[g]['d'].append(rd)
            detail.append([g, nm, str(y), fmt(pb), fmt(pa), fmt(rp), fmt(db), fmt(da), fmt(rd)])
        write(f'4_goods_{a}_over_{base}_detail.tsv', ['財', '国', '年', f'値段 {base}', f'値段 {a}', '値段の比', f'lastDemand {base}', f'lastDemand {a}', 'lastDemand の比'], detail)
        rows = []
        for g, d in sorted(per_good.items()):
            p, q = fin(d['p']), fin(d['d'])
            rows.append([g, str(len(p)), fmt(med(p)), str(sum(1 for x in p if x > 1.5)), str(sum(1 for x in p if x < 1 / 1.5)),
                         fmt(med(q)), str(sum(1 for x in q if x > 1.5)), str(sum(1 for x in q if x < 1 / 1.5)),
                         '★' if (med(p) > 1.5 or med(p) < 1 / 1.5 or med(q) > 1.5 or med(q) < 1 / 1.5) else ''])
        write(f'4_goods_{a}_over_{base}.tsv', ['財', '国×年の数', '値段の比の中央値', '値段の比>1.5 の国×年', '値段の比<1/1.5 の国×年',
                                              'lastDemand の比の中央値', 'lastDemand の比>1.5', 'lastDemand の比<1/1.5', '中央値が 1.5 倍の外'], rows)

    # 5 番：行政・教育の払い ÷ 国の支出
    rows = []
    for a in arms:
        for lab, k in (('行政の払い÷国の支出', 'Admin'), ('教育の払い÷国の支出', 'Education')):
            for nm in NATIONS:
                rows.append([a, lab, nm] + [cell(vals(a, 'fiscal_share', k, nm, 'nation', y)) for y in YEARS])
    write('5_fiscal.tsv', ['腕', '値（その年の 12 か月の和）', '国'] + ycols, rows)
    print('書いた：', sorted(os.listdir(out)))


if __name__ == '__main__':
    main()
