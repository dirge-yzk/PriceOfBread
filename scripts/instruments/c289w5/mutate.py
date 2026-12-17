# (2009) c289w5 突然変異：python -I -X utf8 mutate.py <木> <名>。バイトで読み書きする。
import sys
t, mu = sys.argv[1], sys.argv[2]
def sub(rel, old, new):
    p = t + '/' + rel
    b = open(p, 'rb').read()
    o = old.encode('utf-8'); n = new.encode('utf-8')
    assert b.count(o) == 1, (rel, old, b.count(o))
    open(p, 'wb').write(b.replace(o, n))
if mu == 'mu2':
    sub('PriceOfBread.SimCore/SelfPlay.cs', 'Consider(ri, starved, us);', 'Consider(ri, starved, us * FactoryEquipment.FillOf(upstream));')
elif mu == 'm2':
    sub('PriceOfBread.Tests/StateBuildSignalTests.cs', 'var c = w.Coef;\n        double h = HMonth(w);\n        const double eps = 1e-9;', 'if (set.Count >= 0) return;\n        var c = w.Coef;\n        double h = HMonth(w);\n        const double eps = 1e-9;')
elif mu == 'm3':
    sub('PriceOfBread.Tests/BuildFillOutsideTests.cs', 'private const double VaLimit = 1e12;', 'private const double VaLimit = double.PositiveInfinity;')
elif mu == 'm4':
    sub('PriceOfBread.Tests/BuildFillOutsideTests.cs', 'private const double VaLimit = 1e12;', 'private const double VaLimit = 0.0;')
elif mu == 'm0':
    pass
else:
    raise SystemExit('unknown ' + mu)
