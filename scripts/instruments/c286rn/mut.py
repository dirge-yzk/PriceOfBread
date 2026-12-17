import sys
k=sys.argv[1]
def rw(p,a,b):
    s=open(p,'rb').read().decode('utf-8'); assert a in s,(p,a); open(p,'wb').write(s.replace(a,b,1).encode('utf-8'))
if k=='M1': rw('PriceOfBread.SimCore/Catalog.cs','BaseRecipeName: "コークス製鉄"','BaseRecipeName: "木炭製鉄"')
if k=='M2': rw('PriceOfBread.SimCore/Catalog.cs','new(SteelId, "鋼",       GoodTier.Intermediate, 0.0, 0.4, 1.9, [I(IronId,1.0), I(CoalId,0.659)], WearRatePerMonth: 0.005)','new(SteelId, "鋼",       GoodTier.Intermediate, 0.0, 0.4, 1.9, [I(IronId,1.0), I(CoalId,0.659)], WearRatePerMonth: 0.005, BaseRecipeName: "転炉鋼")')
if k=='M1': rw('PriceOfBread.SimCore/goods.json','"baseRecipeName": "コークス製鉄"','"baseRecipeName": "木炭製鉄"')
if k=='M2':
    p='PriceOfBread.SimCore/goods.json'; t=open(p,'rb').read().decode('utf-8'); i=t.index('"name": "鋼"'); j=t.index('"baseRecipeName": ""',i); open(p,'wb').write((t[:j]+'"baseRecipeName": "転炉鋼"'+t[j+len('"baseRecipeName": ""'):]).encode('utf-8'))
if k=='M3': rw('PriceOfBread.SimCore/Simulation.cs','RecipeName = isFactory ? "" : Catalog.RgoFacilityName(d.Id),','RecipeName = isFactory ? "x基本" : Catalog.RgoFacilityName(d.Id),')
if k=='M4': rw('PriceOfBread.SimCore/goods.json','"baseRecipeName": "コークス製鉄"','"baseRecipeName": "コークス製鉄所"')
