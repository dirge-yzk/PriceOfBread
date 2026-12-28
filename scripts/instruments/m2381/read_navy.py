# (2381) 海軍の予算と艦（c375ao の反証の中＝艦の行が世界の数の表に無かった分の足し・記録だけ）。読むだけ。
#   python -I -X utf8 read_navy.py <基線 M> <基線 S11> <線 M> <線 S11>
# 払いの比＝Σ navyPaidPerMonth÷Σ(navalBudgetCapitalPerMonth＋navalBudgetOtherPerMonth)（stock_s・年の帯と戦時平時・予算が正の行）。艦の在庫＝fleetUnitsStock の世界の和の四半期の平均。
# 幅＝基線の 20 種を 10 対 10 へ 4,000 回割り直した比の両側 5%。
import collections as C, random, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
PER = ((1783, 1815), (1816, 1849), (1850, 1899), (1900, 1949))


def one(a):
    d, s = a; o = C.Counter(); q = C.defaultdict(set)
    with open(f'{d}/stock_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in ('time', 'year', 'atWarFlag', 'navalBudgetCapitalPerMonth', 'navalBudgetOtherPerMonth', 'navyPaidPerMonth', 'fleetUnitsStock')]
        for l in f:
            t = l.rstrip('\r\n').split('\t'); y = int(t[I[1]]); p = next((i for i, (u, v) in enumerate(PER) if u <= y <= v), None)
            if p is None or t[I[0]] == 'open': continue
            b = float(t[I[3]] or 0) + float(t[I[4]] or 0); w = '戦時' if float(t[I[2]] or 0) > 0 else '平時'
            q[p].add(t[I[0]]); o['艦', p] += float(t[I[6]] or 0)
            if b > 0: o['予', p, w] += b; o['払', p, w] += float(t[I[5]] or 0)
    for p in q: o['艦', p] /= len(q[p])
    return o


if __name__ == '__main__':
    S = (range(1, 11), range(11, 21)); J = [(sys.argv[1 + 2 * i + j], s) for i in (0, 1) for j in (0, 1) for s in S[j]]
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, J))
    g = lambda i, j: R[(2 * i + j) * 10:(2 * i + j) * 10 + 10]; rng = random.Random(1)
    print('量\t基線 1〜10／11〜20\t線 1〜10／11〜20\t束の比\t幅（両側 5%）')
    def row(t, f):
        v = [[f(o) for o in g(i, j)] for i in (0, 1) for j in (0, 1)]; b = v[0] + v[1]; m = []
        for _ in range(4000): x = b[:]; rng.shuffle(x); d = st.mean(x[10:]); m.append(st.mean(x[:10]) / d if d else 9.0)
        m.sort(); a = [st.mean(x) for x in v]
        print(f'{t}\t{a[0]:.4g}／{a[1]:.4g}\t{a[2]:.4g}／{a[3]:.4g}\t{(a[2] + a[3]) / (a[0] + a[1] or float('nan')):.3f}\t{m[100]:.3f}〜{m[3899]:.3f}')
    for p, (u, v) in enumerate(PER):
        for w in ('戦時', '平時'): row(f'{u}〜{v} {w} 海軍の払い÷予算', lambda o: o['払', p, w] / o['予', p, w] if o['予', p, w] else 0.0)
        row(f'{u}〜{v} 世界の艦の在庫', lambda o: o['艦', p])
