# (1468) c158tg 読む線：線路の財の道を量と年で分ける（生を読むだけ）
# 使い方: python tg_read.py <生のフォルダ> <出力のフォルダ> <種の始め> <種の終わり> [札]
import sys, os, csv, collections, re
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
tag = sys.argv[5] if len(sys.argv) > 5 else 'base'
RAIL, LOCO = '線路', '機関車'
SRC = os.environ.get('POB_SRC', 'C:/Users/dirge/Documents/PriceOfBread/PriceOfBread.SimCore')
def coef_arr(name):
    for fn in os.listdir(SRC):
        if fn.startswith('Coefficients') and fn.endswith('.cs'):
            t = open(os.path.join(SRC, fn), 'rb').read().decode('utf-8-sig')
            m = re.search(r'\b' + name + r'\s*=\s*\[([^\]]*)\]', t)
            if m: return [float(x) for x in m.group(1).split(',')]
            m = re.search(r'\b' + name + r'\s*=\s*([0-9.eE+-]+)\s*;', t)
            if m: return float(m.group(1))
    raise SystemExit('係数が無い ' + name)
H, RL, RCF, CAPU = coef_arr('TerrainHorseCost'), coef_arr('TerrainRailCost'), coef_arr('RailCostFraction'), coef_arr('TransportCapPerUnit')
WMAJ, WMIN = coef_arr('TerrainWaterMajorCost'), coef_arr('TerrainWaterMinorCost')
def disc_mult(ti):   # 割引＝鉄道の分の運賃×(馬の費用÷鉄道の費用−1)（InstrumentsTransport.cs:590 と BilateralMarket.cs:434〜:443 の式から）
    h, rl = H[ti], RL[ti] * RCF
    if ti == 1 and WMAJ > 0: h, rl = WMAJ, WMAJ * RCF
    if ti == 2 and WMIN > 0: h, rl = WMIN, WMIN * RCF
    return h / rl - 1.0
def rows(name, s):
    p = os.path.join(raw, f'{name}_s{s}.tsv')
    if not os.path.exists(p): return
    with open(p, encoding='utf-8-sig', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); hd = next(rd); ix = {k: i for i, k in enumerate(hd)}
        for r in rd:
            if len(r) == len(hd): yield r, ix
def fl(x):
    try:
        v = float(x); return v if v == v else 0.0
    except ValueError: return 0.0
ns = s1 - s0 + 1
TR = collections.defaultdict(lambda: collections.defaultdict(float))    # (year,flag) -> 量
GD = collections.defaultdict(lambda: collections.defaultdict(float))    # (year,flag,good)
RC = collections.defaultdict(lambda: collections.defaultdict(float))    # (year,flag,recipe)
NAT = collections.defaultdict(lambda: collections.defaultdict(float))   # (nation) 未発見の年だけ
OPEN = collections.defaultdict(float); SEEDW = collections.defaultdict(lambda: collections.defaultdict(float))
discYear = collections.defaultdict(list)
missing = 0
for s in range(s0, s1 + 1):
    flag = {}
    for r, ix in rows('trnation', s):
        y = int(r[ix['year']]); n = r[ix['nation']]; f = int(fl(r[ix['railGateFlag']]))
        flag[(n, y)] = f
        a = TR[(y, f)]; a['landFreightPaid'] += fl(r[ix['freightPaidLandPartGoldPerYear']]); a['nations'] += 1
    first = {}
    for (n, y), f in flag.items():
        if f and (n not in first or y < first[n]): first[n] = y
    for n, y in first.items(): discYear[n].append(y)
    for r, ix in rows('trrail', s):
        y = int(r[ix['year']]); n = r[ix['nation']]
        f = flag.get((n, y))
        if f is None: missing += 1; f = 9
        a = TR[(y, f)]; t = fl(r[ix['railTrackEnd']]); phi = fl(r[ix['phiEnd']]); ti = int(fl(r[ix['terrainCode']]))
        b = fl(r[ix['boughtCapPerYear']]); pg = fl(r[ix['procureGotUnitsPerYear']])
        ng = fl(r[ix['natGotPhiLow']]) + fl(r[ix['natGotPhiMid']]) + fl(r[ix['natGotPhiHigh']])
        ins = fl(r[ix['railFreightInsGoldPerYear']]); paid = fl(r[ix['railFreightPaidGoldPerYear']])
        a['track'] += t; a['boughtCap'] += b; a['laid'] += fl(r[ix['laidCapTimesTerrainPerYear']]); a['procGot'] += pg; a['natGot'] += ng
        a['decay'] += fl(r[ix['decayLossPerYear']]); a['war'] += fl(r[ix['warLossPerYear']])
        a['regs'] += 1; a['regTrack'] += t > 0; a['phiPos'] += phi > 0; a['phiHalf'] += phi >= 0.5; a['phiSum'] += phi
        a['ins'] += ins; a['paid'] += paid; a['paidForeign'] += fl(r[ix['railFreightForeignPaidGoldPerYear']]); a['discount'] += ins * disc_mult(ti)
        SEEDW[s][y] += t
        if f == 0:
            x = NAT[n]; x['boughtCap'] += b; x['discount'] += ins * disc_mult(ti); x['paid'] += paid
            if y in (1820, 1825, 1840): x['track%d' % y] += t
    prevStock = {}
    for r, ix in rows('nationgood', s):
        g = r[ix['good']]
        if g != RAIL and g != LOCO: continue
        y = int(r[ix['year']]); n = r[ix['nation']]; f = flag.get((n, y), 9)
        a = GD[(y, f, g)]; p = fl(r[ix['producedQty']]); st = fl(r[ix['stockQty']]); im = fl(r[ix['crossImportQty']])
        a['produced'] += p; a['demand'] += fl(r[ix['demandQty']]); a['stock'] += st; a['impQty'] += im; a['expQty'] += fl(r[ix['crossExportQty']])
        a['nProd'] += p > 1e-9; a['nImp'] += im > 1e-9; a['rows'] += 1
        ps = prevStock.get((n, g)); draw = max(0.0, ps - st) if ps is not None else 0.0; prevStock[(n, g)] = st
        a['stockDraw'] += draw
        if f == 0:
            x = NAT[n]; k = 'rail' if g == RAIL else 'loco'
            x[k + 'Prod'] += p; x[k + 'Imp'] += im; x[k + 'Draw'] += draw
    for r, ix in rows('recipeout', s):
        if r[ix['good']] != RAIL: continue
        y = int(r[ix['year']]); n = r[ix['nation']]; f = flag.get((n, y), 9)
        a = RC[(y, f, r[ix['recipe']])]; o = fl(r[ix['outputSum']]); a['out'] += o; a['producers'] += fl(r[ix['producers']]); a['nNat'] += o > 1e-9; a['cap'] += fl(r[ix['capacitySum']])
    for r, ix in rows('pxgoods', s):
        if r[ix['time']] != 'w0': continue
        g = r[ix['goodName']]
        if g == RAIL or g == LOCO: OPEN[(g, 'stock')] += fl(r[ix['stockQty']]); OPEN[(g, 'nations')] += 1; OPEN[(g, 'prod')] += fl(r[ix['lastProducedQty']])
