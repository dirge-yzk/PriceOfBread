"""(2262) c351ft の読み（読むだけ）：止める線 2〜4 と記録。事前登録 measurements/m2262_20261225_prereg_ft.txt の [6][7]。
使い方：python -I -X utf8 ft_read.py <基準の生> <腕の生> [--seeds 1-10]   （腕を - にすると基準だけを数える）
表：trstat_s・fiscal_s・popyear_s・region_s・nation_s・scalars_s・wars_s（無い表の段は〈表なし〉と書いて飛ばす＝S11 の基準には popyear_s が無い）
止める線の判定は 4 の段と 2 の段だけが機械で決まる。3 は件を挙げるだけ（原因は手で読む）。"""
import collections as C, os, sys
from concurrent.futures import ProcessPoolExecutor
NINE = '清 ロシア オスマン フランス イギリス プロイセン オーストリア 日本 アメリカ'.split()
PER = ((1783, 1799), (1800, 1849), (1850, 1899), (1900, 1950)); YRS = (1800, 1850, 1900, 1913, 1949)
def rd(p, cols):
    if not os.path.exists(p): return
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) for c in cols]; n = max(ix)
        for l in f:
            a = l.rstrip('\n').split('\t')
            if len(a) > n: yield [a[i] for i in ix]
def fl(x):
    try: return float(x)
    except ValueError: return 0.0
