# (2454) 銀と金の値段の比（参照の比＝1）を十年ごとに、基線と腕で並べる（記録だけ・門ではない。c394slr (2452) の反証役 2 人目の〈低〉の求め＝登録 [6] の〈読むだけ〉に在って読み手に式が無かった）。読むだけ。
#   python -I -X utf8 mint_ratio.py <基線 M> <基線 S11> <腕 M> <腕 S11>
# 値＝mintreg_s の州（四半期の末）の ln(銀÷金) の単純平均の exp。死んだ市場（需要も産出も 1e-9 以下）と値段 0 は外す＝シミュの SilverGoldRatio と同じ形（平価はどちらも .54 なので基準の比は 1）。種ごとに四半期を平均し、10 種の平均と（最小〜最大）を出す。2 列目の組は、銀本位でない国（law が 1 でない）の鋳造の州を除いた読み。
import collections as C, math, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor


def one(a):
    d, s = a; z = C.defaultdict(lambda: [0.0, 0, 0.0, 0]); cap = {}
    with open(f'{d}/mintcap_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); I = [h.index(c) for c in ('q', 'nation', 'capRegion')]
        for l in f: v = l.rstrip('\n').split('\t'); cap[v[I[0]], v[I[1]]] = v[I[2]]
    with open(f'{d}/mintreg_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); I = [h.index(c) for c in ('year', 'q', 'nation', 'region', 'law', 'priceAg', 'priceAu', 'prodAg', 'prodAu', 'demandAg', 'demandAu')]
        for l in f:
            v = l.rstrip('\n').split('\t'); y, q, n, r, law = (v[i] for i in I[:5]); pg, pu, rg, ru, dg, du = (float(v[i] or 0) for i in I[5:])
            if not (pg > 1e-9 and pu > 1e-9 and (rg > 1e-9 or dg > 1e-9) and (ru > 1e-9 or du > 1e-9)): continue
            x = z[int(y), q]; ln = math.log(pg / pu); x[0] += ln; x[1] += 1
            if law == '1' or cap.get((q, n)) != r: x[2] += ln; x[3] += 1
    o = C.defaultdict(lambda: ([], []))
    for (y, _), (a1, n1, a2, n2) in z.items():
        t = o[y // 10 * 10]; t[0].append(math.exp(a1 / n1)); t[1].append(math.exp(a2 / n2) if n2 else float('nan'))
    return {k: (st.mean(t[0]), st.mean(t[1])) for k, t in o.items()}


if __name__ == '__main__':
    J = [(sys.argv[1 + 2 * i + j], s) for i in (0, 1) for j in (0, 1) for s in range(1 + 10 * j, 11 + 10 * j)]
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, J))
    print('年代', '基線 1〜10', '腕 1〜10', '基線 11〜20', '腕 11〜20', '首都の売れ残りの外：基線／腕（20 種）', sep='\t')
    for k in sorted(R[0]):
        g = [[r[k] for r in R[i * 10:i * 10 + 10]] for i in range(4)]; c = lambda i: '{:.3f}（{:.2f}〜{:.2f}）'.format(st.mean(x[0] for x in g[i]), min(x[0] for x in g[i]), max(x[0] for x in g[i]))
        print(k, c(0), c(2), c(1), c(3), f'{st.mean(x[1] for x in g[0] + g[1]):.3f}／{st.mean(x[1] for x in g[2] + g[3]):.3f}', sep='\t')
