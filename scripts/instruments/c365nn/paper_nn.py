"""(2332) c365nn の紙の盤：門の手の数と、着手前の式での値（エンジンを呼ばない）。python -I -X utf8 paper_nn.py
係数＝試験の中で置く数：物価の寄り 0.25・趨勢の寄り 0.02・為替の寄り 0.2・兌換の上がり 0.05・下がり 0.34・貿易の偏り 0。親＝物価 0.80・自己費用の物価 0.85・循環の位置 0.70・為替 1.0・平価 1.0。
m＝子の基礎貨幣÷広義の貨幣（盤で国庫＝貯蓄の和・貸し 0 → 2）。"""
S, T, X, UP, DN = 0.25, 0.02, 0.2, 0.05, 0.34
def close(conv0, gold, m, trend_conv, pos=0.70, p0=0.80, fx0=1.0, parity=1.0, basis=None):
    """trend_conv＝建国の時に趨勢を計った兌換の度合い。返り＝（度合い・物価・為替）"""
    mix = lambda c: 1 + (m - 1) * c
    trend = mix(trend_conv) / pos if pos > 0 else 0
    t = 1.0 if gold else 0.0; conv = conv0 + (UP if t > conv0 else DN) * (t - conv0)
    r = mix(conv)
    if trend <= 0: return conv, p0, fx0          # 最初の締めは基準を置くだけ
    trend += T * (r - trend); p = p0 + S * (r / trend - p0)
    fl = 1 / p; return conv, p, fx0 + X * (fl + (parity - fl) * conv - fx0)
def show(n, *a, **k): print(f'{n:58s} 度合い {close(*a, **k)[0]!r}・物価 {close(*a, **k)[1]!r}・為替 {close(*a, **k)[2]!r}')
print('門 A（兌換 1・金本位）'); show(' 新しい規則', 1, True, 2, 1); show(' 着手前（度合い 0・印なし）', 0, False, 2, 0)
show(' 写す行を計る行の後へ', 1, True, 2, 0); show(' 印だけ写さない', 1, False, 2, 1); show(' 平価を写さない（親の平価と為替 1.25）', 1, True, 2, 1, fx0=1.25)
show(' 新しい規則（親の平価と為替 1.25）', 1, True, 2, 1, fx0=1.25, parity=1.25)
show(' 親の位置を広義だけで取る（位置 0.35）', 1, True, 2, 1, pos=0.35)
print('門 B（不換）'); show(' 新しい規則＝着手前', 0, False, 2, 0)
print('門 C（度合い 0.6）'); show(' 金本位に居る', 0.6, True, 2, 0.6); show(' 停止の後で崩れている', 0.6, False, 2, 0.6); show(' 着手前', 0, False, 2, 0); show(' 写す行を計る行の後へ（居る）', 0.6, True, 2, 0); show(' 写す行を計る行の後へ（停止）', 0.6, False, 2, 0)
print('門 D（反乱の道・位置 0 を渡す）'); show(' 兌換 1', 1, True, 2, 1, pos=0)
c = 0.2; print(f'門 E：カバー {c}（<0.25）で停止・戻すとカバー 2（≥0.325）で復帰')
