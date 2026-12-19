# (2102) c314lb 突然変異の当て方（使い捨ての木の中で 1 つだけ当てる）。使い方：python -I -X utf8 mut_patch.py <名>
import sys
S = 'PriceOfBread.SimCore/'
M = {
 'M1': (S+'EconomyStep.cs', 'mach += s.MadeOutput;', 'mach += s.Output;'),
 'M2': (S+'Model.cs', 'internal double MadeOutput => Output * LastInputFill;', 'internal double MadeOutput => Output;'),
 'M3': (S+'BilateralMarket.cs', 'sum += o * p.LastInputFill;   // (b1219 board2 L1)', 'sum += o;'),
 'M4': (S+'Instruments/InstrumentsBuyShadow.cs', 'sum += o * p.LastInputFill;', 'sum += o;'),
 'M5': (S+'InternationalMarket.cs', [('totalOut += Math.Max(0, pr.MadeOutput);', 'totalOut += Math.Max(0, pr.Output);'), ('double amt = amount * (Math.Max(0, pr.MadeOutput) / totalOut);', 'double amt = amount * (Math.Max(0, pr.Output) / totalOut);')], None),
 'M6': (S+'EconomyStep.cs', 'double den = tot - Math.Min(mach, tot - cycOrd);', 'double den = tot;'),
 'M7': (S+'EconomyStep.cs', 'available -= scratch.S1; coreDemand -= scratch.CycOrd;', 'coreDemand -= scratch.CycOrd; available = Math.Min(available - scratch.S1, scratch.R1 * coreDemand);'),
 'M8': (S+'EconomyStep.cs', 'if (u2 > 0) r += u2 * sc.F2HoldBp;', 'if (u2 > 0) r += sc.F2R[ip] * sc.F2HoldBp;'),
 'M9': (S+'InternationalMarket.cs', 'if (to.Count == 0)', 'if (to.Count < 0)'),
'M10': (S+'EconomyStep.cs', 'if (u2 > 0) r += u2 * sc.F2HoldBp;', ''),   # (2102) 後半：u2 の行を外す
'M11': (S+'EconomyStep.cs', 'double u2 = Math.Min(sc.FoodUnmet[ip], sc.F2R[ip]);', 'double u2 = Math.Max(sc.FoodUnmet[ip], sc.F2R[ip]);'),   # (2102) 後半：min を max に
'M12': (S+'EconomyStep.cs', '=> sc.R1On && g == Catalog.LaborId && sc.CycProd[pi] ? sc.R1 : ration[g];', '=> ration[g];'),   # (2102) 後半：輪の作り手の労働力を 2 段目の比で読む
}
name = sys.argv[1]
f, old, new = M[name]
pairs = old if isinstance(old, list) else [(old, new)]
b = open(f, 'rb').read()
for o, n in pairs:
    ob, nb = o.encode('utf-8'), n.encode('utf-8')
    if b.count(ob) != 1: sys.exit('%s: 当てる所が %d か所' % (name, b.count(ob)))
    b = b.replace(ob, nb)
open(f, 'wb').write(b)
print(name, 'ok')
