import sys
# 州の稼ぎの急騰（12 四半期で 20 倍以上・稼ぎ÷産出(参照値)>3・人口 5 千人以上）の州×種の数（読むだけ）
d = sys.argv[1]; seeds = range(int(sys.argv[2]), int(sys.argv[3]) + 1)
tot = 0; names = []
for s in seeds:
    f = open(f'{d}/region_s{s}.tsv', encoding='utf-8'); h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
    iR, iP, iE, iF, iX = ix['region'], ix['populationK'], ix['earnedPerMonth'], ix['factoryOutputRefValuePerMonth'], ix['extractionOutputRefValuePerMonth']
    hist = {}; hit = set()
    for ln in f:
        c = ln.split('\t'); q = int(c[0]); r = c[iR]
        try: e = float(c[iE]); p = float(c[iP]); o = float(c[iF]) + float(c[iX])
        except ValueError: continue
        hh = hist.setdefault(r, {}); hh[q] = e
        e0 = hh.pop(q - 12, None)
        if e0 is not None and r not in hit and p >= 5 and e0 > 0 and e >= 20 * e0 and e > 3 * max(o, 1e-9): hit.add(r); names.append(f's{s}:{r}@{q}')
    tot += len(hit)
print(d, tot, ' '.join(names[:12]))
