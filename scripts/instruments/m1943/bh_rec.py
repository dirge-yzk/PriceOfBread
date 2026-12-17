# (1943) 合流の記録（採否に使わない）：c274bh が pband_s の右端に足した 6 列を、種 SB〜SB+9 の全期間で足し上げる。
# 使い方：python -I -X utf8 bh_rec.py <生の ins> <種の起点>
# 出力：役務の財ごとに 1e3 倍以上・1e-3 倍以下の州×月（本国・植民地）の和と、使用人の買い÷家事奉仕の産出（全ての国と年の和）。
import os, sys
from collections import defaultdict

ins, sb = sys.argv[1], int(sys.argv[2])
cols = ['hi1e3HomeMonths', 'hi1e3ColonyMonths', 'lo1e3HomeMonths', 'lo1e3ColonyMonths',
        'servantBoughtDomesticQtyYear', 'domesticServiceOutQtyYear']
tot = defaultdict(lambda: [0.0] * 6)
seen = 0
for s in range(sb, sb + 10):
    p = os.path.join(ins, f'pband_s{s}.tsv')
    if not os.path.exists(p):
        print(f'欠け {p}')
        continue
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t')
        if not all(c in h for c in cols):
            print(f'列が無い {p}')
            continue
        ix = [h.index(c) for c in cols]
        gi = h.index('good')
        seen += 1
        for line in f:
            r = line.rstrip('\r\n').split('\t')
            v = [float(r[i]) for i in ix]
            if any(v):
                t = tot[r[gi]]
                for k in range(6):
                    t[k] += v[k]
print(f'# bh_rec ins={ins} seeds={sb}-{sb + 9} files={seen}')
print('good\t' + '\t'.join(cols))
for g, t in sorted(tot.items()):
    print(g + '\t' + '\t'.join(f'{x:.6g}' for x in t))
sb_ = sum(t[4] for t in tot.values())
so = sum(t[5] for t in tot.values())
print(f'使用人の買い÷家事奉仕の産出（全ての国と年の和）= {sb_ / so:.6g}' if so > 0 else '家事奉仕の産出 0')
