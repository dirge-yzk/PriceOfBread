import sys
f='PriceOfBread.SimCore/Instruments/InstrumentsPricecost.cs'
m=sys.argv[1]
b=open(f,'rb').read().decode('utf-8')
R={'M1':('System.Array.Clear(Hi3); ',''),'M2':('System.Array.Clear(Lo3); ',''),'M3':('ServBought = 0; ',''),'M4':('ServOut = 0; ',''),'M5':('spb[scid]','spb[r.ServantPopIndex]')}
a,c=R[m]
assert b.count(a)==1,(m,b.count(a))
open(f,'wb').write(b.replace(a,c).encode('utf-8'))
