# 金と銀：造幣の計器（四半期ごと・州ごと）から、今の量と品位を組み直し、D×生産性の量で産出がどう変わるかを当てる
import sys,collections,statistics as st
from multiprocessing import Pool
F,KN=.15,.5
gr=lambda fr:1. if fr>=KN else F+(1-F)*max(0.,fr)/KN
f=lambda x:float(x) if x not in('','nan','NaN') else float('nan')
Y=(1800,1825,1850,1875,1900,1913,1949)
def go(s):
    d=0
    B=f'D:/PoB_work/keep_2296/base_ins/'
    pr=collections.defaultdict(float)
    G={'金'.encode():'金','銀'.encode():'銀'}
    with open(B+f'prodcap_s{s}.tsv','rb') as h:
        h.readline()
        for l in h:
            a=l.split(b'\t',9)
            if a[4] in G: pr[a[2].decode(),G[a[4]]]=max(pr[a[2].decode(),G[a[4]]],float(a[8]))
    R=collections.defaultdict(list)
    with open(B+f'mintreg_s{s}.tsv',encoding='utf8') as h:
        H=h.readline().rstrip('\n').split('\t');I={n:i for i,n in enumerate(H)}
        for l in h:
            c=l.rstrip('\n').split('\t')
            R[c[3]].append((int(c[0]),c[2],f(c[I['prodAg']]),f(c[I['prodAu']]),f(c[I['grade']]),f(c[I['depositFrac']])))
    A=collections.defaultdict(float);err=[]
    for r,q in R.items():
        cum=0.;est=[];ca=cu=0.
        for y,n,ag,au,g,fr in q:
            cum+=3*(ag+au)
            if fr==fr and 1e-3<1-fr<.6 and cum>0: est.append(cum/(1-fr))
        if not est: continue
        S=st.median(est)
        fa=next((x[2] for x in q if x[2]>0),0.);fu=next((x[3] for x in q if x[3]>0),0.)
        if fa+fu<=0: continue
        ini={'銀':S*fa/(fa+fu),'金':S*fu/(fa+fu)}
        for m,ix in(('銀',2),('金',3)):
            if ini[m]<=0: continue
            for D in DS:
                for e in(.3,1.):
                    n1=D*pr[r,m];m0=m1=0.
                    for row in q:
                        o=3*row[ix];g0=gr(1-m0/ini[m]);g1=gr(1-m1/n1) if n1>0 else 1.;o1=o*(g1/g0)**e
                        if row[0] in Y:
                            z='清' if row[1]=='清' else '残'
                            for zz in(z,'計'): A[m,D,e,zz,row[0],0]+=o;A[m,D,e,zz,row[0],1]+=o1;A[m,D,e,zz,row[0],'g']+=o1*g1
                        m0+=o;m1+=o1
            z='清' if q[0][1]=='清' else '残'
            A[m,'ini0',z]+=ini[m];A[m,'pr',z]+=pr[r,m];A[m,'cum',z]+=sum(3*x[ix] for x in q)
    return s,dict(A)
DS=(3000,5000,20000)
if __name__=='__main__':
    seeds=[int(x) for x in sys.argv[1].split('-')];seeds=range(seeds[0],seeds[1]+1)
    with Pool(3) as p: Z=dict(p.map(go,seeds,1))
    m_=lambda v:(lambda w:f"{st.median(w):.2f}〔{min(w):.2f}〜{max(w):.2f}〕" if w else '-')([x for x in v if x==x])
    q=lambda a,b:a/b if b else float('nan')
    for tag,ss in(('種1-10',[s for s in Z if s<=10]),('種11-20',[s for s in Z if s>10])):
        if not ss: continue
        print('##',tag)
        for m in('金','銀'):
            for z in'清残':
                print(m,z,'今の量÷生産性（今の形の暗の D）',m_([q(Z[s].get((m,'ini0',z),0),Z[s].get((m,'pr',z),0)) for s in ss]),'今の累計÷(5000×生産性)',m_([q(Z[s].get((m,'cum',z),0),5000*Z[s].get((m,'pr',z),0)) for s in ss]))
            for D in DS:
                for e in(.3,1.):
                    print(' ',m,f'D{D} 応{e}','世界の産出の倍',*[f"{y}:{m_([q(Z[s][m,D,e,'計',y,1],Z[s][m,D,e,'計',y,0]) for s in ss])}" for y in Y])
                    if D==5000: print('      1913 年の品位 清',m_([q(Z[s].get((m,D,e,'清',1913,'g'),0),Z[s].get((m,D,e,'清',1913,1),0)) for s in ss]),'残',m_([q(Z[s][m,D,e,'残',1913,'g'],Z[s][m,D,e,'残',1913,1]) for s in ss]))
