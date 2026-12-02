#!/usr/bin/env python3
# (1525) c170vd 突然変異をバイトで入れる（CR と BOM を保つ）。呼び方：python mut_apply.py <Simulation.cs> <none|mu1|mu2|mu3|mu4>
import sys
p, m = sys.argv[1], sys.argv[2]
b = open(p, 'rb').read()
R = {
 'mu1': ('Calendar.PerMonthToPerYear(c.DepositInitFromCapacity > 0 ? capSum : outSum) * c.DepositYearsAtBirth;', 'Calendar.PerMonthToPerYear(outSum) * c.DepositYearsAtBirth;'),
 'mu2': ('Calendar.PerMonthToPerYear(c.DepositInitFromCapacity > 0 ? capSum : outSum) * c.DepositYearsAtBirth;', 'Calendar.PerMonthToPerYear(c.DepositInitFromCapacity > 0 ? capSum : outSum);'),
 'mu3': ('if (p.Capacity > 0) capSum += p.Capacity; }', 'if (p.Capacity > 0) capSum += p.Productivity; }'),
 'mu4': ('if (p.Capacity > 0) capSum += p.Capacity; }', 'if (p.Output > 0 && p.Capacity > 0) capSum += p.Capacity; }'),
}
if m != 'none':
    o, n = (x.encode('utf-8') for x in R[m])
    if b.count(o) != 1: sys.exit('pattern count %d' % b.count(o))
    open(p, 'wb').write(b.replace(o, n))
