# (2296) 商人の居ない州と開幕の輸入（ep の事前登録 [10]・[12]・記録だけ）：python -I -X utf8 empty_read.py <基準の生> <腕の生>
# 商人の居ない州＝merch_s の merchantEmpty=1。空の商人の稼ぎ＝emptyMerchantEarnedPerMonth の和（国の通貨のまま足す＝桁を見るだけ）と最大。食＝region_s の foodFillShare の人口の重みの平均（その州だけ）。
# 輸入＝nation_s の importsPerClearing の世界の和。種ごとの値の平均・差の幅は 10 対 10 の両側 5%（対にしない・2.10）
import sys,math,statistics as st,collections
from concurrent.futures import ProcessPoolExecutor
Q=(0,1,2,3,4,8,12,20,40,120,240,400,600)
F=lambda x:float(x) if x not in('','nan','NaN') else 0.
def one(a):
    d,s=a;o=collections.defaultdict(float);E=set()
    with open(f'{d}/merch_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t');iq,ir,ie,iv,idb=[h.index(c) for c in('quarter','region','merchantEmpty','emptyMerchantEarnedPerMonth','merchantDebt')]
        for l in f:
            q=int(l.split('\t',1)[0])
            if q>Q[-1]: break
            if q not in Q: continue
            c=l.rstrip('\n').split('\t')
            if F(c[ie])>0: E.add((q,c[ir]));o['州の数',q]+=1;o['空の商人の稼ぎの和',q]+=F(c[iv]);o['空の商人の借りの和',q]+=F(c[idb]);o['空の商人の稼ぎの最大',q]=max(o['空の商人の稼ぎの最大',q],abs(F(c[iv])))
    p=collections.Counter();w=collections.Counter()
    with open(f'{d}/region_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t');iq,ir,ip,ifo=[h.index(c) for c in('quarter','region','populationK','foodFillShare')]
        for l in f:
            q=int(l.split('\t',1)[0])
            if q>Q[-1]: break
            if q not in Q: continue
            c=l.rstrip('\n').split('\t')
            if (q,c[ir]) in E: p[q]+=F(c[ip]);w[q]+=F(c[ip])*F(c[ifo])
    for q in p:
        if p[q]>0:o['その州の食の充足',q]=w[q]/p[q];o['その州の人口（千人）',q]=p[q]
    with open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t');iq,ii=h.index('quarter'),h.index('importsPerClearing')
        for l in f:
            c=l.rstrip('\n').split('\t');q=int(c[iq])
            if q>Q[-1]: break
            if q in Q: o['世界の輸入',q]+=F(c[ii])
    return dict(o)
if __name__=='__main__':
    with ProcessPoolExecutor(6) as ex: R=[list(ex.map(one,[(d,s) for s in range(1,11)])) for d in sys.argv[1:3]]
    print('量\t四半期\t基線\t腕\t差%\t幅%\t腕の種ごと')
    for k in('州の数','空の商人の稼ぎの和','空の商人の稼ぎの最大','空の商人の借りの和','その州の食の充足','その州の人口（千人）','世界の輸入'):
        for q in Q:
            b,a=[[o.get((k,q),0.) for o in r] for r in R];mb,ma=st.mean(b),st.mean(a);w=2.10*math.sqrt((st.variance(a)+st.variance(b))/10)
            print(k,q,f'{mb:.5g}',f'{ma:.5g}',(f'{(ma/mb-1)*100:+.1f}{"*" if abs(ma-mb)>w else ""}\t{w/mb*100:.1f}' if mb else '-\t-'),' '.join(f'{x:.4g}' for x in a),sep='\t')
