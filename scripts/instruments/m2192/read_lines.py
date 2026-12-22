"""(2192) 記録の先頭の補い（腕の前に書いた・門ではない）。反証役の中への答え：
 dr＝総人口の行・人口千人あたり・商人（助走の直後・年表・出の量・×0.9 未満の国の数）・宗教教育で始まる国の教師。
 dm＝線路／機関車／船／石炭／鉄の需要と値段（nationgood_s の断面）・線路の総延長・船の容量と充足（trnation_s）。
使い方：python -I -X utf8 read_lines.py <基線の生> <腕の生> <種の起点> <本数> > 出力
種ごとの値の中央値どうしを並べる（同じ番号の種を対にしない）。[ ] は種の最小〜最大。＊＝順位の和の検定で両側 5% の外（20 に 1 つは偶然でも付く）。"""
import functools, os, statistics as st, sys
from collections import defaultdict as dd
BD, AD, SB, N = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
GP = ['フランス', 'イギリス', 'プロイセン', 'オーストリア', 'ロシア', '日本', '清']
CL = ['教師', '官僚', '技師', '医者', '職人', '商人', '工場労働者']
Y1 = [1789, 1800, 1805, 1810, 1820, 1830, 1850, 1870, 1890, 1900, 1913, 1930, 1949]
Y2 = [1790, 1800, 1810, 1830, 1850, 1870, 1880, 1890, 1900, 1910, 1913, 1930, 1950]
GD = ['線路', '機関車', '帆船', '汽船', '石炭', '鉄']
def fl(x):
    try: return float(x)
    except ValueError: return float('nan')
def rows(d, t, s):
    with open(os.path.join(d, f'{t}{s}.tsv'), encoding='utf-8') as f:
        h = {c: i for i, c in enumerate(f.readline().rstrip('\n').split('\t'))}
        for l in f: yield h, l.rstrip('\n').split('\t')
