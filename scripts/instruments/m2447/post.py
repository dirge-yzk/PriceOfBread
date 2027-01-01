# (2447) m2441 と m2444 の写し：採った後の既定の基線は、種 1〜10 が keep_2447/base_ins、種 11〜20 が keep_2444/a11 のまま（(2447) は S11 を回していない＝2 つの組は別の木の世界）。
# (2328) 基M＝keep_2447/base_ins・基S11＝keep_2444/a11（今の基線）。腕の 2 つの引数は必須で、基線と同じ道（samefile）・存在しない道なら終了 2。
# (2306) 記録の数：国債の不履行・払える率・助走の後の盤・清と残り 8 国
import csv,collections,statistics as st
W='D:/PoB_work/'
def _need(a,base):   # (2334) 腕の 2 つの引数（M の生・S11 の生）は必須。無い・存在しない・基線と同じ道・2 つが同じ道なら終了 2。同じ道かは os.path.samefile（絶対の道・大文字小文字・区切りの違いも同じと見る）。絶対の道（/ 区切り）で返す
    import sys,os
    W='D:/PoB_work/'
    def use(m):
        print(m+'\n使い方：<腕の M の生> <腕の S11 の生>（基線 '+' ・ '.join(base)+' と違う道を 2 つとも）',file=sys.stderr); sys.exit(2)
    if len(a)<2: use('腕の引数が 2 つ無い')
    n=[]
    for x in a[:2]:
        p=x.replace('\\','/')
        if not (len(p)>1 and p[1]==':') and not p.startswith('/'): p=W+p
        if not os.path.isdir(p): use('腕の道が無い：'+x)
        n.append(os.path.abspath(p).replace('\\','/'))
    def same(u,v):
        try: return os.path.samefile(u,v)
        except OSError: return os.path.normcase(os.path.abspath(u))==os.path.normcase(os.path.abspath(v))
    if same(n[0],n[1]): use('腕の M と S11 が同じ道')
    for x,b in zip(n,base):
        if same(x,W+b): use('基線と同じ道：'+x)
    return n
M,S11=_need(__import__('sys').argv[1:],('keep_2447/base_ins','keep_2444/a11'))
A=[('基M',W+'keep_2447/base_ins',range(1,11)),('腕M',M,range(1,11)),('基S11',W+'keep_2444/a11',range(11,21)),('腕S11',S11,range(11,21))]   # 引数 1＝M の生・2＝S11 の生
N8='イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ'.split()
F=lambda x: float(x) if x not in('','nan','NaN') else float('nan')
for nm,d,S in A:
    g=collections.defaultdict(list); pay={}; dfl=[]
    for s in S:
        with open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\n').split('\t'); iq,iy,inn,ig=[h.index(c) for c in('quarter','year','nation','realGdpPerYear')]
            dc=[i for i,c in enumerate(h) if 'default' in c.lower()]
            last={}; acc=collections.Counter()
            for l in f:
                c=l.rstrip('\n').split('\t'); y=int(c[iy]); q=int(c[iq])
                if q%4==2 and y in(1800,1820,1850,1880,1913,1949):
                    k='清' if c[inn]=='清' else '8国' if c[inn] in N8 else None
                    if k: acc[k,y]+=F(c[ig])
                    acc['世界',y]+=F(c[ig])
                for i in dc:
                    v=F(c[i])
                    if v>last.get((c[inn],i),0): dfl.append((s,c[inn],y,h[i]))
                    last[c[inn],i]=v
        for k,v in acc.items(): g[k].append(v)
        n=a=0
        with open(f'{d}/fiscal_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\n').split('\t'); iy,ip=h.index('year'),h.index('payRateShare')
            for l in f:
                c=l.rstrip('\n').split('\t')
                if int(c[iy])<=1850: continue
                n+=1; a+=not F(c[ip])>=1
        pay[s]=(a,n)
    print('##',nm,'払える率',sum(a for a,n in pay.values()),sum(n for a,n in pay.values()),f'{sum(a for a,n in pay.values())/sum(n for a,n in pay.values()):.2%}',[a for a,n in pay.values()])
    print('  不履行',dc and [h for h in dc],len(set(x[0] for x in dfl)),dfl[:12])
    for k in sorted(g): print('  ',k,f'{st.mean(g[k]):.4g}',f'{st.pstdev(g[k]):.2g}')
    # (2334) 州の空洞：人口（merch_s の popK）が頂点の 1/10 未満で終わった州の、州の名・頂点の年・終わりの人口（root1227_japanland.md 次にする事 4）
    hol=[]
    for s in S:
        T=collections.defaultdict(list)
        with open(f'{d}/merch_s{s}.tsv',encoding='utf-8') as f:
            h=f.readline().rstrip('\n').split('\t'); ix=[h.index(c) for c in ('quarter','year','nation','region','popK')]
            for l in f:
                v=l.rstrip('\n').split('\t'); q,y=int(v[ix[0]]),int(v[ix[1]])
                if q>=0 and y<=1950: T[v[ix[3]]].append((y,v[ix[2]],F(v[ix[4]])))
        for r,L in T.items():
            pk=max(L,key=lambda x:x[2] if x[2]==x[2] else -1)
            if pk[2]>=1 and L[-1][2]<.1*pk[2]: hol.append((s,r,L[-1][1],pk[0],L[-1][2]))
    print('  州の空洞（終わりの人口が頂点の 1/10 未満・例外の州を含む・止める線の数ではない）',len(hol),'件')   # (2338) 例外の州を含む数え方＝止める線の数と読まない
    for s,r,n,y,p in hol: print('   ','種',s,r,n,'頂点の年',y,'終わりの人口K',f'{p:.1f}',sep='\t')
