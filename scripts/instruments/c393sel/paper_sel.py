# (2448) c393sel 紙の台本：荷が着いて値が下がる分まで売り手が値を下げる形の、試験の盤の手の数。エンジンも試験も呼ばない（値段の歩みの式は E:/PoB_work/obnext/board.py の step の写し）。
#   python -I -X utf8 paper_sel.py
# 単位：値段＝買い手の州の基準（参照×物価）の倍・量＝買い手の需要 1 か月分。F＝着値の倍・C＝払いの倍（1＋関税＋運賃＋港の料金）・言い値＝売り手の売り値。
from math import log, exp, sqrt
L = log(100)
def amp(u):
    n = min(1., abs(u) / 2.9957); return .7 + 7.3 * n * n * n
def step(P, D, S, Q, X=0.):
    """値段 P・需要 D・在庫 S・産出 Q・輸出 X の市場を 30 日進めた値段"""
    gap = (D - S) / (D + sqrt(D * max(S, 0)) + 1e-9); dr = D + X; sup = max(Q, min(Q + S + X, dr)); u0 = log(max(P, 1e-9))
    def Y1(u):
        r = exp(.5 * u); a = dr / r; b = sup * r; return 1 + (.13 * gap + .48 * (a - b) / (a + b + 1e-9)) / 30 * amp(u)
    def soft(t, h):
        a = t * t; a *= a; a *= a; return t / sqrt(sqrt(sqrt(1 + h * a)))
    if abs(u0) / L < .5:
        g = .008 * amp(u0); hs = 30
        while hs > 1 and hs * g > .1:
            hs -= 1
            while hs > 1 and 30 % hs: hs -= 1
        u = u0
        for i in range(30 // hs):
            if i and abs(u) / L >= .5: break
            y = Y1(u)
            if y <= 0: break
            t = (u + hs * log(y)) / L
            if abs(t) >= .5: break
            u = L * soft(t, hs)
        else: return exp(u)
    u = u0
    for _ in range(30):
        y = Y1(u); x = -20.72 if y <= 0 else max(u + log(y), -20.72); v = L * soft(x / L, 1)
        if abs(v - u) < 1e-12: break
        u = v
    return exp(u)
def star(b, have, top, pay):
    """先の値段が払いを割らない一番多い在庫（have〜top・二分 60 回）"""
    lp, D, Q = b
    if top <= have or step(lp, D, top, Q) >= pay: return top
    if step(lp, D, have, Q) <= pay: return have
    a, c = have, top
    for _ in range(60):
        z = .5 * (a + c)
        if step(lp, D, z, Q) >= pay: a = z
        else: c = z
    return a
def deal(lp, ask, F, C, sell, top=None, have=0., D=1., Q=0., T=None, made=None):
    """1 人の売り手との成約：（形, 単価, 払い, 量, 今の形の量）。sell(u)＝売り手の側の量と残りの小さい方・top＝上の端の単価・T＝目標・made＝産出の見込み（無ければ Q）"""
    T = D if T is None else T; made = Q if made is None else made; top = lp if top is None else top; b = (lp, D, Q); cost = lambda u: u / F * C; need = lambda u: T + D * u ** -.5 - made - have
    d = ask * F; n1 = need(top); s1 = star(b, have, have + n1, cost(top)) - have if n1 > 0 else 0.; old = max(0., min(s1, sell(top)))
    if not (s1 < n1 - 1e-12 and s1 < sell(top)): return '今のまま', top, cost(top), old, old
    q = min(need(d), sell(d))
    if q > 1e-12:
        s = star(b, have, have + q, cost(d)) - have
        if s < q - 1e-9: return '言い値', d, cost(d), s, old
    f = lambda u: step(lp, D, have + max(0., min(need(u), sell(u))), Q) - cost(u)
    a, c = d, top
    for _ in range(80):
        z = .5 * (a + c)
        if f(z) >= 0: a = z
        else: c = z
    return '間', a, cost(a), max(0., min(need(a), sell(a))), old
def row(name, *a, **k):
    r = deal(*a, **k); print(f'{name}：{r[0]}｜単価 {r[1]:.4f} 払い {r[2]:.4f} 量 {r[3]:.4f}（今の形 {r[4]:.4f}）｜受け取り {r[3] * r[1] / a[2]:.4f}（{r[4] * (k.get("top") or a[0]) / a[2]:.4f}）'); return r
if __name__ == '__main__':
    F, C = 1.32, 1.07; many = lambda u: 10.
    print('歩みの対照（試験 T0 の点）', [round(step(*x), 4) for x in ((4, 1, 0, 0), (20, 1, 0, .9), (8, 1, .4, 0), (12, 1, 1., .5, .3))])
    row('N1 言い値 6・残り 10', 20., 6., F, C, many); row('N2 言い値 2・残り 0.5', 20., 2., F, C, lambda u: .5); row('N3 言い値 2・残り 10', 20., 2., F, C, many)
    row('N4 売り手の側 0.2u−0.3', 20., 2., F, C, lambda u: max(0., .2 * u - .3)); r = row('N5 1 人目（2 人目の着値 10）', 20., 6., F, C, many, top=10.)
    row('N5 2 人目（言い値 10÷1.32・1 人目の後）', 20., 10 / F, F, C, many, have=r[3]); row('N6 値段 1.2・言い値 0.7', 1.2, .7, F, C, many)
    a = row('N8 近い方（言い値 8・F 1.298・C 1.03・2 人目の着値 11.8）', 12., 8., 1.298, 1.03, many, top=11.8); row('N8 遠い方（言い値 4・F 2.95・C 1.17）', 12., 4., 2.95, 1.17, many, have=a[3])
    row('N14 需要だけが前の月の 1/80', 21.9, 2., F, C, lambda u: 100., D=.077, Q=.077, T=6.15)
    print('— 前の線の盤（払いの倍 1）')
    for nm, lp, pay, q in (('T3', 20., 17., 0.), ('T5', 1., .85, 0.), ('T6', 20., 17., .9)):
        ask = min(.5, pay * .5); row(f'{nm} 言い値 {ask}（前の試験のまま）', lp, ask, lp / pay, 1., many, Q=q)
        row(f'{nm} 言い値が上の端の近く（着値 {lp * .999:g}）', lp, pay * .999, lp / pay, 1., many, Q=q)
