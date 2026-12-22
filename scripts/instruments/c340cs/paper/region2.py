# 州の粒の紙（種 1・英と墺と仏）：州の出生＝人数×産む力の和に比例、州の中は 人数×産む力÷凍った産む力 で配る。階級の産む力は国の平均（pop_s）。
import collections,pickle
B='D:/PoB_work/keep_2207/base_ins/'
F={3:.2,4:.02,6:.10,7:.25,8:.03,9:.05,10:.25,11:.30,12:.75,13:.02}
p0=lambda f:2*min(.0552+.37635*f,.0552+.37635*(1-f))
PO=pickle.load(open('D:/PoB_work/c340cs_work/paper/pool.pkl','rb'))
S=collections.defaultdict(dict); tier={}
with open(B+'merch_s1.tsv',encoding='utf-8') as f:
    h=f.readline().rstrip('\n').split('\t')
    for l in f:
        v=l.split('\t'); tier[v[2],v[3]]=v[4] if int(v[0])<=268 else tier.get((v[2],v[3]),v[4])
Q=(168,268,368,467)
with open(B+'cpop_s1.tsv',encoding='utf-8') as f:
    h=f.readline().rstrip('\n').split('\t'); a=[h.index(k) for k in('quarter','nation','region','classId','popK')]
    for l in f:
        v=l.split('\t',10)
        if int(v[0]) in Q and v[2] in('イギリス','フランス','オーストリア','プロイセン','日本'): S[v[2],int(v[0]),v[3]][int(v[5])]=float(v[8])
cols,CL=pickle.load(open('D:/PoB_work/c340cs_work/paper/cls.pkl','rb'))
for n in('イギリス','フランス','オーストリア','プロイセン','日本'):
    for q in Q:
        S[n,q,'本国']={c:max(0,CL[1,n,q,c,'0'][0]-sum(d.get(c,0) for r,d in list(S.items()) if r[0]==n and r[1]==q and r[2]!='本国')) for c in range(14) if (1,n,q,c,'0') in CL}
def rates(n,q,init,sc):
    R=[(r[2],{c:z*sc.get(c,1) for c,z in d.items() if c!=5}) for r,d in S.items() if r[0]==n and r[1]==q]
    pl={c:(PO[1,n,q,c][1]/PO[1,n,q,c][0] if PO.get((1,n,q,c)) and PO[1,n,q,c][0]>0 else .487) for c in range(14) if c!=5}
    b=collections.Counter(); z=collections.Counter()
    for r,d in R:
        K=sum(x*pl[c] for c,x in d.items()); W=sum(x*pl[c]/init(c) for c,x in d.items())
        if W<=0: continue
        for c,x in d.items(): b[c]+=K*x*pl[c]/init(c)/W; z[c]+=x
    g=lambda c:b[c]/z[c] if z[c] else float('nan')
    out=100*sum(x for r,d in R for c,x in d.items() if c==12 and r!='本国')/max(1e-9,z[12])
    return [g(c)/g(0) for c in(1,2,3,12)]+[out,len(R)]
for n in('イギリス','フランス','オーストリア','プロイセン','日本'):
    for q in Q:
        if not any(r[0]==n and r[1]==q for r in S): continue
        i0=lambda c:p0(F.get(c,.5)); i1=lambda c:.48675 if c in(3,12) else i0(c)
        t=lambda v:' '.join('%.3f'%x for x in v[:4])+' 使用人の本国の外 %.0f%% 州 %d'%(v[4],v[5])
        print(n,1783+q//4,'農・労・資・使÷貴 今',t(rates(n,q,i0,{})),'｜案（人数は今）',t(rates(n,q,i1,{})),'｜案（資×0.3 使×0.5）',t(rates(n,q,i1,{3:.3,12:.5})))
