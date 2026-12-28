# (2357) 国営の着工の財ごとの数と年代（記録だけ）：python -I -X utf8 starts.py <基線の生>:<起点> <腕の生>:<起点> …（2 つずつ組）
#   線 c370pw で、量が 0 の財の世界の値段が〈参照の値段〉で止まる形になった＝その値段で門が開いた着工が増えていないかを見る。
import collections as C, os, sys
from concurrent.futures import ProcessPoolExecutor
ERA = (1815, 1849, 1899, 1949)


def one(a):
    d, s = a; g = C.Counter()
    with open(f'{d}/aib_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); iy, i, inn = h.index('year'), h.index('startedGoods'), h.index('nation')
        for l in f:
            c = l.rstrip('\r\n').split('\t'); e = next((y for y in ERA if int(c[iy]) <= y), 1950)
            for q in c[i].split(';'):
                if ':' in q:
                    n, k = q.rsplit(':', 1); g[n, '和'] += int(k); g[n, e] += int(k); g['国', n, c[inn]] += int(k); g['種', n, s] += int(k)
    return g


if __name__ == '__main__':
    P = [a.rsplit(':', 1) for a in sys.argv[1:]]
    with ProcessPoolExecutor(5) as ex: T = [sum(ex.map(one, [(d, s) for s in range(int(b), int(b) + 10) if os.path.exists(f'{d}/aib_s{s}.tsv')]), C.Counter()) for d, b in P]
    for k in range(0, len(T), 2):
        a, b = T[k:k + 2]; gs = {x[0] for t in (a, b) for x in t if len(x) == 2}
        print('==', P[k], P[k + 1], '全て', sum(a[g, '和'] for g in gs), '→', sum(b[g, '和'] for g in gs))
        for g in sorted(gs, key=lambda g: -abs(b[g, '和'] - a[g, '和']))[:16]:
            print(g, f"{a[g, '和']}→{b[g, '和']}", '年代 ' + ' '.join(f'〜{e} {a[g, e]}→{b[g, e]}' for e in ERA), '種ごと ' + ','.join(str(b['種', g, s]) for s in range(int(P[k + 1][1]), int(P[k + 1][1]) + 10)), '国 ' + ' '.join(f'{x[2]} {n}' for x, n in b.most_common() if len(x) == 3 and x[0] == '国' and x[1] == g)[:120], sep='\t')
