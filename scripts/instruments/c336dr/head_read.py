"""(2189) c336dr 記録の先頭（止める線ではない・事前登録 [8]）。
使い方：python -I -X utf8 head_read.py <基線の生> <基線の種 例 1-10> <腕の生> <腕の種> > 出力
同じ番号の種を対にしない＝〈種の中央値〉どうしを並べ、比は中央値の比。[ ] は種の最小〜最大。
＊＝基線の種の組と腕の種の組を順位で比べて両側 5% の外（印が無い差は組の揺れの内と読む・両側の種が 4 本に満たない欄は印を付けない・欄が多いので 20 に 1 つは偶然でも付く）。
4b・4c・8・9 は反証役の点検（前半）を受けて M の前に足した（事前登録の追記 3）。
英の本国：腕は merch_s の末尾の列（植民地格を除く州の和・社会移動の頭の人数）、基線は class_s−cpop_s（四半期末・海外の州）。cpop_s か列が無い側は〈無〉。"""
import functools, os, statistics as st, sys
from collections import defaultdict as dd
BD, BS, AD, AS = sys.argv[1:5]
def seeds(s): a, _, b = s.partition('-'); return range(int(a), int(b or a) + 1)
GP = ['フランス', 'イギリス', 'プロイセン', 'オーストリア', 'ロシア', '日本', '清']
MID = ['技師', '教師', '官僚', '医者', '職人']; COL = dict(zip(MID, ['eng', 'tea', 'bur', 'doc', 'art']))
YEARS = [1789, 1800, 1805, 1810, 1815, 1820, 1830, 1850, 1870, 1890, 1900, 1905, 1913, 1930, 1949]
PER = [(1790, 1809), (1810, 1829), (1830, 1849), (1850, 1869), (1870, 1889), (1890, 1899), (1900, 1913), (1914, 1929), (1930, 1950)]
SVC = {'教育', '行政', '医療'}
EARLY = [1800, 1805, 1810, 1815, 1820]
def rows(d, t, s, want=None):
    p = os.path.join(d, f'{t}{s}.tsv')
    if not os.path.exists(p): return
    with open(p, encoding='utf-8') as f:
        h = {c: i for i, c in enumerate(f.readline().rstrip('\n').split('\t'))}
        for l in f:
            if want and want not in l: continue
            yield h, l.rstrip('\n').split('\t')
def fl(x):
    try: return float(x)
    except ValueError: return float('nan')
