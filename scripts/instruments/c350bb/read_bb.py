"""(2258) c350bb 家計の買いの分母（石鹸の充足・授業の買い）の読む台本。事前登録 measurements/m2258_20261225_prereg_bb.txt の [6][7]。
使い方：python -I -X utf8 read_bb.py <基線の生> <種,種,…> [<新しい生> <種,種,…>] [--jobs 4]
基線だけなら水準を出す。2 組を渡すと、止める線 2 本と世界の数の行を判じる（種どうしは対にしない＝組の平均の比と差）。
数え方は D:/PoB_work/bugs3fix/buybase/read.py と同じ（木の中へ移し、判じる所・就学の充足・アメリカの州の数・実質の産出を足した）。値は組の平均（最小〜最大）。"""
import csv, sys, collections
from concurrent.futures import ProcessPoolExecutor
csv.field_size_limit(10**9)
EYE = {'イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', 'オスマン', '日本', 'アメリカ'}
UP = ('貴族', '資本家', '商人'); MASS = ('農民', '工場労働者', '職人', '使用人')
G = ['世界', '清', '8国', 'ほか']
def f(x): return float(x) if x not in ('', 'nan') else 0.0
def rd(b, t, s):
    with open(f'{b}/{t}_s{s}.tsv', encoding='utf-8-sig') as h: yield from csv.DictReader(h, delimiter='\t')
