# (2159) c329rs 腕の前の反証役の中 1 への記録の行（事前登録 m2159 追記 2）：開幕の上下水道の跳ねと高度労働力の配給の落ちが、
#   盤面 S の 1 州・1 か月の型か、世界で続くかを M と S11 から読む。全て記録（止める線ではない＝A113）。
#   ① nationgood_s の 1790 年（表は 10 年ごと）：上下水道の作った量・高度労働力の充足（1−不足÷需要）を国ごとに基線→腕。
#   ② factory_s の 1783〜1790 年：工場の投入の充足 inputFillShare の国ごとの四半期の平均を基線→腕。
#   ③ ①②の世界の行（人口加重＝nation_s の populationK の 1783〜1790 年の平均）。
#   python -I -X utf8 open_water.py <基線の生> <腕の生> <種の起点> <種の数> [<年の終わり=1790>]
import sys, os, csv
a = sys.argv[1:]
if len(a) == 1: a = ['D:/PoB_work/keep_2157/base_ins', a[0], '1', '10']
base, arm, sb, n = a[0], a[1], int(a[2]), int(a[3])
ye = int(a[4]) if len(a) > 4 else 1790
def rows(p):
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        return [(ix, row) for row in r]
def fl(x):
    try: return float(x)
    except ValueError: return None
def read(d, s):
    ng = rows(os.path.join(d, f'nationgood_s{s}.tsv')); fa = rows(os.path.join(d, f'factory_s{s}.tsv')); na = rows(os.path.join(d, f'nation_s{s}.tsv'))
    if ng is None or fa is None or na is None: return None
    out = {}
    for ix, r in ng:
        if int(r[ix['year']]) != ye: continue
        g = r[ix['good']]; o = out.setdefault(r[ix['nation']], {})
        if g == '上下水道': o['water'] = fl(r[ix['producedQty']])
        elif g == '高度労働力':
            dq, sq = fl(r[ix['demandQty']]), fl(r[ix['shortageQty']])
            if dq and sq is not None: o['skill'] = 1.0 - sq / dq
    acc = {}
    for ix, r in fa:
        if int(r[ix['year']]) > ye: continue
        v = fl(r[ix['inputFillShare']])
        if v is None or v != v: continue
        x = acc.setdefault(r[ix['nation']], [0.0, 0]); x[0] += v; x[1] += 1
    for k, x in acc.items(): out.setdefault(k, {})['fill'] = x[0] / x[1]
    pp = {}
    for ix, r in na:
        if int(r[ix['year']]) > ye: continue
        v = fl(r[ix['populationK']])
        if v is None or v != v: continue
        x = pp.setdefault(r[ix['nation']], [0.0, 0]); x[0] += v; x[1] += 1
    for k, x in pp.items(): out.setdefault(k, {})['pop'] = x[0] / x[1]
    return out
KEYS = ('water', 'skill', 'fill')
agg = {}
for s in range(sb, sb + n):
    b, x = read(base, s), read(arm, s)
    if b is None or x is None: print(f'種 {s}: 無い'); continue
    for k in b:
        if k in x: agg.setdefault(k, []).append((b[k], x[k]))
def mean(v, side, key):
    xs = [t[side][key] for t in v if key in t[side] and t[side][key] is not None]
    return sum(xs) / len(xs) if xs else None
def fmt(b, x):
    if b is None or x is None: return '-'
    r = x / b if b else float('nan')
    return f'{b:.4g}→{x:.4g}（{r:.3f}）'
print(f'開幕（種 {sb}〜{sb+n-1}）：国・種の数・上下水道の作った量 {ye} 年 基線→腕（比）・高度労働力の充足 {ye} 年・工場の投入の充足 1783〜{ye} 年の平均')
res = []
for k, v in agg.items():
    m = {key: (mean(v, 0, key), mean(v, 1, key)) for key in KEYS}
    res.append((k, len(v), m, mean(v, 0, 'pop') or 0.0))
res.sort(key=lambda r: -r[3])
for k, c, m, p in res[:25]:
    print(f'{k}\t{c}\t' + '\t'.join(fmt(*m[key]) for key in KEYS))
print('世界（人口加重・基線の人口）：')
for key in KEYS:
    wb = wx = ws = 0.0
    for k, c, m, p in res:
        b, x = m[key]
        if b is None or x is None or p <= 0: continue
        wb += p * b; wx += p * x; ws += p
    if key == 'water': print(f'  {key}（世界の和）\t' + fmt(sum(m[key][0] for _, _, m, _ in res if m[key][0] is not None), sum(m[key][1] for _, _, m, _ in res if m[key][1] is not None)))
    elif ws > 0: print(f'  {key}\t' + fmt(wb / ws, wx / ws))
