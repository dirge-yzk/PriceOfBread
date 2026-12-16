# (1953) c278fb 突然変異を 1 つ当てる（使い捨ての木で）。使い方: python -I -X utf8 mut.py <木> <μ番号>
import sys, os
root, mid = sys.argv[1], sys.argv[2]
M = {
 'm1': ('PriceOfBread.SimCore/World.cs', 'double payPerDay = FactoryPayPerDay(goodId, Coef, out double days) * BuildRatio(p, Coef, r.SlotsPlaced);', 'double payPerDay = FactoryPayPerDay(goodId, Coef, out double days);'),
 'm2': ('PriceOfBread.SimCore/World.cs', 'FactoryEquipment.UnitSeats(p, Coef, r.SlotsPlaced) * ConstructionRatio(p, Coef); p.ConstructionLeft = 0;', 'FactoryEquipment.UnitSeats(p, Coef, r.SlotsPlaced); p.ConstructionLeft = 0;'),
 'm3': ('PriceOfBread.SimCore/World.cs', 'double material = u * cpuNow * (p.ConstructionLeft > 0 ? ConstructionRatio(p, c) : BuildRatio(p, c, r.SlotsPlaced));', 'double material = u * cpuNow;'),
 'm4': ('PriceOfBread.SimCore/EconomyStep.cs', ' * payRate * World.ConstructionRatio(cs, coef);', ' * payRate;'),
 'm5': ('PriceOfBread.SimCore/SelfPlay.cs', 'sc *= PendFactor(cri, gid);', 'if (PendFactor(cri, gid) < 1) return;'),
 'm6': ('PriceOfBread.SimCore/World.cs', '        if (g > 0) return 1;\n        if (g < 0) return -1;', '        if (g > 0.5 * Coef.FactoryBuildScale) return 1;\n        if (g < 0) return -1;'),
 'm7': ('PriceOfBread.SimCore/World.cs', 'return Math.Min(g < 0 ? Math.Min(-g, n) : n, p.BuiltScale);', 'return Math.Min(n, p.BuiltScale);'),
}
f, old, new = M[mid]
p = os.path.join(root, f)
b = open(p, 'rb').read()
assert b.count(old.encode()) == 1, (mid, b.count(old.encode()))
open(p, 'wb').write(b.replace(old.encode(), new.encode()))
print('applied', mid, f)
