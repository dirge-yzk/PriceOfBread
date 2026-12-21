#!/usr/bin/env python3
# (2174) c333lg 突然変異をかける（使い捨ての木で）。使い方：python -I -X utf8 mut_apply.py <木> <M1..M5>
import sys, os
tree, m = sys.argv[1], sys.argv[2]
S = os.path.join(tree, 'PriceOfBread.SimCore')
T = os.path.join(tree, 'PriceOfBread.Tests')
MUT = {
    'M1': (os.path.join(S, 'Fiscal.cs'), 'dbank.Heat = 0; }', 'dbank.Heat = 0; } w.Legitimacy = Math.Max(0, w.Legitimacy - 0.5);'),
    'M2': (os.path.join(S, 'Coefficients.p09_kingship_tax.cs'), '    // --- 王権議会F1＝州一揆', '    public double VictoryLegitBoost = 0.05;\n    // --- 王権議会F1＝州一揆'),
    'M3': (os.path.join(S, 'Diplomacy.cs'), 'if (moved > 0) SpreadProvocationTension(actor, target, moved, c);', 'if (moved > 0) SpreadProvocationTension(actor, target, moved, c); if (moved != 0 && actor.Nation is { } mw) mw.Legitimacy -= 0.01;'),
    'M4': (os.path.join(S, 'Fiscal.cs'), 'c.CurrencyReformForgiveShare.Value);', 'c.CurrencyReformForgiveShare.Value); w.Legitimacy = Math.Max(0, w.Legitimacy - 0.35 * 0.5);'),
    'M5': (os.path.join(T, 'LegitimacyWriterSitesTests.cs'), '        ("GovernanceSnapshot.cs", "w.Legitimacy = _legitimacy;"),\n', ''),
}
p, old, new = MUT[m]
b = open(p, 'rb').read()
nl = b'\r\n' if b'\r\n' in b else b'\n'
o = old.replace('\n', nl.decode()).encode('utf-8'); n = new.replace('\n', nl.decode()).encode('utf-8')
assert b.count(o) == 1, (m, p)
open(p, 'wb').write(b.replace(o, n))
print(m, 'applied', p)
