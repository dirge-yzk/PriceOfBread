# (2311) 基線の種 1〜10 は m2306・種 11〜20 は m2301 の a11（1 つ前の軌道）。
# 9 か国の実質の産出：種ごとの期間の平均を、組どうし（対にしない）で比べる。引数＝腕の生のフォルダ。(2301) 種 11〜20 は m2301 の a11。基線は種 1〜20（M と a11）
import statistics as st,math,collections
from concurrent.futures import ProcessPoolExecutor
N='イギリス 清 フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ'.split();P=((1780,1850),(1850,1910),(1910,1950))
def one(a):
    d,s=a;A=collections.defaultdict(list)
    with open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t');iy,inn,ig=[h.index(c) for c in('year','nation','realGdpPerYear')]
        for l in f:
            c=l.split('\t',max(iy,inn,ig)+1)
            if c[inn] in N:
                y=int(c[iy])
                for p in P:
                    if p[0]<=y<p[1]: A[c[inn],p].append(float(c[ig] or 0))
    return {k:sum(v)/((k[1][1]-max(k[1][0],1783))*4) for k,v in A.items()}
if __name__=='__main__':
    G=[('B1',[('D:/PoB_work/keep_2306/base_ins',s) for s in range(1,11)]),('B2',[('D:/PoB_work/keep_2301/a11',s) for s in range(11,21)]),('A',[(__import__('sys').argv[1],s) for s in range(1,11)])]
    with ProcessPoolExecutor(6) as ex: R={g:list(ex.map(one,L)) for g,L in G}
    print('国\t期間\t基線 種1〜10\t基線 種11〜20\t腕 種1〜10\t腕÷基線20種\t差の幅（両側 5%・10 対 20）%')
    for n in N:
        for p in P:
            v={g:[r.get((n,p),0.) for r in R[g]] for g in R};b=v['B1']+v['B2'];m=st.mean(b);w=2.048*math.sqrt((9*st.variance(v['A'])+19*st.variance(b))/28*(1/10+1/20))
            print(n,f'{p[0]}〜{p[1]-1}',f"{st.mean(v['B1']):.4g}",f"{st.mean(v['B2']):.4g}",f"{st.mean(v['A']):.4g}",f"{st.mean(v['A'])/m:.3f}{'*' if abs(st.mean(v['A'])-m)>w else ''}",f'{w/m*100:.1f}',sep='\t')
