# (1464) c158fb 突然変異（使い捨ての木に 1 本ずつ当てる）：python -X utf8 -I mut.py <木> <μ1|μ2|μ3>
import sys
T, M = sys.argv[1], sys.argv[2]
def rep(p, a, b):
    p = T + '/' + p; t = open(p, 'rb').read(); a = a.encode('utf-8'); b = b.encode('utf-8')
    assert t.count(a) == 1, (p, t.count(a)); open(p, 'wb').write(t.replace(a, b))
C = 'PriceOfBread.SimCore/CapitalMarket.cs'
K = ' * cr) + c.PolicyRateCapitalDraw * w[i].InterestRate * cr;'
if M == 'μ1':    # 収益の金利の項を消す
    rep(C, K, ' * cr);')
elif M == 'μ2':  # 収益の金利の項の符号を逆にする
    rep(C, K, ' * cr) - c.PolicyRateCapitalDraw * w[i].InterestRate * cr;')
elif M == 'μ3':  # 為替の偏りに金利の項を戻す（重み 0.2）
    rep('PriceOfBread.SimCore/World.cs', '* c.ExchangeTradeAdjust, -0.2, 0.2);', '* c.ExchangeTradeAdjust + 0.2 * InterestRate, -0.2, 0.2);')
else: sys.exit(2)
