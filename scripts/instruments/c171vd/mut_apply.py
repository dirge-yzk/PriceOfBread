#!/usr/bin/env python3
# (1690) c204fj 注：旗 DepositInitFromCapacity は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1530) c171vd 突然変異をバイトで入れる（CR と BOM を保つ）。呼び方：python mut_apply.py <Simulation.cs> <none|mu1|mu2|mu3|mu4>
#   mu1＝旗 1 でも産出の和（旧の式の経路）・mu2＝×DepositYearsAtBirth を外す・mu3＝DesiredOutput の採算の項を外す（能力 Capacity を足す）・mu4＝今産出している生産者だけ数える
import sys
p, m = sys.argv[1], sys.argv[2]
b = open(p, 'rb').read()
L = 'Calendar.PerMonthToPerYear(c.DepositInitFromCapacity > 0 ? desSum : outSum) * c.DepositYearsAtBirth;'
S = 'if (p.DesiredOutput > 0) desSum += p.DesiredOutput; }'
R = {
 'mu1': (L, 'Calendar.PerMonthToPerYear(outSum) * c.DepositYearsAtBirth;'),
 'mu2': (L, 'Calendar.PerMonthToPerYear(c.DepositInitFromCapacity > 0 ? desSum : outSum);'),
 'mu3': (S, 'if (p.Capacity > 0) desSum += p.Capacity; }'),
 'mu4': (S, 'if (p.Output > 0 && p.DesiredOutput > 0) desSum += p.DesiredOutput; }'),
}
if m != 'none':
    o, n = (x.encode('utf-8') for x in R[m])
    if b.count(o) != 1: sys.exit('pattern count %d' % b.count(o))
    open(p, 'wb').write(b.replace(o, n))
