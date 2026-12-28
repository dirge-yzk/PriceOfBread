import collections as C, random, sys
from concurrent.futures import ProcessPoolExecutor
K='D:/PoB_work/'; A={'m2361':(K+'keep_2361/base_ins',K+'keep_2361/a11'),'m2366':(K+'keep_2366/base_ins',K+'keep_2366/a11'),'m2371':(K+'keep_2371/base_ins',K+'keep_2371/a11')}
P=((1784,1799),(1800,1815),(1816,1849),(1850,1899)); W=('中核ベンガル','内陸ベンガル')
def one(a):
    k,d,s=a; o=C.Counter()
    with open(f'{d}/popclose_s{s}.tsv',encoding='utf-8-sig') as h:
        H=h.readline().rstrip('\r\n').split('\t'); iy,ir,ip,idd=(H.index(c) for c in ('year','region','populationK','deathsFamineK'))
        for l in h:
            c=l.rstrip('\r\n').split('\t'); y=int(c[iy]); p=next((p for p in P if p[0]<=y<=p[1]),None)
            if not p: continue
            v=float(c[idd] or 0); v=v if v==v else 0
            g=c[ir] if c[ir] in W else '外'; o[g,p]+=v; o['世界',p]+=v
    return k,s,o
if __name__=='__main__':
    J=[(k,(m if s<11 else a),s) for k,(m,a) in A.items() for s in range(1,21)]
    with ProcessPoolExecutor(4) as ex: R={(k,s):o for k,s,o in ex.map(one,J)}
    for g in W+('外','世界'):
        for p in P:
            print(g,p,'　'.join(f"{k} {sum(R[k,s][g,p] for s in range(1,11))/10:.0f}／{sum(R[k,s][g,p] for s in range(11,21))/10:.0f}" for k in A))
    for k in A: print(k,'中核 1816-49 種ごと',sorted(round(R[k,s]['中核ベンガル',(1816,1849)]) for s in range(1,21)))
