#!/usr/bin/env python3
# (1559) c175sc 突然変異を World.cs に当てる（バイトで読み書き）：python mut_apply.py <World.cs> <μ>
import sys
p, m = sys.argv[1], sys.argv[2]
b = open(p, 'rb').read()
F = b'Coef.StateInvestCapOff > 0'
E = b'r.InvestorPopIndex >= 0 && (Coef.StateInvestCapOff > 0 || '
H = b'double head = Coef.StateInvestCapOff > 0 ? 1.0 : '
R = b'|| lg >= r.Markets.Length) return head;'
U = b'return head * Math.Max(0, units);'
def rep(b, a, c):
    assert b.count(a) == 1, (a, b.count(a)); return b.replace(a, c)
if m == 'mu0':   # 旗が何もしない（両方の読みを外す＝旧の式）
    assert b.count(F) == 2; b = b.replace(F, b'false')
elif m == 'mu1': # 上限の比べを残す（適格だけ旧）
    b = rep(b, E, b'r.InvestorPopIndex >= 0 && (false || ')
elif m == 'mu2': # 旗 1 で units を読まない
    b = rep(b, U, b'return Coef.StateInvestCapOff > 0 ? head : head * Math.Max(0, units);')
elif m == 'mu3': # 余地を重みに残す（重みだけ旧）
    b = rep(b, H, b'double head = false ? 1.0 : ')
elif m == 'mu4': # 範囲外の枝で 0 を返す
    b = rep(b, R, b'|| lg >= r.Markets.Length) return 0;')
else: sys.exit('unknown ' + m)
open(p, 'wb').write(b)
print('applied', m)
