# 基線の数：外資の残高（金建て・世界の和）と逃げの受け取り（invfin）・為替の幅・不履行の和
import csv,sys
from collections import defaultdict
D=sys.argv[1]
B=[(1783,1799),(1800,1815)]
for s in map(int,sys.argv[2:]):
    out=[]
    F=defaultdict(float);G=defaultdict(float)
    with open(f"{D}/nation_s{s}.tsv",encoding="utf-8",newline="") as f:
        r=csv.reader(f,delimiter="\t");h=next(r);ix=[h.index(c) for c in("quarter","year","foreignCapitalIn","fxRate","nominalGdpPerYear","sovereignDefaultCumulativeCount","displayName")]
        lo=9;hi=0;dfl=defaultdict(float);nat={}
        for x in r:
            q,y,fc,fx,g,d,n=(x[i] for i in ix);y=int(y)
            fx=float(fx);
            if y<=1815: lo=min(lo,fx);hi=max(hi,fx)
            F[int(q)]+=float(fc)*fx;G[int(q)]+=float(g)*fx
            nat[n]=max(nat.get(n,0),float(d or 0))
    T=defaultdict(float)
    import os
    if os.path.exists(f"{D}/invfin_s{s}.tsv"):
      with open(f"{D}/invfin_s{s}.tsv",encoding="utf-8",newline="") as f:
        r=csv.reader(f,delimiter="\t");h=next(r);ix=[h.index(c) for c in("year","fxRate","capFlightGotInCall","othFlightGotInCall","fciNewFlowStockDelta")]
        for x in r:
            y=int(x[ix[0]]);
            if y<=1815: b=0 if y<1800 else 1;T[b]+=-(float(x[ix[2]])+float(x[ix[3]]))*float(x[ix[1]]);T[b+2]+=float(x[ix[4]])*float(x[ix[1]])
    print(s,"外資の残高（金）1799末 %.4g 1815末 %.4g 1849末 %.4g"%(F[67],F[131],F[267]),"÷年GDP %.5f %.5f"%(F[67]/G[67],F[131]/G[131]),"逃げの受け渡し 1783-99 %.4g 1800-15 %.4g"%(T[0],T[1]),"新規 %.4g %.4g"%(T[2],T[3]),"為替 1815まで %.3f〜%.3f"%(lo,hi),"不履行の計 %d"%sum(nat.values()))
