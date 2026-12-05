# (1456) c157m3 突然変異（使い捨ての木に 1 本ずつ当てる）：python -X utf8 -I mut.py <木> <μ1|μ2|μ3|μ5>
import sys
T, M = sys.argv[1], sys.argv[2]
def rep(p, a, b):
    p = T + '/' + p; t = open(p, 'rb').read(); a = a.encode('utf-8'); b = b.encode('utf-8')
    assert t.count(a) == 1, (p, t.count(a)); open(p, 'wb').write(t.replace(a, b))
A = 'PriceOfBread.SimCore/ArmyShape.cs'; P = '(1.0 + 0.3 * PoliticalQuantities.ArmyProfessionalism(w))'
if M == 'μ1': rep(A, 'double q = Cohesion(w, c);', 'double q = Cohesion(w, c) * ' + P + ';')                       # 軍の形の q に練度の倍率を戻す（(1440) で緑だった所）
elif M == 'μ2': rep('PriceOfBread.SimCore/Diplomacy.cs', ' * cohesion;   // 上位', ' * cohesion * PoliticalQuantities.ArmyProfessionalism(nw);   // 上位')   # 練度を戦力に掛ける
elif M == 'μ3': rep(A, '/ System.Math.Max(0.05, q);', '/ System.Math.Max(0.05, q * ' + P + ');')                  # 理想の兵員数の分母だけに練度
elif M == 'μ5': rep(A, '(w.EthnicUnity - 0.5) : 1.0;', '(w.EthnicUnity - 0.5) : 1.0) * (0.4 + 0.6 * PoliticalQuantities.Clamp01(w.TechLevel));') or rep(A, '=> w.EthnicEnabled ? 1 + c.UnityMilitaryQuality', '=> (w.EthnicEnabled ? 1 + c.UnityMilitaryQuality')   # 軍の質に技術水準の因子を戻す
else: sys.exit(2)
