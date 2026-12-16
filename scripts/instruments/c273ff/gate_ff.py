# (1935) c273ff 食の線 F の世界の門と止める線の紙の台本（合流が M と S11 にそのまま掛ける）。事前登録 measurements/m1935_20261216_prereg_ff.txt。
# 使い方：python -I -X utf8 gate_ff.py <基線の計器の出力> <腕の計器の出力> <種の起点> [種の数 10]
#   M  ＝ gate_ff.py D:/PoB_work/keep_1934/base_ins <M の ins> 1
#   S11＝ gate_ff.py E:/PoB_work/keep_1926/a11 <S11 の出力> 11   （基線の S11 は m1926 の物＝この回の検診の前の a11）
# 腕に f2c_s が無い（基線の木・旧の規則）時は、階級の量を spend の区間 8（四半期 400〜末の平均）から読む＝旧の規則で門が落ちるかの確かめ用。
# 種ごとに 腕÷基線 を同じ種で比べる。門は 8/10 種（種の数×0.8 以上）。結果は〈門〉〈止める線〉〈記録〉の 3 段で出す。
import sys, os, math, csv
from collections import defaultdict

base, arm = sys.argv[1], sys.argv[2]
s0 = int(sys.argv[3]); ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
SEEDS = list(range(s0, s0 + ns)); NEED = math.ceil(0.8 * ns)
NAT = ['イギリス', 'フランス', 'ロシア', '清']
STAPLE = ['パン', '米', '野菜', 'ジャガイモ', 'トウモロコシ']
MEAT = ['加工肉', '干物', '缶詰']
FOOD = STAPLE + MEAT
UPPER = {'資本家', '貴族'}; LOWER = {'農民', '工場労働者'}
Y = '1900'


