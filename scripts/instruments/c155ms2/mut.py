# (1440) c155ms2 突然変異（使い捨ての木に 1 本ずつ当てる）：python -X utf8 -I mut.py <木> <μ1|μ2|μ3|μ4>
import sys
T, M = sys.argv[1], sys.argv[2]
def rep(p, a, b):
    p = T + '/' + p; t = open(p, 'rb').read(); a = a.encode('utf-8'); b = b.encode('utf-8')
    assert t.count(a) == 1, (p, t.count(a)); open(p, 'wb').write(t.replace(a, b))
D = 'PriceOfBread.SimCore/Diplomacy.cs'; K = ' * cohesion * techQuality;   // 上位'
if M == 'μ1': rep(D, K, ' * cohesion * (1.0 + 0.3 * PoliticalQuantities.ArmyProfessionalism(nw)) * techQuality;   // 上位')   # 練度の倍率を戻す
elif M == 'μ2': rep(D, K, ' * cohesion * PoliticalQuantities.ArmyProfessionalism(nw) * techQuality;   // 上位')              # 練度を戦力に掛ける
elif M == 'μ3': rep('PriceOfBread.Tests/InstrumentsArmsTests.cs', ' * af.D(r, "cohesionMul")\n', '\n')                        # 積の番人から結束を落とす
elif M == 'μ4': rep('PriceOfBread.SimCore/ArmyShape.cs', '* (t * co);', '* (t * co * (1.0 + 0.3 * PoliticalQuantities.ArmyProfessionalism(w)));')   # 戦力の見込みに練度の倍率を戻す
else: sys.exit(2)
