# (2053) c301cw の記録の台本（門ではない・腕の前の反証役の指摘 1・2 への追記 2 の読み手）。
#   python -I -X utf8 rec_cw.py <基線の生> <腕の生> <種の起点> <種の数>
# R1 賃金の崩れ：labor_s<種>.tsv の plainTinyPriceRegionShare・farmTinyPriceRegionShare（計器 InstrumentsLw＝労働力の値段÷州の物価が 1e-3 未満の州の能力の割合）が
#    0 より大きい国×四半期の数を、10 年ごとに基線と腕で並べる。A113 の〈値段の崖〉の振り分けの読み。
# R2 1 単位の費用：capvan_s<種>.tsv の capCons（建設の実際の払い＝材料＋工賃）÷capConsBuilt（建てた量）を国×年で集め（四半期の和の比・cons_s は 1823 年までなので使わない）、
#    腕÷基線の中央値を時代ごと（1783〜1850・1851〜1900・1901〜1950）に書く。軌道が分かれるので記録だけ。
# 欠けた表は〈欠け〉と書き、R1・R2 とも欠けのある組は数えない（欠けの数を頭に書く）。
import sys, os, csv, math
def fnum(s):
    try: return float(s)
    except Exception: return float('nan')
def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); return h, list(r)
def r1(d, s0, n, miss):
    out = {}
    for s in range(s0, s0 + n):
        p = os.path.join(d, f'labor_s{s}.tsv')
        if not os.path.exists(p): miss.append(p); continue
        h, rs = rows(p); iy, ip, iff = h.index('year'), h.index('plainTinyPriceRegionShare'), h.index('farmTinyPriceRegionShare')
        for r in rs:
            dec = int(r[iy]) // 10 * 10; a = out.setdefault(dec, [0, 0, 0])
            a[0] += 1
            if fnum(r[ip]) > 0: a[1] += 1
            if fnum(r[iff]) > 0: a[2] += 1
    return out
def r2(d, s0, n, miss):
    out = {}
    for s in range(s0, s0 + n):
        p = os.path.join(d, f'capvan_s{s}.tsv')
        if not os.path.exists(p): miss.append(p); continue
        h, rs = rows(p); iy, inn, im, iu = h.index('year'), h.index('nation'), h.index('capCons'), h.index('capConsBuilt')
        for r in rs:
            m, u = fnum(r[im]), fnum(r[iu])
            if not (math.isfinite(m) and math.isfinite(u)): continue
            a = out.setdefault((s, r[inn], int(r[iy])), [0.0, 0.0]); a[0] += m; a[1] += u
    return {k: v[0] / v[1] for k, v in out.items() if v[1] > 0}
def med(xs):
    xs = sorted(xs); n = len(xs)
    return float('nan') if n == 0 else (xs[n // 2] if n % 2 else 0.5 * (xs[n // 2 - 1] + xs[n // 2]))
if __name__ == '__main__':
    b, a, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    mb, ma = [], []
    tb, ta = r1(b, s0, n, mb), r1(a, s0, n, ma)
    cb, ca = r2(b, s0, n, mb), r2(a, s0, n, ma)
    print(f'欠け 基線 {len(mb)}・腕 {len(ma)}' + ''.join(f'\n  欠け: {p}' for p in mb + ma))
    print('R1 10 年\t国×四半期（基線/腕）\t工場の労働の値段が 1e-3 未満の州を持つ国×四半期（基線/腕）\t農場の同じ数（基線/腕）')
    for dec in sorted(set(tb) | set(ta)):
        x, y = tb.get(dec, [0, 0, 0]), ta.get(dec, [0, 0, 0])
        print(f'R1 {dec}\t{x[0]}/{y[0]}\t{x[1]}/{y[1]}\t{x[2]}/{y[2]}')
    sx = [sum(v[i] for v in tb.values()) for i in range(3)]; sy = [sum(v[i] for v in ta.values()) for i in range(3)]
    print(f'R1 全期\t{sx[0]}/{sy[0]}\t{sx[1]}/{sy[1]}\t{sx[2]}/{sy[2]}')
    for lo, hi in ((1783, 1850), (1851, 1900), (1901, 1950)):
        rs = [ca[k] / cb[k] for k in cb if k in ca and lo <= k[2] <= hi and cb[k] > 0]
        print(f'R2 {lo}〜{hi}\t国×年の組 {len(rs)}\t建てた 1 単位あたりの払い 腕÷基線の中央値 {med(rs):.4g}')
