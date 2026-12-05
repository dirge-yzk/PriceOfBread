#!/usr/bin/env python3
# (1557) c175gs 突然変異をバイトで入れる（CR と BOM を保つ）。呼び方：python mut_apply.py <木の根> <none|mu0|mu1|mu2|mu3|mu4|mu5>
#   mu0＝試験の T1 の旗を 0（旗 0＝何もしない実装）・mu1＝目標の gridShare を 1 に固定・mu2＝比を逆（配給率÷gridShare＝望み÷容量）・
#   mu3＝旗の門を逆（> 0 を <= 0）・mu4＝gridShare の既定を 0（削らない月に 0）・mu5＝削りの門を effGrid > 0 に（容量 0 の州を削らない）。
# 事前登録 measurements/m1557_20261203_prereg_gs.txt §5 の表。
import sys, os
root, m = sys.argv[1], sys.argv[2]
E = 'PriceOfBread.SimCore/EconomyStep.cs'
T = 'PriceOfBread.Tests/GridShareIntoElecFillTests.cs'
FT = 'coef.GridShareIntoElecFill > 0 ? ration[Catalog.ElectricityId] * gridShare : ration[Catalog.ElectricityId]'
R = {
 'mu0': (T, 'private const double T1Flag = 1;', 'private const double T1Flag = 0;'),
 'mu1': (E, FT, 'coef.GridShareIntoElecFill > 0 ? ration[Catalog.ElectricityId] * 1.0 : ration[Catalog.ElectricityId]'),
 'mu2': (E, FT, 'coef.GridShareIntoElecFill > 0 ? ration[Catalog.ElectricityId] / gridShare : ration[Catalog.ElectricityId]'),
 'mu3': (E, FT, 'coef.GridShareIntoElecFill <= 0 ? ration[Catalog.ElectricityId] * gridShare : ration[Catalog.ElectricityId]'),
 'mu4': (E, 'double gridShare = 1.0;', 'double gridShare = 0.0;'),
 'mu5': (E, 'if (elecWant > effGrid && elecWant > Eps)', 'if (elecWant > effGrid && effGrid > 0)'),
}
if m != 'none':
    f, o, n = R[m]
    p = os.path.join(root, f)
    b = open(p, 'rb').read()
    o, n = o.encode('utf-8'), n.encode('utf-8')
    if b.count(o) != 1:
        sys.exit('pattern count %d' % b.count(o))
    open(p, 'wb').write(b.replace(o, n))
