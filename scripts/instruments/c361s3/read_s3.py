# (2312) c361s3 時点の誤り 3 つの読み：python -I -X utf8 read_s3.py <腕の生> <基線の生> <種の始> <種の終> [gate]
# gate を付けると狙いの量の門 G5〜G7 だけを数え、破れたら終了 1。付けなければ記録の数も出す（門ではない）。
# 記録の数は種ごとの値の組の平均の比。±は〈基線の種の標準偏差×t(両側 5%・自由度 2n−2)×√(2/n)〉÷基線の平均＝効きが無くても出る幅（同じ番号の種を対にしない）。
# (反証の後に足した) ±は基線の散らばりだけなので、両方の組の散らばりから出した幅（両±）・中央値の比・種ごとの値を同じ行に並べる。小さい港は 1〜3 種の跳びで平均が決まる＝平均の比だけで〈効き〉と書かない。基線の平均が 0 の行は〈読めない〉。
import sys,os,collections as C
T5={2:4.303,4:2.776,6:2.447,8:2.306,10:2.228,12:2.179,14:2.145,16:2.120,18:2.101,38:2.024}
W=('サンクトペテルブルク','アルハンゲリスク','リガ'); SP,AR,RI=W
FZ=W+('ケーニヒスベルク','ダンツィヒ','ウラジオストク','オホーツク','ペトロパヴロフスク')
R8={'ロシア','オスマン','フランス','イギリス','プロイセン','オーストリア','日本','アメリカ'}
def rows(d,t,s,cols):
    with open(f'{d}/{t}_s{s}.tsv',encoding='utf-8') as f:
        h=next(f).rstrip('\n').split('\t'); ix=[h.index(c) for c in cols]
        for l in f:
            c=l.rstrip('\n').split('\t'); yield [c[i] for i in ix]
def seed(d,s,full,new):
    v=C.defaultdict(float); g=[0,0,0]; zero=C.Counter(); n=C.Counter()
    for q,r,x in rows(d,'port',s,['quarter','region','portThroughput']):
        if r not in FZ: continue
        k=int(q)%4; x=float(x); n[(r,k)]+=1; zero[(r,k)]+=x==0; v[('港',r,k)]+=x
        if r in W and k==0 and x!=0: g[0]+=1
    last={}; ev=C.defaultdict(list); qm=0
    for q,na,o,dk in rows(d,'epi',s,['quarter','nation','origin','deadK']):
        q=int(q); qm=max(qm,q); v[('死','清' if na=='清' else '清以外')]+=float(dk)
        if o=='2': continue
        ev[q].append((o,na)); v[('件数','国内' if o=='0' else '飛び火')]+=1
        if o=='1':
            g[1]+=q==0
            if na in last and last[na][1]=='1' and q-last[na][0]<16: g[2]+=1
        last[na]=(q,o)
    act=C.Counter()   # 感染源になる年末の数＝起きた記録へ、その木の規則を当てて数える（規則が働いた証拠ではない）
    for q in range(qm+1):
        if q%4==0:
            if not new:
                for a in act: act[a]=max(0,act[a]-1)
            for o,a in ev[q]:
                if o=='0': act[a]=3
        if q%4==3 or (q==0 and not new):
            src=[a for a in act if act[a]>0]; v[('件数','感染源の年末')]+=len(src)
            if new:
                for a in src: act[a]-=1
        for o,a in ev[q]:
            if o=='1': act[a]=3
    if full:
        nv=C.defaultdict(list)
        for y,na,x in rows(d,'stock',s,['year','nation','navalPowerIndex']):
            try: y=int(float(y)); x=float(x)
            except ValueError: continue
            if x==x and (na=='清' or na in R8): nv[(1783+(y-1783)//40*40,'清' if na=='清' else '8 国')].append(x)
        for k,l in nv.items(): v[('海軍力',)+k]=sum(l)/len(l)
        for q,na,a,b in rows(d,'nation',s,['quarter','nation','realGdpPerYear','populationK']):
            q=int(q); y=1783+q//4
            if q%4 or y not in (1820,1850,1910): continue
            v[('人口',y,'全ての表の国')]+=float(b); v[('実質の産出',y,'全ての表の国')]+=float(a)
            if na=='清' or na in R8: z='清' if na=='清' else '8 国'; v[('実質の産出',y,z)]+=float(a); v[('人口',y,z)]+=float(b)
    return v,g,zero,n
A,B,s0,s1=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]); gate='gate' in sys.argv; new=not os.path.samefile(A,B)
SS=range(s0,s1+1); a=[seed(A,s,not gate,new) for s in SS]; b=[seed(B,s,not gate,False) for s in SS]
name=('G5 第1四半期に取扱高が 0 でない行（ペテルブルク・アルハンゲリスク・リガ）','G6 最初の四半期の飛び火','G7 飛び火から次の飛び火まで 16 四半期より短い組'); bad=False
print(f'腕 {A}・基線 {B}・種 {s0}〜{s1}')
for i,t in enumerate(name):
    x=[r[1][i] for r in a]; y=[r[1][i] for r in b]; bad|=sum(x)>0
    print(f'  {t}：腕 {sum(x)}（種ごと {x}）・基線 {sum(y)}（起きた種 {sum(z>0 for z in y)}/{len(y)}）{"緑" if sum(x)==0 else "赤"}')
