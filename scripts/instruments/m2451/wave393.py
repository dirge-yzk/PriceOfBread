# (2451) 合流（波393）の挙動の線 2 本（c393sel＝荷が着いて値が下がる分まで売り手が値を下げる・c393fue＝軍の燃料を動く車両と機体の割合に比例）の世界の数（全て記録だけ・門ではない・腕の前に列と数え方を決めた）。読むだけ。m2444/wave391.py の写し（列は同じ）。
#   python -I -X utf8 wave393.py <基線 M> <基線 S11> <腕 M> <腕 S11>
# 値＝種ごとの量の 10 種の平均の比（腕÷基線）を 種 1〜10／11〜20 と 20 種の束で。幅＝基線 20 種を 10 対 10 へ 4,000 回割り直した比の両側 5%。種を対にしない。両方の組が同じ向きで束が幅の外の時だけ〈動いた〉。基線の種 11〜20 は (2445)（国の請求を今の値段で払う）を入れる前の木（keep_2444/a11）＝その組の比には (2445) の分が混じる。
# 軍事の目盛り＝armsfill_s の militaryIndex を、四半期 8・20・40 で 9 か国ごとに（反証役 2 人目の求め・記録だけ）。その時に国が在る種だけの平均。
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
    o.update(Q)
    for q, n, v in rd(d, 'armsfill', s, ('quarter', 'nation', 'militaryIndex')):
        if q in ('q8', 'q20', 'q40') and n in NINE: o['軍事の目盛り ' + n, q] = fl(v)
    return o


if __name__ == '__main__':
    S = (range(1, 11), range(11, 21)); J = [(sys.argv[1 + 2 * i + j], s) for i in (0, 1) for j in (0, 1) for s in S[j]]
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, J))
    rng = random.Random(1); print('量\t年代\t腕÷基線 1〜10／11〜20\t束\t幅\t読み\t基線の平均→腕の平均')
    for k in sorted({x[0] for o in R for x in o}):
        for b in sorted({x[1] for o in R for x in o if x[0] == k}, key=lambda x: int(str(x).lstrip('q'))):
            u, v = PER[b] if isinstance(b, int) and b < 5 else (b, '')
            z = [[o.get((k, b), 0.0) for o in R[i * 10:i * 10 + 10]] for i in range(4)]; w = z[0] + z[1]; m = []
            if not any(w) and not any(z[2] + z[3]): continue
            av = f'{st.mean(w):.5g}→{st.mean(z[2] + z[3]):.5g}'
            if not sum(z[0]) or not sum(z[1]): print(k, f'{u}〜{v}', '-', '-', '-', '基線の片方が 0', av, sep='\t'); continue
            for _ in range(4000): x = w[:]; rng.shuffle(x); m.append(sum(x[:10]) / (sum(x[10:]) or 1e-9))
            m.sort(); r1, r2, r = sum(z[2]) / sum(z[0]), sum(z[3]) / sum(z[1]), (sum(z[2]) + sum(z[3])) / sum(w); lo, hi = m[100], m[3899]
            rdg = '動いた' if not lo <= r <= hi and (r1 > 1) == (r2 > 1) else '束が幅の外・向きが割れた' if not lo <= r <= hi else '幅の内'
            print(k, f'{u}〜{v}', f'{r1:.3f}／{r2:.3f}', f'{r:.3f}', f'{lo:.3f}〜{hi:.3f}', rdg, av, sep='\t')
