import sys
reg, d, qa, qb, st = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), int(sys.argv[5])
cols = sys.argv[6].split(',')
f = open(f'{d}/region_s16.tsv', encoding='utf-8'); h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
print('q', *cols, sep='\t')
for ln in f:
    c = ln.rstrip('\n').split('\t'); q = int(c[0])
    if c[ix['region']] == reg and qa <= q <= qb and (q - qa) % st == 0:
        print(q, *[c[ix[k]][:8] for k in cols], sep='\t')
