# (1917) c269mt の紙の台本：goods.json と口の値（労働の量）から基本の値段を独立に組む（Catalog の緩和 24 回の写し・SimCore を呼ばない）。
# 形は scripts/instruments/c185s2/refprice_paper.py（(1569) s2）。候補ごとに、肉←畜産・干物←漁獲の量と、加工肉・干物の加工の労働を上書きする。
# 使い方: python -I -X utf8 refprice_paper_mt.py <goods.json> [候補名 ...]   候補＝now（今の goods.json の値・労働 0.5）・ro（案ロ）・i（案イ）・ha（案ハ）
#   ro_md2＝農の口を戻した（家内工業の行だけ 0.4）・ro_md3＝肉の歩留まりを戻した（畜産 0.6）
import json, sys
FACTORY_VA, RGO_VA, ITER = 0.06, 0.34, 24
def service_ref(name):
    return {'労働力': 0.5, '軍事力': 0.5, '農業労働力': 0.5, '高度労働力': 0.8}.get(name, 0.6)
ADVLAB = {'電力': 0.15}
for n in ['機械','蒸気機関','家電','汽船','軍艦','機関車','送電網','機関銃','装甲艦','戦車','弩級艦','内燃機関']: ADVLAB[n] = 0.10
for n in ['鉄','鋼','銅','鉛','セメント','ガラス','硫酸','ソーダ灰','火薬']: ADVLAB[n] = 0.05
# (肉←畜産, 干物←漁獲, 加工肉の工場の労働, 干物の工場の労働, 加工肉の農の口, 干物の農の口)；None＝goods.json の値のまま
CAND = {
    'now':    (None, None, 0.5, 0.5, 0.4, 0.4),
    'base':   (0.6, 0.7, 0.5, 0.5, 0.4, 0.4),
    'i':      (4.6, 2.9, 0.5, 0.5, 0.4, 0.4),
    'ro':     (2.2, 2.2, 2.0, 1.3, 2.0, 1.3),
    'ha':     (0.6, 0.7, 3.1, 2.9, 3.1, 2.9),
    'ro_md2': (2.2, 2.2, 2.0, 1.3, 0.4, 0.4),
    'ro_md3': (0.6, 2.2, 2.0, 1.3, 2.0, 1.3),
}
FOOD8 = ['パン', '加工肉', '干物', '缶詰', '米', '野菜', 'ジャガイモ', 'トウモロコシ']
def build(goods, cand):
    qm, qf, lpm, ldf, fpm, fdf = CAND[cand]
    ids = {g['name']: g['id'] for g in goods}
    def labor(g):
        return {'小麦粉': 0.05, 'パン': 0.25, '加工肉': lpm, '干物': ldf}.get(g['name'], 0.5)
    def farm(g):
        return {'米': 0.88, '加工肉': fpm, '干物': fdf}.get(g['name'], 0.4)
    def inputs(g):
        out = []
        for i in g['inputs']:
            q = i['qtyPerOutput']
            if g['name'] == '肉' and i['goodId'] == ids['畜産'] and qm is not None: q = qm
            if g['name'] == '干物' and i['goodId'] == ids['漁獲'] and qf is not None: q = qf
            out.append((i['goodId'], q))
        return out
    n = max(g['id'] for g in goods) + 1
    rp = [0.0] * n
    for g in goods:
        rp[g['id']] = service_ref(g['name']) if g['tier'] == 'Service' else (RGO_VA + farm(g) * service_ref('農業労働力')) if not g['inputs'] else FACTORY_VA
    for _ in range(ITER):
        for g in goods:
            if g['tier'] == 'Service' or not g['inputs']: continue
            c = FACTORY_VA + labor(g) * service_ref('労働力') + ADVLAB.get(g['name'], 0.02) * service_ref('高度労働力')
            for gid, q in inputs(g):
                if 0 <= gid < n: c += q * rp[gid]
            rp[g['id']] = c
    # 家内工業の行の 1 単位の費用（投入×基本の値段＋農の口×農業労働力の値）
    byname = {g['name']: g for g in goods}
    home = {}
    for nm in ('加工肉', '干物'):
        g = byname[nm]
        home[nm] = sum(q * rp[gid] for gid, q in inputs(g)) + farm(g) * service_ref('農業労働力')
    return rp, ids, home
def main():
    goods = json.load(open(sys.argv[1], encoding='utf-8-sig'))
    cands = sys.argv[2:] or list(CAND)
    base, ids, _ = build(goods, 'base')
    names = {g['id']: g['name'] for g in goods}
    print('候補\t肉\t加工肉\t干物\t缶詰\tパン\t加工肉÷パン\t干物÷パン\t家内の加工肉÷工場\t家内の干物÷工場\t動く財（基線＝畜産 0.6・漁獲 0.7・労働 0.5 との差）')
    for c in cands:
        rp, _, home = build(goods, c)
        moved = [names[i] for i in range(len(rp)) if i in names and abs(rp[i] - base[i]) > 1e-12]
        P = lambda nm: rp[ids[nm]]
        print(f"{c}\t{P('肉'):.6f}\t{P('加工肉'):.6f}\t{P('干物'):.6f}\t{P('缶詰'):.6f}\t{P('パン'):.6f}\t{P('加工肉')/P('パン'):.4f}\t{P('干物')/P('パン'):.4f}\t{home['加工肉']/P('加工肉'):.4f}\t{home['干物']/P('干物'):.4f}\t{len(moved)} {'・'.join(moved)}")
    print('食の 8 財の栄養：' + '・'.join(f"{g['name']} {g['nutrition']}" for g in goods if g['name'] in FOOD8) + f"\t栄養が正の財の数 {sum(1 for g in goods if g['nutrition'] > 0)}")
if __name__ == '__main__':
    main()
