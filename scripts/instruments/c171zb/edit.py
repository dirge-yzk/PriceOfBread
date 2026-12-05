import sys
p='docs/機能の台帳.md'
b=open(p,'rb').read(); t=b.decode('utf-8')
step=sys.argv[1]
R={
'2':[
 ('—（FactionForgetQuarters は消した＝(747)・d89628066）','—（FactionForgetQuarters は消した＝(749) の合流の片付けで宣言が墓標の注になった・機構は (747) d89628066 で止めた・c8622f9ce）',1),
 ('—（StapleDemandRebalance は消した＝(1281) c132kx・e15efcad7）','—（StapleDemandRebalance は消した＝文字列に名が残る 1・MultiNationSim.cs の計算量の説明の文字列・(1281) c132kx・e15efcad7）',1),
 ('—（LaborWeightsByPower は消した＝(1521) c169g7・905f76f68）','—（LaborWeightsByPower は消した＝文字列に名が残る 1・MultiNationSim.cs の計算量の説明の文字列・(1521) c169g7・905f76f68）',1),
],
'3':[
 ('—（硝石丘の枝と NiterBedEnabled・NiterBedProductivity は消した＝(1175) c116cl・87fb383da）','—（NiterBedEnabled・NiterBedProductivity は消した＝硝石丘の枝ごと・(1175) c116cl・87fb383da）',1),
 ('—（CrownParliament.cs の RadioFill の読み手は消した＝(1193) c119nd・41d0540c4）','—（RadioFill は消した＝CrownParliament.cs の読み手・(1193) c119nd・41d0540c4）',2),
 ('—（MultiNationSim.cs の Territory.Holding の読み手は消した＝(1335) c140hf・e042ab55d）','—（Holding は消した＝MultiNationSim.cs の読み手・Territory.Holding・(1335) c140hf・e042ab55d）',1),
 ('—（ColonialResources・ColonialAccess・ColonialAccess() は消した＝(1251) c127kc・47e2c4fa1）','—（ColonialResources・ColonialAccess は消した＝欄 ColonialAccess と関数 ColonialAccess() の両方・(1251) c127kc・47e2c4fa1）',1),
 ('—（武力の解錠の器 ForceUnlock は消した＝(551) gc1・17e26ccd7）','—（ForceUnlock は消した＝武力の解錠の器・(551) gc1・17e26ccd7）',1),
 ('—（c.ScarceMineralGate は消した＝(1089) c104fb・b24040fe0）','—（ScarceMineralGate は消した＝(1089) c104fb・b24040fe0）',1),
 ('—（c.ScarceCountsIncludeColonies は消した＝(1089) c104fb・f0e08f644）','—（ScarceCountsIncludeColonies は消した＝(1089) c104fb・f0e08f644）',1),
 ('—（Simulation.cs の TradeAccess の読み手は消した＝(1251) c127kc・47e2c4fa1）','—（TradeAccess は消した＝Simulation.cs の読み手・(1251) c127kc・47e2c4fa1）',1),
 ('—（sim.RebaselineInvariants は消した＝(1484) c161ob・8069ce4a4）','—（RebaselineInvariants は消した＝OpeningBake.cs の読み手・sim.RebaselineInvariants() の呼び・(1484) c161ob・8069ce4a4）',1),
],
}
for old,new,n in R[step]:
    c=t.count(old)
    assert c==n,(old,c)
    assert ';' not in new and '|' not in new
    t=t.replace(old,new)
open(p,'wb').write(t.encode('utf-8'))
print('ok',step)
