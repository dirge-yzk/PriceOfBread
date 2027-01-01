# (2441) 合流（波390）の挙動の線 1 本（c390pst＝財の値段の歩を月の清算の直後へ移す）の世界の数（全て記録だけ・門ではない・腕の前に列と数え方を決めた）。読むだけ。m2437/wave389.py を 10 種の腕へ直し、事前登録 [16] の列を足した
#   python -I -X utf8 wave390.py <基線 M> <基線 S11> <腕 M>
# 値＝種ごとの量の 10 種の平均の比（腕 種 1〜10 ÷ 基線 種 1〜10・÷ 基線の 20 種）。幅＝基線 20 種を 10 対 10 へ 4,000 回割り直した比の両側 5%（imcap_s は種 1〜10 しか無い＝5 対 5 の幅で、10 対 10 より広い）。種を対にしない。
# S11 を回していない＝〈動いた〉とは書かない（2 つの組の向きで確かめていない）。読みの列は〈幅の内〉か〈幅の外（M だけ）〉。種 1〜10 は同じ開幕を分け合うので、1783〜1815 年の行の幅は開幕のくじを全部は含まない。
# (甲) nation_s (乙) mbilln_s (丙) clsflow_s は wave389.py と同じ数え方。(丁) 事前登録 [16]：値段の往復＝imcap_s の rowsDiff÷rows と（valOld−valNew）の大きさの和・輸入＝nationgood_s の crossImportValue と crossImportQty の和・工事の採算＝aib_s の buildingSlowCount÷pendBuildingCount・飢えの死＝popyear_s。
# (戊) 9 か国と世界の、年ごとの実質の産出と人口（その年の四半期の平均）。(己) 開幕 5 年の物価＝pxgoods_s の q0〜q19 の財の中央と、pxmonth_s の最初の 24 か月の物価（種を平均した基線→腕の値だけを並べる）と、船と在庫の開幕の解き（osolve_s）と最初の 8 四半期の船の財の買い（事前登録 [17] の読み。[17] が挙げた openmk_s と pxmonth_s には船の財が無い＝値段でなく量で読む）。
import collections as C, os, random, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
PER = ((1783, 1789), (1790, 1815), (1816, 1849), (1850, 1899), (1900, 1950)); YS = (1784, 1800, 1820, 1850, 1880, 1913, 1949)
NINE = 'イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ 清'.split()


def bd(y): return next((i for i, (a, b) in enumerate(PER) if a <= y <= b), None)


def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v and abs(v) < 1e300 else 0.0


def rd(d, t, s, cols):
    with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in cols]; m = max(I) + 1
        for l in f:
            v = l.rstrip('\r\n').split('\t', m)
            if len(v) >= m: yield [v[i] for i in I]


def one(a):
    d, s = a; N = C.Counter(); W = C.Counter(); qs = C.defaultdict(set); ms = C.defaultdict(list); G9 = C.Counter()
    for q, y, n, k, sk, sb, af, cw, pl, rg in rd(d, 'nation', s, ('quarter', 'year', 'nation', 'totalPopulationK', 'soldierK', 'stateFacilityStartedCount', 'adminFillMeanShare', 'civilWarMonths', 'priceLevel', 'realGdpPerYear')):
        b = bd(int(y))
        if b is None: continue
        qs[b].add(q); N['国の数', b] += 1; N['兵（世界の和）', b] += fl(sk); N['国営の着工', b] += fl(sb); N['内戦の月', b] += fl(cw); N['実質の産出（世界の和）', b] += fl(rg); N['人口（世界の和）', b] += fl(k)
        W['行政の充足（人口の重み）', b] += fl(k) * fl(af); ms[b].append(fl(pl))
        if int(y) in YS:
            for nm in ('世界',) + ((n,) if n in NINE else ()) + (('清と 8 国の外',) if n not in NINE else ()) + (('残り 8 国の和',) if n in NINE and n != '清' else ()):
                G9['年の産出 ' + nm, int(y)] += fl(rg) / 4; G9['年の人口 ' + nm, int(y)] += fl(k) / 4
    o = {(k, b): v / len(qs[b]) for (k, b), v in N.items()}; o.update(G9)
    for (k, b), v in W.items(): o[k, b] = v / max(1e-9, N['人口（世界の和）', b])
    for b, v in ms.items(): o['物価の水準の国の中央', b] = st.median(v)
    G = C.Counter(); ys = C.defaultdict(set); M = ('bankLoansQ', 'broadQ', 'baseQ', 'investorSavQ', 'merchDebtQ', 'hhLoansQ')
    for y, n, q, g, *v in rd(d, 'mbilln', s, ('year', 'nation', 'quarters', 'goldQ') + M):
        b = bd(int(y)); q = fl(q)
        if b is None or q <= 0: continue
        ys[b].add(y)
        for nm, x in zip(M, v): G['金の ' + nm, b] += fl(x) * fl(g) / q / q
    for (k, b), v in G.items(): o[k, b] = v / len(ys[b])
    Q = C.Counter()
    for y, c, sz, fo, df in rd(d, 'clsflow', s, ('year', 'className', 'sizeK', 'fallOutK', 'deathsFamineK')):
        b = bd(int(y))
        if b is None: continue
        Q['飢えの死（全ての層・clsflow）', b] += fl(df)
        if c == '資本家': Q['資本家の人数', b] += fl(sz); Q['資本家の転落', b] += fl(fo); Q['資本家の飢えの死', b] += fl(df)
    for y, v in rd(d, 'popyear', s, ('year', 'deathsFamineK')):
        if bd(int(y)) is not None: Q['[16] 飢えの死（popyear）', bd(int(y))] += fl(v)
    R = C.Counter()
    for y, a1, b1 in rd(d, 'aib', s, ('year', 'pendBuildingCount', 'buildingSlowCount')):
        if bd(int(y)) is not None: R['p', bd(int(y))] += fl(a1); R['s', bd(int(y))] += fl(b1)
    for b in range(5): o['[16] 遅い工事の割合（aib）', b] = R['s', b] / max(1e-9, R['p', b]); o['[16] 工事中の件数（aib）', b] = R['p', b]
    for y, v, q in rd(d, 'nationgood', s, ('year', 'crossImportValue', 'crossImportQty')):
        if bd(int(y)) is not None: Q['[16] 輸入の額（nationgood）', bd(int(y))] += fl(v); Q['[16] 輸入の量（nationgood）', bd(int(y))] += fl(q)
    if os.path.exists(f'{d}/imcap_s{s}.tsv'):
        T = C.Counter()
        for y, r, rx, vo, vn in rd(d, 'imcap', s, ('year', 'rows', 'rowsDiff', 'valOld', 'valNew')):
            b = bd(int(y))
            if b is not None: T['r', b] += fl(r); T['d', b] += fl(rx); T['o', b] += fl(vo); T['x', b] += abs(fl(vo) - fl(vn))
        for b in range(5): o['[16] 往復の行の割合（imcap）', b] = T['d', b] / max(1e-9, T['r', b]); o['[16] 往復の額÷供給の額（imcap）', b] = T['x', b] / max(1e-9, T['o', b])
    o.update(Q); return o


