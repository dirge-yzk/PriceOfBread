import sys, csv, collections
base, out = sys.argv[1], sys.argv[2]
ROWS = ['ルブラン法','甜菜糖','缶詰','ガス灯','機関車','蒸気機関','転炉鋼','電動機']
YRS = [1785] + list(range(1793, 1950, 10))
def rd(p):
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); next(r); return list(r)
cell = collections.defaultdict(dict); stg = {}
for s in (1,2,3):
    E = rd(f'{base}/engineer_s{s}.tsv'); C = rd(f'{base}/clock_s{s}.tsv'); D = rd(f'{base}/disc_s{s}.tsv')
    st = {(int(c[1]), c[3]): float(c[18]) for c in C if c[0]=='T' and c[18] not in ('nan','')}
    best = {}
    for e in E:
        if e[0]!='T' or e[4] not in ROWS or int(e[2]) not in YRS or e[8]=='1' or e[7]=='nan' or e[4] in ('蒸気機関','機関車'): continue
        k = (e[4], int(e[2])); te, ne = float(e[7]), float(e[9])
        if k not in best or te+ne > best[k][1]+best[k][2]: best[k] = (e[3], te, ne, 0.0)
        stg[k] = st.get((int(e[1])+1, e[4]), float('nan'))
    for d in D:
        if d[0]!='T' or d[4] not in ('蒸気機関','機関車') or int(d[2]) not in YRS: continue
        k = (d[4], int(d[2])); te, ne, tr = float(d[5]), float(d[6]), float(d[7])
        if k not in best or te+ne+tr > sum(best[k][1:]): best[k] = (d[3], te, ne, tr)
        stg[k] = 1.0 if d[4]=='蒸気機関' else st.get(((int(d[1])+7)//8)*8, {}) if False else (1.0 if d[4]=='蒸気機関' else st.get((((int(d[1])+7)//8)*8, d[4]), float('nan')))
    for k, v in best.items(): cell[k][s] = v
L = ['', '## 付録：年ごとの 3 つの項（種 1〜3・未発見の国のうち点の和が最大の国）', '',
     '技術の項／必要の項／伝わりの項。蒸気機関と機関車は `disc_s`（四半期ごと・伝わりあり）の各年の最大、他は `engineer_s`（2 年ごと・伝わりの項は表に無いので 0 と書いた）。どの国も開いていない年の行は伝わりが 0（式から）。缶詰の種 2・6・7 はオマーンが開いた後、転炉鋼は 1856 年から開いた国が表から外れるので、伝わりを含まない。段は `clock_s` の stageNew。', '']
for row in ROWS:
    L += [f'### {row}', '', '| 年 | 段 | 種 1 | 種 2 | 種 3 |', '|---|---|---|---|---|']
    for y in YRS:
        k = (row, y)
        if not cell[k]: continue
        f = lambda v: f'{v[0]} {v[1]:.0f}／{v[2]:.0f}／{v[3]:.0f}＝{v[1]+v[2]+v[3]:.0f}'
        L.append(f'| {y} | {stg.get(k, float("nan")):.2f} | ' + ' | '.join(f(cell[k][s]) if s in cell[k] else '開いた後' for s in (1,2,3)) + ' |')
    L.append('')
open(out, 'a', encoding='utf-8').write('\n'.join(L))
