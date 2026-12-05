import sys
n=sys.argv[1]
p='D:/PoB_work/c181ft_work/mut/PriceOfBread.SimCore/EconomyStep.cs'
b=open(p,'rb').read().decode('utf-8')
def rep(old,new):
    global b
    assert b.count(old)==1,(n,old,b.count(old))
    b=b.replace(old,new)
if n=='1':
    rep("Instruments.ConsTerms(world, region, grossReturn, sat, techLev, hurdle, netReturn,","Instruments.ConsTerms(world, region, hurdle, sat, techLev, grossReturn, netReturn,")
elif n=='2':
    rep("Instruments.ConsRegionPaid(world!, region, built, cost);","Instruments.ConsRegionPaid(world!, region, construction, cost);")
elif n=='3':
    rep("            if (slotsOn && FactoryEquipment.Eligible(s)) { prodW[pi] = 0; continue; }","")
elif n=='4':
    rep("            if (slotsOn) FactoryEquipment.DepreciateSlots(region, dep);","")
elif n=='5':
    rep("FactoryEquipment.DistributeSlots(region, coef, built, costL);","{ }")
open(p,'wb').write(b.encode('utf-8'))