def dump(name, d, keyn):
    cols = sorted({c for v in d.values() for c in v})
    with open(os.path.join(out, f'q_{name}_{tag}.tsv'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\t'.join(keyn + cols) + '\n')
        for k in sorted(d, key=lambda z: tuple(str(q) for q in (z if isinstance(z, tuple) else (z,)))):
            kk = k if isinstance(k, tuple) else (k,)
            f.write('\t'.join([str(q) for q in kk] + ['%.6g' % (d[k].get(c, 0.0) / ns) for c in cols]) + '\n')
dump('track', TR, ['year', 'ownDiscFlag']); dump('goods', GD, ['year', 'ownDiscFlag', 'good']); dump('recipe', RC, ['year', 'ownDiscFlag', 'recipe']); dump('nation_undisc', NAT, ['nation'])
with open(os.path.join(out, f'summary_{tag}.txt'), 'w', encoding='utf-8', newline='\n') as f:
    P = lambda *a: f.write(' '.join(str(x) for x in a) + '\n')
    P(f'# (1468) tg_read.py 生={raw} 種={s0}..{s1} 値は種の平均（1 種あたり）・ownDiscFlag＝trnation_s の railGateFlag（自国の発見）・9＝trnation に行が無い（{missing} 行）')
    P('# 開幕の在庫（pxgoods w0・種の平均）'); 
    for g in (RAIL, LOCO): P(g, 'stock=%.6g' % (OPEN[(g, 'stock')] / ns), 'nations=%.4g' % (OPEN[(g, 'nations')] / ns), 'lastProduced=%.6g' % (OPEN[(g, 'prod')] / ns), '×CapPerUnit=%.6g' % (OPEN[(g, 'stock')] / ns * CAPU))
    P('# 世界の線路（年・未発見 f0／発見 f1）：track・boughtCap・decay・war・φ＞0 の州・φ≧0.5 の州・φ の平均・鉄道の分の運賃 ins・割引・払った鉄道の運賃 paid・陸の運賃')
    P('year\ttrack0\ttrack1\tbought0\tbought1\tdecay0\tdecay1\twar0\twar1\tphiPos0\tphiHalf0\tphiMean0\tins0\tdiscount0\tpaid0\tlandFreight0\tins1\tdiscount1\tpaid1\tnat0\tnat1')
    ys = sorted({y for (y, _) in TR})
    for y in ys:
        if not (y <= 1850 and (y % 5 == 0 or y < 1790) or y % 10 == 0 or y == 1913): continue
        a, b = TR.get((y, 0), {}), TR.get((y, 1), {}); g = lambda d, k: d.get(k, 0.0) / ns
        P('\t'.join([str(y)] + ['%.4g' % v for v in (g(a, 'track'), g(b, 'track'), g(a, 'boughtCap'), g(b, 'boughtCap'), g(a, 'decay'), g(b, 'decay'), g(a, 'war'), g(b, 'war'), g(a, 'phiPos'), g(a, 'phiHalf'), (a.get('phiSum', 0) / a['regs'] if a.get('regs') else 0), g(a, 'ins'), g(a, 'discount'), g(a, 'paid'), g(a, 'landFreightPaid'), g(b, 'ins'), g(b, 'discount'), g(b, 'paid'), g(a, 'nations'), g(b, 'nations'))]))
    P('# 財（年・f0／f1）：線路の produced・作る国の数・stock・stockDraw（前の年からの在庫の減り）・impQty ／ 機関車の同じ列')
    P('year\tf\trailProd\trailNProd\trailStock\trailDraw\trailImp\trailDemand\tlocoProd\tlocoNProd\tlocoStock\tlocoDraw\tlocoImp\tlocoNImp')
    for y in ys:
        if not (y <= 1850 and y % 5 == 0 or y % 20 == 0 or y == 1913 or y == 1790): continue
        for fg in (0, 1):
            a, b = GD.get((y, fg, RAIL), {}), GD.get((y, fg, LOCO), {}); g = lambda d, k: d.get(k, 0.0) / ns
            P('\t'.join([str(y), str(fg)] + ['%.4g' % v for v in (g(a, 'produced'), g(a, 'nProd'), g(a, 'stock'), g(a, 'stockDraw'), g(a, 'impQty'), g(a, 'demand'), g(b, 'produced'), g(b, 'nProd'), g(b, 'stock'), g(b, 'stockDraw'), g(b, 'impQty'), g(b, 'nImp'))]))
    P('# 線路のレシピ（年・f・レシピ）：out・作る国の数')
    for (y, fg, rc) in sorted(RC):
        if y in (1790, 1800, 1810, 1820, 1825, 1830, 1840, 1860, 1880, 1913): P(y, fg, rc, 'out=%.4g' % (RC[(y, fg, rc)]['out'] / ns), 'nNat=%.3g' % (RC[(y, fg, rc)]['nNat'] / ns), 'cap=%.4g' % (RC[(y, fg, rc)]['cap'] / ns))
    P('# 期間の和（1 種あたり）')
    for (ya, yb) in ((1784, 1809), (1810, 1840), (1841, 1913), (1784, 1950)):
        for fg in (0, 1):
            t = collections.defaultdict(float)
            for y in range(ya, yb + 1):
                for k, v in TR.get((y, fg), {}).items(): t[k] += v / ns
                for gname, pre in ((RAIL, 'rail'), (LOCO, 'loco')):
                    for k, v in GD.get((y, fg, gname), {}).items(): t[pre + '_' + k] += v / ns
            P(f'{ya}-{yb} f{fg}', ' '.join(f'{k}=%.5g' % t[k] for k in ('boughtCap', 'laid', 'procGot', 'natGot', 'decay', 'war', 'ins', 'discount', 'paid', 'paidForeign', 'landFreightPaid', 'rail_produced', 'rail_stockDraw', 'rail_impQty', 'rail_expQty', 'loco_produced', 'loco_stockDraw', 'loco_impQty', 'loco_expQty')))
    P('# 種ごとの世界の線路の和'); P('seed\t' + '\t'.join(str(y) for y in (1800, 1810, 1815, 1820, 1825, 1835, 1850, 1880, 1913, 1950)))
    for s in sorted(SEEDW): P(str(s) + '\t' + '\t'.join('%.4g' % SEEDW[s].get(y, 0) for y in (1800, 1810, 1815, 1820, 1825, 1835, 1850, 1880, 1913, 1950)))
    P('# 機関車の自国の発見の最初の年（trnation の flag が最初に 1 の年）：国・種の数・最小・中央・最大（上位 14）')
    for n, v in sorted(discYear.items(), key=lambda z: sorted(z[1])[len(z[1]) // 2])[:14]: v = sorted(v); P(n, len(v), v[0], v[len(v) // 2], v[-1])
    P('# 未発見の年の国ごとの和（1 種あたり・boughtCap の上位 14）')
    for n, x in sorted(NAT.items(), key=lambda z: -z[1].get('boughtCap', 0))[:14]:
        P(n, ' '.join(f'{k}=%.4g' % (x.get(k, 0) / ns) for k in ('boughtCap', 'track1820', 'track1825', 'track1840', 'railProd', 'railDraw', 'railImp', 'locoProd', 'locoDraw', 'locoImp', 'discount', 'paid')))
print('done', tag)
