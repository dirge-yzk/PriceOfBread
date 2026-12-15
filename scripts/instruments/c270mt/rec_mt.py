# (1922) c270mt の記録の台本（採否に使わない）。計器の生 TSV だけを読む（SimCore を呼ばない）。
# 使い方: python -I -X utf8 rec_mt.py <基線の ins> <腕の ins> [種の起点=1] [種の数=10]
# 出す物（種ごとの中央）
#   R1 値段の上がりが費用の道を通ったか：1900 年の英仏露清×{加工肉・干物} の pcost.unitCostCapW と pband.lnPriceOverRefPlDemW の 腕÷基線（後者は差）。
#   R2 原料の需要：1900 年の畜産・漁獲の世界の demandQty（nationgood）の 腕÷基線。
#   R3 英の開幕の輸出の財ごとの内訳：nationgood.crossExportQty の 1790 年の行。基線と腕の値と 腕÷基線（腕の値の大きい順に 8 財・基線 0 は '-'）。
#      （1784〜1786 年の財ごとの輸出を持つ表は無い：pcost・nationgood・sellr は 1790 年から・goods は抜き取りの行・pxgoods.lastExportQty は全て 0。
#        よって最初に読める 1790 年で代える。前の線の〈6〜27 倍〉の出どころの表は未確認）
import csv, os, sys
from statistics import median

NATIONS = ('イギリス', 'フランス', 'ロシア', '清')
MEAT2 = ('加工肉', '干物')

def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        head = next(r)
        ix = {h: i for i, h in enumerate(head)}
        for row in r:
            yield ix, row

def fnum(x):
    try:
        return float(x)
    except ValueError:
        return float('nan')

def pick(names, n):
    if n in names: return n
    c = sorted(x for x in names if x.endswith(n))
    return c[0] if c else None

def table(d, name, s, years, cols):
    t = {}
    p = os.path.join(d, f'{name}_s{s}.tsv')
    if not os.path.exists(p): return t
    for ix, row in rows(p):
        y = int(row[ix['year']])
        if y not in years: continue
        k = (y, row[ix['nation']], row[ix['good']])
        t[k] = tuple(fnum(row[ix[c]]) for c in cols)
    return t

def ukexp(d, s):
    out = {}
    p = os.path.join(d, f'nationgood_s{s}.tsv')
    if not os.path.exists(p): return out
    for ix, row in rows(p):
        if int(row[ix['year']]) != 1790 or not row[ix['nation']].endswith('イギリス'): continue
        v = fnum(row[ix['crossExportQty']])
        if v == v: out[row[ix['good']]] = out.get(row[ix['good']], 0.0) + v
    return out

def main():
    bd, ad = sys.argv[1], sys.argv[2]
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    r1c, r1p, r2, r3 = {}, {}, {}, {}
    for s in range(s0, s0 + ns):
        cb, ca = table(bd, 'pcost', s, {1900}, ('unitCostCapW',)), table(ad, 'pcost', s, {1900}, ('unitCostCapW',))
        pb, pa = table(bd, 'pband', s, {1900}, ('lnPriceOverRefPlDemW',)), table(ad, 'pband', s, {1900}, ('lnPriceOverRefPlDemW',))
        nb, na = {k[1] for k in cb}, {k[1] for k in ca}
        for n in NATIONS:
            xb, xa = pick(nb, n), pick(na, n)
            for g in MEAT2:
                kb, ka = (1900, xb, g), (1900, xa, g)
                if kb in cb and ka in ca and cb[kb][0] > 0:
                    r1c.setdefault((n, g), []).append(ca[ka][0] / cb[kb][0])
                if kb in pb and ka in pa and pb[kb][0] == pb[kb][0] and pa[ka][0] == pa[ka][0]:
                    r1p.setdefault((n, g), []).append(pa[ka][0] - pb[kb][0])
        gb, ga = table(bd, 'nationgood', s, {1900}, ('demandQty',)), table(ad, 'nationgood', s, {1900}, ('demandQty',))
        for g in ('畜産', '漁獲'):
            sb = sum(v[0] for k, v in gb.items() if k[2] == g and v[0] == v[0])
            sa = sum(v[0] for k, v in ga.items() if k[2] == g and v[0] == v[0])
            if sb > 0: r2.setdefault(g, []).append(sa / sb)
        sb_, sa_ = ukexp(bd, s), ukexp(ad, s)
        for g in set(sb_) | set(sa_):
            r3.setdefault(g, []).append((sb_.get(g, 0.0), sa_.get(g, 0.0)))
    print(f'# 記録 rec_mt.py 基線 {bd} 腕 {ad} 種 {s0}〜{s0 + ns - 1}（値は種の中央・n は種の数）')
    print('R1\t国・財\t単位の費用 腕÷基線\tln(値÷基本の値段×水準) 腕−基線')
    for k in sorted(set(r1c) | set(r1p)):
        c, p = r1c.get(k, []), r1p.get(k, [])
        print(f'R1\t{k[0]}・{k[1]}\t{median(c):.3f}（n{len(c)}）\t' + (f'{median(p):+.3f}（n{len(p)}）' if p else '-'))
    for g, v in r2.items():
        print(f'R2\t{g}\t世界の需要 腕÷基線 {median(v):.3f}（n{len(v)}）')
    top = sorted(r3.items(), key=lambda kv: -median(x[1] for x in kv[1]))[:8]
    for g, v in top:
        mb, ma = median(x[0] for x in v), median(x[1] for x in v)
        rr = [x[1] / x[0] for x in v if x[0] > 0]
        print(f'R3\t英 1790 の輸出\t{g}\t基線 {mb:.4g}\t腕 {ma:.4g}\t腕÷基線 ' + (f'{median(rr):.2f}（n{len(rr)}）' if rr else '-'))

if __name__ == '__main__':
    main()
