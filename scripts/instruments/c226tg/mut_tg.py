import sys
mode=sys.argv[1]
if mode=='mu1':
    p='PriceOfBread.SimCore/Catalog.cs'
else:
    p='PriceOfBread.SimCore/EconomyStep.cs'
b=open(p,'rb').read().decode('utf-8')
if mode=='mu8':
    a="s.Capacity = region.Pops[lp].Size * fraction * s.Productivity"
    assert b.count(a)==1
    b=b.replace(a,"s.Capacity = region.Pops[lp].Size * (s.GoodId == Catalog.LaborId ? 1.0 : fraction) * s.Productivity")
else:
    import re
    i=b.index("Discoveries =")
    m=re.search(r"Decade: ?(\d{4})|, (1[789]\d0)\b",b[i:])
    print(m.group(0)); s=i+m.start(); e=i+m.end()
    b=b[:s]+m.group(0).replace(m.group(1) or m.group(2),'1855')+b[e:]
open(p,'wb').write(b.encode('utf-8'))
