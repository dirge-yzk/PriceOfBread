# (2394) 腕 Z の検算の台本（--rewritten-tables priceelas_s@scripts/instruments/c379pf/chk_pf.py）：線 c379pf の宣言〈食の予算に縛られた層の弾力を、量＜必要だけでなく、籠の費用が手元に届いたか（相対 1e-9）でも分ける。
#   変わるのは priceelas_s の hhElasW と hhFoodNoTVal だけ・食の財（goods.json で nutrition＞0）の行だけ〉を確かめる。
#   python -I -X utf8 chk_pf.py <基準の priceelas_s> <腕の priceelas_s>    合えば 0（1 行の要約）・合わなければ 1
# 基準の生の持ち方（D:/PoB_work/keep_2392/base_ins）：priceelas_s<種>.tsv・見出し 1 行＋年の行と warm の行・23 列（右端が yZeroRows）。
# 検算：見出しと行の数と順（year・nation・good）が同じ・hhElasW と hhFoodNoTVal 以外の列は字で一致・食でない財の行は全列一致・値は有限で 0 以上（hhElasW は丸めの幅 1e-9 を許す）・変わった行が 1 つ以上。
import sys, json, os
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], L[1:]
def die(m): print('外れ：' + m); sys.exit(1)
here = os.path.dirname(os.path.abspath(__file__)); root = os.path.normpath(os.path.join(here, '..', '..', '..'))
food = {g['name'] for g in json.load(open(os.path.join(root, 'PriceOfBread.SimCore', 'goods.json'), encoding='utf-8-sig')) if g.get('nutrition', -1) > 0}
(h, b), (k, a) = rd(sys.argv[1]), rd(sys.argv[2])
if h != k: die('見出し')
if len(b) != len(a): die(f'行の数 {len(b)}→{len(a)}')
ie, iN = h.index('hhElasW'), h.index('hhFoodNoTVal'); chg = 0; nonfood = 0; sb = sa = 0.0; cb = ca = 0.0
for x, y in zip(b, a):
    if x[:3] != y[:3]: die('行の並び ' + '・'.join(x[:3]))
    for i in range(len(h)):
        if i in (ie, iN): continue
        if x[i] != y[i]: die(f'{h[i]} が違う ' + '・'.join(x[:3]))
    for i in (ie, iN):
        v = float(y[i])
        if not (v == v and abs(v) != float('inf')) or v < -1e-9: die(f'{h[i]} が有限でない・負 ' + '・'.join(x[:3]))
    if x[2] not in food:
        nonfood += 1
        if x[ie] != y[ie] or x[iN] != y[iN]: die('食でない財の行が変わった ' + '・'.join(x[:3]))
    elif x[ie] != y[ie] or x[iN] != y[iN]:
        chg += 1; sb += float(x[ie]); sa += float(y[ie]); cb += float(x[iN]); ca += float(y[iN])
if not chg: die('変わった行が 1 つも無い（直しが効いていない）')
print(f'行 {len(b)}（食でない {nonfood}）は hhElasW・hhFoodNoTVal 以外が字で一致・変わった食の行 {chg}・hhElasW の和の比 {sa / sb if sb else float("nan"):.4f}・hhFoodNoTVal の和 {cb:.4g}→{ca:.4g}')
