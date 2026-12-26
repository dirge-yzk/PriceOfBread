# 波360 sh：1850 年の末に州が 1 つの国の、国家の割合の中央と無統治の平均（種ごと→種の中央）。
# python -I -X utf8 base1850.py <生> <種の頭> <種の数> [見込み]
# 母集合 K＝1830〜1850 年の各年の末の行が全て〈同じ国の名・同じ州・州の数 1〉の国。落ちた国（直前の 20 年に 1 州になった・名が変わった・新しく出来た）は N として別に印字する。A＝K＋N（設計の線 C の母集合）。
# 〈見込み〉を付けると、生の法の段と開幕の値から手の式（1 四半期に 0.025 寄る）を当てた見込みを K と A で出す（エンジンの関数は呼ばない）。
import sys,collections as C,statistics as st
D,S0,N=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); PRED=len(sys.argv)>4
Q=lambda y:(y-1783)*4+3
R4=('ruleStateShare','ruleLocalShare','ruleForeignShare','ruleUngovShare'); med=st.median
out=C.defaultdict(list); newc=C.Counter(); newrow=[]
for s in range(S0,S0+N):
    rows=C.defaultdict(dict)
    with open(f'{D}/rule_s{s}.tsv',encoding='utf-8-sig') as f:
        ix={k:i for i,k in enumerate(f.readline().rstrip('\n').split('\t'))}
        for l in f:
            x=l.rstrip('\n').split('\t'); q=int(x[0])
            if q>Q(1850): break
            rows[x[2]].setdefault(q,[]).append(x)
    g=lambda x,k: float(x[ix[k]])
    v={}; p={}
    for n,d in rows.items():
        if len(d.get(Q(1850),[]))!=1: continue
        x=d[Q(1850)][0]; r=[g(x,k) for k in R4]
        ok=all(len(d.get(Q(y),[]))==1 and d[Q(y)][0][3]==x[3] for y in range(1830,1851))
        v[n]=(r,ok)
        if not ok: newc[n]+=1; newrow.append((s,n,x[3],[round(z,3) for z in r]))
        if PRED:
            sim=None; pq=None
            for q in sorted(d):
                if len(d[q])!=1: sim=None; continue
                y=d[q][0]; c=[g(y,k) for k in R4]
                if sim is None or pq[0]!=y[3]: sim=c[:]; k=q+1 if q<=3 else 0
                else: k=q-pq[1]
                fr=g(y,'portForeignShare') if g(y,'portForeignShare')>0 else (c[2] if g(y,'foreignRulerCount')>0 else 0.0)
                tl=min(1.0,g(y,'ruleInitLocalShare')*g(y,'intermediaryDegreeIndex')); t=[max(0,1-tl-fr),tl,fr,0.0]
                for _ in range(k):
                    o=[a+0.025*(b-a) for a,b in zip(sim,t)]; S=sum(o); sim=[a/S for a in o]
                pq=(y[3],q)
            p[n]=sim
    for nm,sel in(('K',lambda n:v[n][1]),('A',lambda n:True)):
        L=[n for n in v if sel(n)]
        out[nm,'国の数'].append(len(L)); out[nm,'国家の中央'].append(med(v[n][0][0] for n in L)); out[nm,'無統治の平均'].append(st.mean(v[n][0][3] for n in L))
        if PRED: out[nm,'見込みの国家の中央'].append(med(p[n][0] for n in L)); out[nm,'見込みの無統治の平均'].append(st.mean(p[n][3] for n in L))
print(D,f'種 {S0}〜{S0+N-1}・1850 年の末')
for (a,b),v in out.items(): print(f'  {a} {b}：中央 {med(v):.4f}〔{min(v):.4f}..{max(v):.4f}〕  種ごと',' '.join(f'{z:.3f}' for z in v))
print('  N（別に数える国）：',sum(newc.values()),'件',dict(newc))
for r in newrow[:40]: print('   ',*r)
