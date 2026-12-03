# (1571) c177eb 突然変異の台本：使い捨ての木（引数 1）に突然変異 1 つ（引数 2）を入れる（バイトで読み書き）
import sys
tree, m = sys.argv[1], sys.argv[2]
E = tree + '/PriceOfBread.SimCore/EconomyStep.cs'
b = open(E, 'rb').read().decode('utf-8')
A1 = "            s.ElecFill += elecStep;"
A2 = "                s.ElecFill += elecStep0;"
FT = "double fillTarget = elecNeed[pi] > 0 ? ration[Catalog.ElectricityId] * gridShare : 0;"
UNLOCK = "region.Discovered is not null && region.Discovered[Catalog.DefaultDiscoveryRowOf(Catalog.ElectricityId)]"
M = {
 'mu1': (A1, "            if (elecStep < 0) elecStep *= 0.0;\n" + A1),
 'mu2': (A2, "                if (elecStep0 < 0) elecStep0 *= 0.0;\n" + A2),
 'mu3': (A1, "            if (elecStep < 0 && fillTarget == 0 && " + UNLOCK + ") elecStep *= 0.0;\n" + A1),
 'mu4': (FT, "double fillTarget = elecNeed[pi] > 0 ? ration[Catalog.ElectricityId] : 0;"),
 'mu5': (A1, "            if (elecStep > 0) elecStep *= 0.0;\n" + A1),
}
a, c = M[m]
assert b.count(a) == 1, (m, b.count(a))
open(E, 'wb').write(b.replace(a, c).encode('utf-8'))
