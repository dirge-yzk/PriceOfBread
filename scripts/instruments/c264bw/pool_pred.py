import csv, sys, os
raw = sys.argv[1]
pool, pop, pool0, pop0 = {}, {}, {}, {}
for s in range(1, 11):
    with open(os.path.join(raw, 'pop_s%d.tsv' % s), encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            if len(r) != len(h) or r[0] != 'C' or not r[ix['poolK']]: continue
            c = int(r[ix['classId']]); y = int(r[ix['year']]); q = int(r[ix['quarter']])
            pk = float(r[ix['poolK']]); pp = float(r[ix['popK']])
            if y >= 1825:
                pool[c] = pool.get(c, 0) + pk; pop[c] = pop.get(c, 0) + pp
            if q == 0:
                pool0[c] = pool0.get(c, 0) + pk; pop0[c] = pop0.get(c, 0) + pp
oth = sum(v for k, v in pool.items() if k != 3) / sum(v for k, v in pop.items() if k != 3)
print('1825 年以降の 1 人あたりの出産可能のプール（poolK÷popK）と、ほかの階級に対する比＝新しい配りの率の比の紙の予言')
for c in sorted(pool):
    print('  階級 %d: %.4f（÷ほか %.3f）・開幕の四半期 %.4f' % (c, pool[c] / pop[c], pool[c] / pop[c] / oth, pool0.get(c, 0) / pop0[c] if pop0.get(c) else float('nan')))
print('予言 R_new（資本家÷ほか）= %.3f' % (pool[3] / pop[3] / oth))
