# 使い方：python -I -X utf8 mutate.py <木> <名前>   突然変異を SimCore に当てる（バイトで読み書き）
import sys
t, m = sys.argv[1], sys.argv[2]
M = {
 'mu1': ('Diplomacy.cs', 'AbsorbedColonies++; Log.Add($"{_year} {col.Name}は{receiver.Name}が既に州として保有', 'Log.Add($"{_year} {col.Name}は{receiver.Name}が既に州として保有'),
 'mu2': ('Diplomacy.cs', 'if (r.Tier == RegionTier.Colonial) SovereignColonialRegions++;', 'if (r.Tier == RegionTier.Colonial) { }'),
 'mu3': ('Territory.cs', 'if (tierLeft == RegionTier.Core) dg.SovereignColonialRegions--; else dg.PromotedColonies--;', 'if (tierLeft == RegionTier.Core) { } else dg.PromotedColonies--;'),
 'mu4p': ('Diplomacy.cs', '            Simulation.PromoteColonyToRegion(rw, c, col, RegionTier.Colonial);\n', ''),
}
f, a, b = M[m]
p = f'{t}/PriceOfBread.SimCore/{f}'
d = open(p, 'rb').read()
a = a.encode(); b = b.encode()
if b'\r\n' in d: a = a.replace(b'\n', b'\r\n'); b = b.replace(b'\n', b'\r\n')
assert d.count(a) == 1, (m, d.count(a))
open(p, 'wb').write(d.replace(a, b))
print('ok', m)
