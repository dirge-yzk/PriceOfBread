# (2444) (2442) の線 R7（世界の人口が 1849 年に土台の .985 倍未満なら、扶養力・疫病・生まれに分ける。水の外の訳が在れば採らない）の分け。E:/PoB_work/diag0101 の r7.py・cap3.py・refute/a4.py を 1 本へ写した（式は同じ）。読むだけ。
#   python -I -X utf8 r7_fold.py <生> <先> <種の始め> <種の終わり>   → <先>/pc5.tsv・an5.tsv
#   python -I -X utf8 r7_split.py <土台の先[,先2]> <腕の先[,先2]>      終了：0＝水の外の悪い訳なし・3＝在る
# 判じ（M の前に決めた）：X1 1850〜54 年の扶養力のうち水の項の外の和（土台の人口＋都市＋食＋残り）が −.5 点より悪く、かつ 0 から標準誤差の 2 倍より離れる／X2 1 人あたりの生まれ 1830〜49 年が .995 倍未満で、かつ 1 から標準誤差の 2 倍より離れる／X3 1850〜54 年の人口の差（対数）のうち、扶養力・疫病・飢え・戦の 4 つで説明できない残りが −1.0 点より悪い。
import csv, collections as C, math, statistics as st, sys
NEED = .04; PC = ('popQ', 'urbanQ', 'birthsK', 'deathsNormalK', 'deathsFamineK', 'epi', 'killedViolentK', 'waterWant', 'waterGot', 'rows', 'waterRows')
def load(ps):
    R, A = {}, {}
    for p in ps.split(','):
        for r in csv.DictReader(open(p + '/pc5.tsv', encoding='utf-8'), delimiter='\t'):
            r['epi'] = float(r['epi0']) + float(r['epi1']) + float(r['epi2']); R[int(r['s']), int(r['y5']), r['nation'], r['region']] = {c: float(r[c]) for c in PC}
        for r in csv.DictReader(open(p + '/an5.tsv', encoding='utf-8'), delimiter='\t'): A[int(r['s']), int(r['y5']), r['nation']] = {k: float(r[k]) for k in r if k not in ('s', 'y5', 'nation')}
    return R, A
(M, MA), (W, WA) = load(sys.argv[1]), load(sys.argv[2]); S = sorted({k[0] for k in M})
if S != sorted({k[0] for k in W}): print('★種の組が違う'); sys.exit(2)
ms = lambda d: (st.mean(d), st.stdev(d) / len(d) ** .5)
print('種', len(S), '\n== 1 人あたりの率（腕÷土台・種ごとの比の平均±標準誤差）==')
def agg(D):
    o = C.defaultdict(C.Counter)
    for k, v in D.items():
        for c in PC: o[k[0], k[1]][c] += v[c]
    return o
GM, GW = agg(M), agg(W); bad = []
for lo, hi in ((1785, 1799), (1800, 1814), (1815, 1829), (1830, 1849), (1850, 1899)):
    X = [[sum((G[s, y] for y in range(lo, hi, 5)), C.Counter()) for G in (GM, GW)] for s in S]; out = [f'{lo}〜{hi}']
    for nm, c in (('人×年', None), ('生まれ', 'birthsK'), ('普通の死', 'deathsNormalK'), ('疫病', 'epi'), ('飢え', 'deathsFamineK')):
        m, e = ms([w['popQ'] / x['popQ'] if c is None else (w[c] / w['popQ']) / (x[c] / x['popQ']) for x, w in X]); out.append(f'{nm} {m:.4f}±{e:.4f}')
        if c == 'birthsK' and lo == 1830:
            b = m < .995 and 1 - m > 2 * e; bad += ['X2'] * b; x2 = f'X2 {"★" if b else "内"}：1 人あたりの生まれ 1830〜49 年 {m:.4f}±{e:.4f}（線 .995）'
    print('\t'.join(out))
q = C.Counter(k[1] for k, v in M.items() if v['rows'] >= 20); g = C.Counter(k[1] for k, v in M.items() if v['rows'] >= 20 and v['waterRows'] > 0); wy = sorted(y for y in q if g[y] > .9 * q[y] and y != 1950)
def nat(D):
    N = C.defaultdict(lambda: [0.0] * 3)
    for (s, y, n, r), v in D.items():
        e = N[s, y, n]; f = min(1.0, (v['waterGot'] / max(v['waterRows'], 1)) / (NEED * v['urbanQ'] / max(v['rows'], 1))) if v['urbanQ'] > 0 else 1.0; e[0] += v['popQ']; e[1] += v['urbanQ']; e[2] += f * v['popQ']
    return N
