# (2401) 記録の線と予言の基線：計器の生から数える。使い方: python -I -X utf8 base_read.py <生のフォルダ> [種の頭 種の尻]
# 表の国の数（追記 2）：fiscal_s・relief_s・lux_s は計器が追う 9 か国だけ。直接税の世界の和・不履行・人口は、全ての国の行を持つ nation_s・popyear_s で数える
import sys,collections,statistics
B=sys.argv[1].rstrip('/')+'/'; a0=int(sys.argv[2]) if len(sys.argv)>2 else 1; a1=int(sys.argv[3]) if len(sys.argv)>3 else 10
def rows(t,s,cols):
    with open(B+f'{t}_s{s}.tsv',encoding='utf8') as f:
        ix={k:i for i,k in enumerate(f.readline().rstrip('\n').split('\t'))}
        a=[ix[k] for k in cols]
        for l in f:
            v=l.rstrip('\n').split('\t'); yield [v[i] if i<len(v) else '' for i in a]
def F(x):
    try: return float(x)
    except ValueError: return float('nan')
T=collections.Counter(); PER=collections.defaultdict(list); NAT=collections.defaultdict(set)
print('種\t国月\t払える額<請求(借入前)\t国庫<0\t借りた月\t切り下げの月\t払い率<1\t直接税の和\t直接税÷名目GDPの和\t給付の払い(社会保障)\t給付の払い(年金)\t給付の請求(relief_s)\t足りない分(relief_s)\t不履行(最後の累計の和)\t人口1849\t人口1949\t飢えの死K\t贅沢の払い\t税の請求(lux)\t取った額(lux)\t世界の直接税(nation_s)\t世界の不履行(nation_s)\t払える額が足りない月(nation_s)\t払い率<1の月(nation_s)')
for s in range(a0,a1+1):
    c=collections.Counter(); last={}
    for n,cl,p,tr,bo,de,r,D,W,P,df in rows('fiscal',s,('nation','claimTotalPerMonth','payableBeforeBorrowStock','treasuryAtClaimStock','borrowedPerMonth','devaluedPerMonth','payRateShare','directTaxNetPerMonth','ledgerWelfarePerMonth','ledgerPensionPerMonth','defaultCount')):
        cl,p,tr,bo,de,r,D,W,P,df=map(F,(cl,p,tr,bo,de,r,D,W,P,df))
        c['n']+=1; NAT['fiscal_s'].add(n)
        if cl>0 and p<cl: c['lt']+=1
        if tr<0: c['neg']+=1
        if bo>0: c['bo']+=1
        if de>0: c['de']+=1
        if r<1: c['r']+=1
        if D==D: c['D']+=D
        if W==W: c['W']-=W
        if P==P: c['P']-=P
        if df==df: last[n]=df
    c['df']=sum(last.values())
    for a,b,d,sh in rows('relief',s,('claimPoor','claimUnemployment','claimPension','shortfall')):
        x=F(a)+F(b)+F(d); c['rc']+=x if x==x else 0; c['sh']+=F(sh)
    pop=collections.Counter()
    for y,k,h in rows('popyear',s,('year','populationK','deathsFamineK')):
        pop[y]+=F(k); c['h']+=F(h)
    g=0.0; wd={}
    for q,n,u,x,d,k,sm,pm in rows('nation',s,('quarter','nation','nationUid','nominalGdpPerYear','directTaxNetMeanPerMonth','sovereignDefaultCumulativeCount','shortfallMonths','payRateBelowOneMonths')):
        NAT['nation_s'].add(n); x=F(x); g+=x/4 if x==x else 0
        d,k,sm,pm=map(F,(d,k,sm,pm)); c['wD']+=3*d if d==d else 0; c['wsm']+=sm if sm==sm else 0; c['wpm']+=pm if pm==pm else 0
        if k==k: wd[n,u]=max(wd.get((n,u),0),k)
    c['wdf']=sum(wd.values())
    if c['wdf']: print(f'# 種 {s} の不履行：'+'・'.join(n for (n,u),k in wd.items() if k>0))
    for l,t,k in rows('lux',s,('luxPaid','tax','taxTaken')): c['l']+=F(l); c['lt2']+=F(t); c['lk']+=F(k)
    print('\t'.join([str(s)]+['%d'%c[k] for k in('n','lt','neg','bo','de','r')]+['%.6g'%c['D'],'%.5f'%(c['D']/g)]+['%.6g'%c[k] for k in('W','P','rc','sh')]+['%d'%c['df'],'%.1f'%pop['1849'],'%.1f'%pop['1949'],'%.1f'%c['h']]+['%.6g'%c[k] for k in('l','lt2','lk','wD')]+['%d'%c[k] for k in('wdf','wsm','wpm')]),flush=True)
    for k,v in (('払える額<請求（9 か国）',c['lt']),('国庫<0（9 か国）',c['neg']),('直接税（9 か国）',c['D']),('直接税（世界）',c['wD']),('給付の請求（9 か国）',c['rc']),('人口 1849（世界）',pop['1849']),('人口 1949（世界）',pop['1949']),('飢えの死（世界）',c['h'])): PER[k].append(v)
    T.update(c); T['p49']+=pop['1849']; T['p149']+=pop['1949']
print('和\t'+'\t'.join(f'{k}={v:.8g}' for k,v in sorted(T.items())))
print('表の国の数\t'+'\t'.join(f'{k}={len(v)}' for k,v in NAT.items()))
if a1-a0==9:   # 見分けられる最小の変化（10 種対 10 種・両側 5%・検出力 80%。statkit と同じ式：(t.975＋t.80)×標準偏差×√(2/10)・自由度 18）
    for k,v in PER.items(): m=statistics.mean(v); sd=statistics.stdev(v); print(f'最小の変化\t{k}\t平均 {m:.7g}\t標準偏差 {sd:.4g}\t{(2.10092+0.86205)*sd*0.2**0.5/m:.2%}')
