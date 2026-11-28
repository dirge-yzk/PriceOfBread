# (1444) c155kp 読むだけ：国ごとの kappaSum・州月・κ̄・wageGain（種の和）と、法の段（0 禁止・1 統制・2 容認）の四半期の数。
#   使い方: python kp2.py <名=ins のフォルダ> ... [SB=種の起点] [TOP=上位の数]
import sys, os, csv
from collections import defaultdict
csv.field_size_limit(1 << 30); sys.stdout.reconfigure(encoding='utf-8')
args = [a for a in sys.argv[1:] if '=' in a and a.split('=')[0] not in ('SB', 'TOP')]
opt = dict(a.split('=', 1) for a in sys.argv[1:] if a.split('=')[0] in ('SB', 'TOP'))
SB = int(opt.get('SB', '1')); TOP = int(opt.get('TOP', '12'))
for a in args:
    name, d = a.split('=', 1)
    T = defaultdict(lambda: defaultdict(float)); tot = 0.0
    for s in range(SB, SB + 10):
        p = os.path.join(d, f'sbu_s{s}.tsv')
        if not os.path.exists(p): continue
        with open(p, encoding='utf-8', newline='') as f:
            r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
            for x in r:
                n = x[ix['nation']]; t = T[n]
                k = float(x[ix['kappaSum']]); t['k'] += k; tot += k
                t['rm'] += float(x[ix['regionMonths']]); t['wg'] += float(x[ix['wageGain']])
                t['law%d' % int(x[ix['law']])] += 1
    print(f'## {name}\tkappaSum 計 {tot:.1f}')
    print('nation\tkappaSum\tshare\tregionMonths\tkbar\twageGain\tq_illegal\tq_controlled\tq_tolerated')
    for n, t in sorted(T.items(), key=lambda z: -z[1]['k'])[:TOP]:
        print(f"{n}\t{t['k']:.1f}\t{t['k']/tot if tot else 0:.3f}\t{t['rm']:.0f}\t{t['k']/t['rm'] if t['rm'] else 0:.5f}\t{t['wg']:.4g}\t{t['law0']:.0f}\t{t['law1']:.0f}\t{t['law2']:.0f}")
    for n in ('イギリス', 'プロイセン', 'アメリカ', 'フランス'):
        t = T[n]; print(f"*{n}\t{t['k']:.1f}\t{t['k']/tot if tot else 0:.3f}\t{t['rm']:.0f}\t{t['k']/t['rm'] if t['rm'] else 0:.5f}\t{t['wg']:.4g}\t{t['law0']:.0f}\t{t['law1']:.0f}\t{t['law2']:.0f}")
