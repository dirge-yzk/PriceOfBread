# (1880) 合流（波259）の記録の台本：植民地参政権（lawdir_s の axis=ColonialSuffrage）の段の内訳を数える（門にしない・記録だけ）。
#   cs の反証役 v2 の中〈全面の段の国×年を別に読む行が無い〉への記録の行。lawdir_s は計器の国の年末の標本＝単位は国×年。
#   levelShare：0＝なし・0.5＝自国民のみ・1＝全面。全体・国ごと（全面の多い順に 12 国）・25 年ごとを出す。
#   python -X utf8 -I lv_full.py <生の ins> <種の起点 1|11>
import csv, sys, os
from collections import Counter, defaultdict
csv.field_size_limit(10**9)
d = sys.argv[1]; s0 = int(sys.argv[2])
cnt = Counter(); nat = defaultdict(Counter); yr = defaultdict(Counter); seeds = 0
for s in range(s0, s0 + 10):
    p = os.path.join(d, f'lawdir_s{s}.tsv')
    if not os.path.exists(p):
        continue
    seeds += 1
    with open(p, encoding='utf-8') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            if r['axis'] != 'ColonialSuffrage':
                continue
            lv = r['levelShare']; cnt[lv] += 1; nat[r['nation']][lv] += 1
            y = int(r['year']); yr[(y // 25) * 25][lv] += 1
print('seeds', seeds)
print('all', dict(sorted(cnt.items())))
print('full_nation_years', cnt.get('1', 0), 'own_nation_years', cnt.get('0.5', 0), 'none_nation_years', cnt.get('0', 0))
for n, c in sorted(nat.items(), key=lambda x: -(x[1].get('1', 0)))[:12]:
    print('nation', n, dict(sorted(c.items())))
for y in sorted(yr):
    print('year25', y, dict(sorted(yr[y].items())))
