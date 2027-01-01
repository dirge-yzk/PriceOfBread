# (2427) 腕 Z の検算の台本（--rewritten-tables dcont_s@scripts/instruments/c387pu/chk_dcont.py）：線 c387pu の宣言〈闘争度の目標の内訳の 2 列は、政治の歩の時の欄でなく
#   読む時の盤面で出す。変わってよいのは dcont の milLossMeanShare と milFamineMeanShare だけ〉を確かめる。
#   python -I -X utf8 chk_dcont.py <基準の dcont_s> <腕の dcont_s>    合えば 0（1 行の要約）・合わなければ 1
# 検算：見出しと行の数が同じ・2 列のほかは字で一致・2 列は有限・腕の行ごとに milLossMeanShare ≧ 0.5×foreignRuleMassShare＋4×conscriptNewMassShare−丸めの幅 1e-6
#   （(2435) 和の比の粗い幅 0.25〜4 倍は徴兵の項が落ちても通った＝m2429/chk_dcont_rows.py の行ごとの見方へ。milFamineMeanShare の中身は有限のほか見ない）。
import sys, math
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], L[1:]
def die(m): print('外れ：' + m); sys.exit(1)
(h, b), (k, a) = rd(sys.argv[1]), rd(sys.argv[2])
if h != k: die('見出し')
if len(b) != len(a): die(f'行の数 {len(b)}→{len(a)}')
cols = [h.index('milLossMeanShare'), h.index('milFamineMeanShare')]
il, fr, cn = (h.index(c) for c in ('milLossMeanShare', 'foreignRuleMassShare', 'conscriptNewMassShare'))
chg = 0; pos = 0
for x, y in zip(b, a):
    if len(x) != len(h) or len(y) != len(h): die('列の数 ' + '・'.join(x[:3]))
    for i in range(len(h)):
        if i in cols: continue
        if x[i] != y[i]: die(f'{h[i]} が違う ' + '・'.join(x[:3]))
    for i in cols:
        v = float(y[i])
        if not math.isfinite(v): die(f'{h[i]} が有限でない ' + '・'.join(x[:3]))
    chg += any(x[i] != y[i] for i in cols)
    d = float(y[cn]); pos += d > 0
    g = .5 * float(y[fr]) + 4 * d - float(y[il])
    if not g <= 1e-6: die(f'milLossMeanShare が外国の支配と徴兵の項の和に {g:.4g} 足りない ' + '・'.join(x[:3]))
print(f'行 {len(b)}・2 列のほかは字で一致・2 列が変わった行 {chg}・徴兵の項が正の行 {pos}・行ごとの下限の破れ 0')
