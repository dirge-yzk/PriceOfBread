# (2449) c393fue 紙の台本：門の盤の手の数を、着手前の式（今の木 0b00d5e24）と新しい式で出す。着手前の式で期待と合わない行＝赤。  python -I -X utf8 paper.py
# 単位：規模 S=1・財の値段 1。v＝武器庫の自動車÷目標、a＝先月の産出＋在庫の軍用機÷望む量、gp・gc＝軍用機と原油の値段の門、q＝市場の原油の配り率、made＝先月の原油の産出÷全量の必要
MOT, AIR, FRAC = .05, .045, .25
def old(v, a, gp, gc, q, made, war=1.0, arrive=None, chem=0.0):
    arrive = min(a, gp) if arrive is None else arrive
    m = MOT * war * gc if made > FRAC else 0.0
    f = AIR * war * gc if made > FRAC else 0.0
    plane = min(arrive, gp)
    wantA = .05 + (.02 if chem else 0)
    fill = (.05 * plane + .02 * chem) / wantA
    if f > 0: fill *= min(1, f * q / (AIR * war))
    return dict(輜重の注文=m / (MOT * war), 空軍の注文=f / (AIR * war), 空軍の払い=f * q / (AIR * war), 自動車の寄与=v, 空軍の充足=fill)
def new(v, a, gp, gc, q, made, war=1.0, arrive=None, chem=0.0):
    arrive = min(a, gp) if arrive is None else arrive
    s = min(a, 1, gp); m = v * gc; f = s * gc
    plane = min(arrive, gp); run = f * q
    wantA = .05 + (.02 if chem else 0)
    return dict(輜重の注文=m, 空軍の注文=f, 空軍の払い=min(run, plane), 自動車の寄与=min(v, m * q), 空軍の充足=(.05 * min(plane, run) + .02 * chem) / wantA)
B = [  # 門, 盤, 期待（手の数）
 ('F1 機体 0・原油の産出あり', dict(v=1, a=0, gp=1, gc=1, q=1, made=9), dict(空軍の注文=0, 空軍の払い=0, 空軍の充足=0)),
 ('F1 機体 半分・産出あり', dict(v=1, a=.5, gp=1, gc=1, q=1, made=9), dict(空軍の注文=.5, 空軍の払い=.5, 空軍の充足=.5)),
 ('F1 機体 全部・産出 0', dict(v=1, a=1, gp=1, gc=1, q=1, made=0), dict(空軍の注文=1, 空軍の払い=1, 空軍の充足=1)),
 ('F1b 機体の値段の門 .5', dict(v=1, a=1, gp=.5, gc=1, q=1, made=9), dict(空軍の注文=.5, 空軍の払い=.5, 空軍の充足=.5)),
 ('F1c 見込み 1・届くのは半分', dict(v=1, a=1, gp=1, gc=1, q=1, made=9, arrive=.5), dict(空軍の注文=1, 空軍の払い=.5, 空軍の充足=.5)),
 ('F2 自動車 0・産出あり', dict(v=0, a=1, gp=1, gc=1, q=1, made=9), dict(輜重の注文=0)),
 ('F2 自動車 半分・産出あり', dict(v=.5, a=1, gp=1, gc=1, q=1, made=9), dict(輜重の注文=.5)),
 ('F2 自動車 目標・産出 0', dict(v=1, a=1, gp=1, gc=1, q=1, made=0), dict(輜重の注文=1)),
 ('F3 産出 0・市場に原油なし', dict(v=1, a=1, gp=1, gc=1, q=0, made=0), dict(輜重の注文=1, 空軍の注文=1, 自動車の寄与=0, 空軍の充足=0)),
 ('F3b 同じ・化学兵器は届く', dict(v=1, a=1, gp=1, gc=1, q=0, made=0, chem=1), dict(空軍の充足=.02 / .07)),
 ('F4 原油が半分', dict(v=1, a=1, gp=1, gc=1, q=.5, made=0), dict(自動車の寄与=.5, 空軍の充足=.5)),
]
print('盤\t量\t期待\t着手前\t新しい式\t着手前の判じ')
for n, k, want in B:
    o, w = old(**k), new(**k); red = False
    for key, x in want.items():
        assert abs(w[key] - x) < 1e-12, (n, key, w[key], x)
        bad = abs(o[key] - x) > 1e-9; red |= bad
        print(f'{n}\t{key}\t{x:.4g}\t{o[key]:.4g}\t{w[key]:.4g}\t{"赤" if bad else "同じ"}')
    print(f'{n}\t→ 着手前の木で{"赤" if red else "緑＝門にならない"}')
P = dict(小銃=(1.0, 2.189), 弾薬=(.8, 1.486), 大砲=(.4, 2.33), 馬=(.1, .894), 汽船=(.2, 2.771125), 自動車=(.02, 4.035)); n = sum(r * p for r, p in P.values())
print(f'届かない燃料の見積もりの上の端：率 .05×目標どおりの自動車 1×原油の参照の値段 .54＝.027。基本段の必要 {n:.4f} の {.027 / n:.3%}（汽船なし {.027 / (n - .2 * 2.771125):.3%}）')
print(f'自動車の寄与の重み .02÷(2.3＋.2＋.02)＝{.02 / 2.52:.3%}（汽船なし {.02 / 2.32:.3%}）＝燃料が全く届かない時に装備の充足が減る上の端')
