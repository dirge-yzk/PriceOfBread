# (2402) c381ht 紙の台本 3：①5 つの盤の手の数（候補ごと・月の刻み） ②基線の所得の列の上で、信頼と貸しまで回した輪（今の形・5 年の積み・消す形）。金利は実測の年の平均のまま。国債の評価損は入れない＝信頼の水準は高めに出る。
# 使い方：python -I -X utf8 paper_ht3.py boards ｜ python -I -X utf8 paper_ht3.py loop <生のフォルダ> <種の始め> <種の終わり>
import sys,csv,math,statistics as st
from collections import defaultdict
S=0.05
def tgt(h): return 0.25+(h-0.525)*0.125/0.175
def snap(t): return round(max(0,min(1,t))/0.05)*0.05
if sys.argv[1]=='boards':
    # 始めの盤：準備の上限 1000・返せる額 100（月の所得の 60 か月分）・信頼 1・金利 0.25＝意欲 0.625・貸し 62.5・投資家の貯蓄 40（仮の数。実測の貸し÷貯蓄は中央 約 0.09）・5 年の積み 100
    CA=0.625
    def run(form,Yf,Rf,Lf,months,stuck,Y0=1.0):
        R=1000*Rf; L=62.5*Lf; D=100.0; E=100.0; out=[]
        for m in range(1,months+1):
            Y=100*Yf(m); cap=min(R,Y); D+=(cap-D)/60; E+=(cap-E)*S
            if form=='今の形': h=min(1.5,L/cap) if cap>1e-9 else 0
            elif form=='切りと0を外すだけ': h=L/cap if cap>0 else math.inf
            elif form=='準備だけ': h=L/R
            elif form=='投資家の貯蓄': h=L/40
            elif form=='5年の積み': h=L/D
            else: h=L/E
            out.append(h)
            if not stuck: L+=S*(cap*CA-L)
        return out
    B=[('(a) 所得が 1 か月だけ半分',lambda m:.5 if m==1 else 1,1,1),('(b) 所得が半分のまま',lambda m:.5,1,1),('(c) 貸しが 2 倍',lambda m:1,1,2),('(d) 準備が半分（1000→500）',lambda m:1,.5,1),('(e) 所得 0 で貸しが残る',lambda m:0,1,1),('(f) 所得が 2 倍のまま（足した盤）',lambda m:2,1,1)]
    print('盤\t候補\t1か月目\t2か月目\t30か月目（貸しは動く）\t120か月目（貸しは動く）\t30か月目（回収できない）\t120か月目（回収できない）\t600か月目（回収できない）')
    for n,Y,R,L in B:
        for f in('今の形','切りと0を外すだけ','準備だけ','投資家の貯蓄','貸しと同じ速さ','5年の積み'):
            a=run(f,Y,R,L,600,False); b=run(f,Y,R,L,600,True)
            print(n,f,*(f'{x:.4g}' for x in(a[0],a[1],a[29],a[119],b[29],b[119],b[599])),sep='\t')
    sys.exit()
P,a,b=sys.argv[2],int(sys.argv[3]),int(sys.argv[4]); F=lambda f:csv.DictReader(f,delimiter='\t')
def load(s):
    M={};N=defaultdict(dict)
    with open(f'{P}/mbilln_s{s}.tsv',encoding='utf-8-sig') as f:
        for r in F(f):
            q=float(r['quarters'])
            if q>0: M[r['nation'],int(r['year'])]=[float(r[k])/q for k in('bankLoansQ','confidenceQ','heatQ','policyRateQ','investorSavQ')]
    with open(f'{P}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
        for r in F(f):
            if float(r['creditJudgedDaysCount'])>0: N[r['nation']][int(r['quarter'])]=(int(r['year']),float(r['creditReserveCapMeanStock']),float(r['creditRepayableCapMeanStock']))
    return M,N
print('種\t形\t信頼の平均\t信頼（実測）\t貸し÷今の形（四半期の比の中央）\t過熱度1超の率\t目標の10%点\t中央\t90%点\t目標の動き（四半期の平均）\t5%刻みで消す形（0.30）と同じ率\t準備の上限÷返せる額の中央')
agg=defaultdict(list)
for s in range(a,b+1):
    M,N=load(s); res={k:[[],{},[],[]] for k in('今の形','5年の積み','消す形')}; ob=[v[1] for v in M.values()]; rr=[]
    for n,d in N.items():
        for k in res:
            prev=None;L=None
            for q in sorted(d):
                yr,R,Y=d[q]; cap=min(R,Y)
                if (n,yr) not in M: L=None;prev=q;continue
                l0,c0,h0,i,_=M[n,yr]
                if L is None or prev!=q-1: L=l0;D=(l0/h0 if h0>0 else cap);C=c0;h=h0;ht=None
                prev=q; hm=0
                if k=='今の形' and Y>0: rr.append(R/Y)
                for m in range(3):
                    T=1-(1.1*max(0,h-1) if k!='消す形' else 0); T=max(0,T)
                    C+=(0.20 if T<C else 0.02)*(T-C)
                    D+=(cap-D)/60
                    h=(min(1.5,L/cap) if cap>1e-9 else 0) if k=='今の形' else (L/D if D>0 else 0)
                    L+=S*(cap*C*max(0,1-1.5*i)-L); hm+=h/3
                o=res[k]; o[0].append(C); o[1][n,q]=L; o[2].append(hm)
                if ht is not None: o[3].append(abs(tgt(hm)-tgt(ht)))
                ht=hm
    base=res['今の形'][1]
    for k,o in res.items():
        t=sorted(tgt(x) for x in o[2]); q=lambda p:t[int(p*len(t))]
        r=[st.mean(o[0]),st.mean(ob),st.median(o[1][x]/base[x] for x in base if base[x]>0),sum(x>1 for x in o[2])/len(o[2]),q(.1),q(.5),q(.9),st.mean(o[3]),sum(abs(snap(x)-.30)<1e-9 for x in t)/len(t),st.median(rr)]
        agg[k].append(r); print(s,k,*(f'{x:.4f}' for x in r),sep='\t')
for k in agg: print('平均',k,*(f'{st.mean(c):.4f}' for c in zip(*agg[k])),sep='\t')
