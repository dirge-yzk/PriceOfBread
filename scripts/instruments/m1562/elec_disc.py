# (1562) 合流の読み：電力の財の解禁に当たる発見（行の名に 火力・水力・タービン・発電 を含む）の最初の年と、factory_s の elecFillMeanShare が正の国×四半期の数を種ごとに数える（記録）。
import csv, sys, glob, os
d = sys.argv[1]; s0 = int(sys.argv[2]); n = int(sys.argv[3])
KEYS = ('火力', '水力', 'タービン', '発電')
for s in range(s0, s0 + n):
    first = None; nat = ''
    p = os.path.join(d, f'disc_s{s}.tsv')
    if os.path.exists(p):
        r = csv.reader(open(p, encoding='utf-8'), delimiter='\t'); h = next(r)
        for x in r:
            if any(k in x[4] for k in KEYS):
                y = int(x[2])
                if first is None or y < first: first, nat = y, x[3]
    pos = 0
    p = os.path.join(d, f'factory_s{s}.tsv')
    if os.path.exists(p):
        r = csv.reader(open(p, encoding='utf-8'), delimiter='\t'); h = next(r); i = h.index('elecFillMeanShare')
        for x in r:
            try:
                if float(x[i]) > 0: pos += 1
            except ValueError: pass
    print(f'種{s}\t電力の最初の発見 {first} {nat}\t電化率が正の国×四半期 {pos}')
