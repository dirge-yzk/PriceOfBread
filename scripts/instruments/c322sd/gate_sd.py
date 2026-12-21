# (2133) c322sd 紙の台本：売上の分けを作った量が 0 より大きい作り手だけに（2 の 90）。読むだけ・世界を変えない。
#   python -I -X utf8 gate_sd.py <基線の ins> <腕の ins> [種の起点 1] [種の数 10]
#   門 G1（計器を消した）：腕の ins に salesplit_s*.tsv が 1 つも無い。基線（旧の形）を腕に渡すと落ちる＝旧の形で落ちる確かめ。
#   記録 R1（予言の元）：基線の salesplit_s の頭数の道（band le1e-9）の売上と、作っていない作り手へ渡った額＝新しい形で商人へ移る見込みの額。塵の帯（le1e-6・le1e-3）の売上。
#   記録 R2：名目の国内総生産の和（nation_s の nominalGdpPerYear÷4 を四半期ごとに足す）の 腕÷基線（種ごと）。門にしない（作者 2026-11-16）。
import csv, os, sys
from collections import defaultdict

base, arm = sys.argv[1], sys.argv[2]
s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
seeds = list(range(s0, s0 + ns))

def gdp(d, s):
    p = os.path.join(d, f'nation_s{s}.tsv')
    if not os.path.exists(p): return None
    t = 0.0
    with open(p, encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            v = float(r['nominalGdpPerYear'])
            if v == v: t += v / 4.0
    return t

def split(d, s):
    p = os.path.join(d, f'salesplit_s{s}.tsv')
    if not os.path.exists(p): return None
    a = defaultdict(lambda: [0, 0.0, 0.0])
    with open(p, encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            x = a[r['band']]; x[0] += 1; x[1] += float(r['revenue']); x[2] += float(r['revToNonMakers'])
    return a

armFiles = sorted(n for n in os.listdir(arm) if n.startswith('salesplit_s') and n.endswith('.tsv'))
g1 = len(armFiles) == 0
print(f'# 門 G1 計器を消した（腕の salesplit_s の数＝0）：{"通る" if g1 else "落ちる"}（腕の salesplit_s の数 {len(armFiles)}）')
print('seed\theadsRows\theadsRevenue\theadsToNonMakers\tdustRevenue\tgdpBase\tgdpArm\tgdpArmOverBase\theadsOverGdpBase')
th = 0.0
for s in seeds:
    a = split(base, s); gb = gdp(base, s); ga = gdp(arm, s)
    if a is None: hr = hv = hn = dv = float('nan')
    else:
        h = a.get('le1e-9', [0, 0.0, 0.0]); hr, hv, hn = h[0], h[1], h[2]
        dv = sum(v[1] for k, v in a.items() if k != 'le1e-9'); th += hn
    rat = ga / gb if gb and ga is not None else float('nan')
    hg = hn / gb if gb else float('nan')
    print(f'{s}\t{hr}\t{hv:.6g}\t{hn:.6g}\t{dv:.6g}\t{gb if gb is not None else "nan"}\t{ga if ga is not None else "nan"}\t{rat:.6f}\t{hg:.6g}')
print(f'# 頭数の道で作っていない作り手へ渡った額の和（基線・{ns} 種）＝{th:.6g}（予言：種あたり 3.0〜3.9e6 が新しい形で商人へ移る）')
print(f'GATE\tG1\t{"PASS" if g1 else "FAIL"}')
