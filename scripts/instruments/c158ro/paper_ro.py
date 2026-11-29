# (1466) c158ro 紙の台本：旗 0（保守＝InfraMaintRate×工業化度）と案 A（運行＝RailTrack×TransportDecay×機関車の発見）の
# 鉄道の石炭と運行要員の需要の量を、基線の生（計器つき 10 種）から並べる。エンジンの関数は呼ばない。
# 使い方: python paper_ro.py <生のフォルダ> > out.txt
# 近似：旧は予算の縮み（maintBudget/maintCostPerUnit）を入れない上界・cons の工業化度は Industrialization（OldVintageCapital を含まない）・cons は 9 国。
import sys, csv, os, statistics as st
from collections import defaultdict
RAW = sys.argv[1]
SEEDS = range(1, 11)
IMR, TD, RCR, MAR, MLR = 0.4, 0.02, 0.22, 0.4, 0.3   # Coefficients の既定（InfraMaintRate・TransportDecay・RailCoalRate・MaintAdvLaborRate・MaintLaborRate）
YEARS = [1800, 1820, 1830, 1840, 1850, 1870, 1890, 1913, 1938]
NAT5 = ['イギリス', 'プロイセン', 'アメリカ', 'ロシア', '日本']
csv.field_size_limit(10**9)
def rows(name, s):
    p = os.path.join(RAW, f'{name}_s{s}.tsv')
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        ix = {k: i for i, k in enumerate(h)}
        for row in r: yield ix, row
def fl(x):
    try: return float(x)
    except: return float('nan')
out = defaultdict(list)   # key -> list over seeds
for s in SEEDS:
    first = {}                   # nation -> 機関車の knownFlag が最初に 1 の年（engineer_s は 2 年おきの行＝前へ埋める）
    for ix, r in rows('engineer', s):
        if r[ix['kind']] == 'T' and r[ix['row']] == '機関車' and r[ix['knownFlag']] == '1':
            n = r[ix['nation']]; y = int(r[ix['year']]); first[n] = min(first.get(n, 9999), y)
    class K(dict):
        def __missing__(self, k): return 1 if k[1] >= first.get(k[0], 9999) else 0
    known = K()
    track = {}                   # (year, nation, region) -> railTrackEnd
    for ix, r in rows('trrail', s):
        track[(int(r[ix['year']]), r[ix['nation']], r[ix['region']])] = fl(r[ix['railTrackEnd']])
    ind = {}; lastq = {}         # 9 国の州の工業化度（その年の最後の四半期）
    for ix, r in rows('cons', s):
        if r[ix['activeFlag']] != '1': continue
        y = int(r[ix['year']]); q = int(r[ix['quarter']]); k = (y, r[ix['nation']], r[ix['region']])
        if q >= lastq.get(k, -1): lastq[k] = q; ind[k] = fl(r[ix['industrializationIndex']])
    mind = {}; lq = {}           # (year, nation) -> 人口で重みを付けた工業化度の平均（score_s・TotalIndustrialization・その年の最後の四半期）
    for ix, r in rows('score', s):
        y = int(r[ix['year']]); q = int(r[ix['quarter']]); k = (y, r[ix['nation']])
        if q >= lq.get(k, -1): lq[k] = q; mind[k] = fl(r[ix['meanIndustrialization']])
    nreg = defaultdict(int)      # (year, nation) -> 州の数（trrail の行）
    for (yy, n, rg) in track: nreg[(yy, n)] += 1
    for (y, n), m in list(mind.items()):
        ind[(y, n, '*score')] = m * nreg[(y, n)] if m == m else float('nan')   # 近似：Σ工業化度≒平均×州の数（人口の重みと州の数の差は〈推〉）
    dem = defaultdict(float)     # (year, nation, good) -> demandQty（年の終わりの月）
    for ix, r in rows('nationgood', s):
        g = r[ix['good']]
        if g in ('石炭', '高度労働力', '労働力'): dem[(int(r[ix['year']]), r[ix['nation']], g)] = fl(r[ix['demandQty']])
    for y in YEARS:
        newAll = newUnk = trAll = trUnk = 0.0
        for (yy, n, rg), t in track.items():
            if yy != y or not (t == t): continue
            trAll += t
            if known[(n, y)]: newAll += TD * t
            else: trUnk += t
        old9 = new9 = 0.0; noRailInd = 0; noRailOld = 0.0; indRegions = 0
        oldS = newS = 0.0
        for (yy, n, rg), I in ind.items():
            if yy != y or rg != '*score' or not (I == I): continue
            oldS += IMR * I
            newS += TD * sum(v for (y2, n2, r2), v in track.items() if y2 == y and n2 == n and v == v) * known[(n, y)]
        out[('W', y, 'oldScore_ub')].append(oldS); out[('W', y, 'newScore')].append(newS)
        for (yy, n, rg), I in ind.items():
            if yy != y or rg == '*score' or not (I == I): continue
            m = IMR * I; old9 += m
            t = track.get((y, n, rg), 0.0); t = t if t == t else 0.0
            new9 += TD * t * known[(n, y)]
            if I > 0: indRegions += 1
            if I > 0 and t <= 0: noRailInd += 1; noRailOld += m
        coalW = sum(v for (yy, n, g), v in dem.items() if yy == y and g == '石炭')
        advW = sum(v for (yy, n, g), v in dem.items() if yy == y and g == '高度労働力')
        out[('W', y, 'trackAll')].append(trAll); out[('W', y, 'trackUnkShare')].append(trUnk / trAll if trAll > 0 else float('nan'))
        out[('W', y, 'coalNewAll')].append(RCR * newAll); out[('W', y, 'advNewAll')].append(MAR * newAll)
        out[('W', y, 'coalOld9_ub')].append(None)  # 旧の石炭は門（自国の発見）つき＝下で国ごとに
        out[('W', y, 'coalDemWorld')].append(coalW); out[('W', y, 'advDemWorld')].append(advW)
        out[('W', y, 'old9_maintUnits_ub')].append(old9); out[('W', y, 'new9_opsUnits')].append(new9)
        out[('W', y, 'indRegions9')].append(indRegions); out[('W', y, 'noRailIndRegions9')].append(noRailInd); out[('W', y, 'noRailOldMaintUnits9_ub')].append(noRailOld)
        for n in NAT5:
            I = ind.get((y, n, '*score'), float('nan'))
            t = sum(v for (yy, nn, rg), v in track.items() if yy == y and nn == n and v == v)
            k = known[(n, y)]
            out[(n, y, 'known')].append(k)
            out[(n, y, 'coalOld_ub')].append(RCR * IMR * I * k); out[(n, y, 'coalNew')].append(RCR * TD * t * k)
            out[(n, y, 'advOld_ub')].append(MAR * IMR * I); out[(n, y, 'advNew')].append(MAR * TD * t * k)
            out[(n, y, 'labOld_ub')].append(MLR * IMR * I); out[(n, y, 'labNew')].append(MLR * TD * t * k)
            out[(n, y, 'coalDem')].append(dem.get((y, n, '石炭'), float('nan'))); out[(n, y, 'advDem')].append(dem.get((y, n, '高度労働力'), float('nan')))
    print(f'# seed {s} done', file=sys.stderr)
