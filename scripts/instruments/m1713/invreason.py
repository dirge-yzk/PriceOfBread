# (1713) 合流：侵略の門（World.CanInvade）の理由の数え（warentry_s の r_* 列・10 種の和）を基準と腕で並べる（記録だけ・門にしない）。
#   python -X utf8 -I invreason.py <基準の生> <腕の生> <種の起点> [種の数=10]
#   r_ok＝門を通った評価・r_will＝余剰戦力・r_mil＝兵力・r_ship＝船・r_sea＝制海権・r_canned＝糧食（缶詰）が不足。
import sys, os
cols = ['r_ok', 'r_will', 'r_mil', 'r_ship', 'r_sea', 'r_canned', 'r_maxDep', 'r_atWar', 'r_ally', 'r_weak', 'r_dependent']
base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3]); n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
for name, d in [('基準', base), ('腕', arm)]:
    tot = {k: 0.0 for k in cols}; read = 0
    for s in range(sb, sb + n):
        p = os.path.join(d, f'warentry_s{s}.tsv')
        if not os.path.exists(p): continue
        read += 1
        L = open(p, 'rb').read().decode('utf-8').replace('\r', '').split('\n')
        h = L[0].split('\t'); ix = {k: h.index(k) for k in cols if k in h}
        for l in L[1:]:
            if not l: continue
            c = l.split('\t')
            for k, i in ix.items():
                try: tot[k] += float(c[i])
                except ValueError: pass
    print(f'{name}（種 {read}/{n}）: ' + '・'.join(f'{k} {tot[k]:.0f}' for k in cols))
