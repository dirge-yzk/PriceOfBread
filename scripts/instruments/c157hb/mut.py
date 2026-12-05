# (1455) c157hb 突然変異（使い捨ての木に 1 本ずつ当てる）：python -X utf8 -I mut.py <木> <μ1|μ2|μ3>
import sys
T, M = sys.argv[1], sys.argv[2]
def rep(p, a, b):
    p = T + '/' + p; t = open(p, 'rb').read(); a = a.encode('utf-8'); b = b.encode('utf-8')
    assert t.count(a) == 1, (p, t.count(a)); open(p, 'wb').write(t.replace(a, b))
E = 'PriceOfBread.SimCore/Territory.cs'
if M == 'μ1':    # 越境の (食×住居)^指数 に土地の項を戻す（旧の AbsorbCap の形＝(食×住居×土地)^指数）
    rep(E, '        return capRate * ReceiveRoom(r, c) * lawCap * AbsorbFoodHousing(r, c);\n',
           '        return capRate * ReceiveRoom(r, c) * lawCap * AbsorbFoodHousing(r, c) * Math.Pow(LandFactor(r, r.SumRuralPopulation(), c), c.ImmigrationAbsorbExponent);\n')
elif M == 'μ2':  # 職の空きの分母から不足を外す（旧の換算）
    rep(E, '        return heads * shortage / (output + shortage);', '        return heads * shortage / output;')
elif M == 'μ3':  # 国内の上限を別の式（率×行き先の人口×(食×住居)^指数）で数える
    rep(E, 'double cap = (Calendar.PerQuarterToPerMonth(c.ImmigrationReceiveCapPerQuarter) * ReceiveRoom(dst, c) * AbsorbFoodHousing(dst, c)).Value;',
           'double cap = (Calendar.PerQuarterToPerMonth(c.ImmigrationReceiveCapPerQuarter) * dst.SumPopulation() * AbsorbFoodHousing(dst, c)).Value;')
else: sys.exit(2)
