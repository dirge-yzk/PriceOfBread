# (2447) 教育の 請求×率÷払い が 1 を下回る訳を分ける（記録だけ・腕の後に足した読み）：国×月の比の分布・払いが前の月から増えた月と減った月の比・足りない額の大きい国
#   python -I -X utf8 edu_bias.py <計器つきの生のフォルダ（種 1〜10）>
import csv,sys,statistics as st,collections as C
from multiprocessing import Pool
def one(s):
    r=csv.reader(open(f'{D}/fiscal_s{s}.tsv',encoding='utf-8-sig',newline=''),delimiter='\t'); h=next(r); ix={k:i for i,k in enumerate(h)}
    e=ix.get('claimEducationPerMonth',ix.get('claimLastMonthEducationPerMonth')); prev={}; o=[]
    for x in r:
        y=int(x[ix['year']]); n=x[ix['nation']]; k=float(x[ix['payRateShare']] or 0); c=float(x[e] or 0)*k; p=-float(x[ix['ledgerEducationPerMonth']] or 0); q=prev.get(n); prev[n]=p
        if y>=1800 and p>1e-6: o.append((y,n,c,p,q if q is not None else p))
    return o
D=sys.argv[1]
if __name__=='__main__':
    with Pool(5) as P: R=[z for o in P.map(one,range(1,11)) for z in o]
    for a,b in ((1800,1849),(1850,1899),(1900,1949)):
        Z=[z for z in R if a<=z[0]<=b]; r=sorted(z[2]/z[3] for z in Z); n=len(r)
        print(a,b,'行',n,'比の 5・25・50・75・95%',*(f'{r[int(n*q)]:.3f}' for q in (.05,.25,.5,.75,.95)),'Σ比',f'{sum(z[2] for z in Z)/sum(z[3] for z in Z):.3f}','請求÷前の月の払い（Σ）',f'{sum(z[2] for z in Z)/sum(z[4] for z in Z):.3f}')
        for nm,f in (('前の月より増えた',lambda z:z[3]>z[4]*1.001),('減った',lambda z:z[3]<z[4]*.999),('同じ',lambda z:abs(z[3]-z[4])<=.001*z[4])):
            W=[z for z in Z if f(z)]; 
            if W: print('   ',nm,len(W),f'Σ比 {sum(z[2] for z in W)/sum(z[3] for z in W):.3f}')
        G=C.defaultdict(lambda:[0,0])
        for z in Z: G[z[1]][0]+=z[2]; G[z[1]][1]+=z[3]
        T=sum(v[1] for v in G.values()); print('    足りない額の大きい国',' '.join(f'{k}:{v[0]/v[1]:.3f}({(v[1]-v[0])/T:.4f})' for k,v in sorted(G.items(),key=lambda kv:kv[1][0]-kv[1][1])[:8]))
