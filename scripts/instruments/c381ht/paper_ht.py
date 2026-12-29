# (2402) c381ht 紙の台本：過熱度の分母の候補を、基線の生（nation_s の返せる額と準備の四半期の平均・政策金利の項、mbilln_s の年の平均）の上で比べる。シミュは回さない。
# 使い方：python -I -X utf8 paper_ht.py <生のフォルダ> <種の始め> <種の終わり>
# 貸しは所得の列から同じ式（月 5% で 上限×信頼×意欲 へ寄る）で作り直し、mbilln_s の貸しと過熱度の年の平均と突き合わせる（列が四半期の平均なので、月の跳びは入らない＝今の形の揺れを小さめに見る）。
import sys,math,csv,statistics as st
from collections import defaultdict
P,a,b=sys.argv[1],int(sys.argv[2]),int(sys.argv[3])
S=0.05
def tgt(h): return 0.25+(h-0.525)*(0.125)/(0.175)
FORMS=('今の形','5年の積み','貸しと同じ速さ')
def med(x): return st.median(x) if x else float('nan')
def corr(x,y):
    mx,my=st.mean(x),st.mean(y); sx=math.sqrt(sum((v-mx)**2 for v in x)); sy=math.sqrt(sum((v-my)**2 for v in y))
    return sum((p-mx)*(q-my) for p,q in zip(x,y))/(sx*sy)
def rank(x):
    o=sorted(range(len(x)),key=x.__getitem__); r=[0]*len(x)
    for i,k in enumerate(o): r[k]=i
    return r
print('種\t形\t過熱度の中央\t1を超える率\t目標の四半期の動き(中央)\t目標の四半期の動き(平均)\t所得の1年の変化との順位の相関\t貸しの1年の伸びとの順位の相関\t実測の年の過熱度との相関')
agg=defaultdict(list); chk=[]; obsover=[]; ident=[]
for s in range(a,b+1):
    M={}
    with open(f'{P}/mbilln_s{s}.tsv',encoding='utf-8-sig') as f:
        for r in csv.DictReader(f,delimiter='\t'):
            q=float(r['quarters'])
            if q>0: M[r['nation'],int(r['year'])]=(float(r['bankLoansQ'])/q,float(r['confidenceQ'])/q,float(r['heatQ'])/q,float(r['policyRateQ'])/q)
    N=defaultdict(dict)
    with open(f'{P}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
        for r in csv.DictReader(f,delimiter='\t'):
            if not float(r['creditJudgedDaysCount'])>0: continue
            N[r['nation']][int(r['quarter'])]=(int(r['year']),float(r['creditReserveCapMeanStock']),float(r['creditRepayableCapMeanStock']))
    out={k:dict(h=[],mv=[],yy=[],hy=[],lg=[],hl=[],obs=[],mod=[]) for k in FORMS}
    for n,d in N.items():
        prev=None; L=None; D5=Ds=None; H={k:{} for k in FORMS}; LL={}; YR=defaultdict(lambda:defaultdict(list))
        for q in sorted(d):
            yr,R,Y=d[q]
            if prev!=q-1 or L is None:
                L=None
                if (n,yr) not in M: prev=None; continue
                l0,c,h,i=M[n,yr]
                L=l0; D5=Ds=(l0/h if h>0 else min(R,Y)); start=q
            prev=q
            c,i=(M[n,yr][1],M[n,yr][3]) if (n,yr) in M else (c,i)
            ca=c*max(0,1-1.5*i); cap=min(R,Y); hs={k:0 for k in FORMS}
            for m in range(3):
                D5+=(cap-D5)/60; Ds+=(cap-Ds)*S
                hs['今の形']+=(min(1.5,L/cap) if cap>1e-9 else 0)/3; hs['5年の積み']+=L/D5/3 if D5>0 else 0; hs['貸しと同じ速さ']+=L/Ds/3 if Ds>0 else 0
                L+=S*(cap*ca-L)
            LL[q]=L
            for k in FORMS:
                H[k][q]=hs[k]; YR[k][yr].append(hs[k])
            if q-start>=20: ident.append(abs(hs['貸しと同じ速さ']-ca))
            if (n,yr) in M and q-start>=8 and M[n,yr][0]>0: chk.append(L/M[n,yr][0])
        for k in FORMS:
            o=out[k]
            for q,h in H[k].items():
                o['h'].append(h)
                if q-1 in H[k]: o['mv'].append(abs(tgt(h)-tgt(H[k][q-1])))
                if q-4 in d and d[q-4][2]>0 and d[q][2]>0: o['yy'].append(math.log(d[q][2]/d[q-4][2])); o['hy'].append(h)
                if q-4 in LL and LL[q-4]>0 and LL[q]>0: o['lg'].append(math.log(LL[q]/LL[q-4])); o['hl'].append(h)
            for yr,v in YR[k].items():
                if (n,yr) in M and len(v)==4: o['obs'].append(M[n,yr][2]); o['mod'].append(st.mean(v))
    obsover+=[v[2] for v in M.values()]
    for k in FORMS:
        o=out[k]; r=[med(o['h']),sum(x>1 for x in o['h'])/len(o['h']),med(o['mv']),st.mean(o['mv']),corr(rank(o['yy']),rank(o['hy'])),corr(rank(o['lg']),rank(o['hl'])),corr(o['obs'],o['mod'])]
        agg[k].append(r); print(s,k,*(f'{x:.4f}' for x in r),sep='\t')
for k in FORMS: print('平均',k,*(f'{st.mean(c):.4f}' for c in zip(*agg[k])),sep='\t')
chk.sort(); print('作り直した貸し÷実測の年の平均の貸し：10%・中央・90%',*(f'{chk[int(len(chk)*p)]:.3f}' for p in(.1,.5,.9)))
print('実測の年の平均の過熱度：中央',f'{med(obsover):.3f}','1を超える年の率',f'{sum(x>1 for x in obsover)/len(obsover):.4f}')
ident.sort(); print('〈貸しと同じ速さ〉の過熱度と 信頼×貸しの意欲 の差（20 四半期の後）：中央・90%',*(f'{ident[int(len(ident)*p)]:.4f}' for p in(.5,.9)))
