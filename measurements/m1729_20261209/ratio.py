import sys, os, math
sys.path.insert(0, sys.argv[3])
import read_dv as R
d=sys.argv[1]; seeds=range(int(sys.argv[2]), int(sys.argv[2])+10)
rc=[]; rf=[]; sp=[]
for s in seeds:
    m,mix=R.table(d,'mintcap',s,('q','nation','law','onGold'))
    gold={(r[mix['nation']],int(r[mix['q']])):(int(float(r[mix['law']])),int(float(r[mix['onGold']]))) for r in m}
    rr=R.rates(d,s)
    n,nix=R.table(d,'nation',s,('quarter','nation','ledgerDevalueCumulative','nominalGdpPerYear'))
    by={}
    for r in n: by.setdefault(r[nix['nation']],[]).append(r)
    for nat,a in by.items():
        a.sort(key=lambda r:int(r[nix['quarter']])); base=last=None; f=0.0
        mr=rr.get(nat,{}); rn=R.median(list(mr.values())) if mr else 0.0088
        for r in a:
            q=int(r[nix['quarter']]); c=R.num(r[nix['ledgerDevalueCumulative']]); g=R.num(r[nix['nominalGdpPerYear']])
            if c is None: continue
            if base is None: base=last=c
            f=(f+(c-last))*(1-mr.get(q,rn)); last=c
            if not g or g<=0: continue
            line=0.02*g/12
            if nat=='スペイン' and q in (167,267,367,467,567): sp.append((s,1783+q//4,round((c-base)/line,1),round(f/line,1)))
            lg=gold.get((nat,q))
            if lg and lg[0]>0 and lg[1]==0: rc.append((c-base)/line); rf.append(f/line)
rc.sort(); rf.sort()
q=lambda a,p:a[int(p*(len(a)-1))] if a else float('nan')
print('closed quarters',len(rc),'rec/line p10/50/90',[round(q(rc,p),1) for p in (.1,.5,.9)],'faded/line',[round(q(rf,p),1) for p in (.1,.5,.9)])
print('years to recross at r=0.0099 from median faded ratio', round(math.log(max(1.0001,q(rf,.5)))/0.0099/4,1))
print('spain (seed,year,rec/line,faded/line)',sp[:12])
