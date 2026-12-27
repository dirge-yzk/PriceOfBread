# ベンガルの 2 州：年ごとの飢え・人口・階級（イギリスの工場労働者の飢えがどの州で出たか）
import collections
from concurrent.futures import ProcessPoolExecutor
D='D:/PoB_work/'
R={'baseM':(D+'keep_2349/base_ins',range(1,11)),'armM':(D+'m2353M_work/out_m2353M_10/ins',range(1,11)),'baseS':(D+'keep_2349/a11',range(11,21)),'armS':(D+'m2353S_work/out_m2353S_10_s11/ins',range(11,21))}
B=('内陸ベンガル','中核ベンガル')
F=lambda x: float(x) if x not in('','nan','NaN') else 0.
def rd(p,cols):
    with open(p,encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); ix=[h.index(c) for c in cols]
        for l in f:
            c=l.rstrip('\r\n').split('\t'); yield [c[i] for i in ix]
def one(a):
    k,d,s=a; o=collections.Counter(); own=collections.Counter()
    for y,n,r,fa,p in rd(f'{d}/popclose_s{s}.tsv',('year','nation','region','deathsFamineK','populationK')):
        y=int(y)
        if 1816<=y<=1849:
            o['all']+=F(fa)
            if r in B: o['B']+=F(fa); o['Bn',n]+=F(fa); o['s',s]+=F(fa)
            if r in B and y in(1826,1849): own[r,y,n]+=1
    px=collections.Counter()
    for y,r,p,c1,c3,m in rd(f'{d}/pstaple_s{s}.tsv',('year','region','popK','c1CheapestPerBelly','c3CheapestPerBelly','c1BellyNeedSum')):
        y=int(y)
        if r in B and 1816<=y<=1835: b=y<1826; px['p',r,b]+=F(c1); px['n',r,b]+=1
    return k,o,px
if __name__=='__main__':
    T=collections.defaultdict(collections.Counter); K=('baseM','armM','baseS','armS'); X=collections.defaultdict(collections.Counter)
    with ProcessPoolExecutor(5) as ex:
        for k,o,p in ex.map(one,[(k,d,s) for k,(d,S) in R.items() for s in S]): T[k].update(o); X[k].update(p)
    print('1816-49 の飢えの死 千人・種の平均：全世界',*[round(T[k]['all']/10) for k in K],'ベンガル 2 州',*[round(T[k]['B']/10) for k in K],sep='\t')
    for n in sorted({q[1] for k in K for q in T[k] if isinstance(q,tuple) and q[0]=='Bn'}): print('  持ち主',n,*[round(T[k]['Bn',n]/10) for k in K],sep='\t')
    for k in K: print('  種ごと',k,[(q[1],round(v)) for q,v in sorted(((q,v) for q,v in T[k].items() if isinstance(q,tuple) and q[0]=='s'))])
    for r in B:
        for b in(True,False): print('  安い食の単価（単純平均）',r,'1816-25' if b else '1826-35',*[f"{X[k]['p',r,b]/max(1,X[k]['n',r,b]):.4g}" for k in K],sep='\t')
