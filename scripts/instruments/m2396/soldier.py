# (2388) 線 c377hc の世界の数の足し（事前登録 [7] の悪い側のうち読み手が読まない分・記録だけ・門でない）：兵の数（soldierK の年の平均）・1 人あたりの実質の産出・人口が扶養力を超える国×年の割合（人口の重み・%）。読むだけ。
#   python -I -X utf8 soldier.py <基線 M> <基線 S11> <線 M> <線 S11>
# 値＝10 種の平均、割合だけ種の中央。幅＝基線 20 種を 10 対 10 へ 4,000 回割り直した平均の比の両側 5%。
import collections as C, random, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
N = '世界 清 日本 アメリカ ロシア イギリス フランス プロイセン オーストリア オスマン'.split(); PER = ((1816, 1849), (1850, 1899), (1900, 1949)); IN = {y: p for p in PER for y in range(p[0], p[1] + 1)}


def one(a):
    d, s = a; o = C.Counter(); w = C.Counter()
    with open(f'{d}/nation_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in ('year', 'nation', 'soldierK', 'totalPopulationK', 'realGdpPerYear')]
        for l in f:
            t = l.rstrip('\r\n').split('\t'); p = IN.get(int(t[I[0]]))
            if p is None: continue
            for n in ({t[I[1]]} & set(N)) | {'世界'}:
                for k, i in enumerate(I[2:]):
                    v = float(t[i] or 0); o[k, n, p] += v if v == v else 0.0
    with open(f'{d}/mbilln_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in ('year', 'quarters', 'popK', 'capacityQ')]
        for l in f:
            t = l.rstrip('\r\n').split('\t'); p = IN.get(int(t[I[0]])); q, a, b = (float(t[i]) for i in I[1:])
            if p and q > 0 and b > 0: w[p, 0] += a; w[p, 1] += a * (a > b)
    r = {('兵', n, p): o[0, n, p] / (4 * (p[1] - p[0] + 1)) for n in N for p in PER}
    r.update({('産出÷人口', n, p): o[2, n, p] / o[1, n, p] for n in N for p in PER if o[1, n, p]})
    r.update({('超過', '世界', p): 100 * w[p, 1] / w[p, 0] for p in PER}); return r


if __name__ == '__main__':
    J = [(d, s) for d, S in zip(sys.argv[1:5], (range(1, 11), range(11, 21)) * 2) for s in S]
    with ProcessPoolExecutor(4) as ex: R = list(ex.map(one, J))
    B, L = R[:20], R[20:]; rnd = random.Random(1); cut = []
    for _ in range(4000): x = list(range(20)); rnd.shuffle(x); cut.append((x[:10], x[10:]))
    print('値', '国', '年', '基 種1〜10／11〜20', '線', '比', '幅', '読み', sep='\t')
    for k in ('兵', '産出÷人口'):
        for n in N:
            for p in PER:
                g = lambda X: st.mean(r.get((k, n, p), 0.0) for r in X); a, b, c, d = g(B[:10]), g(B[10:]), g(L[:10]), g(L[10:])
                q = sorted(g([B[i] for i in u]) / g([B[i] for i in v]) for u, v in cut); lo, hi = q[100], q[3899]; x, y = c / a, d / b
                print(k, n, f'{p[0]}〜{p[1]}', f'{a:.4g}／{b:.4g}', f'{c:.4g}／{d:.4g}', f'{x:.3f}／{y:.3f}', f'{lo:.3f}〜{hi:.3f}', '動いた' if (x < lo and y < lo) or (x > hi and y > hi) else '幅の内か片方だけ', sep='\t')
    for p in PER:
        g = lambda X: st.median(r['超過', '世界', p] for r in X); print('人口＞扶養力（%・種の中央）', '世界', f'{p[0]}〜{p[1]}', f'{g(B[:10]):.1f}／{g(B[10:]):.1f}', f'{g(L[:10]):.1f}／{g(L[10:]):.1f}', sep='\t')
