# (2306) 採った木で S11 は回していない＝腕S11 の既定も m2301 の a11（基S11 と同じ数が出るのが正しい）。
# (2306) 記録の数：国債の不履行・払える率・助走の後の盤・清と残り 8 国
import csv,collections,statistics as st
W='D:/PoB_work/'
_a=__import__('sys').argv[1:]; M=_a[0] if _a else W+'keep_2306/base_ins'; S11=_a[1] if len(_a)>1 else W+'keep_2301/a11'
A=[('基M',W+'keep_2301/base_ins',range(1,11)),('腕M',M,range(1,11)),('基S11',W+'keep_2301/a11',range(11,21)),('腕S11',S11,range(11,21))]   # (2306) M と S11。基S11 は基線 m2301 の a11（M と同じ木）。引数 1＝M の生・2＝S11 の生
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
