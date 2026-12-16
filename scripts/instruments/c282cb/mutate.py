# (1970) c282cb 突然変異：使い捨ての木の CapitalMarket.cs・MultiNationSim.cs に 1 つずつ当てる（バイトで読み書き・各置き換えはちょうど 1 回）。
# 使い方: python -I -X utf8 mutate.py <木の根> <m1|m2|m3|m4|m5>
import sys
root, m = sys.argv[1], sys.argv[2]
CM = root + '/PriceOfBread.SimCore/CapitalMarket.cs'; MN = root + '/PriceOfBread.SimCore/MultiNationSim.cs'
M = {
 'm1': (CM, 'target += (wi.ForeignDebt.Value - wi.PendingForeignBorrow) * fx;', 'target += wi.ForeignDebt.Value * fx;'),   # 未決の借入を引かない
 'm2': (CM, 'for (int i = 0; i < n; i++) { var wi = nations[i].World; wi.ForeignBondClaims = wi.ForeignBondClaims * f; }',
       'for (int i = 0; i < n; i++) { var wi = nations[i].World; double own = (wi.ForeignDebt.Value - wi.PendingForeignBorrow) * wi.FxRate, mine = (wi.ForeignBondClaims * wi.FxRate).Value; double fi = held - mine > 1e-9 ? System.Math.Max(0, target - own) / (held - mine) : 0; wi.ForeignBondClaims = wi.ForeignBondClaims * fi; }'),   # 自国を外す
 'm3': (MN, 'if (lenders is null || heldBy is null)', 'if (true)'),   # 貸し手の余力を借り手ごとに読み直す
 'm4': (CM, 'AlignClaims(nations);   // (1970)', '// m4 (1970)'),   # 合わせを呼ばない
 'm5': (CM, 'double f = target > 0 ? target / held : 0;', 'double f = target / held;'),   # 目標が負でも倍率をそのまま掛ける
}
p, o, n = M[m]
b = open(p, 'rb').read(); ob = o.encode('utf-8')
assert b.count(ob) == 1, (m, b.count(ob))
open(p, 'wb').write(b.replace(ob, n.encode('utf-8'))); print('applied', m)
