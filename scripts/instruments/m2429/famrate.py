# (2429) 飢えの死の率（千人年あたり・popclose_s の deathsFamineK÷populationK）を時代ごとに、基線 keep_2424 と腕（keep_2429）で並べる。幅は基線の 20 種の並べ替え。引数なし。記録だけ・結果を見た後に組んだ。
import sys,random,statistics as st
from concurrent.futures import ProcessPoolExecutor
B='D:/PoB_work/keep_2424/'; A='D:/PoB_work/'
def one(a):
    d,s=a; o={}
    with open(f'{d}/popclose_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); iy,idd,ip=(h.index(c) for c in('year','deathsFamineK','populationK'))
        for l in f:
            c=l.rstrip('\r\n').split('\t'); y=int(c[iy])
            for k,(u,v) in {'1784〜1949':(1784,1949),'1784〜1799':(1784,1799),'1800〜1815':(1800,1815),'1816〜1849':(1816,1849),'1850〜1899':(1850,1899),'1900〜1949':(1900,1949)}.items():
                if u<=y<=v:
                    x=o.setdefault(k,[0,0]); x[0]+=float(c[idd] or 0); x[1]+=float(c[ip] or 0)/4
    return {k:1000*a/b for k,(a,b) in o.items()}
if __name__=='__main__':
    J=[(B+'base_ins',s) for s in range(1,11)]+[(B+'a11',s) for s in range(11,21)]+[(A+'keep_2429/base_ins',s) for s in range(1,11)]+[(A+'keep_2429/a11',s) for s in range(11,21)]
    with ProcessPoolExecutor(5) as ex: R=list(ex.map(one,J))
    r=random.Random(1)
    for k in R[0]:
        b=[x[k] for x in R[:20]]; a=[x[k] for x in R[20:]]; m=[]
        for _ in range(4000): z=b[:]; r.shuffle(z); m.append(sum(z[:10])/sum(z[10:]))
        m.sort(); print(k,f'M {sum(a[:10])/sum(b[:10]):.3f} S11 {sum(a[10:])/sum(b[10:]):.3f} 束 {sum(a)/sum(b):.3f} 幅 {m[100]:.3f}〜{m[3899]:.3f}・基線の中央より高い種 {sum(x>st.median(b) for x in a)}/20・同じ番号の種より高い {sum(x>y for x,y in zip(a,b))}/20・中央の比 {st.median(a)/st.median(b):.3f}')
