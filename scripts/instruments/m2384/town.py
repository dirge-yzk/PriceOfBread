# (2384) 線 c376hg の世界の数の足し（反証 2 人目の低：先に書いた〈日用品の届き〉と町の割合を読み手が読まない分・記録だけ・門でない）。読むだけ。
#   python -I -X utf8 town.py <基線 M> <基線 S11> <線 M> <線 S11>
# 町の割合＝1−農村の人数÷人口（region_s・期の和どうしの比。本国は tier≠Colonial、植民地は国を問わず合計）。日用品の届き＝dailyMet÷dailyTotal（satneeds_s・国ごと＝植民地の州を含む）。
# 幅＝基線の種を割り直した比の両側 5%（10 対 10・2,000 回）。＊＝2 組とも幅の外で同じ向き。
import collections as C, random, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
PER = ((1783, 1783), (1784, 1815), (1816, 1839), (1840, 1879), (1880, 1913), (1914, 1949)); N = 'イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ 清'.split()


def one(a):
    d, s = a; o = C.defaultdict(lambda: [0.0, 0.0])
    b = lambda y: next((i for i, (u, v) in enumerate(PER) if u <= y <= v), None)
    def rd(t, cols):
        with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8-sig') as h:
            H = h.readline().rstrip('\r\n').split('\t'); I = [H.index(c) for c in cols]
            for l in h:
                x = l.rstrip('\r\n').split('\t'); yield [x[i] for i in I]
    def f(x):
        v = float(x) if x else 0.0
        return v if v == v and abs(v) < 1e300 else 0.0
    for q, y, n, t, p, r in rd('region', ('quarter', 'year', 'nation', 'tier', 'populationK', 'ruralPopulationK')):
        i = b(int(y))
        if int(q) < 0 or i is None: continue
        p = f(p); u = p - f(r)
        for k in (['植民地'] if t == 'Colonial' else ['本国の計'] + ([n] if n in N else [])):
            z = o['町の割合', k, i]; z[0] += u; z[1] += p
    for y, n, m, t in rd('satneeds', ('year', 'nation', 'dailyMet', 'dailyTotal')):
        i = b(int(y))
        if i is None: continue
        for k in ['世界'] + ([n] if n in N else []):
            z = o['日用品の届き', k, i]; z[0] += f(m); z[1] += f(t)
    return {k: (v[0] / v[1] if v[1] else float('nan')) for k, v in o.items()}


if __name__ == '__main__':
    D = sys.argv[1:5]; J = [(d, s) for d, S in zip(D, (range(1, 11), range(11, 21)) * 2) for s in S]
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, J))
    G = [R[i * 10:i * 10 + 10] for i in range(4)]; rnd = random.Random(1)
    print('量', '所', '年', '種 1〜10', '種 11〜20', '幅', sep='\t')
    for k in sorted({k for r in R for k in r}, key=lambda k: (k[0], k[1] not in ('世界', '本国の計', '植民地'), k[1], k[2])):
        g = [[r[k] for r in x if k in r and r[k] == r[k]] for x in G]
        if any(len(x) < 2 for x in g): continue
        m = [st.mean(x) for x in g]; A = g[0] + g[1]; w = []
        for _ in range(2000):
            rnd.shuffle(A); h = len(A) // 2; w.append(st.mean(A[:h]) / st.mean(A[h:]) if st.mean(A[h:]) else 1.0)
        w.sort(); lo, hi = w[50], w[1949]; q = [m[2] / m[0] if m[0] else 0, m[3] / m[1] if m[1] else 0]
        mk = '＊' if all(x < lo for x in q) or all(x > hi for x in q) else ''
        print(k[0], k[1], '%d〜%d' % PER[k[2]], *(f'{m[i]:.4f}→{m[i + 2]:.4f}（{q[i]:.3f}）' for i in (0, 1)), f'{lo:.3f}〜{hi:.3f}{mk}', sep='\t')
