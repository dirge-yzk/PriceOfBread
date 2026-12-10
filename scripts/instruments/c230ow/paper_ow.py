# (1776) ow の紙の台本（読むだけ・variants2.py の写しを h と種と窓を引数で受ける形にした）。
# 技術の項の自国の項だけを差し替える：段（clock_s の stageNew）・必要の項（engineer_s の needTerm）は生のまま凍らせ、伝わりは 0。
#   ＝開く年は上の限・国の数は下の限（開いた国が他国の点を上げる道と、開いた後に経済が変わる道を含まない）。
# 案：今（技術÷(70×段) で戻した生の自国の項）・自国1（上の限）・A1（s÷(s＋1/N)）・A2（s÷(s＋h)・h は引数）・B（旧の絶対量 a÷(a＋12.5677)）。
#   s＝自国の親の産業の技師 a÷同じ標本の世界の和 Σa（engineer_s の T 行の全ての国＝発見済みの国を含む）。
# 使い方：python -I -X utf8 paper_ow.py <生のフォルダ> <種の起点> <種の数> [h のコンマ区切り＝既定 0.005]
# 門の候補（記録）：5 行（ルブラン法・甜菜糖・ガス灯・機関車・転炉鋼）の最初の国が窓の内の種の数。
import sys, csv, collections, statistics
base = sys.argv[1]; s0 = int(sys.argv[2]); ns = int(sys.argv[3])
HS = [float(x) for x in sys.argv[4].split(',')] if len(sys.argv) > 4 else [0.005]
seeds = list(range(s0, s0 + ns))
TARGET = ['ルブラン法', '甜菜糖', 'ガス灯', '機関車', '転炉鋼']
OUTSIDE = ['缶詰', '電動機']
ROWS = TARGET + OUTSIDE
WIN = {'ルブラン法': (1770, 1819), '甜菜糖': (1790, 1839), 'ガス灯': (1790, 1839), '機関車': (1810, 1859), '転炉鋼': (1830, 1889),
       '缶詰': (1790, 1830), '電動機': (1860, 1950)}
def rd(p):
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); next(r); return list(r)
V = ['今', '自国1', 'A1'] + [f'A2h{h:g}' for h in HS] + ['B']
res = {v: collections.defaultdict(list) for v in V}
shares = collections.defaultdict(list)
for s in seeds:
    E = rd(f'{base}/engineer_s{s}.tsv'); C = rd(f'{base}/clock_s{s}.tsv')
    st = {(int(c[1]), c[3]): float(c[18]) for c in C if c[0] == 'T' and c[18] not in ('nan', '')}
    samp = collections.defaultdict(list); W = collections.defaultdict(float); N = collections.Counter()
    for e in E:
        if e[0] != 'T' or e[4] not in ROWS: continue
        q = int(e[1]); a = max(float(e[6]), 0); W[(e[4], q)] += a; N[(e[4], q)] += 1
        if e[8] == '1' or e[7] == 'nan': continue
        samp[(e[4], q)].append((e[3], a, float(e[9]), int(e[2]), float(e[7])))
    for row in ROWS:
        first = {v: None for v in V}; got = {v: set() for v in V}
        for q in sorted(q for (r, q) in samp if r == row):
            sg = st.get((q + 1, row), float('nan'))
            if not (sg == sg): continue
            for (n, a, ne, yr, te) in samp[(row, q)]:
                sh = a / W[(row, q)] if W[(row, q)] > 0 else 0
                if row in TARGET and sg > 0: shares[row].append(sh)
                own = {'今': te / (70 * sg) if sg > 0 else 0, '自国1': 1.0, 'A1': sh / (sh + 1.0 / N[(row, q)]), 'B': a / (a + 12.5677)}
                for h in HS: own[f'A2h{h:g}'] = sh / (sh + h)
                for v in V:
                    if 70 * sg * own[v] + ne >= 100:
                        if first[v] is None: first[v] = (yr, n)
                        if yr <= first[v][0] + 20: got[v].add(n)
        for v in V: res[v][row].append((s, first[v], len(got[v])))
print(f'# 生 {base}・種 {seeds[0]}〜{seeds[-1]}（{ns} 種）・伝わり 0・必要の項は生のまま凍らせた写し')
for v in V:
    tot = 0
    print(f'## 案 {v}')
    for row in ROWS:
        L = res[v][row]; ys = [f[0] for (_, f, _) in L if f]
        who = collections.Counter(f[1] for (_, f, _) in L if f)
        w = WIN[row]; inw = sum(1 for y in ys if w[0] <= y <= w[1])
        if row in TARGET: tot += inw
        tag = '' if row in TARGET else '（狙いの外）'
        print(f'  {row}{tag}: 窓{w[0]}〜{w[1]}の内 {inw}/{ns}・開いた種 {len(ys)}/{ns}・初年の中央 {statistics.median(ys) if ys else "-"}・幅 {min(ys) if ys else "-"}〜{max(ys) if ys else "-"}・最初の国 {dict(who.most_common(4))}・20 年の内の国の数 {[k for (_, _, k) in L]}')
    print(f'  5 行の窓の内の合計 {tot}/{5 * ns}')
print('## 時計が上がった後の未発見の国の s の分布（5 行・全ての標本）')
for row in TARGET:
    L = sorted(shares[row])
    if not L: print(f'  {row}: 標本なし'); continue
    pc = lambda p: L[min(len(L) - 1, int(p * len(L)))]
    print(f'  {row}: 標本 {len(L)}・0 の割合 {sum(1 for x in L if x <= 0) / len(L):.2f}・中央 {pc(0.5):.2e}・90% {pc(0.9):.2e}・99% {pc(0.99):.2e}・最大 {L[-1]:.2e}')
