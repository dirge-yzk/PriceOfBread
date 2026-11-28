# (1444) c155kp 読むだけ：同じ盤面の参加の 3 つの和（dcont）＝partNewK Σ N max(D,M)・partMilK Σ N M・facfloor2 partK（旗の規則）と、
#   facfloor2 の勢力の側の頭数 fightHeadsK（Σ N M・足切りの上の組）・milSumDK（Σ N π M）を全ての種と四半期の和で並べる。
#   使い方: python kp3.py <名=ins のフォルダ> ... [SB=種の起点]
import sys, os, csv
from collections import defaultdict
csv.field_size_limit(1 << 30); sys.stdout.reconfigure(encoding='utf-8')
args = [a for a in sys.argv[1:] if '=' in a and a.split('=')[0] != 'SB']
SB = int(next((a[3:] for a in sys.argv[1:] if a.startswith('SB=')), '1'))
def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for x in r:
            if len(x) == len(h): yield ix, x
print('arm\tpartMilK/partNewK\tpartK_ff/partNewK\tfightHeadsK/partK_ff\tmilSumDK/partK_ff\tfightHeadsK/facSeenTargetK\trowsMatched')
for a in args:
    n, d = a.split('=', 1); S = defaultdict(float)
    for s in range(SB, SB + 10):
        pf = os.path.join(d, f'facfloor2_s{s}.tsv'); pd = os.path.join(d, f'dcont_s{s}.tsv')
        if not (os.path.exists(pf) and os.path.exists(pd)): continue
        ff = {}
        for ix, x in rows(pf):
            ff[(x[ix['quarter']], x[ix['nation']])] = (float(x[ix['partK']]), float(x[ix['fightHeadsK']]), float(x[ix['milSumDK']]), float(x[ix['facSeenTargetK']]))
        for ix, x in rows(pd):
            k = (x[ix['quarter']], x[ix['nation']])
            if k not in ff: continue
            S['new'] += float(x[ix['partNewK']]); S['mil'] += float(x[ix['partMilK']])
            S['pk'] += ff[k][0]; S['fh'] += ff[k][1]; S['md'] += ff[k][2]; S['ft'] += ff[k][3]; S['n'] += 1
    print(f"{n}\t{S['mil']/S['new']:.4f}\t{S['pk']/S['new']:.4f}\t{S['fh']/S['pk']:.4f}\t{S['md']/S['pk']:.4f}\t{S['fh']/S['ft'] if S['ft'] else 0:.4f}\t{S['n']:.0f}")
