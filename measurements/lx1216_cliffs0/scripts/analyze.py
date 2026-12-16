#!/usr/bin/env python3
"""cliffs0：門を外した腕ごとに、1e-9 ずらしの対（同じ組み上げの中で、ずらさない 0 と ffs・pas）の差の広がりを比べる。
使い方：analyze.py <runs> <出力のフォルダ>    runs/<組み上げの腕>/<0|ffs|pas>/s<種>/ins
A 月ごと（pxmonth＝暖機の 60 か月 wm0〜59＋本番の 24 か月 qm0〜23・9 国の全ての数の升）：
  月の差 M＝升の相対の差の最大。跳び＝M が前の月の 30 倍以上（前の月の下限 1e-10）。最初の跳びの月と、その月に一番跳んだ升の上位 3。
  月の番号 m：wm k → k、qm k → 60+k（qm0＝1783 年の 1 月）。
  計器の月の行は MonthSettle の末（Simulation.cs:1963 MonthClose）で書かれ、国際市場の清算（MultiNationSim.cs:667/:687）はその後＝
  m の行に出た跳びは、m−1 の月末の清算か、m の月の経済で起きた物。
B 四半期ごと（40 四半期）：主要 8 国の人口・GDP・国庫・主食の値の最大の相対の差が 1e-3・1e-2 を超えた四半期。
C 水準（ずらさない 0 の腕どうし、組み上げの腕÷基線）：世界の越境の輸入の総額（nationgood の crossImportValue・1790 年）、
  州の値と最良の着値の開き（pcost の lnPriceOverBestDelP10/P90 の中央値・1790 年）、商人と商人以外の稼ぎ（class の earnedPerMonth・9 国・q0〜q39 の和）。"""
import csv, glob, math, os, statistics, sys

RUNS, OUT = sys.argv[1], sys.argv[2]
CODES = ['base', 'g831', 'g1040', 'g1965', 'g913']
CFS = {'ffs': 'FoodFillSmoothing', 'pas': 'PriceAdjustSpeed'}
MAJ = ['フランス', '日本', 'イギリス', 'アメリカ', 'ロシア', 'プロイセン', 'オーストリア', 'サルデーニャ＝ピエモンテ']
csv.field_size_limit(10 ** 9)
os.makedirs(OUT, exist_ok=True)


def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')


