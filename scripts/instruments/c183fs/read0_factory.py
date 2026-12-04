import sys,csv,collections
K=['capacityRefValuePerMonth','outputRefValuePerMonth','filledRefValuePerMonth','desiredRefValuePerMonth','factoryLaborPopK','laborRationMeanShare','inputFillShare','factoryIdleCount','factoryCount','factoryBankruptCount','laborBoundLossRefValuePerMonth','otherBoundLossRefValuePerMonth']
def rd(p):
    acc=collections.defaultdict(lambda:collections.defaultdict(float))
    with open(p,encoding='utf-8') as f:
        r=csv.reader(f,delimiter='\t'); h=next(r); ix={k:i for i,k in enumerate(h)}
        for row in r:
            d=(int(row[ix['year']])//20)*20; a=acc[d]
            for k in K:
                try: x=float(row[ix[k]])
                except: x=0.0
                if x==x: a[k]+=x
            a['n']+=1
    return acc
for p in sys.argv[1:]:
    print('#',p); print('dec cap/out out lab_popK ration(mean) idle/cnt bk/cnt laborLoss/des otherLoss/des')
    for d,a in sorted(rd(p).items()):
        print(d,'%.2f'%(a[K[0]]/a[K[1]]),'%.3g'%a[K[1]],'%.3g'%a[K[4]],'%.3f'%(a[K[5]]/a['n']),'%.3f'%(a[K[7]]/a[K[8]]),'%.3f'%(a[K[9]]/a[K[8]]),'%.3f'%(a[K[10]]/a[K[3]]),'%.3f'%(a[K[11]]/a[K[3]]))
