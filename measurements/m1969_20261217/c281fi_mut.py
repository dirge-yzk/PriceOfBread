import sys
p='PriceOfBread.SimCore/CapitalMarket.cs'
b=open(p,'rb').read().decode()
m=sys.argv[1]
if m=='m1':
    b=b.replace(" intPaid += w[i].ForeignIntPaidThisQuarter; }"," intPaid += w[i].ForeignIntPaidThisQuarter; w[i].ForeignIntPaidThisQuarter = 0; }",1)
    b=b.replace("World.Transfer((null, null), (w[i], null, null), w[i].ForeignIntPaidThisQuarter, TreasuryCat.OtherIn);","World.Transfer((null, null), (w[i], null, null), w[i].ForeignIntPaidThisQuarter, TreasuryCat.OtherIn);",1)
elif m=='m2':
    b=b.replace("World.Transfer((null, null), (w[i], null, null), w[i].ForeignIntPaidThisQuarter, TreasuryCat.OtherIn);","fx += World.Transfer((null, null), (w[i], null, null), w[i].ForeignIntPaidThisQuarter, TreasuryCat.OtherIn);",1)
open(p,'wb').write(b.encode())
