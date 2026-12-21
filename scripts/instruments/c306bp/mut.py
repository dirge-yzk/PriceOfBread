import sys
n=sys.argv[1]
M={'1':('PriceOfBread.SimCore/EconomyStep.cs','coef.FactoryBuildAfford(costPerUnit, costPerUnitRef);','coef.FactoryBuildAfford(costPerUnit, costPerUnitRef) * region.PriceLevel;'),
'2':('PriceOfBread.SimCore/World.cs','/ cpuRef * c.FactoryBuildAfford(cpuNow, cpuRef);','/ cpuRef * c.FactoryBuildAfford(cpuNow, cpuRef) * r.PriceLevel;'),
'3':('PriceOfBread.SimCore/World.cs','buildAfford = Coef.FactoryBuildAfford(cpuNow, cpuRef);','buildAfford = Coef.FactoryBuildAfford(cpuNow, cpuRef) * r.PriceLevel;')}
f,a,b=M[n]; s=open(f,'rb').read().decode('utf8'); assert s.count(a)==1; open(f,'wb').write(s.replace(a,b).encode('utf8'))
