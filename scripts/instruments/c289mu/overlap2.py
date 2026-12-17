# (2008) c289mu 紙の台本 2（腕の前の反証役の中 1・中 2 への答え）：失業の衝撃のあと、稼ぎの項・不満度の項・食の項が
# 何割を運ぶか（ρ）を、州の衝撃と国全体の衝撃に分け、2 四半期後と 8 四半期後で数える（区分の表 region_s*.tsv を読む）。
# 使い方: python -I -X utf8 overlap2.py <生のフォルダ> <種の起点> <種の数> [出力]
# ρ_X ＝ Σ Δln(X)（衝撃の四半期の前 → h 四半期後）÷ Σ Δln(雇用の項)（衝撃の 1 四半期）
#  X：wageFactor（稼ぎの項 W＝国の中の相対）・pushFactor（不満度の項）・foodFillShare（StayValue と MoveValue の食の項の代わり＝層の食の充足）
#  国の衝撃：国の人口の重みの雇用の項が 1 四半期に 0.03 以上落ちた国（人口 20 万以上）＝越境の比べに効く水準を読む
import sys, math, collections
base, s0, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
out = open(sys.argv[4], 'w', encoding='utf-8', newline='\n') if len(sys.argv) > 4 else sys.stdout
KS = ('wageFactor', 'pushFactor', 'foodFillShare')
HS = (2, 8)
print('seed\tkind\tn\tdlnEmp\t' + '\t'.join(f'rho_{k}_h{h}' for h in HS for k in KS), file=out)
T = {kind: collections.Counter() for kind in ('region', 'nation')}
def line(s, kind, c):
    E = c['E']
    vals = '\t'.join(f"{(c[(k, h)] / E if E else float('nan')):.4f}" for h in HS for k in KS)
    print(f"{s}\t{kind}\t{c['n']}\t{E / max(1, c['n']):.4f}\t{vals}", file=out)
for s in range(s0, s0 + n):
    reg = collections.defaultdict(dict); nat = collections.defaultdict(lambda: collections.defaultdict(lambda: collections.Counter()))
    with open(f'{base}/region_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            if c[ix['activeFlag']] != '1': continue
            q = int(c[ix['quarter']]); pk = float(c[ix['populationK']])
            d = {k: float(c[ix[k]]) for k in KS + ('employmentShare',)}; d['pop'] = pk
            reg[(c[ix['nationIndex']], c[ix['region']])][q] = d
            nq = nat[c[ix['nationIndex']]][q]; nq['pop'] += pk
            for k in KS + ('employmentShare',): nq[k] += pk * d[k]
    cr = collections.Counter()
    for key, ser in reg.items():
        for q in ser:
            a, b = ser.get(q - 1), ser[q]
            if a is None or a['pop'] < 20: continue
            e0, e1 = a['employmentShare'], b['employmentShare']
            if min(e0, e1) <= 0 or e1 - e0 > -0.05: continue
            a_ = ser[q - 1]
            if not all(a_[k] > 0 for k in KS): continue
            cr['n'] += 1; cr['E'] += math.log(e1 / e0)
            for hh in HS:
                b_ = ser.get(q - 1 + hh) or b
                for k in KS:
                    if b_[k] > 0: cr[(k, hh)] += math.log(b_[k] / a_[k])
    cn = collections.Counter()
    for ni, ser in nat.items():
        avg = {q: {k: v[k] / v['pop'] for k in KS + ('employmentShare',)} | {'pop': v['pop']} for q, v in ser.items() if v['pop'] > 0}
        for q in avg:
            a_ = avg.get(q - 1)
            if a_ is None or a_['pop'] < 200: continue
            e0, e1 = a_['employmentShare'], avg[q]['employmentShare']
            if min(e0, e1) <= 0 or e1 - e0 > -0.03 or not all(a_[k] > 0 for k in KS): continue
            cn['n'] += 1; cn['E'] += math.log(e1 / e0)
            for hh in HS:
                b_ = avg.get(q - 1 + hh) or avg[q]
                for k in KS:
                    if b_[k] > 0: cn[(k, hh)] += math.log(b_[k] / a_[k])
    line(s, 'region', cr); line(s, 'nation', cn)
    T['region'].update(cr); T['nation'].update(cn)   # update は負の値を保つ（+= は捨てる）
line('ALL', 'region', T['region']); line('ALL', 'nation', T['nation'])
