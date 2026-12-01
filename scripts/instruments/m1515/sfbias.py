# (1515) tf の v2 の中の記録の行：sf_s の dearGoodCount（AI の貿易の傾き +1）と cheapGoodCount（-1）の国×四半期の和を基線と腕で並べる（門にしない）。
#   python -X utf8 -I sfbias.py <基線の生> <腕の生> <種の起点 1|11>
import sys, csv, os
base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
def tot(d, s):
    p = os.path.join(d, f'sf_s{s}.tsv')
    if not os.path.exists(p): return None
    dear = cheap = 0.0
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); i = h.index('dearGoodCount'); j = h.index('cheapGoodCount')
        for row in r:
            if len(row) <= max(i, j): continue
            dear += float(row[i]); cheap += float(row[j])
    return dear, cheap
nan = float('nan')
print('seed\tbase_dear\tbase_cheap\tarm_dear\tarm_cheap\tdear_ratio\tcheap_ratio')
S = [0.0] * 4
for s in range(sb, sb + 10):
    b = tot(base, s); a = tot(arm, s)
    if b is None or a is None: print(f'{s}\tn/a'); continue
    S[0] += b[0]; S[1] += b[1]; S[2] += a[0]; S[3] += a[1]
    print(f'{s}\t{b[0]:.0f}\t{b[1]:.0f}\t{a[0]:.0f}\t{a[1]:.0f}\t{a[0]/b[0] if b[0] else nan:.4f}\t{a[1]/b[1] if b[1] else nan:.4f}')
print(f'sum\t{S[0]:.0f}\t{S[1]:.0f}\t{S[2]:.0f}\t{S[3]:.0f}\t{S[2]/S[0] if S[0] else nan:.4f}\t{S[3]/S[1] if S[1] else nan:.4f}')
