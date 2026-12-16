# (1938) 合流の台本：f2_s の dblCountN（州×月の二重計上の件数・ff (1935) の止める線）を種ごと・国ごと・年代ごとに数える。
# 使い方：python -I -X utf8 dblcount.py <計器の生> [<計器の生> ...]
import sys, csv, glob, os
from collections import Counter

for d in sys.argv[1:]:
    per_seed, per_nat, per_dec = {}, Counter(), Counter()
    for p in sorted(glob.glob(os.path.join(d, 'f2_s*.tsv'))):
        s = os.path.basename(p)[4:-4]; n = 0
        with open(p, encoding='utf-8') as f:
            r = csv.reader(f, delimiter='\t'); h = next(r)
            i, iy, inn = h.index('dblCountN'), h.index('year'), h.index('nation')
            for x in r:
                v = float(x[i] or 0)
                if v > 0:
                    n += v; per_nat[x[inn]] += v; per_dec[x[iy][:3] + '0'] += v
        per_seed[s] = int(n)
    print('生', d)
    print('種ごと（州×月）', sorted(per_seed.items(), key=lambda t: int(t[0])), '和', sum(per_seed.values()), '当たった種', sum(1 for v in per_seed.values() if v > 0), '/', len(per_seed))
    print('国の上位', per_nat.most_common(10))
    print('年代', sorted(per_dec.items()))
