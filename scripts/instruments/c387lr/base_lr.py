# (2425) c387lr 基線の生から、直す 3 つが当たる量を数える（読むだけ）。使い方：python -I -X utf8 base_lr.py <生のフォルダ> [種…]
import sys,csv,os,collections
d=sys.argv[1]; seeds=[int(x) for x in sys.argv[2:]] or range(1,11)
eras=[(1783,1815),(1816,1849),(1850,1899),(1900,1949)]
def era(y):
    for i,(a,b) in enumerate(eras):
        if a<=y<=b: return i
def rows(t,s):
    p=f'{d}/{t}_s{s}.tsv'
    if not os.path.exists(p): return
    with open(p,encoding='utf-8-sig',newline='') as f: yield from csv.DictReader(f,delimiter='\t')
F=lambda v: float(v) if v not in('','nan') else 0.0
print('(1) 陸へ替えた荷（2 度引きが当たりうる荷の上の端）：種ごとの比の平均〔最小〜最大〕')
acc=collections.defaultdict(list); ice=collections.defaultdict(list); icen=set()
for s in seeds:
    c=collections.Counter()
    for r in rows('capskip',s):
        e=era(int(r['year'])); 
        if e is None: continue
        for k in('seaWeight','landWeight','seaToLandWeight','seaCutSellerWeight','seaCutBuyerWeight'): c[e,k]+=F(r[k])
    for e in range(4):
        if c[e,'landWeight']: acc[e].append((c[e,'seaToLandWeight']/c[e,'landWeight'],c[e,'seaToLandWeight']/c[e,'seaCutSellerWeight'],c[e,'seaToLandWeight']/c[e,'seaCutBuyerWeight']))
    q=collections.Counter()
    for r in rows('port',s):
        e=era(int(r['year']))
        if e is None: continue
        n=r['region']
        q[e,n,int(r['quarter'])%4]+=F(r['portThroughput'])
    names={n for (_,n,_) in q}
    for n in names:
        for e in range(4):
            v=[q[e,n,k] for k in range(4)]
            if min(v[1],v[2])>0 and v[0]==0:   # 冬（四半期 0）の取扱高が 0＝凍る港
                ice[e,n].append(v[1]/v[2]); icen.add(n)
f=lambda x:f'{sum(x)/len(x):.3f}〔{min(x):.3f}〜{max(x):.3f}〕'
for e in range(4):
    if acc[e]: print(eras[e],'÷陸の荷',f([a for a,_,_ in acc[e]]),'÷売り手の側の通らなかった荷',f([b for _,b,_ in acc[e]]),'÷買い手の側',f([c for _,_,c in acc[e]]))
print('(2) 冬の取扱高が 0 の港：春の取扱高÷夏の取扱高（年の帯の和の比・種ごと）')
for n in sorted(icen):
    print(n,'  '.join(f'{eras[e][0]}〜 {f(ice[e,n])}・{len(ice[e,n])} 種' for e in range(4) if ice[e,n]))
# (3) 起票と同じ期間（1840 年から）・凍る 4 港：春÷夏（種ごとの和の比）
print('(3) 1840 年から：春の取扱高÷夏の取扱高（種の平均〔最小〜最大〕・1 未満の種の数）')
for n in sorted(icen):
    x=[]
    for s in seeds:
        a=b=0.0
        for r in rows('port',s):
            if r['region']==n and int(r['year'])>=1840:
                k=int(r['quarter'])%4
                if k==1: a+=F(r['portThroughput'])
                elif k==2: b+=F(r['portThroughput'])
        if b>0: x.append(a/b)
    if x: print(n,f(x),f'{sum(v<1 for v in x)}/{len(x)}')
