#!/usr/bin/env python
"""(1498) c164dm 突然変異 μ1：dcont の蜂起の門の比べを 0.3 にする（使い捨ての木にだけ当てる）。
使い方：python mut.py mu1 <使い捨ての木>
  μ1：InstrumentsDiscontent.cs の `f.Cohesion < c.FactionCohesionFightThreshold` → `f.Cohesion < 0.3`
      予言＝DiscontentReaderTests の facCohGateCount の Assert（2.0）が赤（結束 0.5 が門を通って 3）。"""
import sys
m, w = sys.argv[1], sys.argv[2]
p = w + '/PriceOfBread.SimCore/Instruments/InstrumentsDiscontent.cs'
b = open(p, 'rb').read()
if m == 'mu1':
    old = b'if (f.Cohesion < c.FactionCohesionFightThreshold) continue;'
    new = b'if (f.Cohesion < 0.3) continue;'
else:
    sys.exit('知らない突然変異 ' + m)
assert b.count(old) == 1, b.count(old)
open(p, 'wb').write(b.replace(old, new))
print('当てた', m, '置き換え 1 か所')
