# (2326) 合流（波363）の記録の足し（反証の中への答え・腕の前に決めた読み・門でない・採否に使わない）：python -I -X utf8 line_rec.py <生>:<種の起点> …
# ① 線 af：戦時の行（armsfill_s と equipden_s に同じ四半期と国が在り、必要の和が正）の国ごとの、充足と即応度の平均・行の数（種を通した平均）
# ② 線 nb：建国ごとの親と子の物価と為替（nation_s の priceLevel・fxRate・建国の四半期から 6 つ）。内戦の側（反乱＝名が〈…大衆運動〉など）と分離の側を分ける印は warpolity_s に無いので、国の名をそのまま出す
import sys,csv,collections,statistics as st
from concurrent.futures import ProcessPoolExecutor
F=lambda x: float(x) if x not in('','nan','NaN',None) else float('nan')
N='プロイセン 日本 フランス 清 オーストリア ロシア イギリス オスマン アメリカ'.split()
def rd(p,cols):
    with open(p,encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); ix=[h.index(c) for c in cols]; m=max(ix)+1
        for l in f:
            v=l.rstrip('\r\n').split('\t',m); yield [v[i] for i in ix]
def one(a):
    d,s=a; war={(q,n) for q,n in rd(f'{d}/equipden_s{s}.tsv',('quarter','nation'))}; A=collections.defaultdict(list)
    for q,n,w,e,r in rd(f'{d}/armsfill_s{s}.tsv',('quarter','nation','wantQtyTotal','engineEquipFillShare','readinessShare')):
        if (q,n) in war and F(w)>0: A[n].append((F(e),F(r)))
    S=list(rd(f'{d}/sectreas_s{s}.tsv',('quarter','year','parent','regions'))); want={int(x[0])+k for x in S for k in range(-1,7)}; T={}
    if S:
        for q,n,p,fx in rd(f'{d}/nation_s{s}.tsv',('quarter','nation','priceLevel','fxRate')):
            if int(q) in want: T[int(q),n]=(F(p),F(fx))
    B=[]
    for q,y,par,reg in S:
        q=int(q); new=sorted({n for k,n in T if k==q}-{n for k,n in T if k==q-1})
        for n in new:
            g=lambda who,i,ks: ' '.join(f'{T[k,who][i]:.3f}' if (k,who) in T else '無' for k in ks)
            B.append(f'種 {s} {y} 年 {par}→{n}（{reg}） 親の物価 {g(par,0,(q-1,q))} 親の為替 {g(par,1,(q-1,q))}｜子の物価 {g(n,0,range(q,q+6))}｜子の為替 {g(n,1,range(q,q+6))}')
    return dict(A),B
if __name__=='__main__':
    with ProcessPoolExecutor(5) as ex:
        for g in sys.argv[1:]:
            d,b=g.rsplit(':',1); R=list(ex.map(one,[(d,s) for s in range(int(b),int(b)+10)])); print('##',g); print('国','行','充足の平均','即応度の平均',sep='\t'); al=[]
            for r in R: al+=[x for v in r[0].values() for x in v]
            for n in ['全ての国']+N:
                v=al if n=='全ての国' else [x for r in R for x in r[0].get(n,[])]
                print(n,len(v),*((f'{st.mean(x[i] for x in v):.4f}' for i in (0,1)) if v else ('-','-')),sep='\t')
            print('建国の件数',sum(len(r[1]) for r in R),'種の数',sum(1 for r in R if r[1]),'/10')
            for r in R: print(*r[1],sep='\n') if r[1] else None
