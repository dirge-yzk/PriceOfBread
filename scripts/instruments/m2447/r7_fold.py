# (2444) E:/PoB_work/diag0101/post99.py の写し（(2442) の線 R7＝世界の人口の減りを扶養力・疫病・生まれへ分けるための畳み。Linux の分けと同じ台本）
# 人口の減りを分ける畳み：python3 -X utf8 post99.py <生> <先> <種の始め> <種の終わり>　popclose_s の数の列を全部、種×5年×州で足す／水と都市の人／anchor_s は種×5年×国の平均
import sys,os
from multiprocessing import Pool
D,O,a,b=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]); os.makedirs(O,exist_ok=True)
bk=lambda q:1783+(int(q)+1)//4; B=lambda q:bk(q)//5*5
def num(x):
    try: v=float(x)
    except ValueError: return 0.0,1
    return (v,0) if v==v and abs(v)!=float('inf') else (0.0,1)
def one(s):
    bad={}; R={}
    with open(f'{D}/popclose_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); C=[c for c in h if c not in('quarter','year','nation','region','tier')]; J=[h.index(c) for c in C]; iq,inn,ir,it=(h.index(c) for c in('quarter','nation','region','tier'))
        for l in f:
            v=l.rstrip('\r\n').split('\t')
            if int(v[iq])<0: continue
            e=R.setdefault((B(v[iq]),v[inn],v[ir],v[it]),[0.0]*(len(C)+1)); e[-1]+=1
            for k,j in enumerate(J):
                x,w=num(v[j]); e[k]+=x
                if w: bad[C[k]]=bad.get(C[k],0)+1
    U={}; W={}
    with open(f'{D}/region_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); I=[h.index(c) for c in('quarter','region','populationK','ruralPopulationK','foodFillShare','earnedPerMonth','employmentShare')]; m=max(I)+1
        for l in f:
            v=l.rstrip('\r\n').split('\t',m); q,r,p,u,ff,er,em=(v[i] for i in I)
            if int(q)<0: continue
            p,u,ff,er,em=(num(x)[0] for x in(p,u,ff,er,em)); e=U.setdefault((B(q),r),[0.0]*5); e[0]+=p; e[1]+=p-u; e[2]+=ff*p; e[3]+=er; e[4]+=em*p
    key='\t上下水道\t'.encode()
    with open(f'{D}/sellr_s{s}.tsv','rb',buffering=1<<22) as f:
        h=f.readline().decode('utf-8-sig').rstrip('\r\n').split('\t'); I=[h.index(c) for c in('q','region','lastDemand','lastProduced','stock')]
        while L:=f.readlines(1<<22):
            for l in L:
                if key not in l: continue
                v=l.decode('utf-8').rstrip('\r\n').split('\t'); q,r=v[I[0]],v[I[1]]
                if int(q)<0: continue
                d,m,st=(num(v[i])[0] for i in I[2:]); e=W.setdefault((B(q),r),[0.0]*3); e[0]+=d; e[1]+=d if st>1e-6 else min(d,m); e[2]+=1
    E={}
    with open(f'{D}/epi_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); I=[h.index(c) for c in('quarter','region','origin','deadK')]; m=max(I)+1
        for l in f:
            v=l.rstrip('\r\n').split('\t',m); q,r,o,d=(v[i] for i in I)
            if int(q)>=0: e=E.setdefault((B(q),r),[0.0]*3); e[int(o)]+=num(d)[0]
    g=lambda x:'%.8g'%x
    T=[[str(s),str(k[0]),*k[1:],*map(g,e),*map(g,U.get((k[0],k[2]),[0.0]*5)),*map(g,W.get((k[0],k[2]),[0.0]*3)),*map(g,E.get((k[0],k[2]),[0.0]*3))] for k,e in sorted(R.items())]
    A={}
    with open(f'{D}/anchor_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); K=[c for c in h if c not in('quarter','year','nation')]; J=[h.index(c) for c in K]
        for l in f:
            v=l.rstrip('\r\n').split('\t')
            if int(v[0])<0: continue
            e=A.setdefault((B(v[0]),v[2]),[0.0]*(len(K)+1)); e[-1]+=1
            for k,j in enumerate(J): e[k]+=num(v[j])[0]
    return s,C,T,K,[[str(s),str(k[0]),k[1],*map(g,e)] for k,e in sorted(A.items())],bad
if __name__=='__main__':
    with Pool(4) as p, open(f'{O}/pc5.tsv','w',encoding='utf-8',newline='\n') as f, open(f'{O}/an5.tsv','w',encoding='utf-8',newline='\n') as g:
        for i,(s,C,T,K,A,bad) in enumerate(p.imap(one,range(a,b+1))):
            if not i: f.write('\t'.join(['s','y5','nation','region','tier',*C,'rows','popQ','urbanQ','foodFillPop','earned','employPop','waterWant','waterGot','waterRows','epi0','epi1','epi2'])+'\n'); g.write('\t'.join(['s','y5','nation',*K,'rows'])+'\n')
            f.write(''.join('\t'.join(r)+'\n' for r in T)); g.write(''.join('\t'.join(r)+'\n' for r in A)); print('種',s,len(T),len(A),'数でない値',bad,flush=True)
