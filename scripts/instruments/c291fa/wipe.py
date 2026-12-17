# 読むだけ：債権の最大の国（スペイン）以外の債権の和（金建て）が 0 へ落ちた四半期と、その前後の値・スペインの外債の減り
import sys, csv, collections
path, who = sys.argv[1], sys.argv[2]
rows = collections.defaultdict(dict)
with open(path, encoding='utf-8') as f:
    r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
    for row in r:
        if len(row) < len(h): continue
        rows[int(row[ix['quarter']])][row[ix['nation']]] = row
g = lambda x, k: float(x[ix[k]]); prev = None
for q in sorted(rows):
    oth = sum(g(x,'foreignBondClaims')*g(x,'fxRate') for n, x in rows[q].items() if n != who)
    sp = rows[q].get(who); sd = g(sp,'foreignDebt')*g(sp,'fxRate') if sp else float('nan')
    if prev is not None and prev[1] > 1 and oth < 1e-6:
        print(f"{path} q{prev[0]}: others={prev[1]:.4g} {who}debt={prev[2]:.4g} -> q{q}: others={oth:.3g} {who}debt={sd:.4g}"); break
    prev = (q, oth, sd)
