# (2296) 世界の輸入を量で読む（基線の値段で重みを固定・記録だけ）：python -I -X utf8 import_q.py <基準の生> <腕の生>
# nationgood_s（9 国・年ごと）の crossImportQty×基線の 10 種で均した 1 単位の額（crossImportValue÷crossImportQty・年と財ごと）。nation_s の importsPerClearing は世界価格の額＝値段の動きが混ざる。
import sys,math,statistics as st,collections
from concurrent.futures import ProcessPoolExecutor
Q=(1783,1784,1785,1786,1788,1793,1800,1820,1850,1880,1913,1949)
F=lambda x:float(x) if x not in('','nan','NaN') else 0.
def one(a):
    d,s=a;v=collections.Counter();n=collections.Counter()
    with open(f'{d}/nationgood_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t');iq,ig,ii,iv=[h.index(c) for c in('year','good','crossImportQty','crossImportValue')]
        for l in f:
            c=l.rstrip('\n').split('\t');q=int(c[iq])
            if q in Q: n[q,c[ig]]+=F(c[ii]);v[q,c[ig]]+=F(c[iv])
    return n,v
if __name__=='__main__':
    with ProcessPoolExecutor(4) as ex: R=[list(ex.map(one,[(d,s) for s in range(1,11)])) for d in sys.argv[1:3]]
    al=collections.Counter();av=collections.Counter()
    for r in R:
        for n,v in r:
            for k in n: al[k]+=n[k];av[k]+=v[k]
    bl=collections.Counter();bv=collections.Counter()
    for n,v in R[0]:
        for k in n: bl[k]+=n[k];bv[k]+=v[k]
    P={k:(bv[k]/bl[k] if bl[k]>0 else av[k]/al[k]) for k in al if al[k]>0}   # 基線に輸入が無い財だけ両方の平均の値段
    print('年\t基線の額\t腕の額\t基線の量\t腕の量\t量の差%\t幅%\t差の大きい財（腕−基線・基線の値段）')
    for q in Q:
        G=[g for (x,g) in P if x==q];T=lambda n:sum(n[q,g]*P[q,g] for g in G)
        if not G: continue
        b=[T(n) for n,_ in R[0]];a=[T(n) for n,_ in R[1]];mb,ma=st.mean(b),st.mean(a);w=2.10*math.sqrt((st.variance(a)+st.variance(b))/10)
        V=[st.mean(sum(x for k,x in v.items() if k[0]==q) for _,v in r) for r in R]
        D=sorted((sum(n[q,g] for n,_ in R[1])*P[q,g]/10-sum(n[q,g] for n,_ in R[0])*P[q,g]/10,g) for g in G);D=D[:3]+D[-3:]
        print(q,*(f'{x:.5g}' for x in V),f'{mb:.5g}',f'{ma:.5g}',f'{(ma/mb-1)*100:+.1f}{"*" if abs(ma-mb)>w else ""}',f'{w/mb*100:.1f}',' '.join(f'{g}{x:+.3g}' for x,g in D),sep='\t')
