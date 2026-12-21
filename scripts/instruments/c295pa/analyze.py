import sys,math
f=sys.argv[1]
secs=[];cur=None
for l in open(f,encoding='utf-8'):
    l=l.rstrip('\n')
    if l.startswith('=='): cur={'h':l,'rows':[]};secs.append(cur)
    elif l.startswith('  '):
        t=l.split()
        cur['rows'].append(dict(n=t[0],seat=t[1]=='seat1',tgt=float(t[3]),sig=float(t[5]),diff=float(t[7]),prod=float(t[9]),d0=float(t[13]),placed=t[17]=='True',v=float(t[19])))
T=dict(sec=len(secs),ns=0,placed=0,pl_bad=0,un=0,huge_prod=0,maxprod=0.0)
for s in secs:
    for r in s['rows']:
        if r['seat']: continue
        T['ns']+=1
        if r['placed']:
            T['placed']+=1
            if abs(r['diff'])>1e-9: T['pl_bad']+=1
        else: T['un']+=1
        if r['prod']>1e12: T['huge_prod']+=1
        T['maxprod']=max(T['maxprod'],r['prod'])
print(T)
