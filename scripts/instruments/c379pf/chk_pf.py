# (2394) 腕 Z の検算の台本（--rewritten-tables priceelas_s@scripts/instruments/c379pf/chk_pf.py）：線 c379pf の宣言〈食の予算に縛られた層の弾力を、量＜必要だけでなく、籠の費用が手元に届いたか（相対 1e-9）でも分ける。
#   変わるのは priceelas_s の hhElasW と hhFoodNoTVal だけ・食の財（goods.json で nutrition＞0）の行だけ〉を確かめる。
#   python -I -X utf8 chk_pf.py <基準の priceelas_s> <腕の priceelas_s>    合えば 0（1 行の要約）・合わなければ 1
# 基準の生の持ち方（D:/PoB_work/keep_2392/base_ins）：priceelas_s<種>.tsv・見出し 1 行＋年の行と warm の行・23 列（右端が yZeroRows）。
# 検算：見出しと行の数と順（year・nation・good）が同じ・hhElasW と hhFoodNoTVal 以外の列は字で一致・食でない財の行は全列一致・値は有限で 0 以上（hhElasW は丸めの幅 1e-9 を許す）・変わった行が 1 つ以上。
# (2396) 足し：食の年の行の hhFoodNoTVal が基準を超えない（新しい〈縛られた〉は旧の集合を含む＝増えるはずがない・丸めの幅 1e-6）・額が在って hhElasW が hhVal と違う食の行が残る（全部の層を縛られた側へ入れる誤りを通さない）・hhElasW は額の 100 倍を超えない（桁の誤り）・0 でなかった弾力が 0 にならない。
import sys, json, os
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], L[1:]
def die(m): print('外れ：' + m); sys.exit(1)
here = os.path.dirname(os.path.abspath(__file__)); root = os.path.normpath(os.path.join(here, '..', '..', '..'))
food = {g['name'] for g in json.load(open(os.path.join(root, 'PriceOfBread.SimCore', 'goods.json'), encoding='utf-8-sig')) if g.get('nutrition', -1) > 0}
(h, b), (k, a) = rd(sys.argv[1]), rd(sys.argv[2])
if h != k: die('見出し')
if len(b) != len(a): die(f'行の数 {len(b)}→{len(a)}')
ie, iN = h.index('hhElasW'), h.index('hhFoodNoTVal'); iv = h.index('hhVal'); free = 0; chg = 0; nonfood = 0; sb = sa = 0.0; cb = ca = 0.0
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
    else:
        if float(y[iN]) > float(x[iN]) * (1 + 1e-6) + 1e-9: die('hhFoodNoTVal が基準より大きい ' + '・'.join(x[:3]))
        if float(y[ie]) > float(y[iv]) * 100 + 1e-9 and float(y[ie]) > float(x[ie]) * (1 + 1e-6): die('hhElasW が額の 100 倍を超えて増えた ' + '・'.join(x[:3]))
        if float(x[ie]) > 0 and float(y[ie]) == 0: die('hhElasW が 0 になった ' + '・'.join(x[:3]))
        free += float(y[iv]) > 0 and abs(float(y[ie]) - float(y[iv])) > 1e-6 * float(y[iv])
    if x[2] in food and (x[ie] != y[ie] or x[iN] != y[iN]):
        chg += 1; sb += float(x[ie]); sa += float(y[ie]); cb += float(x[iN]); ca += float(y[iN])
if not chg: die('変わった行が 1 つも無い（直しが効いていない）')
if not free: die('食の行の弾力が全て 1（縛られていない層が消えた）')
print(f'行 {len(b)}（食でない {nonfood}）は hhElasW・hhFoodNoTVal 以外が字で一致・変わった食の行 {chg}・弾力が 1 でない食の行 {free}・hhElasW の和の比 {sa / sb if sb else float("nan"):.4f}・hhFoodNoTVal の和 {cb:.4g}→{ca:.4g}')
