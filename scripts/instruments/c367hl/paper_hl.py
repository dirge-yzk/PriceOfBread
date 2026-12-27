# (2340) c367hl 紙の盤：法の段ごとの〈工場の労働の求め÷能力〉を今の基線の生から数え直し、式を替えた後の端を手で出す。読むだけ。
# 使い方：python -I -X utf8 paper_hl.py <計器つきの生のフォルダ> [種の数=5]
# 求め÷能力＝labor_s の plainDemandPerMonth÷plainCapPerMonth（設計の表と同じ定義）。列 plainDemandOverWorkerCap は分母（plainWorkerCapPerMonth）が労働の基準 0.3908573 で割る前の量＝1÷0.3908573＝2.558 倍大きく出る。
import collections, os, statistics as st, sys
B = sys.argv[1]
NS = int(sys.argv[2]) if len(sys.argv) > 2 else 5
HAND = 0.3908573
LAWNAME = {3: '無制限', 2: '12 時間', 1: '10 時間', 0: '8 時間'}
HOURS = {3: 14, 2: 12, 1: 10, 0: 8}


def out(h):
    return h / (1 + (h / 63.0) ** 8 / 7)


RATIO = {k: out(min(63.0, h * 6.0)) / out(63.0) for k, h in HOURS.items()}


def old(h):
    return (h / 14) ** 0.37 * max(0.0, 1 - 0.03 * max(0.0, h - 12))


def rd(t, s, cols):
    with open(os.path.join(B, f'{t}_s{s}.tsv'), encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = [h.index(c) for c in cols]
        for l in f:
            p = l.rstrip('\n').split('\t')
            yield [p[i] for i in ix]


def med(a):
    a = [x for x in a if x == x]
    return st.median(a) if a else float('nan')


R = collections.defaultdict(list)
N = collections.Counter()
two = []
for s in range(1, NS + 1):
    adm = {(q, n): float(v) for q, n, v in rd('admrule', s, ['quarter', 'nation', 'stateReachShare'])}
    wh = {(q, n): float(v) for q, n, v in rd('scalars', s, ['quarter', 'nation', 'workHoursValue'])}
    law = {(q, n): int(float(v)) for q, n, v in rd('monlaw', s, ['quarter', 'nation', 'ShorterHours'])}
    for q, y, n, cap, dem, wc, pm, fc, fd in rd('labor', s, ['quarter', 'year', 'nation', 'plainCapPerMonth', 'plainDemandPerMonth', 'plainWorkerCapPerMonth', 'plainPriceOverMcIndex', 'farmCapPerMonth', 'farmDemandPerMonth']):
        k = law.get((q, n))
        N[k] += 1
        cap, dem, wc = float(cap), float(dem), float(wc)
        if y not in ('1784', '1850', '1913', '1949') or not cap > 0 or k is None:
            continue
        R[(y, k)].append((dem / cap, dem / wc if wc > 0 else float('nan'), adm[(q, n)], wh[(q, n)], float(pm)))
        if n in ('イギリス', 'フランス') and int(q) % 4 == 3 and s <= 3:
            two.append((n, y, s, k, adm[(q, n)], wh[(q, n)], cap, dem, float(fc), float(fd)))
print(f'生 {B}・種 1〜{NS}')
print('法の段（国×四半期）', {LAWNAME.get(k, k): v for k, v in sorted(N.items(), key=lambda x: -x[1])})
print('法の比', {LAWNAME[k]: round(v, 5) for k, v in RATIO.items()}, '・消える倍', {h: round(old(h), 4) for h in (14, 12, 10, 8)})
print('年\t法\t行の数\t求め÷能力\t求め÷働き手の能力（列のまま）\t同じ×0.3908573\t届き\t実の時間\t値段÷原価\t供給の倍\t稼働が同じ端の求め÷能力')
for k in sorted(R, key=lambda k: (k[0], -k[1])):
    a, b, r, h, pm = (med([x[i] for x in R[k]]) for i in range(5))
    mul = 1 - r * (1 - RATIO[k[1]])
    print(f'{k[0]}\t{LAWNAME[k[1]]}\t{len(R[k])}\t{a:.3f}\t{b:.3f}\t{b * HAND:.3f}\t{r:.3f}\t{h:.2f}\t{pm:.3f}\t{mul:.4f}\t{a / old(h) / mul:.3f}')
print('\n英の工場労働者（求め÷能力：今→端）と仏の自作農（畑の 1 単位の人手の採れ高の倍・農業労働の求め÷能力）')
for n, y, s, k, r, h, cap, dem, fc, fd in sorted(two):
    mul = 1 - r * (1 - RATIO[k])
    if n == 'イギリス':
        print(f'{n}\t{y}\t種 {s}\t{LAWNAME[k]}\t届き {r:.3f}\t能力 {cap:.0f}→{cap * mul:.0f}（×{mul:.4f}）\t求め {dem:.0f}→{dem / old(h):.0f}\t{dem / cap:.3f}→{dem / old(h) / cap / mul:.3f}')
    else:
        print(f'{n}\t{y}\t種 {s}\t{LAWNAME[k]}\t畑の倍 {old(h):.4f}→1（×{1 / old(h):.4f}）\t農業労働の能力 {fc:.0f}（変わらない）\t求め÷能力 {fd / fc:.3f}')
