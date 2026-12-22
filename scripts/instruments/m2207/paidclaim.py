"""(2207) 国営の工事の工賃：払い（flow_s の World.cs の StepConstruction の行・階級が受けた額）÷請求（fiscal_s の claimStateConstructionPerMonth）。計器の 9 国・種 1〜10・四半期の和。払い÷請求が着手前は〈実際の進みの率〉、着手後は約 1 になるはず。"""
import sys
from collections import defaultdict
def run(d,line):
    P=defaultdict(float);C=defaultdict(float);T=defaultdict(float);kinds=defaultdict(float)
    for s in range(1,11):
        with open(f'{d}/flow_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\r\n').split('\t');i={k:n for n,k in enumerate(h)}
            for l in f:
                if 'World.cs' not in l: continue
                v=l.rstrip('\r\n').split('\t')
                if v[i['sourceLine']]!=line or not v[i['sourceFile']].endswith('World.cs'): continue
                kinds[(v[i['kind']],v[i['counterpartySide']])]+=float(v[i['amountPerMonth']]); e=min((int(v[i['year']])-1783)//37,4)
                if float(v[i['amountPerMonth']])>0: P[(v[i['nation']],e)]+=float(v[i['amountPerMonth']])
        with open(f'{d}/fiscal_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\r\n').split('\t');i={k:n for n,k in enumerate(h)}
            for l in f:
                v=l.rstrip('\r\n').split('\t'); x=float(v[i['claimStateConstructionPerMonth']] or 0); t=float(v[i['claimTotalPerMonth']] or 0); e=min((int(v[i['year']])-1783)//37,4)
                C[(v[i['nation']],e)]+=x;T[(v[i['nation']],e)]+=t
    print(d,'行',line,dict(kinds))
    for n in sorted({k[0] for k in C}):
        p=sum(P[(n,e)] for e in range(5));c=sum(C[(n,e)] for e in range(5));t=sum(T[(n,e)] for e in range(5))
        print(f"{n}\t払い {p:.3e}\t請求 {c:.3e}\t払い÷請求 {p/c if c else float('nan'):.3f}\t時代ごと "+' '.join(f"{P[(n,e)]/C[(n,e)]:.2f}" if C[(n,e)] else '-' for e in range(5))+f"\t請求÷総 {c/t if t else 0:.4f}")
    p=sum(P.values());c=sum(C.values());print('計',f"{p/c:.3f}")
run(sys.argv[1],sys.argv[2]);run(sys.argv[3],sys.argv[4])
