# (2146) 合流の記録（rs の反証役 v 中 1・v2 中 1）：開幕（1783〜1790 年）の行政の充足 adminFillShare と税（直接税＋間接）を、基線と腕で国ごとに並べる（fiscal_s・種ごとの平均→種の平均）。
#   python -I -X utf8 open_admin.py <基線の生> <腕の生> <種の起点> <種の数> [<年の終わり=1790>]　または　open_admin.py <腕の生>（M の既定＝基線 keep_2157/base_ins・種 1〜10）
import sys, os, csv
a = sys.argv[1:]
# (2159) c329rs の写し：既定の基線を m2157（keep_2157/base_ins・種 1〜10）にした。腕の生だけ渡せば M を読む（S11 は基線 keep_2157/a11・種 11 を渡す）
if len(a) == 1: a = ['D:/PoB_work/keep_2157/base_ins', a[0], '1', '10']
base, arm, sb, n = a[0], a[1], int(a[2]), int(a[3])
ye = int(a[4]) if len(a) > 4 else 1790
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
# (2159) 追記 2（反証役 低 3）：世界の人口加重の行（nation_s の populationK の 1783〜年の終わりの平均・基線の人口で重み）
def popk(d, s):
    p = os.path.join(d, f'nation_s{s}.tsv'); out = {}
    if not os.path.exists(p): return out
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            if int(row[ix['year']]) > ye: continue
            try: v = float(row[ix['populationK']])
            except ValueError: continue
            o = out.setdefault(row[ix['nation']], [0.0, 0]); o[0] += v; o[1] += 1
    return {k: v[0] / v[1] for k, v in out.items() if v[1]}
pw = {}
for s in range(sb, sb + n):
    for k, v in popk(base, s).items(): pw.setdefault(k, []).append(v)
wb = wa = ws = 0.0
for k, m, ba, aa, bt, at in rows:
    w = sum(pw.get(k, [0.0])) / max(1, len(pw.get(k, [])))
    if w <= 0: continue
    wb += w * ba; wa += w * aa; ws += w
if ws > 0: print(f'世界（人口加重・基線の人口）\t行政の充足 {wb/ws:.4f}→{wa/ws:.4f}（{wa/wb if wb else float("nan"):.3f}）')
