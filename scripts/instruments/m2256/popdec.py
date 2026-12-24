import sys, statistics as st, collections, math
from concurrent.futures import ProcessPoolExecutor
C=['birthsK','deathsNormalK','deathsFamineK','killedViolentK','killedOtherK']
def one(a):
    D,s=a; R=collections.defaultdict(float)
    with open(f'{D}/popclose_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); iy=h.index('year'); ix=[h.index(c) for c in C]; ip=h.index('populationK')
        for l in f:
            x=l.split('\t'); y=int(x[iy])
            if y<1870: continue
            t='1870-1909' if y<1910 else '1910-1929' if y<1930 else '1930-1950'
            v=float(x[ip]); R[t,'人年']+=v/4 if v==v else 0
            for c,i in zip(C,ix):
                v=float(x[i]); R[t,c]+=v if v==v else 0
    return R
if __name__=='__main__':
    B,A,S0=sys.argv[1],sys.argv[2],int(sys.argv[3])
    with ProcessPoolExecutor(5) as ex: r=list(ex.map(one,[(D,s) for D in (B,A) for s in range(S0,S0+10)]))
    b,a=r[:10],r[10:]
    for t in ('1870-1909','1910-1929','1930-1950'):
        for c in C:
            x=[k[t,c]/k[t,'人年']*100 for k in b]; y=[k[t,c]/k[t,'人年']*100 for k in a]
            print(t,c,f'{st.mean(x):.4f} -> {st.mean(y):.4f} %/年  se {math.sqrt((st.variance(x)+st.variance(y))/10):.4f}')
