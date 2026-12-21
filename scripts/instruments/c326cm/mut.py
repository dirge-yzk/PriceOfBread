import sys
p='PriceOfBread.SimCore/Instruments/InstrumentsProdcap.cs'
b=open(p,'rb').read().decode('utf8')
m=sys.argv[1]
if m=='1': o='FR(p.LastMaterialFill) + "\\t"'; n='FR(p.LastInputFill) + "\\t"'
if m=='2': o='if (ra < lab) lab = ra;'; n='if (!has0 || ra > lab) lab = ra; has0 = true;'
if m=='3': o='(has ? FR(lab) : "")'; n='(has ? FR(lab) : "0")'
assert o in b
b=b.replace(o,n,1)
if m=='2': b=b.replace('double lab = double.PositiveInfinity; bool has = false;','double lab = double.PositiveInfinity; bool has = false, has0 = false;',1)
open(p,'wb').write(b.encode('utf8'))
