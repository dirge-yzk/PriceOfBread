# (2311) 越境の移民の人数（xmig_s の movedKPerQuarter・記録だけ・門でない）：python -I -X utf8 xmig.py <基線の生>:<起点> <腕の生>:<起点>。種ごとの期間の和（千人）・組どうしの両側 5% の幅（対にしない・2.10）
import sys,math,statistics as st,collections
from concurrent.futures import ProcessPoolExecutor
P=((0,8),(8,68),(68,268),(268,520),(520,668)); L=('1783〜84','1785〜99','1800〜49','1850〜1912','1913〜49')
def one(a):
    d,s=a; o=[0.0]*5; q0=None
    with open(f'{d}/xmig_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t'); iq,im=h.index('quarter'),h.index('movedKPerQuarter')
        for l in f:
            c=l.rstrip('\n').split('\t'); q=int(c[iq])
            for i,(x,y) in enumerate(P):
                if x<=q<y: o[i]+=float(c[im])
    return o
if __name__=='__main__':
    with ProcessPoolExecutor(5) as ex: R=[list(ex.map(one,[(g.rsplit(':',1)[0],s) for s in range(int(g.rsplit(':',1)[1]),int(g.rsplit(':',1)[1])+10)])) for g in sys.argv[1:3]]
    print('期間','基線','腕','腕÷基線','幅%','種ごと 基線','種ごと 腕',sep='\t')
    for i,n in enumerate(L):
        b,a=[[r[i] for r in g] for g in R]; mb,ma=st.mean(b),st.mean(a); w=2.10*math.sqrt((st.variance(a)+st.variance(b))/10)
        print(n,f'{mb:.4g}',f'{ma:.4g}',(f'{ma/mb:.3f}'+('*' if abs(ma-mb)>w else '')) if mb else '-',f'{w/mb*100:.1f}' if mb else '-',' '.join(f'{x:.3g}' for x in b),' '.join(f'{x:.3g}' for x in a),sep='\t')
