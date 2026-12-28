# (2378) c375lf 突然変異：使い捨ての写し（git archive した木）で 1 つずつ変え、事前登録 m2378 の表の試験だけを回す。
# 使い方：python -I -X utf8 mut_lf.py <写しの木> <出力> [番…]。写しの木はこの台本が毎回元へ戻す。
import sys,subprocess,re,os,datetime
root,out=sys.argv[1],sys.argv[2]; only=sys.argv[3:]
B='PriceOfBread.SimCore/BilateralMarket.cs'; T='PriceOfBread.SimCore/Transport.cs'; D='PriceOfBread.SimCore/Discovery.cs'
M=[
('0','対照（何も変えない）',[],'(全部緑)'),
('1','陸の成約でも海の残りを引く',[(B,'if (seaA) { capLeft[t] -= qA * Wg; capLeft[snA] -= qA * Wg; }','{ capLeft[t] -= qA * Wg; capLeft[snA] -= qA * Wg; }')],'A3 G2'),
('2','海の成約で海の残りを引き忘れる',[(B,'if (seaA) { capLeft[t] -= qA * Wg; capLeft[snA] -= qA * Wg; }','')],'A2 G2'),
('3','船の目標に陸の潜在量を足す',[(T,'=> ShareBasis(w).TotalPot * (1.0','=> (ShareBasis(w).TotalPot + RailTarget(w)) * (1.0')],'E'),
('4','内陸の端の分を陸へ足し忘れる',[(B,'if (!tr[t].r.IsPort) { landPotNew[t] += wA; landHaulNew[t] += wA * tr[t].landKm; }',''),(B,'if (!tr[snA].r.IsPort) { landPotNew[snA] += wA; landHaulNew[snA] += wA * tr[snA].landKm; }','')],'D D2 G2'),
('5','買い手の海が尽きた時に海の候補を最良の 1 つだけ外す',[(B,'!(buyerOut || candS[k] == cutS)','!(candS[k] == bestA)')],'B3 G2'),
('6','買い手の海 0 で行を終える枝を戻す',[(B,'                if (candS.Length < sellers.Count) {','                if (!SeaOpen(capLeft[t], Wg)) { m.ClearFailLp = lp; continue; }\n                if (candS.Length < sellers.Count) {'),(B,'if (buyerOut) buyerSea = false;','if (buyerOut) break;')],'A1 B1 B2 B3'),
('7','売り手の側の締めを外す',[(B,'Math.Min(seaWant[s], Math.Max(0, sellers[s].Stock - seaOut[s])) * Wg','seaWant[s] * Wg')],'C1 C2'),
('8','締めで海で出た量を引かない',[(B,'Math.Max(0, sellers[s].Stock - seaOut[s])','sellers[s].Stock')],'C2'),
('9','選んだ最良と比べず買い手の値段とだけ比べる',[(B,'double lim = Math.Min(bestDelA, lp);','double lim = lp;')],'B1 C3'),
('10','買い手の海がある行でも買い手の側へ書く',[(B,'needB = !buyerSea && want','needB = want')],'B4 B5'),
('11','陸の候補へ作り直さない',[(B,'        if (!ks.LandHalfKm(s, b, ix, out double half)) return false;\n        km = half','        if (!ks.LandHalfKm(s, b, ix, out double half) || half >= 0) return false;\n        km = half')],'B5'),
('12','作り直した候補を海の道として払う',[(B,'seaA = candR[bestPos] == RoadSea;','seaA = candR[bestPos] != RoadLand;')],'B5 G2'),
('13','州ごとの比を平均する',[(D,'horseSum += h;','horseSum += r.LastLandPotential;'),(D,'railSum += (water || !(horse > 0) ? f : f * rail / horse) * h + capital * r.LastLandPotential;','railSum += r.LastLandPotential * ((water || !(horse > 0) ? f : f * rail / horse) + capital * r.LastLandPotential / h);')],'F'),
('14','港の州を抜く',[(D,'            if (r.State != RegionState.Active) continue;\n            int ti = (int)r.Terrain;','            if (r.State != RegionState.Active || r.IsPort) continue;\n            int ti = (int)r.Terrain;')],'F'),
('15','後回しの列を選び直しで見ない',[(B,'                        if (pendN > 0)\n','                        if (pendN > 0 && LbOffForTest)\n')],'G1 ClearingLazyFill'),
('16','線路の目標が海の潜在量を読む',[(T,'s += System.Math.Max(0, r.LastLandPotential);','s += System.Math.Max(0, r.LastTradePotential);')],'E'),
('17','月の清算でも潜在量を書く（登録の外の追加）',[(B,'            double potential = potNew[t];\n            if (!thin)\n','            double potential = potNew[t];\n            if (tc > 0)\n')],'TradeClearing の月の清算'),
('18','海の荷の陸の脚を、使った港でなく自国の港の km で測る（登録の外の追加）',[(B,'landHaulNew[t] += wA * tr[t].landKm;','landHaulNew[t] += wA * tr[t].r.PortLandKm;')],'D2'),
('19','凍った四半期も海の潜在量を書き換える（追記 [11]）',[(B,'if (!ice || nations[tr[t].nation].World.WarmupFrozen) tr[t].r.LastTradePotential = potential;','tr[t].r.LastTradePotential = potential;')],'H1 H2'),
('20','船の取り分から凍った州を除かない（追記 [11]）',[(B,'var shareBasis = Transport.OpenShareBasis(W);','var shareBasis = Transport.ShareBasis(W);')],'H1'),
('21','助走でも凍った港の海の道を閉じる（追記 [11]）',[(B,'(!r.LastPortFrozen || W.WarmupFrozen)','!r.LastPortFrozen')],'H2 H3'),
('22','売り手の側に立てた量の払いを引かない（追記 [11]）',[(B,'wantSellPay += q * unitP;','')],'C6'),
('23','買い手の側に立てた量の払いを引かない（追記 [11]）',[(B,'wantBuyPay += q * unitP; ','')],'C6'),
]
F='|'.join('FullyQualifiedName~'+x for x in ('SeaLandFreightTests','CapSkipSellerPotentialTests','ClearingLazyFillTests','TradeClearingTests.月の清算','TradeClearingTests.潜在量'))
rd=lambda p:open(os.path.join(root,p),'rb').read()
def w(p,b): open(os.path.join(root,p),'wb').write(b)
log=open(out,'a',encoding='utf-8',newline='\n')
for no,name,ed,want in M:
    if only and no not in only: continue
    keep={p:rd(p) for p,_,_ in ed}
    try:
        for p,a,b in ed:
            s=rd(p); assert s.count(a.encode())==1,(no,p,s.count(a.encode()),a); w(p,s.replace(a.encode(),b.encode()))
        r=subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','-v','q','--nologo','--filter',F,'--logger','console;verbosity=normal'],cwd=root,capture_output=True)
        t=(r.stdout+r.stderr).decode('utf-8','replace')
        red=sorted(set(re.findall(r'^\s*(?:失敗|Failed) PriceOfBread\.Tests\.(\S+)',t,re.M))); green=len(set(re.findall(r'^\s*(?:成功|Passed) PriceOfBread\.Tests\.(\S+)',t,re.M)))
        err=' ビルドの誤り' if ' error CS' in t else ''
        log.write(f'| {no} | {name} | 予定 {want} | 赤 {len(red)}・緑 {green}{err} | {"・".join(x.replace("Tests.",":",1) for x in red)} |\n'); log.flush()
    finally:
        for p,b in keep.items(): w(p,b)
log.write('終わり '+datetime.datetime.now().isoformat(timespec='seconds')+'\n'); log.close()
