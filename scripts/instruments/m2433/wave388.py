# (2433) 合流（波388）の挙動の線 2 本（c388sho＝食の届かなかった量・c388rfp＝参照の値段）の世界の数（全て記録だけ・門ではない・腕の前に列と数え方を決めた）。読むだけ。
#   python -I -X utf8 wave388.py <基線 M> <基線 S11> <腕 M> <腕 S11>
# 値＝種ごとの量の 10 種の平均の比（腕÷基線）を 種 1〜10／11〜20 と 20 種の束で。幅＝基線 20 種を 10 対 10 へ 4,000 回割り直した比の両側 5%。種を対にしない。両方の組が同じ向きで束が幅の外の時だけ〈動いた〉。
# (甲) nation_s（四半期）：国の数・軍事の段・兵・国営の着工・行政の充足（人口の重み）・内戦の月・物価の水準の国の中央。(乙) fiscal_s（9 か国）：陸軍と海軍の請求×支払い率÷物価。
# (丙) nationgood_s（10 年ごと）：加工肉の 産出・在庫・値段、主食 5 財の国をまたぐ輸入の量、鉄・鋼・紙・機械・小銃・火砲・鉄鉱石・石炭の産出、紙の値段。(丁) recipeout_s：加工肉・紙・鉄・鋼の作り方ごとの産出。
# (戊) tradeskip_s（種 1〜10 だけ）：主食 5 財の rowScan と rowIdle の増え÷基線の全ての財の rowScan。食の財の shortageQty は欄の意味が替わった＝読まない。
import collections as C, os, random, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
PER = ((1783, 1789), (1790, 1815), (1816, 1849), (1850, 1899), (1900, 1950)); ST = set('パン 米 野菜 ジャガイモ トウモロコシ'.split())
GP = set('加工肉 鉄 鋼 紙 機械 小銃 火砲 鉄鉱石 石炭'.split()); RG = set('加工肉 紙 鉄 鋼'.split())


def bd(y): return next((i for i, (a, b) in enumerate(PER) if a <= y <= b), None)


def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v and abs(v) < 1e300 else 0.0


def rd(d, t, s, cols):
    p = f'{d}/{t}_s{s}.tsv'
    if not os.path.isfile(p): return
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\r\n').split('\t')
            if len(v) >= max(I) + 1: yield [v[i] for i in I]


