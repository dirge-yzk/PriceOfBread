# (2247) c348al の紙の台本（(2155) c328al の台本の載せ直し・加工肉 2.25）：goods.json と口の値（労働の量）から参照価格を独立に組む（Catalog の緩和 24 回の写し・SimCore を呼ばない）。
# 形は scripts/instruments/c269mt/refprice_paper_mt.py（(1917) mt）。候補ごとに、農の口（鉱物・米・加工肉・干物・残り）と工場の口（加工肉・干物）を上書きする。
# 鉱物の 13 財は名で手書きする（Catalog.IsMineral を写さない）。
# 使い方: python -I -X utf8 refprice_paper_al.py <goods.json> [候補名 ...]
#   候補＝now（今）・al（この線の形）・mu1〜mu4・mu7・mu8（突然変異の参照価格の側）・dfold（干物を 1.3 のまま）。mu3 は家内工業の 7 財だけ 0.4＝参照価格は al と同じ（家内工業の財の参照価格は工場の作り方から組む）。
import json, sys
FACTORY_VA, RGO_VA, ITER = 0.06, 0.34, 24
MINERAL = {'鉄鉱石', '石炭', '銅鉱', '鉛鉱', '金', '硫黄', '石灰石', '珪砂', '粘土', '原油', '錫鉱', '硝石', '銀'}
HOUSE7 = {'衣料', '家具', '酒', 'チーズ', '革製品', '製材', '紙'}
def service_ref(name):
    return {'労働力': 0.5, '軍事力': 0.5, '農業労働力': 0.5, '高度労働力': 0.8}.get(name, 0.6)
# 高度労働の口は番号で手書き（Catalog.cs の Id の定数を写した・名の綴りに依らない）：電力 78 は 0.15・機械の段 11 財は 0.10・素材の段 9 財は 0.05・他は 0.02
ADVLAB_ID = {78: 0.15}
for i in (46, 47, 71, 76, 77, 79, 93, 94, 110, 111, 113): ADVLAB_ID[i] = 0.10
for i in (27, 28, 29, 30, 31, 32, 33, 88, 34): ADVLAB_ID[i] = 0.05
# (鉱物, 米, 加工肉, 干物, 残り, 家内工業の 7 財, 工場の加工肉, 工場の干物)
CAND = {
    'now': (0.4, 0.88, 2.0, 1.3, 0.4, None, 2.0, 1.3),
    'al':  (0.4, 1.75, 2.25, 1.5, 0.75, None, 2.25, 1.5),
    'mu1': (0.4, 0.88, 2.25, 1.5, 0.75, None, 2.25, 1.5),  # 米を 0.88 に戻す
    'mu2': (0.4, 1.75, 2.25, 1.5, 0.4, None, 2.25, 1.5),   # 作物を 0.4 に戻し米だけ新しい値
    'mu3': (0.4, 1.75, 2.25, 1.5, 0.75, 0.4, 2.25, 1.5),   # 家内工業の 7 財だけ 0.4
    'mu4': (0.75, 1.75, 2.25, 1.5, 0.75, None, 2.25, 1.5), # 鉱物にも 0.75
    'mu7': (0.4, 1.75, 2.25, 1.5, 0.75, None, 2.0, 1.5),   # 加工肉の工場の口だけ 2.0
    'mu8': (0.4, 1.75, 2.0, 1.5, 0.75, None, 2.25, 1.5),   # 加工肉の農の口だけ 2.0
    'dfold': (0.4, 1.75, 2.25, 1.3, 0.75, None, 2.25, 1.3), # 干物を 1.3 のまま（比が 2 を割る盤）
}
def farm_port(cand, name):
    mn, rice, pm, df, rest, h7, _, _ = CAND[cand]
    if name in MINERAL: return mn
    if name == '米': return rice
    if name == '加工肉': return pm
    if name == '干物': return df
    if h7 is not None and name in HOUSE7: return h7
    return rest
def labor_port(cand, name):
    *_, lpm, ldf = CAND[cand]
    return {'小麦粉': 0.05, 'パン': 0.25, '加工肉': lpm, '干物': ldf}.get(name, 0.5)
def build(goods, cand):
    n = max(g['id'] for g in goods) + 1
    rp = [0.0] * n
    for g in goods:
        rp[g['id']] = service_ref(g['name']) if g['tier'] == 'Service' else (RGO_VA + farm_port(cand, g['name']) * service_ref('農業労働力')) if not g['inputs'] else FACTORY_VA
    for _ in range(ITER):
        for g in goods:
            if g['tier'] == 'Service' or not g['inputs']: continue
            c = FACTORY_VA + labor_port(cand, g['name']) * service_ref('労働力') + ADVLAB_ID.get(g['id'], 0.02) * service_ref('高度労働力')
            for i in g['inputs']:
                if 0 <= i['goodId'] < n: c += i['qtyPerOutput'] * rp[i['goodId']]
            rp[g['id']] = c
    return rp
def main():
    goods = json.load(open(sys.argv[1], encoding='utf-8-sig'))
    cands = sys.argv[2:] or list(CAND)
    byname = {g['name']: g for g in goods}
    ids = {g['name']: g['id'] for g in goods}
    base = build(goods, 'now')
    print('候補\tパン\t加工肉\t干物\t加工肉÷パン\t干物÷パン\t家内の加工肉÷工場\t家内の干物÷工場\t動く財の数')
    for c in cands:
        rp = build(goods, c)
        P = lambda nm: rp[ids[nm]]
        home = {}
        for nm in ('加工肉', '干物'):
            g = byname[nm]
            home[nm] = sum(i['qtyPerOutput'] * rp[i['goodId']] for i in g['inputs']) + farm_port(c, nm) * service_ref('農業労働力')
        moved = sum(1 for g in goods if abs(rp[g['id']] - base[g['id']]) > 1e-12)
        print(f"{c}\t{P('パン'):.6f}\t{P('加工肉'):.6f}\t{P('干物'):.6f}\t{P('加工肉')/P('パン'):.4f}\t{P('干物')/P('パン'):.4f}\t{home['加工肉']/P('加工肉'):.4f}\t{home['干物']/P('干物'):.4f}\t{moved}")
    print('--- 財ごとの参照価格（now → al・動く財だけ・比）')
    al = build(goods, 'al')
    for g in goods:
        a, b = base[g['id']], al[g['id']]
        if abs(a - b) > 1e-12: print(f"{g['name']}\t{a:.6f}\t{b:.6f}\t{b/a:.4f}")
    PINS = [(27, 1.4300), (28, 2.1760), (46, 4.3150), (47, 3.8963), (53, 1.3248), (54, 0.9770), (55, 2.1080), (71, 2.4122), (72, 4.0965), (78, 1.2394), (81, 1.6748), (93, 4.7188), (111, 12.1173), (113, 4.7325), (115, 0.8940), (116, 2.7475), (120, 2.0671), (121, 2.6108), (122, 2.8885)]   # m2246 の木の釘
    print('--- FullChainTests の釘（番号 今の釘 → now の紙 → al の紙）')
    for i, v in PINS: print(f"{i}\t{v}\t{base[i]:.6f}\t{al[i]:.6f}\t{'動く' if abs(al[i] / v - 1) > 0.005 else ''}")
    print('--- 農の口の表（al）：' + '・'.join(f"{nm} {farm_port('al', nm)}" for nm in ('米', '麦', '加工肉', '干物', '衣料', '鉄鉱石', '銀', 'グアノ')))
if __name__ == '__main__':
    main()
