# (2065) c304lb2 突然変異の差分（使い捨ての木の中だけで使う）
import sys
name=sys.argv[1]
M={
 'M1':[('PriceOfBread.SimCore/EconomyStep.cs','double unsold = plan > Eps ? 1.0 - m.LastSold / plan : 0;','double unsold = m.LastProduced > Eps ? 1.0 - m.LastSold / m.LastProduced : 0;')],
 'M2':[('PriceOfBread.SimCore/Instruments/InstrumentsBuyShadow.cs','mk.LastDemand * (1.0 - EconomyStep.RegionWearRate(r, s.GoodId, c));','mk.LastDemand;')],
 'M3':[('PriceOfBread.SimCore/Instruments/InstrumentsProdGuard.cs','=> MadeOutAccs.TryGetValue(r, out var a) ? a.Last.GetValueOrDefault(p) : 0.0;','=> p.Output;')],
 'M3b':[('PriceOfBread.SimCore/Instruments/InstrumentsProdGuard.cs','        (a.Last, a.Cur) = (a.Cur, a.Last);\n        a.Cur.Clear();','        foreach (var kv in a.Cur) a.Last[kv.Key] = a.Last.GetValueOrDefault(kv.Key) + kv.Value;\n        a.Cur.Clear();')],
}
for f,o,n in M[name]:
    b=open(f,'rb').read(); c=b.count(o.encode())
    if c!=1: print('count',f,c); sys.exit(1)
    open(f,'wb').write(b.replace(o.encode(),n.encode()))
