# (2301) 記録だけ：尽きない 3 財の産出と値段・原油の売り買い（nationgood_s）／統一の候補の国が初めてナショナリズム 0.25 を超えた四半期（formation2_s の natAll）と四半期 68 より前の unifwar_s の行数。
# python -I -X utf8 extra_depopm.py <基準の生>:<起点> <腕の生>:<起点> …
import sys,collections,statistics as st
from concurrent.futures import ProcessPoolExecutor
G=('石灰石','珪砂','粘土','原油','石炭','鉄鉱石','硫黄'); Y=(1850,1890,1913,1950)   # nationgood_s は 10 年ごとと 1913 年だけ
def tab(p,w):
    with open(p,encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t'); ix=[h.index(c) for c in w]
        for l in f:
            c=l.rstrip('\n').split('\t')
            if len(c)>=len(h): yield [c[i] for i in ix]
F=lambda x: float(x) if x not in ('','nan','NaN') else 0.
def one(a):
    d,s=a; A=collections.defaultdict(float); first={}; n=0
    for y,na,g,pr,de,im,px in tab(f'{d}/nationgood_s{s}.tsv',('year','nation','good','producedQty','demandQty','crossImportQty','priceMeanGold')):
        if g in G and int(y) in Y:
            k=('清' if na=='清' else '残',g,int(y)); A[k+('作',)]+=F(pr); A[k+('要',)]+=F(de); A[k+('買',)]+=F(im); A[k+('値和',)]+=F(px)*F(pr)
    for y,q,na,v in tab(f'{d}/formation2_s{s}.tsv',('year','q','nation','natAll')):
        if F(v)>=.25 and na not in first: first[na]=int(q)
    for (q,) in tab(f'{d}/unifwar_s{s}.tsv',('q',)): n+=int(q)<68
    return dict(A),first,n
if __name__=='__main__':
    R=[]
    with ProcessPoolExecutor(5) as ex:
        for g in sys.argv[1:]:
            d,b=g.rsplit(':',1); R.append((g,list(ex.map(one,[(d,s) for s in range(int(b),int(b)+10)]))))
    print('財','所','年','量',*(g for g,_ in R),'2 つ目÷1 つ目（中央÷中央）',sep='\t')
    for g in G:
        for w in ('清','残'):
            for y in Y:
                for k in ('作','要','買','値'):
                    v=[]
                    for _,L in R:
                        x=[(r[0].get((w,g,y,'値和'),0)/r[0][w,g,y,'作'] if r[0].get((w,g,y,'作')) else float('nan')) if k=='値' else r[0].get((w,g,y,k),0) for r in L]
                        x=[i for i in x if i==i]; v.append(st.median(x) if x else float('nan'))
                    print(g,w,y,{'作':'産出','要':'需要','買':'他国からの買い','値':'値段（産出で重み）'}[k],*(f'{i:.4g}' for i in v),f'{v[1]/v[0]:.3f}' if len(v)>1 and v[0] else '-',sep='\t')
    for g,L in R:
        print('##',g,'四半期 68 より前の unifwar の行',[r[2] for r in L]); N=sorted({n for r in L for n in r[1]})
        for n in N:
            x=[r[1].get(n) for r in L]; print('  0.25 を初めて超えた四半期',n,x,sep='\t')
