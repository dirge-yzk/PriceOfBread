# (1447) c156rb 突然変異（使い捨ての木に 1 本ずつ当てる）：python -X utf8 -I mut.py <木> <μ1|μ2|μ3>
import sys
T, M = sys.argv[1], sys.argv[2]
def rep(p, a, b):
    p = T + '/' + p; t = open(p, 'rb').read(); a = a.encode('utf-8'); b = b.encode('utf-8')
    assert t.count(a) == 1, (p, t.count(a)); open(p, 'wb').write(t.replace(a, b))
E = 'PriceOfBread.SimCore/EconomyStep.cs'
if M == 'μ1':    # 建設の需要に線路を戻す（旧の ConsRail 0.25）
    K = '            bool railLoco = coef.RailGoodId < ng && coef.LocoGoodId < ng;\n'
    rep(E, K, K + '            if (railLoco) investDemand[coef.RailGoodId] += 0.25 * construction;\n')
elif M == 'μ2':  # Transport.Step の線路の BuyToward を飛ばす
    rep('PriceOfBread.SimCore/Transport.cs', '        BuyToward(w, c, [c.RailGoodId, c.LocoGoodId], target * railGate, rail: true, 1.0, rm);\n', '')
elif M == 'μ3':  # 保守の機関車の需要を発見の門なしで戻す（旧の MaintLocoRate 0.5）
    K = '            if (railLoco)\n            {\n'
    rep(E, K, K + '                investDemand[coef.LocoGoodId] += maintenance * 0.5;\n')
else: sys.exit(2)
