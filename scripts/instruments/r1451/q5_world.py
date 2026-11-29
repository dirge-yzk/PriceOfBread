# (1451) 問い 4・5：Y 年の RailTrack（trrail_s の州の和）を国ごとに取り、2 本の腕（新=旗 1・旧=旗 0）を〈Y 年に発見済みか〉の組で分ける。
# python q5_world.py <新のフォルダ> <旧のフォルダ> [年=1913]
import sys, csv, os
csv.field_size_limit(10**9)
A,B=sys.argv[1],sys.argv[2]; Y=int(sys.argv[3]) if len(sys.argv)>3 else 1913
def f(x):
    try: return float(x)
    except: return 0.0
def load(d,s):
    known={}
    with open(os.path.join(d,'disc_s%d.tsv'%s),encoding='utf-8') as fh:
        r=csv.reader(fh,delimiter='\t'); next(r)
        for row in r:
            if row[0]=='E' and row[4]=='機関車': known[row[3]]=int(row[2])
    tr={}; nd={}
    with open(os.path.join(d,'trrail_s%d.tsv'%s),encoding='utf-8') as fh:
        r=csv.reader(fh,delimiter='\t'); h=next(r); ix={k:i for i,k in enumerate(h)}
        for row in r:
            if int(row[0])!=Y: continue
            tr[row[1]]=tr.get(row[1],0)+f(row[ix['railTrackEnd']]); nd[row[1]]=nd.get(row[1],0)+f(row[ix['needEnd']])
    return known,tr,nd
G={}
tot=[0,0]
print('種\t新の和\t旧の和\t新÷旧\t両方で発見の国 新/旧\t旧だけ発見の国の旧の線路\t新だけ発見の国の新の線路\t片方にしか居ない国 新/旧')
for s in range(1,11):
    ka,ta,na=load(A,s); kb,tb,nb=load(B,s)
    g={'both':[0,0,0,0,0],'oldonly':[0,0,0,0,0],'newonly':[0,0,0,0,0],'none':[0,0,0,0,0],'absent':[0,0,0,0,0]}
    for n in set(ta)|set(tb):
        da=n in ka and ka[n]<=Y; db=n in kb and kb[n]<=Y
        k='absent' if (n not in ta or n not in tb) else 'both' if da and db else 'oldonly' if db else 'newonly' if da else 'none'
        e=g[k]; e[0]+=ta.get(n,0); e[1]+=tb.get(n,0); e[2]+=na.get(n,0); e[3]+=nb.get(n,0); e[4]+=1
    sa=sum(ta.values()); sb=sum(tb.values()); tot[0]+=sa; tot[1]+=sb
    print('%d\t%.0f\t%.0f\t%.3f\t%.0f/%.0f\t%.0f\t%.0f\t%.0f/%.0f'%(s,sa,sb,sa/sb if sb else float('nan'),g['both'][0],g['both'][1],g['oldonly'][1],g['newonly'][0],g['absent'][0],g['absent'][1]))
    for k in g:
        e=G.setdefault(k,[0,0,0,0,0])
        for i in range(5): e[i]+=g[k][i]
print('10 種の和：新 %.0f 旧 %.0f 新÷旧 %.3f'%(tot[0],tot[1],tot[0]/tot[1]))
print('組\t国×種\t新の線路\t旧の線路\t新の need\t旧の need\t新 φ\t旧 φ')
for k,e in G.items():
    print('%s\t%d\t%.0f\t%.0f\t%.0f\t%.0f\t%.3f\t%.3f'%(k,e[4],e[0],e[1],e[2],e[3],e[0]/e[2] if e[2] else float('nan'),e[1]/e[3] if e[3] else float('nan')))
