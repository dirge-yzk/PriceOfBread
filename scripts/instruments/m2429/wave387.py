# (2429) 合流（波387）の挙動の線 2 本（c387lr＝陸と海の道・c387oh＝金融の過熱度を消す）の世界の数（全て記録だけ・門ではない・腕の前に列と数え方を決めた）。読むだけ。
#   python -I -X utf8 wave387.py <基線 M> <基線 S11> <腕 M> <腕 S11>
# 値＝種ごとの量の 10 種の平均の比（腕÷基線）を 種 1〜10／11〜20 と 20 種の束で。幅＝基線 20 種を 10 対 10 へ 4,000 回割り直した比の両側 5%。種を対にしない。両方の組が同じ向きで束が幅の外の時だけ〈動いた〉。
# (甲) 銀行 mbilln_s（国×年）：信頼・政策金利・貸し÷広義の貨幣を、fiscal_s の 9 か国と残りの国に分けて国×年の平均で出す（紙の見込みの〈全国〉は 9 か国の数）。
# (乙) 銀行の信頼の分布（.99 未満・.9 未満・.75 未満の国×年の割合・不履行の無い国×年だけ＝nation_s の sovereignDefaultCumulativeCount が前の年から増えていない）。基線の側も出す。
# (丙) 外国の資本 invfin_s：fciNewFlowStockDelta×fxRate の四半期の和の平均（世界・清・ロシア／1850 年の前と後）。S11 の生には表が無い＝種 1〜10 だけ。
# (丁) 船と線路 trnation_s・港 port_s・荷 capskip_s を、交戦中の国×年（nation_s の atWarMonths の年の和＞0）と平時に分け、国×年あたりの平均で出す（交戦の年の数が替わっても割れない）。
# (戊) 物価の水準の国の中央（nation_s・各年の第 3 四半期）・世界の人口・国債の不履行の回数（20 種・全期間）・交戦の国×年の数。
import collections as C, os, random, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
N9 = set('イギリス フランス ロシア プロイセン オーストリア アメリカ 清 オスマン 日本'.split())
PER = ((1783, 1815), (1816, 1849), (1850, 1899), (1900, 1949))


def bd(y): return next((i for i, (a, b) in enumerate(PER) if a <= y <= b), None)


def fl(x):
    try: v = float(x)
    except ValueError: return None
    return v if v == v and abs(v) < 1e300 else None


def rd(d, t, s, cols):
    p = f'{d}/{t}_s{s}.tsv'
    if not os.path.isfile(p): return
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in I]