def rows(path):
    if not os.path.exists(path):
        return
    with open(path, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        for x in r:
            yield dict(zip(h, x))


def fl(x, d=None):
    try:
        v = float(x)
        return v if math.isfinite(v) else d
    except (ValueError, TypeError):
        return d


def spearman(xs, ys):
    n = len(xs)
    if n < 3:
        return None
    def rank(v):
        o = sorted(range(n), key=lambda i: v[i]); r = [0.0] * n
        for k, i in enumerate(o):
            r[i] = k
        return r
    rx, ry = rank(xs), rank(ys)
    return 1 - 6 * sum((a - b) ** 2 for a, b in zip(rx, ry)) / (n * (n * n - 1))


def classes(d, s):
    """国→階級→{popK, mkt[財], sub, spend, L, P, cNow, nonfinite}（1900 年の第 4 四半期）。f2c_s が無ければ spend の区間 8。"""
    out = defaultdict(dict); src = 'f2c'; nonfin = 0
    p = os.path.join(d, f'f2c_s{s}.tsv')
    if os.path.exists(p):
        for x in rows(p):
            if x['year'] != Y or x['q'] != '3' or x['nation'] not in NAT:
                continue
            for k, v in x.items():
                if k not in ('year', 'q', 'nation', 'className', 'classId') and fl(v) is None:
                    nonfin += 1
            pk = fl(x['popK'], 0.0)
            if pk <= 0:
                continue
            out[x['nation']][x['className']] = dict(popK=pk, mkt={g: fl(x['qty_' + g], 0.0) for g in FOOD}, sub=fl(x['subQty'], 0.0),
                                                     spend=fl(x['foodSpend'], 0.0) + fl(x['subValue'], 0.0), L=fl(x['flowBudget'], 0.0),
                                                     inc=fl(x['flowBudget'], 0.0) + fl(x['subValue'], 0.0), P=fl(x['pW'], 0.0) / pk, cNow=fl(x['cNowW'], 0.0) / pk)
        return out, src, nonfin
    src = 'spend8'
    p = os.path.join(d, f'spend_s{s}.tsv')
    tmp = defaultdict(lambda: defaultdict(dict))
    for x in rows(p):
        if x['bucket'] != '8' or x['nation'] not in NAT:
            continue
        if x['kind'] == 'class':
            tmp[x['nation']][x['className']]['class'] = (fl(x['payPerMonth'], 0.0), fl(x['qtyPerMonth'], 0.0))
        elif x['kind'] == 'good' and x['slotName'] in FOOD:
            tmp[x['nation']][x['className']][x['slotName']] = (fl(x['payPerMonth'], 0.0), fl(x['qtyPerMonth'], 0.0))
    NST = 1.10
    for n, cs in tmp.items():
        for c, g in cs.items():
            if 'class' not in g or g['class'][1] <= 0:
                continue
            L, pk = g['class']
            mkt = {k: (g[k][1] if k in g else 0.0) for k in FOOD}
            px = [g[k][0] / g[k][1] for k in STAPLE if k in g and g[k][1] > 0]
            cr = min(px) if px else 0.0
            sub = max(0.0, NST * pk - sum(mkt[k] for k in STAPLE))
            fs = sum(g[k][0] for k in FOOD if k in g)
            out[n][c] = dict(popK=pk, mkt=mkt, sub=sub, spend=fs + sub * cr, L=L, inc=L + sub * cr, P=(L + sub * cr) / (NST * pk), cNow=0.0)
    return out, src, nonfin


def meat_share(c):
    t = sum(c['mkt'].values()) + c['sub']
    return sum(c['mkt'][g] for g in MEAT) / t if t > 0 else 0.0


def bread_share(c):
    t = sum(c['mkt'].values()) + c['sub']
    return c['mkt']['パン'] / t if t > 0 else 0.0


def wavg(cs, f):
    w = sum(c['popK'] for c in cs)
    return sum(f(c) * c['popK'] for c in cs) / w if w > 0 else None


def nationgood(d, s):
    out = defaultdict(dict)
    for x in rows(os.path.join(d, f'nationgood_s{s}.tsv')):
        out[(x['year'], x['nation'], x['good'])] = x
    return out


def world_sum(ng, year, good, col):
    return sum(fl(x[col], 0.0) for (y, n, g), x in ng.items() if y == year and g == good)


def region_tab(d, s):
    """(year)→[popK の和, FoodFill＜0.9 の人口]・1900 年の最後の四半期の州の人口。"""
    pop = defaultdict(float); hung = defaultdict(float); lastq = {}
    for x in rows(os.path.join(d, f'region_s{s}.tsv')):
        y = x['year']; q = int(x['quarter'])
        if y not in ('1850', '1900'):
            continue
        if lastq.get(y, -1) < q:
            lastq[y] = q; pop[y] = 0.0; hung[y] = 0.0
        if q != lastq[y]:
            continue
        k = fl(x['populationK'], 0.0); ff = fl(x['foodFillShare'], 1.0)
        pop[y] += k
        if ff < 0.9:
            hung[y] += k
    return pop, hung


def foodfill(d, s):
    acc = defaultdict(lambda: [0.0, 0.0])
    for x in rows(os.path.join(d, f'satneeds_s{s}.tsv')):
        if x['year'] in ('1850', '1900'):
            k = fl(x['popK'], 0.0); f = fl(x['foodFillLastMonth'])
            if f is not None:
                acc[x['year']][0] += k * f; acc[x['year']][1] += k
    return {y: a[0] / a[1] for y, a in acc.items() if a[1] > 0}


def owned(d, s):
    """(追記 3) 国×年（1790・1900）→その年の最後の四半期に持つ州の数（region_s の populationK＞0 の行）。"""
    last = {}; cnt = defaultdict(int)
    rs = [x for x in rows(os.path.join(d, f'region_s{s}.tsv')) if x['year'] in ('1790', '1900')]
    for x in rs:
        last[x['year']] = max(last.get(x['year'], -1), int(x['quarter']))
    for x in rs:
        if int(x['quarter']) == last[x['year']] and fl(x['populationK'], 0.0) > 0:
            cnt[(x['nation'], x['year'])] += 1
    return cnt


def producers(d, s, use_prodcap=True):
    """財→1900 年の作り手の数（prodcap の州×製法の行で産出が正・無ければ recipeout の producers の和）と、国×肉 3 財の 1790 年と 1900 年の数。"""
    tot = defaultdict(float); nat = defaultdict(lambda: [0.0, 0.0]); src = 'prodcap'; own = set()
    p = os.path.join(d, f'prodcap_s{s}.tsv')
    goods = set(FOOD + ['麦', '小麦粉'])
    if use_prodcap and os.path.exists(p):
        for x in rows(p):
            if x['year'] not in ('1790', '1900') or int(x['q']) % 4 != 3:   # (追記 3) prodcap の q は通しの四半期の番号（1900 年は 467）＝その年の第 4 四半期は q%4==3
                continue
            if x['year'] == '1900':
                own.add(x['ownerNation'])   # 1900 年に州を持つ国（作り手の有無を問わない）
            if x['good'] not in goods or fl(x['output'], 0.0) <= 0:
                continue
            if x['year'] == '1900':
                tot[x['good']] += 1
            if x['good'] in MEAT:
                nat[x['ownerNation']][0 if x['year'] == '1790' else 1] += 1
        return tot, nat, src, own
    src = 'recipeout'
    for x in rows(os.path.join(d, f'recipeout_s{s}.tsv')):
        if x['good'] not in goods or x['year'] not in ('1790', '1900'):
            continue
        k = fl(x['producers'], 0.0) if fl(x['outputSum'], 0.0) > 0 else 0.0
        if x['year'] == '1900':
            tot[x['good']] += k
        if x['year'] == '1900':
            own.add(x['nation'])
        if x['good'] in MEAT:
            nat[x['nation']][0 if x['year'] == '1790' else 1] += k
    return tot, nat, src, own


def swing(d, s):
    """f2_s から（〈決め〉nationgood は 10 年おきの行で前の年との比が取れない＝M と S11 の両方にある f2_s の列で読む）：
    値段＝州×月の主食 5 財の |Δln 値| の和÷州×月の数（absDlnPx*・regionMonthN）・
    需要＝首都州の主食 5 財の LastDemand（capDemGood*）の前の四半期との比が 2 倍超か 1/2 未満の国×四半期×財の割合（肉 3 財の列は無い＝記録に書く）。"""
    dl = rm = 0.0; prev = {}; nd = hd = 0
    for x in rows(os.path.join(d, f'f2_s{s}.tsv')):
        dl += fl(x.get('absDlnPxBreadRice'), 0.0) + fl(x.get('absDlnPxVegPotMaize'), 0.0); rm += fl(x.get('regionMonthN'), 0.0)
        for k in range(5):
            v = fl(x.get(f'capDemGood{k}Qty'), 0.0); key = (x['nation'], k)
            if key in prev and prev[key] > 0 and v > 0:
                nd += 1; r = v / prev[key]; hd += r > 2 or r < 0.5
            prev[key] = v
    return (hd / nd if nd else 0.0), (dl / rm if rm else 0.0)


gate = defaultdict(int); stop = defaultdict(list); rec = []
srcs = set()
for s in SEEDS:
    bc, bsrc, _ = classes(base, s); ac, asrc, nonfin = classes(arm, s); srcs.add(asrc)
    if not ac:
        rec.append(f'種 {s}: 腕の階級の表が無い'); continue
    if nonfin:
        stop['非有限（f2c）'].append(s)
    g2 = g3 = g4 = g5 = g6 = True
    for n in NAT:
        cs = ac.get(n, {})
        up = [c for k, c in cs.items() if k in UPPER]; lo = [c for k, c in cs.items() if k in LOWER]
        mu, ml = wavg(up, meat_share), wavg(lo, meat_share)
        if mu is None or ml is None:
            g2 = g4 = False
        else:
            g2 &= mu > ml
            g4 &= 0.05 <= mu <= 0.40 and 0.0 <= ml <= 0.15
        vs = [c for c in cs.values() if c['popK'] > 0]
        r3 = spearman([c['P'] for c in vs], [meat_share(c) for c in vs])
        g3 &= r3 is not None and r3 > 0
        r5 = spearman([c['inc'] / c['popK'] for c in vs], [c['spend'] / c['inc'] if c['inc'] > 0 else 0 for c in vs])
        g5 &= r5 is not None and r5 < 0
        rich = [c for c in vs if c['cNow'] > 0 and c['P'] >= c['cNow']]
        g6 &= all(bread_share(c) >= 0.17 for c in rich)
        rec.append(f'種 {s} {n}: 肉の割合 上={mu if mu is None else round(mu,3)} 下={ml if ml is None else round(ml,3)} ρ(P,肉)={r3 if r3 is None else round(r3,2)} ρ(所得,食費÷所得)={r5 if r5 is None else round(r5,2)} 今の籠を買える層のパンの割合の最小={min([round(bread_share(c),3) for c in rich]) if rich else "該当なし"}')
    gate['G2 ベネットの向き'] += g2; gate['G3 肉の割合と P の順位の相関＞0'] += g3; gate['G4 ベネットの桁'] += g4
    gate['G5 エンゲルの向き'] += g5; gate['G6 今の籠を買える層のパン≧17%'] += g6
    bn, an = nationgood(base, s), nationgood(arm, s)
    g7 = True
    for g in STAPLE + ['麦', '小麦粉']:
        b0, a0 = world_sum(bn, Y, g, 'producedQty'), world_sum(an, Y, g, 'producedQty')
        r = a0 / b0 if b0 > 0 else (1.0 if a0 == 0 else float('inf'))
        g7 &= 1 / 3 <= r <= 3
        rec.append(f'種 {s} 産出 {g} 腕÷基線={r:.3f}')
    bm = sum(world_sum(bn, Y, g, 'producedQty') for g in MEAT); am = sum(world_sum(an, Y, g, 'producedQty') for g in MEAT)
    rm = am / bm if bm > 0 else 1.0
    g7 &= 0.1 <= rm <= 3
    rec.append(f'種 {s} 産出 肉3財 腕÷基線={rm:.3f}')
    gate['G7 産出の桁'] += g7
    bf, af = foodfill(base, s), foodfill(arm, s)
    (bp, bh), (ap, ah) = region_tab(base, s), region_tab(arm, s)
    g8 = True
    for y in ('1850', '1900'):
        if y in bf and y in af:
            g8 &= abs(af[y] - bf[y]) <= 0.1
        bs = bh[y] / bp[y] if bp.get(y) else 0.0; as_ = ah[y] / ap[y] if ap.get(y) else 0.0
        g8 &= (as_ <= 0.003) if bs < 0.001 else (bs / 3 <= as_ <= 3 * bs)
        rec.append(f'種 {s} {y} FoodFill 基線={bf.get(y)} 腕={af.get(y)} 飢えた人口の割合 基線={bs:.4f} 腕={as_:.4f}')
    gate['G8 食の量'] += g8
    # 止める線
    if bp.get('1900') and ap.get('1900'):
        r = ap['1900'] / bp['1900']
        if not 0.8 <= r <= 1.25:
            stop['人口 1900 年の 0.8〜1.25 倍の外'].append((s, round(r, 3)))
    bi = sum(world_sum(bn, Y, g, 'crossImportQty') for g in STAPLE); ai = sum(world_sum(an, Y, g, 'crossImportQty') for g in STAPLE)
    if bi > 0 and not (1 / 3 <= ai / bi <= 3):
        stop['主食の輸入 1/3〜3 倍の外'].append((s, round(ai / bi, 3)))
    (bdw, bpw), (adw, apw) = swing(base, s), swing(arm, s)
    if adw > 2 * bdw and adw > 0:
        stop['振れ（需要）基線の 2 倍超'].append((s, round(bdw, 4), round(adw, 4)))
    if apw > 2 * bpw and apw > 0:
        stop['振れ（値段）基線の 2 倍超'].append((s, round(bpw, 4), round(apw, 4)))
    both = os.path.exists(os.path.join(base, f'prodcap_s{s}.tsv')) and os.path.exists(os.path.join(arm, f'prodcap_s{s}.tsv'))   # 出所を両側でそろえる（片側に prodcap が無ければ両側とも recipeout）
    (bt, bnat, _, bown), (at, anat, psrc, aown) = producers(base, s, both), producers(arm, s, both)
    for g in FOOD + ['麦', '小麦粉']:
        if bt.get(g, 0) > 0 and at.get(g, 0) < 0.9 * bt[g]:
            stop['作り手の州の数 1 割超の減り'].append((s, g, bt[g], at.get(g, 0)))
    bo_, ao_ = owned(base, s), owned(arm, s)
    def per(cnt, nat_, y, v):
        k = cnt.get((nat_, y), 0)
        return v / k if k > 0 else None
    for n, (o, e) in anat.items():
        bo, be = bnat.get(n, (0, 0))
        # (追記 3) 州あたりの作り手の数で比べる（併合・戦争の行方の違いで州の数が変わった分を除く）・1900 年に両側で州を持つ国だけ数える
        ao1, ae1 = per(ao_, n, '1790', o), per(ao_, n, '1900', e)
        bo1, be1 = per(bo_, n, '1790', bo), per(bo_, n, '1900', be)
        if ao1 is None or ae1 is None or be1 is None:
            if o > 0 and e < 0.5 * o:
                rec.append(f'種 {s} 肉の作り手の減り（記録・片側で 1790 年か 1900 年に州が無い国）{n} {o}→{e}')
            continue
        if ao1 > 0 and ae1 < 0.5 * ao1 and not (bo1 and be1 < 0.5 * bo1):
            stop['肉 3 財の州あたりの作り手が開幕の半分を超えて消える国（基線では消えない）'].append((s, n, o, e, ao_.get((n, '1790')), ao_.get((n, '1900'))))
    for x in rows(os.path.join(arm, f'f2_s{s}.tsv')):
        v = fl(x.get('dblCountN'), 0.0)
        if v and v > 0:
            stop['二重計上（家計の記した需要の和＞ΣM＋買い占め）×(1＋1e−12)＋1e−9）'].append((s, x['year'], x['q'], x['nation'], v)); break
    rec.append(f'種 {s} 振れ 需要（首都州の主食 5 財の四半期の比）基線={bdw:.5f} 腕={adw:.5f} 値段（州×月の |Δln| の平均）基線={bpw:.5f} 腕={apw:.5f}・作り手の出所={psrc}・1900 年の作り手の州×製法の数 基線/腕＝' + ' '.join(f'{g}:{bt.get(g, 0):g}/{at.get(g, 0):g}' for g in FOOD + ['麦', '小麦粉']))

print(f'腕の階級の表の出所={sorted(srcs)}（spend8＝旧の規則の木＝旗 0 の確かめ）・種={SEEDS[0]}〜{SEEDS[-1]}・門は {NEED}/{ns} 種')
print('== 門')
for k in ['G2 ベネットの向き', 'G3 肉の割合と P の順位の相関＞0', 'G4 ベネットの桁', 'G5 エンゲルの向き', 'G6 今の籠を買える層のパン≧17%', 'G7 産出の桁', 'G8 食の量']:
    print(f'{k}\t{gate[k]}/{ns}\t{"通る" if gate[k] >= NEED else "落ちる"}')
print('== 止める線（当たった件）')
if not stop:
    print('なし')
for k, v in stop.items():
    print(f'{k}\t{len(v)} 件\t{v[:6]}')
print('== 記録')
for r in rec:
    print(r)
