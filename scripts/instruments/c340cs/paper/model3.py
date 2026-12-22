# 国の粒・階級×11層×男女の歩（Model.cs の StepAges と Simulation.cs の人口の段の写し）。移りの率・純増の率・ほかの減りは生のまま。
import pickle,sys
cols,o=pickle.load(open('cls.pkl','rb')); C={k:i for i,k in enumerate(cols)}
W=[1,5,5,5,5,10,10,10,10,10,0]; P=[.0300,.1317,.1150,.1005,.0903,.1568,.1273,.1025,.0770,.0474,.0215]
CBR=float(sys.argv[1]); G=float(sys.argv[2])
mu=[];inf=CBR
for b in range(11):
    out=P[b]/W[b] if b<10 else 0.0
    mu.append(max(0,(inf-out)/P[b]-G)); inf=out
F={3:.2,4:.02,6:.10,7:.25,8:.03,9:.05,10:.25,11:.30,12:.75}
CL=[0,1,2,3,4,6,7,8,9,10,11,12]
def pool(a,s):
    z=[.2*a[3][k]+a[4][k]+a[5][k]+a[6][k]+.9*a[7][k] for k in(0,1)]
    return 2*min(z)/s if s>0 else 0
def adult(a): return sum(.2*a[3][k]+a[4][k]+a[5][k]+a[6][k]+.9*a[7][k] for k in(0,1))
PO=pickle.load(open('pool.pkl','rb'))
def pool0(f): return 2*min(.0552*1.0+.37635*f*1.0,.0552+.37635*(1-f))
def run(seed,n,arm,fert=None,q1=524,corr=None):
    D={q:{c:o[(seed,n,q,c,'0')] for c in CL if (seed,n,q,c,'0') in o} for q in range(0,q1)}
    fem=dict(F)
    if arm in('A','A3'): fem[3]=.5
    if arm=='A3': fem[10]=fem[11]=.5
    if arm=='CS': fem[3]=.5; fem[12]=.5   # 資本家と使用人（この線の形）
    if arm=='AH': fem={12:.75}
    if arm=='AZ': fem={}
    K={}
    A={};init={}
    for c in CL:
        s=D[0][c][0]; f=fem.get(c,.5)
        A[c]=[[P[b]*s*((1-f) if b>=5 else .5),P[b]*s*(f if b>=5 else .5)] for b in range(11)]
        init[c]=max(.05,pool(A[c],s))
    st={};
    for c in CL: st[c]=init[c]
    std=dict(F); chg={c:init[c]/max(.05,pool0(std.get(c,.5))) for c in CL}
    b4={c:sum(D[q][c][C['birthsK']] for q in(1,2,3,4))/max(1e-9,sum(D[q-1][c][0] for q in(1,2,3,4))) for c in CL}
    p4={c:sum(PO[(seed,n,q-1,c)][1]/PO[(seed,n,q-1,c)][0] for q in(1,2,3,4))/4 for c in CL}
    init={c:.48675*(p4[c]/p4[0])*(b4[0]/b4[c])*chg[c] for c in CL}
    res={};F2={}
    for q in range(1,q1):
        d=D[q];p=D[q-1]
        tb=sum(v[C['birthsK']] for v in d.values()); td=sum(v[C['deathsK']] for v in d.values()); T0=sum(v[0] for v in p.values())
        netr=(tb-td)/T0
        acc_b={c:0 for c in CL}
        S0={c:sum(map(sum,A[c])) for c in CL}
        for m in range(3):
            S={c:sum(map(sum,A[c])) for c in CL}; T=sum(S.values())
            pl={c:pool(A[c],S[c]) for c in CL}
            if corr is None:
                if m==0:
                    for c in CL:
                        v=PO.get((seed,n,q-1,c)); K[(q,c)]=(v[1]/v[0]/pl[c]) if v and v[0]>0 and pl[c]>0 else 1.0
                kk=K
            else: kk=corr
            pl={c:pl[c]*kk[(q,c)] for c in CL}
            bw={c:S[c]*pl[c]/init[c] for c in CL}
            if fert is None: f=tb/3/sum(bw.values()); F2.setdefault(q,[]).append(f)
            else: f=fert[q][m]
            if arm=='D':
                men=sum(.2*A[c][3][0]+A[c][4][0]+A[c][5][0]+A[c][6][0]+.9*A[c][7][0] for c in CL); wo=sum(.2*A[c][3][1]+A[c][4][1]+A[c][5][1]+A[c][6][1]+.9*A[c][7][1] for c in CL)
                B=f*2*min(men,wo)/.48675*(kk[(q,1)]*S[1]+kk[(q,2)]*S[2])/(S[1]+S[2]); key={c:adult(A[c]) for c in CL}
            else:
                B=f*sum(bw.values()); key=bw if arm!='C' else {c:S[c]*pl[c] for c in CL}
            ks=sum(key.values()); net=netr/3*T; dt=max(0,B-net)
            if B<net: B=net
            dw=sum(mu[b]*sum(A[c][b]) for c in CL for b in range(11)); r=dt/dw
            for c in CL:
                a=A[c]; bk=B*key[c]/ks; acc_b[c]+=bk
                fl=[[a[b][k]/(12*W[b]) if b<10 else 0 for k in(0,1)] for b in range(11)]
                na=[[max(0,a[b][k]*(1-r*mu[b])-fl[b][k]+(fl[b-1][k] if b else .5*bk)) for k in(0,1)] for b in range(11)]
                A[c]=na
        # 移り：出は生の1人あたりの率・入りは生の行き先の比で配る。ほかの減り（疫病・割譲・徴兵など）も生の率
        outs={};tot_o=0;ti=0
        for c in CL:
            ro=d[c][C['moveOutK']]/p[c][0] if p[c][0]>0 else 0
            S=sum(map(sum,A[c])); x=min(.9,ro); outs[c]=[[z*x for z in y] for y in A[c]]; tot_o+=S*x
            ti+=d[c][C['moveInK']]
        obs_o=sum(d[c][C['moveOutK']] for c in CL); poolv=[[sum(outs[c][b][k] for c in CL) for k in(0,1)] for b in range(11)]
        for c in CL:
            rise=c==3
            if rise: # 昇格は商人の1人あたりの率（元の6割が商人）
                src=10; amt=d[3][C['moveInK']]*(sum(map(sum,A[src]))/p[src][0] if p[src][0]>0 else 1)
            else: amt=d[c][C['moveInK']]*(tot_o/obs_o if obs_o>0 else 0)
            tp=sum(map(sum,poolv)) or 1
            oth=d[c][0]-p[c][0]-(d[c][C['birthsK']]-d[c][C['deathsK']]+d[c][C['moveInK']]-d[c][C['moveOutK']])
            g=1+(oth/p[c][0] if p[c][0]>0 else 0)
            for b in range(11):
                for k in(0,1): A[c][b][k]=max(0,(A[c][b][k]-outs[c][b][k]+amt*poolv[b][k]/tp)*g)
        S={c:sum(map(sum,A[c])) for c in CL}
        res[q]=(S,{c:4000*acc_b[c]/S0[c] if S0[c] else 0 for c in CL})
    return res,F2,D,K

