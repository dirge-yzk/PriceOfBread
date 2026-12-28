# (2374) c374rs 紙の台本。引数＝決めの日の過熱度の揺れ（対数の標準偏差）・信頼。基線 m2371 の種 1〜10 の貸しの上限の列をそのまま使い、金利→貸し→過熱度→金利の輪だけを式ごとに回す。
# AI の目標が効いた四半期を、政策金利の寄りの式から逆に解いて見分ける（t=(r1−0.88 r0)/0.12 が 0.05・0.20・0.30・0.45 のどれか）。
import collections,statistics as st,math,sys,random
NOISE=float(sys.argv[1]) if len(sys.argv)>1 else 0
CONF=float(sys.argv[2]) if len(sys.argv)>2 else 1
rnd=random.Random(1);Z=[rnd.gauss(0,1) for _ in range(700)]
P='D:/PoB_work/keep_2371/base_ins/'
def rd(p,cols):
    f=open(p,encoding='utf-8'); h=f.readline().rstrip('\n').split('\t'); ix=[h.index(c) for c in cols]
    for l in f:
        t=l.rstrip('\n').split('\t')
        try: yield [t[ix[0]]]+[float(t[i]) for i in ix[1:]]
        except (ValueError,IndexError): pass
def pct(a,q): a=sorted(a); return a[min(len(a)-1,int(q*len(a)))]
def q5(x): x=min(1,max(0,x)); return math.floor(x/0.05+0.5)*0.05
F={'段':lambda h:0.45 if h>0.7 else 0.32 if h>0.525 else 0.22,'甲':lambda h:0.32+(h-0.525)*(0.13/0.175),'丙':lambda h:0.27+(h-0.525)*(0.115/0.175),'丁':lambda h:h*0.45/0.7,'乙':lambda h:0.22+h*(0.23/0.7),'戊':lambda h:0.25+(h-0.525)*(0.125/0.175)}
agg=collections.defaultdict(list);tc=collections.Counter();ty=collections.defaultdict(collections.Counter);natq=collections.Counter();natall=collections.Counter()
heats=[];capmv=[];real=[];sw=[0,0];jump=collections.Counter();seas=collections.defaultdict(list);corr=[];nseg=0;natr=collections.defaultdict(list);bigd=0
for s in range(1,11):
    L={(n,int(y)):b/q for n,y,q,b in rd(P+f'mbilln_s{s}.tsv',('nation','year','quarters','bankLoansQ')) if q>0}
    N=collections.defaultdict(list)
    for n,q,y,r,rc,rp in rd(P+f'nation_s{s}.tsv',('nation','quarter','year','bondPolicyRateTermPerYear','creditReserveCapMeanStock','creditRepayableCapMeanStock')):
        N[n].append((int(q),int(y),r/0.012,min(rc,rp)))
    for n,a in N.items():
        a.sort(); seq=[]
        for x,y in zip(a,a[1:]):
            t=(y[2]-0.88*x[2])/0.12
            k=next((v for v in(0.05,0.2,0.3,0.45) if abs(t-v)<2e-4),None)
            natall[n]+=1
            if k is not None and y[0]==x[0]+1: seq.append((y,k,x)); tc[k]+=1; natq[n]+=1; ty[(y[1]-1783)//30][k]+=1
            else: seq.append(None)
        segs=[];cur=[]
        for e in seq+[None]:
            if e is None:
                if len(cur)>=40: segs.append(cur)
                cur=[]
            else: cur.append(e)
        for sg in segs:
            nseg+=1
            T0=[k for _,k,_ in sg]; R0=[y[2] for y,_,_ in sg]; caps=[y[3] for y,_,_ in sg]
            if min(caps)<=0: continue
            for b,c in zip(T0[1:],T0): sw[0]+=1; sw[1]+=b!=c; jump[round(abs(b-c),2)]+=b!=c
            real.append((st.mean(R0),st.mean(abs(b-c) for b,c in zip(R0[1:],R0)),st.mean(abs(b-c) for b,c in zip(T0[1:],T0))))
            capmv.append(st.mean(abs(math.log(b/c)) for b,c in zip(caps[1:],caps)))
            by=collections.defaultdict(list)
            for y,_,_ in sg: by[y[1]].append(y[3])
            for y in by:
                if (n,y) in L: heats.append(L[(n,y)]/st.mean(by[y]))
            for y,_,_ in sg: seas[y[0]%4].append(y[3]/st.mean(by[y[1]]))
            rec=T0.count(0.05)/len(T0)
            for nm,f in F.items():
                r=R0[0]; l=L.get((n,sg[0][0][1]),caps[0]*.55); R=[];H=[];T=[];LL=[]
                for i,c in enumerate(caps):
                    h=min(1.5,l/(caps[i-1] if i else c)*math.exp(NOISE*Z[i])); t=0.05 if T0[i]==0.05 else q5(f(h)); r+=0.12*(t-r)
                    for m in range(9): l+=0.05/3*(c*CONF*max(0,1-1.5*r)-l)
                    if i>=8: R.append(r);H.append(h);T.append(t);LL.append(l)
                d=lambda z:st.mean(abs(b-c) for b,c in zip(z[1:],z))
                for k,v in (('金利の平均',st.mean(R)),('金利の動き/四半期',d(R)),('目標の動き/四半期',d(T)),('刻みが変わる率',sum(abs(b-c)>1e-9 for b,c in zip(T[1:],T))/(len(T)-1)),('0.10以上跳ぶ率',sum(abs(b-c)>0.1-1e-9 for b,c in zip(T[1:],T))/(len(T)-1)),('変わった時の幅',sum(abs(b-c) for b,c in zip(T[1:],T))/max(1,sum(abs(b-c)>1e-9 for b,c in zip(T[1:],T)))),('過熱度の平均',st.mean(H)),('過熱度のsd',st.pstdev(H)),('目標>0.5の率',st.mean(t>0.5+1e-9 for t in T)),('式の値<0の率',st.mean(f(h)<0 for h in H)),('金利>2/3の率',st.mean(r>2/3 for r in R)),('貸し÷段の貸し',st.mean(LL)/agg['段','L'][-1] if nm!='段' else 1)): agg[nm,k].append(v)
                agg[nm,'L'].append(st.mean(LL))
print('AI の目標が効いた四半期の率',round(sum(natq.values())/sum(natall.values()),4),'目標の内訳',dict(tc))
print('30 年ごと',{k:dict(v) for k,v in sorted(ty.items())})
print('国ごとの率（多い順）',[(n,round(natq[n]/natall[n],2)) for n in sorted(natq,key=lambda n:-natq[n]/natall[n])][:70])
print('40 四半期以上の続きの数',nseg,'段の変わった率',round(sw[1]/sw[0],3),'跳びの幅の内訳',dict(jump))
print('年の過熱度の分位 1/5/10/25/50/75/90/95/99%',[round(pct(heats,q),3) for q in(.01,.05,.1,.25,.5,.75,.9,.95,.99)],len(heats))
print('上限の四半期ごとの動き |ln| の平均',round(st.mean(capmv),3),'四半期の番号ごとの上限÷年の平均',{k:round(st.mean(v),3) for k,v in sorted(seas.items())})
print('実測：金利の平均',round(st.mean(x[0] for x in real),4),'金利の動き',round(st.mean(x[1] for x in real),4),'目標の動き',round(st.mean(x[2] for x in real),4))
for k in sorted({k for _,k in agg if k!='L'}): print(k,{nm:round(st.mean(agg[nm,k]),4) for nm in F})
