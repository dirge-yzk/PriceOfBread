# (2241) 挙動の線 c346mn の世界の数の補い（記録だけ・門でない）。使い方：python -I -X utf8 world_mn.py <基準の生> <腕の生> <種の頭> <種の尻>
# 1 国債の不履行（nation_s の sovereignDefaultCumulativeCount が増えた四半期・国・種）
# 2 奢侈品と主食の需要と産出の量（nationgood_s の demandQty・producedQty・期の和・種の平均の比と両側の並べ替え）＝予言の訂正 b（奢侈の倍率の効きを人数の割りだけで読まない）
import sys, os, collections
from concurrent.futures import ProcessPoolExecutor
P = {'1784-1850': (1784, 1850), '1851-1913': (1851, 1913), '1914-50': (1914, 1950)}
def one(a):
    d, s = a; ev = []; was = {}; z = collections.defaultdict(float)
    with open(f'{d}/nation_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); I = [h.index(c) for c in ('year', 'quarter', 'nation', 'nationIndex', 'sovereignDefaultCumulativeCount')]
        for l in f:
            v = l.rstrip('\n').split('\t'); y, q, n, i, k = (v[j] for j in I); k = float(k or 0); o = was.get(n, 0.0); was[n] = k
            if k > o: ev.append((s, n, y))
    with open(f'{d}/nationgood_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); I = [h.index(c) for c in ('year', 'good', 'tier', 'demandQty', 'producedQty')]
        for l in f:
            v = l.rstrip('\n').split('\t'); y, g, t, dq, pq = (v[j] for j in I); y = int(y)
            for p, (u, w) in P.items():
                if u <= y <= w: z[t, g, p, 'demand'] += float(dq or 0); z[t, g, p, 'made'] += float(pq or 0)
    return ev, dict(z)
if __name__ == '__main__':
    base, arm, lo, hi = sys.argv[1].rstrip('/'), sys.argv[2].rstrip('/'), int(sys.argv[3]), int(sys.argv[4])
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'tools')); from statkit import perm_p
    with ProcessPoolExecutor(5) as ex: R = {n: list(ex.map(one, [(d, s) for s in range(lo, hi + 1)])) for n, d in (('基準', base), ('腕', arm))}
    for n, r in R.items(): print(f'不履行 {n}', [e for x, _ in r for e in x])
    ks = sorted({k for r in R.values() for _, z in r for k in z}); print('階\t財\t期\t量\t基準\t腕\t比\tp')
    for k in ks:
        a = [z.get(k, 0.0) for _, z in R['腕']]; b = [z.get(k, 0.0) for _, z in R['基準']]; ma, mb = sum(a) / len(a), sum(b) / len(b)
        if mb > 0: print(*k, f'{mb:.5g}', f'{ma:.5g}', f'{ma / mb:.3f}', f'{perm_p(a, b, "two")[0]:.4f}', sep='\t')
