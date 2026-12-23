# (2241) c346mn の止4 の読み直し（予言 measurements/m2241_20261224/prediction.txt の追記で腕の前に決めた形）。
# 使い方：python -I -X utf8 stop4.py <基準の生> <腕の生> <種の頭> <種の尻>
# 量＝種ごとの Σ heirDebtAfterSettleSum ÷ Σ importPaidPerQuarter（cearn_s・全ての行）を期ごとに取り、10 種の平均の比 1940〜49 ÷ 1904〜13（read_mn.py の止4 と同じ定義）。
# 幅＝種の引き直し 20,000 回（乱数の種は固定）の両側 5%。分子と分母も同じ比で並べる。商人の飢えの死は clsflow_s（read_mn.py と同じ定義）。
import sys, math, random
from concurrent.futures import ProcessPoolExecutor
P = {'a': (1904, 1913), 'b': (1940, 1949)}
def q(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
def one(a):
    d, s = a; z = {(k, p): 0.0 for k in ('hd', 'im') for p in P}; D = S = 0.0
    with open(f'{d}/cearn_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); y, i, j = (h.index(c) for c in ('year', 'heirDebtAfterSettleSum', 'importPaidPerQuarter'))
        for l in f:
            v = l.rstrip('\n').split('\t'); t = int(v[y])
            for p, (u, w) in P.items():
                if u <= t <= w: z['hd', p] += q(v[i]); z['im', p] += q(v[j])
    with open(f'{d}/clsflow_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); y, c, n, k = (h.index(x) for x in ('year', 'className', 'sizeK', 'deathsFamineK'))
        for l in f:
            v = l.rstrip('\n').split('\t')
            if v[c] == '商人' and 1851 <= int(v[y]) <= 1913: S += q(v[n]); D += q(v[k])
    return z['hd', 'a'] / z['im', 'a'], z['hd', 'b'] / z['im', 'b'], z['hd', 'a'], z['hd', 'b'], z['im', 'a'], z['im', 'b'], 400 * D / S
if __name__ == '__main__':
    base, arm, lo, hi = sys.argv[1].rstrip('/'), sys.argv[2].rstrip('/'), int(sys.argv[3]), int(sys.argv[4]); SE = range(lo, hi + 1)
    with ProcessPoolExecutor(5) as ex: R = {n: list(ex.map(one, [(d, s) for s in SE])) for n, d in (('基準', base), ('腕', arm))}
    m = lambda v: sum(v) / len(v); out = {}
    for n, r in R.items():
        def f(i, j, ix): return m([r[k][j] for k in ix]) / m([r[k][i] for k in ix])
        rng = random.Random(2241); al = range(len(r)); B = sorted(f(0, 1, [rng.choice(al) for _ in al]) for _ in range(20000))
        out[n] = (f(0, 1, al), B[500], B[19499], f(2, 3, al), f(4, 5, al), m([x[6] for x in r]))
        print(f'{n}\t返し残し÷荷の比 {out[n][0]:.3f}（種の引き直しの両側 5% {B[500]:.2f}〜{B[19499]:.2f}・1.5 超 {sum(b > 1.5 for b in B) / 200:.1f}%）\t分子（返し残しの和）の比 {out[n][3]:.3f}\t分母（荷の代金の和）の比 {out[n][4]:.3f}\t種ごとの比 ' + ' '.join(f'{x[1] / x[0]:.2f}' for x in r))
        print(f'{n}\t商人の飢えの死 1851〜1913 年 {out[n][5]:.3f}%\t種ごと ' + ' '.join(f'{x[6]:.2f}' for x in r))
    a = out['腕']; low = min(x[6] for x in R['基準'])
    v = '通る' if a[0] <= 1.5 else ('★採らない（狙いの量）' if a[1] > 1.5 and a[3] > 1.5 else '★記録の先頭（1.5 倍を超えたが、揺れの幅の内か、分子が 1.5 倍を超えていない）')
    print(f'止4：{a[0]:.3f} 倍（線 1.5・下側 2.5% {a[1]:.2f}・分子 {a[3]:.2f} 倍）→ {v}')
    print(f'止7：商人の飢えの死 {a[5]:.3f}%（線＝基準の 10 種の一番低い {low:.3f}%）→ ' + ('通る' if a[5] < low else '★採らない（狙いの量）'))