SH = ('shipTargetPredStock', 'shipCapacityAfterStock', 'shipGoodsStockAfterQty', 'shipGoodsLastDemandQty', 'goodsStockValueAfterStock')


def opening(a):
    d, s = a; P = C.defaultdict(list); H = {}
    for t, n, v in rd(d, 'pxgoods', s, ('time', 'nation', 'priceOverRefTimesLevelMedianRatio')):
        if t[0] == 'q' and int(t[1:]) < 20 and fl(v) > 0: P[n, int(t[1:])].append(fl(v))
    for t, n, v in rd(d, 'pxmonth', s, ('time', 'nation', 'priceLevelIndex')):
        if t[:2] == 'qm' and int(t[2:]) < 24: H[n, int(t[2:])] = fl(v)
    Z = C.Counter()
    for x in rd(d, 'osolve', s, SH):
        for c, v in zip(SH, x): Z['osolve ' + c, 0] += fl(v)
    for q, *x in rd(d, 'nation', s, ('quarter', 'shipGoodsSoldQty', 'shipGoodsDemandQty')):
        if int(q) < 8: Z['nation 船の財の買えた量', int(q)] += fl(x[0]); Z['nation 船の財の注文', int(q)] += fl(x[1])
    return {k: st.median(v) for k, v in P.items()}, H, Z


if __name__ == '__main__':
    BM, BS, X = sys.argv[1:4]; J = [(BM, s) for s in range(1, 11)] + [(BS, s) for s in range(11, 21)] + [(X, s) for s in range(1, 11)]
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, J)); O = list(ex.map(opening, [(BM, s) for s in range(1, 11)] + [(X, s) for s in range(1, 11)]))
    rng = random.Random(1); print('量\t年代か年\t腕÷基線の種 1〜10\t腕÷基線の 20 種\t基線の種 11〜20÷種 1〜10\t幅\t読み\t基線の種 1〜10→腕')
    for k, b in sorted({x for o in R for x in o}):
        z = [[o.get((k, b), 0.0) for o in R[i * 10:i * 10 + 10]] for i in range(3)]; lb = f'{PER[b][0]}〜{PER[b][1]}' if b < 5 else str(b); only = not any((k, b) in o for o in R[10:20]); w = z[0] if only else z[0] + z[1]; h = len(w) // 2; m = []
        if not any(w) and not any(z[2]): continue
        av = f'{st.mean(z[0]):.5g}→{st.mean(z[2]):.5g}'
        if not sum(z[0]): print(k, lb, '-', '-', '-', '-', '基線が 0', av, sep='\t'); continue
        for _ in range(4000): x = w[:]; rng.shuffle(x); m.append(sum(x[:h]) / (sum(x[h:]) or 1e-9))
        m.sort(); r = sum(z[2]) / sum(z[0]); r2 = st.mean(z[2]) / st.mean(w); lo, hi = m[100], m[3899]
        print(k, lb, f'{r:.3f}', f'{r2:.3f}', '-' if only else f'{sum(z[1]) / sum(z[0]):.3f}', f'{lo:.3f}〜{hi:.3f}', '幅の内' if lo <= r <= hi else '幅の外（M だけ）', av, sep='\t')
    for nm, i in (('開幕 5 年の財の値段÷（参照×物価）の中央（pxgoods）', 0), ('開幕 24 か月の物価（pxmonth）', 1), ('開幕の船と在庫の解き（osolve_s の 60 か国の和）と、船の財の買い（nation_s の世界の和・最初の 8 四半期）', 2)):
        K = sorted({k for o in O for k in o[i]}, key=lambda k: (k[0], k[1])); A = [st.mean([o[i][k] for o in O[:10] if k in o[i]] or [0]) for k in K]; B = [st.mean([o[i][k] for o in O[10:] if k in o[i]] or [0]) for k in K]
        for n in sorted({k[0] for k in K}): print(nm, n, ' '.join(f'{k[1]}:{a:.3f}→{b:.3f}' for k, a, b in zip(K, A, B) if k[0] == n and (i == 2 or k[1] % (4 if i == 0 else 6) in (0, 3 if i == 0 else 5))), sep='\t')
