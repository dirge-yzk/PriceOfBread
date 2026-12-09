# (1750) c223se の読み：蒸気と電化の能力の倍と電化の省人を消した線の記録（採否の門にしない）。
# 使い方：python -I -X utf8 read_se.py <基線の生> [<腕の生>] [種の起点=1] [種の数=10]
#   生＝INS=1 の計器の表の置き場（ppower_s<種>.tsv・nationgood_s<種>.tsv・recipeout_s<種>.tsv・nation_s<種>.tsv）。
#   腕を渡さなければ基線だけを書く（事前登録の紙の台本）。合流は M と S11 にそのまま掛ける（S11 は 種の起点=11）。
# 書く物（年 1850・1880・1913・種の平均・全ての国の和）：
#   石炭と電力の世界の消費（nationgood の demandQty の和）と値段（同じ表の priceMeanGold を demandQty で重み付け）
#   工場の能力の和（recipeout の class F・労働の財を除く capacitySum）・名目 GDP（nation の nominalGdpPerYear を年の四半期で平均し国で和）
#   労働力のレシピの割合（recipeout の 労働力 の outputSum をレシピごとに）・動力の割合 m（ppower の powerShareHeadsW を headsSum で重み付け）
#   新しい m の紙の値（ppower の蒸気機関＋電動の産出÷労働力の産出の和）・工場の電力と石炭の買いの見込み（ppower の BoostEstQty）
# 戦争の 4 つの数と NG は合流の読み手（m1738/warcount.py・ng.sh）が同じ腕で数える＝ここでは数えない。
import csv, os, sys

YEARS = (1850, 1880, 1913)
LABOR_GOODS = {'労働力', '農業労働力', '高度労働力'}
RECIPES = ('(既定)', '畜力', '水車', '蒸気機関', '電動')


def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f, delimiter='\t'))


def fnum(x):
    try:
        v = float(x)
    except (TypeError, ValueError):
        return 0.0
    return v if v == v and v not in (float('inf'), float('-inf')) else 0.0


def one_seed(d, s):
    out = {y: {} for y in YEARS}
    ng = rows(os.path.join(d, f'nationgood_s{s}.tsv'))
    pp = rows(os.path.join(d, f'ppower_s{s}.tsv'))
    ro = rows(os.path.join(d, f'recipeout_s{s}.tsv'))
    na = rows(os.path.join(d, f'nation_s{s}.tsv'))
    if ng is None or pp is None or ro is None or na is None:
        return None
    for y in YEARS:
        o = out[y]
        for g, key in (('石炭', 'coal'), ('電力', 'elec')):
            dq = pw = 0.0
            for r in ng:
                if int(r['year']) == y and r['good'] == g:
                    q = fnum(r['demandQty']); dq += q; pw += q * fnum(r['priceMeanGold'])
            o[key + 'Demand'] = dq
            o[key + 'Price'] = pw / dq if dq > 0 else float('nan')
        cap = 0.0; rec = {k: 0.0 for k in RECIPES}
        for r in ro:
            if int(r['year']) != y:
                continue
            if r['good'] == '労働力':
                k = r['recipe']
                if k in rec:
                    rec[k] += fnum(r['outputSum'])
            elif r['class'] == 'F' and r['good'] not in LABOR_GOODS:
                cap += fnum(r['capacitySum'])
        o['factoryCap'] = cap
        tot = sum(rec.values())
        for k in RECIPES:
            o['share_' + k] = rec[k] / tot if tot > 0 else float('nan')
        hw = h = so = eo = lo = eb = cb = 0.0
        for r in pp:
            if int(r['year']) != y:
                continue
            hh = fnum(r['headsSum']); h += hh; hw += hh * fnum(r['powerShareHeadsW'])
            so += fnum(r['steamOutQty']); eo += fnum(r['elecOutQty'])
            lo += sum(fnum(r[c]) for c in ('humanOutQty', 'animalOutQty', 'steamOutQty', 'elecOutQty', 'waterOutQty'))
            eb += fnum(r['electricityBoostEstQty']); cb += fnum(r['coalBoostEstQty'])
        o['m'] = hw / h if h > 0 else float('nan')
        o['mRecipePaper'] = (so + eo) / lo if lo > 0 else float('nan')
        o['elecBoostBuy'] = eb; o['coalBoostBuy'] = cb
        gq = {}
        for r in na:
            if int(r['year']) == y:
                gq.setdefault(r['nation'], []).append(fnum(r['nominalGdpPerYear']))
        o['nominalGdp'] = sum(sum(v) / len(v) for v in gq.values() if v)
    return out


def mean_over(d, s0, n):
    per = {}
    for s in range(s0, s0 + n):
        r = one_seed(d, s)
        if r is not None:
            per[s] = r
    if not per:
        return None, []
    keys = list(next(iter(per.values()))[YEARS[0]].keys())
    m = {y: {} for y in YEARS}
    for y in YEARS:
        for k in keys:
            vals = [per[s][y][k] for s in per if per[s][y][k] == per[s][y][k]]
            m[y][k] = sum(vals) / len(vals) if vals else float('nan')
    return m, sorted(per)


def main():
    a = sys.argv[1:]
    if not a:
        print(__doc__ or 'usage: read_se.py <base> [<arm>] [seed0] [n]'); return 2
    base = a[0]
    arm = a[1] if len(a) > 1 and a[1] not in ('-', '') else None
    s0 = int(a[2]) if len(a) > 2 else 1
    n = int(a[3]) if len(a) > 3 else 10
    mb, sb = mean_over(base, s0, n)
    if mb is None:
        print('base: 表が無い'); return 3
    ma, sa = (mean_over(arm, s0, n) if arm else (None, []))
    print(f'# read_se base={base} seeds={sb}' + (f' arm={arm} seeds={sa}' if arm else ''))
    keys = list(mb[YEARS[0]].keys())
    print('year\titem\tbase' + ('\tarm\tarm/base' if ma else ''))
    for y in YEARS:
        for k in keys:
            b = mb[y][k]
            line = f'{y}\t{k}\t{b:.6g}'
            if ma:
                v = ma[y][k]
                ratio = v / b if b and b == b and v == v else float('nan')
                line += f'\t{v:.6g}\t{ratio:.4g}'
            print(line)
    return 0


if __name__ == '__main__':
    sys.exit(main())