def load(d):
    R = dd(list); warm = {}
    for s in range(SB, SB + N):
        last = {}; w = dd(float); tot = dd(float); seen = {}
        for h, r in rows(d, 'class_s', s):
            t, n, y, c, k = r[0], r[h['nation']], int(r[h['year']]), r[h['className']], fl(r[h['sizeK']])
            if t == 'open': continue
            if t == 'warm': w[n, c] += k; w['（世界）', c] += k; w[n, '計'] += k; w['（世界）', '計'] += k; continue
            if y not in Y1: continue
            if seen.get((n, y)) != t:        # 年の最後の四半期だけを残す
                seen[n, y] = t
                for c2 in CL + ['計']: last.pop((n, c2, y), None)
            last[n, c, y] = last.get((n, c, y), 0.0) + k
            last[n, '計', y] = last.get((n, '計', y), 0.0) + k
        wd = dd(float)
        for (n, c, y), v in last.items():
            if c in CL or c == '計':
                wd[c, y] += v
                if n in GP: R['num', n, c, y].append(v)
        for (c, y), v in wd.items(): R['num', '（世界）', c, y].append(v)
        for n in ['（世界）'] + GP:
            for c in CL + ['計']: R['warm', n, c].append(w[n, c])
        for (n, c), v in w.items():
            if c in ('商人', '教師') and v > 1: warm.setdefault((c, n), []).append(v)
        out = dd(float)
        for h, r in rows(d, 'clsflow_s', s):
            if r[h['className']] == '商人':
                out['助走' if r[h['phase']] == '1' else (int(r[h['year']]) // 25) * 25] += fl(r[h['midFallOutK']])
        for k in ['助走'] + list(range(1775, 1951, 25)): R['mout', k].append(out[k])
        g = dd(float); pr = {}
        for h, r in rows(d, 'nationgood_s', s):
            n, y, gd = r[h['nation']], r[h['year']], r[h['good']]
            if gd in GD:
                q = fl(r[h['demandQty']]); g['（世界）', gd, y] += q; g['売買', gd, y] += fl(r[h['producedQty']])
                if n == 'イギリス': g[n, gd, y] += q; R['px', gd, y].append(fl(r[h['priceMeanGold']]))
        for (n, gd, y), v in g.items(): R['dem', n, gd, y].append(v)
        cap, need, trk = dd(float), dd(float), dd(float); uk = {}
        for h, r in rows(d, 'trnation_s', s):
            y, c, f = r[h['year']], fl(r[h['shipCapacityEnd']]), fl(r[h['shipFillShare']])
            if c == c: cap[y] += c
            if r[h['nation']] == 'イギリス': uk[y] = (c, f)
        for h, r in rows(d, 'trrail_s', s):
            v = fl(r[h['railTrackEnd']])
            if v == v: trk[r[h['year']]] += v
        for y in cap: R['cap', y].append(cap[y])
        for y in trk: R['trk', y].append(trk[y])
        for y, (c, f) in uk.items(): R['ukcap', y].append(c); R['ukfill', y].append(f)
    return R, warm
def med(v):
    v = [x for x in v if x == x]; return st.median(v) if v else float('nan')
@functools.lru_cache(None)
def ways(n, m, u):
    if u < 0: return 0
    if n == 0 or m == 0: return int(u == 0)
    return ways(n - 1, m, u - m) + ways(n, m - 1, u)
def outside(b, a):
    n, m = len(b), len(a)
    if min(n, m) < 4: return False
    u = sum((x > y) + 0.5 * (x == y) for x in b for y in a); u = min(u, n * m - u)
    return 2 * sum(ways(n, m, i) for i in range(int(-(-u // 1)) + 1)) / sum(ways(n, m, i) for i in range(n * m + 1)) <= 0.05
def cell(b, a, k='%.4g'):
    b, a = [x for x in b if x == x], [x for x in a if x == x]
    if not a or not b: return '無'
    mb, ma = med(b), med(a); q = ma / mb if mb else float('nan')
    return f'{k % mb}[{k % min(b)}〜{k % max(b)}]→{k % ma}[{k % min(a)}〜{k % max(a)}] ×{q:.2f}' + ('＊' if outside(b, a) else '')
(B, WB), (A, WA) = load(BD), load(AD)
print(f'# (2192) 記録の先頭の補い　基線 {BD}／腕 {AD}　種 {SB}〜{SB + N - 1}')
print('\n## dr-1 助走の直後の人数（千人）\n国\t' + '\t'.join(CL + ['計']))
for n in ['（世界）'] + GP: print(n + '\t' + '\t'.join(cell(B['warm', n, c], A['warm', n, c]) for c in CL + ['計']))
for c, th in (('商人', 0.9), ('教師', 0.56)):
    q = {n: med(WA.get((c, n), [0.0])) / med(v) for (k, n), v in WB.items() if k == c}
    low = sorted((v, n) for n, v in q.items() if v < th)
    print(f'助走の直後の{c}が基線の ×{th} 未満の国：{len(low)}/{len(q)}　' + '・'.join(f'{n} {v:.2f}' for v, n in low[:70]))
print('\n## dr-2 商人の中流の出（世界・千人・期の和）')
for k in ['助走'] + list(range(1775, 1951, 25)): print(f'{k}\t' + cell(B['mout', k], A['mout', k]))
print('\n## dr-3 人口千人あたりの人数（計は総人口・千人）')
for c in ['計'] + CL:
    print(f'[{c}]\t' + '\t'.join(map(str, Y1)))
    for n in ['（世界）'] + GP:
        def rt(R, y):
            v, t = R['num', n, c, y], R['num', n, '計', y]
            return v if c == '計' else [1000 * x / z for x, z in zip(v, t) if z > 0]
        print(n + '\t' + '\t'.join(cell(rt(B, y), rt(A, y)) for y in Y1))
print('\n## dm-1 需要（nationgood_s demandQty・年末の 1 か月の断面）')
for gd in GD:
    for n in ('（世界）', 'イギリス'):
        print(f'{gd}\t{n}\t' + '\t'.join(f'{y}: ' + cell(B['dem', n, gd, str(y)], A['dem', n, gd, str(y)]) for y in Y2))
print('\n## dm-2 作った量（世界）')
for gd in GD: print(f'{gd}\t' + '\t'.join(f'{y}: ' + cell(B['dem', '売買', gd, str(y)], A['dem', '売買', gd, str(y)]) for y in Y2))
print('\n## dm-3 値段（英・priceMeanGold）')
for gd in GD: print(f'{gd}\t' + '\t'.join(f'{y}: ' + cell(B['px', gd, str(y)], A['px', gd, str(y)]) for y in Y2))
print('\n## dm-4 線路の総延長（世界・railTrackEnd の和）・船の容量（世界・英）・英の船の充足')
for nm, k in (('線路の総延長', 'trk'), ('船の容量・世界', 'cap'), ('船の容量・英', 'ukcap'), ('船の充足・英', 'ukfill')):
    print(f'{nm}\t' + '\t'.join(f'{y}: ' + cell(B[k, str(y)], A[k, str(y)]) for y in [1784, 1790, 1800, 1820, 1840, 1850, 1860, 1870, 1880, 1890, 1900, 1913, 1930, 1949]))