def pi(y): return next(i for i, (a, b) in enumerate(PER) if a <= y <= b)
def seed(a):
    d, s = a; P = lambda t: f'{d}/{t}_s{s}.tsv'; o = {}
    e = C.Counter(); ny = C.defaultdict(set)
    for sc, y, nm, v in rd(P('trstat'), ('scope', 'year', 'name', 'value')):
        if sc == 'E': e[nm] += fl(v); ny[nm].add(y)
    o['enemy'] = dict(e); o['trstat'] = os.path.exists(P('trstat'))
    q = C.defaultdict(lambda: [0, 0, 0, 1.0]); tr = C.defaultdict(lambda: [0.0, 0.0])
    for n, y, r, tf, rv in rd(P('fiscal'), ('nation', 'year', 'payRateShare', 'ledgerTariffPerMonth', 'revenueBasePerMonth')):
        y = int(y); t = tr[n, y]; t[0] += fl(tf); t[1] += fl(rv)
        if n in NINE and 1850 <= y <= 1950:
            r = float(r); v = q[n]; v[0] += 1; v[1] += r < 1; v[2] += r < .99; v[3] = min(v[3], r)
    o['pay'] = dict(q); g = C.defaultdict(list)
    for (n, y), (a1, b1) in tr.items():
        if n in NINE and b1 > 0 and y <= 1950: g[pi(y)].append(a1 / b1)
    o['tarrev'] = {k: sorted(v)[len(v) // 2] for k, v in g.items()}
    own = C.defaultdict(dict)
    for y, n, r, p in rd(P('region'), ('year', 'nation', 'region', 'populationK')): own[int(y)][r] = (n, fl(p))   # 年の最後の行が残る
    fam = C.Counter(); prev = {}; ev = []; rows = C.defaultdict(dict)
    for y, n, p, d1, i1, o1 in rd(P('popyear'), ('year', 'nation', 'populationK', 'deathsFamineK', 'crossBorderInK', 'crossBorderOutK')):
        y = int(y); rows[n][y] = (fl(p), fl(i1) - fl(o1), fl(d1))
        if y <= 1950: fam['世界', pi(y)] += fl(d1); fam[n, pi(y)] += fl(d1)
    def ceded(n, y0): A, B = own.get(y0, {}), own.get(y0 + 1, {}); return [(g1, v[1], B[g1][0]) for g1, v in A.items() if v[0] == n and g1 in B and B[g1][0] != n]
    for n, ys in rows.items():
        for y in sorted(ys):
            if y - 1 not in ys or ys[y - 1][0] <= 50: continue
            p0, (p1, mig, f1) = ys[y - 1][0], ys[y]; d1 = p1 - p0 - mig
            if d1 / p0 >= -0.10: continue
            c0 = ceded(n, y - 1); c1 = ceded(n, y); c9 = ceded(n, y - 2); r0 = d1 + sum(v for _, v, _ in c0)
            if r0 / p0 < -0.10: r0 = max(r0, d1 + sum(v for _, v, _ in c0 + c1), d1 + sum(v for _, v, _ in c0 + c9))
            ev.append((n, y, p0, p1, mig, f1, r0, r0 / p0 < -0.10, ' '.join(f'{g1}→{b}' for g1, _, b in (c0 + c1)[:4])))
    o['fam'] = dict(fam) if rows else None; o['ev'] = ev
    pop = C.defaultdict(float); gdp = C.defaultdict(lambda: C.defaultdict(float)); lastq = {}
    for qn, y, n, p, r in rd(P('nation'), ('quarter', 'year', 'nation', 'populationK', 'realGdpPerYear')):
        y = int(y)
        if y in YRS: gdp[y][n, 'g', qn] = fl(r); gdp[y][n, 'p', qn] = fl(p); lastq[y] = max(lastq.get(y, 0), int(qn))
    o['world'] = {}
    for y in YRS:
        G = {k[0]: v for k, v in gdp[y].items() if k[1] == 'g' and int(k[2]) == lastq[y]}; S = sum(v for k, v in gdp[y].items() if k[1] == 'p' and int(k[2]) == lastq[y])
        if G: top = max(G, key=G.get); o['world'][y] = (S, sum(G.values()), G[top] / max(1e-9, sum(G.values())), top)
    t = C.defaultdict(list)
    for y, n, r in rd(P('scalars'), ('year', 'nation', 'tradeToGdpRatio')):
        if n in NINE and int(y) <= 1950: t[pi(int(y))].append(fl(r))
    o['tg'] = {k: sum(v) / len(v) for k, v in t.items()}
    o['wars'] = sum(1 for _ in rd(P('wars'), ('startYear',)))
    return s, o
def load(d, ss):
    with ProcessPoolExecutor(5) as ex: return dict(ex.map(seed, [(d, s) for s in ss]))
def main():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]; ss = '1-10'
    if '--seeds' in sys.argv: ss = sys.argv[sys.argv.index('--seeds') + 1]; a.remove(ss)
    lo, hi = map(int, ss.split('-')); ss = range(lo, hi + 1); R = [('基準', load(a[0], ss))]
    if a[1] != '-': R.append(('腕', load(a[1], ss)))
    print('## 止める線 2：敵の組の成約（trstat_s の E の行・全期間の和）')
    for nm, X in R:
        for s in ss:
            e = X[s]['enemy']
            if not e: print(nm, s, '表なし' if not X[s]['trstat'] else 'E の行なし（この線の前の計器）'); continue
            k = ('enemyPairDealsPerYear', 'belligerentThirdDealsPerYear', 'belligerentHomeDealsPerYear', 'enemyPairClearingsPerYear'); v = [e.get(x, 0) for x in k]
            print(nm, s, f'敵の組 {v[0]:.0f}・第三国 {v[1]:.0f}・国内 {v[2]:.0f}・敵の組が在った清算 {v[3]:.0f}', '★止める線' if v[0] != 0 or min(v[1:]) <= 0 else '内')
    print('## 止める線 3：1 年に 1 割を超える人口減（移住を引く・50 千人を超える国）。州の移りを引いても 1 割を超える件に ★（原因を読む）')
    for nm, X in R:
        for s in ss:
            if X[s]['fam'] is None: print(nm, s, '表なし'); continue
            ev = X[s]['ev']; print(nm, s, f'全 {len(ev)} 件・州の移りを引いて残る {sum(x[7] for x in ev)} 件・飢えの死が前の年の人口の 1% を超える {sum(x[5] > .01 * x[2] for x in ev)} 件')
            for n, y, p0, p1, mig, f1, r0, bad, c in ev:
                if bad or f1 > .01 * p0: print('  ★' if bad else '  ', n, y, f'{p0:.0f}→{p1:.0f}・越境 {mig:+.0f}・飢えの死 {f1:.0f}・説明の付かない残り {r0:+.0f}｜{c}')
    print('## 止める線 4：払える率 1 未満の月（9 か国・1850〜1950 年）。登録の字＝その種で 2% を超え、かつ基準の同じ種の 3 倍を超える。和の行＝同じ線を種の和で読む（どちらで止めるかは事前登録の追記 2＝腕の前の決め待ち）')
    tot = [[0, 0] for _ in R]; hit = []
    for s in ss:
        z = []
        for nm, X in R:
            v = X[s]['pay'].values(); m = sum(x[0] for x in v); z.append((sum(x[1] for x in v), m, sum(x[2] for x in v), min([x[3] for x in v] or [1])))
        l = ' ｜ '.join(f'{nm} {x[0]}/{x[1]}（{x[0] / max(1, x[1]):.2%}）0.99 未満 {x[2]}・最小 {x[3]:.3f}' for (nm, _), x in zip(R, z))
        for t0, x in zip(tot, z): t0[0] += x[0]; t0[1] += x[1]
        if len(z) == 2: l += ' ｜ ' + ('★種ごとの字で当たる' if z[1][0] > .02 * z[1][1] and z[1][0] / max(1, z[1][1]) > 3 * z[0][0] / max(1, z[0][1]) else '内')
        if '★' in l: hit.append(s)
        print(s, l)
    l = ' ｜ '.join(f'{nm} {a1}/{b1}（{a1 / max(1, b1):.2%}）' for (nm, _), (a1, b1) in zip(R, tot))
    if len(tot) == 2: l += ' ｜ ' + ('★和で当たる' if tot[1][0] > .02 * tot[1][1] and tot[1][0] / max(1, tot[1][1]) > 3 * tot[0][0] / max(1, tot[0][1]) else '和は内') + f'｜種ごとの字で当たる種 {len(hit)}（{hit}）'
    print('和', l)
    print('## 記録：プロイセンとフランスの不足（0.99 未満の月・最も低い率・1850〜1950 年）')
    for n in ('プロイセン', 'フランス'):
        for nm, X in R: print(n, nm, ' '.join(f"{X[s]['pay'].get(n, [0, 0, 0, 1])[2]}/{X[s]['pay'].get(n, [0, 0, 0, 1])[3]:.2f}" for s in ss))
    print('## 記録：飢えの死（千人）・期間は', PER)
    for n in ('世界', 'イギリス'):
        for i in range(4):
            for nm, X in R:
                v = [X[s]['fam'].get((n, i), 0) for s in ss if X[s]['fam'] is not None]
                if v: print(n, PER[i], nm, f'和 {sum(v):.0f}｜', ' '.join(f'{x:.0f}' for x in v))
    for t, k in (('関税÷歳入（国×年の中央・9 か国）', 'tarrev'), ('貿易÷GDP（国×四半期の平均・9 か国）', 'tg')):
        print('## 記録：' + t)
        for i in range(4):
            for nm, X in R: v = [X[s][k].get(i, 0) for s in ss]; print(PER[i], nm, f'平均 {sum(v) / len(v):.4f}｜', ' '.join(f'{x:.3f}' for x in v))
    print('## 記録：世界の人口・実質の産出・首位の国の産出の割合')
    for y in YRS:
        for nm, X in R:
            v = [X[s]['world'].get(y) for s in ss]; v = [x for x in v if x]
            if v: print(y, nm, f'人口 {sum(x[0] for x in v) / len(v):.0f}・産出 {sum(x[1] for x in v) / len(v):.5g}・首位 {sum(x[2] for x in v) / len(v):.3f}｜', ' '.join(f'{x[3]}{x[2]:.2f}' for x in v))
    for nm, X in R: print('戦争の数', nm, ' '.join(str(X[s]['wars']) for s in ss))
if __name__ == '__main__': main()
