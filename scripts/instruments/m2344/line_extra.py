# (2344) 合流（波367）の足し（反証役の読みを腕の前に足した物・全て〈世界の数〉＝採否に使わない）：python -I -X utf8 line_extra.py <生> <種の初め> <種の終わり>
#  ① 政変の門：coupgate_s の passSplit が立った四半期（期ごと）と、その出口 route の数（10 種の和）
#  ② 工場の儲けの信号：hdroom_s の facRate（年あたり）と pull（国×四半期の中央）・pull が 1/2 を超える割り・pbuild_s の want と estWant（世界の和・四半期の平均）。表が無い生（S11）では飛ばす
#  ③ 人口：nation_s の年末の populationK。9 国と世界（1800・1850・1913・1949 年・種の平均・百万）
#  ④ 工場の労働力の 求め÷能力（labor_s の plainDemandPerMonth÷plainCapPerMonth・国×四半期の中央）を期ごとに
import os, sys, collections as C, statistics as st
D, A, B = sys.argv[1].rstrip('/'), int(sys.argv[2]), int(sys.argv[3]); SS = range(A, B + 1)
N9 = ['イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', '日本', 'アメリカ', '清', 'オスマン']
P = lambda y: '1783-99' if y < 1800 else '1800-49' if y < 1850 else '1850-99' if y < 1900 else '1900-50'
PS = ['1783-99', '1800-49', '1850-99', '1900-50']
def F(x):
    try: return float(x)
    except ValueError: return float('nan')
def rd(t, s, cols):
    with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            r = l.rstrip('\r\n').split('\t')
            if len(r) > max(ix) and r[0] != h[0]: yield [r[i] for i in ix]
print('生', D, '種', A, B)
g = C.Counter(); rt = C.Counter()
for s in SS:
    for y, p, r in rd('coupgate', s, ['year', 'passSplit', 'route']):
        if p == '1': g[P(int(y))] += 1; rt[r] += 1
print('① 政変の門が開いた四半期', {p: g[p] for p in PS}, '計', sum(g.values()), '出口', dict(sorted(rt.items())))
if os.path.exists(f'{D}/hdroom_s{A}.tsv'):
    X = C.defaultdict(list); W = C.defaultdict(lambda: [0., 0., 0]); seen = set()
    for s in SS:
        for y, n, a, b in rd('hdroom', s, ['year', 'nation', 'facRate', 'pull']):
            p = P(int(y)); a, b = F(a), F(b)
            for k in (p, (p, n) if n in N9 else None):
                if k: X[k].append((a, b))
        for y, w, e in rd('pbuild', s, ['year', 'want', 'estWant']):
            v = W[P(int(y))]; v[0] += F(w); v[1] += F(e); seen.add((s, y))
    for p in PS:
        v = [x for x in X[p] if x[0] == x[0]]; u = [x[1] for x in X[p] if x[1] == x[1]]; w = W[p]
        ny = sum(1 for s, y in seen if P(int(y)) == p)
        print('② ', p, '儲けの率の中央 %.4f' % st.median(x[0] for x in v), '信号の中央 %.3f' % st.median(u), '信号>1/2 %.1f%%' % (100 * sum(x > .5 for x in u) / len(u)), '建てる望み（年の和・種の平均）%.4g' % (w[0] / ny), 'うち見込み %.4g' % (w[1] / ny),
              ' '.join(f'{n} {st.median(x[0] for x in X[p, n] if x[0] == x[0]):.3f}/{st.median(x[1] for x in X[p, n] if x[1] == x[1]):.2f}' for n in N9 if X[p, n]))
q = C.defaultdict(float)
for s in SS:
    last = {}
    for y, n, k in rd('scalars', s, ['year', 'nation', 'popK']):
        if y in ('1800', '1850', '1913', '1949'): last[int(y), n] = F(k)
    for (y, n), v in last.items():
        if v == v: q[y, '世界'] += v / 1e3 / len(SS); q[y, n] += v / 1e3 / len(SS)
for y in (1800, 1850, 1913, 1949): print('③ 人口（百万・種の平均）', y, ' '.join(f'{n} {q[y, n]:.1f}' for n in ['世界'] + N9))
L = C.defaultdict(list); E = lambda y: '1783-1815' if y <= 1815 else '1816-49' if y < 1850 else '1850-99' if y < 1900 else '1900-49'
for s in SS:
    for y, d, c in rd('labor', s, ['year', 'plainDemandPerMonth', 'plainCapPerMonth']):
        if F(c) > 0 and F(d) == F(d): L[E(int(y))].append(F(d) / F(c))
print('④ 求め÷能力の中央', {k: (round(st.median(v), 2), f'1 超 {100 * sum(x > 1 for x in v) / len(v):.0f}%') for k, v in sorted(L.items())})
