# (1715) 合流：f2 の反証役 v・v2 の中〈予算を主食に使い切り日用品が押し出される〉の記録の読み（門にしない）。
#   python -X utf8 -I dailyfill.py <基準の生> <腕の生> <種の起点> [種の数=10]
#   satneeds_s の dailyFill・satisfaction・foodFillLastMonth を国×四半期で読み、人口の重みの世界の平均（全ての四半期）と、
#   国ごとの全期間の平均の dailyFill が基準の 1/2 未満・1/10 未満になった国の数（種の和）を出す。
import sys, os, math
base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3]); n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
cols = ['dailyFill', 'satisfaction', 'foodFillLastMonth']
def read(d, s):
    p = os.path.join(d, f'satneeds_s{s}.tsv')
    if not os.path.exists(p): return None
    L = open(p, 'rb').read().decode('utf-8').replace('\r', '').split('\n')
    h = L[0].split('\t'); ix = {k: h.index(k) for k in cols + ['nation', 'popK']}
    per = {}
    for l in L[1:]:
        f = l.split('\t')
        if len(f) < len(h): continue
        try: pk = float(f[ix['popK']]); v = [float(f[ix[k]]) for k in cols]
        except ValueError: continue
        if not all(math.isfinite(x) for x in v + [pk]): continue   # 人口 0 の国の行は比が nan（計器の書き方）＝飛ばす
        a = per.setdefault(f[ix['nation']], [0.0, 0.0, 0.0, 0.0])
        a[0] += pk; a[1] += pk * v[0]; a[2] += pk * v[1]; a[3] += pk * v[2]
    return per
tot = {'基準': [0.0] * 4, '腕': [0.0] * 4}; half = 0; tenth = 0; both = 0; worst = []
for s in range(sb, sb + n):
    B = read(base, s); A = read(arm, s)
    if B is None or A is None: continue
    for name, per in (('基準', B), ('腕', A)):
        for a in per.values():
            for i in range(4): tot[name][i] += a[i]
    for nat, a in A.items():
        b = B.get(nat)
        if not b or b[0] <= 0 or a[0] <= 0: continue
        both += 1
        fb = b[1] / b[0]; fa = a[1] / a[0]
        if fb > 0 and fa < fb / 2: half += 1; worst.append((fa / fb, s, nat, round(fb, 3), round(fa, 3)))
        if fb > 0 and fa < fb / 10: tenth += 1
for name, t in tot.items():
    w = t[0] if t[0] > 0 else 1
    print(f'{name}: 人口の重みの平均 dailyFill {t[1]/w:.4f}・satisfaction {t[2]/w:.4f}・foodFill {t[3]/w:.4f}')
print(f'国×種 {both}：全期間の平均の dailyFill が基準の 1/2 未満 {half}・1/10 未満 {tenth}')
for r in sorted(worst)[:12]: print(f'  比 {r[0]:.3f} 種 {r[1]} {r[2]} 基準 {r[3]} 腕 {r[4]}')
