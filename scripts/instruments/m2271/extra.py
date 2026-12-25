# (2271) 波352 の補いの読み（門でない・採否に使わない）：
#   ①鉄道の線：つながる州の前半−後半を〈自州から買えた分だけ〉で読む（反証役の数え：基線 M +0.117・S11 +0.123）
#   ②法の声の線：線 4（議会のある国の税が 4 四半期続けて上下し 1 回でも 0.01 超）の件ごとの国・年・動きの大きさ
#   python -I -X utf8 extra.py <生> <最初の種> <本数>
import csv, sys, os, collections
from statistics import mean, stdev
from concurrent.futures import ProcessPoolExecutor
F = lambda x: float(x) if x not in ('', 'nan') else 0.0
def rail(d, s):
    o = {}
    with open(f'{d}/trrail_s{s}.tsv', encoding='utf-8-sig') as fh:
        rd = csv.reader(fh, delimiter='\t'); h = next(rd); ix = [h.index(n) for n in ('procureWantUnitsPerYear', 'procureGotUnitsPerYear' if 'procureGotUnitsPerYear' in h else 'procureGotRailUnitsPerYear', 'procureGotRailUnitsPerYear', 'procureGotLocoUnitsPerYear', 'natGotPhiLow', 'natGotPhiMid', 'natGotPhiHigh')]
        for r in rd:
            if len(r) >= len(h): v = [F(r[i]) for i in ix]; o.setdefault((r[0], r[1]), []).append((r[2], v[0], v[1], v[2] + v[3], sum(v[4:])))
    link = {(n, x[0]) for (_, n), v in o.items() for x in v if x[4] > 0}
    R = {}
    for grp in ('全国', '清', '清のほか'):
        own, al = [], []
        for (_, n), v in o.items():
            if (grp == '清' and n != '清') or (grp == '清のほか' and n == '清'): continue
            b = [x for x in v if x[1] > 1e-6 and (n, x[0]) in link]; k = len(b) // 2
            if k and sum(x[3] for x in b) > 0:
                w1, w2 = sum(x[1] for x in b[:k]), sum(x[1] for x in b[k:])
                al.append(sum(x[3] for x in b[:k]) / w1 - sum(x[3] for x in b[k:]) / w2)
                own.append(sum(x[3] - x[4] for x in b[:k]) / w1 - sum(x[3] - x[4] for x in b[k:]) / w2)
        R[grp] = (mean(al) if al else float('nan'), mean(own) if own else float('nan'))
    return R
def tax(d, s):
    by = collections.defaultdict(list); out = []
    with open(f'{d}/nation_s{s}.tsv', encoding='utf-8-sig', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'): by[r['nationUid']].append((int(r['quarter']), r['polityCode'] in ('3', '4'), F(r['pollTaxEndShare']), F(r['landTaxEndShare']), r.get('nation') or r.get('name')))
    for v in by.values():
        v.sort()
        for k, nm in ((2, '人頭税'), (3, '地税')):
            run = 0
            for i in range(2, len(v)):
                if v[i][0] - v[i - 2][0] != 2: run = 0; continue
                run = run + 1 if (v[i][k] - v[i - 1][k]) * (v[i - 1][k] - v[i - 2][k]) < 0 else 0
                if run == 4 and v[i][1]:
                    m = max(abs(v[j][k] - v[j - 1][k]) for j in range(i - 4, i + 1))
                    if m > .01: out.append((s, v[i][4], 1783 + v[i][0] // 4, nm, round(m, 4)))
    return out
def one(a): return a[1], rail(*a), tax(*a)
if __name__ == '__main__':
    d, s0, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    with ProcessPoolExecutor(5) as ex: L = list(ex.map(one, [(d, s) for s in range(s0, s0 + n)]))
    for g in ('全国', '清', '清のほか'):
        for i, nm in ((0, '全部'), (1, '自州から買えた分だけ')):
            v = [r[g][i] for _, r, _ in L]; print(f'{g}\t{nm}\t{mean(v):+.4f}\t{stdev(v):.4f}\t' + ' '.join(f'{x:+.3f}' for x in v))
    T = [t for _, _, x in L for t in x]; print(f'線 4 の件 {len(T)}'); [print('  種%d %s %d %s 最大の動き %s' % t) for t in T]
