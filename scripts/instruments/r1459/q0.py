# (1459) 補助：python q0.py <種の始め> <種の終わり>　→ out/q0_ratio.txt（四半期 0 の 和÷範囲の州の数 の大きい順・種の最大）
import sys, collections
sys.path.insert(0, sys.path[0])
from common import *
s0, s1 = int(sys.argv[1]), int(sys.argv[2])
nts = [newtype(r) for r in parse_rules()]
best = {}
for s in range(s0, s1 + 1):
    with open(W + 'out/ser_s%d.tsv' % s, encoding='utf-8') as f:
        for line in f:
            a = line.rstrip().split(chr(9))
            if a[0] != '0': break
            if a[4] != '1': continue
            i = int(a[3]); k = (a[2], i)
            v = (float(a[8]) / nts[i]['n'], (float(a[8]) + float(a[11])) / nts[i]['n'], a[5], float(a[12]), int(a[6]))
            if k not in best or v[0] > best[k][0]: best[k] = v
o = open(W + 'out/q0_ratio.txt', 'w', encoding='utf-8')
o.write('四半期 0：都を直接持つ国×規則の 和÷範囲の州の数（種 %d〜%d の最大）。列＝比（属国無）・比（属国 A）・宗教の系統・過半の歯止めの比・直接の州の数/範囲' % (s0, s1) + chr(10))
for (nm, i), v in sorted(best.items(), key=lambda kv: -kv[1][0])[:30]:
    o.write('%.3f %.3f 宗%s 歯止め%.2f %d/%d %s→%s' % (v[0], v[1], '可' if v[2] == '1' else '否', v[3], v[4], nts[i]['n'], nm, label(i, nts[i])) + chr(10))
o.close(); print('ok')
