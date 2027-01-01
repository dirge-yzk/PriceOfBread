# (2431) c388rfp 突然変異を使い捨ての木に当てる（事前登録 measurements/m2431_20270101_prereg_rfp.txt の [5]）。使い方: python -I -X utf8 mutate.py <木> <base|M0|M1|M2|M3|M5|M6|M7|M8>
import os, subprocess, sys
tree, mu = sys.argv[1], sys.argv[2]
def sub(f, a, c, n=1):
    p = os.path.join(tree, 'PriceOfBread.SimCore', f); b = open(p, 'rb').read(); a, c = a.encode(), c.encode()
    assert b.count(a) == n, (f, a.decode()[:60], b.count(a)); open(p, 'wb').write(b.replace(a, c))
if mu == 'base': pass
elif mu == 'M0': sub('Catalog.cs', '        return live;\n', '        return rp;\n')
elif mu == 'M1': sub('Catalog.cs', 'if (DefaultOpen1783(g.Id) && MaterialsOpen(g.Inputs, open)) best =', 'best =')
elif mu == 'M2': sub('Catalog.cs', 'RefPrices = ComputeRefPrices(Goods, OpenRecipes);', 'RefPrices = ComputeRefPrices(Goods, []);')
elif mu == 'M3': sub('Catalog.cs', 'if (double.IsNaN(best) || c < best) best = c;', 'if (double.IsNaN(best)) best = c;')
elif mu == 'M5':
    for t in 'FullChain DiscoveryScore SulfuricAcidSodaAsh RecipeOrderLine1 BuildingGoodBundle IvfInitialValues'.split():
        subprocess.check_call(['git', '-C', tree, 'checkout', 'ee0981c2c', '--', f'PriceOfBread.Tests/{t}Tests.cs'])
elif mu == 'M6': sub('Catalog.cs', 'if (inp.GoodId >= 0 && inp.GoodId < open.Length && !open[inp.GoodId]) return false;', 'if (inp.GoodId < -1) return false;')
elif mu == 'M7': sub('Catalog.cs', '"堆肥", [I(LivestockId, 1.25)]', '"堆肥", [I(LivestockId, 1.0)]')
elif mu == 'M8': sub('Simulation.cs', '..Catalog.OpenRecipeMaterials(Catalog.FertilizerId, "堆肥")', 'new Input(Catalog.LivestockId, 1.0)')
else: sys.exit(f'知らない突然変異 {mu}')
print('applied', mu)
