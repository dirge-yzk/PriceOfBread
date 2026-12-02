import random, sys
def old(ws, amt):
    tot=0.0
    for x in ws: tot+=x
    done=0.0; out=[]
    for i,x in enumerate(ws):
        s = amt*(x/tot) if i<len(ws)-1 else amt-done
        out.append(s); done+=s
    return out
def new(ws, amt):
    tot=0.0
    for x in ws: tot+=x
    cum=0.0; prev=0.0; out=[]
    for x in ws:
        cum+=x; up=amt*(cum/tot); out.append(up-prev); prev=up
    return out
def flat(ws, amt):
    tot=0.0
    for x in ws: tot+=x
    return [amt*(x/tot) for x in ws]
def ssum(xs):
    s=0.0
    for x in xs: s+=x
    return s
amt=11848717.834859006
stats={'old_neg':0,'new_neg':0,'new_sumbit':0,'old_sumbit':0,'flat_sumbit':0,'flat_neg':0}
N=2000
for seed in range(N):
    r=random.Random(seed)
    ws=[r.lognormvariate(0,2.5) for _ in range(83)]
    t=sum(ws); ws=[w*99137.69/t for w in ws]+[6.39e-14]
    o=old(ws,amt); n=new(ws,amt); f=flat(ws,amt)
    stats['old_neg']+= min(o)<0; stats['new_neg']+=min(n)<0; stats['flat_neg']+=min(f)<0
    stats['old_sumbit']+= ssum(o)==amt; stats['new_sumbit']+= ssum(n)==amt; stats['flat_sumbit']+= ssum(f)==amt
print(N, stats)
