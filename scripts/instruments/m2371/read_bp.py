# (2371) 合流（波373）の足しの読み（線 c373bp＝国債の値段を〈平均クーポン÷市場の金利〉から出す）。全て〈世界の数〉＝記録だけ・門ではない。腕の前に固定。読むだけ・エンジンの関数は呼ばない。
#   python -I -X utf8 read_bp.py <基線 M> <基線 S11> <線 M> <線 S11>
# ① 貸し残高÷年の名目 GDP・貸し残高÷広い貨幣＝mbilln の年の行（貸し残高が正の国×年の平均）と、その国×年の数。基線の種 11〜20 の生に mbilln は無い＝S11 の線も基線 M と比べる ② 政策金利（nation の bondPolicyRateTermPerYear÷0.012・国債のある国の四半期の平均。仏・米・墺・オスマンは別に）
# ③ 銀行の信頼の目標の下げの推定（0.5×max(0,1−値段)×min(1,国債÷年の名目 GDP)・fiscal と nation から式で追った近似・過熱と不履行を除く・実測ではない。基線は旧の式と新の式の両方）と、市場の金利 ④ 切り下げの国×月（国債の不履行は post.py の [170] が全部の国で数える） ⑤ 世界の実質の産出（nation の realGdpPerYear の和）。fiscal は主な 9 国だけの表
# 比は 10 種の平均どうし。幅＝基線 20 種を 10 対 10（mbilln の行は 10 種を 5 対 5＝広め）へ 4,000 回割り直した平均の比の両側 5%（20 種の束の比と並べる）。
import collections as C, os, random, sys
from concurrent.futures import ProcessPoolExecutor
PER = ((1783, 1784), (1785, 1815), (1816, 1849), (1850, 1899), (1900, 1949)); NM = ('フランス', 'アメリカ', 'オーストリア', 'オスマン')


def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v and abs(v) < 1e300 else 0.0


def tab(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            c = l.rstrip('\r\n').split('\t'); yield [c[i] for i in ix]


def per(y): return next((p for p in PER if p[0] <= y <= p[1]), None)


def one(a):
    k, d, s = a; o = C.Counter(); n = C.Counter(); gdp = {}
    for y, na, g, rg, dt, pr in tab(f'{d}/nation_s{s}.tsv', ('year', 'nation', 'nominalGdpPerYear', 'realGdpPerYear', 'govDebtStock', 'bondPolicyRateTermPerYear')):
        y = int(y); p = per(y); gdp[na, y] = fl(g)
        if not p: continue
        o['実質の産出', p] += fl(rg)
        if fl(dt) > 0:
            for w in ('国債のある国',) + ((na,) if na in NM else ()): o['政策金利 ' + w, p] += fl(pr) / 0.012; n['政策金利 ' + w, p] += 1
    if os.path.isfile(f'{d}/mbilln_s{s}.tsv'):
        for y, na, qn, ln, bm in tab(f'{d}/mbilln_s{s}.tsv', ('year', 'nation', 'quarters', 'bankLoansQ', 'broadQ')):
            y = int(y); p = per(y); v = fl(ln)
            if not p or v <= 0 or not fl(qn): continue
            for nm, z in (('貸し残高÷年の名目GDP', gdp.get((na, y), 0) * fl(qn)), ('貸し残高÷広い貨幣', fl(bm))):
                if z > 0: o[nm, p] += v / z; n[nm, p] += 1
            o['貸し残高のある国×年', p] += 1
    for m, na, y, debt, r, cp, dv in tab(f'{d}/fiscal_s{s}.tsv', ('monthIndex', 'nation', 'year', 'govDebtStock', 'govBondRatePerYear', 'govAvgCouponPerYear', 'devaluedPerMonth')):
        y = int(y); p = per(y)
        if not p: continue
        o['切り下げの国×月', p] += fl(dv) > 0
        if fl(debt) <= 0 or fl(r) <= 1e-9: continue
        w = min(1.0, fl(debt) / gdp[na, y]) if gdp.get((na, y)) else 0
        for nm, x in (('新の式', fl(cp) / fl(r)), ('旧の式', 0.024 / fl(r))): o['信頼の目標の下げ ' + nm, p] += 0.5 * max(0, 1 - x) * w; n['信頼の目標の下げ ' + nm, p] += 1
        o['市場の金利', p] += fl(r); n['市場の金利', p] += 1; o['国債の値段 新の式', p] += fl(cp) / fl(r); n['国債の値段 新の式', p] += 1
    r = {k2: v / n[k2] if k2 in n else v for k2, v in o.items()}
    return k, s, r


def main(b1, b2, l1, l2):
    for d in (b1, b2, l1, l2):
        if not os.path.isdir(d): print('無い:', d); sys.exit(2)
    J = [('基', d, s) for d, S in ((b1, range(1, 11)), (b2, range(11, 21))) for s in S] + [('線', d, s) for d, S in ((l1, range(1, 11)), (l2, range(11, 21))) for s in S]
    with ProcessPoolExecutor(6) as ex: R = {(k, s): r for k, s, r in ex.map(one, J)}
    ks = sorted({k for r in R.values() for k in r}, key=lambda k: (k[0], str(k[1]))); rnd = random.Random(2371)
    print('量\t期\t基 M→線 M（比）\t基 S11→線 S11（比）\t束の比\t割り直しの幅（両側 5%）\t判じ')
    for k in ks:
        MB = k[0].startswith('貸し残高'); g = lambda a, S: [R[a, s - 10 if MB and a == '基' and s > 10 else s].get(k, 0.0) for s in S]; av = lambda x: sum(x) / len(x); A, B = range(1, 11), range(11, 21)
        z = [av(g(a, S)) for a, S in (('基', A), ('線', A), ('基', B), ('線', B))]; b = g('基', range(1, 11 if MB else 21)); h = len(b) // 2; w = []
        for _ in range(4000):
            rnd.shuffle(b); w.append(av(b[:h]) / av(b[h:]) if av(b[h:]) else 1.0)
        w.sort(); lo, hi = w[100], w[3899]; q = lambda x, y: y / x if x else float('nan'); f = q(z[0] + z[2], z[1] + z[3]); r1, r2 = q(z[0], z[1]), q(z[2], z[3])
        print(f'{k[0]}\t{k[1][0]}〜{k[1][1]}\t{z[0]:.4g}→{z[1]:.4g}（{r1:.3f}）\t{z[2]:.4g}→{z[3]:.4g}（{r2:.3f}）\t{f:.3f}\t{lo:.3f}〜{hi:.3f}\t{"幅の外・2 組とも同じ向き" if (r1 - 1) * (r2 - 1) > 0 and not lo <= f <= hi else "幅の内か片方だけ"}')


if __name__ == '__main__': main(*sys.argv[1:5])
