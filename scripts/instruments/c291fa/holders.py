# 読むだけ：四半期ごと（80 刻み）に、債権の大きい国 3 つの（債権・外債・世界の債権に占める比）と、消えた国を出す
import sys, csv, collections
for path in sys.argv[1:]:
    rows = collections.defaultdict(dict)
    with open(path, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            if len(row) < len(h): continue
            rows[int(row[ix['quarter']])][row[ix['nationUid']]] = row
    qs = sorted(rows); g = lambda x, k: float(x[ix[k]])
    gone = []
    for p, q in zip(qs, qs[1:]):
        for u in rows[p]:
            if u not in rows[q]: gone.append(f"q{q}:{rows[p][u][ix['nation']]}")
    print(path, "gone:", " ".join(gone[:12]), f"(計{len(gone)})")
    for q in qs:
        if q % 80 and q != qs[-1]: continue
        tot = sum(g(x,'foreignBondClaims')*g(x,'fxRate') for x in rows[q].values()); td = sum(g(x,'foreignDebt')*g(x,'fxRate') for x in rows[q].values())
        tops = sorted(rows[q].values(), key=lambda x: -g(x,'foreignBondClaims')*g(x,'fxRate'))[:3]
        print(f"  q{q} claims={tot:.4g} debt={td:.4g} | " + "; ".join(f"{x[ix['nation']]} 債権{g(x,'foreignBondClaims')*g(x,'fxRate'):.4g}({g(x,'foreignBondClaims')*g(x,'fxRate')/max(tot,1e-9):.0%}) 外債{g(x,'foreignDebt')*g(x,'fxRate'):.4g}" for x in tops))
