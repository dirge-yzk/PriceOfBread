import csv,sys,math,statistics as st
from collections import defaultdict
B='D:/PoB_work/keep_2400/base_ins/'
for s in (1,2,3):
    N=defaultdict(list)
    with open(B+f'nation_s{s}.tsv',encoding='utf-8-sig') as f:
        for r in csv.DictReader(f,delimiter='\t'):
            N[r['nation']].append((int(r['quarter']),float(r['creditJudgedDaysCount']),float(r['creditRepayableBoundDaysCount']),float(r['creditReserveCapMeanStock']),float(r['creditRepayableCapMeanStock']),float(r['fxRate']),float(r['nominalGdpPerYear'])))
    tot=b=0;dy=[];cap=[]
    for n,v in N.items():
        v.sort()
        p=None
        for q,d,bd,R,Y,fx,g in v:
            if d>0: tot+=d;b+=bd
            if p and p[0]==q-1 and p[4]>0 and Y>0 and d>0: dy.append(math.log(Y/p[4]))
            p=(q,d,bd,R,Y,fx,g)
    dy.sort()
    m=len(dy)
    print(s,'返せる額が効いた日',b/tot,'四半期の所得の変化 |ln| 中央',st.median(map(abs,dy)),'90%',sorted(map(abs,dy))[int(.9*m)],'半分以下の率',sum(x<-0.69 for x in dy)/m)
