import sys
p=sys.argv[1]
b=open(p,'rb').read().decode('utf-8')
nl='\r\n' if '\r\n' in b else '\n'
L=b.split(nl)
anchors=[
 ("seaHalf[t0] = Geo.DistanceKm(tr[t0].lat", 1, "b1 海の点"),
 ("terrCost[t0] = m0;", 1, "b2 地形"),
 ("else for (int t0 = 0; t0 < tc; t0++) landNode[t0] = -1;", 0, "b3 陸の点"),
 ("(ks.RSig, ks.RSigNext) = (rg, ks.RSig);", 1, "b4 距離の表の捨て"),
 ("for (int s0 = 0; s0 < tc; s0++) natSt[ks.NatCur[tr[s0].nation]++] = s0;", 1, "b5 lb"),
 ("else { Array.Fill(w0.ImportFromByGood, null!);", 1, "c1 impTop"),
 ("expByGood[i] = w0.ExportsByGood!; impByGood[i] = w0.ImportsByGood!;", 1, "c2 expByGood"),
 ("Instruments.RpSnapshot(firstClearingOfQuarter", 0, "c3 計器の頭"),
 ("if (eligible > 0) freightRate = c.FreightRatePer10Mm;", 1, "c4 船主"),
 ("if (bill[t2]) budget[t2] = double.PositiveInfinity;", 1, "c5 返済・予算"),
 ("r2.Pops[r2.InvestorPopIndex].Size > 1e-9) portOwner[t2]", 1, "d1 港"),
 ("if (uwSize > 1e-9) underwriters[i2] = uw;", 1, "d2 保険"),
 ("foreach (var mC in rC.Markets) { mC.ClearFailLp = 0;", 0, "d3 印の消し"),
 ("var nameRank = sc.NameRanks(tr, tc);", 0, "d4 名の順位"),
 ("idleKey[t0] = hk;", 2, "d5 名の hash"),
 ("Array.Sort(gOrder, (a, b) =>", 1, "d6 財の順"),
 ("if (a1On) { a1Tot = A1Index(tr, tc, gc, sc);", 0, "d7 A1Index"),
]
out=[];pend={}
for i,l in enumerate(L):
    out.append(l)
    for a,skip,name in anchors:
        if a in l:
            pend[i+skip]=name
    if i in pend:
        out.append('        Laps.Lap(ref lapM, "7 清算/1 前準備/x '+pend.pop(i)+'");')
assert not pend, pend
open(p,'wb').write(nl.join(out).encode('utf-8'))
