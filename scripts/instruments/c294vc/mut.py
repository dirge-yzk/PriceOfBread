# 使い捨ての木で SelfPlay.cs:994 を変える。使い方：python -I -X utf8 mut.py <木> <0|1|2>
import sys
t, m = sys.argv[1], sys.argv[2]
p = t + '/PriceOfBread.SimCore/SelfPlay.cs'
b = open(p, 'rb').read()
old = b'if (vac && !ReferenceEquals(World.FindFactory(rg, pr.GoodId), pr)) continue;'
assert b.count(old) == 1
if m == '1': b = b.replace(old, b'')
elif m == '2': b = b.replace(old, b'if (!ReferenceEquals(World.FindFactory(rg, pr.GoodId), pr)) continue;')
open(p, 'wb').write(b)
