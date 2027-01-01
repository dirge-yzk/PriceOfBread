# (2436) 腕 Z の検算の台本（--rewritten-tables mongood_s@scripts/instruments/c389mn/chk_mongood.py）：線 c389mn の宣言〈食の財の行の dem は注文で数える。
#   変わってよいのは食の財の行の activeYears・shortYears_ge0.5・noProdYears_floorRel0.01・maxShortShare・demandFloorQty だけ〉を確かめる。
#   python -I -X utf8 chk_mongood.py <基準の mongood_s> <腕の mongood_s>    合えば 0（1 行の要約）・合わなければ 1
# 検算：見出しと行の数が同じ・食でない財の行は字で一致・食の財は 5 列のほかは字で一致・5 列は有限で値域の内（maxShortShare は nan も可）。
#   (2437) 合流で足した：食の財の〈activeYears−noProdYears〉は基準と同じ。
import sys, math
FOOD = ('パン', '加工肉', '干物', '缶詰', '米', '野菜', 'ジャガイモ', 'トウモロコシ')
MAY = ('activeYears', 'shortYears_ge0.5', 'noProdYears_floorRel0.01', 'maxShortShare', 'demandFloorQty')
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], L[1:]
def die(m): print('外れ：' + m); sys.exit(1)
(h, b), (k, a) = rd(sys.argv[1]), rd(sys.argv[2])
if h != k: die('見出し')
if len(b) != len(a): die(f'行の数 {len(b)}→{len(a)}')
gi = h.index('goodName'); al = h.index('aliveYears')
may = [h.index(c) for c in MAY]
food = chg = 0; sh0 = sh1 = 0; top = 0.0
for x, y in zip(b, a):
    if len(x) != len(h) or len(y) != len(h): die('列の数 ' + '・'.join(x[:4]))
    isfood = x[gi] in FOOD
    key = '・'.join(x[:4])
    for i in range(len(h)):
        if isfood and i in may: continue
        if x[i] != y[i]: die(f'{h[i]} が違う ' + key)
    if not isfood: continue
    food += 1; chg += any(x[i] != y[i] for i in may)
    alive = int(y[al]); act, short, noprod = int(y[may[0]]), int(y[may[1]]), int(y[may[2]])
    if not (0 <= act <= alive and 0 <= short <= act and 0 <= noprod <= act): die(f'年数が値域の外 {act}/{short}/{noprod}/{alive} ' + key)
    if act - noprod != int(x[may[0]]) - int(x[may[2]]): die(f'活きた年−生産なしの年 が違う {int(x[may[0]]) - int(x[may[2]])}→{act - noprod} ' + key)   # (2437) この差は流量が床以上の年の数（MonCount）＝需要を読まない＝必ず同じ
    if y[may[3]] != 'nan':
        v = float(y[may[3]])
        if not (math.isfinite(v) and 0 <= v <= 1 + 1e-9): die(f'maxShortShare が値域の外 {y[may[3]]} ' + key)
        top = max(top, v)
    fl = float(y[may[4]])
    if not (math.isfinite(fl) and fl >= 0): die(f'demandFloorQty が値域の外 {y[may[4]]} ' + key)
    sh0 += int(x[may[1]]); sh1 += short
if not food: die('食の財の行が 1 本も無い')
print(f'行 {len(b)}・食の財の行 {food}（5 列のどれかが変わった行 {chg}）・食でない財の行は字で一致・食の不足の年の和 {sh0}→{sh1}・比の最大 {top:.4g}')
