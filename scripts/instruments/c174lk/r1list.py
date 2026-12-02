import sys, os
from collections import defaultdict
# R1 / R2 / R5 の州を種ごとに列挙（base と arm）。q68 の稼ぎ・産出と、稼ぎが開幕の 1/20 未満に初めて落ちた四半期。
base, arm = sys.argv[1], sys.argv[2]
seeds = range(int(sys.argv[3]), int(sys.argv[4]) + 1) if len(sys.argv) > 4 else range(1, 11)
def fl(x):
    try: return float(x)
    except ValueError: return float('nan')
def rd(d, s):
    p = os.path.join(d, f'region_s{s}.tsv')
    if not os.path.exists(p): p = os.path.join(d, 'ins', f'region_s{s}.tsv')
    f = open(p, encoding='utf-8'); h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
    ser = defaultdict(list)
    for ln in f:
        c = ln.rstrip('\n').split('\t')
        q = int(c[0])
        if q > 120: break
        ser[c[ix['region']]].append((q, c[ix['nation']], c[ix['tier']], fl(c[ix['populationK']]), fl(c[ix['earnedPerMonth']]),
                                     fl(c[ix['factoryOutputRefValuePerMonth']]) + fl(c[ix['extractionOutputRefValuePerMonth']]),
                                     fl(c[ix['migrationOutKPerQuarter']]), fl(c[ix['stapleImportPerMonth']]), fl(c[ix['foodFillShare']])))
    f.close(); return ser
def r1(ser):
    out = {}
    for r, rows in ser.items():
        q0 = rows[0]
        if q0[0] != 0 or q0[3] < 10 or q0[2] != 'Colonial': continue
        at = [x for x in rows if x[0] == 68]
        if not at: continue
        a = at[0]; e0 = q0[4] / q0[3]
        if e0 <= 0: continue
        if a[4] / max(a[3], 1e-9) < 0.05 * e0:
            fq = next((x[0] for x in rows if x[4] / max(x[3], 1e-9) < 0.05 * e0), None)
            out[r] = (q0[1], a[1], fq, q0[4], a[4], q0[5], a[5], q0[3], a[3])
    return out
tot = [0, 0]
for s in seeds:
    B = r1(rd(base, s)); M = r1(rd(arm, s))
    tot[0] += len(B); tot[1] += len(M)
    for r in sorted(set(B) | set(M)):
        v = M.get(r) or B.get(r)
        side = ('B' if r in B else '-') + ('M' if r in M else '-')
        print(f's{s}\t{side}\t{r}\t{v[0]}->{v[1]}\tfirstq={v[2]}\tearn {v[3]:.1f}->{v[4]:.2f}\tout {v[5]:.1f}->{v[6]:.2f}\tpop {v[7]:.1f}->{v[8]:.1f}')
print('total', tot)
