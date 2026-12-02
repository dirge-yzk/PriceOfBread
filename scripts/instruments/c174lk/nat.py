import sys
base, arm, nat = sys.argv[1], sys.argv[2], sys.argv[3]
QS = [int(x) for x in sys.argv[4].split(',')]; cols = sys.argv[5].split(','); seeds = [int(x) for x in sys.argv[6].split(',')]
t = sys.argv[7] if len(sys.argv) > 7 else 'nation'
def rd(d, s):
    f = open(f'{d}/{t}_s{s}.tsv', encoding='utf-8'); h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
    o = {}; qi = 0
    for ln in f:
        c = ln.rstrip('\n').split('\t')
        if c[ix['nation']] != nat: continue
        try: q = int(c[0])
        except ValueError: q = qi; qi += 1
        if q in QS: o[q] = [c[ix[k]] for k in cols]
    return o
for s in seeds:
    B = rd(base, s); M = rd(arm, s)
    for i, k in enumerate(cols):
        print(f's{s} {k}', ' '.join(f'q{q}:{float(B[q][i]):.3g}->{float(M[q][i]):.3g}' for q in QS if q in B and q in M))
