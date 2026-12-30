# (2376) 貸し残高（mbilln_s の bankLoansQ÷quarters・国ごとの和）：ロシア・清・世界の時代ごとの平均。基線 20 種と腕 20 種・10 対 10 の幅。記録だけ
import sys,random,statistics as st,collections as C
P=((1783,1815),(1816,1849),(1850,1899),(1900,1949)); a=sys.argv[1:]
def one(d,s):
    o=C.Counter()
    with open(f'{d}/mbilln_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); I=[h.index(c) for c in('year','nation','quarters','bankLoansQ','popK')]
        for l in f:
            t=l.rstrip('\r\n').split('\t'); y=int(t[I[0]]); q=float(t[I[2]]); p=next((i for i,(u,v) in enumerate(P) if u<=y<=v),None)
            if p is None or q<=0: continue
            for n in ({t[I[1]]}&{'ロシア','清'}): o[n,p]+=float(t[I[3]])/q
    return o
B=[one(a[0],s) for s in range(1,11)]+[one(a[1],s) for s in range(11,21)]; L=[one(a[2],s) for s in range(1,11)]+[one(a[3],s) for s in range(11,21)]
r=random.Random(1); print('国','年','10 対 10 の幅','比 20 対 20','比 M','比 S11',sep='\t')
for n in('ロシア','清'):
    for p in range(4):
        b=[x[n,p] for x in B]; l=[x[n,p] for x in L]; v=b[:]; w=[]
        for _ in range(4000): r.shuffle(v); w.append(st.mean(v[:10])/st.mean(v[10:]))
        w.sort(); print(n,f'{P[p][0]}〜{P[p][1]}',f'{w[100]:.3f}〜{w[3899]:.3f}',*(f'{st.mean(x)/st.mean(y):.3f}' for x,y in((l,b),(l[:10],b[:10]),(l[10:],b[10:]))),sep='\t')
