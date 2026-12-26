# 突然変異：SimCore だけを作り直し、試験の出力の場所へ dll を置いて EmptyLandGainTests を回す（--no-build）
import subprocess,shutil,re,sys
W='D:/PoB_work/c359el_mut/';S=W+'PriceOfBread.SimCore/'
D,C,O,I='Diplomacy.cs','Colonial.cs','World.cs','Instruments/InstrumentsWar.cs'
M=[('対照',[]),
('V0 損得の条件を外す',[(D,'if (!state && !(LandGainOf(','if (!state && false && !(LandGainOf(')]),
('V1 船の項を外す',[(D,'burden * Colonial.SteamRelief(w, c).Relief * rates.ShipPerBurden)','0 * burden * rates.ShipPerBurden)')]),
('V2 専売を外す',[(D,'monopoly += col.PopSize * rates.MonopolyPerK * EconomyStep.BuyerWedge(land, c, 0, true).stateMonop;','monopoly += 0;')]),
('V3 距離を 0 にする',[(C,'c.ColonyShipOccupyPerDist * (km /','c.ColonyShipOccupyPerDist * (0 * km /'),(D,'rates.AdminPerK * Fiscal.AdminDistanceMul(w, land)','rates.AdminPerK')]),
('V4 上限の条件を元へ戻す',[(O,'target.Nation is not null && Diplomacy.DependentCount','Diplomacy.DependentCount')]),
('V5 ＋1 を戻す',[(D,'(state ? 1 : 0)','1')]),
('V6 先頭の土地だけを数える',[(D,'foreach (var col in target.ColonyList)\r\n        {\r\n            var land','foreach (var col in target.ColonyList.GetRange(0, 1))\r\n        {\r\n            var land')]),
('V7 影の門の条件を元へ戻す',[(I,'if (t.Nation is not null && d.DependentCount','if (d.DependentCount')]),
('V8 見込みにだけ蒸気の割り引きを掛けない',[(D,'burden * Colonial.SteamRelief(w, c).Relief *','burden *')]),
('V9 実の負担の受け口を外す',[(C,'if (ins) Instruments.ColonyBurden(w, cr.Name, burden * relief);','')]),
('V10 専売を本国の届きで割り戻さない',[(D,'(int)TreasuryCat.StateMonopoly] / reach;','(int)TreasuryCat.StateMonopoly];')]),
('V11 専売に土地の充足 0 の届きを掛けない',[(D,'rates.MonopolyPerK * EconomyStep.BuyerWedge(land, c, 0, true).stateMonop;','rates.MonopolyPerK;')]),
('V12 船の値段を市場の値段へ戻す',[(D,'refPerCap * w.CostPriceLevel);','w.Region.Markets[Catalog.SailingShipId].Price / c.TransportCapPerUnit);')]),
('V13 船腹を月の潜在量へ戻す',[(D,'w.ShipCapacity / (1.0 + w.ColonialShipBurden) * c.TransportDecay','Transport.RailTarget(w) * c.TransportDecay')]),
('V14 船腹を今の負担で割らない',[(D,'w.ShipCapacity / (1.0 + w.ColonialShipBurden) * c.TransportDecay','w.ShipCapacity * c.TransportDecay')]),
('V15 帆船と汽船の割合を見ない',[(D,'double steam = Colonial.SteamRelief(w, c).Steam, refPerCap = 0;','double steam = 0, refPerCap = 0;')])]
rd=lambda f:open(S+f,'rb').read()
org={f:rd(f) for f in(D,C,O,I)}
out=open(sys.argv[1],'w',encoding='utf-8',newline='\n')
def p(*a): print(*a);print(*a,file=out,flush=True)
def sh(c): return subprocess.run(c,cwd=W,capture_output=True,text=True,encoding='utf-8',errors='replace')
r=sh(['dotnet','build','PriceOfBread.Tests','-c','Release','-v','q','--nologo','-p:NoWarn=all','-p:RunAnalyzers=false']);assert r.returncode==0,r.stdout[-2000:]
for n,ed in M:
    for f in org: open(S+f,'wb').write(org[f])
    for f,a,b in ed:
        t=rd(f).decode('utf-8');assert t.count(a)==1,(n,a,t.count(a));open(S+f,'wb').write(t.replace(a,b).encode('utf-8'))
    r=sh(['dotnet','build','PriceOfBread.SimCore','-c','Release','-v','q','--nologo','-p:NoWarn=all','-p:RunAnalyzers=false'])
    if r.returncode: p('##',n,'ビルドできない',r.stdout[-600:]);continue
    shutil.copy(S+'bin/Release/net10.0/PriceOfBread.SimCore.dll',W+'PriceOfBread.Tests/bin/Release/net10.0/PriceOfBread.SimCore.dll')
    r=sh(['dotnet','test','PriceOfBread.Tests','-c','Release','--no-build','--nologo','--filter','FullyQualifiedName~EmptyLandGainTests'])
    f=re.findall(r'^\s+失敗 PriceOfBread\.Tests\.EmptyLandGainTests\.(.*?) \[',r.stdout,re.M);s=re.findall(r'失敗:\s+(\d+)、合格:\s+(\d+)',r.stdout)
    p('##',n,'｜',('緑' if not f and s else '赤'),s,*['\n   '+x for x in f])
for f in org: open(S+f,'wb').write(org[f])
out.close()