def load(d, ss):
    R = dict(warm=dd(list), num=dd(list), home=dd(list), exit=dd(list), svc=dd(list), trip=[], p0=[], job=dd(list), tax=dd(list), art=dd(list))
    for s in ss:
        warm, num, ovs, hm = dd(float), {}, dd(float), dd(float)
        for h, r in rows(d, 'class_s', s):
            n, y, c, k = r[h['nation']], int(r[h['year']]), r[h['className']], fl(r[h['sizeK']])
            if r[0] == 'warm': warm['（世界）', c] += k; warm[n, c] = k
            elif r[0] != 'open' and y in YEARS and n in GP: num[n, c, y] = k       # 年の最後の行が残る
        for k, v in warm.items(): R['warm'][k].append(v)
        for k, v in num.items(): R['num'][k].append(v)
        lastq = {}; seen = False
        for h, r in rows(d, 'cpop_s', s, 'イギリス'):
            y, q = int(r[h['year']]), int(r[h['quarter']])
            if r[h['nation']] != 'イギリス' or y not in YEARS: continue
            seen = True
            if lastq.get(y, -1) < q:
                lastq[y] = q
                for c in list(ovs):
                    if c[1] == y: del ovs[c]
            ovs[r[h['className']], y] += fl(r[h['popK']])
        if seen:
            for (n, c, y), v in num.items():
                if n == 'イギリス' and (c in MID or c == '工場労働者'): R['home']['差', c, y].append(v - ovs.get((c, y), 0.0))
        lastq = {}; prev = {}; tin = tex = tback = 0.0; p0 = n0 = 0; ax = dd(dict)
        for h, r in rows(d, 'merch_s', s):
            if r[h['tier']] == 'Colonial': continue
            n, y, q = r[h['nation']], int(r[h['year']]), int(r[h['quarter']])
            n0 += 1; p0 += not fl(r[h['workerIncomePerCap']]) > 1e-9
            if n == 'イギリス' and y in YEARS:
                if lastq.get(y, -1) < q:
                    lastq[y] = q
                    for c in list(hm):
                        if c[1] == y: del hm[c]
                hm['工場労働者', y] += fl(r[h['workerK']])
                if 'docK' in h:
                    for c in MID:
                        v = fl(r[h[COL[c] + 'K']]); hm[c, y] += v if v == v else 0.0
            if 'docK' in h:
                ax[n, r[h['region']]][q] = (fl(r[h['artX']]), fl(r[h['artExitK']]))
                for c in MID:
                    k = (n, r[h['region']], c); i, e = fl(r[h[COL[c] + 'InK']]), fl(r[h[COL[c] + 'ExitK']])
                    if i != i: continue
                    pq = prev.get(k)
                    if pq and pq[0] == q - 1: tback += min(pq[1], e)
                    tin += i; tex += e; prev[k] = (q, i)
        for k, v in hm.items(): R['home']['列', k[0], k[1]].append(v)
        if tex > 0: R['trip'].append((tin, tex, tback))
        if n0: R['p0'].append(100.0 * p0 / n0)
        for nm, ok in (('本国格の全ての州', None), ('7 国の本国格の州', GP)):     # 職人の片方向の抜け：1 か月だけの稼ぎの揺れ
            t = z0 = md = 0.0
            for (n, _), d1 in ax.items():
                if ok and n not in ok: continue
                for q, (x, e) in d1.items():
                    if not (x == x and e > 0): continue
                    t += e; z0 += e if x <= 0 else 0.0
                    w = [d1[k][0] for k in range(q - 2, q + 3) if k in d1 and d1[k][0] == d1[k][0]]
                    md += e if st.median(w) >= 1 else 0.0
            if t > 0: R['art'][nm, 0].append(100 * z0 / t); R['art'][nm, 1].append(100 * md / t)
        o, z, j = dd(float), dd(float), dd(float)
        for h, r in rows(d, 'clsflow_s', s):
            n, c, y = r[h['nation']], r[h['className']], int(r[h['year']])
            if n not in GP or c not in MID or r[h['phase']] == '1': continue
            for a, b in PER:
                if a <= y <= b:
                    x = fl(r[h['midFallOutK']])
                    if 'artisanDeclineOutK' in h: x += fl(r[h['artisanDeclineOutK']])
                    o[n, c, a] += x; z[n, c, a] += fl(r[h['sizeK']]); j[n, c, a] += fl(r[h['jobSearchOutK']])
        for k in z:
            if z[k] > 0: R['exit'][k].append(100 * o[k] / z[k]); R['job'][k].append(100 * j[k] / z[k])
        tx = dd(list)
        for h, r in rows(d, 'nation_s', s):
            n, y = r[h['nation']], int(r[h['year']])
            if n in GP and y in EARLY:
                v, p, g = fl(r[h['revenueBaseMeanPerMonth']]), fl(r[h['priceLevel']]), fl(r[h['nominalGdpPerYear']])
                if p > 0: tx['実', n, y].append(v / p)
                if g > 0: tx['比', n, y].append(1200 * v / g)
        for k, v in tx.items(): R['tax'][k].append(sum(v) / len(v))
        for h, r in rows(d, 'pband_s', s):
            n, y, g = r[h['nation']], int(r[h['year']]), r[h['good']]
            if n in GP and y in YEARS and g in SVC:
                dm = fl(r[h['demandQtyYear']])
                if dm > 0: R['svc'][n, g, y].append(1 - fl(r[h['shortageQtyYear']]) / dm)
    return R
B, A = load(BD, seeds(BS)), load(AD, seeds(AS))
def med(v): return st.median(v) if v else float('nan')
def side(v, k): return '無' if not v else k % med(v) + ('' if len(v) < 2 else f'[{k % min(v)}〜{k % max(v)}]')
@functools.lru_cache(None)
def ways(n, m, u):      # 順位の和の検定の数え上げ：n 本と m 本の並べ方のうち U＝u になる数
    if u < 0: return 0
    if n == 0 or m == 0: return int(u == 0)
    return ways(n - 1, m, u - m) + ways(n, m - 1, u)
