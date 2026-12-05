#!/usr/bin/env python3
# (1559) c175sc probe の要約（腕の前の紙・記録）：python scripts/instruments/c175sc/probe_sc.py <probe の出力> <種の起点> <種の数>
# 入力 sc_s<種>.tsv（probe：旗 0 の軌道の四半期末・国ごと＝州の数・適格〔旗 1／旗 0〕・工業化度 5 以上の州・州の最大・同じ盤面の信号 sig0／sig1）。
import sys, csv, os, statistics as st
from collections import defaultdict
sys.stdout.reconfigure(encoding='utf-8')
D, S0, NS = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
MAIN = ['イギリス', 'フランス', 'プロイセン', 'ロシア', 'アメリカ', '日本', '清', 'オーストリア', 'オスマン']
def era(y): return '1783-1849' if y < 1850 else ('1850-1899' if y < 1900 else '1900-1950')
n = 0; g5rows = 0; g5reg = 0; elig1 = 0; mx = 0.0; mxw = ''; first = {}
chg = 0; z2p = 0; p2z = 0; rat = []; by = defaultdict(lambda: [0, 0, 0, []]); nat = defaultdict(lambda: [0, 0, []])
for s in range(S0, S0 + NS):
    p = os.path.join(D, f'sc_s{s}.tsv')
    with open(p, encoding='utf-8', newline='') as f:
        for x in csv.DictReader(f, delimiter='\t'):
            n += 1; y = int(x['year']); e = era(y)
            g = int(x['nGe5']); e1 = int(x['nElig1']); elig1 += e1; g5reg += g
            mt = float(x['maxTot']); s0 = float(x['sig0']); s1 = float(x['sig1'])
            if mt > mx: mx = mt; mxw = f"種{s} {x['nation']} {y}"
            b = by[e]; b[0] += 1
            if g > 0:
                g5rows += 1; b[1] += 1
                k = (s, x['nation'])
                if k not in first: first[k] = y
            if s0 != s1: chg += 1; b[2] += 1
            if s0 == 0 and s1 > 0: z2p += 1
            if s0 > 0 and s1 == 0: p2z += 1
            if s0 > 0: rat.append(s1 / s0); b[3].append(s1 / s0)
            if x['nation'] in MAIN:
                t = nat[x['nation']]; t[0] += 1
                if g > 0: t[1] += 1
                if s0 > 0: t[2].append(s1 / s0)
def q(v):
    if not v: return '-'
    v = sorted(v); m = len(v)
    return f'中央 {v[m//2]:.4f}・10% {v[m//10]:.4f}・90% {v[(9*m)//10]:.4f}・最小 {v[0]:.4f}・最大 {v[-1]:.4f}（{m} 行）'
print(f'P0 国×四半期 {n} 行・適格（旗 1）の州×四半期 {elig1}・そのうち工業化度 5 以上（旗 0 で外れる）{g5reg}（{g5reg/max(1,elig1):.4%}）')
print(f'P1 工業化度 5 以上の州を持つ国×四半期 {g5rows}（{g5rows/max(1,n):.4%}）・州の総工業化度の最大 {mx:.3f}（{mxw}）・5 以上に初めて届いた国×種 {len(first)}・最も早い年 {min(first.values()) if first else "-"}')
print(f'P2 同じ盤面で信号が変わる国×四半期 {chg}（{chg/max(1,n):.4%}）・0→正 {z2p}・正→0 {p2z}')
print(f'P3 信号の 旗1÷旗0（旗 0 が正の行）{q(rat)}')
for e in sorted(by):
    b = by[e]; print(f'P4 {e} 国×四半期 {b[0]}・5 以上の州あり {b[1]}・信号が変わる {b[2]}・比 {q(b[3])}')
for k in MAIN:
    if k in nat:
        t = nat[k]; print(f'P5 {k} 国×四半期 {t[0]}・5 以上の州あり {t[1]}・比 {q(t[2])}')
