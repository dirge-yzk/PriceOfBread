# 突然変異（EmptyLandGainTests の 1 クラス）：python -I -X utf8 mut.py <使い捨ての木> ＝変異ごとに赤の試験の名を出し、終わりに元へ戻す。対照 1 回は緑
import subprocess,sys,re
R=sys.argv[1];S=R+'/PriceOfBread.SimCore/'
M=[('対照（変異なし）',None,None,None),
('V0 損得の条件を外す','Diplomacy.cs','.Net > 0)) continue;','.Net > -1e300)) continue;'),
('V1 船を外す','Diplomacy.cs','internal double Net => Tax - Ship;','internal double Net => Tax;'),
('V2 専売を本国の全ての層から足す（c359el の形）','Diplomacy.cs','return new(farmers > 0 ? tax / farmers : 0,','return new(farmers > 0 ? (tax - w.Region.StateSpent[(int)TreasuryCat.StateMonopoly]) / farmers : 0,'),
('V3 充足 1 の届きで読む','Diplomacy.cs','[0.0, 1.0, 0.0, 0.0], AdminFill = 0 }','[0.0, 1.0, 0.0, 0.0], AdminFill = 1 }'),
('V4 上限の条件を戻す','World.cs','if (target.Nation is not null && Diplomacy.DependentCount(SelfPower) >=','if (Diplomacy.DependentCount(SelfPower) >='),
('V5 〈＋1〉を戻す','Diplomacy.cs','(q.Colonies + (state ? 1 : 0) + econ)','(q.Colonies + 1 + econ)'),
('V6 先頭の土地だけ','Diplomacy.cs','foreach (var col in target.ColonyList)\n        {\n            tax +=','foreach (var col in target.ColonyList.GetRange(0, 1))\n        {\n            tax +='),
('V7 船の値段を市場の値段へ','Diplomacy.cs',' * refPerCap * w.CostPriceLevel);',' * w.Region.Markets[Catalog.SailingShipId].Price / c.TransportCapPerUnit);'),
('V8 船腹を今の負担で割らない','Diplomacy.cs','w.ShipCapacity / (1.0 + w.ColonialShipBurden) * c.TransportDecay','w.ShipCapacity * c.TransportDecay'),
('V9 計器の 5 年後の専売を取らない','Instruments/InstrumentsWar.cs','x.Sum[k, 2] -= r.StateSpent[(int)TreasuryCat.StateMonopoly];',''),
('V10 計器の土地の数を数えない','Instruments/InstrumentsWar.cs','x.AddedLands++;','')]
for n,f,o,w in M:
    if f:
        b=open(S+f,'rb').read();assert b.count(o.encode())==1,(n,b.count(o.encode()));open(S+f,'wb').write(b.replace(o.encode(),w.encode()))
    try:
        a=subprocess.run(['dotnet','test',R+'/PriceOfBread.Tests','-c','Release','--filter','FullyQualifiedName~EmptyLandGainTests'],capture_output=True,text=True,encoding='utf-8',errors='replace').stdout
        red=sorted(set(re.findall(r'^\s+失敗 PriceOfBread\.Tests\.EmptyLandGainTests\.(.+?) \[',a,re.M)));print('##',n,'｜','赤 %d'%len(red) if red else '緑' if '成功!' in a else 'ビルドか実行の失敗');[print('  ',x) for x in red];sys.stdout.flush()
    finally:
        if f: open(S+f,'wb').write(b)