def outside(b, a):      # 両側 5% の外か（同じ値は半分ずつ・U は小さい側へ切り上げ＝控えめ）
    n, m = len(b), len(a)
    if min(n, m) < 4: return False
    u = sum((x > y) + 0.5 * (x == y) for x in b for y in a); u = min(u, n * m - u)
    t = sum(ways(n, m, i) for i in range(n * m + 1))
    return 2 * sum(ways(n, m, i) for i in range(int(-(-u // 1)) + 1)) / t <= 0.05
def cell(b, a, k='%.4g'):
    if not a or not b: return f'{side(b, k)}→{side(a, k)}'
    mb, ma = med(b), med(a); q = ma / mb if mb else float('nan')
    return f'{side(b, k)}→{side(a, k)} ×{q:.2f}' + ('＊' if outside(b, a) else '')
print(f'# (2189) 記録の先頭　基線 {BD} 種 {BS}／腕 {AD} 種 {AS}　書き方：基線の中央値→腕の中央値 ×比')
print('\n## 1 助走の直後の全階級の人数（千人）')
cls = sorted({c for _, c in B['warm']}, key=lambda c: -med(B['warm']['（世界）', c]))
print('国\t' + '\t'.join(cls))
for n in ['（世界）'] + GP: print(n + '\t' + '\t'.join(cell(B['warm'][n, c], A['warm'][n, c]) for c in cls))
print('\n## 2 人数の年表（千人・国の合計＝英は海外込み）')
for c in ['教師', '官僚', '技師', '医者', '職人', '工場労働者']:
    print(f'[{c}]\t' + '\t'.join(map(str, YEARS)))
    for n in GP: print(n + '\t' + '\t'.join(cell(B['num'][n, c, y], A['num'][n, c, y]) for y in YEARS))
print('\n## 3 英の本国（千人）')
print('層\t' + '\t'.join(map(str, YEARS)))
def home(R, c, y): return R['home']['差', c, y] or R['home']['列', c, y]
for c in MID + ['工場労働者']: print(c + '\t' + '\t'.join(cell(home(B, c, y), home(A, c, y)) for y in YEARS))
print('\n## 4 中流の出の率（四半期 %・流れの和÷人数の和・基線は職人の衰えを足す・英は海外込み）')
for c in MID:
    print(f'[{c}]\t' + '\t'.join(f'{a}-{b}' for a, b in PER))
    for n in GP: print(n + '\t' + '\t'.join(cell(B['exit'][n, c, a], A['exit'][n, c, a], '%.2f') for a, _ in PER))
print('\n## 4b 医者の 2 つの出の率を分けて（四半期 %・英は海外込み）：上＝この線の出（稼ぎの条件）・下＝職探しの出')
print('国\t道\t' + '\t'.join(f'{a}-{b}' for a, b in PER))
for n in GP:
    for nm, t in (('稼ぎの条件', 'exit'), ('職探し', 'job')): print(f'{n}\t{nm}\t' + '\t'.join(cell(B[t][n, '医者', a], A[t][n, '医者', a], '%.2f') for a, _ in PER))
print('\n## 4c 事前登録 [7] の〈外れたと読む形〉：1850〜89 年の仏・普・墺の医者の出が四半期 1.5% を越えたまま（腕の種の中央値が 2 つの期の両方で 1.5 超＝外れ）')
print('国\t期\t腕の種の中央値\t1.5 を越えた種の数\t種ごとの値')
for n in ['フランス', 'プロイセン', 'オーストリア']:
    f = []
    for a, b in PER:
        if a not in (1850, 1870): continue
        v = A['exit'][n, '医者', a]; f.append(med(v) > 1.5)
        print(f'{n}\t{a}-{b}\t{med(v):.2f}\t{sum(x > 1.5 for x in v)}/{len(v)}\t' + ' '.join('%.2f' % x for x in v))
    print(f'{n}\t判定\t' + ('値が無い' if not (A['exit'][n, '医者', 1850] and A['exit'][n, '医者', 1870]) else '外れ' if all(f) else '外れでない'))
print('\n## 5 届いた割合（1−足りない量÷注文の量・年）')
for g in sorted(SVC):
    print(f'[{g}]\t' + '\t'.join(map(str, YEARS)))
    for n in GP: print(n + '\t' + '\t'.join(cell(B['svc'][n, g, y], A['svc'][n, g, y], '%.2f') for y in YEARS))
print('\n## 6 往復（同じ本国の州と層で、前の四半期に入り次の四半期に中流の出で出た人数の上の端÷出の全部）')
for nm, R in (('基線', B), ('腕', A)):
    print(nm + '\t' + ('無' if not R['trip'] else '%.3f（種の中央）・入り %.4g・出 %.4g 千人' % (med([b / e for _, e, b in R['trip']]), med([i for i, _, _ in R['trip']]), med([e for _, e, _ in R['trip']]))))
print('\n## 7 工場労働者の稼ぎが 0 の本国の州×四半期（%）')
print('基線\t%.4f\n腕\t%.4f' % (med(B['p0']), med(A['p0'])))
print('\n## 8 教師の減りの先（1800〜1820 年）：教師・官僚の人数（千人・英は海外込み）と、届いた割合・税収（実＝月の税収÷物価の水準・比＝年の税収÷名目 GDP %）')
print('国\t値\t' + '\t'.join(map(str, EARLY)))
for n in ['ロシア', 'オーストリア', 'フランス', '日本', '清', 'プロイセン', 'イギリス']:
    for nm, f, k in (('教師', lambda R, y: R['num'][n, '教師', y], '%.4g'), ('教育の届いた割合', lambda R, y: R['svc'][n, '教育', y], '%.2f'), ('官僚', lambda R, y: R['num'][n, '官僚', y], '%.4g'),
                     ('行政の届いた割合', lambda R, y: R['svc'][n, '行政', y], '%.2f'), ('税収・実', lambda R, y: R['tax']['実', n, y], '%.4g'), ('税収・比', lambda R, y: R['tax']['比', n, y], '%.1f')):
        print(f'{n}\t{nm}\t' + '\t'.join(cell(f(B, y), f(A, y), k) for y in EARLY))
print('\n## 9 職人の片方向の抜け（腕だけ・職人の出の全部に対する %・基線には列が無い）')
print('範囲\tx＝0 の州×四半期から出た分\t前後 5 四半期の x の中央が 1 以上の州から出た分')
for nm in ('本国格の全ての州', '7 国の本国格の州'): print(nm + '\t' + '\t'.join(side(A['art'][nm, i], '%.1f') for i in (0, 1)))
