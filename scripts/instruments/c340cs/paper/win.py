# 紙：腕 CS（資本家と使用人を半々）の〈資本家の 1 人あたりの出生÷貴族の同〉を 25 年ごとの窓で（腕の前の反証役の引き直しの写し）。cls.pkl と model3.py の在るフォルダで回す。
import sys,statistics as st
sys.path.insert(0,'.'); sys.argv=['x','0.035','0.005']
from model3 import run
for n in ('フランス','イギリス','プロイセン','オーストリア','日本'):
    T={}
    for sd in range(1,11):
        try: b,fe,D,K=run(sd,n,'base')
        except KeyError: continue
        r=run(sd,n,'CS',fe,524,K)[0]
        for a,z in(('今',b),('CS',r)):
            for w,(x,y) in {'1825-49':(168,268),'1850-74':(268,368),'1875-99':(368,468)}.items():
                T.setdefault((a,w),[]).append(st.mean(z[q][1][3]/z[q][1][0] for q in range(x,y) if z[q][1][0]))
    print(n)
    for k,v in T.items(): print('  ',*k,' '.join('%.3f'%x for x in v),'帯の中 %d/%d'%(sum(.9<=x<=1.1 for x in v),len(v)),flush=True)
