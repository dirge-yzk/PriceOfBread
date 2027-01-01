# (2445) c392ps 紙の台本：手の盤で、着手前の式（旧）と新しい式の請求を並べる。エンジンは呼ばない。python -I -X utf8 paper.py
def old_edu(spent, regrow): return regrow * max(0, spent)
def new_edu(price, fund, need, bought, made): return price * min(fund * max(0, need - bought), max(0, made - bought))
def new_med(price, mono, dist, cover, bought): return price * (1 + (mono + dist)) * cover * bought
rows = [
 ('G1 値段 2',            26.0, old_edu(7, 1),   new_edu(2, .5, 30, 4, 1000)),
 ('G1 値段 4',            52.0, old_edu(7, 1),   new_edu(4, .5, 30, 4, 1000)),
 ('G2 産出 0',             0.0, old_edu(7, 1),   new_edu(2, .5, 30, 4, 0)),
 ('G2 産出が戻る',        26.0, old_edu(7, 1),   new_edu(2, .5, 30, 4, 1000)),
 ('G3 必要 7（欲しい 3）',  3.0, old_edu(7, 1),   new_edu(1, 1, 7, 4, 10)),
 ('G3 必要 24（欲しい 20）', 6.0, old_edu(7, 1),  new_edu(1, 1, 24, 4, 10)),
 ('G4 薬代 割合 .4',      78.6, old_edu(0, 1),   new_med(3, .21, .1, .4, 50)),
 ('G4 薬代 割合 0',        0.0, old_edu(7, 1),   new_med(3, .21, .1, 0, 50)),
 ('G4 上げた最初の月 .2', 39.3, old_edu(0, 1),   new_med(3, .21, .1, .2, 50)),
 ('G8 先月の率 .25',      26.0, old_edu(7, 4),   new_edu(2, .5, 30, 4, 1000)),
]
ng = 0
print('盤\t期待（手の数）\t着手前\t新しい式')
for n, e, o, v in rows:
    ng += abs(v - e) > 1e-9 or abs(o - e) <= 1e-9
    print(f'{n}\t{e}\t{o:.4f}（{"緑" if abs(o - e) <= 1e-9 else "赤"}）\t{v:.4f}（{"緑" if abs(v - e) <= 1e-9 else "赤"}）')
# 軍：予算 B・平時の必要 N・戦時の上乗せ X・燃料（平時 f・上乗せ 2f）。単位 u・値段の門 1。旧は割りの分母に燃料が無い
def army(B, N, X, f, fuel_in):
    n, x = N + (f if fuel_in else 0), X + (2 * f if fuel_in else 0)
    a, b = min(1, B / n), min(1, max(0, B - n) / x)
    return (N + f) * a + (X + 2 * f) * b
f = .05 * .9   # 原油の参照の値段は仮に 0.9（桁だけ見る）
o, v = army(9, 4.3992, 6.242, f, False), army(9, 4.3992, 6.242, f, True)
print(f'G6 陸の払い（予算 9）\t9.0\t{o:.4f}（{"緑" if o <= 9 * (1 + 1e-9) else "赤"}）\t{v:.4f}（{"緑" if v <= 9 * (1 + 1e-9) else "赤"}）')
print('判定：' + ('そろう' if ng == 0 and o > 9 and v <= 9 * (1 + 1e-9) else '食い違い'))
