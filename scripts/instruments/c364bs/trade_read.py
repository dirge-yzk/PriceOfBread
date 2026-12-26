# trade_read.py <main の生> <枝の生> <種の始> <種の終>：nation_s から（輸出＋輸入）÷名目 GDP を年ごとに出す。6 大国＝国ごとの比の平均（計器と同じ取り方）、本国の世界＝fx で金へ直した和の比
import sys,collections
S0,S1=int(sys.argv[3]),int(sys.argv[4]); N=S1-S0+1
MJ=["イギリス","フランス","ロシア","プロイセン","清","アメリカ"]; YS=[1800,1820,1850,1880,1900,1913,1930,1949]
def load(D):
    R={}
    for s in range(S0,S1+1):
        A=collections.defaultdict(lambda:[0.,0.]); B=collections.defaultdict(lambda:[0.,0.,0.,0.])
        with open(f'{D}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\r\n').split('\t'); I=[h.index(c) for c in('year','nation','nominalGdpPerYear','exportsPerClearing','importsPerClearing','clearingsPerYear','fxRate','realGdpPerYear')]
            for l in f:
                v=l.rstrip('\r\n').split('\t'); y=int(v[I[0]])
                if y not in YS: continue
                n=v[I[1]]; g,e,m,c,x,r=(float(v[i]) for i in I[2:])
                a=A[y,n]; a[0]+=(e+m)*c; a[1]+=g
                b=B[y]; 
                if x>0 and g==g: b[0]+=(e+m)*c*x; b[1]+=g*x; b[2]+=(e+m)*c*x/ (g*x) *r if g>0 else 0; b[3]+=r
        R[s]=(A,B)
    return R
X=[load(d) for d in sys.argv[1:3]]; md=lambda z:sorted(z)[len(z)//2]
print('年\t6大国の比の平均 main→枝（種の平均・%）\t世界（和÷和・%）main→枝')
for y in YS:
    o=[]
    for R in X:
        z=[]; w=[]
        for s in R:
            A,B=R[s]; q=[100*A[y,n][0]/A[y,n][1] for n in MJ if (y,n) in A and A[y,n][1]>0]; z.append(sum(q)/len(q)); w.append(100*B[y][0]/B[y][1])
        o.append((sum(z)/N,sum(w)/N,z,w))
    print(y,*('%.2f'%v for v in(o[0][0],o[1][0],o[0][1],o[1][1])),'種ごとの6大国',[round(b/a,2) for a,b in zip(o[0][2],o[1][2])],sep='\t')
print('貿易の実の量（比×実質の産出・世界の和）と実質の産出の、枝÷main（種の平均どうし）')
for y in YS:
    t=[sum(R[s][1][y][2] for s in R) for R in X]; g=[sum(R[s][1][y][3] for s in R) for R in X]; print(y,'%.2f'%(t[1]/t[0]),'%.2f'%(g[1]/g[0]),sep='\t')
print('国ごと（種の和÷和・%）main→枝')
for y in(1850,1900,1913,1949):
    print(y,*(n+' '+'→'.join('%.1f'%(100*sum(R[s][0][y,n][0] for s in R)/max(1e-9,sum(R[s][0][y,n][1] for s in R))) for R in X) for n in MJ+['日本','オーストリア']),sep='\t')
