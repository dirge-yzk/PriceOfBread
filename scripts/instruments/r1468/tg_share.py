# (1468) 10 年ごとの写し（nationgood_s）から、未発見の国の線路の足しを財の道に按分する（読むだけ・〈推〉＝写しの月を年の代表と置く）
# 使い方: python tg_share.py <out のフォルダ> <札>
import sys, os, csv
out, tag = sys.argv[1], sys.argv[2]
def load(name, nk):
    d = {}
    with open(os.path.join(out, f'q_{name}_{tag}.tsv'), encoding='utf-8') as f:
        rd = csv.reader(f, delimiter='\t'); hd = next(rd)
        for r in rd: d[tuple(r[:nk])] = {k: float(v) for k, v in zip(hd[nk:], r[nk:])}
    return d
T, G = load('track', 2), load('goods', 3)
CAPU = 30.0 if len(sys.argv) < 4 else float(sys.argv[3])
print('year\tf\tboughtUnitsPerMonth\trailProd\trailImp\tlocoProd\tlocoImp\tlocoExp\tsupplySum\trailShare\tlocoShare\trailStock\tlocoStock\ttrackEnd\trailOnlyTrack(推)')
for y in sorted({int(k[0]) for k in G}):
    for f in ('0', '1'):
        t = T.get((str(y), f)); a = G.get((str(y), f, '線路')); b = G.get((str(y), f, '機関車'))
        if not t or not a or not b: continue
        bu = t['boughtCap'] / CAPU / 12.0
        rp, ri, lp, li, le = a['produced'], a['impQty'], b['produced'], b['impQty'], b['expQty']
        sup = rp + ri + lp + li - le - a['expQty']
        rs = (rp + ri - a['expQty']) / sup if sup > 0 else 0
        print('\t'.join([str(y), f] + ['%.4g' % v for v in (bu, rp, ri, lp, li, le, sup, rs, 1 - rs if sup > 0 else 0, a['stock'], b['stock'], t['track'], t['track'] * rs)]))
