import sys
p='PriceOfBread.SimCore/Instruments/InstrumentsF2.cs'
b=open(p,'rb').read().decode('utf-8')
m=sys.argv[1]
if m=='a': o='        F2Self(a, r);\r\n' if '        F2Self(a, r);\r\n' in b else '        F2Self(a, r);\n'; n=''
if m=='b': o='e > allow * 1e-9 && e > 1e-9'; n='e > 1e30'
if m=='c': o='a.SelfPanMax = panMax;'; n='a.SelfPanMax = 1e9;'
assert b.count(o)==1,m
open(p,'wb').write(b.replace(o,n).encode('utf-8'))
