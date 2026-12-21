# (2036) c296pg 突然変異 M1〜M6 の書き換え（使い捨ての木に当てる）。python -I -X utf8 mut_patch.py <木> <M1..M6>
import sys
t, m = sys.argv[1], sys.argv[2]
E = t + '/PriceOfBread.SimCore/EconomyStep.cs'; P = t + '/PriceOfBread.SimCore/Instruments/InstrumentsProdGuard.cs'
def rep(p, old, new):
    b = open(p, 'rb').read().decode('utf-8'); assert b.count(old) == 1, (m, old, b.count(old))
    open(p, 'wb').write(b.replace(old, new).encode('utf-8'))
MADE = " if (insOn) Instruments.ProdGuardMade(world!, region, s, s.Output);"
if m == 'M1': rep(E, MADE, "")
elif m == 'M2': rep(P, "double n = made * qj, got = s.Output * qj * rho;", "double n = made * qj, got = s.Output * qj * s.LastInputFill;")
elif m == 'M3': rep(E, "produced[s.GoodId] += s.Output;" + MADE, "produced[s.GoodId] += s.Output * 1.01;" + MADE)
elif m == 'M4': rep(E, "produced[s.GoodId] += s.Output;" + MADE, "produced[s.GoodId] += s.Output * s.LastInputFill; if (insOn) Instruments.ProdGuardMade(world!, region, s, s.Output * s.LastInputFill);")
elif m == 'M5': rep(P, "double n = made * qj, got = s.Output * qj * rho;", "double n = made * qj, got = made * qj;")
elif m == 'M6': rep(E, "if (insOn && !p2) Instruments.ProdGuardMarket", "if (insOn) Instruments.ProdGuardMarket")
else: sys.exit('M?')
