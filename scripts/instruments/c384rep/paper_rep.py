# (2413) 紙の台本：着手前の木（main 06d329fbb）の式を、門の盤に当てる。どの門が〈何もしない実装〉で落ちるか。python -I -X utf8 paper_rep.py
#   着手前の甲＝逼迫（先月の支払い率 < 1 か、利払いの重さ）> 0 の時だけ 1 段（SelfPlay.cs:1121）。盤は利払い 0＝逼迫は率だけで決まる
#   着手前の乙＝賠償×先月の支払い率を現金で移し、残りを国債へ（Diplomacy.cs:2658〜2663）。国庫は見ない
import math, sys
sys.stdout.reconfigure(encoding='utf-8'); up = lambda rate: 3 if rate < 1 else 2; pay = lambda claim, rate: (claim * rate, claim * (1 - rate)); n = ok = 0
def g(name, want, got):
    global n, ok; same = want == got if not isinstance(want, tuple) else all(math.isclose(a, b, rel_tol=1e-9, abs_tol=1e-9) for a, b in zip(want, got)); n += not same; ok += same; print(f'{"着手前の木で落ちる" if not same else "着手前の木でも通る（守る性質）"}\t{name}\t門の期待 {want}\t着手前 {got}')
g('甲1 国庫 1,000・歳入 2,500・請求 3,000・率 1', 3, up(1)); g('甲2 国庫 1,600', 2, up(1)); g('甲3 率 .9 で判定も立つ', 3, up(.9)); g('甲4 国庫 0・歳入 1,200・請求 1,700・率 1', 3, up(1))
g('甲7 戦争中・門が開いている', 2, up(1)); g('甲7 戦争中・門が閉じている', 3, up(1)); g('甲7 平時・門が閉じている', 3, up(1)); g('甲8 数でない国庫', 2, up(1)); g('甲11 歳入 0', 2, up(1))
for t, w in ((17532, (17532, 58899)), (100000, (76431, 0)), (-50, (0, 76431))): g(f'乙1〜3 賠償 76,431・国庫 {t}・先月の率 .5', w, pay(76431, .5))
g('乙4 賠償 300 と 100・国庫 160（現金）', (120, 40), tuple(pay(c, .5)[0] for c in (300, 100)))
print(f'着手前の木で落ちる盤 {n}・通る盤 {ok}（通る盤は、上げすぎと旧の道の番人＝突然変異が受ける）')
