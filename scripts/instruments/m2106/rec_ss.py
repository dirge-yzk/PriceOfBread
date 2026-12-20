# (2106) 合流の記録の台本（門にしない）：自給を先に（c315ss）の反証役 v2 の頼み〈農民の失業率・農村と町の移り・飢え〉を基線と腕で並べる。
# 使い方: python -I -X utf8 rec_ss.py <基線の生> <腕の生> <種の起点> <種の数>
# 読む表：cpop_s（農民の unemploymentRate を popK の重みで平均・期ごと）・urxrt_s（route ごとの urbanInK・urbanOutK の和）・popyear_s（hungerPersonMonthsK・birthsK・deathsFamineK・domesticMove の和）。
# 表が無い種は飛ばす（S11 の名簿には cpop_s が無い）。
import csv, os, sys
csv.field_size_limit(1 << 30)
PER = [(1783, 1819), (1820, 1859), (1860, 1899), (1900, 1950)]

def rd(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            yield ix, row

def fl(s):
    try:
        v = float(s)
        return v if v == v else None
    except ValueError:
        return None

def unemp(d, s0, n):
    acc = {p: [0.0, 0.0] for p in PER}; seeds = 0
    for k in range(s0, s0 + n):
        p = os.path.join(d, f'cpop_s{k}.tsv')
        if not os.path.exists(p):
            continue
        seeds += 1
        for ix, r in rd(p):
            if r[ix['className']] != '農民':
                continue
            y = int(r[ix['year']]); w = fl(r[ix['popK']]); u = fl(r[ix['unemploymentRate']])
            if w is None or u is None or w <= 0:
                continue
            for a, b in PER:
                if a <= y <= b:
                    acc[(a, b)][0] += w * u; acc[(a, b)][1] += w
    return seeds, {p: (v[0] / v[1] if v[1] > 0 else float('nan')) for p, v in acc.items()}

def urx(d, s0, n):
    acc = {}; seeds = 0
    for k in range(s0, s0 + n):
        p = os.path.join(d, f'urxrt_s{k}.tsv')
        if not os.path.exists(p):
            continue
        seeds += 1
        for ix, r in rd(p):
            a = acc.setdefault(r[ix['route']], [0.0, 0.0])
            a[0] += fl(r[ix['urbanInK']]) or 0.0; a[1] += fl(r[ix['urbanOutK']]) or 0.0
    return seeds, acc

def popy(d, s0, n):
    cols = ['hungerPersonMonthsK', 'birthsK', 'deathsFamineK', 'domesticMoveInK', 'crossBorderInK']
    acc = {c: 0.0 for c in cols}; seeds = 0
    for k in range(s0, s0 + n):
        p = os.path.join(d, f'popyear_s{k}.tsv')
        if not os.path.exists(p):
            continue
        seeds += 1
        for ix, r in rd(p):
            for c in cols:
                if c in ix:
                    acc[c] += fl(r[ix[c]]) or 0.0
    return seeds, acc

def main():
    base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    print(f'基線 {base}・腕 {arm}・種 {s0}..{s0 + n - 1}')
    sb, ub = unemp(base, s0, n); sa, ua = unemp(arm, s0, n)
    print(f'== 農民の失業率（cpop_s・popK の重みの平均）種 基線 {sb}・腕 {sa}')
    for p in PER:
        print(f'  {p[0]}-{p[1]}  基線 {ub[p]:.4f}  腕 {ua[p]:.4f}')
    sb, xb = urx(base, s0, n); sa, xa = urx(arm, s0, n)
    print(f'== 町への移り（urxrt_s・千人の和）種 基線 {sb}・腕 {sa}')
    for k in sorted(set(xb) | set(xa)):
        b = xb.get(k, [0, 0]); a = xa.get(k, [0, 0])
        rin = a[0] / b[0] if b[0] else float('nan'); rout = a[1] / b[1] if b[1] else float('nan')
        print(f'  {k}  in 基線 {b[0]:.1f} 腕 {a[0]:.1f}（{rin:.3f}）  out 基線 {b[1]:.1f} 腕 {a[1]:.1f}（{rout:.3f}）')
    sb, pb = popy(base, s0, n); sa, pa = popy(arm, s0, n)
    print(f'== 人口の年の表（popyear_s・全期間の和）種 基線 {sb}・腕 {sa}')
    for c in pb:
        r = pa[c] / pb[c] if pb[c] else float('nan')
        print(f'  {c}  基線 {pb[c]:.1f}  腕 {pa[c]:.1f}  腕÷基線 {r:.3f}')

if __name__ == '__main__':
    main()
