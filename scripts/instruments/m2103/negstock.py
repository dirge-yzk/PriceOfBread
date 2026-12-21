import sys, glob, os, re
# goods_s の stockQty（国×財×四半期）が −1e-6 未満の行と非有限を種ごとに数える（読むだけ）
for d in sys.argv[1:]:
    tot = 0; nf = 0; rows = 0; mn = 0.0
    for f in sorted(glob.glob(os.path.join(d, 'goods_s*.tsv'))):
        with open(f, encoding='utf-8') as fh:
            h = fh.readline().rstrip('\n').split('\t'); i = h.index('stockQty')
            for ln in fh:
                v = ln.rstrip('\n').split('\t')
                if len(v) != len(h): continue
                rows += 1
                try: x = float(v[i])
                except ValueError: nf += 1; continue
                if x != x or x in (float('inf'), float('-inf')): nf += 1; continue
                if x < -1e-6: tot += 1
                mn = min(mn, x)
    print(d, 'rows', rows, 'neg<-1e-6', tot, 'nonfinite', nf, 'min', mn)
