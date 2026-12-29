# (2401) 止める線と予言の基線：計器の生（種 1〜10）から数える。使い方: python -I -X utf8 base_read.py <生のフォルダ> [種の頭 種の尻]
import sys,collections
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
T=collections.Counter()
print('種\t国月\t払える額<請求(借入前)\t国庫<0\t借りた月\t切り下げの月\t払い率<1\t直接税の和\t直接税÷名目GDPの和\t給付の払い(社会保障)\t給付の払い(年金)\t給付の請求(relief_s)\t足りない分(relief_s)\t不履行(最後の累計の和)\t人口1849\t人口1949\t飢えの死K\t贅沢の払い\t税の請求(lux)\t取った額(lux)')
for s in range(a0,a1+1):
    c=collections.Counter(); last={}
    for n,cl,p,tr,bo,de,r,D,W,P,df in rows('fiscal',s,('nation','claimTotalPerMonth','payableBeforeBorrowStock','treasuryAtClaimStock','borrowedPerMonth','devaluedPerMonth','payRateShare','directTaxNetPerMonth','ledgerWelfarePerMonth','ledgerPensionPerMonth','defaultCount')):
        cl,p,tr,bo,de,r,D,W,P,df=map(F,(cl,p,tr,bo,de,r,D,W,P,df))
        c['n']+=1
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
    g=0.0
    for q,x in rows('nation',s,('quarter','nominalGdpPerYear')):
        x=F(x); g+=x/4 if x==x else 0
    for l,t,k in rows('lux',s,('luxPaid','tax','taxTaken')): c['l']+=F(l); c['lt2']+=F(t); c['lk']+=F(k)
    print('\t'.join([str(s)]+['%d'%c[k] for k in('n','lt','neg','bo','de','r')]+['%.6g'%c['D'],'%.5f'%(c['D']/g)]+['%.6g'%c[k] for k in('W','P','rc','sh')]+['%d'%c['df'],'%.1f'%pop['1849'],'%.1f'%pop['1949'],'%.1f'%c['h']]+['%.6g'%c[k] for k in('l','lt2','lk')]),flush=True)
    T.update(c); T['p49']+=pop['1849']; T['p149']+=pop['1949']
print('和\t'+'\t'.join(f'{k}={v:.8g}' for k,v in sorted(T.items())))
