# 種ごとに 1 つの数を出す（設計 root1225_welfareneed.md §5 の物差し）。one() は 20 種の走りで使った preview_1223/arms36/ext.py と 1 字も違わない＝変えたのは道を引数にした所だけ。
# python -I -X utf8 ext.py <出力.json> <生のフォルダ> <初めの種> <終わりの種> [もう 1 組：フォルダ 初め 終わり]。要る表＝nation・pop・dcont・admrule・f2・fiscal。
import csv,collections,json,math,os
from multiprocessing import Pool
N=['イギリス','フランス','プロイセン','オーストリア','ロシア','日本','アメリカ','清','オスマン']; NS=set(N)
P=[(1784,1815),(1816,1849),(1850,1899),(1900,1929),(1930,1949)]
per=lambda y:next((p[0] for p in P if p[0]<=y<=p[1]),None)
def f(x):
    try: v=float(x); return v if v==v else 0.0
    except: return 0.0
def rd(d,n,s):
    with open(f'{d}/{n}_s{s}.tsv',encoding='utf8') as h:
        r=csv.reader(h,delimiter='\t'); I={k:i for i,k in enumerate(next(r))}
        for x in r: yield I,x
def one(a):
    lab,d,s=a; m=collections.defaultdict(float); hasf2=lab!='2271'
    K=lambda *k:'|'.join(map(str,k))
    for I,x in rd(d,'pop',s):
        if x[I['scope']]!='N': continue
        y=int(x[I['year']]); v=f(x[I['deathsFamineK']])
        if 1850<=y<=1929: m['ウ 飢えの死']+=v; m['ウ 飢えの死 9国']+=v*(x[I['nation']] in NS)
        if per(y): m[K('ウ 飢えの死',per(y))]+=v
    G={};SS={};PL={};fw=collections.defaultdict(lambda:[0,0,0,0])
    for I,x in rd(d,'nation',s):
        n=x[I['nation']];q=int(x[I['quarter']]);y=int(x[I['year']]);k=(n,q)
        G[k]=f(x[I['nominalGdpPerYear']])/12; SS[k]=f(x[I['socialSecurityEndShare']]); PL[k]=f(x[I['priceLevel']])
        if y in(1800,1830,1913):
            w=f(x[I['populationK']]); v=f(x[I['foodMetShare']])
            if w>0: o=fw[y];o[0]+=w*v;o[1]+=w;o[2]+=v;o[3]+=1
        if q%4==3:
            g=f(x[I['realGdpPerYear']])
            if y in(1829,1849,1913,1929):
                m[K('世界の実質GDP',y)]+=g
                if n in NS: m[K('9国の実質GDP',y)]+=g
                if n=='清': m[K('清の実質GDP',y)]=g
            if y in(1800,1829) and n in NS:
                m[K('兵 9国',y)]+=f(x[I['soldierK']])
                if n=='清': m[K('兵 清',y)]=f(x[I['soldierK']])
        if n in NS and per(y):
            m[K('段',n,per(y))]+=SS[k]>1e-6; m[K('段n',n,per(y))]+=1
    for y,o in fw.items(): m[K('食の届き 人口',y)]=o[0]/o[1]; m[K('食の届き 国',y)]=o[2]/o[3]
    D=collections.defaultdict(lambda:[0,0])
    for I,x in (rd(d,'dcont',s) if os.path.exists(f'{d}/dcont_s{s}.tsv') else ()):
        y=int(x[I['year']]);p=per(y)
        if not p: continue
        w=f(x[I['massPopK']]);v=f(x[I['discontentMeanShare']])
        for g in(['全']+(['9国'] if x[I['nation']] in NS else [])):
            for t in([p]+(['50-29'] if 1850<=y<=1929 else [])+['全期']): D[g,t][0]+=w*v; D[g,t][1]+=w
    for (g,t),o in D.items(): m[K('不満度',g,t)]=o[0]/o[1]
    AD={};PR={}
    if hasf2:
        for I,x in rd(d,'admrule',s): AD[x[I['nation']],int(x[I['quarter']])]=f(x[I['stateReachShare']])
        H=collections.defaultdict(lambda:[0,0,0,0])
        for I,x in rd(d,'f2',s):
            n=x[I['nation']]
            if n not in NS: continue
            un,ua,M,cs,pop,ob=[f(x[I[c]]) for c in('unmetFoodQty','unmetAboveMinQty','marketNeedQty','cMinStockSum','allPopK','overBudgetPopK')]
            y=int(x[I['year']]);p=per(y);k=(n,int(x[I['q']]))
            if M>0 and pop>0: PR[k]=((un-ua)*cs/M/3,ob/pop)
            if not p: continue
            for t in([p]+(['50-29'] if 1850<=y<=1929 else [])):
                m[K('不足',t)]+=un-ua; m[K('必要',t)]+=1.1*pop; m[K('不足',n,t)]+=un-ua; m[K('必要',n,t)]+=1.1*pop
            if M>0 and cs>0 and PL.get(k,0)>0:
                r=cs/M/PL[k]
                for t in(p,'84-15' if y<1816 else '16-49'): o=H[t];o[0]+=math.log(r);o[1]+=1;o[2]+=cs/PL[k];o[3]+=M
        for t,o in H.items(): m[K('主食÷物価 国',t)]=math.exp(o[0]/o[1]); m[K('主食÷物価 量',t)]=o[2]/o[3]
    F=collections.defaultdict(list);m0=None;alt=collections.Counter()
    for I,x in rd(d,'fiscal',s):
        if m0 is None: m0=int(x[I['monthIndex']])
        n=x[I['nation']]
        if n in NS: F[n].append((int(x[I['monthIndex']])-m0,int(x[I['year']]),*[f(x[I[c]]) for c in('treasuryAtClaimStock','revenueBasePerMonth','claimWelfarePerMonth','claimTotalPerMonth','payableBeforeBorrowStock','treasuryDeltaPerMonth','ledgerBorrowPerMonth','ledgerDevaluePerMonth','payRateShare','borrowShortfallPerMonth','claimStateLossPerMonth','ledgerStateFactoryPerMonth','claimPensionPerMonth')]))
    for n,rs in F.items():
        T={v:rs[0][2] for v in('今','新')}; run=collections.Counter();hit=collections.Counter();c1=c2=None
        for i,y,T0,rev,w0,cl,pay,dT,bo,de,pr,bs,cls,net,pen in rs:
            p=per(y);k=(n,i//3);w=1850<=y<=1929;lv=SS.get(k,0);re=AD.get(k,1);q=PR.get(k,(0,0));gdp=G.get(k,0)
            lrev=pay-max(0,T0);flow=dT-bo-de;adj=q[1]*w0 if lv>1e-6 else 0
            for v,dd in((('今',0),('新',(q[0]+adj)*re-w0)) if hasf2 else (('今',0),)):
                bb=max(0,cl+dd-max(0,T[v])-lrev);T[v]+=flow-dd+bb
                low=T[v]<rev; run[v]=run[v]+1 if low else 0; hit[v]=max(hit[v],run[v])
                if p: m[K('足りない月',v,n,p)]+=bb>1e-9; m[K('借り',v,n,p)]+=100*bb/rev if rev>0 else 0
                if w: m[K('足りない月',v)]+=bb>1e-9
            low=T0<rev; run['実']=run['実']+1 if low else 0; hit['実']=max(hit['実'],run['実'])
            if p: m[K('月',n,p)]+=1; m[K('借り','実',n,p)]+=100*bo/rev if rev>0 else 0
            if w:
                m['足りない月|実']+=bs>1e-9; m[K('支払い率<1',n)]+=(pr<1-1e-9 and pr>0) or pr==0
            if gdp>0 and n!='清':
                real=min(cls,max(0,-net))/gdp*100
                for t in([p] if p else [])+(['50-29'] if w else [])+(['50-49'] if 1850<=y<=1949 else []): m[K('国営の損',t)]+=real; m[K('国営n',t)]+=1
            # イ：払った現金（請求×支払い率・社会保障と年金・薬代は入らない）÷GDP（同じ四半期の名目の月額）
            if p and gdp>0: m[K('現金',n,p)]+=100*(w0+pen)*min(1,pr)/gdp; m[K('現金n',n,p)]+=1
            # ク：前の月に半分以下〔倍以上〕、今月に倍以上〔半分以下〕
            if w0>0 or (c1 or 0)>0:
                m['ク 給付の月']+=w0>0
                if c1 is not None and c2 is not None:
                    u=lambda a,b:b>0 and b>=2*a; dn=lambda a,b:a>0 and b<=a/2
                    m['ク 上下 0も']+=(dn(c2,c1) and u(c1,w0)) or (u(c2,c1) and dn(c1,w0))
                    m['ク 上下']+=min(c2,c1,w0)>0 and ((dn(c2,c1) and u(c1,w0)) or (u(c2,c1) and dn(c1,w0)))
            c2,c1=c1,w0
        for v in hit: m[K('12か月空',v)]+=hit[v]>=12
    return lab,s,dict(m)
if __name__=='__main__':
    import sys
    a=sys.argv[2:]; J=[('m',d,s) for d,lo,hi in zip(a[::3],a[1::3],a[2::3]) for s in range(int(lo),int(hi)+1)]; O={}
    with Pool(4) as p:
        for _,s,m in p.imap_unordered(one,J): O[str(s)]=m; print(s,len(m),flush=True)
    assert len(O)==len(J)
    json.dump(O,open(sys.argv[1],'w',encoding='utf8',newline='\n'),ensure_ascii=False)