def num(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return math.nan


def rel(a, b):
    if a is None or b is None or math.isnan(a) or math.isnan(b):
        return math.nan
    if a == b:
        return 0.0
    return abs(a - b) / max(abs(a), abs(b))


def mi(t):
    return int(t[2:]) if t.startswith('wm') else 60 + int(t[2:])


def run_dir(code, cf, s):
    d = os.path.join(RUNS, code, cf, f's{s}')
    return d if os.path.exists(os.path.join(d, 'done.txt')) else None


def f(x):
    if isinstance(x, float):
        return 'nan' if math.isnan(x) else f'{x:.3g}'
    return str(x)


def write(name, hdr, data):
    with open(os.path.join(OUT, name), 'w', encoding='utf-8', newline='\n') as fo:
        fo.write('\t'.join(hdr) + '\n')
        for r in data:
            fo.write('\t'.join(f(x) for x in r) + '\n')


def lab(m):
    return f'wm{m}' if m < 60 else f'qm{m - 60}'


# ---------- A 月ごと ----------
def pxm(d, s):
    out = {}
    for r in rows(os.path.join(d, 'ins', f'pxmonth_s{s}.tsv')):
        out[(mi(r['time']), r['nation'])] = r
    return out


outA, outJ, outS = [], [], []
seeds = [1, 2, 3]
for code in CODES:
    for s in seeds:
        d0 = run_dir(code, '0', s)
        if d0 is None:
            continue
        a = pxm(d0, s)
        months = sorted({m for m, _ in a})
        for cf, coef in CFS.items():
            d1 = run_dir(code, cf, s)
            if d1 is None:
                continue
            b = pxm(d1, s)
            M, CELLS = [], []
            for m in months:
                cells = []
                for (mm, n), x in a.items():
                    if mm != m:
                        continue
                    y = b.get((mm, n))
                    if y is None:
                        continue
                    for c, u in x.items():
                        if c in ('time', 'nation', 'year'):
                            continue
                        v = rel(num(u), num(y.get(c)))
                        if not math.isnan(v):
                            cells.append((v, n, c))
                cells.sort(reverse=True)
                M.append(cells[0][0] if cells else 0.0)
                CELLS.append(cells[:3])
            for i, m in enumerate(months):
                outS.append([code, cf, s, lab(m), M[i]] + [f'{c[1]}:{c[2]}' for c in CELLS[i][:1]])
            first = None
            for i in range(1, len(M)):
                prev = max(M[i - 1], 1e-10)
                r = max(M[i], 1e-10) / prev
                if r >= 30:
                    top = '；'.join(f'{n}:{c}({v:.2g})' for v, n, c in CELLS[i])
                    outJ.append([code, cf, s, lab(months[i]), prev, M[i], r, top])
                    if first is None:
                        first = (i, prev, M[i], r, top)
            row = [code, cf, s]
            if first:
                i, prev, mx, r, top = first
                row += [lab(months[i]), prev, mx, r, top]
            else:
                row += ['跳び無し', math.nan, math.nan, math.nan, '']
            for th in (1e-6, 1e-3, 1e-2):
                k = next((i for i, v in enumerate(M) if v > th), None)
                row.append('超えない' if k is None else lab(months[k]))
            outA.append(row)
write('A1_first_jump.tsv', ['組み上げの腕', 'ずらし', '種', '最初の跳びの月', '跳ぶ前の最大', '跳んだ月の最大', '倍', '跳んだ升の上位 3（国:列(差)）', '1e-6 を超えた月', '1e-3 を', '1e-2 を'], outA)
write('A2_all_jumps.tsv', ['組み上げの腕', 'ずらし', '種', '月', '前の月の最大', 'この月の最大', '倍', '跳んだ升の上位 3'], outJ)
write('A3_series.tsv', ['組み上げの腕', 'ずらし', '種', '月', '最大', '最大の升'], outS)


# ---------- B 四半期ごと ----------
def loadq(d, s):
    val, name0, byname = {}, {}, {}
    for r in rows(os.path.join(d, 'ins', f'nation_s{s}.tsv')):
        q, u = int(r['quarter']), r['nationUid']
        if q == 0:
            name0[u] = r['nation']
        byname[(q, r['nation'])] = u
        val[(q, u)] = {'人口': num(r['totalPopulationK']), 'GDP': num(r['nominalGdpPerYear'])}
    for r in rows(os.path.join(d, 'ins', f'stock_s{s}.tsv')):
        t = r['time']
        if not t.startswith('q'):
            continue
        q = int(t[1:])
        u = byname.get((q, r['nation']))
        if u is not None and (q, u) in val:
            val[(q, u)]['国庫'] = num(r['treasuryStock'])
    st = {}
    for r in rows(os.path.join(d, 'ins', f'pxgoods_s{s}.tsv')):
        t = r['time']
        if not t.startswith('q') or r['tier'] != 'Staple' or not (num(r['activeRegions']) > 0):
            continue
        q = int(t[1:])
        u = byname.get((q, r['nation']))
        p = num(r['priceMean'])
        if u is not None and p > 0:
            st.setdefault((q, u), {})[r['goodName']] = p
    return val, name0, st


outB = []
for code in CODES:
    for s in seeds:
        d0 = run_dir(code, '0', s)
        if d0 is None:
            continue
        bv, bn, bs = loadq(d0, s)
        uids = [u for u, n in bn.items() if n in MAJ]
        maxq = max(q for q, _ in bv)
        for cf in CFS:
            d1 = run_dir(code, cf, s)
            if d1 is None:
                continue
            av, an, as_ = loadq(d1, s)
            ser = []
            for q in range(maxq + 1):
                vs = []
                for u in uids:
                    x, y = bv.get((q, u)), av.get((q, u))
                    if x is None or y is None:
                        vs.append(1.0); continue
                    for m in ('人口', 'GDP', '国庫'):
                        v = rel(x.get(m), y.get(m))
                        if not math.isnan(v):
                            vs.append(v)
                    ga, gb = bs.get((q, u), {}), as_.get((q, u), {})
                    common = sorted(set(ga) & set(gb))
                    if common:
                        la = math.exp(statistics.mean(math.log(ga[g]) for g in common))
                        lb = math.exp(statistics.mean(math.log(gb[g]) for g in common))
                        vs.append(rel(la, lb))
                ser.append(max(vs) if vs else math.nan)
            row = [code, cf, s, ser[0]]
            for th in (1e-6, 1e-3, 1e-2):
                k = next((q for q, v in enumerate(ser) if not math.isnan(v) and v > th), None)
                row.append('超えない' if k is None else f'q{k}（{1783 + k // 4} 年）')
            row.append(ser[-1])
            outB.append(row)
write('B1_quarterly_thresholds.tsv', ['組み上げの腕', 'ずらし', '種', 'q0 の差', '1e-6 を超えた四半期', '1e-3 を', '1e-2 を', '最後（q39）の差'], outB)


# ---------- C 水準 ----------
def level(d, s):
    imp = 0.0
    for r in rows(os.path.join(d, 'ins', f'nationgood_s{s}.tsv')):
        v = num(r['crossImportValue'])
        if not math.isnan(v):
            imp += v
    p10, p90, p50 = [], [], []
    for r in rows(os.path.join(d, 'ins', f'pcost_s{s}.tsv')):
        a, b, c = num(r['lnPriceOverBestDelP10']), num(r['lnPriceOverBestDelP90']), num(r['bestDelRows'])
        if not math.isnan(a) and not math.isnan(b) and c > 0:
            p10.append(a); p90.append(b)
    merch, other = 0.0, 0.0
    ipc = 0.0
    for r in rows(os.path.join(d, 'ins', f'class_s{s}.tsv')):
        if not r['time'].startswith('q'):
            continue
        v = num(r['earnedPerMonth'])
        if math.isnan(v):
            continue
        if r['className'] == '商人':
            merch += v
        else:
            other += v
    for r in rows(os.path.join(d, 'ins', f'nation_s{s}.tsv')):
        v = num(r.get('importsPerClearing'))
        if not math.isnan(v):
            ipc += v
    return {'imp': imp, 'ipc': ipc, 'p10': statistics.median(p10) if p10 else math.nan,
            'p90': statistics.median(p90) if p90 else math.nan, 'rows': len(p10), 'merch': merch, 'other': other}


outC = []
lv = {}
for code in CODES:
    for s in seeds:
        d0 = run_dir(code, '0', s)
        if d0 is not None:
            lv[(code, s)] = level(d0, s)
for (code, s), x in sorted(lv.items()):
    b = lv.get(('base', s))
    if b is None:
        continue
    def ratio(k):
        return x[k] / b[k] if b[k] else math.nan
    outC.append([code, s, x['imp'], ratio('imp'), x['ipc'], ratio('ipc'),
                 x['p10'], x['p90'], math.exp(x['p90']) - 1 if not math.isnan(x['p90']) else math.nan, x['rows'],
                 x['merch'], ratio('merch'), x['other'], ratio('other')])
write('C1_levels.tsv', ['組み上げの腕', '種', '世界の越境の輸入の総額（1790 年）', '基線の何倍', '全ての国の importsPerClearing の和（q0〜q39）', '基線の何倍',
                        'ln(州の値÷最良の着値) の P10 の中央値（1790）', 'P90 の中央値', 'P90 の開き（倍−1）', '国×財の行の数',
                        '商人の稼ぎ（9 国・q0〜q39 の和）', '基線の何倍', '商人以外の稼ぎ', '基線の何倍'], outC)
print('done')
