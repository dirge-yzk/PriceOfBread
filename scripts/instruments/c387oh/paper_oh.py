# (2426) c387oh 紙の台本：金融の過熱度を消した時の、信頼・貸し・政策金利の輪（シミュは回さない）。
# 使い方：python -I -X utf8 paper_oh.py <生のフォルダ> <種の始め> <種の終わり>
# 読む物＝nation_s（四半期の末の実質の産出・人口・四半期の平均の貸しの上限 2 本・政策金利の項）・fiscal_s（月の本位・国債・金利・クーポン）・mbilln_s（年の貸し・信頼・過熱度・政策金利）。
# 落ち込みは World.UpdateGdpCycle と同じ式（平滑 0.18・山の忘れ 0.02・四半期）で作り直す。AI の目標が効く四半期＝政策金利の寄り (r1−0.88 r0)/0.12 が 5% 刻みに乗り、かつ〈月末の本位が金でない〉か〈目標が 0 でない〉。
# 効かない四半期の金利は実測のまま。所得への跳ね返りは入っていない。信頼の目標には国債の評価損を入れる（どの形も同じ）。
import sys,math,statistics as st
from collections import defaultdict
P,a,b=sys.argv[1],int(sys.argv[2]),int(sys.argv[3])
def rd(p,cols):
    with open(p,encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); ix=[h.index(c) for c in cols]
        for l in f:
            t=l.rstrip('\r\n').split('\t')
            try: yield [t[ix[0]]]+[float(t[i]) for i in ix[1:]]
            except (ValueError,IndexError): pass
def q5(x): x=min(1,max(0,x)); return math.floor(x/0.05+0.5)*0.05
line=lambda d:0.25-0.20*d/0.08
FORMS={'今の形':lambda h,D,d:0.05 if D>0.08 else 0.25+(h-0.525)*0.125/0.175,
 '1人あたりの直線':lambda h,D,d:line(d),'総額の直線':lambda h,D,d:line(D),
 '1人あたりの段(参考)':lambda h,D,d:0.05 if d>0.08 else 0.25,'0.25のまま(参考)':lambda h,D,d:0.25}
def pct(x,q): x=sorted(x); return x[min(len(x)-1,int(q*len(x)))]
def flush(S,R):
    if not S: return
    for k in FORMS:
        h=S[k][4]
        for x,y in zip(h,h[1:]):
            if x is not None and y is not None: R[k]['全国','刻みが動く率'].append(abs(x-y)>1e-9); R[k]['全国','目標の動き(四半期の平均)'].append(abs(x-y))
        for x,y,w in zip(h,h[1:],h[2:]):
            if None not in(x,y,w): R[k]['全国','隣の段へ出て次に戻る率'].append(abs(x-w)<1e-9 and abs(x-y)>1e-9)
        for i in range(0,len(h)-8,4):
            u=h[i:i+9]
            if None not in u: R[k]['全国','2年に3回以上動く率'].append(sum(abs(p-q)>1e-9 for p,q in zip(u,u[1:]))>=3)
