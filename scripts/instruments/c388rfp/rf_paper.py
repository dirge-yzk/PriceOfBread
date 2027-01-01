# (2431) c388rfp 記録の段の台本（世界の数・記録だけ・門でない）。c335rf/rf_paper.py（枝 c335rf）を元に、今の表の列へ合わせ、国営・調達・行政・物価を足した。
# 使い方: python -I -X utf8 rf_paper.py <参照の表 refprice_paper.tsv> <生の重み old|new> <生> <種の起点> <種の数> [ラベル]
#   生の重み＝その木の参照の値段（m2429＝old・この線の入った腕＝new）。値段÷参照は〈その木の参照〉と〈旧の参照に直した物〉を並べる。
import csv, math, os, sys
sys.stdout.reconfigure(newline='\n')
ref, wt, raw, s0, n = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5])
label = sys.argv[6] if len(sys.argv) > 6 else os.path.basename(raw.rstrip('/'))
assert wt in ('old', 'new')
rat = {r['good']: float(r['ratio']) if wt == 'new' else 1.0 for r in csv.DictReader(open(ref, encoding='utf-8', newline=''), delimiter='\t')}
Y = ['1790', '1800', '1830', '1850', '1860', '1870', '1880', '1900', '1913', '1950']; YN = ['1783', '1784', '1785', '1786', '1787'] + Y
RG = ['鉄鉱石', '石炭', '鉄', '紙', '鋼', '機械', '蒸気機関', '線路', '小銃', '火砲', '軍艦', '肥料', 'キニーネ', '書籍', '新聞', '時計']
def rows(t, s):
    p = os.path.join(raw, f'{t}_s{s}.tsv')
    if not os.path.exists(p): print(f'欠け {t}_s{s}'); return
    with open(p, encoding='utf-8-sig', newline='') as f: yield from csv.DictReader(f, delimiter='\t')
def x(v):
    try: v = float(v)
    except (TypeError, ValueError): return 0.0
    return v if math.isfinite(v) else 0.0
rec, pb, nat, arm = {}, {}, {}, {}
def add(d, k, *v):
    a = d.setdefault(k, [0.0] * len(v))
    for i, z in enumerate(v): a[i] += z
for s in range(s0, s0 + n):
    for r in rows('recipeout', s):
        if r['year'] in Y and r['good'] in RG: add(rec, (r['good'], r['recipe'], r['year']), x(r['outputSum']))
    for r in rows('pband', s):
        if r['year'] in Y and r['good'] in RG and x(r['demandQtyYear']) > 0:
            d = x(r['demandQtyYear']); add(pb, (r['good'], r['year']), d, x(r['shortageQtyYear']), d * x(r['lnPriceOverRefPlDemW']))
    for r in rows('nation', s):
        if int(r['year']) > 1950: break
        if r['year'] in YN:
            p = x(r['populationK']); add(nat, r['year'], p, p * x(r['adminFillMeanShare']), p * x(r['priceLevel']), x(r['stateFacilityStartedCount']), x(r['stateFacilityCompletedCount']))
    for r in rows('armsfill', s):
        if r['year'] in Y:
            for g in ('rifle', 'ammo', 'artillery', 'horse'): add(arm, (g, r['year']), 1.0, x(r[g + 'PriceGateShare']), x(r[g + 'AffordShare']), x(r[g + 'WantQty']), x(r[g + 'GotQty']), x(r[g + 'CapitalPriceOverRefLevelRatio']))
print(f'# {label}（参照の重み {wt}）[1] recipeout の作った量（月・全ての国の和・種の平均）'); print('財', '作り方', *Y, sep='\t')
for g in RG:
    for rc in sorted({k[1] for k in rec if k[0] == g}): print(g, rc or '(既定)', *(f'{rec.get((g, rc, y), [0.0])[0] / n:.1f}' for y in Y), sep='\t')
print('# [2] pband 値段÷(参照×物価)（需要の重みの幾何平均）と足りない量÷需要'); print('財', *(f'{y}{z}' for y in Y for z in ('この木の参照', '旧の参照', '足りない')), sep='\t')
for g in RG:
    c = []
    for y in Y:
        a = pb.get((g, y)); c += ['-'] * 3 if not a else [f'{math.exp(a[2] / a[0]):.3f}', f'{math.exp(a[2] / a[0]) * rat[g]:.3f}', f'{a[1] / a[0]:.3f}']
    print(g, *c, sep='\t')
print('# [3] nation：行政の充足・物価（人口の重み）・国営の着工と完成（全ての国の年の和・種の平均）'); print('年', '行政の充足', '物価', '着工', '完成', sep='\t')
for y in YN:
    a = nat.get(y)
    if a: print(y, f'{a[1] / a[0]:.4f}', f'{a[2] / a[0]:.4f}', f'{a[3] / n:.1f}', f'{a[4] / n:.1f}', sep='\t')
print('# [4] armsfill：軍需の調達（首都・国×四半期の平均・買えた÷欲しいは量の和）'); print('財', '年', '値段の門', '払える割合', '値段÷この木の参照', '値段÷旧の参照', '買えた÷欲しい', sep='\t')   # (2433) 旧の参照に直した列を足した
JP = {'rifle': '小銃', 'artillery': '火砲'}
for (g, y), a in sorted(arm.items()): print(g, y, f'{a[1] / a[0]:.3f}', f'{a[2] / a[0]:.3f}', f'{a[5] / a[0]:.3f}', f'{a[5] / a[0] * rat.get(JP.get(g), 1.0):.3f}', f'{a[4] / a[3] if a[3] else float("nan"):.3f}', sep='\t')