def dv(a, b): return a / b if b and b == b else float('nan')
def med(v):
    v = [x for x in v if x is not None and x == x]
    return st.median(v) if v else float('nan')
print('# 世界（61 国・10 種の中央）：線路の和・未発見の国の線路の割合・案 A の石炭と技師の需要（月）・世界の石炭と技師の需要（月・nationgood）')
print('year\ttrackAll\ttrackUnkShare\tcoalNewAll\tadvNewAll\tcoalDemWorld\tadvDemWorld\tcoalNewShare\tadvNewShare')
for y in YEARS:
    g = lambda k: med(out[('W', y, k)])
    print(f"{y}\t{g('trackAll'):.4g}\t{g('trackUnkShare'):.3f}\t{g('coalNewAll'):.4g}\t{g('advNewAll'):.4g}\t{g('coalDemWorld'):.4g}\t{g('advDemWorld'):.4g}\t{dv(g('coalNewAll'), g('coalDemWorld')):.4f}\t{dv(g('advNewAll'), g('advDemWorld')):.4f}")
print('# 9 国（cons_s は 1823 年まで＝1800・1820 の行だけ読める）：旧の保守の量（上界＝予算の縮みなし）と案 A の運行の量（月・単位＝財の量）・工業化度＞0 の州の数・そのうち線路 0 の州の数と旧の保守の量')
print('year\told9_maint_ub\tnew9_ops\tratio\tindRegions\tnoRailInd\tnoRailOld_ub')
for y in YEARS:
    g = lambda k: med(out[('W', y, k)])
    print(f"{y}\t{g('old9_maintUnits_ub'):.4g}\t{g('new9_opsUnits'):.4g}\t{dv(g('new9_opsUnits'), g('old9_maintUnits_ub')):.4f}\t{g('indRegions9'):.0f}\t{g('noRailIndRegions9'):.0f}\t{g('noRailOldMaintUnits9_ub'):.4g}")
print('# score_s の国（計器の国）：旧の保守の量の近似（0.4×人口の重みの平均の工業化度×州の数・予算の縮みなし＝上界）と案 A の運行の量（0.02×線路×機関車の発見）')
print('year	oldScore_ub	newScore	ratio')
for y in YEARS:
    g = lambda k: med(out[('W', y, k)])
    print(f"{y}	{g('oldScore_ub'):.4g}	{g('newScore'):.4g}	{dv(g('newScore'), g('oldScore_ub')):.2f}")
print('# 国×年（10 種の中央）：旧（上界）と案 A の鉄道の石炭・技師・労働者の需要（月）・その国の石炭と技師の需要の全体・機関車の発見の種の数')
print('nation\tyear\tknownSeeds\tcoalOld_ub\tcoalNew\tcoalDem\tadvOld_ub\tadvNew\tadvDem\tlabOld_ub\tlabNew')
for n in NAT5:
    for y in (1850, 1870, 1913):
        g = lambda k: med(out[(n, y, k)])
        print(f"{n}\t{y}\t{sum(out[(n, y, 'known')])}\t{g('coalOld_ub'):.4g}\t{g('coalNew'):.4g}\t{g('coalDem'):.4g}\t{g('advOld_ub'):.4g}\t{g('advNew'):.4g}\t{g('advDem'):.4g}\t{g('labOld_ub'):.4g}\t{g('labNew'):.4g}")