if __name__=='__main__':
    nm={0:'貴',1:'農',2:'労',3:'資',4:'技',6:'聖',7:'教',8:'官',9:'医',10:'商',11:'職',12:'使'}
    ys=(68,133,268,368,467,520)
    import statistics as sta
    for n in ('フランス','イギリス','プロイセン','オーストリア','日本','ロシア'):
        Z={}
        for sd in (1,2,3):
            b,fe,D,K=run(sd,n,'base')
            Z.setdefault('生',[]).append([100*D[q][3][0]/sum(v[0] for v in D[q].values()) for q in ys])
            for a in('今','A','AH','D'):
                r=b if a=='今' else run(sd,n,a,fe,524,K)[0]
                Z.setdefault(a,[]).append([100*r[q][0][3]/sum(r[q][0].values()) for q in ys]+[sta.mean(r[q][1][3]/r[q][1][0] for q in range(168,468))]+[r[q][0][c]/b[q][0][c] for q in(133,268,467,520) for c in(0,1,2,4,7,8,9,10,11,12)])
        for a,v in Z.items():
            m=[sta.median(x) for x in zip(*v)]
            print(n,a,' '.join('%.1f'%x for x in m[:6]),('出生の資/貴 %.2f'%m[6]) if len(m)>6 else '')
            if a in('A','AH','D'):
                for i,y in enumerate((1816,1850,1900,1913)): print('     ',y,' '.join('%s%.2f'%(nm[c],x) for c,x in zip((0,1,2,4,7,8,9,10,11,12),m[7+10*i:17+10*i])))
