# (2183) c335rf 参照の値段の 2 本目の記録の台本（門ではない・設計 root1221_refprice.md 3-5 の P2・P3 の記録の量）。
# 呼び方: python -I -X utf8 rf_paper.py <生のフォルダ> <種の起点> <種の数> [ラベル]
#   例: 基線の M＝D:/PoB_work/keep_2178/base_ins 1 10・S11＝D:/PoB_work/keep_2178/a11 11 10
# 出力: (1) recipeout の作り方ごとの outputSum（全ての国の和・種の平均）＝紙の家内工業・ぼろ布製紙・既定、機械と蒸気機関の作り方ごと（1790・1800・1830）
#       (2) pband の 1790 年の値段÷参照の中央（exp(lnPriceOverRefPlP50Priced) の需要の重みつき平均 exp(lnPriceOverRefPlDemW)・国の和の需要で重み）と 足りない量÷需要
import csv, math, os, sys
sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
raw, s0, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
label = sys.argv[4] if len(sys.argv) > 4 else os.path.basename(raw.rstrip('/'))
YEARS = ['1790', '1800', '1830']
RGOODS = ['紙', '機械', '蒸気機関']
PGOODS = ['鋼', '機械', '蒸気機関', '紙', '小銃', '火砲', '肥料', 'キニーネ', '書籍', '線路']
seeds = list(range(s0, s0 + n))
def read(p):
    with open(p, encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f, delimiter='\t'))
rec, have = {}, 0
for s in seeds:
    p = os.path.join(raw, f'recipeout_s{s}.tsv')
    if not os.path.exists(p): print(f'欠け recipeout_s{s}'); continue
    have += 1
    for r in read(p):
        if r['year'] in YEARS and r['good'] in RGOODS:
            k = (r['good'], r['recipe'], r['year'])
            v = float(r['outputSum'])
            if math.isfinite(v): rec[k] = rec.get(k, 0.0) + v
print(f'# {label} recipeout 種 {have}/{n}（outputSum・全ての国の和・種の平均）')
for g in RGOODS:
    for rc in sorted({k[1] for k in rec if k[0] == g}):
        print('\t'.join([g, rc] + [f'{rec.get((g, rc, y), 0.0) / max(have, 1):.1f}' for y in YEARS]))
pb, havep = {}, 0
for s in seeds:
    p = os.path.join(raw, f'pband_s{s}.tsv')
    if not os.path.exists(p): print(f'欠け pband_s{s}'); continue
    havep += 1
    for r in read(p):
        if r['year'] != '1790' or r['good'] not in PGOODS: continue
        d = float(r['demandQtyYear']); sh = float(r['shortageQtyYear']); lw = float(r['lnPriceOverRefPlDemW'])
        a = pb.setdefault(r['good'], [0.0, 0.0, 0.0])
        if math.isfinite(d) and d > 0:
            a[0] += d; a[1] += sh if math.isfinite(sh) else 0.0
            if math.isfinite(lw): a[2] += d * lw
print(f'# {label} pband 1790 種 {havep}/{n}（値段÷参照＝exp(需要の重みの ln)・足りない÷需要）')
for g in PGOODS:
    a = pb.get(g)
    if not a or a[0] <= 0: print(f'{g}\tnan\tnan'); continue
    print(f'{g}\t{math.exp(a[2] / a[0]):.3f}\t{a[1] / a[0]:.3f}')
