#!/usr/bin/env python3
"""lx1216 sewer：agg4.py の抜き出し（ext/<腕>_*.tsv[.gz]）と各バッチの report.txt・cost.txt から表を作る。

使い方：PYTHONUTF8=1 python3 -I make_tables4.py <抜き出しのフォルダ> <走りのフォルダ（arm_*）> <表の出力フォルダ>
種をまたぐ値は中央値（種ごとの値の中央値）。年は年末（1783＋q÷4）。
"""
import csv
import gzip
import math
import os
import re
import sys
from collections import defaultdict

ARMS = {'W0': ['W0_a', 'W0_b', 'W0_c'], 'W1': ['W1_a', 'W1_b', 'W1_c'], 'W2': ['W2'], 'W4': ['W4']}
NATIONS = ['イギリス', 'フランス', 'プロイセン', '清', 'ロシア', 'オスマン', 'オーストリア', '日本', 'アメリカ']
DEC = list(range(1790, 1941, 10))
csv.field_size_limit(1 << 30)


def fnum(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return float('nan')


def ok(x):
    return not (math.isnan(x) or math.isinf(x))


def med(v):
    v = sorted(x for x in v if ok(x))
    n = len(v)
    if n == 0:
        return float('nan')
    return v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2


def rd(path):
    for p in (path, path + '.gz'):
        if os.path.exists(p):
            f = gzip.open(p, 'rt', encoding='utf-8') if p.endswith('.gz') else open(p, encoding='utf-8')
            with f:
                r = csv.DictReader(f, delimiter='\t')
                yield from r
            return


def load(ext, arm, kind):
    out = []
    for part in ARMS[arm]:
        out.extend(rd(os.path.join(ext, f'{part}_{kind}.tsv')))
    return out


def g(x, nd=3):
    if not ok(x):
        return ''
    if x == 0:
        return '0'
    a = abs(x)
    if a >= 1e4 or a < 1e-3:
        return f'{x:.{nd}g}'
    return f'{x:.{nd}g}' if a < 1 else f'{x:.{max(nd, len(str(int(a))))}g}'


def write(path, head, rows):
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\t'.join(head) + '\n')
        for r in rows:
            f.write('\t'.join(str(x) for x in r) + '\n')


def rundir(runs, p):
    d = os.path.join(runs, f'arm_{p}')
    return d if os.path.isdir(d) else os.path.join(runs, p)


def main():
    ext, runs, outd = sys.argv[1:4]
    os.makedirs(outd, exist_ok=True)
    arms = [a for a in ARMS if all(os.path.exists(os.path.join(ext, f'{p}_ww.tsv')) or os.path.exists(os.path.join(ext, f'{p}_ww.tsv.gz')) for p in ARMS[a])]
    D = {a: {k: load(ext, a, k) for k in ['ww', 'pop', 'goods', 'cem', 'crit', 'build']} for a in arms}

    # 0：腕のまとめ（崩れた種・物価 5 超・損失を信用で埋める旗・CPU）
    rows0 = []
    cpu = {}
    for a in arms:
        crit = D[a]['crit']
        seeds = sorted({int(r['seed']) for r in crit})
        col = [int(r['seed']) for r in crit if r['kind'] == 'q0' and r['value'] != '']
        q0s = {int(r['seed']): r['value'] for r in crit if r['kind'] == 'q0'}
        pl5_9 = sum(int(r['value']) for r in crit if r['kind'] == 'pl5' and r['nation'] in NATIONS)
        pl5_o = sum(int(r['value']) for r in crit if r['kind'] == 'pl5' and r['nation'] == '他')
        nq9 = sum(int(r['value']) for r in crit if r['kind'] == 'nq' and r['nation'] in NATIONS)
        flags, fails, cpus, walls, gq = [], [], [], [], []
        for p in ARMS[a]:
            rp = os.path.join(rundir(runs, p), 'report.txt')
            txt = open(rp, encoding='utf-8').read() if os.path.exists(rp) else ''
            m = re.search(r'損失financing率が高い[：:]\s*(\d+)\s*/\s*(\d+)', txt)
            flags.append(f'{m.group(1)}/{m.group(2)}' if m else '0')
            m = re.search(r'ハーネス不合格[：:]\s*(\d+)\s*/\s*(\d+)', txt)
            fails.append(f'{m.group(1)}/{m.group(2)}' if m else '-')
            cp = os.path.join(rundir(runs, p), 'cost.txt')
            ct = open(cp, encoding='utf-8').read() if os.path.exists(cp) else ''
            m = re.search(r'1試合あたりの CPU\s*([\d.]+)\s*秒', ct)
            if m:
                cpus.append(float(m.group(1)))
            m = re.search(r'バッチの壁\s*([\d.]+)\s*秒', ct)
            if m:
                walls.append(float(m.group(1)))
        cpu[a] = sum(cpus) / len(cpus) if cpus else float('nan')
        rows0.append([a, len(seeds), len(col), ','.join(f'{s}:q{q0s[s]}' for s in col), pl5_9, nq9, pl5_o, ' '.join(flags), ' '.join(fails),
                      ' '.join(f'{c:.0f}' for c in cpus), ' '.join(f'{w:.0f}' for w in walls)])
    for r in rows0:
        c0 = cpu.get('W0', float('nan'))
        r.append(g((cpu[r[0]] / c0 - 1) * 100, 2) + '%' if ok(c0) and ok(cpu[r[0]]) else '')
    write(os.path.join(outd, '0_arms.tsv'), ['arm', 'seeds', 'collapsed', 'collapsedSeeds:q0', 'pl5_9nations_quarters', 'nations9_quarters', 'pl5_other_quarters',
                                             'lossFinancingFlag(perBatch)', 'harnessFail(perBatch)', 'cpuPerGameSec(perBatch)', 'batchWallSec(perBatch)', 'cpuVsW0'], rows0)

    # 1：水道局（国×10 年・本国（H）・製法は全て）
    for a in arms:
        by = defaultdict(lambda: defaultdict(list))
        for r in D[a]['ww']:
            if r['scope'] != 'H' or r['recipe'] != '*':
                continue
            y = int(r['year'])
            if y not in DEC:
                continue
            k = (r['nation'], y)
            n = fnum(r['regions'])
            by[k]['prodShare'].append(fnum(r['producing']) / n if n > 0 else float('nan'))
            by[k]['producing'].append(fnum(r['producing'])); by[k]['regions'].append(n)
            for c in ['pfMed', 'fillMed', 'matFillMed', 'monthsUnsold', 'priceMed', 'infraFillW', 'diseaseW', 'output', 'prodPfPos', 'prodPf0', 'prodPf0Tail',
                      'buyOverNeed', 'monthsUnsoldBuy', 'priceOverMcMed', 'capOverNeed']:
                by[k][c].append(fnum(r[c]))
        rows = []
        for nm in NATIONS:
            for y in DEC:
                d = by.get((nm, y))
                if not d:
                    continue
                rows.append([nm, y, g(med(d['regions'])), g(med(d['producing'])), g(med(d['prodShare'])), g(med(d['prodPfPos'])), g(med(d['prodPf0'])), g(med(d['prodPf0Tail'])),
                             g(med(d['pfMed'])), g(med(d['fillMed'])), g(med(d['matFillMed'])), g(med(d['buyOverNeed'])), g(med(d['priceOverMcMed'])),
                             g(med(d['monthsUnsoldBuy'])), g(med(d['capOverNeed'])), g(med(d['priceMed'])), g(med(d['infraFillW'])), g(med(d['diseaseW'])), g(med(d['output']))])
        write(os.path.join(outd, f'1_waterworks_{a}.tsv'), ['nation', 'year', 'homeRegions', 'producingRegions', 'producingShare', 'producing_pf>0', 'producing_pf=0', 'pf=0_decayTail',
                                                            'profitFactorMed', 'inputFillMed', 'materialFillMed', 'buy/need', 'price/unitCostMed',
                                                            'unsoldMonths(ofMonthlyBuy)', 'capacity/need', 'priceMed', 'infraFill(popW)', 'diseasePressure(popW)', 'outputSum'], rows)

    # 2：人口・死亡率・医療の必要（国×10 年）
    for a in arms:
        by = defaultdict(lambda: defaultdict(list))
        for r in D[a]['pop']:
            y = int(r['year'])
            if y not in DEC:
                continue
            for c in ['popK', 'cdrPerMille', 'homePopK', 'homeHealthDemand', 'homeHealthPriceMed']:
                by[(r['nation'], y)][c].append(fnum(r[c]))
        rows = [[nm, y] + [g(med(by[(nm, y)][c]), 4) for c in ['popK', 'cdrPerMille', 'homePopK', 'homeHealthDemand', 'homeHealthPriceMed']]
                for nm in NATIONS for y in DEC if (nm, y) in by]
        write(os.path.join(outd, f'2_population_{a}.tsv'), ['nation', 'year', 'popK', 'deathRatePerMille', 'homePopMillions', 'homeHealthDemand', 'homeHealthPriceMed'], rows)

    # 3：財（本国の値段の比・配給）と建設（国×10 年）
    for a in arms:
        by = defaultdict(lambda: defaultdict(list))
        for r in D[a]['goods']:
            y = int(r['year'])
            if y not in DEC or r['scope'] != 'H':
                continue
            k = (r['nation'], y)
            if r['good'] == 'build':
                by[k]['sites'].append(fnum(r['ratioMed']))
            elif r['good'] == 'wwIron':
                by[k]['wwIronDemand'].append(fnum(r['demand']))
            elif r['good'] == 'facilities':
                by[k]['facilities'].append(fnum(r['ratioMed']))
            else:
                gd = r['good']
                by[k][gd + 'Ratio'].append(fnum(r['ratioMed'])); by[k][gd + 'Ration'].append(fnum(r['rationMed']))
                by[k][gd + 'Demand'].append(fnum(r['demand'])); by[k][gd + 'Produced'].append(fnum(r['produced']))
        for r in D[a]['build']:
            y = int(r['year'])
            if y in DEC:
                k = (r['nation'], y)
                for c in ['builtYear', 'startedYear', 'buildingProducedYear']:
                    by[k][c].append(fnum(r[c]))
        cols = [f'{gd}{c}' for gd in ['iron', 'cement', 'clay', 'coal', 'steel'] for c in ['Ratio', 'Ration']] + ['ironDemand', 'wwIronDemand', 'cementDemand', 'cementProduced',
                'facilities', 'sites', 'builtYear', 'startedYear', 'buildingProducedYear']
        rows = [[nm, y] + [g(med(by[(nm, y)][c])) for c in cols] for nm in NATIONS for y in DEC if (nm, y) in by]
        write(os.path.join(outd, f'3_goods_build_{a}.tsv'), ['nation', 'year'] + cols, rows)

    # 4：セメントの値段の床（州×月の数・種ごとの和の中央値・10 年ごとに寄せる）
    rows = []
    for a in arms:
        by = defaultdict(lambda: defaultdict(lambda: [0.0] * 8))
        for r in D[a]['cem']:
            y = int(r['year']); dec = (y // 10) * 10
            nm = r['nation']
            v = [fnum(r[c]) for c in ['regionMonths', 'floor0105', 'below002', 'below01', 'regionMonthsHome', 'floor0105Home', 'below002Home', 'below01Home']]
            for grp in ([nm, '*'] if nm in NATIONS else ['他', '*']):
                acc = by[(grp, dec)][int(r['seed'])]
                for i in range(8):
                    acc[i] += v[i] if ok(v[i]) else 0
        for (grp, dec), sd in sorted(by.items(), key=lambda t: (t[0][0], t[0][1])):
            rows.append([a, grp, dec] + [g(med([x[i] for x in sd.values()]), 4) for i in range(8)])
    write(os.path.join(outd, '4_cement_floor.tsv'), ['arm', 'nation', 'decade', 'regionMonths', 'floor<0.0105', '<0.02', '<0.1', 'regionMonthsHome', 'floorHome', '<0.02Home', '<0.1Home'], rows)

    # 5：W1 と W0 の差（英仏普・1790〜1860 の本国の産出のある州・InfraFill・疫病圧・1860 と 1900 の人口）
    rows = []
    if 'W0' in arms and 'W1' in arms:
        def wwv(a, nm, y, c):
            v = [fnum(r[c]) if c != 'producing' else fnum(r['producing']) for r in D[a]['ww'] if r['scope'] == 'H' and r['recipe'] == '*' and r['nation'] == nm and int(r['year']) == y]
            return med(v)
        for nm in ['イギリス', 'フランス', 'プロイセン', '清']:
            for y in range(1790, 1861, 10):
                a0 = [wwv('W0', nm, y, c) for c in ['producing', 'infraFillW', 'diseaseW']]
                a1 = [wwv('W1', nm, y, c) for c in ['producing', 'infraFillW', 'diseaseW']]
                rows.append([nm, y, g(a0[0]), g(a1[0]), g(a0[1]), g(a1[1]), g(a0[2]), g(a1[2]), '', '', '', ''])
            for y in [1860, 1900]:
                p0 = med([fnum(r['popK']) for r in D['W0']['pop'] if r['nation'] == nm and int(r['year']) == y])
                p1 = med([fnum(r['popK']) for r in D['W1']['pop'] if r['nation'] == nm and int(r['year']) == y])
                h0 = med([fnum(r['homePopK']) for r in D['W0']['pop'] if r['nation'] == nm and int(r['year']) == y])
                h1 = med([fnum(r['homePopK']) for r in D['W1']['pop'] if r['nation'] == nm and int(r['year']) == y])
                rows.append([nm, f'pop{y}', '', '', '', '', '', '', g(p0, 5), g(p1, 5), g(h0, 5), g(h1, 5)])
    write(os.path.join(outd, '5_W1_vs_W0.tsv'), ['nation', 'year', 'producingW0', 'producingW1', 'infraFillW0', 'infraFillW1', 'diseaseW0', 'diseaseW1',
                                               'popK_W0', 'popK_W1', 'homePopMillions_W0', 'homePopMillions_W1'], rows)

    # 6：採算 0 なのに産出のある州（9 国・全ての州・全ての年末の和・種の中央値）
    rows = []
    for a in arms:
        sd = defaultdict(lambda: [0.0] * 4)
        for r in D[a]['ww']:
            if r['scope'] != 'all' or r['recipe'] != '*':
                continue
            x = sd[r['seed']]
            x[0] += fnum(r['producing']); x[1] += fnum(r['prodPfPos']); x[2] += fnum(r['prodPf0']); x[3] += fnum(r['prodPf0Tail'])
        rows.append([a] + [g(med([v[i] for v in sd.values()]), 5) for i in range(4)])
    write(os.path.join(outd, '6_pf0_producing.tsv'), ['arm', 'producingRegionYears', 'pf>0', 'pf=0', 'pf=0_and_output=0.85xPrev'], rows)

    # 7：推定の計算量（cost.txt の計数の表・1 試合の平均の推定秒・バッチの平均）
    est = defaultdict(lambda: defaultdict(list))
    for a in arms:
        for p in ARMS[a]:
            cp = os.path.join(rundir(runs, p), 'cost.txt')
            if not os.path.exists(cp):
                continue
            on = False
            for line in open(cp, encoding='utf-8'):
                if line.startswith('計数'):
                    on = True; continue
                if on:
                    t = line.strip().split('\t')
                    if len(t) == 4 and t[0] != '名前':
                        est[t[0]][a].append(fnum(t[3]))
                    elif not line.startswith('  '):
                        on = False
    rows = []
    tot = defaultdict(float)
    for name, d in est.items():
        for a in arms:
            if d.get(a):
                tot[a] += sum(d[a]) / len(d[a])
    rows.append(['合計'] + [g(tot[a], 5) for a in arms] + [g((tot[a] / tot['W0'] - 1) * 100, 2) + '%' if tot.get('W0') else '' for a in arms])
    for name in sorted(est, key=lambda n: -max((sum(v) / len(v)) for v in est[n].values() if v)):
        d = est[name]
        m = {a: (sum(d[a]) / len(d[a]) if d.get(a) else float('nan')) for a in arms}
        rows.append([name] + [g(m[a], 4) for a in arms] + [g((m[a] / m['W0'] - 1) * 100, 2) + '%' if 'W0' in m and m['W0'] > 0 and ok(m[a]) else '' for a in arms])
    write(os.path.join(outd, '7_cost_estimate.tsv'), ['item'] + [f'{a}_estSec' for a in arms] + [f'{a}_vsW0' for a in arms], rows)

if __name__ == '__main__':
    main()
