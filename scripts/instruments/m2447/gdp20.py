# (2447) m2441 と m2444 の写し：採った後の既定の基線は、種 1〜10 が keep_2447/base_ins、種 11〜20 が keep_2444/a11 のまま（(2447) は S11 を回していない＝2 つの組は別の木の世界）。
# (2321) 9 か国の実質の産出・人口・州の数：基線 20 種（keep_2447/base_ins の種 1〜10 と keep_2444/a11 の種 11〜20）対 腕 20 種（引数 1＝M の生・2＝S11 の生・必須・基線と同じ道なら終了 2）。期間の平均・両側 5% の幅。記録だけ。
import statistics as st,math,collections
from concurrent.futures import ProcessPoolExecutor
N='イギリス 清 フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ'.split(); P=((1783,1850),(1850,1910),(1910,1950)); C=('realGdpPerYear','populationK','coreRegions'); W='D:/PoB_work/'
def one(a):
    d,s=a; A=collections.defaultdict(float)
    with open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t'); iy,inn=h.index('year'),h.index('nation'); ix=[h.index(c) for c in C]
        for l in f:
            c=l.rstrip('\n').split('\t')
            if c[inn] in N:
                y=int(c[iy])
                for p in P:
                    if p[0]<=y<p[1]:
                        for k,i in zip(C,ix): A[c[inn],p,k]+=float(c[i] or 0)/((p[1]-p[0])*4)
    return A
def _need(a,base):   # (2334) 腕の 2 つの引数（M の生・S11 の生）は必須。無い・存在しない・基線と同じ道・2 つが同じ道なら終了 2。同じ道かは os.path.samefile（絶対の道・大文字小文字・区切りの違いも同じと見る）。絶対の道（/ 区切り）で返す
    import sys,os
    W='D:/PoB_work/'
    def use(m):
        print(m+'\n使い方：<腕の M の生> <腕の S11 の生>（基線 '+' ・ '.join(base)+' と違う道を 2 つとも）',file=sys.stderr); sys.exit(2)
    if len(a)<2: use('腕の引数が 2 つ無い')
    n=[]
    for x in a[:2]:
        p=x.replace('\\','/')
        if not (len(p)>1 and p[1]==':') and not p.startswith('/'): p=W+p
        if not os.path.isdir(p): use('腕の道が無い：'+x)
        n.append(os.path.abspath(p).replace('\\','/'))
    def same(u,v):
        try: return os.path.samefile(u,v)
        except OSError: return os.path.normcase(os.path.abspath(u))==os.path.normcase(os.path.abspath(v))
    if same(n[0],n[1]): use('腕の M と S11 が同じ道')
    for x,b in zip(n,base):
        if same(x,W+b): use('基線と同じ道：'+x)
    return n
if __name__=='__main__':
    M,S11=_need(__import__('sys').argv[1:],('keep_2447/base_ins','keep_2444/a11'))
    B=[(W+'keep_2447/base_ins',s) for s in range(1,11)]+[(W+'keep_2444/a11',s) for s in range(11,21)]; X=[(M,s) for s in range(1,11)]+[(S11,s) for s in range(11,21)]
    with ProcessPoolExecutor(5) as ex: b=list(ex.map(one,B)); x=list(ex.map(one,X))
    print('国','期間','量','基線 種1〜10','基線 種11〜20','腕 種1〜10','腕 種11〜20','腕÷基線（20 対 20）','幅%',sep='\t')
    for n in N:
        for p in P:
            for k in C:
                u=[r[n,p,k] for r in b]; v=[r[n,p,k] for r in x]; m=st.mean(u); w=2.024*math.sqrt((st.variance(u)+st.variance(v))/20)
                if m: print(n,f'{p[0]}〜{p[1]-1}',k,*(f'{st.mean(z):.4g}' for z in (u[:10],u[10:],v[:10],v[10:])),f'{st.mean(v)/m:.3f}'+('*' if abs(st.mean(v)-m)>w else ''),f'{w/m*100:.1f}',sep='\t')
