import csv,sys,collections
csv.field_size_limit(1<<30)
d,s0=sys.argv[1],int(sys.argv[2])
cnt=collections.Counter();tier=collections.Counter();ex=[]
for s in range(s0,s0+10):
    ser={}
    with open(f'{d}/region_s{s}.tsv',encoding='utf-8',newline='') as f:
        r=csv.reader(f,delimiter='\t');h=next(r);ix={k:i for i,k in enumerate(h)}
        for row in r:
            ser.setdefault(row[ix['region']],[]).append((float(row[ix['populationK']]),row[ix['nation']],row[ix['tier']],float(row[ix['ruralPopulationK']])))
    for reg,x in ser.items():
        pv=[t[0] for t in x];pk=max(pv);i=pv.index(pk)
        if pk<1: continue
        mn=min(pv[i:])
        if mn<pk/4:
            cnt[x[-1][1]]+=1;tier[x[i][2]]+=1;ex.append(f's{s} {reg} {x[-1][1]} {pk:.0f}->{mn:.0f}')
print(sum(cnt.values()),dict(tier));print(cnt.most_common(8));print(ex[:12])
