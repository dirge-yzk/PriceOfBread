# (1934) 合流の記録（門にしない）：c272sh の 3 列で、国ごとの〈軍艦に回る帆船の量〉÷〈船の財の売れた量〉と ÷〈船の財の需要〉を種 1〜10 の全期間の和で数える。
# 使い方：python -I -X utf8 sh_rec.py <M の生 ins> [種の起点=1] [種の数=10]
# 装甲艦の汽船の分は列に無い（c272sh の反証役 v の低）＝装甲艦の後の時期の国は割合が小さめに出る。
import sys, csv
from collections import defaultdict
ins = sys.argv[1]; sb = int(sys.argv[2]) if len(sys.argv) > 2 else 1; n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
W = defaultdict(float); S = defaultdict(float); D = defaultdict(float); Wpre = defaultdict(float); Spre = defaultdict(float)
for s in range(sb, sb + n):
    with open(f'{ins}/nation_s{s}.tsv', encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            try:
                w = float(row[ix['warshipSailingInputQty']]); so = float(row[ix['shipGoodsSoldQty']]); de = float(row[ix['shipGoodsDemandQty']]); y = int(float(row[ix['year']]))
            except (ValueError, IndexError):
                continue
            k = row[ix['nation']]
            W[k] += w; S[k] += so; D[k] += de
            if y < 1860: Wpre[k] += w; Spre[k] += so
rows = [(k, W[k] / S[k] if S[k] > 0 else float('nan'), W[k] / D[k] if D[k] > 0 else float('nan'), Wpre[k] / Spre[k] if Spre[k] > 0 else float('nan'), S[k]) for k in W if S[k] > 0]
rows.sort(key=lambda x: -x[1])
print(f'国の数 {len(rows)}（売れた量 > 0）・種 {sb}〜{sb+n-1}')
print('国\t軍艦の帆船÷売れた量\t÷需要\t1860 年より前の÷売れた量\t売れた量の和')
for k, a, b, c, so in rows[:8]:
    print(f'{k}\t{a:.3f}\t{b:.3f}\t{c:.3f}\t{so:.4g}')
v = sorted(x[1] for x in rows)
if v: print(f'中央値 {v[len(v)//2]:.3f}・最小 {v[0]:.3f}・最大 {v[-1]:.3f}')