K=('全国','ロシア','清'); nat=defaultdict(lambda:[[],[],[]]); rows=defaultdict(list); dds=defaultdict(list); chk=defaultdict(list)
for s in range(a,b+1):
    M={}
    for n,y,q,l,c,h,i in rd(f'{P}/mbilln_s{s}.tsv',('nation','year','quarters','bankLoansQ','confidenceQ','heatQ','policyRateQ')):
        if q>0: M[n,int(y)]=(l/q,c/q,h/q,i/q)
    FI=defaultdict(dict)
    for n,m,g,debt,r,cp in rd(f'{P}/fiscal_s{s}.tsv',('nation','monthIndex','onGold','govDebtStock','govBondRatePerYear','govAvgCouponPerYear')):
        FI[n][int((m-1)//3)]=(g,debt,cp/r if r>1e-9 else 1.0)
    N=defaultdict(list)
    for n,q,y,pop,g,ng,r,rc,rp,dd in rd(f'{P}/nation_s{s}.tsv',('nation','quarter','year','totalPopulationK','realGdpPerYear','nominalGdpPerYear','bondPolicyRateTermPerYear','creditReserveCapMeanStock','creditRepayableCapMeanStock','sovereignDefaultCumulativeCount')):
        N[n].append((int(q),int(y),pop,g,ng,r/0.012,min(rc,rp),dd))
    q0=min(v[0][0] for v in N.values()); off=q0-min(min(x) for x in FI.values())
    R={k:defaultdict(list) for k in FORMS}
    for n,v in N.items():
        v.sort(); T=Pk=t=pk=None; S=None; prev=None
        for q,y,pop,g,ng,r1,cap,df in v:
            D0=1-T/Pk if T else 0; d0=1-t/pk if t else 0      # 決めが読む落ち込み＝前の四半期の末
            pc=g/max(1,pop)
            if T is None or prev!=q-1: T=Pk=g;t=pk=pc;D0=d0=0
            else:
                T+=0.18*(g-T); t+=0.18*(pc-t)
                Pk=T if T>Pk else Pk+0.02*(T-Pk); pk=t if t>pk else pk+0.02*(t-pk)
            key=(n,y); f=FI[n].get(q-off)
            if key not in M or f is None: flush(S,R);S=None;prev=q;rp=r1;continue
            if S is None or prev!=q-1:
                flush(S,R)
                l0,c0,h0,_=M[key]; S={k:[l0,c0,h0,r1,[]] for k in FORMS}; prev=q;rp=r1;continue
            tt=(r1-0.88*rp)/0.12; k5=round(tt/0.05)*0.05
            ai=abs(tt-k5)<2e-4 and -1e-9<=k5<=1+1e-9 and (f[0]==0 or k5>1e-9)
            loss=0.5*max(0,1-f[2])*min(1,max(0,f[1]/max(1,ng)))
            grp=[('全国',ai)]+([(n,ai)] if n in K[1:] else [])
            for g_,_ in grp: chk[g_,'効く率'].append(ai)
            if ai:
                for g_,_ in grp: dds[g_,'1人'].append(d0); dds[g_,'総額'].append(D0)
            for k,fn in FORMS.items():
                z=S[k]; tg=q5(fn(z[2],D0,d0)); z[3]+=0.12*(tg-z[3]) if ai else r1-z[3]
                hm=0
                for m in range(3):
                    tc=1-loss-(1.1*max(0,z[2]-1) if k=='今の形' else 0); tc=min(1,max(0,tc))
                    z[1]+=(0.20 if tc<z[1] else 0.02)*(tc-z[1])
                    z[2]=min(1.5,z[0]/cap) if cap>1e-9 else 0; hm+=z[2]/3
                    z[0]+=0.05*(cap*z[1]*max(0,1-1.5*z[3])-z[0])
                if ai: z[4].append(tg)
                elif z[4]: z[4].append(None)
                for g_,_ in grp:
                    R[k][g_,'信頼'].append(z[1]); R[k][g_,'貸し'].append(z[0]); R[k][g_,'上限で割った貸し'].append(z[0]/cap if cap>1e-9 else 0); R[k][g_,'金利(全)'].append(z[3])
                    if ai: R[k][g_,'金利(AIの目標が効く期)'].append(z[3]); R[k][g_,'目標'].append(tg)
            for g_,_ in grp:
                R.setdefault('実測',defaultdict(list))
                R['実測'][g_,'信頼'].append(M[key][1]); R['実測'][g_,'貸し'].append(M[key][0]); R['実測'][g_,'金利(全)'].append(r1)
                if ai: R['実測'][g_,'金利(AIの目標が効く期)'].append(r1); R['実測'][g_,'目標'].append(k5)
            if ai: nat[n][0].append(r1); nat[n][1].append(S['今の形'][3]); nat[n][2].append(S['1人あたりの直線'][3])
            prev=q; rp=r1
        flush(S,R)
    for k in R:
        for m,x in R[k].items():
            if not x: continue
            if m[1]=='貸し': val=st.median(p/q for p,q in zip(x,R['今の形'][m]) if q>0)
            else: val=st.mean(x)
            rows[k,m].append(val)
ms=[]
for (k,m) in rows:
    if m not in ms: ms.append(m)
ks=['実測']+list(FORMS)
print('種',a,'〜',b,'（種ごとの平均の平均・貸しは〈今の形〉の紙に対する四半期の比の中央）'); print('組\t量\t'+'\t'.join(ks))
for g_ in K:
    for m in ms:
        if m[0]==g_: print(*m,*(f'{st.mean(rows[k,m]):.4f}' if rows[k,m] else '-' for k in ks),sep='\t')
print('AI の目標が効く期の率',{g_:round(st.mean(chk[g_,'効く率']),3) for g_ in K if chk[g_,'効く率']})
print('決めが読む落ち込みの分位 50/75/90/95/99%・0.08 超の率・0.10 以上の率（直線の目標が 0）')
for k,x in dds.items(): print(*k,*(f'{pct(x,q):.3f}' for q in(.5,.75,.9,.95,.99)),f'{st.mean(v>0.08 for v in x):.3f}',f'{st.mean(v>=0.10 for v in x):.3f}',len(x),sep='\t')
w=sorted((st.mean(v[2])-st.mean(v[1]),n,len(v[0]),st.mean(v[0]),st.mean(v[1]),st.mean(v[2])) for n,v in nat.items() if len(v[0])>=100)
print('国ごとの金利の変わり（1人あたりの直線−今の形・AI の目標が効く期が合わせて 100 四半期以上の国',len(w),'・上がる国',sum(x[0]>0 for x in w),'）：下がる 6・上がる 6（国・期の数・実測・今の形・直線）')
for x in w[:6]+w[-6:]: print(x[1],x[2],*(f'{y:.3f}' for y in x[3:]),f'{x[0]:+.3f}',sep='\t')
