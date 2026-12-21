# (1569) s2 の紙の台本：goods.json と口の値（労働の量・挽きの歩留まり）から参照の値を独立に組む（Catalog の緩和 24 回の写し・SimCore を呼ばない）。
# 使い方: python -I -X utf8 refprice_paper.py <goods.json> [候補名 ...]   候補＝now・A・B・s2（この線のデータ）・s2_nolabor_rice ほか下の表
import json, sys
FACTORY_VA, RGO_VA, ITER = 0.06, 0.34, 24
LABOR, FARM, ADV, MIL = 104, 107, 103, 117  # 下で goods.json の名から引き直す
def service_ref(name):
    return {'労働力': 0.5, '軍事力': 0.5, '農業労働力': 0.5, '高度労働力': 0.8}.get(name, 0.6)
ADVLAB = {'電力': 0.15}
# (2144) c324rs 今の口（Catalog.AdvLaborPerOutput）に合わせた：家電→電化製品・弩級艦→弩級戦艦・送電網（消えた財）を外した。
for n in ['機械','蒸気機関','電化製品','汽船','軍艦','機関車','機関銃','装甲艦','戦車','弩級戦艦','内燃機関']: ADVLAB[n] = 0.10
for n in ['鉄','鋼','銅','鉛','セメント','ガラス','硫酸','ソーダ灰','火薬']: ADVLAB[n] = 0.05
CAND = {  # (粉ひきの労働, パン焼きの労働, 挽きの歩留まり〔麦/小麦粉〕, 米の農の労働)
    'now': (0.5, 0.5, 1.0, 0.4),
    'A':   (0.1, 0.25, 1.0, 0.4),
    'B':   (0.1, 0.25, 1.3, 0.4),
    'yield_only': (0.5, 0.5, 1.3, 0.4),
    's2':  (0.05, 0.25, 1.3, 0.88),
    's2_rice_now': (0.05, 0.25, 1.3, 0.4),
    's2_rice_lo': (0.05, 0.25, 1.3, 0.59),
    's2_rice_hi': (0.05, 0.25, 1.3, 1.18),
    'cur': (0.05, 0.25, None, 0.88),   # (2144) c324rs 今の口（Catalog.LaborPerOutputOf・FarmLaborPerOutputOf）＝歩留まりは goods.json のまま
}
# (2144) c324rs 今の口の加工肉 2.0・干物 1.3（Catalog.cs の LaborPerOutputOf と FarmLaborPerOutputOf・(1917) c269mt）。
LABOR_FIXED = {'加工肉': 2.0, '干物': 1.3}
def refprices(goods, cand):
    lm, lb, y, lr = CAND[cand]
    byname = {g['name']: g for g in goods}
    ids = {g['name']: g['id'] for g in goods}
    def labor(g):
        return lm if g['name'] == '小麦粉' else lb if g['name'] == 'パン' else LABOR_FIXED.get(g['name'], 0.5)
    def farm(g):
        return lr if g['name'] == '米' else LABOR_FIXED.get(g['name'], 0.4)
    def inputs(g):
        out = []
        for i in g['inputs']:
            q = i['qtyPerOutput']
            if y is not None and g['name'] == '小麦粉' and i['goodId'] == ids['麦']: q = y
            out.append((i['goodId'], q))
        return out
    n = max(g['id'] for g in goods) + 1
    rp = [0.0] * n
    sref = lambda name: service_ref(name)
    for g in goods:
        rp[g['id']] = sref(g['name']) if g['tier'] == 'Service' else (RGO_VA + farm(g) * sref('農業労働力')) if not g['inputs'] else FACTORY_VA
    for _ in range(ITER):
        for g in goods:
            if g['tier'] == 'Service' or not g['inputs']: continue
            c = FACTORY_VA + labor(g) * sref('労働力') + ADVLAB.get(g['name'], 0.02) * sref('高度労働力')
            for gid, q in inputs(g):
                if 0 <= gid < n: c += q * rp[gid]
            rp[g['id']] = c
    return rp, ids
def main():
    goods = json.load(open(sys.argv[1], encoding='utf-8-sig'))
    if len(sys.argv) > 2 and sys.argv[2] == '--table':   # (2144) c324rs 全ての財の参照の値（小数 6 桁）＝試験の表と突き合わせる
        rp, ids = refprices(goods, sys.argv[3] if len(sys.argv) > 3 else 'cur')
        for g in goods: print(f"{g['name']}\t{rp[g['id']]:.6f}")
        return
    cands = sys.argv[2:] or list(CAND)
    base, ids = refprices(goods, 'now')
    names = {g['id']: g['name'] for g in goods}
    print('候補\t麦\t小麦粉\tパン\t米\t参照のR(パン÷米)\t動く財の数')
    for c in cands:
        rp, _ = refprices(goods, c)
        moved = [i for i in range(len(rp)) if abs(rp[i] - base[i]) > 1e-12]
        print(f"{c}\t{rp[ids['麦']]:.4f}\t{rp[ids['小麦粉']]:.4f}\t{rp[ids['パン']]:.4f}\t{rp[ids['米']]:.4f}\t{rp[ids['パン']]/rp[ids['米']]:.3f}\t{len(moved)}")
    if 's2' in cands:
        rp, _ = refprices(goods, 's2')
        print('\n# s2 で参照の値が動く財（今→s2・比）')
        for i in range(len(rp)):
            if abs(rp[i] - base[i]) > 1e-12: print(f"{names[i]}\t{base[i]:.4f}\t{rp[i]:.4f}\t{rp[i]/base[i]:.3f}")
if __name__ == '__main__': main()