def one(a):
    d, s = a; S = C.Counter(); n = C.Counter(); war = C.Counter(); dc = {}; dflt = C.Counter(); pl = C.defaultdict(list); o = {}
    for q, y, nm, w, dcum, p, pop in rd(d, 'nation', s, ('quarter', 'year', 'nation', 'atWarMonths', 'sovereignDefaultCumulativeCount', 'priceLevel', 'totalPopulationK')):
        y = int(y); war[nm, y] += fl(w) or 0; v = fl(dcum) or 0
        if v > dc.get(nm, 0): dflt[nm, y] += v - dc.get(nm, 0)
        dc[nm] = v
        if int(q) % 4 == 2:
            if fl(p) is not None: pl[y].append(fl(p))
            if y in (1815, 1849, 1899, 1949): S['世界の人口', y] += fl(pop) or 0
    for y in (1815, 1849, 1899, 1949): o['戊 世界の人口（千人）', str(y)] = S['世界の人口', y]; o['戊 物価の水準の国の中央', str(y)] = st.median(pl[y]) if pl[y] else 0
    o['戊 国債の不履行の回数', '全期間'] = sum(dflt.values())
    for i, (u, v) in enumerate(PER): o['戊 交戦の国×年の数', f'{u}〜{v}'] = sum(1 for (nm, y), m in war.items() if m > 0 and u <= y <= v)
    A = C.defaultdict(list)
    for y, nm, k, c, r, l, b in rd(d, 'mbilln', s, ('year', 'nation', 'quarters', 'confidenceQ', 'policyRateQ', 'bankLoansQ', 'broadQ')):
        y = int(y); k = fl(k); i = bd(y)
        if not k or i is None: continue
        c, r, l, b = (fl(x) or 0 for x in (c, r, l, b)); g = '9 か国' if nm in N9 else '残りの国'; e = f'{PER[i][0]}〜{PER[i][1]}'
        A['甲 信頼 ' + g, e].append(c / k); A['甲 政策金利 ' + g, e].append(r / k)
        if b > 0: A['甲 貸し÷広義の貨幣 ' + g, e].append(l / b)
        if nm in ('ロシア', '清'): A['甲 政策金利 ' + nm, e].append(r / k)
        if not dflt[nm, y]:
            for z in (.99, .9, .75): A[f'乙 信頼が {z} 未満の国×年の割合（不履行の無い年）', e].append(float(c / k < z))
    fc = C.Counter(); qs = {0: set(), 1: set()}
    for q, y, nm, fx, v in rd(d, 'invfin', s, ('quarter', 'year', 'nation', 'fxRate', 'fciNewFlowStockDelta')):
        h = int(int(y) >= 1850); qs[h].add(q); x = (fl(v) or 0) * (fl(fx) or 0); fc['世界', h] += x
        if nm in ('清', 'ロシア'): fc[nm, h] += x
    for (nm, h), x in fc.items(): o['丙 外国の資本の新しい流れ（四半期の和） ' + nm, ('1850 年より前', '1850 年から')[h]] = x / max(1, len(qs[h]))
    W = lambda nm, y: '交戦中' if war[nm, y] > 0 else '平時'
    for y, nm, a1, a2, a3, a4, a5 in rd(d, 'trnation', s, ('year', 'nation', 'shipTargetIndex', 'shipCapacityEnd', 'railTargetIndex', 'inlandPotentialShare', 'seaPotentialWeightEnd')):
        y = int(y); i = bd(y)
        if i is None: continue
        for k, x in (('船の目標', a1), ('船の量', a2), ('線路の目標', a3), ('海の潜在量', a5)): A[f'丁 {k} {W(nm, y)}', f'{PER[i][0]}〜{PER[i][1]}'].append(fl(x) or 0)
    c1 = C.Counter()
    for y, nm, a1, a2, a3, a4, a5 in rd(d, 'capskip', s, ('year', 'nation', 'seaWeight', 'landWeight', 'seaToLandWeight', 'seaCutSellerWeight', 'seaCutBuyerWeight')):
        for k, x in (('海の荷', a1), ('陸の荷', a2), ('海から陸へ替えた荷', a3), ('通らなかった荷 売り手の側', a4), ('通らなかった荷 買い手の側', a5)): c1[k, nm, int(y)] += fl(x) or 0
    for y, nm, a1, a2, a3 in rd(d, 'port', s, ('year', 'nation', 'portThroughput', 'portCapacityEnd', 'tradePotentialWeight')):
        for k, x in (('港の取扱高', a1), ('港の容量', a2), ('港の潜在量', a3)): c1[k, nm, int(y)] += fl(x) or 0
    for (k, nm, y), x in c1.items():
        i = bd(y)
        if i is not None: A[f'丁 {k} {W(nm, y)}', f'{PER[i][0]}〜{PER[i][1]}'].append(x)
    for k, v in A.items(): o[k] = st.mean(v)
    return o


if __name__ == '__main__':
    J = [(sys.argv[1 + 2 * i + j], s) for i in (0, 1) for j in (0, 1) for s in (range(1, 11), range(11, 21))[j]]
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, J))
    rng = random.Random(1); print('量', '年の帯', '基線 1〜10／11〜20', '腕 1〜10／11〜20', '腕÷基線 1〜10／11〜20', '束', '幅', '読み', sep='\t')
    r = lambda x, y: x / y if y else float('nan')
    for k in sorted({x for o in R for x in o}):
        only = k[0][0] == '丙'; z = [[o.get(k, 0.0) for o in R[i * 10:i * 10 + 10]] for i in range(4)]; b = z[0] + ([] if only else z[1]); m = []
        if not sum(b): print(*k, *('／'.join(f'{st.mean(x):.4g}' for x in z[j:j + 2]) for j in (0, 2)), '基線 0', sep='\t'); continue
        h = len(b) // 2
        for _ in range(4000): x = b[:]; rng.shuffle(x); m.append(r(sum(x[:h]), sum(x[h:])))
        m = sorted(x for x in m if x == x) or [float('nan')]; lo, hi = m[int(len(m) * .025)], m[int(len(m) * .975)]
        q = (r(sum(z[2]), sum(z[0])), float('nan') if only else r(sum(z[3]), sum(z[1]))); t = q[0] if only else r(sum(z[2]) + sum(z[3]), sum(b))
        same = only or (q[0] - 1) * (q[1] - 1) > 0; word = '動いた' if same and not lo <= t <= hi else '幅の内' if lo <= t <= hi else '向きが割れた'
        print(*k, *('／'.join(f'{st.mean(x):.4g}' for x in z[j:j + 2]) for j in (0, 2)), '／'.join(f'{x:.3f}' for x in q), f'{t:.3f}', f'{lo:.3f}〜{hi:.3f}', word, sep='\t')
