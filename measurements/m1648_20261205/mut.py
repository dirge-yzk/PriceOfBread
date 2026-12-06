import sys
p='PriceOfBread.SimCore/PoliticalQuantities.cs'
b=open(p,'rb').read().decode('utf-8')
if sys.argv[1]=='1': o='if (Politics.IsMassPop(p)) { s +='; n='{ s +='
else: o='sat += u * sv;'; n='sat += p.Size * ((1.0 - p.Literacy) * sv);'
assert b.count(o)==1
open(p,'wb').write(b.replace(o,n).encode('utf-8'))
