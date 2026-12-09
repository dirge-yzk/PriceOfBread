import sys,glob,collections
d=sys.argv[1]
tot=0;over=0;mx=(0,None);byr=collections.Counter();ex=[]
for f in sorted(glob.glob(d+'/recipeout_s*.tsv')):
    seed=f.split('_s')[-1][:-4]
    h=None;agg=collections.defaultdict(dict)
    for ln in open(f,encoding='utf-8'):
        c=ln.rstrip('\n').split('\t')
        if h is None: h={k:i for i,k in enumerate(c)};continue
        if c[h['good']]!='労働力': continue
        o=float(c[h['outputSum']]);cap=float(c[h['capacitySum']])
        agg[(c[h['year']],c[h['nation']])][c[h['recipe']]]=(o,cap)
    for k,rs in agg.items():
        u=sum(o/cap for o,cap in rs.values() if cap>0)
        nonhuman=sum(o/cap for r,(o,cap) in rs.items() if cap>0 and r not in('','人力','-'))
        tot+=1
        if u>1+1e-9: over+=1; byr[k[0][:3]]+=1
        if u>mx[0]: mx=(u,(seed,k,{r:round(o/cap,3) for r,(o,cap) in rs.items() if cap>0}))
print('nation-years',tot,'sum_util>1',over,'max',mx[0]);print(mx[1]);print(sorted(byr.items()))
