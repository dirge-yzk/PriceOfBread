import sys,csv,collections
def rd(p):
    acc=collections.defaultdict(lambda:collections.defaultdict(float))
    with open(p,encoding='utf-8') as f:
        r=csv.reader(f,delimiter='\t'); h=next(r); ix={k:i for i,k in enumerate(h)}
        for row in r:
            y=int(row[ix['year']]); d=(y//20)*20
            def g(k):
                try: x=float(row[ix[k]])
                except: return 0.0
                return x if x==x else 0.0
            a=acc[d]; m=g('months')
            a['desU']+=g('desiredUnitsMean')*m; a['built']+=g('builtUnits'); a['net']+=g('netMean')*m; a['gross']+=g('grossMean')*m; a['hur']+=g('hurdleMean')*m; a['m']+=m
            a['bc']+=g('bundleCostMean')*m; a['scale']+=g('scaleSum'); a['layer']+=g('factoryLayerSize'); a['heads']+=g('headsSum'); a['ind']+=g('industrialization')*m; a['n']+=1
    return acc
for p in sys.argv[1:]:
    print('#',p); print('dec desU built b/d gross hurdle net bundleC ind scale/layer heads/layer')
    acc=rd(p)
    for d in sorted(acc):
        a=acc[d]; m=a['m']
        print(d,'%.3g'%a['desU'],'%.3g'%a['built'],'%.3f'%(a['built']/a['desU'] if a['desU'] else 0),'%.3f'%(a['gross']/m),'%.3f'%(a['hur']/m),'%.3f'%(a['net']/m),'%.3f'%(a['bc']/m),'%.3f'%(a['ind']/m),'%.2f'%(a['scale']/a['layer']),'%.2f'%(a['heads']/a['layer']))
