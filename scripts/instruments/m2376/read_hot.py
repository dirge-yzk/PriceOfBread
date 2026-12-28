# (2376) 合流の写し（c374rs/read_hot.py・腕の前の直し）：〈目標 0.45 以上〉の条件を外した（同じ字でも旧は過熱度 0.70 超・新は 0.77 以上で選ぶ域が違い、式が効かなくても比が 0.02〜0.03 下がって見える）。条件は〈AI の目標が効いた四半期・年の貸し÷四半期の上限 0.875 以上〉だけ。
# (2374) c374rs 読み手：過熱度の高い四半期（引き締めが所得の急落を追う場面）の前後。基線にも新しい木にも同じ条件を当てる＝AI の目標が 0.45 以上で〈年の平均の貸し÷その四半期の上限〉が 0.875 以上。
# 使い方：python -I -X utf8 read_hot.py <生のフォルダ> <種の始め> <種の終わり>。貸しは mbilln_s の年の平均・上限は nation_s の 2 つの上限の小さい方・産出は realGdpPerYear。
# 注意：分母の小さい四半期を選ぶ偏りがある（基線と並べて読む）。過熱度は年の貸しで近似。同じ番号の種を対にしない。
import sys,statistics as st,collections
P,a,b=sys.argv[1],int(sys.argv[2]),int(sys.argv[3])
def rd(p,cols):
    f=open(p,encoding='utf-8'); h=f.readline().rstrip('\n').split('\t'); ix=[h.index(c) for c in cols]
    for l in f:
        t=l.rstrip('\n').split('\t')
        try: yield [t[ix[0]]]+[float(t[i]) for i in ix[1:]]
        except (ValueError,IndexError): pass
G=collections.defaultdict(list)
for s in range(a,b+1):
    L={(n,int(y)):v/q for n,y,q,v in rd(f'{P}/mbilln_s{s}.tsv',('nation','year','quarters','bankLoansQ')) if q>0}
    N=collections.defaultdict(dict)
    for n,q,y,r,c1,c2,g in rd(f'{P}/nation_s{s}.tsv',('nation','quarter','year','bondPolicyRateTermPerYear','creditReserveCapMeanStock','creditRepayableCapMeanStock','realGdpPerYear')): N[n][int(q)]=(int(y),r/0.012,min(c1,c2),g)
    for n,d in N.items():
        for q in d:
            if any(q-i not in d for i in range(1,5)): continue
            y,r,c,g=d[q]; t=(r-0.88*d[q-1][1])/0.12; k=round(t/0.05)*0.05
            if k<0.049 or abs(t-k)>2e-4 or c<=0: continue
            l=L.get((n,y)); c4=st.mean(d[q-i][2] for i in range(1,5))
            if not l or c4<=0 or l/c<0.875: continue
            f=lambda i:d[q+i][3]/g if q+i in d and g>0 else None
            row=(s,k>0.501,c/c4,l/L[n,y-1] if L.get((n,y-1)) else None,L[n,y+1]/l if (n,y+1) in L else None,L[n,y+2]/l if (n,y+2) in L else None,g/d[q-4][3] if d[q-4][3]>0 else None,f(4),f(8))
            for key in ('全て',n if n in('ロシア','清') else 'ほか'): G[key].append(row)
            if k>0.501: G['全て（目標0.5超だけ）'].append(row)
print('組\t四半期\t種の数\t目標0.5超の率\t上限÷前4四半期\t貸し÷前年\t翌年÷貸し\t翌々年÷貸し\t産出÷4期前\t4期後÷産出\t8期後÷産出（どれも中央の値）')
for key,v in G.items():
    m=lambda i:(lambda x:f'{st.median(x):.3f}' if x else '-')([z[i] for z in v if z[i] is not None])
    print(key,len(v),len({z[0] for z in v}),f'{st.mean(z[1] for z in v):.3f}',*(m(i) for i in range(2,9)),sep='\t')
