import sys
d1, d2, s, reg = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
QS = set(int(x) for x in sys.argv[5].split(',')); cols = sys.argv[6].split(',')
def rd(d):
    f = open(f'{d}/region_s{s}.tsv', encoding='utf-8'); h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
    o = {}
    for ln in f:
        c = ln.rstrip('\n').split('\t'); q = int(c[0])
        if q > max(QS): break
        if q in QS and c[ix['region']] == reg: o[q] = [c[ix[k]] for k in cols]
    return o
B, M = rd(d1), rd(d2)
print('q', *cols, sep='\t')
for q in sorted(QS):
    if q in B and q in M: print(q, *[f'{float(a):.3g}|{float(b):.3g}' for a, b in zip(B[q], M[q])], sep='\t')
