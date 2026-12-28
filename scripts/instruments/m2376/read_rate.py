# (2376) 合流の写し（c374rs/read_rate.py・腕の前の直し）：0.10 以上の跳びの〈不況の枝の出入り〉を、目標 0.05 かつ 年の貸し÷その四半期の上限 0.315 以上（直線なら 0.05 を出さない過熱度）の四半期が片方に在る物だけにした。直線が過熱度 0.21〜0.315 で出す 0.05 は〈直線の側〉へ入る。
# (2374) c374rs 読み手：政策金利の目標を nation_s の政策金利の項（0.012×金利）から逆に解く（目標＝(今期−0.88×前期)÷0.12 が 5% 刻みに乗る四半期＝AI の目標が効いた四半期。0 は金本位の床と区別できないので外す）。
# 使い方：python -I -X utf8 read_rate.py <生のフォルダ> <種の始め> <種の終わり>。monai_s の changedQuarters は 5% 刻みに丸める前の値を数える＝連続の式では毎期変わるので使わない。
# 目標 0（過熱度 0.21 未満）の四半期は読んでいない。0.10 以上の跳びは、片方が 0.05（不況の枝の出入り）の物と、それ以外（過熱度の直線の側）に分けて数える。
import sys,statistics as st,collections
P,a,b=sys.argv[1],int(sys.argv[2]),int(sys.argv[3])
print('種\t効いた四半期\t金利の平均\t金利の動き\t刻みが変わる率\t0.10以上跳ぶ率\t変わった時の幅\t目標0.5超の率\tロシアの金利\t清の金利\t0.10以上（不況の枝の出入り）\t0.10以上（直線の側）')
rows=[]
for s in range(a,b+1):
    f=open(f'{P}/nation_s{s}.tsv',encoding='utf-8'); h=f.readline().rstrip('\n').split('\t'); I=[h.index(c) for c in('nation','quarter','bondPolicyRateTermPerYear','year','creditReserveCapMeanStock','creditRepayableCapMeanStock')]
    L={}
    with open(f'{P}/mbilln_s{s}.tsv',encoding='utf-8') as g:
        hm=g.readline().rstrip('\n').split('\t'); J=[hm.index(c) for c in('nation','year','quarters','bankLoansQ')]
        for l in g:
            t=l.rstrip('\n').split('\t'); L[t[J[0]],t[J[1]]]=float(t[J[3]])/max(1.0,float(t[J[2]]))
    N=collections.defaultdict(dict); H={}
    for l in f:
        t=l.rstrip('\n').split('\t')
        try:
            N[t[I[0]]][int(t[I[1]])]=float(t[I[2]])/0.012; c=min(float(t[I[4]]),float(t[I[5]])); H[t[I[0]],int(t[I[1]])]=L.get((t[I[0]],t[I[3]]),0.0)/c if c>0 else 0.0
        except (ValueError,IndexError): pass
    R=[];mv=[];jp=[];rc=[];tt=[];nat={}
    for n,d in N.items():
        pt=None; pb=False
        for q in sorted(d):
            if q-1 not in d: pt=None; continue
            t=(d[q]-0.88*d[q-1])/0.12; k=round(t/0.05)*0.05
            if k<0.049 or abs(t-k)>2e-4: pt=None; continue
            R.append(d[q]); tt.append(k); mv.append(abs(d[q]-d[q-1])); nat.setdefault(n,[]).append(d[q])
            if pt is not None: jp.append(abs(k-pt)); rc.append((k<0.051 and H.get((n,q),0)>=0.315) or pb)
            pt=k; pb=k<0.051 and H.get((n,q),0)>=0.315
    ch=[x for x in jp if x>1e-6]
    r=[len(R),st.mean(R),st.mean(mv),len(ch)/len(jp),sum(x>0.099 for x in jp)/len(jp),st.mean(ch),sum(x>0.501 for x in tt)/len(tt),st.mean(nat.get('ロシア',[float('nan')])),st.mean(nat.get('清',[float('nan')])),sum(x>0.099 and e for x,e in zip(jp,rc))/len(jp),sum(x>0.099 and not e for x,e in zip(jp,rc))/len(jp)]
    rows.append(r); print(s,r[0],*(f'{x:.4f}' for x in r[1:]),sep='\t')
print('平均',*(f'{st.mean(c):.4f}' for c in zip(*rows)),sep='\t')
print('種の間のsd',*(f'{st.stdev(c):.4f}' for c in zip(*rows)),sep='\t')