def one(a):
    d, s = a; N = C.Counter(); D = C.Counter(); qs = C.defaultdict(set); px = {}; ms = C.defaultdict(list)
    for q, y, n, k, sk, ml, sb, af, cw, pl in rd(d, 'nation', s, ('quarter', 'year', 'nation', 'totalPopulationK', 'soldierK', 'militaryStageEnforcedEndStage', 'stateFacilityStartedCount', 'adminFillMeanShare', 'civilWarMonths', 'priceLevel')):
        b = bd(int(y))
        if b is None: continue
        qs[b].add(q); px[q, n] = fl(pl); N['国の数（四半期の平均）', b] += 1; N['兵（千人・世界の和）', b] += fl(sk); N['国営の着工（四半期の和の平均）', b] += fl(sb); N['内戦の月（四半期の和の平均）', b] += fl(cw)
        N['軍事の段の和', b] += fl(ml); N['充足', b] += fl(k) * fl(af); D['充足', b] += fl(k); ms[b].append(fl(pl))
    o = {(k, b): v / len(qs[b]) for (k, b), v in N.items() if k not in ('充足', '軍事の段の和')}
    for b in qs: o['軍事の段（国×四半期の平均）', b] = N['軍事の段の和', b] / max(1, N['国の数（四半期の平均）', b]); o['行政の充足（人口の重み）', b] = N['充足', b] / max(1e-9, D['充足', b]); o['物価の水準の国の中央', b] = st.median(ms[b])
    F = C.Counter()
    for q, y, n, r, x, z in rd(d, 'fiscal', s, ('monthIndex', 'year', 'nation', 'payRateShare', 'claimArmyPerMonth', 'claimNavyPerMonth')):
        b = bd(int(y)); p = px.get((str(int(q) // 3), n), 0)
        if b is not None and p > 0: F['9 か国の陸軍の払い÷物価', b] += fl(x) * fl(r) / p; F['9 か国の海軍の払い÷物価', b] += fl(z) * fl(r) / p
    o.update(F); G = C.Counter(); W = C.Counter()
    for y, g, p, k, m, pr in rd(d, 'nationgood', s, ('year', 'good', 'producedQty', 'stockQty', 'crossImportQty', 'priceMeanGold')):
        b = bd(int(y))
        if b is None: continue
        if g in GP: G[g + ' 産出', b] += fl(p)
        if g == '加工肉': G['加工肉 在庫', b] += fl(k)
        if g in ('加工肉', '紙'): G[g + ' 値段×産出', b] += fl(pr) * fl(p); W[g, b] += fl(p)
        if g in ST: G[g + ' 輸入の量', b] += fl(m); G['主食 5 財 輸入の量', b] += fl(m)
    for (g, b), v in W.items(): G[g + ' 値段（産出の重み）', b] = G.pop((g + ' 値段×産出', b), 0) / max(v, 1e-9)
    o.update(G); Q = C.Counter()
    for y, g, r, v in rd(d, 'recipeout', s, ('year', 'good', 'recipe', 'outputSum')):
        b = bd(int(y))
        if b is not None and g in RG: Q[f'{g}〔{r or "(既定)"}〕産出', b] += fl(v)
    o.update(Q); T = C.Counter()
    for y, g, sc, idl in rd(d, 'tradeskip', s, ('year', 'good', 'rowScan', 'rowIdle')):
        b = bd(int(y))
        if b is None: continue
        T['全て 探した行', b] += fl(sc); T['全て 眠り', b] += fl(idl)
        if g in ST or g == '加工肉': T[g + ' 探した行', b] += fl(sc); T[g + ' 眠り', b] += fl(idl)
    return o, dict(T)


if __name__ == '__main__':
    S = (range(1, 11), range(11, 21)); J = [(sys.argv[1 + 2 * i + j], s) for i in (0, 1) for j in (0, 1) for s in S[j]]
    with ProcessPoolExecutor(5) as ex: X = list(ex.map(one, J))
    R = [x[0] for x in X]; rng = random.Random(1); print('量\t年代\t腕÷基線 1〜10／11〜20\t束\t幅\t読み\t基線の平均→腕の平均')
    for k in sorted({x[0] for o in R for x in o}):
        for b, (u, v) in enumerate(PER):
            z = [[o.get((k, b), 0.0) for o in R[i * 10:i * 10 + 10]] for i in range(4)]; w = z[0] + z[1]; m = []
            if not any(w) and not any(z[2] + z[3]): continue
            av = f'{st.mean(w):.5g}→{st.mean(z[2] + z[3]):.5g}'
            if not sum(z[0]) or not sum(z[1]): print(k, f'{u}〜{v}', '-', '-', '-', '基線の片方が 0', av, sep='\t'); continue
            for _ in range(4000): x = w[:]; rng.shuffle(x); m.append(sum(x[:10]) / (sum(x[10:]) or 1e-9))
            m.sort(); r1, r2, r = sum(z[2]) / sum(z[0]), sum(z[3]) / sum(z[1]), (sum(z[2]) + sum(z[3])) / sum(w); lo, hi = m[100], m[3899]
            rdg = '動いた' if not lo <= r <= hi and (r1 > 1) == (r2 > 1) else '束が幅の外・向きが割れた' if not lo <= r <= hi else '幅の内'
            print(k, f'{u}〜{v}', f'{r1:.3f}／{r2:.3f}', f'{r:.3f}', f'{lo:.3f}〜{hi:.3f}', rdg, av, sep='\t')
    print('## (戊) tradeskip 種 1〜10（四半期の最初の清算・年 1 回の数）\t年代\t基線\t腕\t増え÷基線の全ての財の探した行')
    A, Y = (C.Counter() for _ in range(2))
    for x in X[:10]: A.update(x[1])
    for x in X[20:30]: Y.update(x[1])
    for k in sorted({x[0] for x in A}):
        for b, (u, v) in enumerate(PER):
            if A['全て 探した行', b]: print(k, f'{u}〜{v}', f'{A[k, b]:.0f}', f'{Y[k, b]:.0f}', f'{(Y[k, b] - A[k, b]) / A["全て 探した行", b]:+.4f}', sep='\t')
