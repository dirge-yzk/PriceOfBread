# (2227) c344iv 国の思想の集計の線の読み手（世界の数だけ＝門ではない）。用法: python -I -X utf8 read_iv.py <生のフォルダ> <種の始め> <種の終わり>
# 1 政体の入れ替え：scalars_s の行を国ごとに並べ、隣り合う行で polityCode が違う回数を種で足す（年末どうしの差ではない）
# 2 国の思想の族の割合：ideology_s の年末の行（国ごとに 1 点・国の大きさで重みを付けない）を、同じ四半期の参政権の段で分ける
# 3 ファシズムの割合が初めて正になった年（ideology_s）　4 重みの和÷人口（前と後で意味が違う＝直に比べない・計器が替わった事の確かめだけ）　5 兵の重みと統一の名乗りの民族主義の割合
import sys, csv, statistics as st
from collections import defaultdict
raw, a, b = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
IDEO = ['Traditionalism', 'Reactionism', 'Liberalism', 'Republicanism', 'Nationalism', 'Socialism', 'Communism', 'Anarchism', 'Imperialism', 'Fascism', 'Royalism']
FAM = {2: 1, 3: 1, 5: 2, 6: 2, 7: 2}   # PoliticalQuantities.FamilyOf の写し（保守 0・自由 1・社会 2）
SUF = ['なし', '制限', '男子普通', '男女普通']
PER = lambda y: '1783-99' if y < 1800 else '1800-49' if y < 1850 else '1850-99' if y < 1900 else '1900-50'


def rows(name, s):
    with open(f'{raw}/{name}_s{s}.tsv', encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        ix = {k: i for i, k in enumerate(h)}
        for x in r:
            if x: yield ix, x


pol = []; polper = defaultdict(int); fas = {}; share = defaultdict(lambda: defaultdict(list)); cv = defaultdict(list); solw = {}; nat = {}
for s in range(a, b + 1):
    last = {}; suf = {}; n1 = 0
    for ix, x in rows('scalars', s):
        n, q, y, p = x[ix['nation']], int(x[ix['quarter']]), int(x[ix['year']]), x[ix['polityCode']]
        suf[n, q] = int(float(x[ix['suffrage']]))
        if n in last and last[n] != p: n1 += 1; polper[PER(y)] += 1
        last[n] = p
    pol.append(n1)
    first = {}; acc = defaultdict(list)
    for ix, x in rows('ideology', s):
        n, q, y = x[ix['nation']], int(x[ix['quarter']]), int(x[ix['year']])
        v = [float(x[ix['ideoNational' + k + 'Share']]) for k in IDEO]
        if v[9] > 0 and n not in first: first[n] = y
        if q % 4 != 3 or (n, q) not in suf or not sum(v) > 0.5: continue
        f = [0.0, 0.0, 0.0]
        for i, z in enumerate(v): f[FAM.get(i, 0)] += z
        acc[PER(y), suf[n, q]].append(f)
        cv[PER(y)].append(float(x[ix['nationalWeightSumIndex']]) / float(x[ix['popK']]))
    for k, fs in acc.items():
        for i in range(3): share[k][i].append((st.fmean(z[i] for z in fs), len(fs)))
    fas[s] = (min(first.values()) if first else None, len(first))
    w = [float(x[ix['soldierW']]) for ix, x in rows('coupgate', s)]; solw[s] = st.fmean(z for z in w if z == z)
    g = [float(x[ix['natAll']]) for ix, x in rows('formation2', s)]; nat[s] = (st.fmean(g), max(g)) if g else None
print(f'# raw={raw} 種 {a}..{b}')
print(f'1 政体の入れ替え 計 {sum(pol)}・種ごと {pol}・期ごと {dict(polper)}')
print('2 国の思想の族の割合（％・年末の国の平均を種ごとに取り、その平均〔種の間の標準偏差〕）')
print('  期\t参政権\t国×年\t保守\t自由\t社会')
for (p, q) in sorted(share):
    c = share[p, q]
    print(f'  {p}\t{SUF[q]}\t{sum(n for _, n in c[0])}\t' + '\t'.join(f'{100 * st.fmean(z for z, _ in c[i]):.2f}〔{100 * (st.stdev([z for z, _ in c[i]]) if len(c[i]) > 1 else 0):.2f}〕' for i in range(3)))
print('3 ファシズムの割合が初めて正になった年（種:年・国の数）', ' '.join(f'{s}:{y}・{n}' for s, (y, n) in fas.items()))
print('4 国民の重みの和÷人口（年末・国の平均）', ' '.join(f'{p}={st.fmean(v):.4f}' for p, v in sorted(cv.items())))
print('5 兵の重みの平均 coupgate_s.soldierW', ' '.join(f'{s}:{v:.4g}' for s, v in solw.items()))
print('  統一の規則の行の natAll 平均・最大', ' '.join(f'{s}:{v[0]:.3f}/{v[1]:.3f}' if v else f'{s}:-' for s, v in nat.items()))
