# (1614) c186vb 頭の読み（腕なし・予言の材料）：建設と工場の席と資本家の層を 10 年ごとに種の中央と範囲で並べる。
# 世界の和（全ての国）。読む表＝class_s（年の頭の全国の断面 q{4(Y-1783)-1}）・consf_s（同じ四半期・home と Colonial の和）・
#   fslot_s（年の最初の四半期の州の断面）・nation_s（realGdpPerYear・年の最初の四半期＝gdpgrow.py と同じ）・clsflow_s（資本家の流れ・年の頭の断面）。
# 埋まり o＝ΣheadsSum÷ΣscaleSum（旗 FactorySlots 1 の頭数＝注入された人数＝席×稼働＝席の単位）。国営の割合＝ΣbuiltScaleSum÷ΣscaleSum。
# 紙の台本（合流が M と S11 にそのまま掛ける）：base=<基線の ins> [arm=<腕の ins>] を渡すと、両側の中央と範囲と、腕÷基線の中央を並べる。
#   一次の届き（基線の生だけで数える＝腕の前の上界の読み）：keepDesired＝Σ(州の望み×州の o)÷Σ州の望み（望みを o 倍にした時に残る割合・州の四半期の断面）、
#   builtOverDesired＝Σ建った束÷(3×Σ州の望みの月平均)（今の建設が望みの何割か＝予算で縛られた割合の裏）。門は読まない（門は機構の試験だけ）＝全て記録。
# 使い方: python -I -X utf8 head_read.py base=<ins> [arm=<ins>] <種の起点> <種の終わり> [年の列 1790,1800,...]
#   （互換：最初の引数が = を含まなければ base とみなす）
import sys, csv, statistics
kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
pos = [a for a in sys.argv[1:] if '=' not in a]
if 'base' not in kw: kw['base'] = pos.pop(0)
sb, se = int(pos[0]), int(pos[1])
years = [int(y) for y in pos[2].split(',')] if len(pos) > 2 else list(range(1790, 1951, 10))
FLOW = ['birthsK', 'deathsK', 'moveInK', 'moveOutK', 'promoOutK', 'riseOutK', 'fallOutK', 'midFallOutK', 'migrationInK', 'migrationOutK', 'deathsFamineK', 'draftOutK']
def rows(p):
    import os
    if not os.path.exists(p): return   # S11 の生は consf_s・clsflow_s を持たない＝その列は nan
    with open(p, encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')
def fl(x):
    try: v = float(x)
    except (TypeError, ValueError): return 0.0
    return v if v == v else 0.0
def seed(ins, s):
    out = {y: {} for y in years}
    qy = {4 * (y - 1783) - 1: y for y in years}
    for r in rows(f'{ins}/class_s{s}.tsv'):
        t = r['time']
        if not t.startswith('q') or int(t[1:]) not in qy or r['className'] != '資本家': continue
        d = out[qy[int(t[1:])]]
        d['capK'] = d.get('capK', 0) + fl(r['sizeK']); d['capSav'] = d.get('capSav', 0) + fl(r['savingsStock']); d['capEarn'] = d.get('capEarn', 0) + fl(r['earnedPerMonth'])
    for r in rows(f'{ins}/consf_s{s}.tsv'):
        q = int(r['quarter'])
        if q not in qy: continue
        d = out[qy[q]]
        for k in ('desiredMoneySum', 'budgetMoneySum', 'plannedMoneySum'): d[k] = d.get(k, 0) + fl(r[k])
    fq = {}
    for r in rows(f'{ins}/fslot_s{s}.tsv'):
        y = int(r['year'])
        if y not in out: continue
        fq.setdefault(y, r['quarter'])
        if r['quarter'] != fq[y]: continue
        d = out[y]
        for k in ('scaleSum', 'builtScaleSum', 'headsSum', 'factoryLayerSize', 'desiredUnitsMean', 'builtUnits'): d[k] = d.get(k, 0) + fl(r[k])
        sc = fl(r['scaleSum']); orr = fl(r['headsSum']) / sc if sc > 0 else 1.0
        d['dO'] = d.get('dO', 0) + fl(r['desiredUnitsMean']) * orr
    nq = {}
    for r in rows(f'{ins}/nation_s{s}.tsv'):
        y = int(r['year'])
        if y not in out: continue
        nq.setdefault(y, r['quarter'])
        if r['quarter'] != nq[y]: continue
        out[y]['gdp'] = out[y].get('gdp', 0) + fl(r['realGdpPerYear'])
    for r in rows(f'{ins}/clsflow_s{s}.tsv'):
        q = int(r['quarter'])
        if q not in qy or r['className'] != '資本家': continue
        d = out[qy[q]]
        for k in FLOW: d['f_' + k] = d.get('f_' + k, 0) + fl(r.get(k))
    for y, d in out.items():
        S = d.get('scaleSum', 0); L = d.get('factoryLayerSize', 0); K = d.get('capK', 0)
        d['o'] = d.get('headsSum', 0) / S if S > 0 else float('nan')
        d['stateShare'] = d.get('builtScaleSum', 0) / S if S > 0 else float('nan')
        d['seatPerLayer'] = S / L if L > 0 else float('nan')
        d['headPerLayer'] = d.get('headsSum', 0) / L if L > 0 else float('nan')
        d['seatPerCapK'] = S / K if K > 0 else float('nan')
        dd = d.get('desiredUnitsMean', 0)
        d['keepDesired'] = d.get('dO', 0) / dd if dd > 0 else float('nan')
        d['builtOverDesired'] = d.get('builtUnits', 0) / (3 * dd) if dd > 0 else float('nan')
        d['plannedOverDesired'] = d.get('plannedMoneySum', 0) / d['desiredMoneySum'] if d.get('desiredMoneySum', 0) > 0 else float('nan')
    return out
seeds = list(range(sb, se + 1))
sides = [k for k in ('base', 'arm') if k in kw]
per = {k: {s: seed(kw[k], s) for s in seeds} for k in sides}
keys = ['capK', 'capSav', 'capEarn', 'desiredMoneySum', 'budgetMoneySum', 'plannedMoneySum', 'plannedOverDesired', 'scaleSum', 'headsSum', 'factoryLayerSize', 'o', 'stateShare', 'seatPerLayer', 'headPerLayer', 'seatPerCapK', 'keepDesired', 'builtOverDesired', 'gdp'] + ['f_' + k for k in FLOW]
def g(v):
    return f'{v:.4g}'
def med(side, k, y):
    vs = [per[side][s][y].get(k, float('nan')) for s in seeds]; return [v for v in vs if v == v]
print('side	key	' + '	'.join(str(y) for y in years))
for side in sides:
    for k in keys:
        cells = []
        for y in years:
            vs = med(side, k, y)
            cells.append(f'{g(statistics.median(vs))} [{g(min(vs))},{g(max(vs))}]' if vs else 'nan')
        print(side + '	' + k + '	' + '	'.join(cells))
if len(sides) == 2:
    for k in keys:
        cells = []
        for y in years:
            rs = []
            for s in seeds:
                a, b0 = per['arm'][s][y].get(k, float('nan')), per['base'][s][y].get(k, float('nan'))
                if a == a and b0 == b0 and b0 != 0: rs.append(a / b0)
            cells.append(g(statistics.median(rs)) if rs else 'nan')
        print('arm/base	' + k + '	' + '	'.join(cells))
