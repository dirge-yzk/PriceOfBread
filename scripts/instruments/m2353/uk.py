import collections
from concurrent.futures import ProcessPoolExecutor
D='D:/PoB_work/'
R={'baseM':(D+'keep_2349/base_ins',range(1,11)),'armM':(D+'m2353M_work/out_m2353M_10/ins',range(1,11)),'baseS':(D+'keep_2349/a11',range(11,21)),'armS':(D+'m2353S_work/out_m2353S_10_s11/ins',range(11,21))}
F=lambda x: float(x) if x not in('','nan','NaN') else 0.
def rd(p,cols):
    with open(p,encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); ix=[h.index(c) for c in cols]
        for l in f:
            c=l.rstrip('\r\n').split('\t'); yield [c[i] for i in ix]
def one(a):
    k,d,s=a; o=collections.Counter()
    for y,n,r,t,fa,p in rd(f'{d}/popclose_s{s}.tsv',('year','nation','region','tier','deathsFamineK','populationK')):
        if n=='イギリス' and 1826<=int(y)<=1835: o['dr',r,t]+=F(fa); o['dt',t]+=F(fa)
    for n,y,c,sz,sv,e,p in rd(f'{d}/class_s{s}.tsv',('nation','year','className','sizeK','savingsStock','earnedPerMonth','paidPerMonth')):
        y=int(y)
        if n=='イギリス' and c in('工場労働者','職人') and 1816<=y<=1839:
            b='1816-25' if y<1826 else '1826-35' if y<1836 else '1836-39'
            for q,v in (('sz',sz),('sv',sv),('e',e),('p',p)): o[q,c,b]+=F(v)
    for y,n,q,c1,r1 in rd(f'{d}/pstaple_s{s}.tsv',('year','nation','popK','c1CheapestPerBelly','breadPrice')):
        y=int(y)
        if n=='イギリス' and 1816<=y<=1835:   # pstaple_s は 1835 年まで
            b='1816-25' if y<1826 else '1826-35' if y<1836 else '1836-39'; o['px',b]+=F(q)*F(c1); o['pq',b]+=F(q)
    return k,o
if __name__=='__main__':
    T=collections.defaultdict(collections.Counter); K=('baseM','armM','baseS','armS')
    with ProcessPoolExecutor(6) as ex:
        for k,o in ex.map(one,[(k,d,s) for k,(d,S) in R.items() for s in S]): T[k].update(o)
    print('イギリス 1826-35 の飢えの死（全ての層・千人・種の平均）格ごと'); 
    for t in sorted({q[1] for k in K for q in T[k] if q[0]=='dt'}): print(t,*[round(T[k]['dt',t]/10,1) for k in K],sep='\t')
    for q in sorted({q for k in K for q in T[k] if q[0]=='dr'},key=lambda q:-(T['armM'][q]+T['armS'][q]))[:14]: print(q[1],q[2],*[round(T[k][q]/10,1) for k in K],sep='\t')
    for c in('工場労働者','職人'):
        for b in('1816-25','1826-35','1836-39'):
            print(c,b,'稼ぎ/人月',*[f"{T[k]['e',c,b]/T[k]['sz',c,b]:.4g}" for k in K],'払い/人月',*[f"{T[k]['p',c,b]/T[k]['sz',c,b]:.4g}" for k in K],'貯蓄/人',*[f"{T[k]['sv',c,b]/T[k]['sz',c,b]:.4g}" for k in K],sep='\t')
    for b in('1816-25','1826-35'): print('安い食の単価（人口で重み）',b,*[f"{T[k]['px',b]/T[k]['pq',b]:.4g}" for k in K],sep='\t')
