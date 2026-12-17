# 紙：GD5 の下の見積り（基線の費用の内訳の労働の部分だけを新の手間の比で伸ばし、原料と自前の部分は据え置く＝値段の動きを入れない）
import csv, os, sys
from statistics import median
d, s0 = sys.argv[1], int(sys.argv[2])
KL = {'加工肉': 2.0 / 0.5, '干物': 1.3 / 0.5}
N = ('イギリス', 'フランス', 'ロシア', '清')
res = {}
for s in range(s0, s0 + 10):
    with open(os.path.join(d, f'pcost_s{s}.tsv'), encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            if row[ix['year']] != '1900' or row[ix['good']] not in KL: continue
            n = next((x for x in N if row[ix['nation']].endswith(x)), None)
            if not n: continue
            u, sp, lp, ip = (float(row[ix[c]]) for c in ('unitCostCapW', 'selfPartCapW', 'laborPartCapW', 'inputPartCapW'))
            g = row[ix['good']]
            res.setdefault((n, g), []).append(((sp + lp * KL[g] + ip) / u, lp / u, ip / u, (sp + lp + ip) / u))
for k, v in res.items():
    print(f'{k[0]}・{k[1]}\tn{len(v)}\t紙の比の中央 {median(x[0] for x in v):.3f}\t最小 {min(x[0] for x in v):.3f}\t労働の分 {median(x[1] for x in v):.3f}\t原料の分 {median(x[2] for x in v):.3f}\t内訳の和÷費用 {median(x[3] for x in v):.3f}')
