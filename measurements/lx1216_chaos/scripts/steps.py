#!/usr/bin/env python3
"""短い走り（12 四半期・全部の表）の pxmonth で、助走の 60 か月と開いた後の 24 か月の差の広がりを月ごとに。
使い方：steps.py <runs> <出力のフォルダ>
升＝挙げた 9 国×pxmonth の数の列（物価・お金・国庫・貸し・兌換・主食と日用品の相対値段・階級ごとの貯蓄と稼ぎと払い）。
月の差＝全ての升の相対の差の最大（M）と中央値。跳び＝M が前の月の 30 倍以上になった月（前の月が 0 なら 1e-10 から）。
月の番号：0〜59＝助走（暦は 1783 年の頭で止まる）・60〜83＝開いた後の 1783〜1784 年。"""
import csv, glob, math, os, statistics, sys

RUNS, OUT = sys.argv[1], sys.argv[2]
ARMS = {'pas': 'PriceAdjustSpeed', 'ffs': 'FoodFillSmoothing', 'ies': 'InflationExpectationSmoothing'}
csv.field_size_limit(10 ** 9)


def load(p):
    with open(p, encoding='utf-8', newline='') as f:
        return {(x['time'], x['nation']): x for x in csv.DictReader(f, delimiter='\t')}


th_out, jump_out, ser_out = [], [], []
for sd in sorted(glob.glob(os.path.join(RUNS, 'base_short', 's*'))):
    s = os.path.basename(sd)[1:]
    a = load(os.path.join(sd, 'ins', f'pxmonth_s{s}.tsv'))
    times = []
    for (t, n) in a:
        if t not in times:
            times.append(t)
    for arm, coef in ARMS.items():
        p = os.path.join(RUNS, f'{arm}_short', f's{s}', 'ins', f'pxmonth_s{s}.tsv')
        if not os.path.exists(p):
            continue
        b = load(p)
        M, MED, TOP = [], [], []
        for t in times:
            ds = []
            top = (0.0, '', '')
            for (tt, n), x in a.items():
                if tt != t:
                    continue
                y = b.get((tt, n))
                for c, u in x.items():
                    if c in ('time', 'nation', 'year'):
                        continue
                    try:
                        u, v = float(u), float(y[c])
                    except (ValueError, TypeError, KeyError):
                        continue
                    if math.isnan(u) or math.isnan(v):
                        continue
                    d = 0.0 if u == v else abs(u - v) / max(abs(u), abs(v))
                    ds.append(d)
                    if d > top[0]:
                        top = (d, n, c)
            M.append(max(ds)); MED.append(statistics.median(ds)); TOP.append(top)
        for i, t in enumerate(times):
            ser_out.append([s, arm, i, t, M[i], MED[i], TOP[i][1], TOP[i][2]])
        row = [s, arm, coef]
        for th in (1e-6, 1e-3, 1e-2):
            k = next((i for i, v in enumerate(M) if v > th), None)
            row.append('超えない' if k is None else f'{k} か月目（{times[k]}）')
        k = next((i for i, v in enumerate(MED) if v > 1e-3), None)
        row.append('超えない' if k is None else f'{k} か月目（{times[k]}）')
        # 跳びの間の月の伸び（跳びでない月の M の比の中央値）
        ratios = []
        for i in range(1, len(M)):
            prev = max(M[i - 1], 1e-10)
            r = max(M[i], 1e-10) / prev
            if r >= 30:
                jump_out.append([s, arm, i, times[i], prev, M[i], r, TOP[i][1], TOP[i][2]])
            elif M[i - 1] > 0 and M[i] > 0 and M[i] < 1e-2:
                ratios.append(r)
        row.append(statistics.median(ratios) if ratios else math.nan)
        row.append(sum(1 for j in jump_out if j[0] == s and j[1] == arm))
        th_out.append(row)


def f(x):
    if isinstance(x, float):
        return 'nan' if math.isnan(x) else f'{x:.3g}'
    return str(x)


def write(name, hdr, data):
    with open(os.path.join(OUT, name), 'w', encoding='utf-8', newline='\n') as fo:
        fo.write('\t'.join(hdr) + '\n')
        for r in data:
            fo.write('\t'.join(f(x) for x in r) + '\n')


os.makedirs(OUT, exist_ok=True)
write('2a_warm_thresholds.tsv', ['種', '腕', 'ずらした係数', '最大が 1e-6 を超えた月', '1e-3 を', '1e-2 を', '中央値が 1e-3 を超えた月', '跳びでない月の 1 か月の伸び（中央値・倍）', '跳び（30 倍以上）の数'], th_out)
write('2b_warm_jumps.tsv', ['種', '腕', '月', '時', '前の月の最大', 'この月の最大', '倍', '一番跳んだ国', '列'], jump_out)
write('2c_warm_series.tsv', ['種', '腕', '月', '時', '最大', '中央値', '最大の国', '最大の列'], ser_out)
