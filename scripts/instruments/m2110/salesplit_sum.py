# (2110) 合流の読み：計器 salesplit_s（(2109) c316mo・売上の分けの 2 つの道）を種ごと・帯ごとに数える（読むだけ・世界を変えない）。
#   python -I -X utf8 salesplit_sum.py <ins のフォルダ> > <出力>
#   帯 band：le1e-9＝作った量の和が 1e-9 以下で売上が正（頭数の道＝作っていない作り手も等分を受ける）・le1e-6／le1e-3＝塵の量（1 人が全てを受ける道）。
import csv, glob, os, sys
from collections import defaultdict

d = sys.argv[1]
rows = defaultdict(lambda: [0, 0.0, 0.0, 0])   # (種, 帯) -> 行数・売上の和・作っていない作り手へ渡った額・最大の分けの比が 1 の行
tot = defaultdict(lambda: [0, 0.0, 0.0, 0])
nat = defaultdict(float)
for p in sorted(glob.glob(os.path.join(d, 'salesplit_s*.tsv'))):
    seed = os.path.basename(p)[len('salesplit_s'):-4]
    with open(p, encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            b = r['band']; rev = float(r['revenue']); nm = float(r['revToNonMakers']); ms = float(r['maxShare'])
            for k in ((seed, b),):
                rows[k][0] += 1; rows[k][1] += rev; rows[k][2] += nm; rows[k][3] += (1 if ms >= 1.0 else 0)
            t = tot[b]; t[0] += 1; t[1] += rev; t[2] += nm; t[3] += (1 if ms >= 1.0 else 0)
            if b == 'le1e-9': nat[r['nation']] += nm
print('seed\tband\trows\trevenue\trevToNonMakers\tmaxShare1rows')
for (s, b), v in sorted(rows.items()):
    print(f'{s}\t{b}\t{v[0]}\t{v[1]:.6g}\t{v[2]:.6g}\t{v[3]}')
for b, v in sorted(tot.items()):
    print(f'all\t{b}\t{v[0]}\t{v[1]:.6g}\t{v[2]:.6g}\t{v[3]}')
print('# 頭数の道（le1e-9）で作っていない作り手へ渡った額の上位の国（5 種の和）')
for n, v in sorted(nat.items(), key=lambda x: -x[1])[:5]:
    print(f'# {n}\t{v:.6g}')
