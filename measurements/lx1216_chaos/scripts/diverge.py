#!/usr/bin/env python3
"""長い走り（1783〜1950・672 四半期）の、ずらした腕とずらさない腕の差。使い方：diverge.py <runs> <出力のフォルダ>
物差し：主要 8 国（報告の「大国 8」＝HistoricalReference に GdpRank1913 がある国）の
  人口 totalPopulationK・名目 GDP nominalGdpPerYear（nation 表）・国庫 treasuryStock（stock 表）・主食の値段（pxgoods 表の Staple の段の財の priceMean の幾何平均・両方の腕で動きのある財だけ）。
国は四半期 0 の nation 表の名前から nationUid を取り、その番号で追う（名前が変わっても追える）。片方の腕で国が消えたら差＝1。
相対の差＝|a−b|÷max(|a|,|b|)。計器の表は有効 10 桁で書かれるので、1e-10 より小さい差は見えない。"""
import csv, glob, math, os, statistics, sys

RUNS, OUT = sys.argv[1], sys.argv[2]
MAJ = ['フランス', '日本', 'イギリス', 'アメリカ', 'ロシア', 'プロイセン', 'オーストリア', 'サルデーニャ＝ピエモンテ']
ARMS = {'pas': 'PriceAdjustSpeed', 'ffs': 'FoodFillSmoothing', 'ies': 'InflationExpectationSmoothing', 'exb': 'ExpansionWillBourgeois', 'dis': 'DiscoveryOwnHalfPerMonth'}
METRICS = ['人口', 'GDP', '国庫', '主食の値段']
TH = [1e-6, 1e-3, 1e-2]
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


def load(d, s):
    """(q, uid) -> {metric: value}、uid -> 名前（q0）、(q, 名前) -> uid。"""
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


def rel(a, b):
    if a is None or b is None or math.isnan(a) or math.isnan(b):
        return math.nan
    if a == b:
        return 0.0
    return abs(a - b) / max(abs(a), abs(b))


cache = {}
out_q, out_th, out_y = [], [], []
seeds = sorted({int(os.path.basename(p)[1:]) for p in glob.glob(os.path.join(RUNS, 'base', 's*')) if os.path.exists(os.path.join(p, 'done.txt'))})
for s in seeds:
    bv, bn, bs = load(os.path.join(RUNS, 'base', f's{s}'), s)
    uids = [u for u, n in bn.items() if n in MAJ]
    maxq = max(q for q, _ in bv)
    for arm, coef in ARMS.items():
        d = os.path.join(RUNS, arm, f's{s}')
        if not os.path.exists(os.path.join(d, 'done.txt')):
            continue
        av, an, as_ = load(d, s)
        series = {m: [] for m in METRICS + ['全部']}
        for q in range(0, maxq + 1):
            per = {m: [] for m in METRICS}
            for u in uids:
                x, y = bv.get((q, u)), av.get((q, u))
                if x is None and y is None:
                    continue
                if x is None or y is None:
                    for m in METRICS:
                        per[m].append(1.0)
                    continue
                for m in ['人口', 'GDP', '国庫']:
                    v = rel(x.get(m), y.get(m))
                    if not math.isnan(v):
                        per[m].append(v)
                ga, gb = bs.get((q, u), {}), as_.get((q, u), {})
                common = sorted(set(ga) & set(gb))
                if common:
                    la = math.exp(statistics.mean(math.log(ga[g]) for g in common))
                    lb = math.exp(statistics.mean(math.log(gb[g]) for g in common))
                    per['主食の値段'].append(rel(la, lb))
            allv = []
            for m in METRICS:
                v = max(per[m]) if per[m] else math.nan
                series[m].append(v)
                if not math.isnan(v):
                    allv.append(v)
                out_q.append([s, arm, q, 1783 + q / 4, m, v, statistics.median(per[m]) if per[m] else math.nan])
            series['全部'].append(max(allv) if allv else math.nan)
        for m, ser in series.items():
            row = [s, arm, coef, m]
            for th in TH:
                k = next((q for q, v in enumerate(ser) if not math.isnan(v) and v > th), None)
                row.append('超えない' if k is None else f'q{k}（{1783 + k // 4} 年）')
            k1800 = [v for q, v in enumerate(ser) if q < 4 * (1800 - 1783) and not math.isnan(v)]
            row.append(max(k1800) if k1800 else math.nan)
            row.append(ser[0] if ser else math.nan)
            out_th.append(row)
        for y in [1783, 1784, 1785, 1790, 1800, 1820, 1850, 1880, 1900, 1913, 1930, 1950]:
            q = 4 * (y - 1783)
            if q < len(series['全部']):
                out_y.append([s, arm, y] + [series[m][q] for m in METRICS + ['全部']])


def f(x):
    if isinstance(x, float):
        return 'nan' if math.isnan(x) else f'{x:.3g}'
    return str(x)


def write(name, hdr, data):
    with open(os.path.join(OUT, name), 'w', encoding='utf-8', newline='\n') as fo:
        fo.write('\t'.join(hdr) + '\n')
        for r in data:
            fo.write('\t'.join(f(x) for x in r) + '\n')


write('1a_thresholds.tsv', ['種', '腕', 'ずらした係数', '物差し', '1e-6 を初めて超えた四半期', '1e-3 を', '1e-2 を', '1783〜1799 年の最大', '1783 年の頭（q0）の差'], out_th)
write('1b_by_year.tsv', ['種', '腕', '年の頭', *[m + '（8 国の最大）' for m in METRICS], '全部の最大'], out_y)
write('1c_by_quarter.tsv', ['種', '腕', '四半期', '年', '物差し', '8 国の最大', '8 国の中央値'], out_q)

# ---- 種どうしの差（ずらさない腕の種 i と種 j）＝「種を変えた時の差」の目安 ----
out_seed = []
for i in seeds:
    for j in seeds:
        if j <= i:
            continue
        av, an, _ = load(os.path.join(RUNS, 'base', f's{i}'), i)
        bv, bn, _ = load(os.path.join(RUNS, 'base', f's{j}'), j)
        ua = {n: u for u, n in an.items() if n in MAJ}
        ub = {n: u for u, n in bn.items() if n in MAJ}
        for y in [1783, 1784, 1785, 1790, 1800, 1820, 1850, 1880, 1900, 1913, 1930, 1950]:
            q = 4 * (y - 1783)
            row = [f'{i}対{j}', y]
            allv = []
            for m in ['人口', 'GDP', '国庫']:
                ds = []
                for n in MAJ:
                    x, z = av.get((q, ua.get(n))), bv.get((q, ub.get(n)))
                    if x is None or z is None:
                        ds.append(1.0); continue
                    v = rel(x.get(m), z.get(m))
                    if not math.isnan(v):
                        ds.append(v)
                row.append(max(ds) if ds else math.nan); allv += ds
            row.append(max(allv) if allv else math.nan)
            out_seed.append(row)
write('1d_seed_vs_seed.tsv', ['種の組', '年の頭', '人口（8 国の最大）', 'GDP（8 国の最大）', '国庫（8 国の最大）', '全部の最大'], out_seed)
print('seeds', seeds)
