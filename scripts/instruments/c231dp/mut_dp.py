# (1778) c231dp 突然変異（使い捨ての木に掛ける）：python -I -X utf8 mut_dp.py <木> <mu1|mu2|mu3|mu4|mu5>
# mu1＝全ての鉱物で年数 100（初めの量）・mu2＝初めの量の年数を全ての鉱物の最大に・
# mu3＝（§11 で差し替え）大鉱床を開いた月に、開く前の目標×12×年数でその鉱物の席を捕らえる（旧 mu3＝大鉱床の割る数は、足しを消したので外した）・
# mu4＝鉱脈を州の 1 本に戻す（全ての鉱物を席 0 に足し、品位を全ての席へ写す）・mu5＝初めの量の年数を 100 に戻す（〈何もしない実装〉）
import sys, os
T, MU = sys.argv[1], sys.argv[2]
S = os.path.join(T, 'PriceOfBread.SimCore', 'Simulation.cs'); D = os.path.join(T, 'PriceOfBread.SimCore', 'Discovery.cs')
INI = 'ini[k] = Calendar.PerMonthToPerYear(desSum) * Catalog.Goods[p.GoodId].DepositYears;'
MAXY = 'System.Linq.Enumerable.Max(Catalog.Goods, gg => gg.DepositYears)'
OPEN = 'if (p.Scale < 1.0) p.Scale = 1.0;'
CAP = (OPEN + ' { int kk = Region.MineralSlot(p.GoodId); r.EnsureMineralDeposits(); if (kk >= 0 && r.MineralDepositInitial![kk] <= 0)'
       ' { r.MineralDepositInitial[kk] = 12.0 * p.DesiredOutput * Catalog.Goods[p.GoodId].DepositYears; r.MineralDeposit![kk] = r.MineralDepositInitial[kk]; } }')
R = {
    'mu1': [(S, INI, 'ini[k] = Calendar.PerMonthToPerYear(desSum) * 100.0;')],
    'mu2': [(S, INI, f'ini[k] = Calendar.PerMonthToPerYear(desSum) * {MAXY};')],
    'mu3': [(D, OPEN, CAP)],
    'mu4': [(S, 'int k = Region.MineralSlot(p.GoodId); if (k >= 0) { outS[k]', 'int k = Region.MineralSlot(p.GoodId) >= 0 ? 0 : -1; if (k >= 0) { outS[k]'),
            (S, 'int k = Region.MineralSlot(p.GoodId);\n                if (k < 0) continue;', 'int k = Region.MineralSlot(p.GoodId) >= 0 ? 0 : -1;\n                if (k < 0) continue;'),
            (S, 'r.MineralGradeFactor![k] = grade;', 'System.Array.Fill(r.MineralGradeFactor!, grade);')],
    'mu5': [(S, INI, 'ini[k] = Calendar.PerMonthToPerYear(desSum) * 100.0;')],
}
for f, o, n in R[MU]:
    b = open(f, 'rb').read().decode('utf-8')
    if '\r\n' in b: o = o.replace('\n', '\r\n'); n = n.replace('\n', '\r\n')
    assert b.count(o) == 1, (MU, f, o)
    open(f, 'wb').write(b.replace(o, n).encode('utf-8'))
print('applied', MU)