print('  門の材料（行が在る事）：腕の第1四半期の行 '+'・'.join(f'{r} {sum(z[3][(r,0)] for z in a)}' for r in W)+f'・腕の飛び火 {sum(z[0][("件数","飛び火")] for z in a):.0f}')
if any(sum(z[3][(r,0)] for z in a)==0 for r in W) or sum(z[0][('件数','飛び火')] for z in a)==0: print('  材料が 0＝門は読めない'); bad=True
print('判定:','赤' if bad else '緑')
if gate: sys.exit(1 if bad else 0)
n=len(a)
def med(l): l=sorted(l); return (l[(len(l)-1)//2]+l[len(l)//2])/2
def var(l): m=sum(l)/len(l); return sum((v-m)**2 for v in l)/max(1,len(l)-1)
def line(t,f):
    x=[f(r[0]) for r in a]; y=[f(r[0]) for r in b]; mx,my=sum(x)/n,sum(y)/n; t5=T5.get(2*n-2,2.0)
    sv=f'\t種ごと 腕 {" ".join(f"{v:.3g}" for v in x)}｜基線 {" ".join(f"{v:.3g}" for v in y)}'
    if not my or my!=my or mx!=mx: print(f'  {t}\t腕 {mx:.4g}\t基線 {my:.4g}\t読めない（基線の平均が 0 か値が無い）'+sv); return
    r=mx/my; w=t5*(2*var(y)/n)**.5/my; w2=t5*((var(x)+var(y))/n)**.5/my; mb=med(y); c='幅の外' if abs(r-1)>w else '幅の内'; c2='外' if abs(r-1)>w2 else '内'
    print(f'  {t}\t腕 {mx:.4g}\t基線 {my:.4g}\t比 {r:.3f}\t±{w:.3f}（基線の散らばりだけ）\t{c}\t両±{w2:.3f} {c2}\t中央値の比 '+(f'{med(x)/mb:.3f}' if mb else '読めない')+sv)
print('記録の数（種の平均・腕・基線・比・効きが無くても出る幅・両方の組の散らばりの幅・中央値の比・種ごと）')
for r in FZ:
    for k in range(4): line(f'{r} 第{k+1}四半期の取扱高',lambda v: v[('港',r,k)])
    line(f'{r} 年の取扱高',lambda v: sum(v[('港',r,k)] for k in range(4)))
    print(f'    取扱高 0 の行／行（第1〜第4） 腕 '+' '.join(f'{sum(z[2][(r,k)] for z in a)}/{sum(z[3][(r,k)] for z in a)}' for k in range(4))+' 基線 '+' '.join(f'{sum(z[2][(r,k)] for z in b)}/{sum(z[3][(r,k)] for z in b)}' for k in range(4)))
for k in ('国内','飛び火','感染源の年末'): line(f'疫病 {k}',lambda v: v[('件数',k)])
for k in ('清以外','清'): line(f'疫病の死 {k}',lambda v: v[('死',k)])
for t in range(5):
    for z in ('清','8 国'): line(f'海軍力 {1783+40*t} 年から {z}',lambda v: v[('海軍力',1783+40*t,z)])
for y in (1820,1850,1910):
    for z in ('清','8 国'):
        for q in ('実質の産出','人口'): line(f'{q} {y} {z}',lambda v: v[(q,y,z)])
