"""(2218) c342gf 紙の台本（腕の前・着手前の生だけに掛ける）。使い方：python -I -X utf8 paper_gf.py <生のフォルダ>
種ごとに（世界の金建て・百万）：逃避の累計・逃避が起きた国×四半期の割り・新規の投資の累計・配当の累計・引き揚げの累計・逃避が貯金の 1% を超えた国の数・逃避の累計が一番大きい国。
消した後は逃避の累計が 0 になる＝この線が動かし得る量の上界。"""
import sys,collections
print('種\t逃避の累計\t逃避の起きた割り%\t1880年までの逃避\t新規の投資\t配当\t引き揚げ\t逃避の国の数\t一番の国（割り）')
for s in range(1,11):
    f=open(f'{sys.argv[1]}/invfin_s{s}.tsv',encoding='utf-8-sig'); h={k:i for i,k in enumerate(f.readline().rstrip('\r\n').split('\t'))}
    g=lambda v,k:(lambda x:x if x==x else 0.0)(float(v[h[k]]) if v[h[k]]!='na' else 0.0)
    dom=early=new=div=fl=0.0; n=hit=0; c=collections.Counter(); big=set()
    for l in f:
        v=l.rstrip('\r\n').split('\t'); e=g(v,'fxRate'); d=(g(v,'capDomFlightGotInCall')+g(v,'othDomFlightGotInCall'))*e; n+=1; hit+=d>0; dom+=d; c[v[h['nation']]]+=d
        if int(v[h['year']])<1880: early+=d
        if d>0.01*g(v,'invSavPosPreStock')*e>0: big.add(v[h['nation']])
        new+=g(v,'fciNewFlowStockDelta')*e; div+=(g(v,'capDivPaidInCall')+g(v,'othDivPaidInCall'))*e; fl+=(g(v,'capFlightGotInCall')+g(v,'othFlightGotInCall'))*e
    t,x=c.most_common(1)[0]
    print(s,*(f'{y:.4g}' for y in (dom/1e6,100*hit/n,early/1e6,new/1e6,div/1e6,fl/1e6)),len(big),f'{t}（{100*x/dom if dom else 0:.0f}%）',sep='\t',flush=True)
