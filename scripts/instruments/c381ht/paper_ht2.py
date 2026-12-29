# (2402) c381ht 紙の台本 2：①過熱度の欄から分母を逆算する形（5 年の積み＝前の貸し÷前の過熱度）が、Credit.Step の外で動く貸し（損失の負債化・償却・併合）でどれだけ外れるか ②信頼の脆さの項が効く率 ③初めから立つ国の数。
# 使い方：python -I -X utf8 paper_ht2.py <生のフォルダ> <種の始め> <種の終わり>
import sys,csv,math,statistics as st
from collections import defaultdict
P,a,b=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); S=0.05
F=lambda f:csv.DictReader(f,delimiter='\t')
print('種\t国の四半期\t負債化が起きた率\t負債化÷貸し：起きた四半期の中央\t負債化が貸しの1%超の率\t5%超の率\t負債化の累計÷貸し出しの累計\t逆算の形の外れ|差|÷正しい値：中央\t90%\t10%超外れる率\t信頼の年の平均\t信頼0.95未満の年の率\t途中で立った国（開幕の後に初めて現れる）')
rows=[]
for s in range(a,b+1):
    M={}
    for r in F(open(f'{P}/mbilln_s{s}.tsv',encoding='utf-8-sig')):
        q=float(r['quarters'])
        if q>0: M[r['nation'],int(r['year'])]=(float(r['bankLoansQ'])/q,float(r['confidenceQ'])/q,float(r['heatQ'])/q)
    V=defaultdict(lambda:[0,0,0])
    for r in F(open(f'{P}/invfin_s{s}.tsv',encoding='utf-8-sig')):
        f=lambda k:float(r[k]) if r[k] not in('na','nan','') else 0.0
        v=V[r['nation'],int(r['quarter'])]; v[0]+=f('creditLentSincePrevCall'); v[1]+=f('creditRepaidSincePrevCall'); v[2]+=f('capBackstopSincePrevCall')+f('nonCapBackstopSincePrevCall')
    N=defaultdict(dict)
    for r in F(open(f'{P}/nation_s{s}.tsv',encoding='utf-8-sig')):
        if float(r['creditJudgedDaysCount'])>0: N[r['nation']][int(r['quarter'])]=(int(r['year']),min(float(r['creditReserveCapMeanStock']),float(r['creditRepayableCapMeanStock'])))
    n=0;fr=[];err=[];bsT=lT=0;q0=min(min(d) for d in N.values())
    for nat,d in N.items():
        L=None;prev=None
        for q in sorted(d):
            yr,cap=d[q]
            if (nat,yr) not in M: L=None;prev=q;continue
            if L is None or prev!=q-1:
                L=M[nat,yr][0]; h=M[nat,yr][2]; D=E=L/h if h>0 else cap; q1=q
            prev=q; le,re,bs=V.get((nat,q),(0,0,0))
            if L>0:
                n+=1; bsT+=bs; lT+=le; fr.append(bs/L)
                E*=(L+bs)/L
            L=max(L+le-re+bs,0)
            for m in range(3): D+=(cap-D)/60; E+=(cap-E)/60
            if q-q1>=4 and D>0 and E>0: err.append(abs(D/E-1))
    hit=[x for x in fr if x>0]; err.sort()
    conf=[v[1] for v in M.values()]
    r=[n,len(hit)/n,st.median(hit) if hit else 0,sum(x>.01 for x in fr)/n,sum(x>.05 for x in fr)/n,bsT/lT,st.median(err),err[int(.9*len(err))],sum(x>.1 for x in err)/len(err),st.mean(conf),sum(c<.95 for c in conf)/len(conf),sum(min(d)>q0 for d in N.values())]
    rows.append(r); print(s,r[0],*(f'{x:.4f}' for x in r[1:]),sep='\t')
print('平均',*(f'{st.mean(c):.4f}' for c in zip(*rows)),sep='\t')
