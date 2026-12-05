# (1605) 合流の記録（採否に使わない・c183fs の申し送り⑦）：世界の食の充足（nation_s の foodMetShare を populationK で重みづけ）と世界の人口・実質 GDP の和を、腕と基線で年ごとに並べる（種ごとの値の中央）。
#   使い方: python -I -X utf8 foodmet.py arm=<ins> base=<ins> <種の起点> <種の終わり>
import sys, csv, statistics
kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
pos = [a for a in sys.argv[1:] if '=' not in a]
sb, se = int(pos[0]), int(pos[1])
YEARS = (1800, 1850, 1880, 1900, 1920, 1950)
def one(ins, s):
    acc = {}; q0 = {}
    with open(f'{ins}/nation_s{s}.tsv', encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            y = int(r['year'])
            if y not in YEARS: continue
            q = r['quarter']; q0.setdefault(y, q)
            if q != q0[y]: continue
            try: p = float(r['populationK']); fm = float(r['foodMetShare']); g = float(r['realGdpPerYear'])
            except ValueError: continue
            if p != p or fm != fm: continue
            a = acc.setdefault(y, [0.0, 0.0, 0.0])
            a[0] += p * fm; a[1] += p; a[2] += g if g == g else 0.0
    return acc
for side in ('arm', 'base'):
    d = {s: one(kw[side], s) for s in range(sb, se + 1)}
    print(f'# {side} {kw[side]} 種 {sb}〜{se}（中央）')
    for y in YEARS:
        fm = [d[s][y][0] / d[s][y][1] for s in d if y in d[s] and d[s][y][1] > 0]
        pp = [d[s][y][1] for s in d if y in d[s]]; gg = [d[s][y][2] for s in d if y in d[s]]
        if fm: print(f'  {y} 食の充足（人口の重み）{statistics.median(fm):.4f}・世界の人口 {statistics.median(pp):.4g} 千人・実質 GDP の和 {statistics.median(gg):.4g}')