NM, NW = nat(M), nat(W); K = set(MA) & set(WA)
print('両方に在る国の人の割合（土台）', round(sum(v[0] for k, v in NM.items() if k in K) / sum(v[0] for v in NM.values()), 3), '\n== 扶養力の項（点・1 年目からの 5 年）==')
def row(N, A, s, y):
    o = C.defaultdict(float)
    for (s1, y1, n), a in A.items():
        if s1 != s or y1 != y or (s1, y1, n) not in K: continue
        k = a['rows']; e = N.get((s, y, n))
        if not e or e[0] <= 0: continue
        b = a['capBase'] / k; U = e[1] / e[0]; o['cap'] += a['capacity'] / k; o['base'] += b; o['pop'] += a['popK'] / k; o['water'] += b * .4 * U * (e[2] / e[0] - 1); o['urban'] -= b * U; o['food'] += b * (a['foodFill'] / k - 1)
    return o
t = lambda m, w, c, u: u * (w[c] / w['base'] - m[c] / m['base'])
for y in wy:
    R = [(row(NM, MA, s, y), row(NW, WA, s, y)) for s in S]; cd = lambda m, w: 100 * (w['cap'] / w['base'] - m['cap'] / m['base'])
    P = [('扶養力 %', lambda m, w: 100 * (w['cap'] / m['cap'] - 1)), ('土台 %', lambda m, w: 100 * (w['base'] / m['base'] - 1)), ('条件の差', cd), ('水の項', lambda m, w: t(m, w, 'water', 100)), ('都市', lambda m, w: t(m, w, 'urban', 12)), ('食', lambda m, w: t(m, w, 'food', 50)),
         ('残り（医療と石鹸）', lambda m, w: cd(m, w) - t(m, w, 'water', 100) - t(m, w, 'urban', 12) - t(m, w, 'food', 50)), ('水の外の和', lambda m, w: 100 * (w['base'] / m['base'] - 1) + cd(m, w) - t(m, w, 'water', 100)), ('人口 %', lambda m, w: 100 * (w['pop'] / m['pop'] - 1)), ('人口÷扶養力 %', lambda m, w: 100 * (w['pop'] / w['cap'] / (m['pop'] / m['cap']) - 1))]
    V = {n: ms([f(m, w) for m, w in R]) for n, f in P}; print(y, '｜'.join(f'{n} {a:+.2f}±{b:.2f}' for n, (a, b) in V.items()))
    if y == 1850:
        a, e = V['水の外の和']; b = a < -.5 and -a > 2 * e; bad += ['X1'] * b; x1 = f'X1 {"★" if b else "内"}：1850〜54 年の水の外の和 {a:+.2f}±{e:.2f} 点（線 −.5）'
print('== 人口の差の分け（対数・百分の 1・x\'=-r(P/C)(x-c)-Δe・r=.072/年。4 つは期の末・実は期の平均）==')
def an(A):
    o = C.defaultdict(lambda: [0, 0])
    for k, a in A.items():
        if k in K: o[k[0], k[1]][0] += a['popK'] / a['rows']; o[k[0], k[1]][1] += a['capacity'] / a['rows']
    return o
a, b = an(MA), an(WA); R = C.defaultdict(list)
for s in S:
    X = [0.0] * 4
    for y in range(1780, 1900, 5):
        if (s, y) not in a or (s, y) not in b: continue
        (P, c0), (P1, c1) = a[s, y], b[s, y]; u = .072 * P / c0; d = [GW[s, y][c] / (GW[s, y]['popQ'] / 4) - GM[s, y][c] / (GM[s, y]['popQ'] / 4) for c in ('epi', 'deathsFamineK', 'killedViolentK')]; src = [u * math.log(c1 / c0), *(-x for x in d)]
        for _ in range((5 if y > 1780 else 2) * 20):
            for i, z in enumerate(src): X[i] += .05 * (-u * X[i] + z)
        R[y].append([100 * v for v in X] + [100 * math.log(P1 / P)])
for y in (1795, 1800, 1810, 1820, 1830, 1840, 1845, 1850, 1860, 1870, 1880, 1895):
    m = [st.mean(r[i] for r in R[y]) for i in range(5)]; rest = m[4] - sum(m[:4]); print(y, f'扶養力 {m[0]:+.2f}｜疫病 {m[1]:+.2f}｜飢え {m[2]:+.2f}｜戦 {m[3]:+.2f}｜和 {sum(m[:4]):+.2f}｜実 {m[4]:+.2f}｜残り {rest:+.2f}')
    if y == 1850: b_ = rest < -1.0; bad += ['X3'] * b_; x3 = f'X3 {"★" if b_ else "内"}：1850〜54 年の説明できない残り {rest:+.2f} 点（線 −1.0）'
print('== 判じ ==', x1, x2, x3, f'結び {bad or "水の外の悪い訳なし"}', sep='\n'); sys.exit(3 if bad else 0)
