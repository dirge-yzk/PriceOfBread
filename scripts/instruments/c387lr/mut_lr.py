# (2425) c387lr 突然変異：使い捨ての写し（git archive した木）で 1 つずつ変え、事前登録 m2425 [5] の表の試験のクラスだけを回す。
# 使い方：python -I -X utf8 mut_lr.py <写しの木> <出力> [番…]。写しの木はこの台本が毎回元へ戻す。
import sys,subprocess,re,os,datetime
root,out=sys.argv[1],sys.argv[2]; only=sys.argv[3:]
B='PriceOfBread.SimCore/BilateralMarket.cs'
BACK='if (candR[bestPos] == RoadLandFromSea) { sellBackQ'
M=[
('0','対照（何も変えない）',[],''),
('1','量の 2 度引きを戻す',[('(m.Stock - sellBackQ)','m.Stock'),('(m.Stock - buyBackQ)','m.Stock')],'L1L2 L7'),
('2','予算の側だけ戻す',[('budget[t] + sellBackPay - wantSellPay','budget[t] - wantSellPay'),('budget[t] + buyBackPay - wantBuyPay','budget[t] - wantBuyPay')],'L5'),
('2b','予算の買い手の側だけ戻す（登録の外の追加）',[('budget[t] + buyBackPay - wantBuyPay','budget[t] - wantBuyPay')],'L5'),
('3','海で通った荷も足し戻す',[(BACK,'if (seaA || candR[bestPos] == RoadLandFromSea) { sellBackQ')],'L6 L7'),
('4','初めから陸の荷も足し戻す',[(BACK,'if (!seaA) { sellBackQ')],'L4'),
('5','買い手の海が開いている間の荷も買い手の側へ足し戻す',[('if (!buyerSea) { buyBackQ','{ buyBackQ')],'L7'),
('6','前の四半期でなく今の四半期の凍りを見る',[('(clearingQuarter + Calendar.QuartersPerYear - 1) % Calendar.QuartersPerYear)','clearingQuarter % Calendar.QuartersPerYear)')],'T1T2 T3'),
('7','いつも起こす',[('|| thaw[t];','|| true;')],'T4 ClearingThrottleScan'),
('8','氷で起きた番の行の倍を番の数のままにする',[('if (inTurn && !wakeThr) potW = idleN;','if (inTurn && (!wakeThr || thaw[t])) potW = idleN;')],'T1T2'),
('9','初めから陸の組に危険を戻す',[('if (hostileRow && road2 == RoadSea)','if (hostileRow)'),('if (hostileRow && proad == RoadSea)','if (hostileRow)'),('if (risk2 > 0 && LandFare','if (road2 == RoadSea && risk2 > 0 && LandFare'),('if (prisk > 0 && LandFare','if (proad == RoadSea && prisk > 0 && LandFare')],'R1'),
('10','海から陸へ替えた荷に危険を戻す（本走査）',[('{ road2 = RoadLandFromSea; km2 = km2L; fac2 = fac2L;','{ road2 = RoadLandFromSea; km2 = km2L; fac2 = fac2L + risk2 + bb2;')],'R2'),
('10b','成約の途中で陸へ替えた荷に危険を戻す（登録の外の追加）',[('candK![k] = km3; candF![k] = fac3;','fac3 += hostileRow ? PairRisk(sn3, t) : 0.0; candK![k] = km3; candF![k] = fac3;')],'R5 G1'),
('11','海の道からも危険を外す',[('if (hostileRow && road2 == RoadSea)','if (hostileRow && road2 == RoadLandFromSea)'),('if (hostileRow && proad == RoadSea)','if (hostileRow && proad == RoadLandFromSea)')],'R3'),
('12','危険を見て道を選び直さない',[('&& fac2R < fac2)','&& fac2R < 0)'),('&& pfacR < pfac)','&& pfacR < 0)')],'R4'),
('13','危険で陸を選んだ組を、海が使えない時に通らなかった量へ立てる',[('&& fac2R < fac2) { road2 = RoadLand;','&& fac2R < fac2) { if (!thin && !(buyerSea && SeaOpen(capLeft[sn], Wg))) rmN = AddCut(sc, rmN, s2, 0, km2); road2 = RoadLand;')],'R4'),
('14','後回しの充填の側だけ陸の道に危険を戻す',[('if (hostileRow && proad == RoadSea)','if (hostileRow)'),('if (prisk > 0 && LandFare','if (proad == RoadSea && prisk > 0 && LandFare')],'G1'),
('15','後回しの充填の側だけ道を選び直さない（登録の外の追加）',[('&& pfacR < pfac)','&& pfacR < 0)')],'G1'),
]
F='|'.join('FullyQualifiedName~'+x for x in ('LandRestTests','ClearingThrottleScanTests'))
p=os.path.join(root,B); src=open(p,'rb').read(); log=open(out,'a',encoding='utf-8',newline='\n')
for no,name,ed,want in M:
    if only and no not in only: continue
    s=src
    for a,b in ed:
        assert s.count(a.encode())==1,(no,s.count(a.encode()),a); s=s.replace(a.encode(),b.encode())
    try:
        open(p,'wb').write(s)
        r=subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','--nologo','--filter',F,'--logger','console;verbosity=normal'],cwd=root,capture_output=True)
        t=(r.stdout+r.stderr).decode('utf-8','replace')
        red=sorted(set(re.findall(r'^\s*(?:失敗|Failed) PriceOfBread\.Tests\.(\S+)',t,re.M))); green=len(set(re.findall(r'^\s*(?:成功|Passed) PriceOfBread\.Tests\.(\S+)',t,re.M)))
        names=[x.split('.',1)[1].split('_')[0] if x.startswith('LandRest') else 'ClearingThrottleScan' for x in red]; miss=[w for w in want.split() if w not in names]
        err=' ビルドの誤り' if 'error CS' in t else ''
        log.write(f'| {no} | {name} | 予定 {want or "全部緑"} | 赤 {len(red)}・緑 {green}{err} | {"・".join(sorted(set(names)))} | {"予定の赤が欠けた "+"・".join(miss) if miss else ("対照" if no=="0" else "当たり")} |\n'); log.flush()
    finally: open(p,'wb').write(src)
log.write('終わり '+datetime.datetime.now().isoformat(timespec='seconds')+'\n'); log.close()
