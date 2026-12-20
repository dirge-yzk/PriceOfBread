# (2130) c321mu 使い捨ての写しの木へ変異を当てる（コミットしない木で使う）。使い方: python -I -X utf8 mut.py <名>
import sys
M = {
 'tau1': ('PriceOfBread.SimCore/Politics.cs', b"p.LivingRef = PoliticalQuantities.Toward(p.LivingRef, p.NeedFill, c.LivingRefSpeed);", b"{ }"),
 'tau2': ('PriceOfBread.SimCore/Politics.cs', b"p.LivingRef = PoliticalQuantities.Toward(p.LivingRef, p.NeedFill, c.LivingRefSpeed);", b"p.LivingRef = p.NeedFill;"),
 'tau3': ('PriceOfBread.SimCore/EconomyStep.cs', b"p.RemainingBudget = p.Savings.Value; p.NeedMet = 0;", b"p.RemainingBudget = p.Size * 1e6; p.NeedMet = 0;"),
 'tau4': ('PriceOfBread.SimCore/Fiscal.cs', b"revenue = World.Transfer((w, taxPayers), (w, null, null), revenue, TreasuryCat.Tax, fromWeights: taxClaim);", b"revenue = 0 * taxPayers.Count;"),
 'mu1': ('PriceOfBread.SimCore/EconomyStep.cs', b"bool madeAtClearing = scratch.Cleared[s.GoodId];", b"bool madeAtClearing = false;"),
 'mu2': ('PriceOfBread.SimCore/EconomyStep.cs', b"if (!madeAtClearing) fill = Math.Min(", b"fill = Math.Min("),
 'm4': ('PriceOfBread.SimCore/Coefficients.cs', b"public double LivingRefSpeed = 0.03;", b"public double LivingRefSpeed = 1.0;"),
 'm5': ('PriceOfBread.SimCore/Coefficients.cs', b"public double LivingRefSpeed = 0.03;", b"public double LivingRefSpeed = 0.0;"),
 'nu': ('PriceOfBread.Tests/MadeOutputClearingTests.cs', None, None),
}
name = sys.argv[1]
path, a, b = M[name]
d = open(path, 'rb').read()
if name == 'nu':
    old = b"                    if (gap > 1e-6) { lagBoards++; minGap = Math.Min(minGap, gap); }"
    assert d.count(old) == 1
    i = d.index(old)
    j = d.index(b"checkedN++;", i) + len(b"checkedN++;")
    seg = d[i:j]
    new = b"                    if (gap > 1e-6) { lagBoards++; minGap = Math.Min(minGap, gap);\n                    double rel = Math.Abs(fillNow - madeRatio) / Math.Max(fillNow, 1e-300);\n                    if (rel > 1e-12) bad++;\n                    checkedN++; }"
    d = d[:i] + new + d[j:]
else:
    assert d.count(a) == 1, (name, d.count(a))
    d = d.replace(a, b)
open(path, 'wb').write(d)
print('ok', name)
