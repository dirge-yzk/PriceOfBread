"""(2231) M の生での確かめ（記録・門でない）。python -I -X utf8 check_m.py <基線の生> <腕の生>
1 吸収の因子に報道の倍が掛かっていないか：報道が検閲か国営だけ（Censorship 0・1）の国×四半期で、吸収の因子が 1（0.9999 以上）の数。旧の式では検閲で 0.875・国営だけで 0.75 が上の端
2 開幕の材料の値段（nationgood_s の年の平均・1790 年まで・産出で重みづけ）
3 州の工業化度・工場の規模の和（cons_s・1799 年の平均。cons_s は 1823 年まで）"""
import sys, collections
def rd(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in ix]
def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v else 0.0
for d, nm in zip(sys.argv[1:3], ('基線', '腕')):
    C = collections.Counter(); mx = collections.defaultdict(float); P = collections.defaultdict(lambda: [0.0, 0.0]); S = collections.defaultdict(float); I = collections.defaultdict(float)
    for s in range(1, 11):
        law = {(q, n): int(float(c)) for q, n, c in rd(f'{d}/monlaw_s{s}.tsv', ['quarter', 'nation', 'Censorship'])}
        last = {(q, n): fl(a) for q, n, a in rd(f'{d}/hdroom_s{s}.tsv', ['quarter', 'nation', 'absorb'])}
        for k, a in last.items():
            if k in law: C[law[k], 'n'] += 1; C[law[k], '1'] += a >= 0.9999; mx[law[k]] = max(mx[law[k]], a)
        for y, g, o, p in rd(f'{d}/nationgood_s{s}.tsv', ['year', 'good', 'producedQty', 'priceMeanGold']):
            if int(y) <= 1790 and g in ('鋼', '製材', '機械', '建造物', 'セメント'): c = P[g]; c[0] += fl(o) * fl(p); c[1] += fl(o)
        for y, ii, f in rd(f'{d}/cons_s{s}.tsv', ['year', 'industrializationIndex', 'factoryScale']):
            if y in ('1799',): S[y] += fl(f) / 40; I[y] += fl(ii) / 40
    print(nm, '1', ' '.join(f'{t}：{C[l, "1"]}／{C[l, "n"]}（最大 {mx[l]:.4f}）' for l, t in ((0, '国営だけ'), (1, '検閲'), (2, '自由'))))
    print(nm, '2 1790 年までの値段', ' '.join(f'{g} {c[0] / c[1]:.4g}' if c[1] else f'{g} -' for g, c in P.items()))
    print(nm, '3 工場の規模の和（1 種・四半期の平均）', dict((y, round(v, 1)) for y, v in S.items()), '工業化度の和', dict((y, round(v, 1)) for y, v in I.items()))
