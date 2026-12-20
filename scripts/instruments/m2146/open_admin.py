# (2146) 合流の記録（rs の反証役 v 中 1・v2 中 1）：開幕（1783〜1790 年）の行政の充足 adminFillShare と税（直接税＋間接）を、基線と腕で国ごとに並べる（fiscal_s・種ごとの平均→種の平均）。
#   python -I -X utf8 open_admin.py <基線の生> <腕の生> <種の起点> <種の数> [<年の終わり=1790>]
import sys, os, csv
base, arm, sb, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
ye = int(sys.argv[5]) if len(sys.argv) > 5 else 1790
def read(d, s):
    p = os.path.join(d, f'fiscal_s{s}.tsv'); out = {}
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            y = int(row[ix['year']])
            if y > ye: continue
            try:
                a = float(row[ix['adminFillShare']]); t = float(row[ix['directTaxNetPerMonth']]) + float(row[ix['indirectRevenuePerMonth']])
            except ValueError: continue
            o = out.setdefault(row[ix['nation']], [0.0, 0.0, 0]); o[0] += a; o[1] += t; o[2] += 1
    return {k: (v[0] / v[2], v[1] / v[2]) for k, v in out.items() if v[2]}
agg = {}
for s in range(sb, sb + n):
    b, a = read(base, s), read(arm, s)
    if b is None or a is None: print(f'種 {s}: 無い'); continue
    for k in b:
        if k in a: agg.setdefault(k, []).append((b[k], a[k]))
print(f'開幕 1783〜{ye} 年の平均（種 {sb}〜{sb+n-1}）：国・種の数・行政の充足 基線→腕（比）・税（直接＋間接・月） 基線→腕（比）')
rows = []
for k, v in agg.items():
    ba = sum(x[0][0] for x in v) / len(v); aa = sum(x[1][0] for x in v) / len(v)
    bt = sum(x[0][1] for x in v) / len(v); at = sum(x[1][1] for x in v) / len(v)
    rows.append((k, len(v), ba, aa, bt, at))
rows.sort(key=lambda r: -r[4])
for k, m, ba, aa, bt, at in rows[:25]:
    ra = aa / ba if ba else float('nan'); rt = at / bt if bt else float('nan')
    print(f'{k}\t{m}\t{ba:.4f}→{aa:.4f}（{ra:.3f}）\t{bt:.4g}→{at:.4g}（{rt:.3f}）')
