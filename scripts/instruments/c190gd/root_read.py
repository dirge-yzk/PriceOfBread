# (1630) gd §0 頭の読み：資本家の層の出入り・民間の建設（consf_s の世界の和）・席（fslot_s の民間と国営）を 10 年ごとに並べる。
# 使い方: python -I -X utf8 root_read.py <ins の道> <種の始め> <種の終わり> [<ins の道 2> ...]
# 出力は 1 つの ins ごとに 10 年の中央（種の中央）を表で出す。計器の表だけを読む（エンジンの関数は呼ばない）。
import csv, sys, statistics as st
csv.field_size_limit(10**9)
YEARS = list(range(1790, 1951, 10))
FL_IN = ['birthsK', 'moveInK', 'riseFromMiddleK', 'riseFromMerchantK', 'riseFromArtisanK', 'migrationInK', 'draftInK']
FL_OUT = ['deathsK', 'moveOutK', 'promoOutK', 'fallOutK', 'midFallOutK', 'migrationOutK', 'draftOutK', 'riseOutK']

def fl(x):
    try: return float(x)
    except: return 0.0

def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')

def seed(ins, s):
    d = {y: {} for y in YEARS}
    def dec(y):
        k = (int(y) - 1781) // 10 * 10 + 1790   # 1781..1790 → 1790
        return k if k in d else None
    for r in rows(f'{ins}/clsflow_s{s}.tsv'):
        if r.get('phase') == '1': continue   # (1946) 助走の行は数えない
        if r['className'] != '資本家': continue
        k = dec(r['year'])
        if k is None: continue
        for c in FL_IN + FL_OUT: d[k][c] = d[k].get(c, 0) + fl(r.get(c))
    qlast = {}
    for r in rows(f'{ins}/class_s{s}.tsv'):
        if r['className'] != '資本家' or not r['time'].startswith('q'): continue
        y = int(r['year'])
        if y in d and (y not in qlast or r['time'] == qlast[y]):
            qlast.setdefault(y, r['time']); d[y]['capK'] = d[y].get('capK', 0) + fl(r['sizeK']); d[y]['capSav'] = d[y].get('capSav', 0) + fl(r['savingsStock'])
    for r in rows(f'{ins}/consf_s{s}.tsv'):
        if r.get('scope') not in (None, '', 'region', 'all') and False: pass
        k = dec(r['year'])
        if k is None: continue
        for c in ('desiredMoneySum', 'budgetMoneySum', 'plannedMoneySum', 'paidMoneySum', 'builtUnitsSum', 'budgetBoundRegionMonthsCount', 'desiringRegionMonthsCount', 'judgedRegionMonthsCount'):
            d[k]['c_' + c] = d[k].get('c_' + c, 0) + fl(r.get(c))
    fq = {}
    for r in rows(f'{ins}/fslot_s{s}.tsv'):
        y = int(r['year'])
        if y not in d: continue
        fq.setdefault(y, r['quarter'])
        if r['quarter'] != fq[y]: continue
        sc, bs = fl(r['scaleSum']), fl(r['builtScaleSum'])
        d[y]['seatPriv'] = d[y].get('seatPriv', 0) + sc - bs; d[y]['seatState'] = d[y].get('seatState', 0) + bs; d[y]['heads'] = d[y].get('heads', 0) + fl(r['headsSum'])
        d[y]['privBuiltU'] = d[y].get('privBuiltU', 0) + fl(r['builtUnits'])
    for r in rows(f'{ins}/aib_s{s}.tsv'):
        k = dec(r['year'])
        if k is None: continue
        for c in ('startedCount', 'calls', 'returnFundingCount', 'builtUnits'):
            d[k]['a_' + c] = d[k].get('a_' + c, 0) + fl(r.get(c))
    return d

def main():
    a = sys.argv[1:]
    sb, se = int(a[1]), int(a[2])
    for ins in [a[0]] + a[3:]:
        per = [seed(ins, s) for s in range(sb, se + 1)]
        keys = sorted({k for p in per for y in YEARS for k in p[y]})
        print(f'# {ins} 種 {sb}〜{se}（流れは 10 年の和・層と席は年の最初の四半期・種の中央）')
        print('key\t' + '\t'.join(map(str, YEARS)))
        for k in keys:
            vals = []
            for y in YEARS:
                xs = [p[y][k] for p in per if k in p[y]]
                vals.append(f'{st.median(xs):.4g}' if xs else 'nan')
            print(k + '\t' + '\t'.join(vals))

main()
