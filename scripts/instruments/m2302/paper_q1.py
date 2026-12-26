# (2302) 事前登録 [15]c の紙の台本の写し。D:/PoB_work/c359el_paper（q1.py）と、その下の M（q2.py・設計の台本 opt.py と ext*.pkl が要る）で走らせた
import csv,collections as C,pickle,statistics as st
from multiprocessing import Pool
b='D:/PoB_work/keep_2301/base_ins/'
F=lambda v:float(v) if v not in('','nan','-',None) else float('nan')
def f(s):
    T={};P=C.defaultdict(list);R={};AF=C.defaultdict(lambda:[0,0])
    for r in csv.DictReader(open(b+f'trnation_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'): T[(s,int(r['year']),r['nation'])]=(F(r['shipCapacityEnd']),F(r['railTargetIndex']),F(r['shipFillShare']))
    for r in csv.DictReader(open(b+f's4cost_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'): P[(s,int(r['year']),r['nation'])].append((F(r['fxRate']),F(r['priceLevel']),F(r['costPriceLevel'])))
    for r in csv.DictReader(open(b+f'pxgoods_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
        if r['goodName'] in('帆船','汽船','行政'): R[r['goodName']]=F(r['refPriceIndex'])
    for r in csv.DictReader(open(b+f'nation_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
        x=F(r['adminFillMeanShare'])
        if x==x: a=AF[(s,int(r['year']),r['nation'])];a[0]+=x;a[1]+=1
    return T,dict(P),R,{k:v[0]/v[1] for k,v in AF.items()}
if __name__=='__main__':
    T={};P={};A={}
    with Pool(5) as p:
        for t,q,r,a in p.map(f,range(1,11)): T.update(t);P.update(q);A.update(a);R=r
    pickle.dump((T,P,R,A),open('q1.pkl','wb'));print(R)
    for n in('清','日本','イギリス','フランス'):
        for y in range(1790,1851,10):
            q=[x for s in range(1,11) for x in P.get((s,y,n),[])];t=[T[(s,y,n)] for s in range(1,11) if (s,y,n) in T];a=[A[(s,y,n)] for s in range(1,11) if (s,y,n) in A]
            if q and t and a: print(n,y,'fx %.2f P %.2f 自己費用 %.2f(%.2f-%.2f)'%(*[st.median(x[i] for x in q) for i in range(3)],min(x[2] for x in q),max(x[2] for x in q)),'目標 %.0f 容量 %.0f 充足 %.2f 充足×目標 %.0f'%(*[st.median(x[i] for x in t) for i in range(3)][1::-1],st.median(x[2] for x in t),st.median(x[1]*x[2] for x in t)),'行政の充足 %.2f'%st.median(a))
