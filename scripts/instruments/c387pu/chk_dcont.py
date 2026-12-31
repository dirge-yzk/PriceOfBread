# (2427) 腕 Z の検算の台本（--rewritten-tables dcont_s@scripts/instruments/c387pu/chk_dcont.py）：線 c387pu の宣言〈闘争度の目標の内訳の 2 列は、政治の歩の時の欄でなく
#   読む時の盤面で出す。変わってよいのは dcont の milLossMeanShare と milFamineMeanShare だけ〉を確かめる。
#   python -I -X utf8 chk_dcont.py <基準の dcont_s> <腕の dcont_s>    合えば 0（1 行の要約）・合わなければ 1
# 検算：見出しと行の数が同じ・2 列のほかは字で一致・2 列は有限・列ごとの和が基準の 0.25〜4 倍（0 への倒れ・2 列の入れ替え・桁の誤りを通さないための粗い幅〈AI の推奨・確認待ち〉）。
import sys, math
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], L[1:]
def die(m): print('外れ：' + m); sys.exit(1)
(h, b), (k, a) = rd(sys.argv[1]), rd(sys.argv[2])
if h != k: die('見出し')
if len(b) != len(a): die(f'行の数 {len(b)}→{len(a)}')
cols = [h.index('milLossMeanShare'), h.index('milFamineMeanShare')]
sb = {i: 0.0 for i in cols}; sa = {i: 0.0 for i in cols}; chg = 0
for x, y in zip(b, a):
    if len(x) != len(h) or len(y) != len(h): die('列の数 ' + '・'.join(x[:3]))
    for i in range(len(h)):
        if i in cols: continue
        if x[i] != y[i]: die(f'{h[i]} が違う ' + '・'.join(x[:3]))
    for i in cols:
        v = float(y[i])
        if not math.isfinite(v): die(f'{h[i]} が有限でない ' + '・'.join(x[:3]))
        sb[i] += float(x[i]); sa[i] += v
    chg += any(x[i] != y[i] for i in cols)
for i in cols:
    if abs(sb[i]) > 1e-6 and not 0.25 <= sa[i] / sb[i] <= 4: die(f'{h[i]} の和の比 {sa[i] / sb[i]:.4g}')
print(f'行 {len(b)}・2 列のほかは字で一致・2 列が変わった行 {chg}・和の比 ' + '・'.join(f'{h[i]} {sa[i] / sb[i] if sb[i] else float("nan"):.4f}' for i in cols))