def grp(n): return ('世界', '清' if n == '清' else '8国' if n in EYE else 'ほか')
def cls(c): return '上の3層' if c in UP else '下の4層' if c in MASS else 'ほかの層'
def one(a):
    base, s = a; o = {}
    P = collections.defaultdict(lambda: [0, 0.0, 0.0]); D = collections.defaultdict(lambda: [0.0, 0.0]); Y = collections.defaultdict(float)
    L = collections.defaultdict(lambda: [0.0, 0.0]); T = collections.defaultdict(float); F = collections.defaultdict(lambda: [0.0, 0.0]); last = 1783
    for r in rd(base, 'pop', s):
        y = int(r['year']); last = max(last, y)
        if r['scope'] == 'C':
            q = P[(y, r['nation'], r['className'])]; q[0] += 1; q[1] += f(r['popK']); q[2] += f(r['popK']) * f(r['share0to14'])
            n = f(r['popK']) * f(r['share0to14'])
            for g in grp(r['nation']):
                k = F[(g, cls(r['className']), 1783 + (y - 1783) // 10 * 10)]; k[0] += n; k[1] += n * f(r['nEduFillShare'])
                if r['className'] == '教師' and int(r['quarter']) % 4 == 3: T[(g, y)] += f(r['popK'])
        else:
            for g in grp(r['nation']):
                k = D[(g, y // 10 * 10)]; k[0] += f(r['deathsNormalK']); k[1] += f(r['popMeanK']) * f(r['monthsCount']) / 12
                if int(r['quarter']) % 4 == 3:
                    Y[(g, y)] += f(r['popK'])
                    if r['nEduLitShare'] not in ('', 'nan'): L[(g, y)][0] += f(r['popK']) * f(r['nEduLitShare']); L[(g, y)][1] += f(r['popK'])
    S = collections.defaultdict(lambda: [0.0, 0.0]); E = collections.defaultdict(lambda: [0, 0, 0.0, 0.0, 0.0])
    for r in rd(base, 'spend', s):
        if r['kind'] != 'good' or r['slotName'] not in ('石鹸', '教育') or f(r['monthsCount']) <= 0: continue
        y0 = 1783 + int(r['firstQuarter']) // 4; lq = int(r['lastQuarter']); y1 = min(last, 1783 + lq // 4) if lq >= 0 else last
        ys = [P[(y, r['nation'], r['className'])] for y in range(y0, y1 + 1) if (y, r['nation'], r['className']) in P]
        if not ys: continue
        pk = sum(a[1] / a[0] for a in ys) / len(ys); c14 = sum(a[2] / a[0] for a in ys) / len(ys); q = f(r['qtyPerMonth'])
        for g in grp(r['nation']):
            if r['slotName'] == '石鹸': a = S[(g, y0)]; a[0] += min(q, 0.08 * pk); a[1] += 0.08 * pk
            elif pk > 0.5 and c14 > 0:
                need = 0.06 * c14 / 0.3598; a = E[(g, cls(r['className']), y0)]; a[0] += 1; a[1] += q > 1.05 * need; a[2] += q; a[3] += need
                a = E[(g, '全層', y0)]; a[4] += max(0, q - need); a[2] += q; a[3] += need
    for (g, y), a in S.items():
        if a[1]: o[('石鹸 届いた量÷必要', g, y)] = a[0] / a[1]
    for (g, k, y), a in E.items():
        if a[3]: o[('教育 買い÷必要 ' + k, g, y)] = a[2] / a[3]
        if k == '全層' and a[2]: o[('教育 必要を超えた分÷買い', g, y)] = a[4] / a[2]
        if k == '上の3層' and a[0]: o[('教育 必要の1.05倍を超える上の層の割合', g, y)] = a[1] / a[0]
    for (g, k, y), a in F.items():
        if a[0]: o[('就学の充足 ' + k, g, y)] = a[1] / a[0]
    ep = collections.defaultdict(lambda: [0, 0.0, 0.0])
    for g in G: ep[(g, '計')]
    for r in rd(base, 'epi', s):
        u = f(r['regionPopKBefore']) * f(r['regionUrbanShare'])
        for g in grp(r['nation']):
            for k in ((g, (int(r['year']) - 1783) // 20 * 20 + 1783), (g, '計')):
                a = ep[k]; a[0] += 1; a[1] += f(r['deadK']); a[2] += f(r['deadK']) / u / 0.06 if u > 0 else 0
    for (g, y), a in ep.items():
        o[('疫病の死 百万人', g, y)] = a[1] / 1000; o[('疫病の件数', g, y)] = a[0]
        if a[0]: o[('疫病 1回の致死の比', g, y)] = a[2] / a[0]
    for (g, y), a in D.items():
        if a[1]: o[('平常の死 千人あたり', g, y)] = 1000 * a[0] / a[1]
    for (g, y), v in Y.items():
        if y in (1800, 1810, 1820, 1822, 1850, 1900, 1949):
            o[('人口 百万人', g, y)] = v / 1000; o[('教師 千人', g, y)] = T[(g, y)]; o[('識字（出生の重み）', g, y)] = L[(g, y)][0] / L[(g, y)][1] if L[(g, y)][1] else 0
    # 追記 2（腕の前）：実質の産出（1 年あたり・国の和）。年末の四半期の値と、3 つの期間の四半期の平均。記録だけ＝判じない
    O = collections.defaultdict(float); Q = collections.defaultdict(set)
    for r in rd(base, 'nation', s):
        y = int(r['year']); v = f(r['realGdpPerYear']); p = '1783-1849' if y < 1850 else '1850-1913' if y < 1914 else '1914-1950'; Q[p].add(r['quarter'])
        for g in grp(r['nation']):
            O[(g, p)] += v
            if y in (1822, 1850, 1900, 1949) and int(r['quarter']) % 4 == 3: O[(g, str(y))] += v
    for (g, k), v in O.items(): o[('実質の産出 百万/年', g, k)] = v / 1e6 / (len(Q[k]) if k in Q else 1)
    n = collections.Counter()
    for r in rd(base, 'region', s):
        if int(r['quarter']) % 4 == 3 and int(r['year']) in (1822, 1850, 1900, 1949) and r['nation'] == 'アメリカ': n[int(r['year'])] += 1
    for y in (1822, 1850, 1900, 1949): o[('州の数 アメリカ', '8国', y)] = n[y]
    return s, o
def arm(b, seeds, jobs):
    R = collections.defaultdict(list)
    with ProcessPoolExecutor(jobs) as ex:
        for s, o in ex.map(one, [(b, s) for s in seeds.split(',')]):
            for k, v in o.items(): R[k].append(v)
    return R
m = lambda v: sum(v) / len(v)
sh = lambda v: '%.4g(%.4g〜%.4g)' % (m(v), min(v), max(v)) if v else '無し'
def main():
    a = sys.argv[1:]; jobs = 4
    if '--jobs' in a: i = a.index('--jobs'); jobs = int(a[i + 1]); del a[i:i + 2]
    B = arm(a[0], a[1], jobs); N = arm(a[2], a[3], jobs) if len(a) > 2 else None
    print('基線', a[0], '種', a[1], ('／新しい', a[2], '種', a[3]) if N else '')
    for k in sorted(set(B) | set(N or {}), key=lambda k: (k[0], G.index(k[1]), str(k[2]))):
        b = B.get(k, [])
        if not N: print('｜'.join(map(str, k)), sh(b)); continue
        n = N.get(k, []); x = m(n) / m(b) if b and n and m(b) else float('nan')
        print('｜'.join(map(str, k)), sh(b), '→', sh(n), '比 %.3f 差 %+.4g' % (x, m(n) - m(b) if b and n else float('nan')))
    if not N: return
    R = lambda *k: m(N[k]) / m(B[k]); V = lambda *k: m(N[k])
    print('\n== 止める線')
    w = [(R('平常の死 千人あたり', g, y), g, y) for g in G[:3] for y in range(1780, 1951, 10) if B.get(('平常の死 千人あたり', g, y)) and N.get(('平常の死 千人あたり', g, y))]
    x = max(w); print('止1 平常の死（10 年ごと・%d 組）の最大の比 %.3f（%s・%s 年代）' % (len(w), *x), '★破れ' if x[0] > 1.2 else '触れない')
    e = R('疫病の死 百万人', '世界', '計'); print('止2 疫病の死の合計・世界 比 %.3f' % e, '★破れ' if e > 1.40 else '触れない')
    print('\n== 世界の数（外れは記録の先頭）')
    def row(n, v, lo, hi, fmt='%.3f'): print(n, fmt % v, '予言 %g〜%g' % (lo, hi), '内' if lo <= v <= hi else '★外')
    row('W1 疫病の死の合計・世界・比', e, 1.15, 1.40)
    for y in range(1823, 1944, 20): row(f'W2 疫病 1回の致死の比・世界・{y} 年から・差', V('疫病 1回の致死の比', '世界', y) - m(B[('疫病 1回の致死の比', '世界', y)]), 0.08, 0.16)
    for y in (1823, 1830, 1840, 1850): row(f'W3 必要の 1.05 倍を超える上の層・世界・{y} 年から', V('教育 必要の1.05倍を超える上の層の割合', '世界', y), 0, 0.01)
    for y in (1822, 1850): row(f'W4 教師の数・世界・{y} 年・比', R('教師 千人', '世界', y), 0.90, 1.02)
    row('W4 教師の数・残り 8 国・1822 年・比', R('教師 千人', '8国', 1822), 0.80, 0.98)
    row('W5 識字・世界・1850 年', V('識字（出生の重み）', '世界', 1850), 0.44, 0.49)
    for y in (1850, 1900):
        for g, lo, hi in (('世界', 0.95, 1.00), ('清', 0.90, 1.05), ('8国', 0.93, 1.02)): row(f'W6 人口・{g}・{y} 年・比', R('人口 百万人', g, y), lo, hi)
    for g, hi in (('世界', 1.09), ('清', 1.12), ('8国', 1.12)):
        for y in (1800, 1810, 1820, 1830, 1840): row(f'W7 平常の死・{g}・{y} 年代・比', R('平常の死 千人あたり', g, y), 1.00, hi)
    for g, hi in (('世界', 1.06), ('清', 1.07), ('8国', 1.07)):
        for y in range(1850, 1950, 10): row(f'W7 平常の死・{g}・{y} 年代・比', R('平常の死 千人あたり', g, y), 0.97, hi)
    for g in G[:3]:
        for k in ('1822', '1850', '1900', '1949', '1783-1849', '1850-1913', '1914-1950'): print(f'記録 実質の産出・{g}・{k}・比 %.3f' % R('実質の産出 百万/年', g, k))
        for y in (1822, 1850, 1900, 1949): print(f'記録 教師の数・{g}・{y} 年・比 %.3f' % R('教師 千人', g, y))
    for y in (1822, 1850, 1900, 1949): print(f'記録 アメリカの州の数・{y} 年', sh(B[('州の数 アメリカ', '8国', y)]), '→', sh(N[('州の数 アメリカ', '8国', y)]))
if __name__ == '__main__': main()
