# 読むだけ：世界の(債権−外債)の差が 1 四半期で大きく跳ねた所と、その四半期に外債が大きく動いた国・政体の変化を出す
import sys, csv, collections
path = sys.argv[1]; top = int(sys.argv[2]) if len(sys.argv) > 2 else 6
rows = collections.defaultdict(dict)
with open(path, encoding='utf-8') as f:
    r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
    for row in r:
        if len(row) < len(h): continue
        rows[int(row[ix['quarter']])][row[ix['nationUid']]] = row
qs = sorted(rows); gaps = {}
def g(row, k): return float(row[ix[k]])
for q in qs:
    gaps[q] = sum((g(x,'foreignBondClaims') - g(x,'foreignDebt')) * g(x,'fxRate') for x in rows[q].values())
jumps = sorted(((gaps[q] - gaps[p], p, q) for p, q in zip(qs, qs[1:])), key=lambda t: -abs(t[0]))[:top]
for dj, p, q in jumps:
    ch = []
    for u, x in rows[q].items():
        y = rows[p].get(u)
        if y is None: ch.append(f"{x[ix['nation']]}:new"); continue
        dd = (g(x,'foreignDebt')*g(x,'fxRate') - g(y,'foreignDebt')*g(y,'fxRate')); dc = (g(x,'foreignBondClaims')*g(x,'fxRate') - g(y,'foreignBondClaims')*g(y,'fxRate'))
        pol = '' if x[ix['polityCode']] == y[ix['polityCode']] else f" polity {y[ix['polityCode']]}->{x[ix['polityCode']]}"
        if abs(dd) > 0.2*abs(dj) or abs(dc) > 0.2*abs(dj) or pol: ch.append(f"{x[ix['nation']]}:dDebt={dd:.4g},dClaim={dc:.4g},fx={g(y,'fxRate'):.3g}->{g(x,'fxRate'):.3g}{pol}")
    gone = [rows[p][u][ix['nation']] for u in rows[p] if u not in rows[q]]
    print(f"q{p}->{q} dGap={dj:.4g} gap={gaps[q]:.4g} gone={gone} | " + "; ".join(ch[:6]))
