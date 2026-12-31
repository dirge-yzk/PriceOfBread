# (2426) c387oh 紙の台本 2：①貸しの上限を決める側と、貸しの大きさ（今の基線の生） ②単体の門の盤の手の数（着手前の式と新しい式）。
# 使い方：python -I -X utf8 paper_oh2.py <生のフォルダ> <種の始め> <種の終わり>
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
print('① 種\t返せる額が効いた日の率\t四半期の所得の変化|ln|の中央\t半分以下になる四半期の率\t貸し÷広義の貨幣の中央\t同（和の比）\t貸し÷投資家の貯蓄の中央')
rows=[]
for s in range(a,b+1):
    N=defaultdict(dict);tot=bd=0
    for n,q,d,e,y in rd(f'{P}/nation_s{s}.tsv',('nation','quarter','creditJudgedDaysCount','creditRepayableBoundDaysCount','creditRepayableCapMeanStock')):
        if d>0: tot+=d;bd+=e;N[n][int(q)]=y
    dy=[math.log(v[q]/v[q-1]) for v in N.values() for q in v if q-1 in v and v[q]>0 and v[q-1]>0]
    m=[(l/w,l/i if i>0 else 0,l,w) for _,l,w,i in rd(f'{P}/mbilln_s{s}.tsv',('nation','bankLoansQ','broadQ','investorSavQ')) if w>0]
    rows.append([bd/tot,st.median(map(abs,dy)),sum(x<-0.693 for x in dy)/len(dy),st.median(x[0] for x in m),sum(x[2] for x in m)/sum(x[3] for x in m),st.median(x[1] for x in m)])
    print(s,*(f'{x:.4f}' for x in rows[-1]),sep='\t')
print('平均',*(f'{st.mean(c):.4f}' for c in zip(*rows)),sep='\t')
# ② 盤：返せる額 R＝1・信頼 conf0・金利 0.25（意欲 0.625）・日の速さ：信頼 0.20/30・0.02/30、貸し 0.05/30
def days(L,R,conf,loss,old,n=2,heat=0.0,ap=0.625):
    for _ in range(n):
        t=min(1,max(0,1-loss-(1.1*max(0,heat-1) if old else 0)))
        conf+=(0.20 if t<conf else 0.02)/30*(t-conf); heat=min(1.5,L/R) if R>0 else 0
        L+=0.05/30*(R*conf*ap-L)
    return conf,L,heat
print('② G1（貸し 0.6・所得 1 倍と半分・2 日）'); 
for old in(1,0):
    for R in(1,.5): print('着手前' if old else '新しい式',f'返せる額 {R}',*(f'{x:.12f}' for x in days(.6,R,1,0,old)),sep='\t')
print('② G1 の切りの罠（貸し 3 倍・着手前）',*(f'{days(3,R,1,0,1)[0]:.12f}' for R in(1,.5)),sep='\t')
old=lambda h,D:0.05 if D>0.08 else 0.25+(h-0.525)*0.125/0.175
print('② G2 落ち込み（総額と 1 人あたりが同じ盤）\t着手前（貸し 0.6・所得 1 倍）\t着手前（所得 半分）\t新しい式')
for d in(0,.02,.04,.08,.12): print(d,f'{old(.6,d):.6f}',f'{old(1.2,d):.6f}',f'{0.25-0.20*d/0.08:.6f}',sep='\t')
print('② G4 総額の落ち込み 0.30・1 人あたり 0：着手前',old(.6,.3),'新しい式 0.25')
print('② G3（2 日・始めの信頼 1.0／0.5・評価損 0.25・0.125・0）')
for loss in(.25,.125,0): print(loss,*(f'{days(0,1,c,loss,0)[0]:.12f}' for c in(1,.5)),sep='\t')
print('② G3 貸し 1.3 倍・評価損 0・始めの信頼 1.0：着手前',f'{days(1.3,1,1,0,1)[0]:.12f}','新しい式',f'{days(1.3,1,1,0,0)[0]:.12f}')
