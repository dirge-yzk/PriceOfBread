# (1630) gd の紙の台本：事前登録の予言 P1〜P7 の量を腕と基線で並べ、帯の当たり・外れを出す（採否に使わない・記録）。
# 使い方: python -I -X utf8 pred_gd.py arm=<ins> base=<ins> [side=M|S11] <種の起点> <種の終わり>（side は P1 の帯だけを選ぶ・既定 M）
#   読むのは nation_s・class_s・fslot_s・aib_s だけ（S11 の a11 にもある表）。エンジンの関数は呼ばない。
#   帯は事前登録 measurements/m1630_20261205_prereg_gd.txt §5 の表をそのまま写した（腕の前に固定・動かさない）。
import csv, sys, statistics as st
csv.field_size_limit(10**9)

def rows(p):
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
        if 1900 <= int(r['year']) <= 1949: d['started1900_49'] = d.get('started1900_49', 0) + fl(r['startedCount'])
    g0, g1 = d.get('gdp1850', float('nan')), d.get('gdp1950', float('nan'))
    d['grow'] = g1 / g0 if g0 > 0 else float('nan')
    S = d.get('scale1950', 0)
    d['stateShare1950'] = d.get('built1950', 0) / S if S > 0 else float('nan')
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
            'stateUnderCeil1950', 'stateUnderHalf1950', 'stateSeatGap1950']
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
    band(f'P1 実質 GDP の伸び 1850→1950（腕の中央・{side}）', med(arm, 'grow'), *PB['P1' + side])
    band('P2 実質 GDP の和 1850 年（腕÷基線）', r('gdp1850'), *PB['P2'])
    band('P3 資本家の層 1930 年（腕÷基線）', r('capK1930'), *PB['P3'])
    band('P3b 資本家の層 1950 年（腕÷基線）', r('capK1950'), *PB['P3b'])
    band('P4 国営の席の割合 1950 年（腕の中央）', med(arm, 'stateShare1950'), *PB['P4'])
    band('P4b 国営が過半の州 1950 年（腕÷基線）', r('stateReg1950'), *PB['P4b'])
    band('P6 民間の席 1950 年（腕÷基線）', r('seatPriv1950'), *PB['P6'])
    gp = [p['stateSeatGap1950'] / p['built1950'] for p in arm if 'stateSeatGap1950' in p and p.get('built1950', 0) > 0]
    if gp:
        band('P7 国営の目標の席と国営の席の差÷国営の席 1950 年（腕の中央・新しい列）', st.median(gp), *PB['P7'])

# 事前登録 §5 の帯（腕の前に固定）
PB = {
    'P1M': (0.80, 1.00),   # M の基線 0.84
    'P1S11': (0.68, 0.95), # S11 の基線 0.70
    'P2': (0.95, 1.05),
    'P3': (0.60, 1.60),
    'P3b': (0.50, 2.00),
    'P4': (0.58, 0.85),
    'P4b': (1.00, 1.60),
    'P6': (0.75, 1.15),
    'P7': (-0.25, 0.25),
}

main()
