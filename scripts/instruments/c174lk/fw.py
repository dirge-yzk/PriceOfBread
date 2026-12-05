import sys
reg = sys.argv[1]; dirs = sys.argv[2].split(','); step = int(sys.argv[3])
cols = ['nation', 'tier', 'populationK', 'earnedPerMonth', 'migrationInKPerQuarter', 'migrationOutKPerQuarter', 'wagePremium', 'opportunityIndex', 'landFactor', 'housingFactor']
R = []
for d in dirs:
    f = open(f'{d}/region_s16.tsv', encoding='utf-8'); h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
    o = {}
    for ln in f:
        c = ln.rstrip('\n').split('\t')
        if c[ix['region']] == reg: o[int(c[0])] = [c[ix[k]] for k in cols]
    R.append(o)
print('q', *cols[2:], sep='\t')
for q in range(0, 668, step):
    if all(q in o for o in R):
        print(q, R[0][q][0][:3], *['|'.join(f'{float(o[q][i]):.3g}' for o in R) for i in range(2, len(cols))], sep='\t')
