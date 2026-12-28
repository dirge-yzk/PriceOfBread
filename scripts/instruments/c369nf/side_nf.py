# (2350) c369nf：同じ種で、どちらかの木で半分を割った州を並べる（頂点の後の増減を、移民の入りと出・出生・ふつうの死・飢え・戦災に分ける。数は頂点の人口に対する倍）。
#   使い方：python -I -X utf8 side_nf.py <基線の M の生> <基線の S11 の生> <腕の M の生> <腕の S11 の生> <種…>（種 1〜10 は M・11〜20 は S11）
#   元＝D:/PoB_work/spare_1205/root1228_nextfood_work/reply/side.py。替えたのは生の道だけ。
import sys,collections as C
RAW={'base':sys.argv[1:3],'food':sys.argv[3:5]}
def load(a,s):
    R=C.defaultdict(list)
    with open(f'{RAW[a][int(s) > 10]}/popclose_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); ix=[h.index(c) for c in ('year','nation','region','populationK','migrationInK','migrationOutK','birthsK','deathsNormalK','deathsFamineK','killedViolentK','tier')]
        for l in f:
            v=l.rstrip('\r\n').split('\t'); v=[v[i] for i in ix]; R[v[2]].append((int(v[0]),v[1],v[10],*[float(x) if x not in('','nan') else 0. for x in v[3:10]]))
    return R
def d(x):
    if not x: return '無し'
    p=max(range(len(x)),key=lambda i:x[i][3]); P=x[p][3]; z=[sum(r[k] for r in x[p+1:])/P for k in range(4,10)]
    own=[x[0][1]]; 
    for r in x:
        if r[1]!=own[-1]: own.append(f'{r[0]}{r[1]}')
    return f'頂点{x[p][0]}年{P/10:.1f}万→終{x[-1][3]/10:.1f}万({x[-1][3]/P:.2f}) 入{z[0]:.2f} 出{z[1]:.2f} 生{z[2]:.2f} 死{z[3]:.2f} 飢{z[4]:.2f} 殺{z[5]:.2f} 国{own[-4:]}'
def half(x): m=max(r[3] for r in x); return x[-1][3]<m/2
for s in sys.argv[5:]:
    B,F=load('base',s),load('food',s)
    H=[r for r in sorted(set(B)|set(F)) if (r in B and half(B[r])) or (r in F and half(F[r]))]
    print(f'== 種{s} 元 {sum(map(half,B.values()))}・この線 {sum(map(half,F.values()))}')
    for r in H: print(r,'\n   元',d(B.get(r)),'\n   線',d(F.get(r)))
    for r in ('キサンガニ','ポートモレスビー'):
        if r in H:
            for n,T in (('元',B),('線',F)): print('  ',r,n,[f'{x[0]}:{x[3]/10:.0f}({x[1]})飢{sum(q[8] for q in T[r] if x[0]-9<=q[0]<=x[0])/10:.1f}入{sum(q[4] for q in T[r] if x[0]-9<=q[0]<=x[0])/10:.0f}' for x in T[r][36::40]])
