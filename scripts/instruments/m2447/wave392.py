# (2447) 合流（波392）の挙動の線 1 本（c392ps＝義務教育・健康保険・軍の燃料の請求を今の値段で払う）の世界の数（全て記録だけ・門ではない・腕の前に列と数え方を決めた）。読むだけ。m2441/wave390.py の写し（[16] の列を外し、請求・軍・原油の列へ替えた）。
#   python -I -X utf8 wave392.py <基線 M> <基線 S11> <腕 M>
# 値＝種ごとの量の 10 種の平均の比（腕 種 1〜10 ÷ 基線 種 1〜10・÷ 基線の 20 種）。幅＝基線 20 種を 10 対 10 へ 4,000 回割り直した比の両側 5%。種を対にしない。
# S11 を回していない＝〈動いた〉とは書かない（2 つの組の向きで確かめていない）。読みの列は〈幅の内〉か〈幅の外（M だけ）〉。種 1〜10 は同じ開幕を分け合うので、1783〜1815 年の行の幅は開幕のくじを全部は含まない。
# (甲) nation_s (乙) mbilln_s (丙) clsflow_s は m2441 と同じ数え方。(丁) fiscal_s：教育・薬代・陸軍の払い÷歳入（国ごとの期間の和の比を、国で平均）。薬代＝−ledgerWelfare−claimWelfare×率。(戊) armsfill_s：四半期 8・20・40 の軍事の目盛り（9 か国）と、期間ごとの小銃の発注÷必要（国×四半期の平均）。
# (己) sellr_s（10 年おきの断面）：首都（国ごとの最初の行の州）で原油の産出が 0 を越える物の、原油の需要と産出の和・値段の中央、世界の需要と産出の和。軍の燃料の買いが発見の門で消えた分は、この首都の行に出る見込み。
import collections as C, random, statistics as st, sys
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
    o.update(Q); F = C.defaultdict(lambda: [0.0] * 4)
    for y, n, r, w, cw, e, a, rv in rd(d, 'fiscal', s, ('year', 'nation', 'payRateShare', 'ledgerWelfarePerMonth', 'claimWelfarePerMonth', 'ledgerEducationPerMonth', 'ledgerArmyPerMonth', 'revenueBasePerMonth')):
        b = bd(int(y))
        if b is None: continue
        t = F[b, n]; t[0] -= fl(e); t[1] += -fl(w) - fl(cw) * fl(r); t[2] -= fl(a); t[3] += fl(rv)
    for i, nm in enumerate(('教育の払い÷歳入（国の平均）', '薬代の払い÷歳入（国の平均）', '陸軍の払い÷歳入（国の平均）')):
        for b in range(5):
            v = [t[i] / t[3] for (b2, _), t in F.items() if b2 == b and t[3] > 0]
            if v: o[nm, b] = st.mean(v)
    A = C.defaultdict(list)
    for q, y, n, w, od, mi in rd(d, 'armsfill', s, ('quarter', 'year', 'nation', 'rifleWantQty', 'rifleOrderQty', 'militaryIndex')):
        if q in ('q8', 'q20', 'q40') and n in NINE: o['軍事の目盛り ' + n, q] = fl(mi)
        if bd(int(y)) is not None and fl(w) > 0: A[bd(int(y))].append(fl(od) / fl(w))
    for b, v in A.items(): o['小銃の発注÷必要（国×四半期の平均）', b] = st.mean(v)
    cap = {}; O = C.Counter(); px = C.defaultdict(list)
    for y, q, r, n, g, de, ma, p in rd(d, 'sellr', s, ('year', 'q', 'region', 'ownerNation', 'good', 'lastDemand', 'lastProduced', 'price')):
        c = cap.setdefault((q, n), r)
        if g != '原油': continue
        y = int(y); O['原油の需要（世界の和）', y] += fl(de); O['原油の産出（世界の和）', y] += fl(ma)
        if c == r and fl(ma) > 0: O['原油の需要（産出の在る首都の和）', y] += fl(de); O['原油の産出（産出の在る首都の和）', y] += fl(ma); O['原油の産出の在る首都の数', y] += 1; px[y].append(fl(p))
    o.update(O)
    for y, v in px.items(): o['原油の値段（産出の在る首都の中央）', y] = st.median(v)
    return o


if __name__ == '__main__':
    BM, BS, X = sys.argv[1:4]; J = [(BM, s) for s in range(1, 11)] + [(BS, s) for s in range(11, 21)] + [(X, s) for s in range(1, 11)]
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, J))
    rng = random.Random(1); print('量\t年代か年\t腕÷基線の種 1〜10\t腕÷基線の 20 種\t基線の種 11〜20÷種 1〜10\t幅\t読み\t基線の種 1〜10→腕')
    for k, b in sorted({x for o in R for x in o}, key=lambda x: (x[0], int(str(x[1]).lstrip('q')))):
        z = [[o.get((k, b), 0.0) for o in R[i * 10:i * 10 + 10]] for i in range(3)]; lb = f'{PER[b][0]}〜{PER[b][1]}' if isinstance(b, int) and b < 5 else str(b); only = not any((k, b) in o for o in R[10:20]); w = z[0] if only else z[0] + z[1]; h = len(w) // 2; m = []
        if not any(w) and not any(z[2]): continue
        av = f'{st.mean(z[0]):.5g}→{st.mean(z[2]):.5g}'
        if not sum(z[0]): print(k, lb, '-', '-', '-', '-', '基線が 0', av, sep='\t'); continue
        for _ in range(4000): x = w[:]; rng.shuffle(x); m.append(sum(x[:h]) / (sum(x[h:]) or 1e-9))
        m.sort(); r = sum(z[2]) / sum(z[0]); r2 = st.mean(z[2]) / st.mean(w); lo, hi = m[100], m[3899]
        print(k, lb, f'{r:.3f}', f'{r2:.3f}', '-' if only else f'{sum(z[1]) / sum(z[0]):.3f}', f'{lo:.3f}〜{hi:.3f}', '幅の内' if lo <= r <= hi else '幅の外（M だけ）', av, sep='\t')
