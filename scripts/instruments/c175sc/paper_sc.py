#!/usr/bin/env python3
# (1559) c175sc 紙の台本（記録の読み手・門ではない）：国営の投資の州の上限と余地を消す（旗 StateInvestCapOff）。
# 使い方：python scripts/instruments/c175sc/paper_sc.py <基線の ins> <腕の ins> <種の起点> <種の数>
#   合流が M（種 1〜10）と S11（種 11〜20）にそのまま掛ける。基線と腕に同じフォルダを渡すと全ての比が 1（旗 0 の盤面での確かめ）。
# R1 国営の近代化の支出（fiscal_s の ledgerEngineerInvitePerMonth＝9 国・毎月）の和：種ごとと合計の 腕÷基線。
# R2 国ごとの 腕÷基線（9 国・期間 1783-1849／1850-1899／1900-1950）。
# R3 国の平均の工業化度（factory_s の industrializationMean・国×四半期）の最大と、5 以上・2.6 以上の国×四半期の数（州の最大の下界）。
import sys, csv, os
sys.stdout.reconfigure(encoding='utf-8')
from collections import defaultdict
B, A, S0, NS = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])

def rows(d, t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f, delimiter='\t'))

def era(y):
    y = int(y)
    return '1783-1849' if y < 1850 else ('1850-1899' if y < 1900 else '1900-1950')

def fiscal(d, s):
    r = rows(d, 'fiscal', s)
    if r is None: return None
    tot = 0.0; by = defaultdict(float); npos = 0
    for x in r:
        v = float(x['ledgerEngineerInvitePerMonth'])
        tot += v; by[(x['nation'], era(x['year']))] += v
        if v != 0: npos += 1
    return tot, by, npos

def ind(d, s):
    r = rows(d, 'factory', s)
    if r is None: return None
    mx = 0.0; who = ''; g5 = 0; g26 = 0
    for x in r:
        v = float(x['industrializationMean'])
        if v > mx: mx = v; who = f"{x['nation']} {x['year']}"
        if v >= 5: g5 += 1
        if v >= 2.6: g26 += 1
    return mx, who, g5, g26

def ratio(a, b): return a / b if b != 0 else (1.0 if a == 0 else float('inf'))

TB = TA = 0.0; BY_B = defaultdict(float); BY_A = defaultdict(float)
for s in range(S0, S0 + NS):
    fb, fa = fiscal(B, s), fiscal(A, s)
    if fb is None or fa is None: print(f'R1 種{s} 欠け'); continue
    TB += fb[0]; TA += fa[0]
    for k, v in fb[1].items(): BY_B[k] += v
    for k, v in fa[1].items(): BY_A[k] += v
    print(f'R1 種{s} 基線 {fb[0]:.6g} 腕 {fa[0]:.6g} 比 {ratio(fa[0], fb[0]):.4f} 支出≠0 の月（台帳は負＝国庫から出る向き） 基線 {fb[2]} 腕 {fa[2]}')
print(f'R1 合計 基線 {TB:.6g} 腕 {TA:.6g} 比 {ratio(TA, TB):.4f}')
for k in sorted(set(BY_B) | set(BY_A)):
    print(f'R2 {k[0]} {k[1]} 基線 {BY_B[k]:.6g} 腕 {BY_A[k]:.6g} 比 {ratio(BY_A[k], BY_B[k]):.4f}')
for s in range(S0, S0 + NS):
    ib, ia = ind(B, s), ind(A, s)
    if ib is None or ia is None: print(f'R3 種{s} 欠け'); continue
    print(f'R3 種{s} 国の平均の工業化度の最大 基線 {ib[0]:.3f}（{ib[1]}）腕 {ia[0]:.3f}（{ia[1]}）・5 以上の国×四半期 基線 {ib[2]} 腕 {ia[2]}・2.6 以上 基線 {ib[3]} 腕 {ia[3]}')
