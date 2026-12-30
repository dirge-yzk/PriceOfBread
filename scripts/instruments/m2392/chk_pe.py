# (2392) 腕 Z の検算の台本（--rewritten-tables priceelas_s@scripts/instruments/m2392/chk_pe.py）：線 c378pe の宣言〈warm の行の値が、助走の全ての月の和から最後の 1 月だけになる・右端に列 yZeroRows が増える・ほかは一致〉を確かめる。
#   python -I -X utf8 chk_pe.py <基準の priceelas_s> <腕の priceelas_s>    合えば 0（1 行の要約）・合わなければ 1
# year の行＝順も数も 22 列の字も同じ・yZeroRows は 0 以上で sellerRows＋yZeroRows≦clearRows。warm の行＝(国, 財) が基準の並びの順つき部分列（最後の月に需要が 0 の財の行は消えてよい）・6 つの額が基準以下（丸めの幅 1e-6）・ほかの列は同じ・yZeroRows は 0。
import sys
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], [x for x in L[1:] if x[0] == 'warm'], [x for x in L[1:] if x[0] != 'warm']
def die(m): print('外れ：' + m); sys.exit(1)
(h, bw, by), (k, aw, ay) = rd(sys.argv[1]), rd(sys.argv[2]); n = len(h)
if k != h + ['yZeroRows']: die('見出し')
if len(by) != len(ay): die(f'year の行の数 {len(by)}→{len(ay)}')
c, s = h.index('clearRows'), h.index('sellerRows'); yz = 0.0
for x, y in zip(by, ay):
    if y[:n] != x or len(y) != n + 1: die('year の行 ' + '・'.join(x[:3]))
    v = float(y[n]); yz += v
    if v < 0 or float(y[s]) + v > float(y[c]) * (1 + 1e-9): die('yZeroRows ' + '・'.join(x[:3]))
m = h.index('demMoney'); W = range(m, m + 6); it = iter(bw); sb = sa = 0.0; low = 0
for y in aw:
    x = next((x for x in it if x[:3] == y[:3]), None)
    if x is None or len(y) != n + 1 or y[n] != '0': die('warm の行 ' + '・'.join(y[:3]))
    if any(x[i] != y[i] for i in range(n) if i not in W): die('warm のほかの列 ' + '・'.join(y[:3]))
    if any(float(y[i]) > float(x[i]) * (1 + 1e-6) + 1e-9 for i in W): die('warm の額が基準より大きい ' + '・'.join(y[:3]))
    low += float(y[m]) < float(x[m]); sb += float(x[m]); sa += float(y[m])
if not low: die('warm の額が 1 行も減っていない（直しが効いていない）')
print(f'year {len(by)} 行は 22 列とも同じ・yZeroRows の和 {yz:.0f}・warm {len(bw)}→{len(aw)} 行・額が減った行 {low}・額の和の比 {sa / sb:.4f}')
