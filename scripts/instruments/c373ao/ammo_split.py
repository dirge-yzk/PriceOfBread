# (2377) 弾薬が届かない訳の分け（値段の買い控えか市場の配り率か）と、基本の 4 財の払い÷割り当ての旧→新：python -I -X utf8 ammo_split.py <(2377) より前の生> <種の始> <種の終>
#  紙：生の値段・買い控え（PriceGateShare）・配り率（RationShare）を固定して、旧の式（old）と新しい式（new）を当てる。値段と配り率の戻りは入らない。採否に使わない。
#  reach＝新しい形の届き÷必要・reachNoGate＝弾薬の買い控えだけを外す・reachAll＝配り率を 1 にする・oldpay と newpay＝払い÷割り当て・oldovamt と newovamt＝割り当てを超えた額÷割り当て
import sys,collections
REF={'rifle':1.9834,'ammo':1.486,'artillery':4.077345,'horse':0.894};W={'rifle':.02,'artillery':.02,'ammo':1,'horse':1};G=list(REF)
PER=[(1783,1816),(1816,1850),(1850,1900),(1900,1951)]
D,a,b=sys.argv[1],int(sys.argv[2]),int(sys.argv[3])
R=collections.defaultdict(lambda:collections.defaultdict(float))
f=float
for s in range(a,b+1):
    pl={}
    with open(f'{D}/nation_s{s}.tsv',encoding='utf-8') as fh:
        ix={n:i for i,n in enumerate(fh.readline().rstrip('\n').split('\t'))}
        for l in fh:
            c=l.rstrip('\n').split('\t');pl[('q'+c[ix['quarter']],c[ix['nation']])]=f(c[ix['priceLevel']] or 'nan')
    with open(f'{D}/armsfill_s{s}.tsv',encoding='utf-8') as fh:
        ix={n:i for i,n in enumerate(fh.readline().rstrip('\n').split('\t'))}
        for l in fh:
            c=l.rstrip('\n').split('\t');v=lambda n:f(c[ix[n]]);y=v('year')
            p=next((i for i,(lo,hi) in enumerate(PER) if lo<=y<hi),None)
            L=pl.get((c[ix['quarter']],c[ix['nation']]),0)
            if p is None or not L>0: continue
            pe={g:v(g+'ArmoryTargetQty')*W[g] for g in G}
            if not all(pe[g]>0 for g in G): continue
            w={g:v(g+'WantQty') for g in G};ga={g:v(g+'PriceGateShare') for g in G};pr={g:v(g+'CapitalPriceOverRefLevelRatio')*REF[g] for g in G};ra={g:v(g+'RationShare') for g in G}
            m=w['rifle']/pe['rifle'];C=v('budgetCeilingQty')/L;M=v('budgetQty')/L
            n=sum(pe[g]*pr[g] for g in G);x=sum((m-1)*pe[g]*pr[g] for g in G if W[g]<1)
            nd=sum(pe[g]*pr[g]*ga[g] for g in G);xd=sum((m-1)*pe[g]*pr[g]*ga[g] for g in G if W[g]<1)
            def pay(N,X):
                f1=min(1,C/N) if N>1e-12 else 0;f2=min(1,max(0,C-N)/X) if X>1e-12 else 0
                o={g:ga[g]*pe[g]*(f1+((m-1)*f2 if W[g]<1 else 0)) for g in G}
                return sum(o[g]*pr[g] for g in G),sum(o[g]*pr[g]*ra[g] for g in G)
            k=(p,m>1+1e-9);A=R[k];A['n']+=1;A['M']+=M
            for t,(N,X) in (('old',(n,x)),('new',(nd,xd))):
                o,q=pay(N,X)
                if o>M*(1+1e-3): A[t+'ov']+=1;A[t+'ovamt']+=o-M
                A[t+'pay']+=q
                A[t+'ord']+=o
            A['MltC']+= M<C*(1-1e-3)
            A['r<1']+= (M<C*(1-1e-3)) and M<(n+x)*(1-.05)
            # 弾薬の分解
            A['ammogate']+=ga['ammo'];A['ammora']+=ra['ammo'];A['g<.01']+=ga['ammo']<.01;A['ra<.05']+=ra['ammo']<.05
            A['reach']+=min(1,ga['ammo']*min(1,C/nd if nd>0 else 0)*ra['ammo']);A['reachNoGate']+=min(1,ra['ammo']*min(1,C/n));A['reachAll']+=min(1,ga['ammo']*min(1,C/nd if nd>0 else 0))
print(D)
for k in sorted(R):
    A=R[k];N=A['n'];print(PER[k[0]],'war' if k[1] else 'peace',int(N),{t:round(A[t]/N,4) for t in ('MltC','r<1','oldov','newov','ammogate','ammora','g<.01','ra<.05','reach','reachNoGate','reachAll')},{t:round(A[t]/A['M'],4) for t in ('oldovamt','newovamt','oldord','neword','oldpay','newpay')})
