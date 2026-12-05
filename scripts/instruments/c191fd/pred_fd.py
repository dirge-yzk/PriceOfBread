# (1634) c191fd の紙の台本：事前登録 measurements/m1634_20261205_prereg_fd.txt §4 の予言 Q1〜Q9 の量を腕と基線で並べ、帯の当たり・外れを出す（採否に使わない・記録）。
#   c190gd の pred_gd.py を写して足した（gdp・資本家・国営の席は同じ式）。足した量：aib_s の returnFundingCount・bestRegionCount・startedCount（1900〜1949）、
#   fiscal_s の ledgerFactoryBuildPerMonth（20 年ごとの和）、aib_s の新しい列 pendRegionPickCount・pendRegionStartedCount（1900〜1949・列が無い生は nan）。
# 使い方: python -I -X utf8 pred_fd.py arm=<ins> base=<ins> [side=M|S11] <種の起点> <種の終わり>
#   読むのは nation_s・class_s・fslot_s・aib_s・fiscal_s だけ（S11 の a11 にもある表）。エンジンの関数は呼ばない。
import csv, os, sys, statistics as st
csv.field_size_limit(10**9)

def rows(p):
    if not os.path.exists(p): return   # (1634) 追記 3：表が無い生（N1 の fslot_s など）はその量を nan にして先へ進む
    with open(p, encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')

def fl(x):
    try: return float(x)
    except Exception: return float('nan')

def seed(ins, s):
    d = {}
    nq = {}
    for r in rows(f'{ins}/nation_s{s}.tsv'):
        y = int(r['year'])
        if y not in (1850, 1950): continue
        nq.setdefault(y, r['quarter'])
        if r['quarter'] != nq[y]: continue
        d[f'gdp{y}'] = d.get(f'gdp{y}', 0) + fl(r['realGdpPerYear'])
    qy = {4 * (y - 1783) - 1: y for y in (1930, 1950)}
    for r in rows(f'{ins}/class_s{s}.tsv'):
        t = r['time']
        if not t.startswith('q') or int(t[1:]) not in qy or r['className'] != '資本家': continue
        k = f'capK{qy[int(t[1:])]}'
        d[k] = d.get(k, 0) + fl(r['sizeK'])
    fq = {}
    hdr = None
    for r in rows(f'{ins}/fslot_s{s}.tsv'):
        if hdr is None: hdr = set(r.keys())
        y = int(r['year'])
        if y != 1950: continue
        fq.setdefault(y, r['quarter'])
        if r['quarter'] != fq[y]: continue
        sc, bs = fl(r['scaleSum']), fl(r['builtScaleSum'])
        d['scale1950'] = d.get('scale1950', 0) + sc
        d['built1950'] = d.get('built1950', 0) + bs
        if sc > 0 and bs / sc > 0.5: d['stateReg1950'] = d.get('stateReg1950', 0) + 1
        for c in ('stateUnderCeil', 'stateUnderHalf', 'stateSeatGap'):
            if c in r: d[c + '1950'] = d.get(c + '1950', 0) + fl(r[c])
    d.setdefault('stateReg1950', 0)
    for r in rows(f'{ins}/aib_s{s}.tsv'):
        if 1900 <= int(r['year']) <= 1949:
            for c, k in (('startedCount', 'started1900_49'), ('returnFundingCount', 'retFund1900_49'), ('bestRegionCount', 'best1900_49'),
                         ('pendRegionPickCount', 'pendPick1900_49'), ('pendRegionStartedCount', 'pendStart1900_49')):
                d[k] = d.get(k, 0) + fl(r.get(c, 'nan'))
    for r in rows(f'{ins}/fiscal_s{s}.tsv'):
        y = int(r['year'])
        for a, b in PER20:
            if a <= y <= b: d[f'build{a}'] = d.get(f'build{a}', 0) - fl(r['ledgerFactoryBuildPerMonth'])
    g0, g1 = d.get('gdp1850', float('nan')), d.get('gdp1950', float('nan'))
    d['grow'] = g1 / g0 if g0 > 0 else float('nan')
    S = d.get('scale1950', 0)
    d['stateShare1950'] = d.get('built1950', 0) / S if S > 0 else float('nan')
    if S <= 0: d['stateReg1950'] = float('nan')
    d['seatPriv1950'] = S - d.get('built1950', 0)
    return d

def med(per, k):
    xs = [p[k] for p in per if k in p and p[k] == p[k]]
    return st.median(xs) if xs else float('nan')

def main():
    kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
    pos = [a for a in sys.argv[1:] if '=' not in a]
    sb, se = int(pos[0]), int(pos[1])
    seeds = range(sb, se + 1)
    arm = [seed(kw['arm'], s) for s in seeds]
    base = [seed(kw['base'], s) for s in seeds]
    print(f'# arm {kw["arm"]}  base {kw["base"]}  種 {sb}〜{se}')
    keys = ['gdp1850', 'gdp1950', 'grow', 'capK1930', 'capK1950', 'stateShare1950', 'stateReg1950', 'seatPriv1950', 'started1900_49',
            'retFund1900_49', 'best1900_49', 'pendPick1900_49', 'pendStart1900_49'] + [f'build{a}' for a, b in PER20]
    print('key\tbase_median\tarm_median\tarm/base')
    for k in keys:
        b, a = med(base, k), med(arm, k)
        print(f'{k}\t{b:.4g}\t{a:.4g}\t{(a / b if b and b == b and b != 0 else float("nan")):.3g}')
    low = sum(1 for p in arm if p['grow'] <= 0.6)
    print(f'grow 種ごと（腕）\t' + ' '.join(f's{s}={p["grow"]:.2f}' for s, p in zip(seeds, arm)) + f'\t史実の 1/10（0.6）以下の種 {low}/{len(arm)}')
    # 帯（§5・腕÷基線または腕の値・両側）＝記録
    def band(name, v, lo, hi):
        ok = lo <= v <= hi
        print(f'{name}\t値 {v:.4g}\t帯 {lo:g}〜{hi:g}\t{"当たり" if ok else "外れ"}')
    r = lambda k: med(arm, k) / med(base, k) if med(base, k) > 0 else float('nan')
    side = kw.get('side', 'M')
    band('Q1 AI の着工 1900〜1949 年（腕÷基線）', r('started1900_49'), *PB['Q1'])
    band('Q2 AI が予算で戻った回数 1900〜1949 年（腕÷基線）', r('retFund1900_49'), *PB['Q2'])
    band('Q3 AI の州の最良の数 1900〜1949 年（腕÷基線・狙いの量）', r('best1900_49'), *PB['Q3'])
    band(f'Q4 国営の席の割合 1950 年（腕の中央・{side}）', med(arm, 'stateShare1950'), *PB['Q4' + side])
    for a, b in PER20[2:]:
        band(f'Q5 国営の建設の支出 {a}〜{b}（腕÷基線）', r(f'build{a}'), *PB['Q5'])
    band(f'Q6 実質 GDP の伸び 1850→1950（腕の中央・{side}）', med(arm, 'grow'), *PB['Q6' + side])
    band('Q6b 実質 GDP の和 1850 年（腕÷基線）', r('gdp1850'), *PB['Q6b'])
    band('Q7 資本家の層 1930 年（腕÷基線）', r('capK1930'), *PB['Q7'])
    band('Q7b 資本家の層 1950 年（腕÷基線）', r('capK1950'), *PB['Q7b'])
    ps = [p['pendStart1900_49'] / p['started1900_49'] for p in arm if p.get('started1900_49', 0) > 0 and p.get('pendStart1900_49', float('nan')) == p.get('pendStart1900_49', float('nan'))]
    if ps: band('Q8 AI の着工のうち待ちのある州の着工の割合 1900〜1949 年（腕の中央・新しい列・狙いの量）', st.median(ps), *PB['Q8'])
    else: print('Q8 AI の着工のうち待ちのある州の着工の割合	列が無い（基線の生）')

PER20 = ((1783, 1819), (1820, 1859), (1860, 1899), (1900, 1929), (1930, 1950))
# 事前登録 §4 の帯（腕の前に固定・動かさない）
PB = {
    'Q1': (0.95, 1.40),
    'Q2': (0.85, 1.35),
    'Q3': (1.08, 1.45),
    'Q4M': (0.66, 0.78),
    'Q4S11': (0.67, 0.80),
    'Q5': (0.95, 1.25),
    'Q6M': (0.88, 1.10),
    'Q6S11': (0.82, 1.03),
    'Q6b': (0.97, 1.03),
    'Q7': (0.75, 1.30),
    'Q7b': (0.70, 1.40),
    'Q8': (0.08, 0.40),
}

main()
