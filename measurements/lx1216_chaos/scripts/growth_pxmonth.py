#!/usr/bin/env python3
"""pxmonth（助走の全ての月＋開いた後の 24 か月・挙げた 9 国）で、2 つの腕の相対の差の広がりを月ごとに。
使い方：growth_pxmonth.py <A の ins> <B の ins> <種>  → 月・列の群ごとの最大・中央値（差が 0 の升も中央値に入れる）。"""
import csv, math, os, statistics, sys

A, B, S = sys.argv[1], sys.argv[2], sys.argv[3]
GROUPS = {'物価 priceLevel': ['priceLevelIndex'], '国庫 treasury': ['treasuryStock'], 'お金 broadMoney': ['broadMoneyStock'],
          '主食の相対値段 staple': ['stapleRelPriceMedianRatio'], '階級の貯蓄 savings': None}


def load(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.DictReader(f, delimiter='\t')
        return {(x['time'], x['nation']): x for x in r}


a = load(os.path.join(A, f'pxmonth_s{S}.tsv'))
b = load(os.path.join(B, f'pxmonth_s{S}.tsv'))
times = []
for (t, n) in a:
    if t not in times:
        times.append(t)
print('月\t時\t群\t最大\t中央値\t差のある升の割合')
for i, t in enumerate(times):
    for g, cols in GROUPS.items():
        ds = []
        for (tt, n), x in a.items():
            if tt != t:
                continue
            y = b.get((tt, n))
            cs = cols if cols else [c for c in x if c.startswith('savingsStockClass')]
            for c in cs:
                if y is None:
                    ds.append(1.0)
                    continue
                try:
                    u, v = float(x[c]), float(y[c])
                except (ValueError, KeyError):
                    continue
                if math.isnan(u) or math.isnan(v):
                    continue
                ds.append(0.0 if u == v else abs(u - v) / max(abs(u), abs(v)))
        if ds:
            print(f'{i}\t{t}\t{g}\t{max(ds):.2e}\t{statistics.median(ds):.2e}\t{sum(1 for d in ds if d > 0) / len(ds):.2f}')
