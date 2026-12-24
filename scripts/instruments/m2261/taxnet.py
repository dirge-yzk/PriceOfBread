"""(2261) 記録（門ではない・反証役 fm v1 の中への答え）：実際に徴税された直接税の手取り（nation_s の directTaxNetMeanPerMonth）と実質の産出の、期間ごとの 10 種（20 種）の平均の比と両側 5% の幅（種を対にしない・ウェルチ）。
使い方：python -I -X utf8 taxnet.py <腕の生> <種の起点> <基準の生> <種の起点> [<腕の生> <起点> <基準の生> <起点>]"""
import collections, math, statistics as st, sys
P = ((1783, 1807), (1808, 1849), (1850, 1913), (1914, 1950)); P8 = {'イギリス', 'フランス', 'オーストリア', 'プロイセン', 'ロシア', 'オスマン', '日本', 'アメリカ'}
def F(s):
    v = float(s or 0); return 0.0 if v != v else v
def one(p):
    R = collections.defaultdict(float)
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in ('year', 'nation', 'directTaxNetMeanPerMonth', 'realGdpPerYear', 'totalPopulationK')]
        for l in f:
            x = l.rstrip('\r\n').split('\t'); y, n, t, g, k = (x[i] for i in I); y = int(y); q = next((a for a in P if a[0] <= y <= a[1]), None)
            if q is None: continue
            for w in ('世界', '清' if n == '清' else '8 国' if n in P8 else 'ほか'):
                R['直接税の手取り', w, q] += 3 * F(t); R['実質の産出', w, q] += F(g) / 4; R['人口（四半期の和）', w, q] += F(k)
    return R
def load(D, s0): return [one(f'{D}/nation_s{s}.tsv') for s in range(int(s0), int(s0) + 10)]
def ratio(x, y):
    a, b = st.mean(x), st.mean(y)
    if b == 0: return float('nan'), float('nan')
    se = math.sqrt(st.variance(x) / len(x) + st.variance(y) / len(y)); return a / b, (2.10 if len(x) == 10 else 2.02) * se / abs(b)
a = sys.argv[1:]; G = [(load(a[i], a[i + 1]), load(a[i + 2], a[i + 3])) for i in range(0, len(a), 4)]
print('量\t国\t期間' + ''.join(f'\t比（組 {i + 1}）\t幅' for i in range(len(G))) + ('\t20 種の比\t幅' if len(G) > 1 else ''))
for k in sorted(G[0][1][0]):
    o = []
    for A, B in G + ([(G[0][0] + G[1][0], G[0][1] + G[1][1])] if len(G) > 1 else []):
        r, w = ratio([d[k] for d in A], [d[k] for d in B]); o.append(f'{r:.3f}\t±{w:.3f}')
    print(f'{k[0]}\t{k[1]}\t{k[2][0]}〜{k[2][1]}\t' + '\t'.join(o))
