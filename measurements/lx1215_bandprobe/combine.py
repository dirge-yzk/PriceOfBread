#!/usr/bin/env python3
"""lx1215 帯の計測：腕ごとの抜き出し（agg_arm.py の出力）から、種の中央値・最小・最大の表を作る。

使い方：PYTHONUTF8=1 python3 -I combine.py <出力のフォルダ> A=<armA.tsv> B=<armB.tsv> C=<armC.tsv>
出力：summary.tsv（腕・年・国・指標・鍵・種の数・中央値・最小・最大）
"""
import math
import os
import sys
from collections import defaultdict


def med(v):
    v = sorted(v)
    n = len(v)
    if n == 0:
        return float('nan')
    return v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2


def main():
    outdir = sys.argv[1]
    groups = defaultdict(list)
    for spec in sys.argv[2:]:
        arm, path = spec.split('=', 1)
        if not os.path.exists(path):
            continue
        with open(path, encoding='utf-8') as f:
            next(f)
            for line in f:
                seed, year, nation, metric, key, value = line.rstrip('\n').split('\t')
                v = float(value)
                groups[(arm, int(year), nation, metric, key)].append(v)
    with open(os.path.join(outdir, 'summary.tsv'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('arm\tyear\tnation\tmetric\tkey\tseeds\tmedian\tmin\tmax\tnanSeeds\n')
        for k in sorted(groups):
            v = groups[k]
            fin = [x for x in v if not (math.isnan(x) or math.isinf(x))]
            row = list(k) + [len(v), med(fin), min(fin) if fin else float('nan'), max(fin) if fin else float('nan'), len(v) - len(fin)]
            f.write('\t'.join(f'{x:.6g}' if isinstance(x, float) else str(x) for x in row) + '\n')
    print(f'{len(groups)} 組 → {os.path.join(outdir, "summary.tsv")}')


if __name__ == '__main__':
    main()
