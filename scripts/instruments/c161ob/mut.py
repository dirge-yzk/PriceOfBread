# (1484) c161ob：突然変異を使い捨ての木に 1 つ当てる。 python mut.py <木> <mu1|mu2|mu3|mu4>   バイトで読み書きする（CR と BOM を保つ）。
import sys
tree, mu = sys.argv[1], sys.argv[2]
M = {
 'mu1': ('PriceOfBread.SimCore/World.cs', b'    public double LastImmigrationDemand { get; internal set; }', b'    [field: System.NonSerialized] public double LastImmigrationDemand { get; internal set; }'),
 'mu2': ('PriceOfBread.SimCore/EconomyStep.cs', b'bool warmFrozen = world?.WarmupFrozen == true;', b'bool warmFrozen = false;'),
 'mu3': ('PriceOfBread.SimCore/Simulation.cs', b'        Meritocracy.Step(World, World.Coef);', b'        // Meritocracy.Step(World, World.Coef);'),
 'mu4': ('PriceOfBread.SimCore/Simulation.cs', b'            PopDecision.Run(r, World.Coef, serfFree);', b'            // PopDecision.Run(r, World.Coef, serfFree);'),
}
f, old, new = M[mu]
p = tree + '/' + f
b = open(p, 'rb').read()
assert b.count(old) == 1, (mu, b.count(old))
open(p, 'wb').write(b.replace(old, new))
print(mu, f, 'ok')
