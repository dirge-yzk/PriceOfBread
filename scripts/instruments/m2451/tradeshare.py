# (2447) m2441 と m2444 の写し：採った後の既定の基線は、種 1〜10 が keep_2447/base_ins、種 11〜20 が keep_2444/a11 のまま（(2447) は S11 を回していない＝2 つの組は別の木の世界）。
# (2433) 貿易÷GDP（輸出と輸入の平均・%）を国と時代と 1949 年の四半期ごとに、基線（keep_2447/base_ins と keep_2444/a11）と腕（引数 1＝M の生・2＝S11 の生）で並べる。記録だけ。
import sys, statistics as st, collections as C
from concurrent.futures import ProcessPoolExecutor
N='イギリス フランス プロイセン アメリカ ロシア オーストリア 日本 清 スペイン オスマン'.split()
def one(a):
    d,s=a;o=C.defaultdict(lambda:[0,0,0])
    with open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); I=[h.index(c) for c in('quarter','year','nation','nominalGdpPerYear','exportsPerClearing','importsPerClearing','clearingsPerYear')]
        for l in f:
            v=l.rstrip('\r\n').split('\t'); y=int(v[I[1]])
            if v[I[2]] in N:
                k=(v[I[2]],'1784-1815' if y<1816 else '1816-49' if y<1850 else '1850-99' if y<1900 else '1900-49'); c=float(v[I[6]] or 0)
                if y>=1784: o[k][0]+=float(v[I[4]] or 0)*c; o[k][1]+=float(v[I[5]] or 0)*c; o[k][2]+=float(v[I[3]] or 0)
                if y==1949: k=(v[I[2]],'1949 q'+str(int(v[I[0]])%4)); o[k][0]+=float(v[I[4]] or 0)*c; o[k][1]+=float(v[I[5]] or 0)*c; o[k][2]+=float(v[I[3]] or 0)
    return {k:((a+b)/2/g*100 if g else 0) for k,(a,b,g) in o.items()}
if __name__=='__main__':
    A='D:/PoB_work/';B=A+'keep_2447/';BS=A+'keep_2444/'
    J=[(B+'base_ins',s) for s in range(1,11)]+[(BS+'a11',s) for s in range(11,21)]+[(sys.argv[1],s) for s in range(1,11)]+[(sys.argv[2],s) for s in range(11,21)]
    with ProcessPoolExecutor(5) as ex: R=list(ex.map(one,J))
    for p in ('1784-1815','1816-49','1850-99','1900-49','1949 q0','1949 q1','1949 q2','1949 q3'):
        print(p,' '.join(n+' '+'→'.join('/'.join(f'{st.mean(x.get((n,p),0) for x in R[i+j:i+j+10]):.2f}' for j in(0,10)) for i in(0,20)) for n in N))
