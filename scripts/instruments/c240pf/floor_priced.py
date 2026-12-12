# (1807) c240pf 合流の記録だけの読み（門にしない・表を読むだけ・エンジンの関数を呼ばない）。
#   pband_s の年 1790・1850・1913・1950 で、国×財の行のうち
#     旧の数え＝lnPriceOverRefPlP50 < ln 0.1（州×月の全部で数えた中央が参照の 1/10 未満）
#     新の数え＝lnPriceOverRefPlP50Priced < ln 0.1（値の作られた州×月だけの中央）・値の作られた月が 0 の行は別に数える
#   倒産の作り手×月を 値の凍った州（bankruptFrozenMonths）と動く州（bankruptMovingMonths）に分けた和と凍った側の割合を、同じ年ごとに出す。
#   使い方: python -X utf8 -I floor_priced.py 名前=計器つきの出力のフォルダ ...（種は全て足す）
import csv, sys, glob, os, math
sys.stdout.reconfigure(encoding='utf-8')
YEARS = (1790, 1850, 1913, 1950)
LO = math.log(0.1)
def num(s):
    try: return float(s)
    except ValueError: return math.nan
for arg in sys.argv[1:]:
    k, d = arg.split('=', 1)
    acc = {y: [0, 0, 0, 0, 0, 0.0, 0.0] for y in YEARS}   # 行・旧<1/10・新<1/10・値の作られた月 0 の行・（予備）・凍った倒産・動く倒産
    files = sorted(glob.glob(os.path.join(d, 'pband_s*.tsv')))
    for f in files:
        r = csv.reader(open(f, encoding='utf-8'), delimiter='\t'); h = next(r)
        ix = {n: i for i, n in enumerate(h)}
        need = ('year', 'lnPriceOverRefPlP50', 'lnPriceOverRefPlP50Priced', 'pricedMonths', 'bankruptFrozenMonths', 'bankruptMovingMonths')
        if any(n not in ix for n in need):
            print(f'{k}: {os.path.basename(f)} に新しい列が無い'); break
        for row in r:
            y = int(num(row[ix['year']]))
            if y not in acc: continue
            a = acc[y]; a[0] += 1
            if num(row[ix['lnPriceOverRefPlP50']]) < LO: a[1] += 1
            if int(num(row[ix['pricedMonths']])) == 0: a[3] += 1
            elif num(row[ix['lnPriceOverRefPlP50Priced']]) < LO: a[2] += 1
            a[5] += num(row[ix['bankruptFrozenMonths']]); a[6] += num(row[ix['bankruptMovingMonths']])
    for y in YEARS:
        a = acc[y]; tot = a[5] + a[6]
        frac = f'{a[5] / tot:.3f}' if tot > 0 else 'nan'
        print(f'{k} {y}: 行 {a[0]}・旧の数え（全月の中央<1/10） {a[1]}・新の数え（値の作られた月だけ<1/10） {a[2]}・値の作られた月が 0 の行 {a[3]}・倒産の作り手×月 凍った州 {a[5]:.0f}／動く州 {a[6]:.0f}（凍った側の割合 {frac}）  種 {len(files)}')
