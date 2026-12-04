# (1609) 合流の記録（採否に使わない・c184sb の v2 の中 1＝桁の線の読み方は合流の予言 [4] で腕の前に固定）：
#   世界の実質 GDP の和（nation_s の realGdpPerYear・その年の最初の四半期）の 1850→1950 年の伸びを種ごとに出す（史実の約 5〜6 倍〈推・Maddison の桁〉と並べる）。
#   使い方: python -I -X utf8 gdpgrow.py arm=<ins> base=<ins> <種の起点> <種の終わり>
import sys, csv, statistics
kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
pos = [a for a in sys.argv[1:] if '=' not in a]
sb, se = int(pos[0]), int(pos[1])
def gdp(ins, s, years=(1850, 1950)):
    acc = {}; q0 = {}
    with open(f'{ins}/nation_s{s}.tsv', encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            y = int(r['year'])
            if y not in years: continue
            q = r['quarter']; q0.setdefault(y, q)
            if q != q0[y]: continue
            try: g = float(r['realGdpPerYear'])
            except ValueError: continue
            if g == g: acc[y] = acc.get(y, 0.0) + g
    return acc
for side in ('arm', 'base'):
    rs = []
    for s in range(sb, se + 1):
        a = gdp(kw[side], s); r = a[1950] / a[1850] if a.get(1850) else float('nan'); rs.append(r)
    print(f'{side}\t1850→1950 の伸び 種ごと ' + ' '.join(f's{s}={r:.2f}' for s, r in zip(range(sb, se + 1), rs)) + f'\t中央 {statistics.median(rs):.2f}\t最大 {max(rs):.2f}\t史実の 1/10（0.5〜0.6）以下の種 {sum(1 for r in rs if r <= 0.6)}/{len(rs)}')
