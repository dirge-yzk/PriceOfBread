# 使い捨て（(1518) c168zk 項 1 の写し）：台帳の錨の列の 27 本の印を〈—（名 は消した＝(番号) 線・短い SHA）〉へ置き換える。バイトで読み書き。
#   python -X utf8 apply_stamps.py <台帳 md>
import sys, re
md = sys.argv[1]
K = 'e15efcad7'
T = [  # (行, 旧の印, 新の印)
 ('S16-17', '—（MilitaryWarMultFromContact は消した＝(1281) c132kx）', '—（MilitaryWarMultFromContact は消した＝(1281) c132kx・' + K + '）'),
 ('S25-13', '—（DefeatShockTensionRelief は消した＝(1154) c113sw）', '—（DefeatShockTensionRelief は消した＝(1154) c113sw・ae099e680）'),
 ('S25-13', '—（DefeatShockProtectMin は消した＝(1154) c113sw）', '—（DefeatShockProtectMin は消した＝(1154) c113sw・ae099e680）'),
 ('S25-53', '—（DefeatedShock は消した＝(1154) c113sw）', '—（DefeatedShock は消した＝(1154) c113sw・ae099e680）'),
 ('S23-H024', '—（MilitaryWarMult・WarMobilizationDepth は (1289) で消した）', '—（MilitaryWarMult・WarMobilizationDepth は消した＝(1289) c133cl・263fd8066）'),
 ('S01-H015', '—（硝石丘の枝と NiterBedEnabled・NiterBedProductivity は消した＝(1175) c116cl）', '—（硝石丘の枝と NiterBedEnabled・NiterBedProductivity は消した＝(1175) c116cl・87fb383da）'),
 ('S11-H003d', '—（EduReachFromAdmin は消した＝(1281) c132kx）', '—（EduReachFromAdmin は消した＝(1281) c132kx・' + K + '）'),
 ('S11-H005b', '—（TeacherQualityWeight は消した＝(1281) c132kx）', '—（TeacherQualityWeight は消した＝(1281) c132kx・' + K + '）'),
 ('S12-H016a', '—（MerchantArtisanCapitalRise は消した＝(1281) c132kx）', '—（MerchantArtisanCapitalRise は消した＝(1281) c132kx・' + K + '）'),
 ('S12-H016b', '—（MerchantArtisanCapitalRise は消した＝(1281) c132kx）', '—（MerchantArtisanCapitalRise は消した＝(1281) c132kx・' + K + '）'),
 ('S21-20', '—（DevaluationCapReliefExp は消した＝(1281) c132kx）', '—（DevaluationCapReliefExp は消した＝(1281) c132kx・' + K + '）'),
 ('S26-40', '—（消した＝(1251) c127kc・★(1254)）', '—（植民地財を代金なしに補充する枝 は消した＝(1251) c127kc・★(1254)・6fd179094）'),
 ('S26-41', '—（ColonialResources・ColonialAccess・ColonialAccess() は消した＝(1251) c127kc）', '—（ColonialResources・ColonialAccess・ColonialAccess() は消した＝(1251) c127kc・47e2c4fa1）'),
 ('S27-H011', '—（消した＝(956) c85hs・SimCore の grep 0）', '—（HeldSince は消した＝(956) c85hs・82ff1811a）'),
 ('S27-H032', '—（武力の解錠の器は消した＝(551) gc1・ForceUnlock の grep 0）', '—（武力の解錠の器 ForceUnlock は消した＝(551) gc1・17e26ccd7）'),
 ('S27-H057', '—（消した＝(1081) c103dm）', '—（FormationLegitimacyBoost は消した＝(1081) c103dm・3f165ac0d）'),
 ('S22-H007', '—（MintBuysAtMarket は既定 1.0 を焼き込んで消した＝(1168) c115sb）', '—（MintBuysAtMarket は消した＝(1168) c115sb・既定 1.0 の焼き込み・074f81278）'),
 ('S22-H043', '—（CoercionUpkeepRate の grep 0＝(135) で消した）', '—（CoercionUpkeepRate は消した＝(135)・62eea7e46）'),
 ('S22-H044', '—（BondRateDebtQuad の grep 0＝(96) で消した）', '—（BondRateDebtQuad は消した＝(96)・d90c45cda）'),
 ('S22-H047', '—（CreditDemandDriven の grep 0＝(82) で消した）', '—（CreditDemandDriven は消した＝(82)・8ab4dec44）'),
 ('S22-H049', '—（FiscalQuarterlyGating の grep 0）', '—（FiscalQuarterlyGating は消した＝㊿ 恒等の整理 2026-09-26・07922f056）'),
 ('S22-H050', '—（MintFloorRespectsReserve の SimCore の grep 0＝(210) で器ごと消した）', '—（MintFloorRespectsReserve は消した＝(210)・コミットの件名は (208)・97f8f69c8）'),
 ('S22-H052', '—（SilverParityFromRatio は既定 1.0 を焼き込んで消した＝(1168) c115sb）', '—（SilverParityFromRatio は消した＝(1168) c115sb・既定 1.0 の焼き込み・074f81278）'),
 ('S04-P01', '—（SubsistenceNoBoughtTech は消した＝(1281) c132kx）', '—（SubsistenceNoBoughtTech は消した＝(1281) c132kx・' + K + '）'),
 ('S04-10', '—（StapleDemandRebalance は消した＝(1281) c132kx）', '—（StapleDemandRebalance は消した＝(1281) c132kx・' + K + '）'),
 ('S04-24', '—（SubsistenceNoBoughtTech は消した＝(1281) c132kx）', '—（SubsistenceNoBoughtTech は消した＝(1281) c132kx・' + K + '）'),
 ('S04-33', '—（EduReachFromAdmin は消した＝(1281) c132kx）', '—（EduReachFromAdmin は消した＝(1281) c132kx・' + K + '）'),
]
assert len(T) == 27
ls = open(md, 'rb').read().split(b'\n')
done = 0
for rid, old, new in T:
    ob, nb = old.encode('utf-8'), new.encode('utf-8')
    hit = [i for i, l in enumerate(ls) if l.startswith(b'| ' + rid.encode() + b' |') and ob in l]
    assert len(hit) == 1, (rid, old, len(hit))
    i = hit[0]
    cells = ls[i].split(b'|')
    assert cells[5].count(ob) == 1 and ls[i].count(ob) == 1, (rid, 'cell')
    cells[5] = cells[5].replace(ob, nb)
    ls[i] = b'|'.join(cells); done += 1
open(md, 'wb').write(b'\n'.join(ls))
print('置き換えた印', done)
