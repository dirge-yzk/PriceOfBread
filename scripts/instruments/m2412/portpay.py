# (2412) 港の建設の払い（資本家＋国・世界の年の額）を、実質の産出と並べる。記録だけ。portpay.py <基 M> <基 S11> <線 M> <線 S11>
import csv,sys,collections as C,statistics as st
from concurrent.futures import ProcessPoolExecutor
E=((1783,1815),(1816,1849),(1850,1899),(1900,1949))
def one(a):
    d,s=a; o=C.Counter()
    for r in csv.DictReader(open(f'{d}/port_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
        y=int(r['year'])
        for i,(p,q) in enumerate(E):
            if p<=y<=q:
                for k,c in (('資','capitalPaidMoneyAtQuarterEnd'),('国','statePaidMoneyAtQuarterEnd'),('量','builtCapacity')):
                    o[k,i]+=float(r[c] or 0)
    for r in csv.DictReader(open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
        y=int(r['year'])
        for i,(p,q) in enumerate(E):
            if p<=y<=q: o['産',i]+=float(r['nominalGdpPerYear'] or 0)/4 if 'nominalGdpPerYear' in r else 0
    return o
if __name__=='__main__':
    D=sys.argv[1:5]; J=[(D[i],s) for i in range(4) for s in (range(1,11) if i%2==0 else range(11,21))]
    with ProcessPoolExecutor(4) as x: R=dict(zip(J,x.map(one,J)))
    print('年の帯','量','種 1〜10 基→線','種 11〜20 基→線','倍（2 組）',sep='\t')
    for i,(p,q) in enumerate(E):
        for k,n in (('資','投資家の払い'),('国','国庫の払い'),('量','足した設備'),('産','名目の産出')):
            v=[st.mean(R[D[j],s][k,i] for s in (range(1,11) if j%2==0 else range(11,21))) for j in range(4)]
            print(f'{p}〜{q}',n,f'{v[0]:.4g}→{v[2]:.4g}',f'{v[1]:.4g}→{v[3]:.4g}',f'{v[2]/v[0] if v[0] else float("nan"):.3f}・{v[3]/v[1] if v[1] else float("nan"):.3f}',sep='\t')
