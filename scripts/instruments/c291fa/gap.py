# 読むだけ：nation_s の表から世界の外債（金建て）と対外債権（金建て）の和の差を四半期ごとに出す
import sys, csv, collections
for path in sys.argv[1:]:
    rows = collections.defaultdict(list)
    with open(path, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            if len(row) < len(h): continue
            rows[int(row[ix['quarter']])].append(row)
    prevdef = {}; multi = 0; defq = 0; maxgap = (0, 0, 0, 0); out = []
    for q in sorted(rows):
        d = c = 0.0; newdef = 0; nn = len(rows[q]); both = 0
        for row in rows[q]:
            fx = float(row[ix['fxRate']]); fd = float(row[ix['foreignDebt']]); cl = float(row[ix['foreignBondClaims']])
            d += fd * fx; c += cl * fx
            if fd > 1e-6 and cl > 1e-6: both += 1
            u = row[ix['nationUid']]; k = float(row[ix['sovereignDefaultCumulativeCount']])
            if u in prevdef and k > prevdef[u]: newdef += 1
            prevdef[u] = k
        if newdef >= 1: defq += 1
        if newdef >= 2: multi += 1
        gap = c - d
        if abs(gap) > abs(maxgap[1]): maxgap = (q, gap, d, c)
        if q % 80 == 0: out.append(f"q{q}:n{nn} debt={d:.4g} claims={c:.4g} gap={gap:.3g} both={both}")
    print(path.split('/')[-1], f"default_quarters={defq} multi_default_quarters={multi} maxgap(q,gap,debt,claims)=" + ",".join(f"{x:.4g}" for x in maxgap))
    for o in out: print("  ", o)
