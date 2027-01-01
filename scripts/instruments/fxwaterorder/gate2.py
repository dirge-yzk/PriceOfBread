# gate2.py：水の計画の跳ねの線（1784〜1815 年の合計・合否・終了の番号）。読むだけ。
# 使い方：gate2.py [--record] 組の名=表の置き場:種a-種b[:cpop] ...
#   表の置き場には region_s<種>.tsv と sellr_s<種>.tsv（cpop を付けた組は cpop_s<種>.tsv も）が要る。欠けたら 2。
# 終了：0＝線の内・2＝表が欠けた・3＝止める線に当たった（--record は 3 を返さない）
import sys,os,collections,statistics as st
F=lambda x: float(x) if x not in ('','-','nan') else 0.0
LO,HI=1784,1815
LINES={'ベンガル跳ね':.4,'植民地跳ね':.25,'ベンガル急落':1.7}
def seed(d,s,cp):
    N=collections.Counter();G=collections.defaultdict(dict);T={}
    with open(f'{d}/region_s{s}.tsv',encoding='utf-8-sig',buffering=1<<22) as f:
        h={c:i for i,c in enumerate(f.readline().rstrip('\n').split('\t'))}
        iv,ia=h['factoryOutputRefValuePerMonth'],h['advLaborShortage']
        for l in f:
            v=l.split('\t',ia+1)
            if int(v[1])>HI+1: break
            G[v[4]][int(v[0])]=(F(v[iv]),F(v[ia]),int(v[1]));T[v[4],int(v[0])]=v[5]
    for r,g in G.items():
        for q,(o,sh,y) in g.items():
            if not LO<=y<=HI: continue
            t={T[r,q]}|({'ベンガル'} if 'ベンガル' in r else set())
            for k in t:
                N[k,'n']+=1
                if q>=5 and q-1 in g and q+1 in g and g[q-1][0]>=20 and o>1.6*g[q-1][0] and g[q+1][0]<.75*o:
                    N[k,'跳ね']+=1
                    # 技師の足りない量が、計画額の増えの 2% も増えない跳ね＝水でない元の疑い
                    if sh-g[q-1][1]<.02*(o-g[q-1][0]): N[k,'技師なし']+=1
    with open(f'{d}/sellr_s{s}.tsv',encoding='utf-8-sig',buffering=1<<22) as f:
        f.readline()
        for l in f:
            v=l.split('\t',9)
            y=int(v[0])
            if y>HI: break
            if y<LO or v[4]!='高度労働力': continue
            q=int(v[1]);t=T.get((v[2],q)) or T.get((v[2],q-1))
            for k in {t,'国イギリス' if v[3]=='イギリス' else t}:
                N[k,'技注']+=F(v[5]);N[k,'技作']+=F(v[8])
            N['断面',q]=1
    if cp:
        L=collections.defaultdict(lambda:collections.deque(maxlen=4));key='\t工場労働者\t'.encode()
        with open(f'{d}/cpop_s{s}.tsv','rb',buffering=1<<22) as f:
            h={c:i for i,c in enumerate(f.readline().decode('utf-8-sig').rstrip('\n').split('\t'))}
            iu,im,ip=h['unemploymentRate'],h['inMarketPerQuarter'],h['popK'];end=False
            while not end:
                c=f.readlines(1<<22)
                if not c: break
                for l in c:
                    if key not in l: continue
                    v=l.decode().split('\t');y=int(v[1])
                    if y>HI: end=True;break
                    if 'ベンガル' not in v[3] or F(v[ip])<1 or y<LO: continue
                    e=F(v[im])/F(v[ip]);D=L[v[3]]
                    N['ベンガル','m']+=1;N['ベンガル','失業']+=F(v[iu])>.5
                    if len(D)==4 and sum(D)>0 and e<.4*sum(D)/4: N['ベンガル','急落']+=1
                    D.append(e)
    return N
rec='--record' in sys.argv;bad=[];miss=False
for a in [x for x in sys.argv[1:] if x!='--record']:
    name,rest=a.split('=',1);cp=rest.endswith(':cpop');rest=rest[:-5] if cp else rest
    d,ss=rest.rsplit(':',1);lo,hi=map(int,ss.split('-'));S=range(lo,hi+1)
    need=[f'{d}/{t}_s{s}.tsv' for s in S for t in ('region','sellr')+(('cpop',) if cp else ())]
    lost=[p for p in need if not os.path.exists(p)]
    if lost: print(name,'表が欠けた',len(lost),lost[:3]);miss=True;continue
    P=[seed(d,s,cp) for s in S];N=sum(P,collections.Counter())
    rate=lambda M,k,c='跳ね',n='n':40*M[k,c]/max(1,M[k,n])
    v={'ベンガル跳ね':rate(N,'ベンガル'),'植民地跳ね':rate(N,'Colonial')}
    if cp: v['ベンガル急落']=rate(N,'ベンガル','急落','m')
    print(f'{name} 種{lo}-{hi}',' ｜ '.join(f'{k} {x:.2f}（線 {LINES[k]}）{"★止める" if x>LINES[k] else "内"}' for k,x in v.items()))
    print('  跳ねのうち技師の不足をともなわない物（1 州 10 年）ベンガル %.2f・植民地 %.2f'%(rate(N,'ベンガル','技師なし'),rate(N,'Colonial','技師なし')),'種ごとのベンガル',[round(rate(M,'ベンガル'),2) for M in P])
    print('  技師の 作った量÷注文（断面 %d 枚の和）：イギリスの国の中 %.2f・植民地 %.2f・本国 %.2f'%(len([k for k in N if k[0]=='断面']),*[N[k,'技作']/max(1e-9,N[k,'技注']) for k in ('国イギリス','Colonial','Core')]))
    print('   種ごと イギリス',[round(M['国イギリス','技作']/max(1e-9,M['国イギリス','技注']),2) for M in P],'植民地',[round(M['Colonial','技作']/max(1e-9,M['Colonial','技注']),2) for M in P])
    if cp: print('  ベンガルの工場労働者の失業 .5 超 %.1f%%'%(100*N['ベンガル','失業']/max(1,N['ベンガル','m'])))
    bad+=[f'{name}:{k}' for k,x in v.items() if x>LINES[k]]
print('終わり',{'止める線':bad,'欠け':miss});sys.exit(2 if miss else 3 if bad and not rec else 0)
