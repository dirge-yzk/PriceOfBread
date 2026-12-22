"""(2189) c336dr 記録の先頭（止める線ではない・事前登録 [8]）。
使い方：python -I -X utf8 head_read.py <基線の生> <基線の種 例 1-10> <腕の生> <腕の種> > 出力
同じ番号の種を対にしない＝〈種の中央値〉どうしを並べ、比は中央値の比。幅は種の最小〜最大。
英の本国：腕は merch_s の末尾の列（植民地格を除く州の和・社会移動の頭の人数）、基線は class_s−cpop_s（四半期末・海外の州）。cpop_s か列が無い側は〈無〉。"""
import os, statistics as st, sys
from collections import defaultdict as dd
BD, BS, AD, AS = sys.argv[1:5]
def seeds(s): a, _, b = s.partition('-'); return range(int(a), int(b or a) + 1)
GP = ['フランス', 'イギリス', 'プロイセン', 'オーストリア', 'ロシア', '日本', '清']
MID = ['技師', '教師', '官僚', '医者', '職人']; COL = dict(zip(MID, ['eng', 'tea', 'bur', 'doc', 'art']))
YEARS = [1789, 1800, 1805, 1810, 1815, 1820, 1830, 1850, 1870, 1890, 1900, 1905, 1913, 1930, 1949]
PER = [(1790, 1809), (1810, 1829), (1830, 1849), (1850, 1869), (1870, 1889), (1890, 1899), (1900, 1913), (1914, 1929), (1930, 1950)]
SVC = {'教育', '行政', '医療'}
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
    R = dict(warm=dd(list), num=dd(list), home=dd(list), exit=dd(list), svc=dd(list), trip=[], adm=dd(list), p0=[])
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
        lastq = {}; prev = {}; tin = tex = tback = 0.0; p0 = n0 = 0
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
                for c in MID:
                    k = (n, r[h['region']], c); i, e = fl(r[h[COL[c] + 'InK']]), fl(r[h[COL[c] + 'ExitK']])
                    if i != i: continue
                    pq = prev.get(k)
                    if pq and pq[0] == q - 1: tback += min(pq[1], e)
                    tin += i; tex += e; prev[k] = (q, i)
        for k, v in hm.items(): R['home']['列', k[0], k[1]].append(v)
        if tex > 0: R['trip'].append((tin, tex, tback))
        if n0: R['p0'].append(100.0 * p0 / n0)
        o, z = dd(float), dd(float)
        for h, r in rows(d, 'clsflow_s', s):
            n, c, y = r[h['nation']], r[h['className']], int(r[h['year']])
            if n not in GP or c not in MID or r[h['phase']] == '1': continue
            for a, b in PER:
                if a <= y <= b:
                    x = fl(r[h['midFallOutK']])
                    if 'artisanDeclineOutK' in h: x += fl(r[h['artisanDeclineOutK']])
                    o[n, c, a] += x; z[n, c, a] += fl(r[h['sizeK']])
        for k in z:
            if z[k] > 0: R['exit'][k].append(100 * o[k] / z[k])
        for h, r in rows(d, 'pband_s', s):
            n, y, g = r[h['nation']], int(r[h['year']]), r[h['good']]
            if n in GP and y in YEARS and g in SVC:
                dm = fl(r[h['demandQtyYear']])
                if dm > 0: R['svc'][n, g, y].append(1 - fl(r[h['shortageQtyYear']]) / dm)
    return R
B, A = load(BD, seeds(BS)), load(AD, seeds(AS))
def med(v): return st.median(v) if v else float('nan')
def cell(b, a, k='%.4g'):
    if not a or not b: return ('%s→%s' % (k % med(b) if b else '無', k % med(a) if a else '無'))
    mb, ma = med(b), med(a); q = ma / mb if mb else float('nan')
    return f'{k % mb}→{k % ma} ×{q:.2f}'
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
print('\n## 5 届いた割合（1−足りない量÷注文の量・年）')
for g in sorted(SVC):
    print(f'[{g}]\t' + '\t'.join(map(str, YEARS)))
    for n in GP: print(n + '\t' + '\t'.join(cell(B['svc'][n, g, y], A['svc'][n, g, y], '%.2f') for y in YEARS))
print('\n## 6 往復（同じ本国の州と層で、前の四半期に入り次の四半期に中流の出で出た人数の上の端÷出の全部）')
for nm, R in (('基線', B), ('腕', A)):
    print(nm + '\t' + ('無' if not R['trip'] else '%.3f（種の中央）・入り %.4g・出 %.4g 千人' % (med([b / e for _, e, b in R['trip']]), med([i for i, _, _ in R['trip']]), med([e for _, e, _ in R['trip']]))))
print('\n## 7 工場労働者の稼ぎが 0 の本国の州×四半期（%）')
print('基線\t%.4f\n腕\t%.4f' % (med(B['p0']), med(A['p0'])))
