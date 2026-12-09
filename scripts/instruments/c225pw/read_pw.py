# (1758) c225pw の読み：並存レシピ（労働力の畜力・蒸気機関・電動・水車）の採算の比べに生産性を入れた線の記録（採否の門にしない）。
# read_se.py（(1750)）の写しに、労働力の値段・レシピごとの能力の使い方・頭数の使い方の和を足した。
# 使い方：python -I -X utf8 read_pw.py <基線の生> [<腕の生>] [種の起点=1] [種の数=10]
#   合流は M と S11 にそのまま掛ける（S11 は 種の起点=11）。腕を渡さなければ基線だけを書く（事前登録の紙の台本）。
# 足した項（年 1850・1880・1913・種の平均）：
#   laborPrice＝nationgood の 労働力 の priceMeanGold を demandQty で重み付け
#   util_<レシピ>＝recipeout の 労働力 の outputSum の和÷capacitySum の和（能力のうち使った割合）
#   headsOver＝国×年で Σ_レシピ outputSum÷capacitySum が 1 を超える件数（同じ頭数を 2 つ以上のレシピが使った疑い・全ての年）
#   headsSumMax＝同じ和の最大（全ての年）
#   （追記 2：headsOver と headsSumMax は旗 1 では能力に配りが入るので機構の確かめにならない＝記録だけ。機構は下の 4 項で読む）
#   capHO・usedHO＝ppower_s の capHeadsOverHeads・usedHeadsOverHeads を headsSum で重み付け（年ごと）
#   usedOver＝国×年で usedHeadsOverHeads が 1.01 を超える件数（全ての年）・usedMax＝その最大
#   （追記 2 中 2：旗 1 で人力の能力だけを分母に読む読み手の向き）bindShare＝labor_s の enactedBindShare の国の平均（最低賃金の床が縛る能力の割合）・
#   migK＝migration_s の movedKPerQuarter のその年の和（職の空き JobRoom→受け入れの道）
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
    lb = rows(os.path.join(d, f'labor_s{s}.tsv')) or []
    mg = rows(os.path.join(d, f'migration_s{s}.tsv')) or []
    if ng is None or pp is None or ro is None or na is None:
        return None
    agg = {}
    for r in ro:
        if r['good'] != '労働力':
            continue
        o_, c_ = fnum(r['outputSum']), fnum(r['capacitySum'])
        if c_ > 0:
            k = (r['year'], r['nation'])
            agg[k] = agg.get(k, 0.0) + o_ / c_
    hov = sum(1 for v in agg.values() if v > 1 + 1e-9)
    uho = [fnum(r['usedHeadsOverHeads']) for r in pp]
    uho = [v for v in uho if v == v]
    uov = sum(1 for v in uho if v > 1.01); umax = max(uho) if uho else float('nan')
    hmax = max(agg.values()) if agg else float('nan')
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
        uo = {k: 0.0 for k in RECIPES}; uc = {k: 0.0 for k in RECIPES}
        for r in ro:
            if int(r['year']) == y and r['good'] == '労働力' and r['recipe'] in uo:
                uo[r['recipe']] += fnum(r['outputSum']); uc[r['recipe']] += fnum(r['capacitySum'])
        for k in RECIPES:
            o['util_' + k] = uo[k] / uc[k] if uc[k] > 0 else float('nan')
        dq = pw = 0.0
        for r in ng:
            if int(r['year']) == y and r['good'] == '労働力':
                q = fnum(r['demandQty']); dq += q; pw += q * fnum(r['priceMeanGold'])
        o['laborPrice'] = pw / dq if dq > 0 else float('nan')
        o['headsOver'] = hov; o['headsSumMax'] = hmax
        o['usedOver'] = uov; o['usedMax'] = umax
        hs = ch = uh = 0.0
        for r in pp:
            if int(r['year']) != y:
                continue
            hh = fnum(r['headsSum']); c1 = fnum(r['capHeadsOverHeads']); u1 = fnum(r['usedHeadsOverHeads'])
            if hh > 0 and c1 == c1 and u1 == u1:
                hs += hh; ch += hh * c1; uh += hh * u1
        o['capHO'] = ch / hs if hs > 0 else float('nan'); o['usedHO'] = uh / hs if hs > 0 else float('nan')
        bs = [fnum(r['enactedBindShare']) for r in lb if int(r['year']) == y]
        bs = [v for v in bs if v == v]
        o['bindShare'] = sum(bs) / len(bs) if bs else float('nan')
        o['migK'] = sum(fnum(r['movedKPerQuarter']) for r in mg if (int(r['quarter']) // 4 + 1783) == y)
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
        print(__doc__ or 'usage: read_pw.py <base> [<arm>] [seed0] [n]'); return 2
    base = a[0]
    arm = a[1] if len(a) > 1 and a[1] not in ('-', '') else None
    s0 = int(a[2]) if len(a) > 2 else 1
    n = int(a[3]) if len(a) > 3 else 10
    mb, sb = mean_over(base, s0, n)
    if mb is None:
        print('base: 表が無い'); return 3
    ma, sa = (mean_over(arm, s0, n) if arm else (None, []))
    print(f'# read_pw base={base} seeds={sb}' + (f' arm={arm} seeds={sa}' if arm else ''))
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
