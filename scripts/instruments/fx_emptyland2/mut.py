# 突然変異（EmptyLandGainTests の 1 クラス）：python -I -X utf8 mut.py <使い捨ての木> [変異の番号…] ＝変異ごとに赤の試験の名を出し、終わりに元へ戻す。対照 1 回は緑
import subprocess,sys,re
R=sys.argv[1];S=R+'/PriceOfBread.SimCore/'
M=[('対照（変異なし）',None,None,None),
('V0 損得の条件を外す','Diplomacy.cs','.Net > 0)) continue;','.Net > -1e300)) continue;'),
('V1 船を外す','Diplomacy.cs','internal double Net => Tax - Ship;','internal double Net => Tax;'),
('V13 社会保障を頭数の満額で引く（反証を受けた形）','Diplomacy.cs','return new(tax, burden *','return new(tax - 0.6 * w.CostPriceLevel * w.SocialSecurity * target.ColonyList.Sum(x => x.PopSize), burden *'),
('V14 徴税の歩から計器への配線を外す','Fiscal.cs','        Instruments.LandTax(w, taxPayers, taxClaim);',''),
('V15 給付の請求の枠を外す（給付を足りない分から決める木では、届きから行政の足り具合を外す）','Fiscal.cs',('=> Math.Min(perHead * w.CostPriceLevel * level * heads, (c.WelfareRevenueShare * w.FiscalCapacityPerMonth).Value);',' * PoliticalQuantities.Clamp01(r.AdminFill);'),('=> perHead * w.CostPriceLevel * level * heads;',';')),
('V16 計器の税の見込みを半分にする','Instruments/InstrumentsWar.cs','return "\\t" + F(taxM) + ','return "\\t" + F(taxM / 2) + '),
('V2 本国の専売の額を農民 1 人あたりに足す（c359el の式そのものではない：届きの割り戻しと行政の満額は入れない）','Diplomacy.cs','return new(farmers > 0 ? tax / farmers : 0,','return new(farmers > 0 ? (tax - w.Region.StateSpent[(int)TreasuryCat.StateMonopoly]) / farmers : 0,'),
('V3 充足 1 の届きで読む','Diplomacy.cs','[0.0, 1.0, 0.0, 0.0], AdminFill = 0 }','[0.0, 1.0, 0.0, 0.0], AdminFill = 1 }'),
('V21 同意を本国の農民の算入で読む','Diplomacy.cs','AssessPop(w, c, p, voice, w.TaxRate','AssessPop(w, c, p, c.TaxConsentWeight > 0 ? InterestGroups.SuffrageInclusion(w, r, p) : null, w.TaxRate'),
('V22 計器の同意を本国の農民の算入で読む','Instruments/InstrumentsWar.cs','AssessPop(w, c, p, voice, w.TaxRate','AssessPop(w, c, p, c.TaxConsentWeight > 0 ? InterestGroups.SuffrageInclusion(w, r, p) : null, w.TaxRate'),
('V5 〈＋1〉を戻す','Diplomacy.cs','(q.Colonies + (state ? 1 : 0) + econ)','(q.Colonies + 1 + econ)'),
('V6 先頭の土地だけ','Diplomacy.cs','foreach (var col in target.ColonyList)\r\n        {\r\n            tax +=','foreach (var col in target.ColonyList.GetRange(0, 1))\r\n        {\r\n            tax +='),
('V7 船の値段を市場の値段へ','Diplomacy.cs','(w.ShipCapacity * c.TransportDecay * refPerCap + Catalog.RefPrices[fuelG] * fuelQty) / (1.0 + w.ColonialShipBurden) * w.CostPriceLevel);','(w.ShipCapacity * c.TransportDecay * w.Region.Markets[Catalog.SailingShipId].Price / c.TransportCapPerUnit + Catalog.RefPrices[fuelG] * fuelQty * w.CostPriceLevel) / (1.0 + w.ColonialShipBurden));'),
('V8 船腹を今の負担で割らない','Diplomacy.cs','fuelQty) / (1.0 + w.ColonialShipBurden) * w','fuelQty) * w'),
('V17 燃料を外す','Diplomacy.cs',' + Catalog.RefPrices[fuelG] * fuelQty)',')'),
('V18 燃料を船腹の全部で数える（帆船も焚く）','Diplomacy.cs','c.ShipFuelRate * steam * w.ShipCapacity)','c.ShipFuelRate * w.ShipCapacity)'),
('V20 原油が足りなくても原油で数える','Diplomacy.cs','c.ShipFuelRate * steam * w.ShipCapacity);','c.ShipFuelRate * steam * w.ShipCapacity); if (w.Region.Markets[Catalog.CrudeOilId].LastProduced > 0) (fuelG, fuelQty) = (Catalog.CrudeOilId, c.ShipFuelRate * steam * w.ShipCapacity / c.ColonyFuelOilEnergyRatio);'),
('V19 計器の燃料を外す','Instruments/InstrumentsWar.cs',' + coalQ * fuel);',');'),
('V9 計器の 5 年後の専売を取らない','Instruments/InstrumentsWar.cs','x.Sum[k, 2] -= r.StateSpent[(int)TreasuryCat.StateMonopoly];',''),
('V10 計器の土地の数を数えない','Instruments/InstrumentsWar.cs','x.AddedLands++;',''),
('V11 計器のほかの払いを取らない','Instruments/InstrumentsWar.cs','default: x.Sum[k, 5] += r.StateSpent[i]; break;','default: break;'),
('V12 計器の兵の給与と工事の材料と国営工場の損益を分けない','Instruments/InstrumentsWar.cs','case TreasuryCat.Army: x.Sum[k, 8] += r.StateSpent[i]; break; case TreasuryCat.FactoryBuild: x.Sum[k, 6] += r.StateSpent[i]; break; case TreasuryCat.StateFactory: x.Sum[k, 7] += r.StateSpent[i]; break; ','')]
if len(sys.argv)>2: M=[M[0]]+[m for m in M if m[0].split()[0] in sys.argv[2:]]
for n,f,o,w in M:
    if f:
        b=open(S+f,'rb').read()
        if isinstance(o,tuple): o,w=max(zip(o,w),key=lambda x:b.count(x[0].encode()))   # 木によって在る方の字（どちらも無ければ下で止まる）
        assert b.count(o.encode())==1,(n,b.count(o.encode()));open(S+f,'wb').write(b.replace(o.encode(),w.encode()))
    try:
        a=subprocess.run(['dotnet','test',R+'/PriceOfBread.Tests','-c','Release','--filter','FullyQualifiedName~EmptyLandGainTests'],capture_output=True,text=True,encoding='utf-8',errors='replace').stdout
        red=sorted(set(re.findall(r'^\s+失敗 PriceOfBread\.Tests\.EmptyLandGainTests\.(.+?) \[',a,re.M)));print('##',n,'｜','赤 %d'%len(red) if red else '緑' if '成功!' in a else 'ビルドか実行の失敗');[print('  ',x) for x in red];sys.stdout.flush()
    finally:
        if f: open(S+f,'wb').write(b)
