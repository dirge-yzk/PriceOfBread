import csv,collections,sys,math
from concurrent.futures import ProcessPoolExecutor
D='D:/PoB_work/'
R={'baseM':(D+'keep_2349/base_ins',range(1,11)),'armM':(D+'m2353M_work/out_m2353M_10/ins',range(1,11)),'baseS':(D+'keep_2349/a11',range(11,21)),'armS':(D+'m2353S_work/out_m2353S_10_s11/ins',range(11,21))}
def one(a):
    k,d,s=a; o=collections.Counter()
    with open(f'{d}/clsflow_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); iy,inn,ic,id_,isz,ip=[h.index(c) for c in('year','nation','className','deathsFamineK','sizeK','phase')]
        for l in f:
            c=l.rstrip('\r\n').split('\t')
            if c[ic]!='工場労働者': continue
            y=int(c[iy])
            if 1816<=y<=1849:
                v=float(c[id_] or 0); o['n',c[inn]]+=v; o['y',y]+=v
                if 1826<=y<=1829: o['n26',c[inn]]+=v
    return k,s,o
if __name__=='__main__':
    J=[(k,d,s) for k,(d,S) in R.items() for s in S]; T=collections.defaultdict(collections.Counter); P={}
    with ProcessPoolExecutor(6) as ex:
        for k,s,o in ex.map(one,J): T[k].update(o); P[k,s]=o
    for t in ('n','n26'):
        ns=sorted({n for k in T for (q,n) in T[k] if q==t},key=lambda n:-(T['armS'][t,n]+T['armM'][t,n]))[:12]
        print('##','1816-49' if t=='n' else '1826-29','工場労働者の飢えの死 千人・10 種の和で 10 で割る：基M→腕M・基S→腕S')
        for n in ns: print(n,*[round(T[k][t,n]/10,1) for k in('baseM','armM','baseS','armS')],sep='\t')
    print('## 年ごと'); 
    for y in range(1816,1850): print(y,*[round(T[k]['y',y]/10,1) for k in('baseM','armM','baseS','armS')],sep='\t')
    print('## 種ごと 1816-49（全国）')
    for a,b in (('baseM','armM'),('baseS','armS')): print([(s,round(sum(v for (q,n),v in P[a,s].items() if q=='n')),round(sum(v for (q,n),v in P[b,s].items() if q=='n'))) for k,s in P if k==a])
